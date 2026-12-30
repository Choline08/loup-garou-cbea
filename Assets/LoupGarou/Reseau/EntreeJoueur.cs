using System;
using System.Threading;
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
        const float DelaiSession = 35f;
        const float DelaiReponse = 15f;
        const int EssaisDeRetour = 3;
        const float PauseEntreEssais = 3f;

        /// <summary>Dernier état reçu du MJ, ou null si le joueur n'est pas dans la salle.</summary>
        public EtatSalle Etat { get; private set; }

        /// <summary>Les cartes de ce joueur et ce qu'il a le droit de savoir, ou null hors d'une partie.</summary>
        public EtatJoueur MaPartie => Etat != null && Etat.PartieLancee ? maPartie : null;
        EtatJoueur maPartie;

        public override string Etape =>
            RelieAuMJ ? "Le MJ te fait entrer…"
            : Reseau != null && Reseau.IsListening ? "Partie trouvée. Liaison avec l'appareil du MJ…"
            : Reseau != null ? "Recherche de la partie…"
            : "Connexion aux services Unity…";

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

        /// <summary>Envoie le bulletin de vote au MJ, et à lui seul.</summary>
        public void Voter(BulletinJoueur bulletin)
        {
            if (Etat != null && RelieAuMJ) Envoyer(NetworkManager.ServerClientId, bulletin);
        }

        /// <summary>Envoie au MJ, et à lui seul, la carte choisie par le Voleur.</summary>
        public void ChoisirCarte(ChoixCarteJoueur choix)
        {
            if (Etat != null && RelieAuMJ) Envoyer(NetworkManager.ServerClientId, choix);
        }

        public async void Quitter()
        {
            if (EnCours) return;
            Commencer();
            Etat = null;
            dejaEntre = false;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            await Couper();
            EnCours = false;
        }

        async Task Entrer(int essais)
        {
            Commencer();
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
                        await Limiter(async arret => Session = await OuvrirSession(arret), DelaiSession, ExpliquerDelai);
                        if (this == null) { await Couper(); return; }
                        await AttendreReponse();
                        dejaEntre = true;
                        Screen.sleepTimeout = SleepTimeout.NeverSleep;
                        return;
                    }
                    catch (Exception e)
                    {
                        if (this == null) return;
                        Signaler(e);
                        Etat = null;
                        await Couper();
                        if (refus != null) dejaEntre = false;
                        if (refus != null || Annule) return;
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

        string ExpliquerDelai() => Reseau != null && Reseau.IsListening
            ? "La partie existe, mais l'appareil du MJ ne répond pas. Vérifie que son application est ouverte et connectée."
            : "La partie n'a pas été trouvée à temps. Vérifie la connexion Internet, puis réessaie.";

        async Task<ISession> OuvrirSession(CancellationToken arret)
        {
            var service = MultiplayerService.Instance;
            try { return await service.JoinSessionByCodeAsync(code, new JoinSessionOptions(), arret); }
            catch (SessionException e) when (e.Error == SessionError.LobbyAlreadyExists || e.Error == SessionError.SessionConflict)
            {
                // Après une coupure, Unity peut nous croire encore dans la session : on la reprend.
                foreach (var id in await service.GetJoinedSessionIdsAsync())
                {
                    var session = await service.ReconnectToSessionAsync(id, new ReconnectSessionOptions(), arret);
                    if (session.Code == code) return session;
                    await session.LeaveAsync();
                }
                return await service.JoinSessionByCodeAsync(code, new JoinSessionOptions(), arret);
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
                if (Annule) throw new OperationCanceledException();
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
                case EtatJoueur j:
                    maPartie = j;
                    break;
                case EtatSalle etat:
                    // À l'entrée ou entre deux parties, ne rien garder d'un état plus ancien.
                    if (Etat == null || !etat.PartieLancee) maPartie = null;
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
