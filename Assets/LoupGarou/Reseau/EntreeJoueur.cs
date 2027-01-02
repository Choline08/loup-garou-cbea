using System;
using System.Collections.Generic;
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
        const float DelaiSessionAuRetour = 20f;
        const float PauseEntreEssais = 3f;

        /// <summary>Le temps que le MJ rouvre sa page et reprenne la partie, même s'il doit chercher son code secret.</summary>
        const float DureeDuRetour = 15 * 60f;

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

        /// <summary>Le code de la salle où l'on est entré, à montrer pour que le MJ puisse le demander. Null avant d'entrer.</summary>
        public string CodeSalle => dejaEntre ? code : null;

        public string Pseudo => pseudo;

        string code, pseudo, refus;
        bool dejaEntre;

        /// <summary>Jusqu'à quand recommencer, et si le dernier retour s'est arrêté faute de temps.</summary>
        float finDuRetour;
        bool retourManque;

        public async void Rejoindre(string codeSaisi, string pseudoSaisi)
        {
            if (EnCours) return;
            code = SalleAttente.NettoyerCode(codeSaisi);
            pseudo = SalleAttente.NettoyerPseudo(pseudoSaisi);
            Erreur = code.Length == 0 ? "Entre le code donné par le MJ."
                   : pseudo.Length == 0 ? "Choisis un pseudo." : null;
            if (Erreur != null) return;
            dejaEntre = false;
            await Entrer(0);
        }

        public async void Revenir()
        {
            if (PeutRevenir) await Entrer(0);
        }

        /// <summary>La page a été rechargée par le navigateur : on reprend sa place sans rien ressaisir.</summary>
        public async void RevenirApresRechargement(string codeDeSalle, string pseudoGarde)
        {
            if (EnCours) return;
            code = codeDeSalle;
            pseudo = pseudoGarde;
            dejaEntre = true;
            await Retourner();
        }

        public override async void AuRetour(float absence)
        {
            if (RetourEnCours) finDuRetour = Time.realtimeSinceStartup + DureeDuRetour;
            else if (EnCours) return;
            else if (Etat != null)
            {
                Envoyer(NetworkManager.ServerClientId, new Signal(false));
                AttendreUnSignal();
            }
            else if (PeutRevenir && retourManque) await Retourner();
        }

        async Task Retourner()
        {
            Etat = null;
            RetourEnCours = true;
            await Entrer(DureeDuRetour);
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

        /// <summary>Essaie d'entrer, puis recommence pendant cette durée (0 = un seul essai).</summary>
        async Task Entrer(float insister)
        {
            Commencer();
            retourManque = false;
            finDuRetour = Time.realtimeSinceStartup + insister;
            try
            {
                while (true)
                {
                    Erreur = null;
                    refus = null;
                    try
                    {
                        await Couper();
                        await Preparer();
                        await Limiter(async arret => Session = await OuvrirSession(arret), RetourEnCours ? DelaiSessionAuRetour : DelaiSession, ExpliquerDelai);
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

        string ExpliquerDelai() => Reseau != null && Reseau.IsListening
            ? "La partie existe, mais l'appareil du MJ ne répond pas. Vérifie que son application est ouverte et connectée."
            : "La partie n'a pas été trouvée à temps. Vérifie la connexion Internet, puis réessaie.";

        async Task<ISession> OuvrirSession(CancellationToken arret)
        {
            var service = MultiplayerService.Instance;
            // Si le MJ a dû rouvrir sa salle, Unity lui a donné un autre code : on la retrouve grâce au code d'origine.
            string rouverte = await ChercherSalleRouverte(service, arret);
            Task<ISession> Joindre() => rouverte != null
                ? service.JoinSessionByIdAsync(rouverte, new JoinSessionOptions(), arret)
                : service.JoinSessionByCodeAsync(code, new JoinSessionOptions(), arret);
            try { return await Joindre(); }
            catch (SessionException e) when (e.Error == SessionError.LobbyAlreadyExists || e.Error == SessionError.SessionConflict)
            {
                // Après une coupure, Unity peut nous croire encore dans la session : on la reprend.
                foreach (var id in await service.GetJoinedSessionIdsAsync())
                {
                    var session = await service.ReconnectToSessionAsync(id, new ReconnectSessionOptions(), arret);
                    if (rouverte != null ? session.Id == rouverte : session.Code == code) return session;
                    await session.LeaveAsync();
                }
                return await Joindre();
            }
        }

        /// <summary>L'identifiant de la dernière salle rouverte avec ce code, ou null : on entre alors par le code.</summary>
        async Task<string> ChercherSalleRouverte(IMultiplayerService service, CancellationToken arret)
        {
            try
            {
                var resultat = await service.QuerySessionsAsync(new QuerySessionsOptions
                {
                    Count = 1,
                    FilterOptions = new List<FilterOption> { new FilterOption(FilterField.StringIndex1, code, FilterOperation.Equal) },
                    SortOptions = new List<SortOption> { new SortOption(SortOrder.Descending, SortField.CreationTime) },
                }, arret);
                return resultat.Sessions.Count > 0 ? resultat.Sessions[0].Id : null;
            }
            catch (SessionException e)
            {
                Debug.LogWarning("Recherche d'une salle rouverte : " + e.Message);
                return null;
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
            if (EnCours || Etat == null) return;
            if (!RelieAuMJ || SansReponse()) await Retourner();
        }
    }
}
