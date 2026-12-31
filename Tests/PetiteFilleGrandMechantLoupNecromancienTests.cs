using LoupGarou.MJ;
using C = LoupGarou.Moteur.CatalogueCartes;

namespace LoupGarou.Moteur.Tests;

/// <summary>Règles validées par Coline le 31 décembre 2026.</summary>
public class PetiteFilleGrandMechantLoupNecromancienTests
{
    static AttributionJoueur A(string nom, params DefinitionCarte[] c) => new(nom, c);
    static Joueur J(Partie p, string nom) => p.Joueurs.First(j => j.Pseudo == nom);
    static int Vies(Partie p, string nom) => J(p, nom).CartesRestantes;

    static ResultatAube Nuit(Partie p, Action<Nuit>? actions = null)
    {
        var n = p.CommencerNuit();
        actions?.Invoke(n);
        return n.ConfirmerAube();
    }

    static void Eliminer(Partie p, string nom)
    {
        while (J(p, nom).EstEnJeu) p.RetirerCarteManuellement(J(p, nom));
    }

    static void Jusqua(PiloteMJ p, string id)
    {
        while (p.EtapeCourante != null && p.EtapeCourante.Role.Id != id) p.PasserEtape();
        Assert.That(p.EtapeCourante?.Role.Id, Is.EqualTo(id));
    }

    static void Matin(PiloteMJ p)
    {
        while (p.EtapeCourante != null) p.PasserEtape();
        Assert.That(p.CalculerAube() && p.ConfirmerAube(), Is.True, p.Erreur);
    }

    /// <summary>Alice est le Grand méchant loup, Bruno un loup, Chloé la Petite fille et David le Nécromancien.</summary>
    static Partie Cbea(DefinitionCarte? raceDeBruno = null, DefinitionCarte? raceDEmma = null) => new(Variante.CBEA, new OptionsPartie(), new[]
    {
        A("Alice", C.GrandMechantLoup, C.Corbeau), A("Bruno", raceDeBruno ?? C.LoupGarou, C.Voyante), A("Chloé", C.Villageois, C.PetiteFille),
        A("David", C.Villageois, C.Necromancien), A("Emma", raceDEmma ?? C.Villageois, C.Sorciere), A("Farid", C.Villageois, C.Gourgandine),
        A("Gaëlle", C.Villageois, C.Salvateur), A("Hugo", C.Villageois, C.Chevalier),
    });

    // ================================================================== Grand méchant loup

    [Test]
    public void Il_attaque_avec_les_loups_puis_seul_des_la_premiere_nuit()
    {
        var p = Cbea();
        for (int nuit = 1; nuit <= 2; nuit++)
        {
            var n = p.CommencerNuit();
            var etapes = n.EtapesDeReveil();
            Assert.That(etapes.Single(e => e.Role == C.LoupGarou).Joueurs.Select(j => j.Pseudo), Is.EqualTo(new[] { "Alice", "Bruno" }));
            var roles = etapes.Select(e => e.Role).ToList();
            Assert.That(roles.IndexOf(C.GrandMechantLoup), Is.EqualTo(roles.IndexOf(C.LoupGarou) + 1));
            n.LoupsChoisissent(J(p, "Chloé"));
            n.GrandMechantLoupAttaque(J(p, "David"));
            n.ConfirmerAube();
        }
        Assert.That((Vies(p, "Chloé"), Vies(p, "David")), Is.EqualTo((0, 0)));
    }

    [Test]
    public void Sa_victime_est_une_autre_et_jamais_un_loup()
    {
        var p = Cbea();
        var n = p.CommencerNuit();
        n.LoupsChoisissent(J(p, "Chloé"));
        foreach (var nom in new[] { "Chloé", "Bruno", "Alice" })
            Assert.Throws<RegleException>(() => n.GrandMechantLoupAttaque(J(p, nom)));
        Assert.That(n.CiblesDuGrandMechantLoup.Select(j => j.Pseudo), Is.EqualTo(new[] { "David", "Emma", "Farid", "Gaëlle", "Hugo" }));
    }

    [Test]
    public void Il_perd_son_second_reveil_quand_un_autre_loup_n_a_plus_de_carte()
    {
        var p = Cbea();
        Nuit(p);
        p.EliminerParVote(J(p, "Bruno"));
        var n = p.CommencerNuit();
        n.GrandMechantLoupAttaque(J(p, "David"));
        n.ConfirmerAube();
        Assert.That(Vies(p, "David"), Is.EqualTo(1), "Bruno n'a perdu qu'une carte");

        p.EliminerParVote(J(p, "Bruno"));
        n = p.CommencerNuit();
        Assert.That(n.EtapesDeReveil().Single(e => e.Role == C.GrandMechantLoup).PourLaForme, Is.True);
        Assert.Throws<RegleException>(() => n.GrandMechantLoupAttaque(J(p, "David")));
    }

    [Test]
    public void Un_villageois_elimine_ne_compte_pas_mais_un_loup_en_secret_oui()
    {
        var p = Cbea();
        Eliminer(p, "Hugo");
        Assert.That(p.SecondReveilPerdu, Is.False);

        foreach (var loup in new[] { true, false })
        {
            p = Cbea(raceDEmma: C.ChienLoup);
            Nuit(p, n => n.ChienLoupChoisit(loup));
            Eliminer(p, "Emma");
            Assert.That(p.SecondReveilPerdu, Is.EqualTo(loup));
        }
    }

    [Test]
    public void Salvateur_et_Sorciere_arretent_une_des_deux_attaques()
    {
        var p = Cbea();
        Nuit(p, n =>
        {
            n.LoupsChoisissent(J(p, "Chloé"));
            n.GrandMechantLoupAttaque(J(p, "David"));
            n.SalvateurProtege(J(p, "David"));
        });
        Assert.That((Vies(p, "Chloé"), Vies(p, "David")), Is.EqualTo((1, 2)));
        Nuit(p, n =>
        {
            n.LoupsChoisissent(J(p, "Chloé"));
            n.GrandMechantLoupAttaque(J(p, "David"));
            Assert.That(n.VictimesASauver.Select(j => j.Pseudo), Is.EqualTo(new[] { "Chloé", "David" }));
            n.SorciereUtilisePotionDeVie(J(p, "David"));
        });
        Assert.That((Vies(p, "Chloé"), Vies(p, "David")), Is.EqualTo((0, 2)));
    }

    [Test]
    public void Son_attaque_vaut_une_attaque_de_loups()
    {
        // Chevalier : il blesse le premier loup à sa gauche. Avec la potion de mort : deux cartes perdues.
        var p = Cbea();
        Nuit(p, n => n.GrandMechantLoupAttaque(J(p, "Hugo")));
        Assert.That(p.LoupBlesse, Is.EqualTo(J(p, "Alice")));
        Nuit(p, n => { n.GrandMechantLoupAttaque(J(p, "David")); n.SorciereUtilisePotionDeMort(J(p, "David")); });
        Assert.That(Vies(p, "David"), Is.Zero);

        // L'Ancien y résiste une fois, sans protéger la victime des loups.
        p = Cbea(raceDEmma: C.Ancien);
        var r = Nuit(p, n => { n.LoupsChoisissent(J(p, "Chloé")); n.GrandMechantLoupAttaque(J(p, "Emma")); });
        Assert.That(r.AncienResiste, Is.EqualTo(J(p, "Emma")));
        Assert.That((Vies(p, "Chloé"), Vies(p, "Emma")), Is.EqualTo((1, 2)));
        Nuit(p, n => n.GrandMechantLoupAttaque(J(p, "Emma")));
        Assert.That(Vies(p, "Emma"), Is.EqualTo(1));

        // L'infection de la première victime n'est pas gênée.
        p = Cbea(raceDeBruno: C.InfectePereDesLoups, raceDEmma: C.Ancien);
        r = Nuit(p, n => { n.LoupsChoisissent(J(p, "Chloé")); n.InfecterLaVictime(); n.GrandMechantLoupAttaque(J(p, "Emma")); });
        Assert.That((r.Infecte, r.AncienResiste), Is.EqualTo((J(p, "Chloé"), J(p, "Emma"))));
    }

    [Test]
    public void Le_MJ_ne_peut_designer_que_les_bonnes_cibles_et_la_partie_se_joue_avec_lui_seul()
    {
        var partie = Cbea();
        var p = new PiloteMJ(partie);
        p.TerminerDistribution();
        Jusqua(p, IdsCartes.LoupGarou);
        p.ValiderEtape(new ChoixEtape { Joueur1 = J(partie, "Chloé") });
        Assert.That(p.EtapeCourante.Role, Is.EqualTo(C.GrandMechantLoup));
        Assert.That(p.Candidats(p.EtapeCourante).Select(j => j.Pseudo), Has.No.Member("Chloé").And.No.Member("Bruno"));
        Assert.That(p.ValiderEtape(new ChoixEtape { Joueur1 = J(partie, "David") }), Is.True, p.Erreur);
        Matin(p);
        Assert.That((Vies(partie, "Chloé"), Vies(partie, "David")), Is.EqualTo((1, 1)));

        var prepa = new PreparationPartie { Variante = Variante.Classique };
        for (int i = 0; i < 6; i++) prepa.AjouterJoueur("J" + i);
        prepa.ChangerQuantite(C.GrandMechantLoup, 1);
        prepa.ChangerQuantite(C.Villageois, 5);
        Assert.That(prepa.PeutLancer, Is.True, string.Join(" ", prepa.Problemes()));
    }

    // ================================================================== Nécromancien

    [Test]
    public void Le_Necromancien_se_reveille_des_qu_un_joueur_n_a_plus_de_carte()
    {
        var partie = Cbea();
        var p = new PiloteMJ(partie);
        p.TerminerDistribution();
        Matin(p);
        p.EliminerParVote(J(partie, "Hugo"));
        p.PasserALaNuit();
        Assert.That(p.EtapesRestantes.Select(e => e.Role), Has.No.Member(C.Necromancien), "Hugo a encore une carte");
        Matin(p);
        p.EliminerParVote(J(partie, "Hugo"));
        p.PasserALaNuit();
        Jusqua(p, IdsCartes.Necromancien);
        Assert.That(p.EtapesRestantes, Has.Count.EqualTo(1), "en dernier");
        Assert.That(p.Consigne(p.EtapeCourante), Does.Contain("gestes : Hugo."));
        Assert.That(PiloteMJ.Saisie(p.EtapeCourante), Is.EqualTo(TypeSaisie.Aucune));
    }

    // ================================================================== Petite fille et Gourgandine

    [Test]
    public void La_Petite_fille_n_est_pas_appelee_mais_le_MJ_sait_si_elle_peut_espionner()
    {
        foreach (var bloquee in new[] { false, true })
        {
            var partie = Cbea();
            var p = new PiloteMJ(partie);
            p.TerminerDistribution();
            Assert.That(p.EtapesRestantes.Select(e => e.Role), Has.No.Member(C.PetiteFille));
            Jusqua(p, IdsCartes.Gourgandine);
            Assert.That(p.Consigne(p.EtapeCourante), Does.Contain("Touche l'épaule du joueur choisi"));
            p.ValiderEtape(new ChoixEtape { Joueur1 = J(partie, bloquee ? "Chloé" : "Hugo") });
            Jusqua(p, IdsCartes.LoupGarou);
            Assert.That(p.Consigne(p.EtapeCourante), Does.Contain(bloquee ? "(Chloé) ne peut pas espionner" : "(Chloé) peut entrouvrir les yeux"));
            Matin(p);
            p.RetirerCarte(J(partie, "Chloé"));
            p.EliminerParVote(J(partie, "Hugo"));
            p.PasserALaNuit();
            Jusqua(p, IdsCartes.LoupGarou);
            Assert.That(p.Consigne(p.EtapeCourante), Does.Not.Contain("Petite fille"), "elle a perdu sa carte");
        }
    }
}
