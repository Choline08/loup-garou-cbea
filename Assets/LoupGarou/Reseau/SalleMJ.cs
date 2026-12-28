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
    /// L'appareil du MJ est l'hôte. Si la connexion tombe, la partie reste en mémoire :
    /// le MJ rouvre une salle (nouveau code) et chacun retrouve sa place.
    /// </summary>
    public sealed class SalleMJ : Liaison
    {
        // Marge au-dessus des 18 joueurs et du MJ : un téléphone remplacé peut occuper
        // une place dans la session pendant un moment. La vraie limite est dans SalleAttente.
        const int PlacesSession = 25;
        const float DelaiCreation = 40f;
        const float DelaiRelais = 15f;

        public SalleAttente Salle { get; set; }

        /// <summary>
        /// Ce que chaque joueur a le droit de voir de la partie (null hors d'une partie).
        /// Le résultat n'est envoyé qu'à ce joueur.
        /// </summary>
        public Func<JoueurSalon, EtatJoueur> EtatPour { get; set; }

        /// <summary>Appelé quand le téléphone d'un joueur envoie son bulletin de vote.</summary>
        public Action<JoueurSalon, BulletinJoueur> SurBulletin { get; set; }

        /// <summary>Appelé quand le téléphone du Voleur envoie la carte choisie.</summary>
        public Action<JoueurSalon, ChoixVoleurJoueur> SurChoixVoleur { get; set; }

        public string Code { get; private set; }
        public bool Ouverte => Code != null;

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

        float ouvertureA;
        string derniereDiffusion;

        const float PauseEntreEnvois = 0.2f;
        float prochainEnvoi;
        readonly Dictionary<ulong, byte[]> dernierEtat = new Dictionary<ulong, byte[]>();

        public async void Ouvrir()
        {
            if (EnCours || Ouverte) return;
            Commencer();
            try
            {
                await Couper();
                await Preparer();
                var options = new SessionOptions { MaxPlayers = PlacesSession, IsPrivate = true }.WithRelayNetwork();
                await Limiter(async arret => Session = await MultiplayerService.Instance.CreateSessionAsync(options, arret),
                    DelaiCreation, () => "La salle ne s'ouvre pas. Vérifie la connexion Internet, puis réessaie.");
                if (this == null) { await Couper(); return; }
                Code = Session.Code;
                ouvertureA = Time.realtimeSinceStartup;
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }
            catch (Exception e)
            {
                Signaler(e);
                await Couper();
            }
            finally { EnCours = false; }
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
            if (message is ChoixVoleurJoueur vol)
            {
                var voleur = Salle.ParConnexion(expediteur);
                if (voleur != null) SurChoixVoleur?.Invoke(voleur, vol);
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

        void Update()
        {
            if (!Ouverte) return;

            if (!EnCours && !Reseau.IsListening)
            {
                Oublier();
                Erreur = "La connexion est coupée. La partie est gardée : rouvre une salle et donne le nouveau code aux joueurs.";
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
            Code = null;
            derniereDiffusion = null;
            dernierEtat.Clear();
            Salle?.ToutDeconnecter();
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }
    }
}
