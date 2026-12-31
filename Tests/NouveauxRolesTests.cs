using LoupGarou.MJ;
using LoupGarou.Salon;
using C = LoupGarou.Moteur.CatalogueCartes;

namespace LoupGarou.Moteur.Tests;

/// <summary>Chien-loup, Villageois-villageois, Infecte père des loups et Chevalier : règles validées par Coline.</summary>
public class NouveauxRolesTests
{
    static AttributionJoueur A(string nom, params DefinitionCarte[] c) => new(nom, c);

    /// <summary>Alice est le Chevalier ; à sa gauche, Bruno (villageois) puis Chloé (loup) ; Farid est un loup plus loin.</summary>
    static Partie AvecChevalier() => new(Variante.CBEA, new OptionsPartie(), new[]
    {
        A("Alice", C.Villageois, C.Chevalier), A("Bruno", C.Villageois, C.Salvateur), A("Chloé", C.LoupGarou, C.Cupidon),
        A("David", C.Villageois, C.Sorciere), A("Emma", C.Villageois, C.Gourgandine), A("Farid", C.LoupGarou, C.Corbeau),
    });

    /// <summary>Un seul loup, l'Infecte (Alice), sans carte Loup-garou dans la partie.</summary>
    static Partie AvecInfecte(params DefinitionCarte[] raceDeChloe) => new(Variante.CBEA, new OptionsPartie(), new[]
    {
        A("Alice", C.InfectePereDesLoups, C.Voyante), A("Bruno", C.Villageois, C.Salvateur),
        A("Chloé", raceDeChloe.FirstOrDefault() ?? C.Villageois, C.Corbeau),
        A("David", C.Villageois, C.Sorciere), A("Emma", C.Villageois, C.Cupidon), A("Farid", C.Villageois, C.MontreurOurs),
    });

    static Partie AvecChienLoup() => new(Variante.CBEA, new OptionsPartie(), new[]
    {
        A("Alice", C.ChienLoup, C.Voyante), A("Bruno", C.LoupGarou, C.Salvateur), A("Chloé", C.VillageoisVillageois, C.Corbeau),
        A("David", C.Villageois, C.Sorciere), A("Emma", C.Villageois, C.Cupidon),
    });

    static Joueur J(Partie p, string nom) => p.Joueurs.First(j => j.Pseudo == nom);

    static ResultatAube Nuit(Partie p, Action<Nuit>? actions = null)
    {
        var n = p.CommencerNuit();
        actions?.Invoke(n);
        return n.ConfirmerAube();
    }

    /// <summary>Avance jusqu'à ce rôle en passant les autres.</summary>
    static void Jusqua(PiloteMJ p, string id)
    {
        while (p.EtapeCourante != null && p.EtapeCourante.Role.Id != id) p.PasserEtape();
        Assert.That(p.EtapeCourante?.Role.Id, Is.EqualTo(id));
    }

    static void FinirLaNuit(PiloteMJ p)
    {
        while (p.EtapeCourante != null) p.PasserEtape();
        Assert.That(p.CalculerAube() && p.ConfirmerAube(), Is.True, p.Erreur);
    }

    // ------------------------------------------------------------------ Chevalier

    static Partie ChevalierDevore(Action<Nuit>? avant = null)
    {
        var p = AvecChevalier();
        Nuit(p, n => { avant?.Invoke(n); n.LoupsChoisissent(J(p, "Alice")); });
        return p;
    }

    [Test]
    public void Chevalier_devore_blesse_le_premier_loup_a_sa_gauche()
    {
        var p = ChevalierDevore();
        Assert.That(p.LoupBlesse, Is.EqualTo(J(p, "Chloé")));
        Assert.That(J(p, "Chloé").CartesRestantes, Is.EqualTo(2), "rien avant le réveil suivant");
        Nuit(p);
        Assert.That(J(p, "Chloé").CartesRestantes, Is.EqualTo(1));
        Nuit(p);
        Assert.That(J(p, "Chloé").CartesRestantes, Is.EqualTo(1), "une seule fois");
    }

    [Test]
    public void Chevalier_bloque_se_venge_quand_meme()
    {
        var p = AvecChevalier();
        Nuit(p, n => { n.GourgandineBloque(J(p, "Alice")); n.LoupsChoisissent(J(p, "Alice")); });
        Assert.That(p.LoupBlesse, Is.EqualTo(J(p, "Chloé")));
    }

    [Test]
    public void Vote_potion_ou_amoureux_ne_declenchent_rien()
    {
        var vote = AvecChevalier();
        Nuit(vote);
        vote.EliminerParVote(J(vote, "Alice"));
        var potion = AvecChevalier();
        Nuit(potion, n => n.SorciereUtilisePotionDeMort(J(potion, "Alice")));
        var amour = AvecChevalier();
        Nuit(amour, n => { n.CupidonLie(J(amour, "Alice"), J(amour, "Bruno")); n.LoupsChoisissent(J(amour, "Bruno")); });
        foreach (var p in new[] { vote, potion, amour })
        {
            Assert.That(J(p, "Alice").CartesRestantes, Is.EqualTo(1));
            Assert.That(p.LoupBlesse, Is.Null);
        }
    }

    [Test]
    public void Chevalier_protege_sauve_ou_deja_sans_carte_ne_blesse_personne()
    {
        var protege = AvecChevalier();
        Nuit(protege, n => { n.LoupsChoisissent(J(protege, "Alice")); n.SalvateurProtege(J(protege, "Alice")); });
        var sauve = AvecChevalier();
        Nuit(sauve, n => { n.LoupsChoisissent(J(sauve, "Alice")); n.SorciereUtilisePotionDeVie(); });
        var sansCarte = AvecChevalier();
        sansCarte.RetirerCarteManuellement(J(sansCarte, "Alice"));
        Nuit(sansCarte, n => n.LoupsChoisissent(J(sansCarte, "Alice")));
        foreach (var p in new[] { protege, sauve, sansCarte }) Assert.That(p.LoupBlesse, Is.Null);
    }

    [Test]
    public void La_blessure_s_ajoute_a_la_potion_et_ignore_le_Salvateur()
    {
        var p = ChevalierDevore();
        Nuit(p, n => n.SorciereUtilisePotionDeMort(J(p, "Chloé")));
        Assert.That(J(p, "Chloé").EstEnJeu, Is.False, "deux cartes la même nuit");

        p = ChevalierDevore();
        Nuit(p, n => { n.SalvateurProtege(J(p, "Chloé")); n.SorciereUtilisePotionDeMort(J(p, "Chloé")); });
        Assert.That(J(p, "Chloé").CartesRestantes, Is.EqualTo(1), "la protection arrête la potion, pas l'épée");
    }

    [Test]
    public void Loup_blesse_elimine_avant_n_est_pas_remplace()
    {
        var p = ChevalierDevore();
        p.EliminerParVote(J(p, "Chloé"));
        p.EliminerParVote(J(p, "Chloé"));
        Nuit(p);
        Assert.That(J(p, "Farid").CartesRestantes, Is.EqualTo(2));
        Assert.That(p.LoupBlesse, Is.Null);
    }

    [Test]
    public void En_classique_le_loup_blesse_meurt()
    {
        var p = new Partie(Variante.Classique, new OptionsPartie(), new[]
        { A("Alice", C.Chevalier), A("Bruno", C.Villageois), A("Chloé", C.LoupGarou), A("David", C.LoupGarou), A("Emma", C.Villageois), A("Farid", C.Villageois) });
        Nuit(p, n => n.LoupsChoisissent(J(p, "Alice")));
        Nuit(p, n => n.LoupsChoisissent(J(p, "Bruno")));
        Assert.That(J(p, "Chloé").EstEnJeu, Is.False);
        Assert.That(J(p, "David").EstEnJeu, Is.True);
    }

    [Test]
    public void Seul_le_MJ_sait_qui_est_blesse()
    {
        var p = new PiloteMJ(AvecChevalier());
        p.TerminerDistribution();
        Jusqua(p, IdsCartes.LoupGarou);
        p.ValiderEtape(new ChoixEtape { Joueur1 = J(p.Partie, "Alice") });
        FinirLaNuit(p);
        Assert.That(string.Join("\n", p.AnnoncesDuJour[0].Lignes), Does.Not.Contain("Chloé"));
        Assert.That(string.Join("\n", p.AnnoncesDuJour[0].PourLeMJ), Does.Contain("Chloé"));
        Assert.That(EtatJoueur.Pour(p, "Chloé").Notes, Is.Empty);
    }

    // ------------------------------------------------------------------ Chien-loup

    [Test]
    public void Chien_loup_choisit_avant_les_loups_et_se_reveille_avec_eux()
    {
        var p = new PiloteMJ(AvecChienLoup());
        p.TerminerDistribution();
        Jusqua(p, IdsCartes.ChienLoup);
        Assert.That(p.ValiderEtape(new ChoixEtape { DevenirLoup = true }), Is.True, p.Erreur);
        Jusqua(p, IdsCartes.LoupGarou);
        Assert.That(p.EtapeCourante.Joueurs, Is.EqualTo(new[] { J(p.Partie, "Alice"), J(p.Partie, "Bruno") }));
        Assert.That(p.Partie.CampActuel(J(p.Partie, "Alice")), Is.EqualTo(Camp.Loups));
        FinirLaNuit(p);
        p.PersonneElimine();
        p.PasserALaNuit();
        Assert.That(p.EtapesRestantes.Select(e => e.Role.Id), Does.Not.Contain(IdsCartes.ChienLoup), "il ne choisit qu'une fois");
        Assert.That(p.EtapesRestantes.First(e => e.Role.Id == IdsCartes.LoupGarou).Joueurs, Has.Count.EqualTo(2));
    }

    [Test]
    public void Chien_loup_villageois_est_du_village()
    {
        var p = AvecChienLoup();
        Nuit(p, n => n.ChienLoupChoisit(false));
        Assert.That(J(p, "Alice").EstLoup, Is.False);
        p.EliminerParVote(J(p, "Bruno"));
        p.EliminerParVote(J(p, "Bruno"));
        Assert.That(p.Vainqueur(), Is.EqualTo(Victoire.Village));
    }

    [Test]
    public void Le_choix_du_Chien_loup_reste_secret_meme_a_son_elimination()
    {
        var p = new PiloteMJ(AvecChienLoup());
        p.TerminerDistribution();
        Jusqua(p, IdsCartes.ChienLoup);
        p.ValiderEtape(new ChoixEtape { DevenirLoup = true });
        FinirLaNuit(p);
        var alice = J(p.Partie, "Alice");
        Assert.That(EtatJoueur.Pour(p, "Alice").Notes, Has.Some.Contains("un Loup-Garou"));
        p.EliminerParVote(alice);
        p.PasserALaNuit();
        FinirLaNuit(p);
        p.EliminerParVote(alice);
        Assert.That(alice.EstEnJeu, Is.False);
        var public_ = p.AnnoncesDuJour[^1].Lignes.Concat(EtatJoueur.Pour(p, "David").Notes);
        Assert.That(string.Join("\n", public_), Does.Contain("Chien-loup").And.Not.Contain("Loup-Garou"));
    }

    [Test]
    public void La_Voyante_voit_Chien_loup_sans_le_choix()
    {
        var classique = new Partie(Variante.Classique, new OptionsPartie(), new[]
        { A("Alice", C.ChienLoup), A("Bruno", C.Voyante), A("Chloé", C.LoupGarou), A("David", C.Villageois), A("Emma", C.Villageois), A("Farid", C.Villageois) });
        var nuit = classique.CommencerNuit();
        nuit.ChienLoupChoisit(true);
        Assert.That(nuit.VoyanteRegarde(J(classique, "Alice")), Is.EqualTo(C.ChienLoup));
    }

    // ------------------------------------------------------------------ Villageois-villageois

    [Test]
    public void Tous_les_telephones_montrent_le_Villageois_villageois_des_la_distribution()
    {
        var p = new PiloteMJ(AvecChienLoup());
        foreach (var j in p.Partie.Joueurs)
        {
            var recu = (EtatJoueur)Messages.Lire(Messages.Ecrire(EtatJoueur.Pour(p, j.Pseudo)));
            Assert.That(recu.Connu, Is.EqualTo("Chloé est Villageois-villageois"));
            if (j.Pseudo != "Chloé")
                Assert.That(recu.Cartes.Select(c => c.Nom), Has.None.EqualTo("Corbeau"), "son Pouvoir reste caché");
        }
        Assert.That(J(p.Partie, "Chloé").CartesRestantes, Is.EqualTo(2), "sa Race visible reste une vie");
        p.TerminerDistribution();
        Assert.That(EtatJoueur.Pour(p, "Alice").Connu, Is.Empty, "la nuit, rien n'est envoyé");
    }

    [Test]
    public void La_carte_Villageois_villageois_n_est_jamais_de_dos_chez_son_proprietaire()
    {
        var p = new PiloteMJ(AvecChienLoup());
        var main = new CartesEnMain();
        var animations = new AnimationsJoueur(main);
        void Verifier(string moment)
        {
            main.Actualiser(EtatJoueur.Pour(p, "Chloé"));
            animations.Avancer(0.01f);
            Assert.That(main.EstVisible(0), Is.True, moment);
            Assert.That(animations.Face(0), Is.EqualTo(1), moment);
            Assert.That(main.EstVisible(1), Is.False, "le Pouvoir reste caché");
            Assert.That(animations.Face(1), Is.EqualTo(0), "le Pouvoir reste caché");
        }
        Verifier("dès la distribution");
        main.Toucher(0);
        Verifier("après un appui");
        main.ToutCacher();
        animations.RetournerSansAttendre();
        Verifier("quand le téléphone cache tout");
        p.TerminerDistribution();
        main.Actualiser(EtatJoueur.Pour(p, "Chloé"));
        animations.Avancer(0.01f);
        FinirLaNuit(p);
        Verifier("au réveil");
    }

    [Test]
    public void Sans_Villageois_villageois_rien_n_est_affiche() =>
        Assert.That(EtatJoueur.Pour(new PiloteMJ(AvecInfecte()), "Alice").Connu, Is.Empty);

    // ------------------------------------------------------------------ Infecte père des loups

    static void Infecter(Partie p, Nuit n, string victime)
    {
        n.LoupsChoisissent(J(p, victime));
        n.InfecterLaVictime();
    }

    [Test]
    public void L_Infecte_se_reveille_comme_loup_sans_carte_Loup_garou()
    {
        var p = new PiloteMJ(AvecInfecte());
        p.TerminerDistribution();
        Jusqua(p, IdsCartes.LoupGarou);
        Assert.That(p.EtapeCourante.Joueurs, Is.EqualTo(new[] { J(p.Partie, "Alice") }));
        p.ValiderEtape(new ChoixEtape { Joueur1 = J(p.Partie, "Bruno") });
        Assert.That(p.EtapeCourante.Role, Is.EqualTo(C.InfectePereDesLoups), "juste après les loups");
        p.ValiderEtape(new ChoixEtape { Infecter = true });
        Jusqua(p, IdsCartes.Sorciere);
        Assert.That(Textes(p, p.EtapeCourante), Does.Contain("Bruno"));
        FinirLaNuit(p);

        var bruno = J(p.Partie, "Bruno");
        Assert.That(bruno.CartesRestantes, Is.EqualTo(2));
        Assert.That(bruno.EstLoup, Is.True);
        Assert.That(string.Join("\n", p.AnnoncesDuJour[0].Lignes), Does.Not.Contain("Bruno"));
        Assert.That(string.Join("\n", p.AnnoncesDuJour[0].PourLeMJ), Does.Contain("Bruno est infecté"));
        Assert.That(EtatJoueur.Pour(p, "Bruno").Notes, Has.Some.Contains("infecté"));
        Assert.That(EtatJoueur.Pour(p, "Alice").Notes, Has.Some.EqualTo("Infection : déjà utilisée."));

        p.PersonneElimine();
        p.PasserALaNuit();
        Assert.That(p.EtapesRestantes.First(e => e.Role.Id == IdsCartes.LoupGarou).Joueurs, Has.Count.EqualTo(2));
        Assert.That(p.EtapesRestantes.Select(e => e.Role.Id), Has.Some.EqualTo(IdsCartes.Salvateur), "il garde son Pouvoir");
        Jusqua(p, IdsCartes.LoupGarou);
        p.ValiderEtape(new ChoixEtape { Joueur1 = J(p.Partie, "David") });
        Assert.That(p.EtapeCourante.Role, Is.EqualTo(C.InfectePereDesLoups), "appelé pour la forme");
        Assert.That(PiloteMJ.Saisie(p.EtapeCourante), Is.EqualTo(TypeSaisie.Aucune), "une seule fois par partie");
    }

    [Test]
    public void Infection_ratee_si_la_victime_est_sauvee_et_pouvoir_perdu()
    {
        var protege = AvecInfecte();
        Nuit(protege, n => { Infecter(protege, n, "Chloé"); n.SalvateurProtege(J(protege, "Chloé")); });
        var sauve = AvecInfecte();
        Nuit(sauve, n => { Infecter(sauve, n, "Chloé"); n.SorciereUtilisePotionDeVie(); });
        foreach (var p in new[] { protege, sauve })
        {
            Assert.That(J(p, "Chloé").EstLoup, Is.False);
            Assert.That(J(p, "Chloé").CartesRestantes, Is.EqualTo(2));
            Assert.That(p.InfectionUtilisee, Is.True);
            Assert.That(p.VictimeInfectee, Is.Null);
        }
    }

    [Test]
    public void L_ours_grogne_pres_d_un_infecte_des_le_reveil()
    {
        var p = AvecInfecte();
        p.RetirerCarteManuellement(J(p, "Alice"));
        p.RetirerCarteManuellement(J(p, "Bruno"));
        // Farid (Montreur) est assis entre Emma et Alice : on infecte Emma puis on écarte Alice.
        Nuit(p, n => Infecter(p, n, "Emma"));
        p.EliminerParVote(J(p, "Alice"));
        Assert.That(J(p, "Alice").EstEnJeu, Is.False);
        Assert.That(p.Vainqueur(), Is.EqualTo(Victoire.EnCours), "il reste un loup : Emma");
        Assert.That(Nuit(p).OursGrogne, Is.True);
    }

    [Test]
    public void L_Ange_infecte_ne_gagne_plus_au_premier_vote()
    {
        var p = AvecInfecte(C.Ange);
        Nuit(p, n => Infecter(p, n, "Chloé"));
        p.EliminerParVote(J(p, "Chloé"));
        Assert.That(p.AngeAGagne, Is.False);
        Assert.That(p.CampActuel(J(p, "Chloé")), Is.EqualTo(Camp.Loups));
    }

    [Test]
    public void L_Enfant_sauvage_infecte_n_est_pas_annonce_comme_devenu_loup_par_son_mentor()
    {
        var p = new PiloteMJ(AvecInfecte(C.EnfantSauvage));
        p.TerminerDistribution();
        Jusqua(p, IdsCartes.EnfantSauvage);
        p.ValiderEtape(new ChoixEtape { Joueur1 = J(p.Partie, "David") });
        Jusqua(p, IdsCartes.LoupGarou);
        p.ValiderEtape(new ChoixEtape { Joueur1 = J(p.Partie, "Chloé") });
        p.ValiderEtape(new ChoixEtape { Infecter = true });
        FinirLaNuit(p);
        Assert.That(EtatJoueur.Pour(p, "Chloé").Notes, Has.None.Contains("mentor est éliminé"));
        p.RetirerCarte(J(p.Partie, "David"));
        p.EliminerParVote(J(p.Partie, "David"));
        Assert.That(p.AnnoncesDuJour[^1].PourLeMJ, Has.None.Contains("Enfant sauvage"));
    }

    [Test]
    public void Un_infecte_empoisonne_la_meme_nuit_perd_une_carte_et_devient_loup()
    {
        var p = AvecInfecte();
        Nuit(p, n => { Infecter(p, n, "Chloé"); n.SorciereUtilisePotionDeMort(J(p, "Chloé")); });
        Assert.That(J(p, "Chloé").CartesRestantes, Is.EqualTo(1));
        Assert.That(J(p, "Chloé").EstLoup, Is.True);
    }

    [Test]
    public void Les_loups_ne_peuvent_pas_infecter_un_loup()
    {
        var p = AvecInfecte();
        var n = p.CommencerNuit();
        n.LoupsChoisissent(J(p, "Alice"));
        Assert.That(n.InfectionPossible, Is.False);
        Assert.Throws<RegleException>(() => n.InfecterLaVictime());
    }

    [Test]
    public void Infecte_avec_d_autres_loups_previent_sans_bloquer()
    {
        var p = new PreparationPartie { Variante = Variante.Classique };
        foreach (var n in new[] { "A", "B", "C", "D", "E", "F" }) p.AjouterJoueur(n);
        p.ChangerQuantite(C.Villageois, 5);
        Assert.That(p.PeutLancer, Is.False);
        p.ChangerQuantite(C.InfectePereDesLoups, 1);
        Assert.That(p.PeutLancer, Is.True, "l'Infecte suffit comme loup");
        Assert.That(p.AvertissementInfecte, Is.Null);
        foreach (var autre in new[] { C.LoupGarou, C.ChienLoup })
        {
            p.ChangerQuantite(autre, 1);
            Assert.That(p.Avertissements(), Has.Some.Contains("Infecte"));
            Assert.That(p.PeutLancer, Is.True);
            p.ChangerQuantite(autre, -1);
        }
    }
}
