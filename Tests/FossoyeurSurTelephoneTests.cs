using LoupGarou.MJ;
using LoupGarou.Salon;
using C = LoupGarou.Moteur.CatalogueCartes;

namespace LoupGarou.Moteur.Tests;

/// <summary>Le Fossoyeur (Alice) choisit le Pouvoir à déterrer sur son téléphone, comme le Voleur ; le MJ valide.</summary>
public class FossoyeurSurTelephoneTests
{
    PiloteMJ p = null!;
    Joueur Alice => p.Partie.Joueurs[0];

    /// <summary>Nuit 2 : Bruno a perdu son Pouvoir au vote, et Chloé peut l'avoir perdu aussi.</summary>
    void Nuit2(DefinitionCarte pouvoirDeBruno, bool chloePerd = false)
    {
        p = new PiloteMJ(new Partie(Variante.CBEA, new OptionsPartie(), new[]
        {
            new AttributionJoueur("Alice", C.Villageois, C.Fossoyeur), new AttributionJoueur("Bruno", C.LoupGarou, pouvoirDeBruno),
            new AttributionJoueur("Chloé", C.Villageois, C.Corbeau), new AttributionJoueur("David", C.Villageois, C.Cupidon),
            new AttributionJoueur("Emma", C.Villageois, C.Gourgandine),
        }));
        p.TerminerDistribution();
        Assert.That(p.PeutChoisirSurTelephone, Is.False);
        FinirLaNuit();
        p.EliminerParVote(p.Partie.Joueurs[1]);
        if (chloePerd) p.RetirerCarte(p.Partie.Joueurs[2]);
        p.PasserALaNuit();
        Assert.That(p.EtapeCourante.Role, Is.EqualTo(C.Fossoyeur));
    }

    void FinirLaNuit()
    {
        while (p.EtapeCourante != null) p.PasserEtape();
        Assert.That(p.CalculerAube() && p.ConfirmerAube(), Is.True, p.Erreur);
    }

    EtatJoueur Vue(Joueur j) => (EtatJoueur)Messages.Lire(Messages.Ecrire(EtatJoueur.Pour(p, j.Pseudo)));

    bool Envoyer(Joueur j, DefinitionCarte? carte) =>
        ((ChoixCarteJoueur)Messages.Lire(Messages.Ecrire(new ChoixCarteJoueur(carte?.Id ?? "")))).Deposer(p, j.Pseudo);

    [Test]
    public void Seul_le_Fossoyeur_voit_les_Pouvoirs_perdus_et_seulement_quand_le_MJ_l_appelle()
    {
        Nuit2(C.Voyante, chloePerd: true);
        foreach (var j in p.Partie.Joueurs) Assert.That(Vue(j).Offre, Is.Null, "avant l'appel, rien ne s'allume");
        Assert.That(p.FaireChoisirSurTelephone(), Is.True);
        var offre = Vue(Alice).Offre;
        Assert.That(offre.Cartes.Select(c => c.Nom), Is.EquivalentTo(new[] { "Voyante", "Corbeau" }));
        Assert.That((offre.Question, offre.Refus), Is.EqualTo(("Quel Pouvoir veux-tu déterrer ?", "Attendre une autre nuit")));
        var nuit = Messages.Ecrire(new EtatJoueur(MomentPartie.Nuit));
        foreach (var j in p.Partie.Joueurs.Skip(1)) Assert.That(Messages.Ecrire(EtatJoueur.Pour(p, j.Pseudo)), Is.EqualTo(nuit));
    }

    [Test]
    public void Le_choix_attend_la_validation_du_MJ_puis_sert_dans_la_meme_nuit()
    {
        Nuit2(C.Voyante);
        Assert.That(Envoyer(Alice, C.Voyante), Is.False, "le MJ ne l'a pas encore appelé");
        p.FaireChoisirSurTelephone();
        Assert.That(Envoyer(Alice, C.Corbeau), Is.False, "Chloé a encore sa carte");
        Assert.That(Envoyer(p.Partie.Joueurs[1], C.Voyante), Is.False);
        Assert.That(Envoyer(Alice, C.Voyante), Is.True);
        Assert.That(Alice.PouvoirDeterre, Is.Null);
        Assert.That(Vue(Alice).Offre.Recu, Is.True);
        Assert.That(p.ValiderChoixRecu(), Is.True, p.Erreur);
        Assert.That(Alice.PouvoirDeterre, Is.EqualTo(C.Voyante));
        Assert.That(Vue(Alice).Offre, Is.Null);
        Assert.That(p.EtapeCourante.Role, Is.EqualTo(C.Fossoyeur));
        Assert.That(p.SaisieCourante, Is.EqualTo(TypeSaisie.UnJoueur), "il peut s'en servir tout de suite");

        p.Annuler();
        Assert.That(Alice.PouvoirDeterre, Is.Null);
        Assert.That(p.ChoixRecu.Carte, Is.EqualTo(C.Voyante));
        Assert.That(p.FaireChoisirSurTelephone(), Is.True);
        Assert.That(Vue(Alice).Offre.Recu, Is.False, "le MJ le fait rechoisir");
    }

    [Test]
    public void Il_peut_attendre_puis_choisir_une_autre_nuit()
    {
        Nuit2(C.Voyante);
        p.FaireChoisirSurTelephone();
        Assert.That(Envoyer(Alice, null), Is.True);
        Assert.That(p.ValiderChoixRecu(), Is.True);
        Assert.That(Alice.PouvoirDeterre, Is.Null);
        FinirLaNuit();
        p.PersonneElimine();
        p.PasserALaNuit();
        Assert.That(Vue(Alice).Offre, Is.Null, "il faut l'appeler de nouveau");
        p.FaireChoisirSurTelephone();
        Envoyer(Alice, C.Voyante);
        p.ValiderChoixRecu();
        Assert.That(Alice.PouvoirDeterre, Is.EqualTo(C.Voyante));

        // Les nuits suivantes, le MJ le réveille pour la forme : son téléphone ne propose plus rien.
        FinirLaNuit();
        p.PersonneElimine();
        p.PasserALaNuit();
        Assert.That(p.EtapeCourante.Role, Is.EqualTo(C.Fossoyeur));
        Assert.That(p.FaireChoisirSurTelephone(), Is.False);
        Assert.That(Vue(Alice).Offre, Is.Null);
    }

    [Test]
    public void Apres_le_Juge_begue_l_offre_disparait_et_le_MJ_demande_le_signe()
    {
        Nuit2(C.JugeBegue);
        p.FaireChoisirSurTelephone();
        Envoyer(Alice, C.JugeBegue);
        Assert.That(p.ValiderChoixRecu(), Is.True);
        Assert.That(Fossoyeur.AMimer(p.Partie, Alice), Does.Contain("signe"));
        Assert.That(Vue(Alice).Offre, Is.Null);
    }

    [Test]
    public void Tous_les_Pouvoirs_proposes_tiennent_dans_un_message()
    {
        var cartes = C.Toutes.Where(c => c.Type == TypeCarte.Pouvoir).Select(c => new CarteJoueur(c.Id, "Pouvoir", c.Nom, c.Texte, false));
        var etat = new EtatJoueur(MomentPartie.Nuit, offre: new OffreCartes("Quel Pouvoir veux-tu déterrer ?", "Attendre une autre nuit", cartes, false));
        Assert.That(Messages.Ecrire(etat).Length, Is.LessThan(Messages.TailleMax));
    }
}
