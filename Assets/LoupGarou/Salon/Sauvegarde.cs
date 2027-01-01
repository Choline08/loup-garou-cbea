using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LoupGarou.MJ;
using LoupGarou.Moteur;

namespace LoupGarou.Salon
{
    /// <summary>
    /// Tout ce qu'il faut au MJ pour revenir après une coupure : la salle, la préparation et la partie. Elle reste sur
    /// l'appareil du MJ et ne part jamais sur le réseau, car elle contient toutes les cartes.
    /// </summary>
    public sealed class Sauvegarde
    {
        /// <summary>À augmenter à chaque changement de format, ou de règle qui change le déroulé d'une partie.</summary>
        const int Version = 1;

        /// <summary>Au-delà, la partie est considérée comme abandonnée.</summary>
        public static readonly TimeSpan DureeDeVie = TimeSpan.FromHours(24);

        /// <summary>Le code de la salle, que les joueurs ont aussi sur leur écran. Vide si la salle n'a jamais été ouverte.</summary>
        public string Code { get; private set; }

        /// <summary>Le code que seul le MJ connaît : sans lui, le code de la salle ne suffit pas pour revenir.</summary>
        public string CodeSecret { get; private set; }

        public DateTime Date { get; private set; }
        public SalleAttente Salle { get; private set; }

        /// <summary>Null si les cartes n'étaient pas encore distribuées.</summary>
        public PiloteMJ Pilote { get; private set; }

        Sauvegarde() { }

        /// <summary>Quatre chiffres, faciles à noter.</summary>
        public static string NouveauCodeSecret(Random hasard) => hasard.Next(1000, 10000).ToString();

        /// <summary>Le MJ peut-il reprendre cette partie ? Renvoie null, ou la raison du refus.</summary>
        public string Refus(string codeSaisi, string secretSaisi)
        {
            if (Code.Length > 0 && SalleAttente.NettoyerCode(codeSaisi) != Code)
                return "Ce n'est pas le code de la salle gardée sur cet appareil. Les joueurs le voient sur leur écran.";
            return SalleAttente.NettoyerCode(secretSaisi) == CodeSecret ? null
                : "Ce n'est pas le bon code secret. C'est celui que ton écran affichait au début de la partie.";
        }

        public static string Ecrire(string code, string codeSecret, SalleAttente salle, PiloteMJ pilote, DateTime date)
        {
            using var flux = new MemoryStream();
            using var s = new BinaryWriter(flux);
            s.Write(Version);
            s.Write(date.Ticks);
            s.Write(code ?? "");
            s.Write(codeSecret);

            var p = salle.Preparation;
            s.Write((int)p.Variante);
            EcrireOptions(s, p.Options);
            EcrireListe(s, p.Pseudos);
            s.Write(p.EcrireCartes());

            s.Write(salle.PartieLancee);
            s.Write(salle.Joueurs.Count);
            foreach (var j in salle.Joueurs)
            {
                s.Write(j.Jeton);
                s.Write(j.Pseudo);
                s.Write(j.RepriseAutorisee);
            }

            s.Write(pilote != null);
            if (pilote != null)
            {
                var e = pilote.Enregistrement;
                s.Write((int)e.Variante);
                EcrireOptions(s, e.Options);
                s.Write(e.Joueurs.Count);
                foreach (var j in e.Joueurs)
                {
                    s.Write(j.Pseudo);
                    EcrireListe(s, j.Cartes.Select(c => c.Id).ToList());
                }
                EcrireListe(s, e.HorsJeu.Select(c => c.Id).ToList());
                EcrireListe(s, e.Ecartees.Select(c => c.Id).ToList());
                s.Write(e.Graine);
                EcrireListe(s, e.Gestes);
            }
            s.Flush();
            return Convert.ToBase64String(flux.ToArray());
        }

        /// <summary>Null s'il n'y a rien à reprendre : sauvegarde vide, trop ancienne, abîmée ou d'une autre version.</summary>
        public static Sauvegarde Lire(string texte, DateTime maintenant)
        {
            if (string.IsNullOrEmpty(texte)) return null;
            try
            {
                using var l = new BinaryReader(new MemoryStream(Convert.FromBase64String(texte)));
                if (l.ReadInt32() != Version) return null;
                var s = new Sauvegarde { Date = new DateTime(l.ReadInt64()) };
                if (maintenant - s.Date > DureeDeVie) return null;
                s.Code = l.ReadString();
                s.CodeSecret = l.ReadString();

                var p = new PreparationPartie { Variante = (Variante)l.ReadInt32(), Options = LireOptions(l) };
                p.Pseudos.AddRange(LireListe(l));
                p.RelireCartes(l.ReadString());
                s.Salle = new SalleAttente(p);

                bool lancee = l.ReadBoolean();
                var joueurs = new List<(string, string, bool)>();
                for (int n = l.ReadInt32(); n > 0; n--) joueurs.Add((l.ReadString(), l.ReadString(), l.ReadBoolean()));
                s.Salle.Remettre(joueurs, lancee);

                if (!l.ReadBoolean()) return s;
                var variante = (Variante)l.ReadInt32();
                var options = LireOptions(l);
                var attributions = new List<AttributionJoueur>();
                for (int n = l.ReadInt32(); n > 0; n--) attributions.Add(new AttributionJoueur(l.ReadString(), LireCartes(l)));
                s.Pilote = new EnregistrementPartie(variante, options, attributions, LireCartes(l), LireCartes(l),
                    l.ReadInt32(), LireListe(l)).Rejouer();
                return s;
            }
            catch (Exception)
            {
                // Une sauvegarde illisible ne doit jamais empêcher de jouer.
                return null;
            }
        }

        static void EcrireOptions(BinaryWriter s, OptionsPartie o)
        {
            s.Write((int)o.ModeVote);
            s.Write((int)o.ModeEgalite);
            s.Write(o.AbstentionPermise);
            s.Write(o.VoixVisibles);
        }

        static OptionsPartie LireOptions(BinaryReader l) => new OptionsPartie
        {
            ModeVote = (ModeVote)l.ReadInt32(),
            ModeEgalite = (ModeEgalite)l.ReadInt32(),
            AbstentionPermise = l.ReadBoolean(),
            VoixVisibles = l.ReadBoolean(),
        };

        static void EcrireListe(BinaryWriter s, IReadOnlyCollection<string> liste)
        {
            s.Write(liste.Count);
            foreach (var x in liste) s.Write(x);
        }

        static List<string> LireListe(BinaryReader l)
        {
            var liste = new List<string>();
            for (int n = l.ReadInt32(); n > 0; n--) liste.Add(l.ReadString());
            return liste;
        }

        static DefinitionCarte[] LireCartes(BinaryReader l) => LireListe(l).Select(CatalogueCartes.ParId).ToArray();
    }
}
