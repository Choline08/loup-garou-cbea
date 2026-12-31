using System;
using System.Collections.Generic;
using System.Linq;
using LoupGarou.MJ;
using LoupGarou.Moteur;

namespace LoupGarou.Salon
{
    /// <summary>Ce que le téléphone du joueur doit afficher en ce moment.</summary>
    public enum MomentPartie : byte { Distribution, Nuit, Jour, Vote, Fin }

    /// <summary>Une carte du joueur, telle qu'elle est envoyée sur son téléphone.</summary>
    public sealed class CarteJoueur
    {
        /// <summary>Identifiant de la carte (pour retrouver son image à l'étape « visuels »).</summary>
        public string Id { get; }

        /// <summary>« Race », « Pouvoir », ou « Carte » en variante classique.</summary>
        public string Etiquette { get; }

        public string Nom { get; }
        public string Texte { get; }

        /// <summary>Une carte perdue est face visible pour tout le monde.</summary>
        public bool Perdue { get; }

        /// <summary>Le Villageois-villageois a deux faces identiques : sa carte n'est jamais de dos.</summary>
        public bool ToujoursVisible => Id == IdsCartes.VillageoisVillageois;

        public CarteJoueur(string id, string etiquette, string nom, string texte, bool perdue)
        {
            Id = id ?? "";
            Etiquette = etiquette ?? "";
            Nom = nom ?? "";
            Texte = texte ?? "";
            Perdue = perdue;
        }

        internal static CarteJoueur De(DefinitionCarte c, Variante variante, bool perdue = false, bool avecTexte = true) => new CarteJoueur(
            c.Id,
            variante == Variante.Classique ? "Carte" : c.Type == TypeCarte.Race ? "Race" : "Pouvoir",
            c.Nom, avecTexte ? c.Texte : "", perdue);
    }

    /// <summary>La réponse au rôle réveillé, affichée la nuit sur son seul téléphone : ce que le Renard a flairé.</summary>
    public sealed class ReponseNuit
    {
        public string Titre { get; }
        public string Texte { get; }

        public ReponseNuit(string titre, string texte) { Titre = titre ?? ""; Texte = texte ?? ""; }

        /// <summary>Null si ce joueur n'attend pas de réponse en ce moment.</summary>
        public static ReponseNuit Pour(PiloteMJ pilote, Joueur joueur)
        {
            var f = pilote.ReponseAuRenard;
            if (f == null || f.Renard != joueur) return null;
            return f.Loup
                ? new ReponseNuit("Tu as flairé un loup", $"Il y a au moins un loup parmi {f.Cible} et ses deux voisins.")
                : new ReponseNuit("Tu perds ton flair", $"Il n'y a aucun loup parmi {f.Cible} et ses deux voisins.");
        }
    }

    /// <summary>
    /// Envoyé par le MJ à un seul joueur : ses propres cartes et ses informations privées.
    /// La nuit, le message ne contient rien d'autre que « c'est la nuit », sauf pour le Voleur
    /// et le Fossoyeur pendant qu'ils choisissent leur carte, et pour le Renard quand le MJ lui répond.
    /// </summary>
    public sealed class EtatJoueur
    {
        public MomentPartie Moment { get; }

        /// <summary>CBEA : Race puis Pouvoir. Classique : une seule carte.</summary>
        public IReadOnlyList<CarteJoueur> Cartes { get; }

        /// <summary>Amoureux, mentor, sœur, potions utilisées… : des phrases prêtes à afficher, connues de ce joueur seul.</summary>
        public IReadOnlyList<string> Notes { get; }

        /// <summary>« Bruno est Villageois-villageois », le même texte pour tous. Vide si personne ne l'est.</summary>
        public string Connu { get; }

        public bool EstMaire { get; }
        public bool NeVotePlus { get; }

        /// <summary>Le vote ouvert dans l'application, ou null si ce joueur n'a pas à voter.</summary>
        public ScrutinJoueur Scrutin { get; }

        /// <summary>Le nombre de voix du dernier vote, si cette partie le montre, ou null.</summary>
        public ResultatJoueur Resultat { get; }

        /// <summary>Les cartes que le Voleur ou le Fossoyeur peut prendre. Null pour tous les autres, et hors de son tour.</summary>
        public OffreCartes Offre { get; }

        /// <summary>Ce que le Renard vient de flairer. Null pour tous les autres, et hors de son tour.</summary>
        public ReponseNuit Reponse { get; }

        /// <summary>
        /// Numéro de la dernière annonce faite au village (0 avant la première). Le même pour tous : le
        /// téléphone signale que « Mes notes » a pu changer, sans que cela désigne quelqu'un.
        /// </summary>
        public int Annonce { get; }

        /// <summary>Le vainqueur et toutes les cartes, une fois que le MJ les a montrés. Null avant.</summary>
        public FinPartie Fin { get; }

        public int Vies => Cartes.Count(c => !c.Perdue);

        public EtatJoueur(MomentPartie moment, IEnumerable<CarteJoueur> cartes = null, IEnumerable<string> notes = null,
            bool estMaire = false, bool neVotePlus = false, ScrutinJoueur scrutin = null,
            ResultatJoueur resultat = null, OffreCartes offre = null, int annonce = 0, FinPartie fin = null,
            string connu = null, ReponseNuit reponse = null)
        {
            Moment = moment;
            Cartes = (cartes ?? Enumerable.Empty<CarteJoueur>()).ToList();
            Notes = (notes ?? Enumerable.Empty<string>()).ToList();
            EstMaire = estMaire;
            NeVotePlus = neVotePlus;
            Scrutin = scrutin;
            Resultat = resultat;
            Offre = offre;
            Annonce = annonce;
            Fin = fin;
            Connu = connu ?? "";
            Reponse = reponse;
        }

        /// <summary>
        /// Prépare, sur l'appareil du MJ, ce que ce joueur a le droit de voir. Null si ce pseudo ne joue pas.
        /// </summary>
        public static EtatJoueur Pour(PiloteMJ pilote, string pseudo)
        {
            var partie = pilote.Partie;
            var joueur = partie.Joueurs.FirstOrDefault(j => string.Equals(j.Pseudo, pseudo, StringComparison.OrdinalIgnoreCase));
            if (joueur == null) return null;

            var moment = MomentDe(pilote);
            if (moment == MomentPartie.Nuit)
                return new EtatJoueur(moment, offre: OffreCartes.Pour(pilote, joueur), reponse: ReponseNuit.Pour(pilote, joueur));

            // Les cartes se perdent dans l'ordre Pouvoir puis Race ; à l'écran, la Race vient en premier.
            var cartes = joueur.Cartes.OrderBy(c => c.Definition.Type)
                .Select(c => CarteJoueur.De(c.Definition, partie.Variante, c.Perdue));

            // Les liens se découvrent pendant la première nuit : rien à dire à la distribution.
            var notes = moment == MomentPartie.Distribution ? new List<string>() : NotesDe(partie, joueur);
            return new EtatJoueur(moment, cartes, notes, partie.Maire == joueur, !joueur.PeutVoter,
                ScrutinJoueur.Pour(pilote, joueur), ResultatJoueur.Pour(pilote), annonce: pilote.NumeroAnnonce, fin: FinPartie.Pour(pilote),
                connu: ConnuDeTous(partie));
        }

        static string ConnuDeTous(Partie partie)
        {
            var j = partie.JoueurAvecCarte(IdsCartes.VillageoisVillageois);
            return j == null ? null : $"{j} est Villageois-villageois";
        }

        static MomentPartie MomentDe(PiloteMJ pilote)
        {
            if (!pilote.DistributionTerminee) return MomentPartie.Distribution;
            switch (pilote.Phase)
            {
                // À l'aube, le MJ vérifie encore les pertes : le village dort toujours.
                case Phase.Nuit:
                case Phase.Aube: return MomentPartie.Nuit;
                case Phase.Fin: return MomentPartie.Fin;
                default: return pilote.VoteAnnonce ? MomentPartie.Vote : MomentPartie.Jour;
            }
        }

        static List<string> NotesDe(Partie partie, Joueur joueur)
        {
            var notes = new List<string>();
            var aime = partie.AmoureuxDe(joueur);
            if (aime != null) notes.Add($"Ton amoureux : {aime}.");
            if (joueur.Cartes.Any(EstSoeur))
                foreach (var s in partie.Joueurs.Where(j => j != joueur && j.Cartes.Any(EstSoeur)))
                    notes.Add($"Ta sœur : {s}.");
            if (partie.EnfantSauvage == joueur && partie.Mentor != null)
            {
                notes.Add($"Ton mentor : {partie.Mentor}.");
                if (joueur.EstDevenuLoup && partie.VictimeInfectee != joueur) notes.Add("Ton mentor est éliminé : tu fais maintenant partie des Loups-Garous.");
            }

            if (joueur.ChoisitLoup != null)
                notes.Add(joueur.ChoisitLoup == true ? "Tu as choisi d'être un Loup-Garou." : "Tu as choisi d'être un simple villageois.");
            if (partie.VictimeInfectee == joueur)
                notes.Add("Tu as été infecté : tu fais maintenant partie des Loups-Garous et tu gagnes avec eux.");
            if (joueur.AEncore(IdsCartes.InfectePereDesLoups))
                notes.Add($"Infection : {(partie.InfectionUtilisee ? "déjà utilisée" : "encore disponible")}.");

            // Rappels de pouvoir : seulement tant que le joueur peut s'en servir.
            if (partie.PouvoirsEteints)
                notes.Add("L'Ancien a été tué par le village : " + (joueur.Pouvoir?.Perdue != false ? "les villageois ont perdu leurs pouvoirs."
                    : joueur.SansPouvoir ? "les villageois, dont toi, ont perdu leurs pouvoirs."
                    : "les villageois ont perdu leurs pouvoirs, mais tu gardes le tien."));
            if (!joueur.SansPouvoir && joueur.PouvoirDeterre != null && joueur.AEncore(IdsCartes.Fossoyeur))
                notes.Add($"Tu as déterré {joueur.PouvoirDeterre.Nom} : {Fossoyeur.Texte(joueur.PouvoirDeterre)}");
            if (partie.JoueurAvecCarte(IdsCartes.Renard) == joueur && partie.FlairPerdu) notes.Add("Tu as perdu ton flair.");
            if (partie.JoueurAvecCarte(IdsCartes.Sorciere) == joueur)
            {
                if (!joueur.ADeterre(IdsCartes.Sorciere)) notes.Add($"Potion de vie : {(partie.PotionVieUtilisee ? "déjà utilisée" : "encore disponible")}.");
                notes.Add($"Potion de mort : {(partie.PotionMortUtilisee ? "déjà utilisée" : "encore disponible")}.");
            }
            if (partie.JoueurAvecCarte(IdsCartes.Salvateur) == joueur && partie.DernierProtege != null)
                notes.Add($"Dernier joueur protégé : {partie.DernierProtege}. Tu ne peux pas le protéger la nuit prochaine.");
            if (partie.JoueurAvecCarte(IdsCartes.Gourgandine) == joueur && partie.DerniereCibleGourgandine != null)
                notes.Add($"Dernière cible : {partie.DerniereCibleGourgandine}. Tu ne peux pas choisir ce joueur la nuit prochaine.");
            if (partie.JoueurAvecCarte(IdsCartes.Corbeau) == joueur && partie.MarqueCorbeau != null)
                notes.Add($"Cette nuit, tu as désigné {partie.MarqueCorbeau} : deux voix en plus au vote.");
            if (partie.JoueurAvecCarte(IdsCartes.JugeBegue) == joueur)
                notes.Add($"Second vote : {(partie.JugeBegueAUtiliseSonPouvoir ? "déjà demandé." : "encore disponible. Refais ton signe au MJ pendant un vote.")}");
            foreach (var v in partie.Visions.Where(v => v.Voyante == joueur))
                notes.Add($"Nuit {v.Nuit}, tu as vu la carte de {v.Cible} : {v.Carte.Nom}.");
            foreach (var f in partie.Flairs.Where(f => f.Renard == joueur))
                notes.Add($"Nuit {f.Nuit}, autour de {f.Cible} : {(f.Loup ? "au moins un loup" : "aucun loup")}.");
            return notes;
        }

        static bool EstSoeur(Carte c) => c.Definition.Id == IdsCartes.Soeur;
    }

    /// <summary>
    /// Sur le téléphone du joueur : quelles cartes sont retournées. Tout est caché au départ ;
    /// toucher révèle, retoucher cache.
    /// </summary>
    public sealed class CartesEnMain
    {
        readonly HashSet<int> revelees = new HashSet<int>();

        /// <summary>Les informations privées se cachent et se révèlent comme une carte.</summary>
        public bool NotesVisibles { get; private set; }

        /// <summary>
        /// Une pastille sur « Mes notes » après chaque annonce, chez tous les joueurs, jusqu'à ce qu'ils les
        /// ouvrent : elle prévient par exemple l'Enfant sauvage devenu loup, sans le trahir.
        /// </summary>
        public bool NotesARelire => Etat != null && Etat.Annonce > annonceLue;
        int annonceLue;

        /// <summary>
        /// Le cadenas du joueur : fermé, toucher une carte ne la retourne plus. Il reste comme le joueur l'a
        /// laissé, même après une nuit, un vote ou une coupure de connexion.
        /// </summary>
        public bool Verrouille { get; private set; }

        public EtatJoueur Etat { get; private set; }

        /// <summary>À appeler avec le dernier état reçu du MJ (null si aucune partie n'est en cours).</summary>
        public void Actualiser(EtatJoueur etat)
        {
            if (ReferenceEquals(etat, Etat)) return;
            Etat = etat;
            if (etat == null) annonceLue = 0; // la prochaine partie recommence à zéro
            if (etat == null || etat.Moment == MomentPartie.Nuit) ToutCacher();
            // Si le MJ rend une carte perdue, elle doit revenir face cachée.
            else revelees.RemoveWhere(i => i >= etat.Cartes.Count || etat.Cartes[i].Perdue);
        }

        /// <summary>Ferme ou ouvre le cadenas. En le fermant, les cartes encore secrètes se recachent.</summary>
        public void ToucherCadenas()
        {
            Verrouille = !Verrouille;
            if (Verrouille) revelees.Clear();
        }

        public void Toucher(int carte)
        {
            if (Verrouille || Etat == null || carte < 0 || carte >= Etat.Cartes.Count || Etat.Cartes[carte].Perdue) return;
            if (!revelees.Remove(carte)) revelees.Add(carte);
        }

        public void ToucherNotes()
        {
            NotesVisibles = !NotesVisibles;
            if (Etat != null) annonceLue = Etat.Annonce;
        }

        public bool EstVisible(int carte) => Etat != null && carte >= 0 && carte < Etat.Cartes.Count
                                             && (Etat.Cartes[carte].Perdue || Etat.Cartes[carte].ToujoursVisible || revelees.Contains(carte));

        public void ToutCacher()
        {
            revelees.Clear();
            NotesVisibles = false;
        }
    }
}
