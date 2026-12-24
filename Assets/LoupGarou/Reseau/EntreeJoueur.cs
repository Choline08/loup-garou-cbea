using System;
using System.Threading.Tasks;
using LoupGarou.Salon;
using Unity.Netcode;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace LoupGarou.Reseau
{
    /// <summary>
    /// Côté joueur : rejoint la salle avec un code et un pseudo, puis reçoit ce que le MJ lui envoie.
    /// Après une coupure, l'application essaie de revenir toute seule, à la même place.
    /// </summary>
    public sealed class EntreeJoueur : Liaison
    {
        const float DelaiReponse = 15f;
        const int EssaisDeRetour = 3;
        const float PauseEntreEssais = 3f;

        /// <summary>Dernier état reçu du MJ, ou null si le joueur n'est pas dans la salle.</summary>
        public EtatSalle Etat { get; private set; }

        /// <summary>La connexion a été perdue et l'application essaie de revenir.</summary>
        public bool RetourEnCours { get; private set; }

        /// <summary>On est entré puis on a perdu la connexion : un bouton « Revenir » a du sens.</summary>
        public bool PeutRevenir => Etat == null && !EnCours && dejaEntre;

        /// <summary>
        /// Relié à un hôte, et pas hôte soi-même : si le MJ disparaît, Unity peut confier la session
        /// à un joueur, mais un téléphone de joueur ne doit jamais tenir la partie.
        /// </summary>
        bool RelieAuMJ => Reseau != null && Reseau.IsConnectedClient && !Reseau.IsServer;

        string code, pseudo, refus;
        bool dejaEntre;

        public async void Rejoindre(string codeSaisi, string pseudoSaisi)
        {
            if (EnCours) return;
            code = SalleAttente.NettoyerCode(codeSaisi);
            pseudo = SalleAttente.NettoyerPseudo(pseudoSaisi);
            Erreur = code.Length == 0 ? "Entre le code donné par le MJ."
                   : pseudo.Length == 0 ? "Choisis un pseudo." : null;
            if (Erreur != null) return;
            dejaEntre = false;
            await Entrer(1);
        }

        public async void Revenir()
        {
            if (PeutRevenir) await Entrer(1);
        }

        public async void Quitter()
        {
            if (EnCours) return;
            EnCours = true;
            Etat = null;
            dejaEntre = false;
            Erreur = null;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            await Couper();
            EnCours = false;
        }

        async Task Entrer(int essais)
        {
            EnCours = true;
            try
            {
                for (int essai = 1; essai <= essais; essai++)
                {
                    Erreur = null;
                    refus = null;
                    try
                    {
                        await Couper();
                        await Preparer();
                        Session = await OuvrirSession();
                        if (this == null) { await Session.LeaveAsync(); return; }
                        await AttendreReponse();
                        dejaEntre = true;
                        Screen.sleepTimeout = SleepTimeout.NeverSleep;
                        return;
                    }
                    catch (Exception e)
                    {
                        if (this == null) return;
                        if (!(e is ErreurReseau)) Debug.LogException(e);
                        Erreur = ServicesUnity.Expliquer(e);
                        Etat = null;
                        await Couper();
                        if (refus != null) { dejaEntre = false; return; }
                    }
                    if (essai < essais) await Attendre(PauseEntreEssais);
                    if (this == null) return;
                }
            }
            finally
            {
                EnCours = false;
                RetourEnCours = false;
            }
        }

        async Task<ISession> OuvrirSession()
        {
            var service = MultiplayerService.Instance;
            try { return await service.JoinSessionByCodeAsync(code); }
            catch (SessionException e) when (e.Error == SessionError.LobbyAlreadyExists || e.Error == SessionError.SessionConflict)
            {
                // Après une coupure, Unity peut nous croire encore dans la session : on la reprend.
                foreach (var id in await service.GetJoinedSessionIdsAsync())
                {
                    var session = await service.ReconnectToSessionAsync(id);
                    if (session.Code == code) return session;
                    await session.LeaveAsync();
                }
                return await service.JoinSessionByCodeAsync(code);
            }
        }

        /// <summary>Se présente au MJ, puis attend qu'il accepte ou refuse.</summary>
        async Task AttendreReponse()
        {
            float fin = Time.realtimeSinceStartup + DelaiReponse;
            bool demande = false;
            while (Etat == null)
            {
                if (this == null) return;
                if (refus != null) throw new ErreurReseau(refus);
                if (Time.realtimeSinceStartup > fin)
                    throw new ErreurReseau("Le MJ ne répond pas. Vérifie que vous avez la même version de l'application, puis réessaie.");
                if (!demande && RelieAuMJ)
                {
                    Envoyer(NetworkManager.ServerClientId, new DemandeEntree(ServicesUnity.Jeton(), pseudo));
                    demande = true;
                }
                await Task.Yield();
            }
        }

        static async Task Attendre(float secondes)
        {
            float fin = Time.realtimeSinceStartup + secondes;
            while (Time.realtimeSinceStartup < fin) await Task.Yield();
        }

        protected override void SurMessage(ulong expediteur, object message)
        {
            if (expediteur != NetworkManager.ServerClientId) return;
            switch (message)
            {
                case EtatSalle etat:
                    Etat = etat;
                    pseudo = etat.TonPseudo;
                    break;
                case RefusEntree r when Etat == null:
                    refus = r.Raison;
                    break;
                case RefusEntree r:
                    Quitter();
                    Erreur = r.Raison;
                    break;
            }
        }

        // La perte de connexion est constatée dans Update, où l'on peut relancer sans risque.
        protected override void SurDeconnexion(ulong connexion) { }

        async void Update()
        {
            if (EnCours || Etat == null || RelieAuMJ) return;
            Etat = null;
            RetourEnCours = true;
            await Entrer(EssaisDeRetour);
        }
    }
}
