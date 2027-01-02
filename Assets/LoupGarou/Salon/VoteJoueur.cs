using System;
using System.Collections.Generic;
using System.Linq;
using LoupGarou.MJ;
using LoupGarou.Moteur;

namespace LoupGarou.Salon
{
    /// <summary>
    /// Ce que le téléphone d'un votant doit savoir du vote ouvert. Ni les voix, ni les choix des
    /// autres, ni même le sien : seul le MJ les a.
    /// </summary>
    public sealed class ScrutinJoueur
    {
        /// <summary>Change à chaque vote et à chaque revote.</summary>
        public int Numero { get; }

        /// <summary>Vrai pour l'élection du maire, faux pour un vote d'élimination.</summary>
        public bool EstElection { get; }

        /// <summary>Pseudos pour qui ce joueur peut voter.</summary>
        public IReadOnlyList<string> Candidats { get; }

        public bool AbstentionPermise { get; }

        /// <summary>Le MJ a un bulletin de ce joueur, abstention comprise.</summary>
        public bool AVote { get; }

        /// <summary>Nombre de bulletins reçus de ce téléphone : il augmente quand le MJ reçoit le dernier.</summary>
        public int Recus { get; }

        public ScrutinJoueur(int numero, bool estElection, IEnumerable<string> candidats, bool aVote, int recus,
            bool abstentionPermise = true)
        {
            Numero = numero;
            EstElection = estElection;
            Candidats = candidats.ToList();
            AVote = aVote;
            Recus = recus;
            AbstentionPermise = abstentionPermise;
        }

        /// <summary>Null si aucun vote n'est ouvert dans l'application, ou si ce joueur ne vote pas.</summary>
        public static ScrutinJoueur Pour(PiloteMJ pilote, Joueur joueur)
        {
            if (!pilote.UrneOuverte || !pilote.Urne.Votants.Contains(joueur)) return null;
            return new ScrutinJoueur(pilote.NumeroScrutin, pilote.Urne is ElectionMaire,
                pilote.Urne.CandidatsPour(joueur).Select(c => c.Pseudo), pilote.Urne.AVote(joueur), pilote.BulletinsRecus(joueur),
                pilote.Urne.AbstentionPermise);
        }
    }

    /// <summary>
    /// Le nombre de voix du dernier vote validé, si la partie le montre aux joueurs. Le même pour
    /// tous, et sans dire qui a voté pour qui.
    /// </summary>
    public sealed class ResultatJoueur
    {
        public int Numero { get; }
        public string Titre { get; }
        public IReadOnlyList<string> Lignes { get; }

        public ResultatJoueur(int numero, string titre, IEnumerable<string> lignes)
        {
            Numero = numero;
            Titre = titre ?? "";
            Lignes = lignes.ToList();
        }

        /// <summary>Null si rien n'est à montrer : option refusée, vote pas encore validé, nouvelle nuit.</summary>
        public static ResultatJoueur Pour(PiloteMJ pilote)
        {
            var r = pilote.DernierResultat;
            if (r == null || !pilote.Partie.Options.VoixVisibles) return null;
            var lignes = r.Voix.Select(kv => $"{kv.Key} : {kv.Value} voix").ToList();
            if (r.Abstentions > 0) lignes.Add($"Abstentions : {r.Abstentions}");
            return new ResultatJoueur(r.Numero, r.EstElection ? "Élection du Capitaine" : "Vote du village", lignes);
        }
    }

    /// <summary>
    /// Envoyé par le joueur au MJ. Il ne dit pas qui vote : le MJ le sait par la connexion,
    /// donc un téléphone ne peut pas voter à la place d'un autre.
    /// </summary>
    public sealed class BulletinJoueur
    {
        public int Scrutin { get; }

        /// <summary>Pseudo choisi, ou vide pour s'abstenir.</summary>
        public string Choix { get; }

        public BulletinJoueur(int scrutin, string choix) { Scrutin = scrutin; Choix = choix ?? ""; }

        /// <summary>Sur l'appareil du MJ : dépose ce bulletin dans l'urne. Faux s'il est refusé.</summary>
        public bool Deposer(PiloteMJ pilote, string pseudoVotant)
        {
            var votant = Trouver(pilote, pseudoVotant);
            var cible = Choix.Length == 0 ? null : Trouver(pilote, Choix);
            if (votant == null || (cible == null && Choix.Length > 0)) return false;
            return pilote.RecevoirBulletin(votant, Scrutin, cible);
        }

        static Joueur Trouver(PiloteMJ pilote, string pseudo) =>
            pilote.Partie.Joueurs.FirstOrDefault(j => string.Equals(j.Pseudo, pseudo, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Sur le téléphone du joueur : le nom sélectionné, puis l'envoi. Une fois le bulletin confirmé,
    /// le téléphone oublie le choix : un voisin ne peut plus le lire.
    /// </summary>
    public sealed class BulletinEnMain
    {
        int recusAvantEnvoi;

        /// <summary>Le vote ouvert, ou null si ce joueur n'a pas à voter maintenant.</summary>
        public ScrutinJoueur Scrutin { get; private set; }

        /// <summary>Pseudo sélectionné, vide pour s'abstenir, null si rien n'est sélectionné.</summary>
        public string Selection { get; private set; }

        /// <summary>Le bulletin est parti, le MJ ne l'a pas encore confirmé.</summary>
        public bool EnvoiEnCours { get; private set; }

        /// <summary>Le joueur a rouvert la liste pour changer un vote déjà enregistré.</summary>
        public bool Modifie { get; private set; }

        /// <summary>La liste des noms doit être affichée.</summary>
        public bool DoitChoisir => Scrutin != null && !EnvoiEnCours && (Modifie || !Scrutin.AVote);

        /// <summary>À appeler avec le dernier état reçu du MJ (null hors d'une partie).</summary>
        public void Actualiser(EtatJoueur etat)
        {
            var nouveau = etat?.Scrutin;
            if (ReferenceEquals(nouveau, Scrutin)) return;
            bool autreVote = nouveau == null || Scrutin == null || nouveau.Numero != Scrutin.Numero;
            Scrutin = nouveau;
            if (autreVote) Reprendre();
            else if (EnvoiEnCours && nouveau.Recus != recusAvantEnvoi) EnvoiEnCours = false;
            if (!string.IsNullOrEmpty(Selection) && !nouveau.Candidats.Contains(Selection)) Selection = null;
        }

        void Reprendre()
        {
            Selection = null;
            EnvoiEnCours = false;
            Modifie = false;
        }

        /// <summary>Sélectionne un pseudo, ou "" pour s'abstenir. Retoucher le même le désélectionne.</summary>
        public void Selectionner(string choix)
        {
            if (!DoitChoisir || !(choix.Length == 0 ? Scrutin.AbstentionPermise : Scrutin.Candidats.Contains(choix))) return;
            Selection = Selection == choix ? null : choix;
        }

        /// <summary>Le bulletin à envoyer au MJ, ou null si rien n'est sélectionné.</summary>
        public BulletinJoueur Confirmer()
        {
            if (!DoitChoisir || Selection == null) return null;
            var bulletin = new BulletinJoueur(Scrutin.Numero, Selection);
            recusAvantEnvoi = Scrutin.Recus;
            Reprendre();
            EnvoiEnCours = true;
            return bulletin;
        }

        /// <summary>Changer d'avis, ou recommencer si l'envoi n'aboutit pas.</summary>
        public void Modifier()
        {
            if (Scrutin == null) return;
            Reprendre();
            Modifie = true;
        }

        /// <summary>Garder le vote déjà enregistré.</summary>
        public void AnnulerModification() => Reprendre();

        /// <summary>Le téléphone est verrouillé : ne pas laisser un nom sélectionné à l'écran.</summary>
        public void Cacher() => Selection = null;
    }
}
