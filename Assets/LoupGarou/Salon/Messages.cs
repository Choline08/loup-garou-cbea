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

    /// <summary>
    /// Transforme les messages en octets et inversement. Un message abîmé ou venant d'une autre
    /// version de l'application donne null, jamais une erreur.
    /// </summary>
    public static class Messages
    {
        /// <summary>À augmenter à chaque changement de format.</summary>
        public const byte Version = 2;

        public const int TailleMax = 8192;
        const int ListeMax = 64;
        const byte DrapeauMaire = 1, DrapeauNeVotePlus = 2;

        enum Genre : byte { Demande = 1, Etat = 2, Refus = 3, Joueur = 4 }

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
                    sortie.Write((byte)((j.EstMaire ? DrapeauMaire : 0) | (j.NeVotePlus ? DrapeauNeVotePlus : 0)));
                    sortie.Write((byte)j.Cartes.Count);
                    foreach (var c in j.Cartes)
                    {
                        sortie.Write(c.Id);
                        sortie.Write(c.Etiquette);
                        sortie.Write(c.Nom);
                        sortie.Write(c.Texte);
                        sortie.Write(c.Perdue);
                    }
                    sortie.Write((byte)j.Notes.Count);
                    foreach (var s in j.Notes) sortie.Write(s);
                    break;
                default:
                    throw new ArgumentException("Message inconnu.", nameof(message));
            }
            sortie.Flush();
            return flux.ToArray();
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

            int n = entree.ReadByte();
            if (n > ListeMax) return null;
            var cartes = new List<CarteJoueur>();
            for (int i = 0; i < n; i++)
                cartes.Add(new CarteJoueur(entree.ReadString(), entree.ReadString(), entree.ReadString(),
                    entree.ReadString(), entree.ReadBoolean()));

            n = entree.ReadByte();
            if (n > ListeMax) return null;
            var notes = new List<string>();
            for (int i = 0; i < n; i++) notes.Add(entree.ReadString());
            return new EtatJoueur(moment, cartes, notes,
                (drapeaux & DrapeauMaire) != 0, (drapeaux & DrapeauNeVotePlus) != 0);
        }
    }
}
