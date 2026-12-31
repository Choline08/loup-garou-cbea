using System.Linq;
using LoupGarou.Moteur;

namespace LoupGarou.MJ
{
    /// <summary>
    /// Le réveil du Fossoyeur, une seule fois par nuit : deux questions, toujours les mêmes et dans le même ordre, pour que
    /// la table n'apprenne rien. Il répond par gestes et le MJ ne nomme jamais le pouvoir à voix haute.
    /// </summary>
    public static class Fossoyeur
    {
        public const string QuestionPrendre = "Souhaites-tu prendre un pouvoir cette nuit ?";
        public const string QuestionUtiliser = "Souhaites-tu utiliser ton pouvoir ?";

        /// <summary>Ce que le MJ sait, seul, en posant la première question.</summary>
        public static string AidePrendre(Partie partie, Joueur f) =>
            f.SansPouvoir ? "Puni par la mort de l'Ancien : fais non de la tête et passe à la suite."
            : f.PouvoirDeterre != null ? "Il a déjà pris son pouvoir : fais non de la tête et passe à la suite."
            : partie.PouvoirsADeterrer.Count == 0 ? "Aucun pouvoir à prendre pour l'instant : fais non de la tête et passe à la suite."
            : null;

        /// <summary>Ce que le Fossoyeur désigne en utilisant ce pouvoir : un joueur, ou rien.</summary>
        public static bool DesigneUnJoueur(Partie partie, DefinitionCarte pouvoir)
        {
            switch (pouvoir?.Id)
            {
                case IdsCartes.Voyante:
                case IdsCartes.Salvateur:
                case IdsCartes.Corbeau:
                case IdsCartes.Gourgandine: return true;
                case IdsCartes.Renard: return !partie.FlairPerdu;
                case IdsCartes.Sorciere: return !partie.PotionMortUtilisee;
                default: return false;
            }
        }

        /// <summary>Le geste que le MJ fait en silence, et ce que le Fossoyeur répond.</summary>
        public static string AMimer(Partie partie, Joueur f)
        {
            if (f.SansPouvoir) return "Rien à mimer : puni par la mort de l'Ancien, il n'a plus de pouvoir. Fais non de la tête.";
            switch (f.PouvoirDeterre?.Id)
            {
                case null: return "Rien à mimer : il n'a aucun pouvoir. Fais non de la tête.";
                case IdsCartes.Voyante: return "Montre tes yeux, puis les joueurs. Il désigne celui dont il veut voir la carte.";
                case IdsCartes.Salvateur:
                    return "Croise les bras devant toi, comme un bouclier. Il désigne le joueur à protéger" +
                           (partie.DernierProtege != null ? $", mais pas {partie.DernierProtege}." : ".");
                case IdsCartes.Corbeau: return "Bats des ailes avec les mains. Il désigne le joueur qui aura deux voix contre lui.";
                case IdsCartes.Gourgandine:
                    return "Pose ta joue sur tes mains, comme pour dormir. Il désigne le joueur à bloquer" +
                           (partie.DerniereCibleGourgandine != null ? $", mais pas {partie.DerniereCibleGourgandine}." : ".") +
                           " Touche ensuite l'épaule de ce joueur, qui garde les yeux fermés.";
                case IdsCartes.Renard:
                    return partie.FlairPerdu ? "Rien à mimer : le flair est perdu. Fais non de la tête."
                        : "Touche ton nez. Il désigne un joueur à flairer avec ses deux voisins.";
                case IdsCartes.Sorciere:
                    return partie.PotionMortUtilisee ? "Rien à mimer : la potion de mort a déjà servi, et il n'a pas droit à la potion de vie. Fais non de la tête."
                        : "Fais semblant de verser une fiole, pouce vers le bas : potion de mort seulement. Il désigne sa victime.";
                case IdsCartes.JugeBegue:
                    return partie.JugeBegueAUtiliseSonPouvoir ? "Rien à mimer : le second vote a déjà servi. Fais non de la tête."
                        : "Bouge la main, puis montre-le : il te fait son signe secret. S'il le refait pendant un vote, il y en aura un second.";
                case IdsCartes.Necromancien:
                    var morts = partie.Joueurs.Where(j => !j.EstEnJeu).ToList();
                    return morts.Count == 0 ? "Rien à mimer : il n'y a encore aucun mort. Fais non de la tête."
                        : $"Montre les morts : {string.Join(", ", morts)}. Il leur pose ses questions, ils répondent par gestes.";
                case IdsCartes.PetiteFille: return "Écarte les doigts devant tes yeux : il pourra espionner pendant le tour des loups.";
                default: return "Rien à mimer : ce pouvoir agit tout seul.";
            }
        }

        /// <summary>Le texte du pouvoir, tel que le Fossoyeur peut s'en servir.</summary>
        public static string Texte(DefinitionCarte pouvoir) =>
            pouvoir.Id == IdsCartes.Sorciere ? "Pour toi, la potion de mort seulement, si elle n'a pas encore servi." : pouvoir.Texte;
    }
}
