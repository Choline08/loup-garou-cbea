using System.Collections.Generic;
using System.Linq;
using LoupGarou.Moteur;

namespace LoupGarou.MJ
{
    /// <summary>Une ligne du texte d'un réveil : lue à voix haute, ou faite en silence (affichée en italique).</summary>
    public readonly struct LigneDuReveil
    {
        public string Texte { get; }
        public bool VoixHaute { get; }

        public LigneDuReveil(string texte, bool voixHaute)
        {
            Texte = texte;
            VoixHaute = voixHaute;
        }

        public override string ToString() => Texte;
    }

    /// <summary>
    /// Ce que le MJ dit et ce qu'il fait à chaque réveil, textes validés par Coline. Rien de secret n'est à voix haute :
    /// ni pseudo, ni raison. Les phrases dites sont les mêmes si le rôle est bloqué, puni ou réveillé pour la forme ;
    /// seul le geste change, un « non » de la tête.
    /// </summary>
    public sealed class TextesDuReveil
    {
        readonly List<LigneDuReveil> lignes = new List<LigneDuReveil>();
        readonly Partie partie;
        readonly Nuit nuit;
        readonly EtapeReveil etape;
        readonly bool grandMechantLoupEnsuite, infecteEnsuite;
        readonly string refus;

        TextesDuReveil(Partie partie, EtapeReveil etape, IReadOnlyList<EtapeReveil> restantes)
        {
            this.partie = partie;
            this.etape = etape;
            nuit = partie.NuitEnCours;
            infecteEnsuite = restantes.Any(e => e != etape && e.Role.Id == IdsCartes.InfectePereDesLoups);
            grandMechantLoupEnsuite = restantes.Any(e => e != etape && e.Role.Id == IdsCartes.GrandMechantLoup);
            refus = Refus();
        }

        public static IReadOnlyList<LigneDuReveil> Pour(Partie partie, EtapeReveil etape, IReadOnlyList<EtapeReveil> restantes)
        {
            var t = new TextesDuReveil(partie, etape, restantes);
            t.Ecrire();
            return t.lignes;
        }

        void Dire(string texte) => lignes.Add(new LigneDuReveil(texte, true));

        /// <summary>Un geste ou un rappel. Sans objet quand le rôle ne peut rien faire.</summary>
        void Faire(string texte)
        {
            if (refus == null) lignes.Add(new LigneDuReveil(texte, false));
        }

        /// <summary>La demande au rôle, suivie de son nom pour le MJ et du « non » s'il ne peut rien faire.</summary>
        void Demander(string texte)
        {
            Dire(texte);
            string noms = string.Join(", ", etape.Joueurs);
            lignes.Add(new LigneDuReveil((etape.Joueurs.Count > 1 ? $"Joueurs réveillés : {noms}." : $"Joueur réveillé : {noms}.") + (refus == null ? "" : " " + refus), false));
        }

        string Refus()
        {
            // Le Fossoyeur entend toujours ses deux questions : voir la classe Fossoyeur.
            if (etape.Role.Id == IdsCartes.Fossoyeur) return null;
            string pourquoi = etape.Bloque ? "Bloqué par la Gourgandine"
                : !etape.PourLaForme ? null
                : etape.Role.Type == TypeCarte.Pouvoir && etape.Joueurs[0].SansPouvoir ? "Réveil pour la forme, pouvoir perdu avec la mort de l'Ancien"
                : etape.Role.Id == IdsCartes.Renard ? "Réveil pour la forme, flair perdu"
                : etape.Role.Id == IdsCartes.LoupBlanc ? "Réveil pour la forme, plus d'autre loup à attaquer"
                : etape.Role.Id == IdsCartes.GrandMechantLoup
                    ? partie.SecondReveilPerdu ? "Réveil pour la forme, un autre loup est éliminé" : "Réveil pour la forme, pas d'autre victime possible"
                : etape.Role.Id == IdsCartes.InfectePereDesLoups
                    ? partie.InfectionUtilisee ? "Réveil pour la forme, infection déjà utilisée"
                        : nuit.VictimeLoups == null ? "Réveil pour la forme, les loups n'ont désigné personne"
                        : "Réveil pour la forme, la victime est déjà un loup"
                : "Réveil pour la forme";
            return pourquoi == null ? null : pourquoi + " : fais non de la tête, il ne peut pas utiliser son pouvoir. Aucun choix à saisir.";
        }

        void Ecrire()
        {
            switch (etape.Role.Id)
            {
                case IdsCartes.Voleur:
                    Demander("Voleur, réveille-toi. Regarde les cartes et choisis si tu veux échanger la tienne.");
                    Faire("Envoie les cartes sur son téléphone, ou montre-les-lui, puis valide son choix.");
                    break;
                case IdsCartes.Cupidon:
                    Demander("Cupidon, réveille-toi. Désigne deux amoureux.");
                    Faire("Saisis-les, sans valider tout de suite.");
                    Dire("Rendors-toi. Je vais toucher l'épaule des deux amoureux.");
                    Faire("Fais le tour du cercle et touche-les.");
                    Dire("Amoureux, réveillez-vous et reconnaissez-vous. Rendormez-vous.");
                    return;
                case IdsCartes.ChienLoup:
                    Demander("Chien-loup, réveille-toi. Pouce levé pour être villageois, pouce baissé pour être Loup-Garou.");
                    Faire("Saisis son choix. S'il choisit les loups, il se réveille avec eux dès cette nuit.");
                    break;
                case IdsCartes.EnfantSauvage:
                    Demander("Enfant sauvage, réveille-toi. Désigne ton mentor.");
                    Faire("Saisis le mentor.");
                    break;
                case IdsCartes.JugeBegue:
                    Demander("Juge bègue, réveille-toi. Montre-moi ton signe secret.");
                    Faire("Retiens-le : s'il le refait pendant un vote, il y aura un second vote, une seule fois dans la partie.");
                    break;
                case IdsCartes.Fossoyeur:
                    // Les deux questions, puis « Rendors-toi. », sont affichées par l'écran au fur et à mesure.
                    Demander("Fossoyeur, réveille-toi.");
                    Faire("Il répond par gestes. Ne nomme jamais un pouvoir à voix haute.");
                    return;
                case IdsCartes.Gourgandine:
                    Demander("Gourgandine, réveille-toi. Désigne la personne chez qui tu passes la nuit.");
                    if (partie.DerniereCibleGourgandine != null) Faire($"Pas {partie.DerniereCibleGourgandine} : même choix que la nuit dernière.");
                    Dire("Rendors-toi.");
                    Faire("Touche l'épaule du joueur choisi, qui garde les yeux fermés : il sait ainsi qu'il est bloqué.");
                    return;
                case IdsCartes.Voyante:
                    Demander("Voyante, réveille-toi. Désigne le joueur dont tu veux voir une carte.");
                    Faire("Saisis ce joueur, puis montre-lui la carte affichée sur ton écran.");
                    break;
                case IdsCartes.Renard:
                    Demander("Renard, réveille-toi. Désigne le joueur que tu veux flairer.");
                    Faire("Il peut passer son tour. S'il n'y a aucun loup parmi ce joueur et ses deux voisins, il perd son flair.");
                    break;
                case IdsCartes.LoupGarou:
                    Demander("Loups-Garous, réveillez-vous et désignez votre victime.");
                    PetiteFille();
                    if (!infecteEnsuite && !grandMechantLoupEnsuite) Dire("Rendormez-vous.");
                    return;
                case IdsCartes.InfectePereDesLoups:
                    Demander("Infecte père des loups, souhaites-tu infecter la victime ?");
                    Faire($"Les loups sont encore éveillés. Victime : {nuit.VictimeLoups}. Il répond par un geste, une seule fois dans la partie.");
                    if (!grandMechantLoupEnsuite) Dire("Loups-Garous, rendormez-vous.");
                    return;
                case IdsCartes.GrandMechantLoup:
                    Dire("Loups-Garous, rendormez-vous.");
                    Demander("Grand méchant loup, reste éveillé et désigne une autre victime.");
                    Faire("Il peut refuser. Ni un loup, ni la victime déjà choisie.");
                    break;
                case IdsCartes.LoupBlanc:
                    Demander("Loup blanc, réveille-toi. Souhaites-tu attaquer un autre loup ?");
                    Faire("S'il fait oui, il le désigne.");
                    break;
                case IdsCartes.Salvateur:
                    Demander("Salvateur, réveille-toi. Désigne le joueur que tu protèges cette nuit.");
                    if (partie.DernierProtege != null) Faire($"Pas {partie.DernierProtege} : même choix que la nuit dernière.");
                    break;
                case IdsCartes.Sorciere:
                    Sorciere();
                    break;
                case IdsCartes.Corbeau:
                    Demander("Corbeau, réveille-toi. Désigne le joueur qui aura deux voix contre lui.");
                    break;
                case IdsCartes.Soeur:
                    Demander("Sœurs, réveillez-vous et reconnaissez-vous.");
                    Dire("Rendormez-vous.");
                    return;
                case IdsCartes.MontreurOurs:
                    Demander("Montreur d'ours, réveille-toi.");
                    Faire("Rien à demander ni à saisir. L'application dira au matin si l'ours grogne.");
                    break;
                case IdsCartes.Necromancien:
                    Demander("Nécromancien, réveille-toi. Que les morts ouvrent les yeux. Pose-leur tes questions.");
                    Faire($"Ils répondent par gestes : {string.Join(", ", partie.Joueurs.Where(j => !j.EstEnJeu))}.");
                    Dire("Les morts, rendormez-vous. Nécromancien, rendors-toi.");
                    return;
                default:
                    Demander($"{etape.Role.Nom}, réveille-toi.");
                    Faire("L'application ne gère pas d'action pour cette carte.");
                    break;
            }
            Dire("Rendors-toi.");
        }

        void Sorciere()
        {
            Demander("Sorcière, réveille-toi. Voici la victime de cette nuit.");
            var victimes = nuit.VictimesASauver;
            Faire((victimes.Count == 0 ? "Les loups n'ont désigné personne : fais non de la tête."
                    : victimes.Count == 1 ? $"Montre-la du doigt : {victimes[0]}."
                    : $"Montre-les du doigt : {string.Join(" et ", victimes)}. Elle ne peut en sauver qu'une.")
                + (nuit.Infection ? " Ne signale pas l'infection." : ""));
            Dire("Souhaites-tu utiliser ta potion de vie ?");
            Faire(partie.PotionVieUtilisee ? "Déjà utilisée : fais non de la tête." : "Disponible.");
            Dire("Souhaites-tu utiliser ta potion de mort ?");
            Faire(partie.PotionMortUtilisee ? "Déjà utilisée : fais non de la tête." : "Disponible.");
        }

        /// <summary>Elle n'est jamais appelée : le MJ sait seulement qui a le droit d'espionner les loups.</summary>
        void PetiteFille()
        {
            var espionne = partie.JoueurAvecCarte(IdsCartes.PetiteFille);
            if (espionne == null || espionne.EstLoup) return;
            string qui = espionne.ADeterre(IdsCartes.PetiteFille) ? $"{espionne}, qui a déterré la Petite fille," : $"La Petite fille ({espionne})";
            Faire(nuit.CibleGourgandine == espionne
                ? $"{qui} ne peut pas espionner cette nuit, à cause de la Gourgandine. N'en parle pas."
                : $"{qui} peut entrouvrir les yeux. Si les loups s'en aperçoivent, ils peuvent choisir ce joueur. N'en parle pas.");
        }
    }
}
