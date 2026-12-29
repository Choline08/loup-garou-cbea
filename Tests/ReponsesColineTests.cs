using LoupGarou.Moteur;
using NUnit.Framework;
using C = LoupGarou.Moteur.CatalogueCartes;

namespace LoupGarou.Moteur.Tests;

/// <summary>Arbitrages de Coline dans la « Fiche des règles du moteur » (Q1 à Q16).</summary>
public class ReponsesColineTests
{
    static Partie PartieCupidon(out Joueur cupidon, out Joueur lea, out Joueur tom)
    {
        var p = new Partie(Variante.CBEA, new OptionsPartie(), new[]
        {
            new AttributionJoueur("Loup", C.LoupGarou, C.Sorciere),
            new AttributionJoueur("Cupidon", C.Villageois, C.Cupidon),
            new AttributionJoueur("Léa", C.Villageois, C.Voyante),
            new AttributionJoueur("Tom", C.Villageois, C.Salvateur),
            new AttributionJoueur("Zoé", C.Villageois, C.Corbeau),
            new AttributionJoueur("Yann", C.Villageois, C.Chasseur),
        });
        cupidon = p.Joueurs[1]; lea = p.Joueurs[2]; tom = p.Joueurs[3];
        return p;
    }

    [Test]
    public void Q2_la_chaine_des_amoureux_ne_compte_pas_dans_la_limite_d_une_carte_par_nuit()
    {
        var p = PartieCupidon(out _, out var lea, out var tom);
        var nuit = p.CommencerNuit();
        nuit.CupidonLie(lea, tom);
        nuit.LoupsChoisissent(lea);
        nuit.SorciereUtilisePotionDeMort(tom);
        nuit.ConfirmerAube();
        // Tom : poison + chaîne = 2 cartes, donc il tombe à 0 et Léa perd tout.
        Assert.That(tom.EstEnJeu, Is.False);
        Assert.That(lea.EstEnJeu, Is.False);
    }

    [Test]
    public void Un_amoureux_attaque_par_les_loups_et_la_Sorciere_entraine_l_autre()
    {
        var p = PartieCupidon(out _, out var lea, out var tom);
        var nuit = p.CommencerNuit();
        nuit.CupidonLie(lea, tom);
        nuit.LoupsChoisissent(lea);
        nuit.SorciereUtilisePotionDeMort(lea);
        nuit.SalvateurProtege(tom);
        nuit.ConfirmerAube();
        Assert.That((lea.EstEnJeu, tom.EstEnJeu), Is.EqualTo((false, false)));
    }

    [Test]
    public void Q3_la_protection_n_arrete_pas_la_chaine_des_amoureux()
    {
        var p = PartieCupidon(out _, out var lea, out var tom);
        var nuit = p.CommencerNuit();
        nuit.CupidonLie(lea, tom);
        nuit.LoupsChoisissent(lea);
        nuit.SalvateurProtege(tom); // Tom est le Salvateur et se protège
        nuit.ConfirmerAube();
        Assert.That(lea.CartesRestantes, Is.EqualTo(1));
        Assert.That(tom.CartesRestantes, Is.EqualTo(1));
    }

    [Test]
    public void Q4_le_Salvateur_peut_se_proteger_lui_meme_mais_pas_deux_nuits_de_suite()
    {
        var a = new Aide();
        a.Nuit(n => { n.SalvateurProtege(a.Chloe); n.LoupsChoisissent(a.Chloe); });
        Assert.That(a.Chloe.CartesRestantes, Is.EqualTo(2));
        Assert.Throws<RegleException>(() => a.Partie.CommencerNuit().SalvateurProtege(a.Chloe));
    }

    [Test]
    public void Q5_Cupidon_peut_se_designer_amoureux()
    {
        var p = PartieCupidon(out var cupidon, out var lea, out _);
        Assert.DoesNotThrow(() => p.CommencerNuit().CupidonLie(cupidon, lea));
    }

    [Test]
    public void Q9_la_Gourgandine_ne_peut_pas_se_choisir()
    {
        var a = new Aide();
        Assert.Throws<RegleException>(() => a.Partie.CommencerNuit().GourgandineBloque(a.Bruno));
    }

    [Test]
    public void Q10_le_Chasseur_tire_au_matin_meme_s_il_etait_bloque()
    {
        var a = new Aide();
        a.Nuit(n => { n.GourgandineBloque(a.Emma); n.LoupsChoisissent(a.Emma); });
        Assert.That(a.Partie.DecisionsEnAttente.Single().Type, Is.EqualTo(TypeDecision.ChasseurDoitTirer));
    }

    [Test]
    public void Q10_le_Chasseur_qui_perd_ses_deux_cartes_d_un_coup_tire_une_seule_fois()
    {
        var p = new Partie(Variante.CBEA, new OptionsPartie(), new[]
        {
            new AttributionJoueur("Loup", C.LoupGarou, C.Sorciere),
            new AttributionJoueur("Cupidon", C.Villageois, C.Cupidon),
            new AttributionJoueur("Chasseur", C.Villageois, C.Chasseur),
            new AttributionJoueur("Aimé", C.Villageois, C.Salvateur),
            new AttributionJoueur("Zoé", C.Villageois, C.Corbeau),
        });
        var chasseur = p.Joueurs[2]; var aime = p.Joueurs[3];
        var nuit = p.CommencerNuit();
        nuit.CupidonLie(chasseur, aime);
        nuit.ConfirmerAube();
        p.RetirerCarteManuellement(aime);

        nuit = p.CommencerNuit();
        nuit.LoupsChoisissent(aime); // Aimé tombe à 0, le Chasseur perd ses 2 cartes
        nuit.ConfirmerAube();
        Assert.That(chasseur.EstEnJeu, Is.False);
        Assert.That(p.DecisionsEnAttente.Count(d => d.Type == TypeDecision.ChasseurDoitTirer), Is.EqualTo(1));
    }

    [Test]
    public void Q10_la_protection_n_arrete_pas_le_tir_du_Chasseur()
    {
        var a = new Aide();
        var nuit = a.Partie.CommencerNuit();
        nuit.SalvateurProtege(a.David);
        nuit.LoupsChoisissent(a.Emma);
        nuit.ConfirmerAube();
        a.Partie.ChasseurTire(a.David);
        Assert.That(a.David.CartesRestantes, Is.EqualTo(1));
    }

    [Test]
    public void Q12_l_Enfant_sauvage_devenu_loup_se_reveille_avec_les_loups()
    {
        var a = new Aide();
        a.Nuit(n => n.EnfantSauvageChoisitMentor(a.David));
        a.Partie.RetirerCarteManuellement(a.David);
        a.Nuit(n => n.LoupsChoisissent(a.David));
        var loups = a.Partie.CommencerNuit().EtapesDeReveil().Single(e => e.Role.Id == IdsCartes.LoupGarou);
        Assert.That(loups.Joueurs, Does.Contain(a.Hugo));
        Assert.That(a.Hugo.Pouvoir.Perdue, Is.False);
    }

    [Test]
    public void Q16_l_ours_ne_grogne_pas_si_le_Montreur_perd_sa_carte_dans_la_nuit()
    {
        var a = new Aide();
        Assert.That(a.Nuit(n => n.LoupsChoisissent(a.Hugo)).OursGrogne, Is.False);
    }

    [Test]
    public void Q16_les_voisins_se_comptent_apres_les_pertes_de_la_nuit()
    {
        // Voisins de Hugo (7) : Gaëlle (6) et Alice (0, loup). Alice est éliminée cette nuit :
        // le nouveau voisin est Bruno (1), loup aussi. On retire d'abord Bruno du jeu.
        var a = new Aide();
        a.Partie.RetirerCarteManuellement(a.Bruno);
        a.Partie.RetirerCarteManuellement(a.Bruno);
        a.Partie.RetirerCarteManuellement(a.Alice);
        var r = a.Nuit(n => n.LoupsChoisissent(a.Alice)); // Alice perd sa dernière carte
        Assert.That(r.OursGrogne, Is.False);
    }
}

public class VictoireTests
{
    [Test]
    public void Le_village_gagne_quand_il_ne_reste_plus_aucun_loup()
    {
        var a = new Aide();
        Assert.That(a.Partie.Vainqueur(), Is.EqualTo(Victoire.EnCours));
        foreach (var loup in new[] { a.Alice, a.Bruno })
            while (loup.EstEnJeu) a.Partie.RetirerCarteManuellement(loup);
        Assert.That(a.Partie.Vainqueur(), Is.EqualTo(Victoire.Village));
    }

    [Test]
    public void Le_village_ne_gagne_pas_si_l_Enfant_sauvage_est_devenu_loup()
    {
        var a = new Aide();
        a.Nuit(n => n.EnfantSauvageChoisitMentor(a.David));
        a.Partie.RetirerCarteManuellement(a.David);
        a.Nuit(n => n.LoupsChoisissent(a.David));
        foreach (var loup in new[] { a.Alice, a.Bruno })
            while (loup.EstEnJeu) a.Partie.RetirerCarteManuellement(loup);
        Assert.That(a.Partie.Vainqueur(), Is.EqualTo(Victoire.EnCours));
    }

    [Test]
    public void Les_loups_gagnent_quand_il_ne_reste_plus_que_des_loups()
    {
        var a = new Aide();
        foreach (var j in a.Partie.Joueurs.Where(j => !j.EstLoup))
            while (j.EstEnJeu) a.Partie.RetirerCarteManuellement(j);
        Assert.That(a.Partie.Vainqueur(), Is.EqualTo(Victoire.Loups));
    }

    [Test]
    public void Des_amoureux_de_camps_differents_bloquent_les_autres_victoires_puis_gagnent_seuls()
    {
        var p = new Partie(Variante.CBEA, new OptionsPartie(), new[]
        {
            new AttributionJoueur("Loup", C.LoupGarou, C.Sorciere),
            new AttributionJoueur("Cupidon", C.Villageois, C.Cupidon),
            new AttributionJoueur("Villageoise", C.Villageois, C.Voyante),
            new AttributionJoueur("D", C.Villageois, C.Salvateur),
            new AttributionJoueur("E", C.Villageois, C.Corbeau),
        });
        var loup = p.Joueurs[0]; var villageoise = p.Joueurs[2];
        var nuit = p.CommencerNuit();
        nuit.CupidonLie(loup, villageoise);
        nuit.ConfirmerAube();

        foreach (var j in new[] { p.Joueurs[1], p.Joueurs[3] })
            while (j.EstEnJeu) p.RetirerCarteManuellement(j);
        Assert.That(p.Vainqueur(), Is.EqualTo(Victoire.EnCours), "il reste E");

        while (p.Joueurs[4].EstEnJeu) p.RetirerCarteManuellement(p.Joueurs[4]);
        Assert.That(p.Vainqueur(), Is.EqualTo(Victoire.Amoureux));
    }

    [Test]
    public void L_Ange_gagne_seul_et_la_partie_s_arrete()
    {
        var a = new Aide();
        a.AllerAuPremierVote(a.Chloe);
        a.Partie.RetirerCarteManuellement(a.Gaelle); // Gaëlle perd l'Idiot, l'immunité tombe
        a.Partie.EliminerParVote(a.Gaelle);
        Assert.That(a.Partie.Vainqueur(), Is.EqualTo(Victoire.Ange));
    }

    [Test]
    public void Personne_ne_gagne_si_tout_le_monde_est_elimine()
    {
        var a = new Aide();
        foreach (var j in a.Partie.Joueurs)
            while (j.EstEnJeu) a.Partie.RetirerCarteManuellement(j);
        Assert.That(a.Partie.Vainqueur(), Is.EqualTo(Victoire.Personne));
    }
}

public class ElectionMaireTests
{
    [Test]
    public void Le_joueur_qui_a_le_plus_de_voix_est_elu()
    {
        var a = new Aide();
        a.Nuit(n => { });
        var e = a.Partie.CommencerElectionMaire();
        e.Voter(a.Alice, a.Chloe);
        e.Voter(a.Bruno, a.Chloe);
        e.Voter(a.David, a.Emma);
        Assert.That(e.Valider(new Random(1)), Is.SameAs(a.Chloe));
        Assert.That(a.Partie.Maire, Is.SameAs(a.Chloe));
    }

    [Test]
    public void Q14_egalite_on_revote_entre_les_ex_aequo_puis_tirage_au_sort()
    {
        var a = new Aide();
        a.Nuit(n => { });
        var e = a.Partie.CommencerElectionMaire();
        e.Voter(a.Alice, a.Chloe);
        e.Voter(a.Bruno, a.Emma);
        Assert.That(e.Valider(new Random(1)), Is.Null);
        Assert.That(e.Tour, Is.EqualTo(2));
        Assert.That(e.Candidats, Is.EquivalentTo(new[] { a.Chloe, a.Emma }));
        Assert.Throws<RegleException>(() => e.Voter(a.Alice, a.David));

        e.Voter(a.Alice, a.Chloe);
        e.Voter(a.Bruno, a.Emma);
        var elu = e.Valider(new Random(1));
        Assert.That(new[] { a.Chloe, a.Emma }, Does.Contain(elu));
        Assert.That(a.Partie.Maire, Is.SameAs(elu));
    }
}
