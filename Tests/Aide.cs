using LoupGarou.Moteur;
using C = LoupGarou.Moteur.CatalogueCartes;

namespace LoupGarou.Moteur.Tests;

/// <summary>
/// Partie CBEA de test avec 8 joueurs assis dans cet ordre :
/// 0 Alice  : Loup-garou   + Sorcière
/// 1 Bruno  : Loup-garou   + Gourgandine
/// 2 Chloé  : Villageois   + Salvateur
/// 3 David  : Villageois   + Voyante
/// 4 Emma   : Sœur         + Chasseur
/// 5 Farid  : Sœur         + Corbeau
/// 6 Gaëlle : Ange         + Idiot du village
/// 7 Hugo   : Enfant sauvage + Montreur d'ours
/// Hors jeu : Cupidon, Juge bègue.
/// </summary>
public sealed class Aide
{
    public Partie Partie { get; }

    /// <summary>Égalité = personne n'est éliminé : les tests qui ne parlent pas du Capitaine n'ont pas à l'élire.</summary>
    public static OptionsPartie SansMaire => new() { ModeEgalite = ModeEgalite.PersonneElimine };
    public Joueur Alice => Partie.Joueurs[0];
    public Joueur Bruno => Partie.Joueurs[1];
    public Joueur Chloe => Partie.Joueurs[2];
    public Joueur David => Partie.Joueurs[3];
    public Joueur Emma => Partie.Joueurs[4];
    public Joueur Farid => Partie.Joueurs[5];
    public Joueur Gaelle => Partie.Joueurs[6];
    public Joueur Hugo => Partie.Joueurs[7];

    public Aide(OptionsPartie? options = null, DefinitionCarte? pouvoirDeChloe = null)
    {
        // Avec un maire, sauf si le test choisit ses options.
        Partie = new Partie(Variante.CBEA, options ?? new OptionsPartie { ModeEgalite = ModeEgalite.MaireTranche }, new[]
        {
            new AttributionJoueur("Alice", C.LoupGarou, C.Sorciere),
            new AttributionJoueur("Bruno", C.LoupGarou, C.Gourgandine),
            new AttributionJoueur("Chloé", C.Villageois, pouvoirDeChloe ?? C.Salvateur),
            new AttributionJoueur("David", C.Villageois, C.Voyante),
            new AttributionJoueur("Emma", C.Soeur, C.Chasseur),
            new AttributionJoueur("Farid", C.Soeur, C.Corbeau),
            new AttributionJoueur("Gaëlle", C.Ange, C.IdiotDuVillage),
            new AttributionJoueur("Hugo", C.EnfantSauvage, C.MontreurOurs),
        }, new[] { C.Cupidon, C.JugeBegue });
    }

    /// <summary>Joue une 1re nuit vide puis élit le maire (s'il y en a un), pour arriver au premier vote.</summary>
    public void AllerAuPremierVote(Joueur maire)
    {
        Partie.CommencerNuit().ConfirmerAube();
        if (Partie.AvecMaire) Partie.ElireMaire(maire);
    }

    /// <summary>Joue une nuit où seules les actions données ont lieu.</summary>
    public ResultatAube Nuit(System.Action<Nuit> actions)
    {
        var nuit = Partie.CommencerNuit();
        actions(nuit);
        return nuit.ConfirmerAube();
    }
}
