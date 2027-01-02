using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LoupGarou.Salon
{
    /// <summary>Envoyé par le joueur au MJ : « je voudrais entrer ».</summary>
    public sealed class DemandeEntree
    {
        public string Jeton { get; }
        public string Pseudo { get; }
        public DemandeEntree(string jeton, string pseudo) { Jeton = jeton ?? ""; Pseudo = pseudo ?? ""; }
    }

    /// <summary>
    /// Envoyé par le MJ à un joueur accepté. Ne contient que des informations publiques :
    /// les cartes ne passent jamais par ce message (voir EtatJoueur).
    /// </summary>
    public sealed class EtatSalle
    {
        /// <summary>Le pseudo de celui qui reçoit le message.</summary>
        public string TonPseudo { get; }
        public bool PartieLancee { get; }
        public IReadOnlyList<string> Pseudos { get; }

        public EtatSalle(string tonPseudo, bool partieLancee, IEnumerable<string> pseudos)
        {
            TonPseudo = tonPseudo;
            PartieLancee = partieLancee;
            Pseudos = pseudos.ToList();
        }
    }

    /// <summary>Envoyé par le MJ à un joueur refusé ou retiré de la salle.</summary>
    public sealed class RefusEntree
    {
        public string Raison { get; }
        public RefusEntree(string raison) { Raison = raison ?? ""; }
    }

    /// <summary>« Tu m'entends ? » et sa réponse : après une mise en veille, une connexion morte peut sembler encore ouverte.</summary>
    public sealed class Signal
    {
        public bool EstReponse { get; }
        public Signal(bool estReponse) { EstReponse = estReponse; }
    }

    /// <summary>
    /// Transforme les messages en octets et inversement. Un message abîmé ou venant d'une autre
    /// version de l'application donne null, jamais une erreur.
    /// </summary>
    public static class Messages
    {
        /// <summary>À augmenter à chaque changement de format.</summary>
        public const byte Version = 10;

        public const int TailleMax = 8192;
        const int ListeMax = 64;
        const byte DrapeauMaire = 1, DrapeauNeVotePlus = 2, DrapeauScrutin = 4, DrapeauResultat = 8, DrapeauOffre = 16, DrapeauFin = 32, DrapeauReponse = 64;
        const byte DrapeauElection = 1, DrapeauAVote = 2, DrapeauAbstention = 4;

        enum Genre : byte { Demande = 1, Etat = 2, Refus = 3, Joueur = 4, Bulletin = 5, ChoixCarte = 6, Signal = 7 }

        public static byte[] Ecrire(object message)
        {
            using var flux = new MemoryStream();
            using var sortie = new BinaryWriter(flux);
            sortie.Write(Version);
            switch (message)
            {
                case DemandeEntree d:
                    sortie.Write((byte)Genre.Demande);
                    sortie.Write(d.Jeton);
                    sortie.Write(d.Pseudo);
                    break;
                case EtatSalle e:
                    sortie.Write((byte)Genre.Etat);
                    sortie.Write(e.TonPseudo);
                    sortie.Write(e.PartieLancee);
                    sortie.Write((byte)e.Pseudos.Count);
                    foreach (var p in e.Pseudos) sortie.Write(p);
                    break;
                case RefusEntree r:
                    sortie.Write((byte)Genre.Refus);
                    sortie.Write(r.Raison);
                    break;
                case EtatJoueur j:
                    sortie.Write((byte)Genre.Joueur);
                    sortie.Write((byte)j.Moment);
                    sortie.Write((byte)((j.EstMaire ? DrapeauMaire : 0) | (j.NeVotePlus ? DrapeauNeVotePlus : 0)
                                        | (j.Scrutin != null ? DrapeauScrutin : 0)
                                        | (j.Resultat != null ? DrapeauResultat : 0)
                                        | (j.Offre != null ? DrapeauOffre : 0)
                                        | (j.Fin != null ? DrapeauFin : 0)
                                        | (j.Reponse != null ? DrapeauReponse : 0)));
                    sortie.Write(j.Annonce);
                    sortie.Write(j.Connu);
                    EcrireCartes(sortie, j.Cartes);
                    sortie.Write((byte)j.Notes.Count);
                    foreach (var s in j.Notes) sortie.Write(s);
                    if (j.Resultat != null)
                    {
                        sortie.Write(j.Resultat.Numero);
                        sortie.Write(j.Resultat.Titre);
                        sortie.Write((byte)j.Resultat.Lignes.Count);
                        foreach (var l in j.Resultat.Lignes) sortie.Write(l);
                    }
                    if (j.Offre != null)
                    {
                        sortie.Write(j.Offre.Question);
                        sortie.Write(j.Offre.Refus);
                        sortie.Write(j.Offre.Recu);
                        EcrireCartes(sortie, j.Offre.Cartes);
                    }
                    if (j.Reponse != null)
                    {
                        sortie.Write(j.Reponse.Titre);
                        sortie.Write(j.Reponse.Texte);
                    }
                    if (j.Fin != null)
                    {
                        sortie.Write(j.Fin.Vainqueur);
                        sortie.Write((byte)j.Fin.Joueurs.Count);
                        foreach (var r in j.Fin.Joueurs)
                        {
                            sortie.Write(r.Pseudo);
                            sortie.Write(r.Mention);
                            EcrireCartes(sortie, r.Cartes);
                        }
                    }
                    if (j.Scrutin == null) break;
                    sortie.Write(j.Scrutin.Numero);
                    sortie.Write((byte)((j.Scrutin.EstElection ? DrapeauElection : 0) | (j.Scrutin.AVote ? DrapeauAVote : 0)
                                        | (j.Scrutin.AbstentionPermise ? DrapeauAbstention : 0)));
                    sortie.Write(j.Scrutin.Recus);
                    sortie.Write((byte)j.Scrutin.Candidats.Count);
                    foreach (var c in j.Scrutin.Candidats) sortie.Write(c);
                    break;
                case BulletinJoueur b:
                    sortie.Write((byte)Genre.Bulletin);
                    sortie.Write(b.Scrutin);
                    sortie.Write(b.Choix);
                    break;
                case ChoixCarteJoueur v:
                    sortie.Write((byte)Genre.ChoixCarte);
                    sortie.Write(v.Carte);
                    break;
                case Signal s:
                    sortie.Write((byte)Genre.Signal);
                    sortie.Write(s.EstReponse);
                    break;
                default:
                    throw new ArgumentException("Message inconnu.", nameof(message));
            }
            sortie.Flush();
            return flux.ToArray();
        }

        static void EcrireCartes(BinaryWriter sortie, IReadOnlyList<CarteJoueur> cartes)
        {
            sortie.Write((byte)cartes.Count);
            foreach (var c in cartes)
            {
                sortie.Write(c.Id);
                sortie.Write(c.Etiquette);
                sortie.Write(c.Nom);
                sortie.Write(c.Texte);
                sortie.Write(c.Perdue);
            }
        }

        /// <summary>Null si le message est abîmé.</summary>
        static List<CarteJoueur> LireCartes(BinaryReader entree)
        {
            int n = entree.ReadByte();
            if (n > ListeMax) return null;
            var cartes = new List<CarteJoueur>();
            for (int i = 0; i < n; i++)
                cartes.Add(new CarteJoueur(entree.ReadString(), entree.ReadString(), entree.ReadString(),
                    entree.ReadString(), entree.ReadBoolean()));
            return cartes;
        }

        public static object Lire(byte[] octets)
        {
            if (octets == null || octets.Length < 2 || octets.Length > TailleMax || octets[0] != Version) return null;
            try
            {
                using var entree = new BinaryReader(new MemoryStream(octets, 1, octets.Length - 1));
                switch ((Genre)entree.ReadByte())
                {
                    case Genre.Demande:
                        return new DemandeEntree(entree.ReadString(), entree.ReadString());
                    case Genre.Etat:
                        var pseudo = entree.ReadString();
                        bool lancee = entree.ReadBoolean();
                        int n = entree.ReadByte();
                        if (n > ListeMax) return null;
                        var pseudos = new List<string>();
                        for (int i = 0; i < n; i++) pseudos.Add(entree.ReadString());
                        return new EtatSalle(pseudo, lancee, pseudos);
                    case Genre.Refus:
                        return new RefusEntree(entree.ReadString());
                    case Genre.Joueur:
                        return LireJoueur(entree);
                    case Genre.Bulletin:
                        return new BulletinJoueur(entree.ReadInt32(), entree.ReadString());
                    case Genre.ChoixCarte:
                        return new ChoixCarteJoueur(entree.ReadString());
                    case Genre.Signal:
                        return new Signal(entree.ReadBoolean());
                    default:
                        return null;
                }
            }
            catch (Exception e) when (e is IOException || e is FormatException || e is ArgumentException)
            {
                return null;
            }
        }

        static EtatJoueur LireJoueur(BinaryReader entree)
        {
            var moment = (MomentPartie)entree.ReadByte();
            if (moment > MomentPartie.Fin) return null;
            byte drapeaux = entree.ReadByte();
            int annonce = entree.ReadInt32();
            var connu = entree.ReadString();

            var cartes = LireCartes(entree);
            if (cartes == null) return null;

            int n = entree.ReadByte();
            if (n > ListeMax) return null;
            var notes = new List<string>();
            for (int i = 0; i < n; i++) notes.Add(entree.ReadString());

            ResultatJoueur resultat = null;
            if ((drapeaux & DrapeauResultat) != 0)
            {
                int numero = entree.ReadInt32();
                var titre = entree.ReadString();
                n = entree.ReadByte();
                if (n > ListeMax) return null;
                var lignes = new List<string>();
                for (int i = 0; i < n; i++) lignes.Add(entree.ReadString());
                resultat = new ResultatJoueur(numero, titre, lignes);
            }

            OffreCartes offre = null;
            if ((drapeaux & DrapeauOffre) != 0)
            {
                string question = entree.ReadString(), refus = entree.ReadString();
                bool recu = entree.ReadBoolean();
                var proposees = LireCartes(entree);
                if (proposees == null) return null;
                offre = new OffreCartes(question, refus, proposees, recu);
            }

            ReponseNuit reponse = null;
            if ((drapeaux & DrapeauReponse) != 0) reponse = new ReponseNuit(entree.ReadString(), entree.ReadString());

            FinPartie fin = null;
            if ((drapeaux & DrapeauFin) != 0)
            {
                var vainqueur = entree.ReadString();
                n = entree.ReadByte();
                if (n > ListeMax) return null;
                var reveles = new List<JoueurRevele>();
                for (int i = 0; i < n; i++)
                {
                    var pseudo = entree.ReadString();
                    var mention = entree.ReadString();
                    var siennes = LireCartes(entree);
                    if (siennes == null) return null;
                    reveles.Add(new JoueurRevele(pseudo, siennes, mention));
                }
                fin = new FinPartie(vainqueur, reveles);
            }

            ScrutinJoueur scrutin = null;
            if ((drapeaux & DrapeauScrutin) != 0)
            {
                int numero = entree.ReadInt32();
                byte vote = entree.ReadByte();
                int recus = entree.ReadInt32();
                n = entree.ReadByte();
                if (n > ListeMax) return null;
                var candidats = new List<string>();
                for (int i = 0; i < n; i++) candidats.Add(entree.ReadString());
                scrutin = new ScrutinJoueur(numero, (vote & DrapeauElection) != 0, candidats, (vote & DrapeauAVote) != 0, recus,
                    (vote & DrapeauAbstention) != 0);
            }
            return new EtatJoueur(moment, cartes, notes,
                (drapeaux & DrapeauMaire) != 0, (drapeaux & DrapeauNeVotePlus) != 0, scrutin, resultat, offre, annonce, fin, connu, reponse);
        }
    }
}
