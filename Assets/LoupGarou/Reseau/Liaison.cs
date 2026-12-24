using System;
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

        protected NetworkManager Reseau { get; private set; }
        protected ISession Session { get; set; }

        /// <summary>Une création ou une entrée est en cours.</summary>
        public bool EnCours { get; protected set; }

        /// <summary>Dernière erreur, en français, ou null.</summary>
        public string Erreur { get; protected set; }

        protected abstract void SurMessage(ulong expediteur, object message);
        protected abstract void SurDeconnexion(ulong connexion);

        protected async Task Preparer()
        {
            await ServicesUnity.Demarrer();
            if (this == null) throw new OperationCanceledException();
            if (Reseau != null) return;

            var objet = new GameObject("Réseau");
            var transport = objet.AddComponent<UnityTransport>();
            Reseau = objet.AddComponent<NetworkManager>();
            // Ni scène ni objet partagé : l'application n'échange que ses propres messages.
            Reseau.NetworkConfig = new NetworkConfig { NetworkTransport = transport, EnableSceneManagement = false };
            Reseau.OnServerStarted += Ecouter;
            Reseau.OnClientStarted += Ecouter;
            Reseau.OnClientDisconnectCallback += SurDeconnexion;
        }

        void Ecouter() => Reseau.CustomMessagingManager.RegisterNamedMessageHandler(Canal, Recevoir);

        void Recevoir(ulong expediteur, FastBufferReader lecteur)
        {
            int taille = lecteur.Length - lecteur.Position;
            if (taille <= 0 || taille > Messages.TailleMax) return;
            var octets = new byte[taille];
            lecteur.ReadBytesSafe(ref octets, taille);
            var message = Messages.Lire(octets);
            if (message != null) SurMessage(expediteur, message);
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
                try { await (session.IsHost ? session.AsHost().DeleteAsync() : session.LeaveAsync()); }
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
            while (Reseau != null && Reseau.ShutdownInProgress) await Task.Yield();
        }

        protected virtual void OnDestroy()
        {
            _ = Couper();
            if (Reseau != null) Destroy(Reseau.gameObject);
        }
    }
}
