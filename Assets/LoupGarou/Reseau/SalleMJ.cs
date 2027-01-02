using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LoupGarou.Salon;
using Unity.Netcode;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace LoupGarou.Reseau
{
    /// <summary>
    /// Côté MJ : ouvre une salle, donne le code, et fait entrer les joueurs.
    /// L'appareil du MJ est l'hôte. Si la connexion tombe, la partie reste en mémoire : la salle se rouvre toute seule,
    /// avec le même code, et chacun retrouve sa place. Si la page du MJ s'est fermée, voir Salon/Sauvegarde.cs.
    /// </summary>
    public sealed class SalleMJ : Liaison
    {
        // Marge au-dessus des 18 joueurs et du MJ : un téléphone remplacé peut occuper
        // une place dans la session pendant un moment. La vraie limite est dans SalleAttente.
        const int PlacesSession = 25;
        const float DelaiCreation = 40f;
        const float DelaiRelais = 15f;
        const float DureeDuRetour = 5 * 60f;
        const float PauseEntreEssais = 4f;

        public SalleAttente Salle { get; set; }

        /// <summary>
        /// Ce que chaque joueur a le droit de voir de la partie (null hors d'une partie).
        /// Le résultat n'est envoyé qu'à ce joueur.
        /// </summary>
        public Func<JoueurSalon, EtatJoueur> EtatPour { get; set; }

        /// <summary>Appelé quand le téléphone d'un joueur envoie son bulletin de vote.</summary>
        public Action<JoueurSalon, BulletinJoueur> SurBulletin { get; set; }

        /// <summary>Appelé quand le téléphone du Voleur envoie la carte choisie.</summary>
        public Action<JoueurSalon, ChoixCarteJoueur> SurChoixCarte { get; set; }

        /// <summary>
        /// Le code donné aux joueurs, null avant la première ouverture. Il ne change plus ensuite, même si la salle est
        /// fermée puis rouverte.
        /// </summary>
        public string Code { get; private set; }
        public bool Ouverte { get; private set; }

        /// <summary>La connexion a été perdue et la salle se rouvre.</summary>
        public bool RetourEnCours { get; private set; }

        public override string Etape => RetourEnCours
            ? "Connexion perdue : je rouvre la salle avec le même code. La partie est gardée, les joueurs reviendront tout seuls."
            : base.Etape;

        /// <summary>
        /// Avoir un code ne suffit pas : cet appareil doit aussi joindre le relais de Unity, par où
        /// passent les joueurs. Un pare-feu peut l'empêcher sans que Unity ne signale d'erreur.
        /// </summary>
        public bool RelaisJoint
        {
            get
            {
                if (Transport == null || Reseau == null || !Reseau.IsListening) return false;
                ref var pilote = ref Transport.GetNetworkDriver();
                return pilote.IsCreated && pilote.GetRelayConnectionStatus() == RelayConnectionStatus.Established;
            }
        }

        public bool RelaisInjoignable => Ouverte && Time.realtimeSinceStartup > ouvertureA + DelaiRelais && !RelaisJoint;

        /// <summary>Au-delà, le relais a sûrement oublié la salle.</summary>
        const float AbsenceLongue = 10f;
        const float DelaiRelaisPerdu = 5f;

        float ouvertureA, finDuRetour, relaisVuA;
        bool retourManque, attendaitQuelquUn;
        string derniereDiffusion;

        const float PauseEntreEnvois = 0.2f;
        float prochainEnvoi;
        readonly Dictionary<ulong, byte[]> dernierEtat = new Dictionary<ulong, byte[]>();

        public async void Ouvrir()
        {
            if (!EnCours && !Ouverte) await OuvrirSalle(0);
        }

        /// <summary>Le MJ revient après avoir perdu sa page : la salle se rouvre avec le code que les joueurs connaissent.</summary>
        public async void Reprendre(string code)
        {
            if (EnCours || Ouverte) return;
            Code = code;
            await Rouvrir();
        }

        public override async void AuRetour(float absence)
        {
            if (RetourEnCours) finDuRetour = Time.realtimeSinceStartup + DureeDuRetour;
            else if (EnCours) return;
            else if (Ouverte)
            {
                // Une seule réponse suffit : la salle est toujours joignable.
                attendaitQuelquUn = absence > AbsenceLongue;
                foreach (var j in Salle.Joueurs)
                {
                    if (!j.EstConnecte) continue;
                    attendaitQuelquUn = true;
                    Envoyer(j.Connexion.Value, new Signal(false));
                }
                AttendreUnSignal();
            }
            else if (retourManque) await Rouvrir();
        }

        async Task Rouvrir()
        {
            Oublier();
            RetourEnCours = true;
            await OuvrirSalle(DureeDuRetour);
        }

        /// <summary>La salle était joignable et ne l'est plus, sans que Unity s'en rende compte.</summary>
        bool RelaisPerdu()
        {
            float maintenant = Time.realtimeSinceStartup;
            if (RelaisJoint) relaisVuA = maintenant;
            return relaisVuA > 0 && maintenant > relaisVuA + DelaiRelaisPerdu;
        }

        /// <summary>Essaie d'ouvrir la salle, puis recommence pendant cette durée (0 = un seul essai).</summary>
        async Task OuvrirSalle(float insister)
        {
            Commencer();
            retourManque = false;
            relaisVuA = 0;
            finDuRetour = Time.realtimeSinceStartup + insister;
            try
            {
                while (true)
                {
                    try
                    {
                        Erreur = null;
                        await Couper();
                        await Preparer();
                        await Limiter(async arret => Session = await MultiplayerService.Instance.CreateSessionAsync(Options(), arret),
                            DelaiCreation, () => "La salle ne s'ouvre pas. Vérifie la connexion Internet, puis réessaie.");
                        if (this == null) { await Couper(); return; }
                        Code ??= Session.Code;
                        Ouverte = true;
                        ouvertureA = Time.realtimeSinceStartup;
                        Screen.sleepTimeout = SleepTimeout.NeverSleep;
                        return;
                    }
                    catch (Exception e)
                    {
                        if (this == null) return;
                        Signaler(e);
                        await Couper();
                    }
                    if (Annule) return;
                    if (Time.realtimeSinceStartup >= finDuRetour)
                    {
                        retourManque = insister > 0;
                        return;
                    }
                    await Attendre(PauseEntreEssais);
                    if (this == null || Annule) return;
                }
            }
            finally
            {
                EnCours = false;
                RetourEnCours = false;
            }
        }

        /// <summary>
        /// Unity donne un nouveau code à chaque session. Une salle rouverte est donc publique et porte le code d'origine :
        /// c'est par lui que les téléphones la retrouvent (voir EntreeJoueur.ChercherSalleRouverte).
        /// </summary>
        SessionOptions Options()
        {
            var options = new SessionOptions { MaxPlayers = PlacesSession, IsPrivate = Code == null };
            if (Code != null)
                options.SessionProperties[CleCode] = new SessionProperty(Code, VisibilityPropertyOptions.Public, PropertyIndex.String1);
            return options.WithRelayNetwork();
        }

        public async void Fermer()
        {
            if (EnCours) return;
            Commencer();
            Oublier();
            await Couper();
            EnCours = false;
        }

        public void Retirer(string pseudo)
        {
            var connexion = Salle.Retirer(pseudo);
            if (connexion.HasValue) Envoyer(connexion.Value, new RefusEntree("Le MJ t'a retiré de la salle."));
        }

        protected override void SurMessage(ulong expediteur, object message)
        {
            if (Salle == null) return;
            if (message is BulletinJoueur bulletin)
            {
                // Le votant est celui qui tient cette connexion, quoi que dise le message.
                var votant = Salle.ParConnexion(expediteur);
                if (votant != null) SurBulletin?.Invoke(votant, bulletin);
                return;
            }
            if (message is ChoixCarteJoueur vol)
            {
                var voleur = Salle.ParConnexion(expediteur);
                if (voleur != null) SurChoixCarte?.Invoke(voleur, vol);
                return;
            }
            if (!(message is DemandeEntree demande)) return;
            var reponse = Salle.Entrer(expediteur, demande.Jeton, demande.Pseudo);
            dernierEtat.Remove(expediteur);
            if (!reponse.Accepte)
            {
                Envoyer(expediteur, new RefusEntree(reponse.Refus));
                return;
            }
            Envoyer(expediteur, Salle.EtatPour(reponse.Joueur));
            if (reponse.ConnexionRemplacee.HasValue) Reseau.DisconnectClient(reponse.ConnexionRemplacee.Value);
        }

        protected override void SurDeconnexion(ulong connexion)
        {
            if (connexion == NetworkManager.ServerClientId) return;
            Salle?.Deconnecter(connexion);
            dernierEtat.Remove(connexion);
        }

        async void Update()
        {
            if (!Ouverte) return;

            if (!EnCours && (!Reseau.IsListening || RelaisPerdu() || (SansReponse() && attendaitQuelquUn)))
            {
                await Rouvrir();
                return;
            }

            // Le MJ peut aussi ajouter, déplacer ou retirer des joueurs à la main :
            // on compare la liste au lieu de guetter chaque action.
            var diffusion = Salle.PartieLancee + "\n" + string.Join("\n", Salle.Preparation.Pseudos);
            if (diffusion != derniereDiffusion)
            {
                derniereDiffusion = diffusion;
                foreach (var j in Salle.Joueurs)
                    if (j.EstConnecte) Envoyer(j.Connexion.Value, Salle.EtatPour(j));
            }
            EnvoyerLesCartes();
        }

        /// <summary>
        /// Envoie à chaque joueur son propre état, seulement quand il a changé : distribution, nuit,
        /// carte perdue, correction du MJ, retour après une coupure…
        /// </summary>
        void EnvoyerLesCartes()
        {
            if (Time.realtimeSinceStartup < prochainEnvoi) return;
            prochainEnvoi = Time.realtimeSinceStartup + PauseEntreEnvois;
            foreach (var j in Salle.Joueurs)
            {
                if (!j.EstConnecte) continue;
                ulong connexion = j.Connexion.Value;
                var etat = EtatPour?.Invoke(j);
                if (etat == null) { dernierEtat.Remove(connexion); continue; }
                var octets = Messages.Ecrire(etat);
                if (dernierEtat.TryGetValue(connexion, out var avant) && avant.SequenceEqual(octets)) continue;
                dernierEtat[connexion] = octets;
                Envoyer(connexion, etat);
            }
        }

        void Oublier()
        {
            Ouverte = false;
            derniereDiffusion = null;
            dernierEtat.Clear();
            Salle?.ToutDeconnecter();
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }
    }
}
