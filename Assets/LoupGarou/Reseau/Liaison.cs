using System;
using System.Threading;
using System.Threading.Tasks;
using LoupGarou.Salon;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace LoupGarou.Reseau
{
    /// <summary>
    /// Partie commune au MJ et aux joueurs : crée le NetworkManager (rien à régler dans l'éditeur),
    /// et envoie ou reçoit les messages de l'application.
    /// </summary>
    public abstract class Liaison : MonoBehaviour
    {
        const string Canal = "LoupGarou";
        const float DelaiServices = 20f;
        const float DelaiSortie = 5f;
        const int DelaiSilence = 12000;
        const float DelaiSignal = 3f;

        protected NetworkManager Reseau { get; private set; }
        protected UnityTransport Transport { get; private set; }
        protected ISession Session { get; set; }

        /// <summary>Une création ou une entrée est en cours.</summary>
        public bool EnCours { get; protected set; }

        /// <summary>Dernière erreur, en français, ou null.</summary>
        public string Erreur { get; protected set; }

        /// <summary>Texte technique de la dernière erreur, à recopier pour la faire corriger, ou null.</summary>
        public string Detail { get; private set; }

        /// <summary>Ce que l'application attend en ce moment.</summary>
        public virtual string Etape => "Connexion en cours…";

        /// <summary>Le joueur ou le MJ a demandé d'arrêter l'attente.</summary>
        protected bool Annule { get; private set; }

        public void Annuler() => Annule = true;

        protected abstract void SurMessage(ulong expediteur, object message);
        protected abstract void SurDeconnexion(ulong connexion);

        protected async Task Preparer()
        {
            await Limiter(_ => ServicesUnity.Demarrer(), DelaiServices,
                () => "Les services Unity ne répondent pas. Vérifie la connexion Internet, puis réessaie.");
            if (this == null) throw new OperationCanceledException();
            if (Reseau != null) return;

            var objet = new GameObject("Réseau");
            Transport = objet.AddComponent<UnityTransport>();
#if UNITY_WEBGL
            // Un navigateur ne parle au relais qu'en WebSocket. Vaut aussi dans l'éditeur quand la
            // plateforme choisie est Web : les services Unity y préparent la même liaison.
            Transport.UseWebSockets = true;
#endif
            // Le relais oublie un appareil muet pendant 10 secondes : inutile d'attendre les 30 secondes habituelles.
            Transport.DisconnectTimeoutMS = DelaiSilence;
            Reseau = objet.AddComponent<NetworkManager>();
            // Ni scène ni objet partagé : l'application n'échange que ses propres messages.
            Reseau.NetworkConfig = new NetworkConfig { NetworkTransport = Transport, EnableSceneManagement = false };
            Reseau.OnServerStarted += Ecouter;
            Reseau.OnClientStarted += Ecouter;
            Reseau.OnClientDisconnectCallback += SurDeconnexion;
        }

        /// <summary>Une salle rouverte porte le code d'origine dans cette propriété, que les joueurs recherchent.</summary>
        protected const string CleCode = "CodeSalle";

        protected static async Task Attendre(float secondes)
        {
            float fin = Time.realtimeSinceStartup + secondes;
            while (Time.realtimeSinceStartup < fin) await Task.Yield();
        }

        protected void Commencer()
        {
            EnCours = true;
            Annule = false;
            Erreur = null;
            Detail = null;
            finSignal = 0;
            // Quand on clique dans une autre fenêtre du PC, l'application doit continuer de répondre.
            Application.runInBackground = true;
        }

        protected void Signaler(Exception e)
        {
            if (e is OperationCanceledException && Annule) return;
            Erreur = ServicesUnity.Expliquer(e);
            Detail = null;
            if (e is ErreurReseau) { Debug.LogWarning(Erreur); return; }
            Detail = e.GetType().Name + " : " + e.Message;
            Debug.LogException(e);
        }

        /// <summary>
        /// Attend une opération des services Unity, mais pas indéfiniment : au bout du délai, ou si
        /// l'on annule, l'opération est arrêtée et une erreur claire est levée.
        /// </summary>
        protected async Task Limiter(Func<CancellationToken, Task> operation, float secondes, Func<string> messageDelai)
        {
            using var arret = new CancellationTokenSource();
            var tache = operation(arret.Token);
            if (!await Finie(tache, secondes, true))
            {
                string message = messageDelai();
                arret.Cancel();
                await Finie(tache, DelaiSortie, false);
                if (Annule || this == null) throw new OperationCanceledException();
                throw new ErreurReseau(message);
            }
            await tache;
        }

        /// <summary>Vrai si la tâche s'est terminée avant le délai, avec ou sans erreur.</summary>
        async Task<bool> Finie(Task tache, float secondes, bool arretable)
        {
            float fin = Time.realtimeSinceStartup + secondes;
            while (!tache.IsCompleted)
            {
                if (Time.realtimeSinceStartup > fin) return false;
                if (arretable && (Annule || this == null)) return false;
                await Task.Yield();
            }
            return true;
        }

        float finSignal;

        /// <summary>
        /// L'application revient au premier plan après une mise en veille. À chacun de vérifier sa connexion, ou de la
        /// rétablir tout de suite.
        /// </summary>
        public abstract void AuRetour(float absence);

        /// <summary>Un signal vient de partir : sans aucun message reçu d'ici 3 secondes, la connexion est morte.</summary>
        protected void AttendreUnSignal() => finSignal = Time.realtimeSinceStartup + DelaiSignal;

        /// <summary>Vrai une fois si personne n'a répondu au signal.</summary>
        protected bool SansReponse()
        {
            if (finSignal == 0 || Time.realtimeSinceStartup < finSignal) return false;
            finSignal = 0;
            return true;
        }

        void Ecouter() => Reseau.CustomMessagingManager.RegisterNamedMessageHandler(Canal, Recevoir);

        void Recevoir(ulong expediteur, FastBufferReader lecteur)
        {
            int taille = lecteur.Length - lecteur.Position;
            if (taille <= 0 || taille > Messages.TailleMax) return;
            var octets = new byte[taille];
            lecteur.ReadBytesSafe(ref octets, taille);
            var message = Messages.Lire(octets);
            if (message != null)
            {
                finSignal = 0;
                if (message is Signal signal)
                {
                    if (!signal.EstReponse) Envoyer(expediteur, new Signal(true));
                }
                else SurMessage(expediteur, message);
            }
            else Debug.LogWarning($"Message illisible reçu de la connexion {expediteur} (version différente de l'application ?).");
        }

        protected void Envoyer(ulong destinataire, object message)
        {
            if (Reseau == null || !Reseau.IsListening) return;
            var octets = Messages.Ecrire(message);
            using var tampon = new FastBufferWriter(octets.Length, Allocator.Temp);
            tampon.WriteBytesSafe(octets);
            Reseau.CustomMessagingManager.SendNamedMessage(Canal, destinataire, tampon, NetworkDelivery.ReliableFragmentedSequenced);
        }

        /// <summary>Quitte la session et arrête le réseau. Ne lève pas d'erreur : la session a pu déjà disparaître.</summary>
        protected async Task Couper()
        {
            var session = Session;
            Session = null;
            if (session != null)
            {
                // Si l'hôte quittait simplement, Unity donnerait son rôle à un joueur : on supprime la session.
                try
                {
                    var sortie = session.IsHost ? session.AsHost().DeleteAsync() : session.LeaveAsync();
                    if (!await Finie(sortie, DelaiSortie, false)) throw new TimeoutException("la sortie n'en finit pas.");
                    await sortie;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Sortie de session : " + e.Message);
                    // Sans Internet, Unity garde la session et refuserait d'en ouvrir une autre :
                    // on la conserve pour la quitter vraiment au prochain essai.
                    if (session.IsMember) Session = session;
                }
            }
            if (Reseau == null) return;
            if (Reseau.IsListening) Reseau.Shutdown();
            float fin = Time.realtimeSinceStartup + DelaiSortie;
            while (Reseau != null && Reseau.ShutdownInProgress && Time.realtimeSinceStartup < fin) await Task.Yield();
        }

        protected virtual void OnDestroy()
        {
            _ = Couper();
            if (Reseau != null) Destroy(Reseau.gameObject);
        }
    }
}
