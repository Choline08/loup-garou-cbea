using System;
using System.Collections.Generic;
using System.Linq;

namespace LoupGarou.Moteur
{
    // De quoi annuler une action du MJ : chaque classe sait retenir son état et rend une fonction qui
    // le remet en place, dans les mêmes objets. Tout nouveau champ qui change pendant la partie doit
    // être ajouté ici ; Tests/AnnulerTests.cs le vérifie en comparant l'état complet.

    public sealed partial class Partie
    {
        /// <summary>Retient l'état complet de la partie. La fonction rendue le remet en place.</summary>
        public Action Memoriser()
        {
            var horsJeu = Copier(this.horsJeu);
            var visions = Copier(this.visions);
            var decisions = Copier(this.decisions);
            var journal = Copier(this.journal);
            var flairs = Copier(this.flairs);
            int nuits = NumeroNuit, votes = NombreVotesEffectues;
            Joueur maire = Maire, amoureux1 = Amoureux1, amoureux2 = Amoureux2, enfant = EnfantSauvage, mentor = Mentor,
                protege = DernierProtege, bloque = DerniereCibleGourgandine, marque = MarqueCorbeau, infecte = VictimeInfectee, rouille = LoupBlesse;
            bool elu = MaireDejaElu, vie = PotionVieUtilisee, mort = PotionMortUtilisee,
                juge = JugeBegueAUtiliseSonPouvoir, ange = AngeAGagne, infection = InfectionUtilisee,
                resiste = AncienAResiste, eteints = PouvoirsEteints, flair = FlairPerdu;
            var nuit = NuitEnCours;
            var remettreNuit = nuit?.Memoriser();
            var joueurs = Joueurs.Select(j => j.Memoriser()).ToList();

            return () =>
            {
                horsJeu();
                visions();
                decisions();
                journal();
                flairs();
                NumeroNuit = nuits;
                NombreVotesEffectues = votes;
                Maire = maire;
                Amoureux1 = amoureux1;
                Amoureux2 = amoureux2;
                EnfantSauvage = enfant;
                Mentor = mentor;
                DernierProtege = protege;
                DerniereCibleGourgandine = bloque;
                MarqueCorbeau = marque;
                MaireDejaElu = elu;
                PotionVieUtilisee = vie;
                PotionMortUtilisee = mort;
                JugeBegueAUtiliseSonPouvoir = juge;
                AngeAGagne = ange;
                InfectionUtilisee = infection;
                VictimeInfectee = infecte;
                AncienAResiste = resiste;
                PouvoirsEteints = eteints;
                FlairPerdu = flair;
                LoupBlesse = rouille;
                NuitEnCours = nuit;
                remettreNuit?.Invoke();
                foreach (var remettre in joueurs) remettre();
            };
        }

        static Action Copier<T>(List<T> liste)
        {
            var copie = liste.ToArray();
            return () =>
            {
                liste.Clear();
                liste.AddRange(copie);
            };
        }
    }

    public sealed partial class Joueur
    {
        internal Action Memoriser()
        {
            bool vote = PeutVoter, maire = PeutEtreMaire, loup = EstDevenuLoup, puni = SansPouvoir;
            bool? choix = ChoisitLoup;
            var deterre = PouvoirDeterre;
            var etats = cartes.Select(c => (Carte: c, c.Definition, c.Perdue)).ToList();
            return () =>
            {
                PeutVoter = vote;
                PeutEtreMaire = maire;
                EstDevenuLoup = loup;
                SansPouvoir = puni;
                ChoisitLoup = choix;
                PouvoirDeterre = deterre;
                foreach (var e in etats)
                {
                    e.Carte.Definition = e.Definition;
                    e.Carte.Perdue = e.Perdue;
                }
            };
        }
    }

    public sealed partial class Nuit
    {
        internal Action Memoriser()
        {
            Joueur bloque = CibleGourgandine, protege = Protege, victime = VictimeLoups, poison = CibleSorciere, marque = CibleCorbeau,
                sauve = JoueurSauve, victimeDuBlanc = VictimeLoupBlanc, victimeDuGrand = VictimeGrandMechantLoup;
            bool aFlaire = RenardAFlaire, infecter = Infection, terminee = Terminee;
            return () =>
            {
                CibleGourgandine = bloque;
                Protege = protege;
                VictimeLoups = victime;
                CibleSorciere = poison;
                CibleCorbeau = marque;
                JoueurSauve = sauve;
                VictimeLoupBlanc = victimeDuBlanc;
                VictimeGrandMechantLoup = victimeDuGrand;
                RenardAFlaire = aFlaire;
                Infection = infecter;
                Terminee = terminee;
            };
        }
    }
}
