using System;
using System.Collections.Generic;
using System.Linq;
using LoupGarou.MJ;
using LoupGarou.Moteur;

namespace LoupGarou.Salon
{
    /// <summary>Un joueur entré dans la salle avec son téléphone.</summary>
    public sealed class JoueurSalon
    {
        /// <summary>
        /// Clé secrète du téléphone. Elle permet de retrouver sa place après une coupure.
        /// Elle n'est jamais envoyée aux autres joueurs.
        /// </summary>
        public string Jeton { get; internal set; }

        public string Pseudo { get; internal set; }

        /// <summary>Numéro de connexion réseau, ou null si le téléphone est déconnecté.</summary>
        public ulong? Connexion { get; internal set; }

        public bool EstConnecte => Connexion.HasValue;

        /// <summary>Le MJ accepte que ce joueur revienne depuis un autre téléphone.</summary>
        public bool RepriseAutorisee { get; internal set; }

        public override string ToString() => Pseudo;
    }

    public sealed class ReponseEntree
    {
        public JoueurSalon Joueur { get; }
        public string Refus { get; }

        /// <summary>Ancienne connexion du même téléphone, à couper car elle est remplacée.</summary>
        public ulong? ConnexionRemplacee { get; }

        public bool Accepte => Joueur != null;

        ReponseEntree(JoueurSalon joueur, string refus, ulong? remplacee)
        {
            Joueur = joueur;
            Refus = refus;
            ConnexionRemplacee = remplacee;
        }

        internal static ReponseEntree Oui(JoueurSalon j, ulong? remplacee = null) => new ReponseEntree(j, null, remplacee);
        internal static ReponseEntree Non(string raison) => new ReponseEntree(null, raison, null);
    }

    /// <summary>
    /// La salle tenue par l'appareil du MJ : qui est entré, avec quel pseudo, et qui est connecté.
    /// Les pseudos sont recopiés dans la préparation de la partie, où le MJ règle l'ordre des places.
    /// Aucune dépendance à Unity ni au réseau.
    /// </summary>
    public sealed class SalleAttente
    {
        public const int LongueurPseudoMax = 20;
        const int LongueurJetonMax = 64;

        readonly List<JoueurSalon> joueurs = new List<JoueurSalon>();

        public IReadOnlyList<JoueurSalon> Joueurs => joueurs;
        public PreparationPartie Preparation { get; private set; }

        /// <summary>Vrai quand les cartes sont distribuées : plus aucun nouveau joueur n'entre.</summary>
        public bool PartieLancee { get; private set; }

        public SalleAttente(PreparationPartie preparation)
        {
            Preparation = preparation ?? throw new ArgumentNullException(nameof(preparation));
        }

        // ------------------------------------------------------------------
        // Entrées et sorties

        /// <summary>Un téléphone demande à entrer, ou à revenir après une coupure.</summary>
        public ReponseEntree Entrer(ulong connexion, string jeton, string pseudo)
        {
            if (string.IsNullOrEmpty(jeton) || jeton.Length > LongueurJetonMax)
                return ReponseEntree.Non("Demande illisible. Mets l'application à jour, puis réessaie.");
            if (joueurs.Any(j => j.Connexion == connexion && j.Jeton != jeton))
                return ReponseEntree.Non("Ce téléphone est déjà dans la salle.");

            pseudo = NettoyerPseudo(pseudo);
            var connu = joueurs.FirstOrDefault(j => j.Jeton == jeton);
            if (connu != null) return Revenir(connu, connexion, pseudo);

            if (pseudo.Length == 0) return ReponseEntree.Non("Choisis un pseudo.");

            var place = joueurs.FirstOrDefault(j => MemePseudo(j.Pseudo, pseudo));
            if (place != null && place.RepriseAutorisee && !place.EstConnecte)
            {
                place.Jeton = jeton;
                return Revenir(place, connexion, pseudo);
            }

            if (PartieLancee) return ReponseEntree.Non("La partie a déjà commencé.");
            if (PseudoPris(pseudo, null)) return ReponseEntree.Non($"Le pseudo « {pseudo} » est déjà pris.");
            if (Preparation.Pseudos.Count >= Partie.JoueursMax)
                return ReponseEntree.Non($"La salle est complète ({Partie.JoueursMax} joueurs).");

            var nouveau = new JoueurSalon { Jeton = jeton, Pseudo = pseudo, Connexion = connexion };
            joueurs.Add(nouveau);
            Preparation.AjouterJoueur(pseudo);
            return ReponseEntree.Oui(nouveau);
        }

        ReponseEntree Revenir(JoueurSalon joueur, ulong connexion, string pseudo)
        {
            // Avant la distribution, revenir avec un autre pseudo renomme le joueur.
            // Ensuite, il garde le pseudo sous lequel il a reçu ses cartes.
            if (!PartieLancee && pseudo.Length > 0 && pseudo != joueur.Pseudo)
            {
                if (PseudoPris(pseudo, joueur)) return ReponseEntree.Non($"Le pseudo « {pseudo} » est déjà pris.");
                int place = Preparation.Pseudos.IndexOf(joueur.Pseudo);
                if (place >= 0) Preparation.Pseudos[place] = pseudo;
                joueur.Pseudo = pseudo;
            }

            ulong? remplacee = joueur.Connexion != connexion ? joueur.Connexion : null;
            joueur.Connexion = connexion;
            joueur.RepriseAutorisee = false;
            return ReponseEntree.Oui(joueur, remplacee);
        }

        /// <summary>Un téléphone s'est déconnecté. Le joueur garde sa place.</summary>
        public void Deconnecter(ulong connexion)
        {
            var joueur = joueurs.FirstOrDefault(j => j.Connexion == connexion);
            if (joueur == null) return;
            joueur.Connexion = null;
        }

        /// <summary>La salle réseau est fermée : tout le monde est déconnecté, les places restent.</summary>
        public void ToutDeconnecter()
        {
            foreach (var j in joueurs) j.Connexion = null;
        }

        /// <summary>Le MJ retire un joueur avant la distribution. Renvoie sa connexion, à couper.</summary>
        public ulong? Retirer(string pseudo)
        {
            if (PartieLancee) return null;
            Preparation.Pseudos.Remove(pseudo);
            var joueur = Trouver(pseudo);
            if (joueur == null) return null;
            joueurs.Remove(joueur);
            return joueur.Connexion;
        }

        /// <summary>
        /// Le MJ laisse un joueur déconnecté revenir depuis un autre téléphone, avec le même pseudo.
        /// Sans cet accord, connaître le pseudo de quelqu'un ne suffit pas pour prendre sa place.
        /// </summary>
        public void AutoriserReprise(JoueurSalon joueur)
        {
            if (joueur.EstConnecte) return;
            joueur.RepriseAutorisee = true;
        }

        /// <summary>
        /// Remet les joueurs d'une salle sauvegardée, tous déconnectés. Leur téléphone a gardé son jeton : chacun
        /// retrouve sa place tout seul.
        /// </summary>
        internal void Remettre(IEnumerable<(string jeton, string pseudo, bool reprise)> anciens, bool partieLancee)
        {
            joueurs.Clear();
            foreach (var (jeton, pseudo, reprise) in anciens)
                joueurs.Add(new JoueurSalon { Jeton = jeton, Pseudo = pseudo, RepriseAutorisee = reprise });
            PartieLancee = partieLancee;
        }

        // ------------------------------------------------------------------
        // Déroulé

        public void LancerPartie() => PartieLancee = true;

        /// <summary>Retour à la préparation : les joueurs restent dans la salle.</summary>
        public void RevenirALaPreparation() => PartieLancee = false;

        /// <summary>Change la préparation en gardant les joueurs de la salle en tête de liste.</summary>
        public void ChangerPreparation(PreparationPartie preparation)
        {
            Preparation = preparation ?? throw new ArgumentNullException(nameof(preparation));
            int place = 0;
            foreach (var j in joueurs)
            {
                preparation.Pseudos.RemoveAll(p => MemePseudo(p, j.Pseudo));
                preparation.Pseudos.Insert(place++, j.Pseudo);
            }
        }

        /// <summary>Le joueur dont le téléphone utilise cette connexion, ou null.</summary>
        public JoueurSalon ParConnexion(ulong connexion) => joueurs.FirstOrDefault(j => j.Connexion == connexion);

        public JoueurSalon Trouver(string pseudo) => joueurs.FirstOrDefault(j => MemePseudo(j.Pseudo, pseudo));

        /// <summary>Ce que l'on peut dire à tous les joueurs : les pseudos, et rien sur les cartes.</summary>
        public EtatSalle EtatPour(JoueurSalon joueur) =>
            new EtatSalle(joueur.Pseudo, PartieLancee, Preparation.Pseudos);

        // ------------------------------------------------------------------
        // Pseudos

        /// <summary>Retire les espaces en trop et les caractères invisibles, et coupe à 20 caractères.</summary>
        public static string NettoyerPseudo(string pseudo)
        {
            var visibles = new string((pseudo ?? "").Select(c => char.IsWhiteSpace(c) ? ' ' : c)
                                                    .Where(c => !char.IsControl(c)).ToArray());
            var propre = string.Join(" ", visibles.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
            if (propre.Length <= LongueurPseudoMax) return propre;
            // Ne pas couper un emoji en deux.
            int fin = char.IsHighSurrogate(propre[LongueurPseudoMax - 1]) ? LongueurPseudoMax - 1 : LongueurPseudoMax;
            return propre.Substring(0, fin).TrimEnd();
        }

        /// <summary>Le code tel que Unity l'attend : sans espace ni tiret, en majuscules.</summary>
        public static string NettoyerCode(string code) =>
            new string((code ?? "").Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

        static bool MemePseudo(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        /// <summary>Compare aussi aux joueurs que le MJ a ajoutés à la main.</summary>
        bool PseudoPris(string pseudo, JoueurSalon saufLui) =>
            Preparation.Pseudos.Any(p => MemePseudo(p, pseudo) && (saufLui == null || !MemePseudo(p, saufLui.Pseudo)));
    }
}
