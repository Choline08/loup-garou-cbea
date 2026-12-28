using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace LoupGarou.Reseau
{
    /// <summary>Démarrage des services Unity, clé secrète du téléphone et messages d'erreur en français.</summary>
    static class ServicesUnity
    {
        const string CleJeton = "LoupGarou.Jeton";

        /// <summary>Connexion anonyme : aucun compte à créer pour les joueurs.</summary>
        public static async Task Demarrer()
        {
            if (string.IsNullOrEmpty(Application.cloudProjectId))
                throw new ErreurReseau("Le projet Unity n'est pas relié à Unity Cloud (menu Edit > Project Settings > Services).");

            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                var options = new InitializationOptions();
                options.SetProfile(Profil());
                await UnityServices.InitializeAsync(options);
            }
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        /// <summary>
        /// Dans l'éditeur, chaque fenêtre de joueur virtuel a son propre dossier : on en tire un profil
        /// différent, sinon toutes les fenêtres seraient la même personne.
        /// </summary>
        static string Profil() =>
            Application.isEditor ? "editeur" + Hash128.Compute(Application.dataPath).ToString().Substring(0, 12) : "joueur";

        /// <summary>Clé tirée au hasard une fois, puis gardée sur le téléphone.</summary>
        public static string Jeton()
        {
            string cle = CleJeton + "." + Profil();
            var jeton = PlayerPrefs.GetString(cle, "");
            if (jeton.Length > 0) return jeton;
            jeton = Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(cle, jeton);
            PlayerPrefs.Save();
            return jeton;
        }

        public static string Expliquer(Exception e)
        {
            switch (e)
            {
                case ErreurReseau _:
                    return e.Message;
                case SessionException s:
                    switch (s.Error)
                    {
                        case SessionError.SessionNotFound:
                        case SessionError.SessionDeleted:
                        case SessionError.InvalidSessionIdentifier:
                        case SessionError.InvalidParameter:
                            return "Aucune partie avec ce code. Vérifie le code auprès du MJ.";
                        case SessionError.RateLimitExceeded:
                            return "Trop d'essais à la suite. Attends quelques secondes, puis réessaie.";
                        case SessionError.NetworkManagerStartFailed:
                        case SessionError.NetworkSetupFailed:
                            return "La partie existe, mais la liaison avec l'appareil du MJ a échoué. Réessaie.";
                        default:
                            return $"La connexion a échoué ({s.Error}). Réessaie.";
                    }
                case ServicesInitializationException _ when Application.isEditor && e.ToString().Contains("Unity.Services.Analytics"):
                    // Analytics garde un objet détruit d'un Play à l'autre quand Unity ne recharge pas le code.
                    return "Le paquet Analytics de Unity empêche la connexion. Il ne sert pas au jeu : retire-le dans " +
                           "Window > Package Management > Package Manager, puis relance Play.";
                case ServicesInitializationException _:
                    return "Les services Unity n'ont pas démarré. Ferme l'application, rouvre-la, puis réessaie.";
                case AuthenticationException _:
                case RequestFailedException _:
                    return "Impossible de joindre les services Unity. Vérifie la connexion Internet, puis réessaie.";
                default:
                    return "La connexion a échoué. Réessaie.";
            }
        }
    }

    /// <summary>Erreur dont le texte peut être montré tel quel.</summary>
    sealed class ErreurReseau : Exception
    {
        public ErreurReseau(string message) : base(message) { }
    }
}
