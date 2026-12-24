using System;
using System.Threading.Tasks;
using LoupGarou.Salon;
using Unity.Netcode;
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

        public SalleAttente Salle { get; set; }

        public string Code { get; private set; }
        public bool Ouverte => Code != null;

        string derniereDiffusion;

        public async void Ouvrir()
        {
            if (EnCours || Ouverte) return;
            EnCours = true;
            Erreur = null;
            try
            {
                await Couper();
                await Preparer();
                var options = new SessionOptions { MaxPlayers = PlacesSession, IsPrivate = true }.WithRelayNetwork();
                Session = await MultiplayerService.Instance.CreateSessionAsync(options);
                if (this == null) { await Session.LeaveAsync(); return; }
                Code = Session.Code;
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Erreur = ServicesUnity.Expliquer(e);
            }
            finally { EnCours = false; }
        }

        public async void Fermer()
        {
            if (EnCours) return;
            EnCours = true;
            Erreur = null;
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
            if (!(message is DemandeEntree demande) || Salle == null) return;
            var reponse = Salle.Entrer(expediteur, demande.Jeton, demande.Pseudo);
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
            if (diffusion == derniereDiffusion) return;
            derniereDiffusion = diffusion;
            foreach (var j in Salle.Joueurs)
                if (j.EstConnecte) Envoyer(j.Connexion.Value, Salle.EtatPour(j));
        }

        void Oublier()
        {
            Code = null;
            derniereDiffusion = null;
            Salle?.ToutDeconnecter();
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }
    }
}
