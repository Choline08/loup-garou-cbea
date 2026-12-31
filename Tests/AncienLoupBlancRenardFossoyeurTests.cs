using LoupGarou.MJ;
using LoupGarou.Salon;
using C = LoupGarou.Moteur.CatalogueCartes;

namespace LoupGarou.Moteur.Tests;

/// <summary>Ancien, Loup blanc, Renard et Fossoyeur : règles validées par Coline le 30 décembre 2026.</summary>
public class AncienLoupBlancRenardFossoyeurTests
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

    // ================================================================== Ancien

    /// <summary>Alice est l'Ancien.</summary>
    static Partie AvecAncien(DefinitionCarte? pouvoirDAlice = null, DefinitionCarte? raceDeBruno = null) => new(Variante.CBEA, new OptionsPartie(), new[]
    {
        A("Alice", C.Ancien, pouvoirDAlice ?? C.Corbeau), A("Bruno", raceDeBruno ?? C.LoupGarou, C.Voyante), A("Chloé", C.Villageois, C.Salvateur),
        A("David", C.Villageois, C.Sorciere), A("Emma", C.Villageois, C.Chasseur), A("Farid", C.Villageois, C.Cupidon),
        A("Gaëlle", C.Villageois, C.IdiotDuVillage), A("Hugo", C.Villageois, C.MontreurOurs),
    });

    static Partie AncienClassique() => new(Variante.Classique, new OptionsPartie(), new[]
    {
        A("Alice", C.Ancien), A("Bruno", C.LoupGarou), A("Chloé", C.Voyante), A("David", C.Sorciere), A("Emma", C.Chasseur), A("Farid", C.Villageois),
    });

    [Test]
    public void Ancien_resiste_une_seule_fois_aux_loups_et_meurt_a_la_troisieme_attaque()
    {
        var p = AvecAncien();
        var attendu = new[] { 2, 1, 0 };
        foreach (var vies in attendu)
        {
            var r = Nuit(p, n => n.LoupsChoisissent(J(p, "Alice")));
            Assert.That(Vies(p, "Alice"), Is.EqualTo(vies));
            Assert.That(r.AncienResiste != null, Is.EqualTo(vies == 2));
        }
        Assert.That(p.PouvoirsEteints, Is.False, "éliminé par les loups : pas de punition");
    }

    [Test]
    public void Ancien_protege_ou_sauve_garde_sa_resistance()
    {
        foreach (var protege in new[] { true, false })
        {
            var p = AvecAncien();
            Nuit(p, n =>
            {
                n.LoupsChoisissent(J(p, "Alice"));
                if (protege) n.SalvateurProtege(J(p, "Alice")); else n.SorciereUtilisePotionDeVie();
            });
            Assert.That(p.AncienAResiste, Is.False);
            Assert.That(p.PotionVieUtilisee, Is.EqualTo(!protege));
            Nuit(p, n => n.LoupsChoisissent(J(p, "Alice")));
            Assert.That(Vies(p, "Alice"), Is.EqualTo(2));
            Assert.That(p.AncienAResiste, Is.True);
        }
    }

    [Test]
    public void L_infection_echoue_et_use_la_resistance()
    {
        var p = AvecAncien(raceDeBruno: C.InfectePereDesLoups);
        var r = Nuit(p, n => { n.LoupsChoisissent(J(p, "Alice")); n.InfecterLaVictime(); });
        Assert.That(r.Infecte, Is.Null);
        Assert.That(J(p, "Alice").EstLoup, Is.False);
        Assert.That(p.AncienAResiste && p.InfectionUtilisee, Is.True);
        Assert.That(Vies(p, "Alice"), Is.EqualTo(2));
    }

    [Test]
    public void Le_village_le_tue_du_premier_coup_meme_avec_ses_deux_cartes()
    {
        var vote = AvecAncien();
        Nuit(vote);
        vote.EliminerParVote(J(vote, "Alice"));

        var potion = AvecAncien();
        Nuit(potion, n =>
        {
            n.SorciereUtilisePotionDeMort(J(potion, "Alice"));
            Assert.That(potion.CartesPerduesParAttaques(n.CalculerAube().PerdentUneCarte)[J(potion, "Alice")], Is.EqualTo(2), "le MJ le voit avant le réveil");
        });

        // Résister aux loups la même nuit n'arrête pas la potion.
        var lesDeux = AvecAncien();
        Nuit(lesDeux, n => { n.LoupsChoisissent(J(lesDeux, "Alice")); n.SorciereUtilisePotionDeMort(J(lesDeux, "Alice")); });

        var tir = AvecAncien();
        Nuit(tir, n => n.LoupsChoisissent(J(tir, "Emma")));
        tir.ChasseurTire(J(tir, "Alice"));

        foreach (var p in new[] { vote, potion, lesDeux, tir })
        {
            Assert.That(J(p, "Alice").EstEnJeu, Is.False);
            Assert.That(p.PouvoirsEteints, Is.True);
        }

        var protege = AvecAncien();
        Nuit(protege, n => { n.SalvateurProtege(J(protege, "Alice")); n.SorciereUtilisePotionDeMort(J(protege, "Alice")); });
        Assert.That(Vies(protege, "Alice"), Is.EqualTo(2));
    }

    [Test]
    public void Son_amoureux_meurt_avec_lui_et_sa_carte_Chasseur_tire_encore()
    {
        var p = AvecAncien();
        Nuit(p, n => n.CupidonLie(J(p, "Alice"), J(p, "Farid")));
        p.EliminerParVote(J(p, "Alice"));
        Assert.That(J(p, "Farid").EstEnJeu, Is.False);

        p = new Partie(Variante.CBEA, new OptionsPartie(), new[]
        {
            A("Alice", C.Ancien, C.Chasseur), A("Bruno", C.LoupGarou, C.Voyante), A("Chloé", C.Villageois, C.Salvateur), A("David", C.Villageois, C.IdiotDuVillage),
        });
        Nuit(p);
        p.EliminerParVote(J(p, "Alice"));
        Assert.That(p.DecisionsEnAttente.Single().Type, Is.EqualTo(TypeDecision.ChasseurDoitTirer));
    }

    [Test]
    public void Les_loups_gardent_leur_Pouvoir_et_les_autres_sont_reveilles_pour_la_forme()
    {
        var p = AvecAncien();
        Nuit(p);
        p.EliminerParVote(J(p, "Alice"));
        Assert.That(p.Joueurs.Where(j => !j.SansPouvoir).Select(j => j.Pseudo), Is.EqualTo(new[] { "Bruno" }));

        var n = p.CommencerNuit();
        var etapes = n.EtapesDeReveil();
        Assert.That(etapes.Where(e => !e.PourLaForme).Select(e => e.Role), Is.EqualTo(new[] { C.Voyante, C.LoupGarou }));
        Assert.That(etapes.Where(e => e.PourLaForme).Select(e => e.Role), Is.EqualTo(new[] { C.Salvateur, C.Sorciere, C.MontreurOurs }));
        Assert.That(n.VoyanteRegarde(J(p, "Chloé")), Is.EqualTo(C.Salvateur));
        Assert.Throws<RegleException>(() => n.SalvateurProtege(J(p, "Bruno")));
    }

    [Test]
    public void Devenir_loup_apres_la_punition_ne_rend_pas_le_Pouvoir()
    {
        var p = AvecAncien(raceDeBruno: C.InfectePereDesLoups);
        Nuit(p);
        p.EliminerParVote(J(p, "Alice"));
        Nuit(p, n => { n.LoupsChoisissent(J(p, "David")); n.InfecterLaVictime(); });
        Assert.That(J(p, "David").EstLoup, Is.True);
        Assert.That(p.JoueurAvecCarte(IdsCartes.Sorciere), Is.Null);

        // Infecté avant, il fait partie des loups : il garde le sien.
        p = AvecAncien(raceDeBruno: C.InfectePereDesLoups);
        Nuit(p, n => { n.LoupsChoisissent(J(p, "David")); n.InfecterLaVictime(); });
        p.EliminerParVote(J(p, "Alice"));
        Assert.That(p.JoueurAvecCarte(IdsCartes.Sorciere), Is.EqualTo(J(p, "David")));
    }

    [Test]
    public void Vote_potion_et_tir_du_Chasseur_eteignent_les_pouvoirs()
    {
        var vote = AvecAncien();
        vote.RetirerCarteManuellement(J(vote, "Alice"));
        Nuit(vote);
        vote.EliminerParVote(J(vote, "Alice"));

        var potion = AvecAncien();
        potion.RetirerCarteManuellement(J(potion, "Alice"));
        Nuit(potion, n => { n.LoupsChoisissent(J(potion, "Alice")); n.SorciereUtilisePotionDeMort(J(potion, "Alice")); });

        var tir = AvecAncien();
        tir.RetirerCarteManuellement(J(tir, "Alice"));
        Nuit(tir, n => n.LoupsChoisissent(J(tir, "Emma")));
        tir.ChasseurTire(J(tir, "Alice"));

        foreach (var p in new[] { vote, potion, tir })
        {
            Assert.That(J(p, "Alice").EstEnJeu, Is.False);
            Assert.That(p.PouvoirsEteints, Is.True);
        }
    }

    [Test]
    public void Loups_et_amoureux_ne_punissent_pas()
    {
        var amour = AvecAncien();
        amour.RetirerCarteManuellement(J(amour, "Alice"));
        Nuit(amour, n => n.CupidonLie(J(amour, "Alice"), J(amour, "Farid")));
        amour.EliminerParVote(J(amour, "Farid"));
        Assert.That(J(amour, "Alice").EstEnJeu, Is.False);
        Assert.That(amour.PouvoirsEteints, Is.False);

        // Les loups l'achèvent la nuit où la Sorcière l'empoisonne aussi : l'attaque des loups passe d'abord.
        var deux = AvecAncien();
        Nuit(deux, n => n.LoupsChoisissent(J(deux, "Alice")));
        deux.RetirerCarteManuellement(J(deux, "Alice"));
        Nuit(deux, n => { n.LoupsChoisissent(J(deux, "Alice")); n.SorciereUtilisePotionDeMort(J(deux, "Alice")); });
        Assert.That(J(deux, "Alice").EstEnJeu, Is.False);
        Assert.That(deux.PouvoirsEteints, Is.False);

        // Avec ses deux cartes, c'est la potion qui prend la dernière.
        var potion = AvecAncien();
        Nuit(potion, n => n.LoupsChoisissent(J(potion, "Alice")));
        Nuit(potion, n => { n.LoupsChoisissent(J(potion, "Alice")); n.SorciereUtilisePotionDeMort(J(potion, "Alice")); });
        Assert.That(J(potion, "Alice").EstEnJeu, Is.False);
        Assert.That(potion.PouvoirsEteints, Is.True);
    }

    [Test]
    public void Une_fois_les_pouvoirs_eteints_les_cartes_restent_des_vies_mais_rien_ne_marche()
    {
        var p = AvecAncien();
        p.RetirerCarteManuellement(J(p, "Alice"));
        Nuit(p);
        p.EliminerParVote(J(p, "Alice"));

        var nuit = p.CommencerNuit();
        Assert.That(nuit.EtapesDeReveil().Select(e => e.Role), Is.EqualTo(new[] { C.Voyante, C.LoupGarou, C.Salvateur, C.Sorciere, C.MontreurOurs }));
        Assert.Throws<RegleException>(() => nuit.SorciereUtilisePotionDeMort(J(p, "Bruno")));
        nuit.LoupsChoisissent(J(p, "Emma"));
        var r = nuit.ConfirmerAube();
        Assert.That(Vies(p, "Emma"), Is.EqualTo(1), "la carte Chasseur est une vie");
        Assert.That(p.DecisionsEnAttente, Is.Empty, "le Chasseur ne tire plus");
        Assert.That(r.OursGrogne, Is.False);
        p.EliminerParVote(J(p, "Gaëlle"));
        Assert.That(Vies(p, "Gaëlle"), Is.EqualTo(1), "l'Idiot n'est plus protégé du vote");
        Assert.That(J(p, "Gaëlle").PeutVoter, Is.True);
    }

    [Test]
    public void Rendre_sa_carte_a_l_Ancien_rallume_les_pouvoirs()
    {
        var p = AvecAncien();
        p.RetirerCarteManuellement(J(p, "Alice"));
        Nuit(p);
        p.EliminerParVote(J(p, "Alice"));
        p.RendreCarteManuellement(J(p, "Alice"));
        Assert.That(p.PouvoirsEteints, Is.False);
        Assert.That(p.JoueurAvecCarte(IdsCartes.Voyante), Is.EqualTo(J(p, "Bruno")));
    }

    [Test]
    public void Ancien_en_classique()
    {
        var p = AncienClassique();
        Nuit(p, n => n.LoupsChoisissent(J(p, "Alice")));
        Assert.That(J(p, "Alice").EstEnJeu, Is.True);
        Nuit(p, n => n.LoupsChoisissent(J(p, "Alice")));
        Assert.That(J(p, "Alice").EstEnJeu, Is.False);
        Assert.That(p.PouvoirsEteints, Is.False);

        p = AncienClassique();
        Nuit(p);
        p.EliminerParVote(J(p, "Alice"));
        Assert.That(p.PouvoirsEteints, Is.True);
        Assert.That(p.CommencerNuit().EtapesDeReveil().Where(e => !e.PourLaForme).Select(e => e.Role), Is.EqualTo(new[] { C.LoupGarou }));
    }

    [Test]
    public void La_resistance_est_dite_au_MJ_seul_et_la_fin_des_pouvoirs_a_tous()
    {
        var partie = AvecAncien();
        var p = new PiloteMJ(partie);
        p.TerminerDistribution();
        Jusqua(p, IdsCartes.LoupGarou);
        p.ValiderEtape(new ChoixEtape { Joueur1 = J(partie, "Alice") });
        Matin(p);
        var annonce = p.AnnoncesDuJour.Single();
        Assert.That(annonce.Lignes[0], Is.EqualTo("Personne n'a perdu de carte cette nuit."));
        Assert.That(string.Join(" ", annonce.Lignes), Does.Not.Contain("Ancien"));
        Assert.That(annonce.PourLeMJ.Single(), Does.StartWith("Alice (Ancien) a résisté"));
        Assert.That(string.Join(" ", EtatJoueur.Pour(p, "Alice").Notes), Does.Not.Contain("résist"));

        p.EliminerParVote(J(partie, "Alice"));
        Assert.That(p.AnnoncesDuJour.Last().Lignes[0], Is.EqualTo("Alice perd ses cartes Corbeau et Ancien. Alice est éliminé."));
        Assert.That(p.AnnoncesDuJour.Last().Lignes.Last(), Does.Contain("tous les villageois perdent leurs pouvoirs"));
        Assert.That(p.AnnoncesDuJour.Last().PourLeMJ.Single(), Does.Contain("premier coup"));
        Assert.That(EtatJoueur.Pour(p, "David").Notes, Is.EqualTo(new[] { "L'Ancien a été tué par le village : les villageois, dont toi, ont perdu leurs pouvoirs." }));
        Assert.That(EtatJoueur.Pour(p, "Bruno").Notes, Is.EqualTo(new[] { "L'Ancien a été tué par le village : les villageois ont perdu leurs pouvoirs, mais tu gardes le tien." }));
        Assert.That(p.FaitsDeLaNuit.Select(f => f.Texte), Has.None.Contains("éliminé"), "un vote n'est pas un fait de la nuit");
        p.Annuler();
        Assert.That(partie.PouvoirsEteints || partie.Joueurs.Any(j => j.SansPouvoir), Is.False);

        // La nuit suivante, le MJ sait qui réveiller pour la forme, et l'ours reste annoncé.
        p.EliminerParVote(J(partie, "Alice"));
        p.PasserALaNuit();
        Jusqua(p, IdsCartes.Sorciere);
        Assert.That(p.Consigne(p.EtapeCourante), Does.Contain("pour la forme"));
        Assert.That(PiloteMJ.Saisie(p.EtapeCourante), Is.EqualTo(TypeSaisie.Aucune));
        Matin(p);
        Assert.That(p.AnnoncesDuJour.Single().Lignes.Any(l => l.StartsWith("L'ours")), Is.True);
    }

    // ================================================================== Loup blanc

    /// <summary>Alice est le Loup blanc, Bruno et Chloé des loups.</summary>
    static Partie AvecLoupBlanc() => new(Variante.CBEA, new OptionsPartie(), new[]
    {
        A("Alice", C.LoupBlanc, C.Corbeau), A("Bruno", C.LoupGarou, C.Voyante), A("Chloé", C.LoupGarou, C.Chevalier),
        A("David", C.Villageois, C.Sorciere), A("Emma", C.Villageois, C.Salvateur), A("Farid", C.Villageois, C.Cupidon),
        A("Gaëlle", C.Villageois, C.MontreurOurs), A("Hugo", C.Villageois, C.IdiotDuVillage), A("Inès", C.Villageois, C.Chasseur),
    });

    [Test]
    public void Le_Loup_blanc_joue_avec_les_loups_et_attaque_une_nuit_sur_deux()
    {
        var p = AvecLoupBlanc();
        for (int nuit = 1; nuit <= 4; nuit++)
        {
            var n = p.CommencerNuit();
            var etapes = n.EtapesDeReveil();
            Assert.That(etapes.Single(e => e.Role == C.LoupGarou).Joueurs.Select(j => j.Pseudo), Is.EqualTo(new[] { "Alice", "Bruno", "Chloé" }));
            Assert.That(etapes.Any(e => e.Role == C.LoupBlanc), Is.EqualTo(nuit % 2 == 0), $"nuit {nuit}");
            if (nuit % 2 == 1) Assert.Throws<RegleException>(() => n.LoupBlancAttaque(J(p, "Bruno")));
            else n.LoupBlancAttaque(J(p, "Bruno"));
            n.ConfirmerAube();
        }
        Assert.That(J(p, "Bruno").EstEnJeu, Is.False, "deux attaques pour deux vies");
        Assert.That(p.JoueurAvecCarte(IdsCartes.MontreurOurs), Is.Not.Null);
    }

    [Test]
    public void Il_n_attaque_que_les_autres_loups()
    {
        var p = AvecLoupBlanc();
        Nuit(p);
        var n = p.CommencerNuit();
        Assert.Throws<RegleException>(() => n.LoupBlancAttaque(J(p, "David")));
        Assert.Throws<RegleException>(() => n.LoupBlancAttaque(J(p, "Alice")));
    }

    [Test]
    public void Protection_et_potion_de_vie_arretent_son_attaque()
    {
        var p = AvecLoupBlanc();
        Nuit(p);
        Nuit(p, n => { n.LoupBlancAttaque(J(p, "Bruno")); n.SalvateurProtege(J(p, "Bruno")); });
        Assert.That(Vies(p, "Bruno"), Is.EqualTo(2));
        Nuit(p);
        // Deux victimes : la Sorcière n'en sauve qu'une, celle qu'elle choisit.
        Nuit(p, n =>
        {
            n.LoupsChoisissent(J(p, "David"));
            n.LoupBlancAttaque(J(p, "Bruno"));
            Assert.That(n.VictimesASauver.Select(j => j.Pseudo), Is.EqualTo(new[] { "David", "Bruno" }));
            Assert.Throws<RegleException>(() => n.SorciereUtilisePotionDeVie(J(p, "Emma")));
            n.SorciereUtilisePotionDeVie(J(p, "Bruno"));
        });
        Assert.That(Vies(p, "Bruno"), Is.EqualTo(2));
        Assert.That(Vies(p, "David"), Is.EqualTo(1));
    }

    [Test]
    public void Son_attaque_et_la_potion_de_mort_font_perdre_deux_cartes_mais_pas_deux_attaques_de_loups()
    {
        var p = AvecLoupBlanc();
        Nuit(p);
        Nuit(p, n => { n.LoupBlancAttaque(J(p, "Bruno")); n.SorciereUtilisePotionDeMort(J(p, "Bruno")); });
        Assert.That(J(p, "Bruno").EstEnJeu, Is.False);

        p = AvecLoupBlanc();
        Nuit(p);
        Nuit(p, n => { n.LoupsChoisissent(J(p, "Bruno")); n.LoupBlancAttaque(J(p, "Bruno")); });
        Assert.That(Vies(p, "Bruno"), Is.EqualTo(1));
    }

    static void Eliminer(Partie p, params string[] noms)
    {
        foreach (var n in noms) while (J(p, n).EstEnJeu) p.RetirerCarteManuellement(J(p, n));
    }

    [Test]
    public void Il_gagne_seul_et_bloque_les_autres_victoires()
    {
        var p = AvecLoupBlanc();
        Eliminer(p, "Bruno", "Chloé");
        Assert.That(p.Vainqueur(), Is.EqualTo(Victoire.EnCours), "plus de loup ordinaire, mais le Loup blanc est là");
        Eliminer(p, "David", "Emma", "Farid", "Gaëlle", "Hugo");
        Assert.That(p.Vainqueur(), Is.EqualTo(Victoire.EnCours));
        Eliminer(p, "Inès");
        Assert.That(p.Vainqueur(), Is.EqualTo(Victoire.LoupBlanc));

        p = AvecLoupBlanc();
        Eliminer(p, "David", "Emma", "Farid", "Gaëlle", "Hugo", "Inès");
        Assert.That(p.Vainqueur(), Is.EqualTo(Victoire.EnCours), "il ne reste que des loups");
        Eliminer(p, "Alice");
        Assert.That(p.Vainqueur(), Is.EqualTo(Victoire.Loups));
    }

    [Test]
    public void Amoureux_il_gagne_a_deux()
    {
        foreach (var aime in new[] { "Bruno", "David" })
        {
            var p = AvecLoupBlanc();
            Nuit(p, n => n.CupidonLie(J(p, "Alice"), J(p, aime)));
            Eliminer(p, p.Joueurs.Select(j => j.Pseudo).Where(x => x != "Alice" && x != aime && x != "Inès").ToArray());
            Assert.That(p.Vainqueur(), Is.EqualTo(Victoire.EnCours));
            Eliminer(p, "Inès");
            Assert.That(p.Vainqueur(), Is.EqualTo(Victoire.Amoureux));
        }
    }

    [Test]
    public void Il_compte_comme_loup_pour_l_ours_et_l_epee()
    {
        // Gaëlle (ours) est assise entre Farid et Hugo ; sans eux, ses voisins sont Emma et Inès, puis Alice.
        var p = AvecLoupBlanc();
        Eliminer(p, "Hugo", "Inès");
        Assert.That(Nuit(p).OursGrogne, Is.True);

        p = new Partie(Variante.CBEA, new OptionsPartie(), new[]
        {
            A("Alice", C.Villageois, C.Chevalier), A("Bruno", C.LoupBlanc, C.Voyante), A("Chloé", C.LoupGarou, C.Corbeau),
            A("David", C.Villageois, C.Sorciere), A("Emma", C.Villageois, C.Cupidon),
        });
        Nuit(p, n => n.LoupsChoisissent(J(p, "Alice")));
        Assert.That(p.LoupBlesse, Is.EqualTo(J(p, "Bruno")));
    }

    [Test]
    public void Sans_autre_loup_le_MJ_le_reveille_pour_la_forme()
    {
        var p = AvecLoupBlanc();
        Eliminer(p, "Bruno", "Chloé");
        Nuit(p);
        var e = p.CommencerNuit().EtapesDeReveil().Single(x => x.Role == C.LoupBlanc);
        Assert.That(e.PourLaForme, Is.True);
        Assert.That(PiloteMJ.Saisie(e), Is.EqualTo(TypeSaisie.Aucune));
    }

    [Test]
    public void La_preparation_conseille_neuf_joueurs_sans_bloquer()
    {
        PreparationPartie Prepa(int joueurs, int loups)
        {
            var p = new PreparationPartie { Variante = Variante.CBEA };
            for (int i = 0; i < joueurs; i++) p.AjouterJoueur("J" + i);
            p.ChangerQuantite(C.LoupBlanc, 1);
            p.ChangerQuantite(C.LoupGarou, loups);
            p.ChangerQuantite(C.Villageois, joueurs - loups - 1);
            foreach (var c in C.Toutes.Where(c => c.Type == TypeCarte.Pouvoir && c != C.Voleur)) p.ChangerQuantite(c, 1);
            return p;
        }
        Assert.That(Prepa(9, 2).Avertissements(), Is.Empty);
        foreach (var p in new[] { Prepa(8, 2), Prepa(9, 1) })
        {
            Assert.That(p.Avertissements(), Has.Count.EqualTo(1));
            Assert.That(p.PeutLancer, Is.True);
        }
    }

    [Test]
    public void Le_MJ_choisit_seulement_un_autre_loup_puis_la_victime_a_sauver()
    {
        var partie = AvecLoupBlanc();
        var p = new PiloteMJ(partie);
        p.TerminerDistribution();
        Matin(p);
        p.PersonneElimine();
        p.PasserALaNuit();
        Jusqua(p, IdsCartes.LoupGarou);
        p.ValiderEtape(new ChoixEtape { Joueur1 = J(partie, "Hugo") });
        Assert.That(p.EtapeCourante.Role, Is.EqualTo(C.LoupBlanc));
        Assert.That(p.Candidats(p.EtapeCourante).Select(j => j.Pseudo), Is.EqualTo(new[] { "Bruno", "Chloé" }));
        p.ValiderEtape(new ChoixEtape { Joueur1 = J(partie, "Bruno") });
        Jusqua(p, IdsCartes.Sorciere);
        Assert.That(p.Consigne(p.EtapeCourante), Does.Contain("Hugo et Bruno"));
        Assert.That(p.ValiderEtape(new ChoixEtape { Sauver = true, Victime = J(partie, "Bruno") }), Is.True, p.Erreur);
        Matin(p);
        Assert.That(Vies(partie, "Bruno"), Is.EqualTo(2));
        Assert.That(Vies(partie, "Hugo"), Is.EqualTo(1));
    }

    [Test]
    public void Loup_blanc_en_classique()
    {
        var p = new Partie(Variante.Classique, new OptionsPartie(), new[]
        {
            A("Alice", C.LoupBlanc), A("Bruno", C.LoupGarou), A("Chloé", C.LoupGarou), A("David", C.Villageois), A("Emma", C.Villageois), A("Farid", C.Villageois),
        });
        Nuit(p);
        Nuit(p, n => n.LoupBlancAttaque(J(p, "Bruno")));
        Assert.That(J(p, "Bruno").EstEnJeu, Is.False);
    }

    // ================================================================== Renard

    /// <summary>Loups : Bruno et Farid (Chien-loup). Alice est le Renard.</summary>
    static Partie AvecRenard(DefinitionCarte? raceDAlice = null) => new(Variante.CBEA, new OptionsPartie(), new[]
    {
        A("Alice", raceDAlice ?? C.Villageois, C.Renard), A("Bruno", C.LoupGarou, C.Voyante), A("Chloé", C.Villageois, C.Gourgandine),
        A("David", C.Villageois, C.Sorciere), A("Emma", C.Villageois, C.Salvateur), A("Farid", C.ChienLoup, C.Cupidon), A("Gaëlle", C.Villageois, C.Corbeau),
    });

    [Test]
    public void Le_Renard_flaire_le_joueur_et_ses_deux_voisins()
    {
        var p = AvecRenard();
        var n = p.CommencerNuit();
        n.ChienLoupChoisit(false);
        Assert.That(n.RenardFlaire(J(p, "Chloé")), Is.True, "Bruno est à côté");
        Assert.That(p.FlairPerdu, Is.False);
        n.ConfirmerAube();
        n = p.CommencerNuit();
        Assert.That(n.RenardFlaire(J(p, "Emma")), Is.False, "le Chien-loup a choisi le village");
        Assert.That(p.FlairPerdu, Is.True);
        n.ConfirmerAube();
        n = p.CommencerNuit();
        Assert.Throws<RegleException>(() => n.RenardFlaire(J(p, "Chloé")));
        Assert.That(n.EtapesDeReveil().Single(e => e.Role == C.Renard).PourLaForme, Is.True);
        Assert.That(Vies(p, "Alice"), Is.EqualTo(2));
    }

    [Test]
    public void Les_voisins_elimines_ne_comptent_pas_et_le_Chien_loup_compte_selon_son_choix()
    {
        var p = AvecRenard();
        Nuit(p, n => n.ChienLoupChoisit(true));
        Eliminer(p, "Emma");
        Nuit(p, n => Assert.That(n.RenardFlaire(J(p, "David")), Is.True, "Farid est devenu son voisin"));
    }

    [Test]
    public void Le_Renard_loup_ne_se_compte_pas_lui_meme()
    {
        var p = AvecRenard(C.LoupGarou);
        Eliminer(p, "Bruno");
        Nuit(p, n => { n.ChienLoupChoisit(false); Assert.That(n.RenardFlaire(J(p, "Alice")), Is.False); });
    }

    [Test]
    public void Bloque_ou_qui_passe_son_tour_il_garde_son_flair()
    {
        var p = AvecRenard();
        Nuit(p, n =>
        {
            n.GourgandineBloque(J(p, "Alice"));
            Assert.Throws<RegleException>(() => n.RenardFlaire(J(p, "Emma")));
        });
        Nuit(p);
        Assert.That(p.FlairPerdu, Is.False);
    }

    [Test]
    public void L_ecran_du_MJ_donne_la_reponse_et_le_Renard_la_retrouve_dans_ses_notes()
    {
        var partie = AvecRenard();
        var p = new PiloteMJ(partie);
        p.TerminerDistribution();
        Jusqua(p, IdsCartes.Renard);
        Assert.That(p.EtapesRestantes[1].Role, Is.EqualTo(C.LoupGarou), "juste avant les loups");
        p.ValiderEtape(new ChoixEtape { Joueur1 = J(partie, "Emma") });
        Assert.That(p.InfoAMontrer, Does.Contain("NON"));
        Assert.That(p.EtapeCourante.PourLaForme, Is.False, "on lui répond encore cette nuit");
        p.Continuer();
        Matin(p);
        Assert.That(EtatJoueur.Pour(p, "Alice").Notes, Is.EqualTo(new[] { "Tu as perdu ton flair.", "Nuit 1, autour de Emma : aucun loup." }));
        Assert.That(EtatJoueur.Pour(p, "Bruno").Notes, Is.Empty);
        p.PersonneElimine();
        p.PasserALaNuit();
        Jusqua(p, IdsCartes.Renard);
        Assert.That(PiloteMJ.Saisie(p.EtapeCourante), Is.EqualTo(TypeSaisie.Aucune));
        Assert.That(p.Consigne(p.EtapeCourante), Does.Contain("pour la forme"));
    }

    // ================================================================== Fossoyeur

    /// <summary>Alice est le Fossoyeur ; le pouvoir de Bruno (loup) change selon le test.</summary>
    static Partie AvecFossoyeur(DefinitionCarte pouvoirDeBruno) => new(Variante.CBEA, new OptionsPartie(), new[]
    {
        A("Alice", C.Villageois, C.Fossoyeur), A("Bruno", C.LoupGarou, pouvoirDeBruno), A("Chloé", C.Villageois, C.Cupidon),
        A("David", C.Villageois, C.Voleur), A("Emma", C.Villageois, C.Gourgandine), A("Farid", C.Villageois, C.Corbeau),
    });

    /// <summary>Bruno perd son Pouvoir, puis Alice le déterre la 2e nuit.</summary>
    static Partie Deterre(DefinitionCarte pouvoir)
    {
        var p = AvecFossoyeur(pouvoir);
        Nuit(p);
        p.EliminerParVote(J(p, "Bruno"));
        if (p.DecisionsEnAttente.Count > 0) p.ChasseurTire(J(p, "Chloé"));
        Nuit(p, n => n.FossoyeurDeterre(pouvoir));
        return p;
    }

    [Test]
    public void Le_Fossoyeur_agit_en_premier_des_la_deuxieme_nuit_et_se_sert_du_Pouvoir_aussitot()
    {
        var p = AvecFossoyeur(C.Voyante);
        var n = p.CommencerNuit();
        Assert.That(n.EtapesDeReveil().Any(e => e.Role == C.Fossoyeur), Is.False);
        n.ConfirmerAube();
        p.EliminerParVote(J(p, "Bruno"));
        Assert.That(J(p, "Bruno").EstEnJeu, Is.True, "le Pouvoir d'un joueur encore en vie peut être déterré");
        n = p.CommencerNuit();
        Assert.That(n.EtapesDeReveil()[0].Role, Is.EqualTo(C.Fossoyeur));
        n.FossoyeurDeterre(C.Voyante);
        Assert.That(n.EtapesDeReveil().Count(e => e.Role == C.Fossoyeur || e.Role == C.Voyante), Is.EqualTo(1), "un seul réveil par nuit");
        n.VoyanteRegarde(J(p, "Bruno"));
        Assert.That(p.Visions.Single().Voyante, Is.EqualTo(J(p, "Alice")));
        Assert.Throws<RegleException>(() => n.FossoyeurDeterre(C.Voyante), "une seule fois");
        Assert.That(J(p, "Alice").Pouvoir.Definition, Is.EqualTo(C.Fossoyeur));
    }

    [Test]
    public void Il_peut_attendre_et_perd_tout_avec_sa_carte()
    {
        var p = AvecFossoyeur(C.Voyante);
        Nuit(p);
        p.EliminerParVote(J(p, "Bruno"));
        Nuit(p);
        p.EliminerParVote(J(p, "Farid"));
        var n = p.CommencerNuit();
        Assert.That(p.PouvoirsADeterrer, Is.EquivalentTo(new[] { C.Voyante, C.Corbeau }));
        n.FossoyeurDeterre(C.Corbeau);
        n.ConfirmerAube();
        p.EliminerParVote(J(p, "Alice"));
        Assert.That(p.JoueurAvecCarte(IdsCartes.Corbeau), Is.Null);
        Assert.That(p.CommencerNuit().EtapesDeReveil().Select(e => e.Role), Does.Not.Contain(C.Fossoyeur));
    }

    [Test]
    public void Cupidon_et_le_Voleur_ne_se_deterrent_pas()
    {
        var p = AvecFossoyeur(C.Voyante);
        Nuit(p);
        p.RetirerCarteManuellement(J(p, "Chloé"));
        p.RetirerCarteManuellement(J(p, "David"));
        Assert.That(p.PouvoirsADeterrer, Is.Empty);
        var n = p.CommencerNuit();
        Assert.That(n.EtapesDeReveil()[0].PourLaForme, Is.True);
        Assert.Throws<RegleException>(() => n.FossoyeurDeterre(C.Cupidon));
        Assert.Throws<RegleException>(() => n.FossoyeurDeterre(C.Voyante), "Bruno a encore sa carte");
    }

    [Test]
    public void Les_potions_deja_utilisees_le_restent()
    {
        var p = AvecFossoyeur(C.Sorciere);
        Nuit(p, n => n.SorciereUtilisePotionDeMort(J(p, "Farid")));
        p.EliminerParVote(J(p, "Bruno"));
        Nuit(p, n =>
        {
            n.FossoyeurDeterre(C.Sorciere);
            Assert.Throws<RegleException>(() => n.SorciereUtilisePotionDeMort(J(p, "Bruno")));
            n.LoupsChoisissent(J(p, "Emma"));
            Assert.Throws<RegleException>(() => n.SorciereUtilisePotionDeVie(), "la potion de vie n'est pas pour lui, même si elle n'a pas servi");
        });
        Assert.That(Vies(p, "Emma"), Is.EqualTo(1));
    }

    [Test]
    public void La_Gourgandine_bloque_le_Pouvoir_deterre()
    {
        var p = Deterre(C.Voyante);
        var n = p.CommencerNuit();
        n.GourgandineBloque(J(p, "Alice"));
        Assert.Throws<RegleException>(() => n.VoyanteRegarde(J(p, "Bruno")));
    }

    [Test]
    public void Les_Pouvoirs_passifs_deterres_marchent_aussi()
    {
        var chasseur = Deterre(C.Chasseur);
        chasseur.EliminerParVote(J(chasseur, "Alice"));
        Assert.That(chasseur.DecisionsEnAttente.Single().Joueur, Is.EqualTo(J(chasseur, "Alice")));

        var chevalier = Deterre(C.Chevalier);
        Nuit(chevalier, n => n.LoupsChoisissent(J(chevalier, "Alice")));
        Assert.That(chevalier.LoupBlesse, Is.EqualTo(J(chevalier, "Bruno")));

        var ours = AvecFossoyeur(C.MontreurOurs);
        Nuit(ours);
        ours.EliminerParVote(J(ours, "Bruno"));
        Assert.That(Nuit(ours, n => n.FossoyeurDeterre(C.MontreurOurs)).OursGrogne, Is.True, "Bruno est assis à côté d'Alice");
    }

    [Test]
    public void L_immunite_de_l_Idiot_ne_sert_qu_une_fois_dans_la_partie()
    {
        // Bruno a été sauvé une fois par sa carte Idiot, puis l'a perdue : elle ne vaut plus rien.
        var p = AvecFossoyeur(C.IdiotDuVillage);
        Nuit(p);
        p.EliminerParVote(J(p, "Bruno"));
        Assert.That(Vies(p, "Bruno"), Is.EqualTo(2));
        p.EliminerParVote(J(p, "Bruno"));
        Nuit(p, n => n.FossoyeurDeterre(C.IdiotDuVillage));
        p.EliminerParVote(J(p, "Alice"));
        Assert.That(Vies(p, "Alice"), Is.EqualTo(1));

        // Perdue la nuit, sans avoir servi : elle protège encore.
        p = AvecFossoyeur(C.IdiotDuVillage);
        Nuit(p, n => n.LoupsChoisissent(J(p, "Bruno")));
        Nuit(p, n => n.FossoyeurDeterre(C.IdiotDuVillage));
        p.EliminerParVote(J(p, "Alice"));
        Assert.That(Vies(p, "Alice"), Is.EqualTo(2));
        Assert.That(J(p, "Alice").PeutVoter, Is.False);
    }

    [Test]
    public void L_Ancien_eteint_aussi_le_Pouvoir_deterre()
    {
        var p = new Partie(Variante.CBEA, new OptionsPartie(), new[]
        {
            A("Alice", C.Villageois, C.Fossoyeur), A("Bruno", C.LoupGarou, C.Voyante), A("Chloé", C.Ancien, C.Corbeau),
            A("David", C.Villageois, C.Sorciere), A("Emma", C.Villageois, C.Salvateur),
        });
        Nuit(p);
        p.EliminerParVote(J(p, "Bruno"));
        Nuit(p, n => n.FossoyeurDeterre(C.Voyante));
        p.EliminerParVote(J(p, "Chloé"));
        Assert.That(p.JoueurAvecCarte(IdsCartes.Voyante), Is.Null);
        Assert.That(p.CommencerNuit().EtapesDeReveil().Where(e => !e.PourLaForme).Select(e => e.Role), Is.EqualTo(new[] { C.LoupGarou }));
    }

    [Test]
    public void L_ecran_du_MJ_garde_le_secret_du_Fossoyeur_et_l_annulation_le_rend()
    {
        var partie = AvecFossoyeur(C.Voyante);
        var p = new PiloteMJ(partie);
        p.TerminerDistribution();
        Matin(p);
        p.EliminerParVote(J(partie, "Bruno"));
        p.PasserALaNuit();
        Assert.That(p.SaisieCourante, Is.EqualTo(TypeSaisie.CartePerdue));
        Assert.That(p.ValiderEtape(new ChoixEtape { Carte = C.Voyante }), Is.True, p.Erreur);
        p.Annuler();
        Assert.That(J(partie, "Alice").PouvoirDeterre, Is.Null);
        p.ValiderEtape(new ChoixEtape { Carte = C.Voyante });
        Assert.That(p.EtapeCourante.Role, Is.EqualTo(C.Fossoyeur), "la seconde question se pose au même réveil");
        Assert.That(p.EtapesRestantes.Select(e => e.Role), Does.Not.Contain(C.Voyante));
        Assert.That(p.ValiderEtape(new ChoixEtape { Joueur1 = J(partie, "Bruno") }), Is.True, p.Erreur);
        Assert.That(p.InfoAMontrer, Does.Contain("au Fossoyeur").And.Contain("Loup-garou"));
        p.Continuer();
        Assert.That(p.EtapeCourante.Role, Is.Not.EqualTo(C.Fossoyeur));
        Matin(p);
        Assert.That(string.Join(" ", p.AnnoncesDuJour.SelectMany(a => a.Lignes)), Does.Not.Contain("Fossoyeur"));
        Assert.That(EtatJoueur.Pour(p, "Alice").Notes[0], Does.StartWith("Tu as déterré Voyante"));
        Assert.That(EtatJoueur.Pour(p, "Bruno").Notes, Is.Empty);
        p.PersonneElimine();
        p.PasserALaNuit();
        Assert.That(p.EtapeCourante.Role, Is.EqualTo(C.Fossoyeur));
        Assert.That(p.EtapeCourante.PourLaForme, Is.False);
        Assert.That(p.SaisieCourante, Is.EqualTo(TypeSaisie.Aucune), "il a déjà pris son pouvoir");
        p.PasserEtape();
        Assert.That(p.EtapeCourante.Role, Is.EqualTo(C.Fossoyeur));
        Assert.That(p.SaisieCourante, Is.EqualTo(TypeSaisie.UnJoueur), "il peut s'en servir chaque nuit");
    }

    [Test]
    public void Deterrer_le_Juge_begue_demande_son_signe()
    {
        var partie = AvecFossoyeur(C.JugeBegue);
        var p = new PiloteMJ(partie);
        p.TerminerDistribution();
        Matin(p);
        p.EliminerParVote(J(partie, "Bruno"));
        p.PasserALaNuit();
        p.ValiderEtape(new ChoixEtape { Carte = C.JugeBegue });
        Assert.That(Fossoyeur.AMimer(partie, J(partie, "Alice")), Does.Contain("signe"));
        Matin(p);
        Assert.That(p.JugeBeguePeutAgir, Is.True);
    }

    [Test]
    public void Les_deux_questions_se_posent_chaque_nuit_meme_sans_aucun_pouvoir()
    {
        var p = new PiloteMJ(AvecFossoyeur(C.Voyante));
        p.TerminerDistribution();
        Matin(p);
        for (int nuit = 2; nuit <= 3; nuit++)
        {
            p.PersonneElimine();
            p.PasserALaNuit();
            Assert.That((p.EtapeCourante.Role, p.SecondeQuestion), Is.EqualTo((C.Fossoyeur, false)));
            p.PasserEtape();
            Assert.That((p.EtapeCourante.Role, p.SecondeQuestion), Is.EqualTo((C.Fossoyeur, true)));
            Assert.That(Fossoyeur.AMimer(p.Partie, J(p.Partie, "Alice")), Does.StartWith("Rien à mimer"));
            p.Annuler();
            Assert.That(p.SecondeQuestion, Is.False);
            p.PasserEtape();
            p.PasserEtape();
            Assert.That((p.EtapeCourante.Role != C.Fossoyeur, p.SecondeQuestion), Is.EqualTo((true, false)));
            Matin(p);
        }
    }

    [Test]
    public void Avec_la_Sorciere_seule_la_potion_de_mort_sert()
    {
        var partie = AvecFossoyeur(C.Sorciere);
        var p = new PiloteMJ(partie);
        p.TerminerDistribution();
        Matin(p);
        p.EliminerParVote(J(partie, "Bruno"));
        p.PasserALaNuit();
        p.ValiderEtape(new ChoixEtape { Carte = C.Sorciere });
        Assert.That(p.SaisieCourante, Is.EqualTo(TypeSaisie.UnJoueur));
        Assert.That(p.ValiderEtape(new ChoixEtape { Joueur1 = J(partie, "Farid") }), Is.True, p.Erreur);
        Assert.That(p.EtapesRestantes.Select(e => e.Role), Does.Not.Contain(C.Sorciere));
        Matin(p);
        Assert.That(Vies(partie, "Farid"), Is.EqualTo(1));
        Assert.That(string.Join(" ", EtatJoueur.Pour(p, "Alice").Notes), Does.Not.Contain("Potion de vie").And.Contain("potion de mort seulement"));
        p.PersonneElimine();
        p.PasserALaNuit();
        p.PasserEtape();
        Assert.That(p.SaisieCourante, Is.EqualTo(TypeSaisie.Aucune), "la potion a servi");
    }

    [Test]
    public void Chaque_Pouvoir_a_son_texte_a_mimer()
    {
        foreach (var c in new[] { C.Voyante, C.Salvateur, C.Corbeau, C.Gourgandine, C.Renard, C.Sorciere, C.JugeBegue, C.PetiteFille })
        {
            var p = Deterre(c);
            Assert.That(Fossoyeur.AMimer(p, J(p, "Alice")), Does.Not.StartWith("Rien à mimer"), c.Nom);
        }
        var chasseur = Deterre(C.Chasseur);
        Assert.That(Fossoyeur.AMimer(chasseur, J(chasseur, "Alice")), Does.Contain("tout seul"));
    }

    [Test]
    public void Fossoyeur_en_classique()
    {
        var p = new Partie(Variante.Classique, new OptionsPartie(), new[]
        {
            A("Alice", C.Fossoyeur), A("Bruno", C.Voyante), A("Chloé", C.LoupGarou), A("David", C.Villageois), A("Emma", C.Villageois), A("Farid", C.Villageois),
        });
        Nuit(p, n => n.LoupsChoisissent(J(p, "Bruno")));
        Nuit(p, n => { n.FossoyeurDeterre(C.Voyante); Assert.That(n.VoyanteRegarde(J(p, "Chloé")), Is.EqualTo(C.LoupGarou)); });
    }
}
