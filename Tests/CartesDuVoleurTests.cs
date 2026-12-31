using LoupGarou.MJ;
using C = LoupGarou.Moteur.CatalogueCartes;

namespace LoupGarou.Moteur.Tests;

/// <summary>Demande de Coline (30/12) : le MJ met 2 cartes de côté pour le Voleur, hors du total à distribuer.</summary>
public class CartesDuVoleurTests
{
    /// <summary>Six joueurs, les cartes données, sans rien de côté.</summary>
    static PreparationPartie Prepa(Variante variante, params DefinitionCarte[] cartes)
    {
        var p = new PreparationPartie { Variante = variante };
        for (int i = 0; i < 6; i++) p.AjouterJoueur("J" + i);
        foreach (var c in cartes) p.ChangerQuantite(c, 1);
        return p;
    }

    static PreparationPartie Classique() =>
        Prepa(Variante.Classique, C.Voleur, C.LoupGarou, C.Villageois, C.Villageois, C.Voyante, C.Sorciere);

    static PreparationPartie CBEA() => Prepa(Variante.CBEA, C.LoupGarou, C.Villageois, C.Villageois, C.Villageois, C.Villageois, C.Villageois,
        C.Voleur, C.Voyante, C.Sorciere, C.Salvateur, C.Chasseur, C.Corbeau);

    [Test]
    public void Avec_le_Voleur_il_faut_choisir_ses_2_cartes()
    {
        var p = Classique();
        Assert.That(p.Problemes(), Has.Count.EqualTo(1).And.Some.Contains("de côté pour le Voleur"));
        p.MettreDeCote(C.Chasseur);
        Assert.That(p.PeutLancer, Is.False);
        p.MettreDeCote(C.Cupidon);
        Assert.That(p.PeutLancer, Is.True);
        Assert.That(p.NombreCartes, Is.EqualTo(6), "les cartes de côté ne comptent pas");
        p.MettreDeCote(C.Corbeau);
        Assert.That(p.CartesDuVoleur, Is.EqualTo(new[] { C.Chasseur, C.Cupidon }), "jamais plus de 2");
    }

    [TestCase(Variante.Classique)]
    [TestCase(Variante.CBEA)]
    public void Les_cartes_de_cote_ne_sont_jamais_distribuees_et_le_Voleur_l_est_toujours(Variante variante)
    {
        for (int graine = 0; graine < 100; graine++)
        {
            var p = variante == Variante.CBEA ? CBEA() : Classique();
            p.MettreDeCote(C.Cupidon);
            p.MettreDeCote(C.MontreurOurs);
            var partie = p.Creer(new System.Random(graine));
            Assert.That(partie.CartesHorsJeu, Is.EqualTo(new[] { C.Cupidon, C.MontreurOurs }));
            Assert.That(partie.JoueurAvecCarte(IdsCartes.Voleur), Is.Not.Null);
            Assert.That(new PiloteMJ(partie).CartesPourLeVoleur, Is.EqualTo(new[] { C.Cupidon, C.MontreurOurs }));
        }
    }

    [Test]
    public void Une_carte_deja_choisie_quitte_les_cartes_principales_et_y_revient()
    {
        var p = Classique();
        p.MettreDeCote(C.Voyante);
        Assert.That(p.Quantite(C.Voyante), Is.Zero);
        Assert.That(p.NombreCartes, Is.EqualTo(5));
        p.ChangerQuantite(C.Voyante, 1);
        Assert.That(p.Quantite(C.Voyante), Is.Zero, "un seul exemplaire en tout");
        p.RendreDuVoleur(C.Voyante);
        Assert.That(p.Quantite(C.Voyante), Is.EqualTo(1));

        p.MettreDeCote(C.Chasseur);
        p.RendreDuVoleur(C.Chasseur);
        Assert.That(p.Quantite(C.Chasseur), Is.Zero, "elle n'était pas choisie");
    }

    [Test]
    public void Avec_le_Voleur_les_cartes_en_trop_sont_ecartees_sans_jamais_lui_etre_proposees()
    {
        foreach (var p in new[] { Classique(), CBEA() })
        {
            p.MettreDeCote(C.Cupidon);
            p.MettreDeCote(C.MontreurOurs);
            Assert.That(p.PeutLancer, Is.True);
            p.ChangerQuantite(C.JugeBegue, 1);
            Assert.That(p.Problemes(), Is.Empty);
            for (int graine = 0; graine < 50; graine++)
            {
                var partie = p.Creer(new System.Random(graine));
                Assert.That(partie.CartesHorsJeu, Is.EqualTo(new[] { C.Cupidon, C.MontreurOurs }));
                Assert.That(partie.CartesEcartees, Has.Count.EqualTo(1));
            }
        }
    }

    [Test]
    public void En_CBEA_seuls_les_Pouvoirs_conviennent_et_jamais_le_Voleur_lui_meme()
    {
        Assert.That(CBEA().PeutMettreDeCote(C.LoupGarou), Is.False);
        Assert.That(CBEA().PeutMettreDeCote(C.Voleur), Is.False);

        var p = Classique();
        Assert.That(p.PeutMettreDeCote(C.Voleur), Is.False);
        p.MettreDeCote(C.LoupGarou);
        p.MettreDeCote(C.Voyante);
        p.Variante = Variante.CBEA;
        Assert.That(p.CartesDuVoleur, Is.EqualTo(new[] { C.Voyante }));
        Assert.That(p.Quantite(C.LoupGarou), Is.EqualTo(1));
    }

    [Test]
    public void Retirer_le_Voleur_rend_les_cartes_de_cote()
    {
        var p = Classique();
        p.MettreDeCote(C.Voyante);
        p.MettreDeCote(C.Chasseur);
        p.ChangerQuantite(C.Voleur, -1);
        Assert.That(p.CartesDuVoleur, Is.Empty);
        Assert.That(p.Quantite(C.Voyante), Is.EqualTo(1));
        Assert.That(p.Quantite(C.Chasseur), Is.Zero);
    }

    [Test]
    public void On_peut_mettre_deux_Loups_garous_de_cote()
    {
        var p = Classique();
        p.ChangerQuantite(C.LoupGarou, 2);
        p.MettreDeCote(C.LoupGarou);
        p.MettreDeCote(C.LoupGarou);
        Assert.That(p.QuantiteDeCote(C.LoupGarou), Is.EqualTo(2));
        Assert.That(p.Quantite(C.LoupGarou), Is.EqualTo(1));
        Assert.That(p.PeutLancer, Is.True);
    }
}
