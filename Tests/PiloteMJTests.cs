using LoupGarou.MJ;
using C = LoupGarou.Moteur.CatalogueCartes;

namespace LoupGarou.Moteur.Tests;

public class PreparationTests
{
    static PreparationPartie HuitJoueursCBEA()
    {
        var p = new PreparationPartie { Variante = Variante.CBEA };
        foreach (var n in new[] { "Alice", "Bruno", "Chloé", "David", "Emma", "Farid", "Gaëlle", "Hugo" })
            p.AjouterJoueur(n);
        p.ChangerQuantite(C.LoupGarou, 2);
        p.ChangerQuantite(C.Villageois, 4);
        p.ChangerQuantite(C.Soeur, 2);
        foreach (var c in new[] { C.Sorciere, C.Gourgandine, C.Salvateur, C.Voyante, C.Chasseur, C.Corbeau, C.IdiotDuVillage, C.MontreurOurs, C.Cupidon })
            p.ChangerQuantite(c, 1);
        return p;
    }

    [Test]
    public void Une_preparation_complete_peut_etre_lancee()
    {
        var p = HuitJoueursCBEA();
        Assert.That(p.Problemes(), Is.Empty);
        var partie = p.Creer(new System.Random(1));
        Assert.That(partie.Joueurs, Has.Count.EqualTo(8));
        Assert.That(partie.CartesEcartees, Has.Count.EqualTo(1));
        Assert.That(partie.Joueurs.All(j => j.Race != null && j.Pouvoir != null), Is.True);
    }

    [Test]
    public void CBEA_il_faut_une_Race_par_joueur()
    {
        var p = HuitJoueursCBEA();
        p.ChangerQuantite(C.Villageois, -1);
        Assert.That(p.Problemes(), Has.Some.Contains("cartes Race"));
        Assert.Throws<RegleException>(() => p.Creer(new System.Random(1)));
    }

    [Test]
    public void Les_Pouvoirs_sont_uniques_et_les_Soeurs_vont_par_deux()
    {
        var p = new PreparationPartie();
        p.ChangerQuantite(C.Voyante, 3);
        p.ChangerQuantite(C.Soeur, 5);
        Assert.That(p.Quantite(C.Voyante), Is.EqualTo(1));
        Assert.That(p.Quantite(C.Soeur), Is.EqualTo(2));
    }

    [Test]
    public void Les_pseudos_en_double_sont_refuses()
    {
        var p = HuitJoueursCBEA();
        p.Pseudos[1] = "alice";
        Assert.That(p.Problemes(), Has.Some.Contains("plusieurs fois"));
    }

    [Test]
    public void Le_minimum_est_de_4_joueurs_en_CBEA_et_de_6_en_classique()
    {
        foreach (var (variante, min) in new[] { (Variante.CBEA, 4), (Variante.Classique, 6) })
        {
            var p = new PreparationPartie { Variante = variante };
            for (int i = 0; i < min - 1; i++) p.AjouterJoueur("J" + i);
            Assert.That(p.Problemes(), Has.Some.Contains($"entre {min} et 18"));
            p.AjouterJoueur("dernier");
            p.ChangerQuantite(C.LoupGarou, 1);
            p.ChangerQuantite(C.Villageois, min - 1);
            if (variante == Variante.CBEA)
                foreach (var c in new[] { C.Sorciere, C.Voyante, C.Chasseur, C.Corbeau }) p.ChangerQuantite(c, 1);
            Assert.That(p.Problemes(), Is.Empty);
            Assert.That(p.Creer(new System.Random(1)).Joueurs, Has.Count.EqualTo(min));
        }
    }

    [Test]
    public void La_variante_classique_est_choisie_d_office() =>
        Assert.That(new PreparationPartie().Variante, Is.EqualTo(Variante.Classique));

    [Test]
    public void Les_cartes_sont_rangees_par_camp_des_plus_connues_aux_plus_niches()
    {
        // Liste validée par Coline le 30/12 ; Petite fille, Grand méchant loup et Nécromancien ajoutés ensuite.
        var village = new[] { C.Villageois, C.Voyante, C.Sorciere, C.Chasseur, C.Cupidon, C.PetiteFille, C.Voleur, C.Salvateur, C.IdiotDuVillage, C.Ancien,
            C.Soeur, C.Corbeau, C.Renard, C.MontreurOurs, C.Chevalier, C.VillageoisVillageois, C.JugeBegue, C.Gourgandine, C.Fossoyeur, C.Necromancien };
        var p = new PreparationPartie();
        var groupes = p.CartesParCamp().ToList();
        Assert.That(groupes.Select(g => g.titre), Is.EqualTo(new[] { "Village", "Loups", "Camp variable", "Solitaires" }));
        Assert.That(groupes[0].cartes, Is.EqualTo(village));
        Assert.That(groupes[1].cartes, Is.EqualTo(new[] { C.LoupGarou, C.GrandMechantLoup, C.InfectePereDesLoups }));
        Assert.That(groupes[2].cartes, Is.EqualTo(new[] { C.EnfantSauvage, C.ChienLoup }));
        Assert.That(groupes[3].cartes, Is.EqualTo(new[] { C.LoupBlanc, C.Ange }));

        p.Variante = Variante.CBEA;
        Assert.That(p.CartesParCamp().First().cartes, Is.EqualTo(new[] { C.Villageois, C.Ancien, C.Soeur, C.VillageoisVillageois }));
        Assert.That(p.Pouvoirs, Is.EqualTo(village.Where(c => c.Type == TypeCarte.Pouvoir)));
        Assert.That(p.CartesParCamp().SelectMany(g => g.cartes).Concat(p.Pouvoirs), Is.EquivalentTo(C.Toutes));
    }

    [Test]
    public void Reinitialiser_remet_toutes_les_cartes_a_zero_et_garde_les_joueurs()
    {
        var p = HuitJoueursCBEA();
        p.ChangerQuantite(C.Voleur, 1);
        p.MettreDeCote(C.Cupidon);
        p.ReinitialiserCartes();
        Assert.That(C.Toutes.Sum(c => p.Quantite(c) + p.QuantiteDeCote(c)), Is.Zero);
        Assert.That(p.Pseudos, Has.Count.EqualTo(8));
        Assert.That(p.Variante, Is.EqualTo(Variante.CBEA));
    }
}

public class PiloteMJTests
{
    static (Aide a, PiloteMJ pilote) Nouvelle(OptionsPartie? options = null)
    {
        var a = new Aide(options);
        return (a, new PiloteMJ(a.Partie, new System.Random(1)));
    }

    static string[] Roles(PiloteMJ p) => p.EtapesRestantes.Select(e => e.Role.Id).ToArray();

    [Test]
    public void La_premiere_nuit_suit_l_ordre_de_reveil_de_la_premiere_nuit()
    {
        var (_, p) = Nouvelle();
        Assert.That(Roles(p), Is.EqualTo(new[]
        {
            IdsCartes.EnfantSauvage, IdsCartes.Gourgandine, IdsCartes.Voyante, IdsCartes.LoupGarou,
            IdsCartes.Salvateur, IdsCartes.Sorciere, IdsCartes.Corbeau, IdsCartes.Soeur, IdsCartes.MontreurOurs,
        }));
    }

    [Test]
    public void Un_role_bloque_par_la_Gourgandine_est_reveille_mais_sans_saisie()
    {
        var (a, p) = Nouvelle();
        Assert.That(p.ValiderEtape(new ChoixEtape { Joueur1 = a.Alice }), Is.True); // Enfant sauvage → mentor Alice
        Assert.That(p.ValiderEtape(new ChoixEtape { Joueur1 = a.David }), Is.True); // Gourgandine bloque David (Voyante)
        var voyante = p.EtapeCourante;
        Assert.That(voyante.Role.Id, Is.EqualTo(IdsCartes.Voyante));
        Assert.That(voyante.Bloque, Is.True);
        Assert.That(PiloteMJ.Saisie(voyante), Is.EqualTo(TypeSaisie.Aucune));
        Assert.That(p.Consigne(voyante), Does.Contain("ne peut pas utiliser son pouvoir"));
    }

    [Test]
    public void La_Voyante_recoit_la_carte_a_montrer_avant_de_passer_a_la_suite()
    {
        var (a, p) = Nouvelle();
        p.PasserEtape(); // Enfant sauvage
        p.PasserEtape(); // Gourgandine
        p.ValiderEtape(new ChoixEtape { Joueur1 = a.Alice });
        Assert.That(p.InfoAMontrer, Does.Contain("Sorcière"));
        Assert.That(p.CarteAMontrer, Is.EqualTo(C.Sorciere));
        Assert.That(p.JoueurRegarde, Is.EqualTo(a.Alice));
        Assert.That(p.EtapeCourante.Role.Id, Is.EqualTo(IdsCartes.Voyante));
        p.Continuer();
        Assert.That(p.CarteAMontrer, Is.Null);
        Assert.That(p.EtapeCourante.Role.Id, Is.EqualTo(IdsCartes.LoupGarou));
    }

    [Test]
    public void Classique_la_Voyante_voit_l_unique_carte_du_joueur()
    {
        var partie = new Partie(Variante.Classique, new OptionsPartie(), new[]
        {
            new AttributionJoueur("A", C.LoupGarou), new AttributionJoueur("B", C.Voyante),
            new AttributionJoueur("C", C.Villageois), new AttributionJoueur("D", C.Villageois),
            new AttributionJoueur("E", C.Villageois), new AttributionJoueur("F", C.Villageois),
        });
        var p = new PiloteMJ(partie);
        Assert.That(p.EtapeCourante.Role.Id, Is.EqualTo(IdsCartes.Voyante));
        p.ValiderEtape(new ChoixEtape { Joueur1 = partie.Joueurs[0] });
        Assert.That(p.CarteAMontrer, Is.EqualTo(C.LoupGarou));
    }

    [Test]
    public void Une_regle_enfreinte_affiche_un_message_et_reste_sur_l_etape()
    {
        var (a, p) = Nouvelle();
        p.PasserEtape(); // Enfant sauvage
        Assert.That(p.ValiderEtape(new ChoixEtape { Joueur1 = a.Bruno }), Is.False); // la Gourgandine se choisit
        Assert.That(p.Erreur, Does.Contain("elle-même"));
        Assert.That(p.EtapeCourante.Role.Id, Is.EqualTo(IdsCartes.Gourgandine));
    }

    static void PasserJusquA(PiloteMJ p, string role)
    {
        while (p.EtapeCourante != null && p.EtapeCourante.Role.Id != role) p.PasserEtape();
    }

    [Test]
    public void Nuit_complete_puis_aube_confirmee_par_le_MJ()
    {
        var (a, p) = Nouvelle();
        PasserJusquA(p, IdsCartes.LoupGarou);
        p.ValiderEtape(new ChoixEtape { Joueur1 = a.David });
        PasserJusquA(p, null!);
        Assert.That(p.CalculerAube(), Is.True);
        Assert.That(p.Phase, Is.EqualTo(Phase.Aube));
        Assert.That(p.AubeProposee.PerdentUneCarte, Is.EqualTo(new[] { a.David }));
        Assert.That(p.ConfirmerAube(), Is.True);
        Assert.That(a.David.Pouvoir.Perdue, Is.True);
        Assert.That(p.Phase, Is.EqualTo(Phase.Jour));
        Assert.That(p.EtapeDuJour, Is.EqualTo(EtapeJour.ElectionMaire));
    }

    [Test]
    public void Le_MJ_peut_corriger_les_pertes_de_l_aube()
    {
        var (a, p) = Nouvelle();
        PasserJusquA(p, IdsCartes.LoupGarou);
        p.ValiderEtape(new ChoixEtape { Joueur1 = a.David });
        PasserJusquA(p, null!);
        p.CalculerAube();
        p.ConfirmerAube(new[] { a.Chloe });
        Assert.That(a.David.CartesRestantes, Is.EqualTo(2));
        Assert.That(a.Chloe.CartesRestantes, Is.EqualTo(1));
    }

    [Test]
    public void La_Sorciere_peut_utiliser_ses_deux_potions_la_meme_nuit()
    {
        var (a, p) = Nouvelle();
        PasserJusquA(p, IdsCartes.LoupGarou);
        p.ValiderEtape(new ChoixEtape { Joueur1 = a.David });
        PasserJusquA(p, IdsCartes.Sorciere);
        Assert.That(PiloteMJ.Saisie(p.EtapeCourante), Is.EqualTo(TypeSaisie.Sorciere));
        Assert.That(p.Consigne(p.EtapeCourante), Does.Contain("David"));
        Assert.That(p.ValiderEtape(new ChoixEtape { Sauver = true, Joueur1 = a.Chloe }), Is.True);
        PasserJusquA(p, null!);
        p.CalculerAube();
        Assert.That(p.AubeProposee.PerdentUneCarte, Is.EqualTo(new[] { a.Chloe }));
    }

    [Test]
    public void Loups_et_potion_de_mort_le_MJ_voit_deux_pertes_annonce_sans_cause_et_peut_annuler()
    {
        var (a, p) = Nouvelle();
        PasserJusquA(p, IdsCartes.LoupGarou);
        p.ValiderEtape(new ChoixEtape { Joueur1 = a.David });
        PasserJusquA(p, IdsCartes.Sorciere);
        p.ValiderEtape(new ChoixEtape { Joueur1 = a.David });
        PasserJusquA(p, null!);
        p.CalculerAube();
        Assert.That(p.AubeProposee.PerdentUneCarte, Is.EqualTo(new[] { a.David, a.David }));

        p.ConfirmerAube();
        Assert.That(a.David.EstEnJeu, Is.False);
        var matin = p.AnnoncesDuJour.Single();
        Assert.That(matin.Lignes[0], Is.EqualTo("David perd ses cartes Voyante et Villageois. David est éliminé."));
        Assert.That(matin.PourLeMJ[0], Is.EqualTo("David perd Voyante et Villageois : deux attaques dans la nuit."));

        p.Annuler();
        Assert.That(a.David.CartesRestantes, Is.EqualTo(2));
        p.ConfirmerAube(new[] { a.David }); // le MJ peut ramener la perte à une carte
        Assert.That(a.David.CartesRestantes, Is.EqualTo(1));
    }

    static void NuitVide(PiloteMJ p)
    {
        PasserJusquA(p, null!);
        p.CalculerAube();
        p.ConfirmerAube();
    }

    [Test]
    public void Journee_election_du_maire_puis_vote_physique_puis_nuit()
    {
        var (a, p) = Nouvelle();
        NuitVide(p);
        Assert.That(p.ElireMaire(a.Chloe), Is.True);
        Assert.That(p.EtapeDuJour, Is.EqualTo(EtapeJour.Vote));
        Assert.That(p.PasserALaNuit(), Is.False);
        Assert.That(p.EliminerParVote(a.Farid), Is.True);
        Assert.That(a.Farid.Pouvoir.Perdue, Is.True);
        Assert.That(p.EtapeDuJour, Is.EqualTo(EtapeJour.FinDeJour));
        Assert.That(p.PasserALaNuit(), Is.True);
        Assert.That(p.Phase, Is.EqualTo(Phase.Nuit));
        Assert.That(a.Partie.NumeroNuit, Is.EqualTo(2));
    }

    [Test]
    public void Le_Chasseur_doit_tirer_avant_la_suite_de_la_journee()
    {
        var (a, p) = Nouvelle();
        PasserJusquA(p, IdsCartes.LoupGarou);
        p.ValiderEtape(new ChoixEtape { Joueur1 = a.Emma }); // Emma perd sa carte Chasseur
        NuitVide(p);
        Assert.That(p.EtapeDuJour, Is.EqualTo(EtapeJour.Decision));
        Assert.That(p.DecisionCourante.Type, Is.EqualTo(TypeDecision.ChasseurDoitTirer));
        Assert.That(p.SaisirDecision(a.Alice), Is.True);
        Assert.That(a.Alice.Pouvoir.Perdue, Is.True);
        Assert.That(p.EtapeDuJour, Is.EqualTo(EtapeJour.ElectionMaire));
    }

    [Test]
    public void Le_Juge_begue_montre_son_signe_la_premiere_nuit_seulement([Values] bool bloque)
    {
        var a = new Aide(new OptionsPartie(), C.JugeBegue);
        var p = new PiloteMJ(a.Partie);
        p.TerminerDistribution();
        PasserJusquA(p, IdsCartes.Gourgandine);
        if (bloque) p.ValiderEtape(new ChoixEtape { Joueur1 = a.Chloe });
        PasserJusquA(p, IdsCartes.JugeBegue);
        Assert.That(p.EtapesRestantes.Select(e => e.Role), Is.EqualTo(new[] { C.JugeBegue }));
        Assert.That(p.EtapeCourante.Bloque, Is.False);
        Assert.That(PiloteMJ.Saisie(p.EtapeCourante), Is.EqualTo(TypeSaisie.Aucune));
        Assert.That(p.Consigne(p.EtapeCourante), Does.Contain("Chloé").And.Contain("signe"));
        NuitVide(p);
        Assert.That(p.JugeBeguePeutAgir, Is.True);
        p.PersonneElimine();
        Assert.That(p.PasserALaNuit(), Is.True);
        Assert.That(p.EtapesRestantes.Select(e => e.Role), Does.Not.Contain(C.JugeBegue));
    }

    [Test]
    public void Le_Juge_begue_ajoute_un_second_vote()
    {
        // Partie sur mesure où A a le Juge bègue.
        var partie = new Partie(Variante.CBEA, new OptionsPartie { ModeEgalite = ModeEgalite.MaireTranche }, new[]
        {
            new AttributionJoueur("A", C.LoupGarou, C.JugeBegue), new AttributionJoueur("B", C.Villageois, C.Voyante),
            new AttributionJoueur("C", C.Villageois, C.Salvateur), new AttributionJoueur("D", C.Villageois, C.Corbeau),
            new AttributionJoueur("E", C.Villageois, C.Sorciere),
        });
        var p = new PiloteMJ(partie);
        NuitVide(p);
        p.ElireMaire(partie.Joueurs[1]);
        Assert.That(p.JugeBeguePeutAgir, Is.True);
        Assert.That(p.JugeBegueDemandeUnSecondVote(), Is.True);
        Assert.That(p.JugeBeguePeutAgir, Is.False);
        p.EliminerParVote(partie.Joueurs[2]);
        Assert.That(p.EtapeDuJour, Is.EqualTo(EtapeJour.Vote));
        p.PersonneElimine();
        Assert.That(p.EtapeDuJour, Is.EqualTo(EtapeJour.FinDeJour));
    }

    [Test]
    public void Vote_dans_l_application_avec_le_Corbeau_et_egalite_tranchee_par_le_maire()
    {
        var (a, p) = Nouvelle(new OptionsPartie { ModeVote = ModeVote.DansApplication, ModeEgalite = ModeEgalite.MaireTranche });
        PasserJusquA(p, IdsCartes.Corbeau);
        p.ValiderEtape(new ChoixEtape { Joueur1 = a.Bruno });
        PasserJusquA(p, null!);
        p.CalculerAube();
        p.ConfirmerAube();

        Assert.That(p.OuvrirUrne(), Is.True);
        foreach (var j in a.Partie.Joueurs) p.SaisirBulletin(j, a.Chloe);
        Assert.That(p.ValiderElection(), Is.True);
        Assert.That(a.Partie.Maire, Is.EqualTo(a.Chloe));

        p.OuvrirUrne();
        var vote = p.VoteEnCours;
        p.SaisirBulletin(a.Alice, a.David);
        p.SaisirBulletin(a.Bruno, a.David); // David : 2 voix ; Bruno : 2 voix du Corbeau
        Assert.That(vote.Decompter().Egalite, Is.True);
        Assert.That(p.ValiderVote(), Is.False);
        Assert.That(p.Erreur, Does.Contain("maire"));
        Assert.That(p.ValiderVote(a.Bruno), Is.True);
        Assert.That(a.Bruno.Pouvoir.Perdue, Is.True);
        Assert.That(p.EtapeDuJour, Is.EqualTo(EtapeJour.FinDeJour));
    }

    [Test]
    public void La_victoire_est_annoncee_et_le_MJ_peut_continuer_pour_corriger()
    {
        var partie = new Partie(Variante.Classique, new OptionsPartie { ModeEgalite = ModeEgalite.MaireTranche }, new[]
        {
            new AttributionJoueur("A", C.LoupGarou), new AttributionJoueur("B", C.Villageois),
            new AttributionJoueur("C", C.Villageois), new AttributionJoueur("D", C.Villageois),
            new AttributionJoueur("E", C.Villageois), new AttributionJoueur("F", C.Villageois),
        });
        var p = new PiloteMJ(partie);
        NuitVide(p);
        p.ElireMaire(partie.Joueurs[1]);
        p.EliminerParVote(partie.Joueurs[0]);
        Assert.That(p.Phase, Is.EqualTo(Phase.Fin));
        Assert.That(p.Vainqueur, Is.EqualTo(Victoire.Village));

        p.ContinuerMalgreLaVictoire();
        p.RendreCarte(partie.Joueurs[0]);
        Assert.That(p.Phase, Is.EqualTo(Phase.Jour));
        Assert.That(partie.Joueurs[0].EstEnJeu, Is.True);
    }

    [Test]
    public void Le_Voleur_ne_voit_que_les_Pouvoirs_hors_jeu_en_CBEA()
    {
        var partie = new Partie(Variante.CBEA, new OptionsPartie(), new[]
        {
            new AttributionJoueur("A", C.LoupGarou, C.Voleur), new AttributionJoueur("B", C.Villageois, C.Voyante),
            new AttributionJoueur("C", C.Villageois, C.Salvateur), new AttributionJoueur("D", C.Villageois, C.Corbeau),
            new AttributionJoueur("E", C.Villageois, C.Sorciere),
        }, new[] { C.Chasseur, C.Villageois });
        var p = new PiloteMJ(partie);
        Assert.That(p.EtapeCourante.Role.Id, Is.EqualTo(IdsCartes.Voleur));
        Assert.That(p.CartesPourLeVoleur, Is.EqualTo(new[] { C.Chasseur }));
        Assert.That(p.ValiderEtape(new ChoixEtape { Carte = C.Chasseur }), Is.True);
        Assert.That(partie.Joueurs[0].AEncore(IdsCartes.Chasseur), Is.True);
    }
}

public class AnnoncesTests
{
    static void PasserJusquA(PiloteMJ p, string? role)
    {
        while (p.EtapeCourante != null && p.EtapeCourante.Role.Id != role) p.PasserEtape();
    }

    [Test]
    public void CBEA_au_reveil_l_amoureux_perd_une_carte_et_c_est_annonce_avant_le_tir_du_Chasseur()
    {
        var partie = new Partie(Variante.CBEA, new OptionsPartie(), new[]
        {
            new AttributionJoueur("Alice", C.LoupGarou, C.Cupidon), new AttributionJoueur("Bruno", C.Villageois, C.Voyante),
            new AttributionJoueur("Chloé", C.Villageois, C.Salvateur), new AttributionJoueur("David", C.Villageois, C.Corbeau),
            new AttributionJoueur("Emma", C.Soeur, C.Chasseur),
        });
        var p = new PiloteMJ(partie);
        var (bruno, chloe, emma) = (partie.Joueurs[1], partie.Joueurs[2], partie.Joueurs[4]);

        p.ValiderEtape(new ChoixEtape { Joueur1 = bruno, Joueur2 = emma }); // Cupidon
        PasserJusquA(p, IdsCartes.LoupGarou);
        p.ValiderEtape(new ChoixEtape { Joueur1 = bruno });
        PasserJusquA(p, null);
        p.CalculerAube();
        p.ConfirmerAube();

        // La perte en chaîne est déjà appliquée au réveil…
        Assert.That(emma.Pouvoir.Perdue, Is.True);
        // … et annoncée, dans l'ordre des places et sans la cause.
        var lignes = p.AnnoncesDuJour[0].Lignes;
        Assert.That(lignes[0], Does.StartWith("Bruno perd sa carte Voyante."));
        Assert.That(lignes[1], Is.EqualTo("Emma perd sa carte Chasseur."));
        // La cause reste chez le MJ.
        Assert.That(p.AnnoncesDuJour[0].PourLeMJ, Is.EqualTo(new[]
            { "Bruno perd Voyante : attaque de la nuit.", "Emma perd Chasseur : son amoureux Bruno a perdu une carte." }));
        // Le Chasseur tire ensuite.
        Assert.That(p.EtapeDuJour, Is.EqualTo(EtapeJour.Decision));
        Assert.That(p.SaisirDecision(chloe), Is.True);
        Assert.That(p.AnnoncesDuJour[1].Titre, Does.Contain("Chasseur"));
        Assert.That(p.AnnoncesDuJour[1].Lignes[0], Does.StartWith("Chloé perd sa carte Salvateur."));
    }

    [Test]
    public void Classique_quand_un_amoureux_meurt_l_autre_meurt_au_reveil_puis_le_Chasseur_tire()
    {
        var partie = new Partie(Variante.Classique, new OptionsPartie(), new[]
        {
            new AttributionJoueur("A", C.LoupGarou), new AttributionJoueur("B", C.Cupidon),
            new AttributionJoueur("C", C.Chasseur), new AttributionJoueur("D", C.Villageois),
            new AttributionJoueur("E", C.Villageois), new AttributionJoueur("F", C.LoupGarou),
        });
        var p = new PiloteMJ(partie);
        var (b, c, d) = (partie.Joueurs[1], partie.Joueurs[2], partie.Joueurs[3]);

        p.ValiderEtape(new ChoixEtape { Joueur1 = c, Joueur2 = d }); // Cupidon lie C (Chasseur) et D
        PasserJusquA(p, IdsCartes.LoupGarou);
        p.ValiderEtape(new ChoixEtape { Joueur1 = d });
        PasserJusquA(p, null);
        p.CalculerAube();
        p.ConfirmerAube();

        Assert.That(c.EstEnJeu, Is.False);
        var lignes = p.AnnoncesDuJour[0].Lignes;
        Assert.That(lignes[1], Is.EqualTo("D perd sa carte Villageois. D est éliminé."));
        Assert.That(lignes[0], Is.EqualTo("C perd sa carte Chasseur. C est éliminé."));
        Assert.That(p.DecisionCourante.Type, Is.EqualTo(TypeDecision.ChasseurDoitTirer));
        Assert.That(p.SaisirDecision(b), Is.True);
        Assert.That(b.EstEnJeu, Is.False);
    }

    [Test]
    public void Le_vote_annonce_aussi_la_perte_en_chaine_de_l_amoureux()
    {
        var partie = new Partie(Variante.CBEA, new OptionsPartie { ModeEgalite = ModeEgalite.MaireTranche }, new[]
        {
            new AttributionJoueur("Alice", C.LoupGarou, C.Cupidon), new AttributionJoueur("Bruno", C.Villageois, C.Voyante),
            new AttributionJoueur("Chloé", C.Villageois, C.Salvateur), new AttributionJoueur("David", C.Villageois, C.Corbeau),
            new AttributionJoueur("Emma", C.Soeur, C.Sorciere),
        });
        var p = new PiloteMJ(partie);
        p.ValiderEtape(new ChoixEtape { Joueur1 = partie.Joueurs[1], Joueur2 = partie.Joueurs[4] });
        PasserJusquA(p, null);
        p.CalculerAube();
        p.ConfirmerAube();
        p.ElireMaire(partie.Joueurs[2]);
        p.EliminerParVote(partie.Joueurs[1]);

        var vote = p.AnnoncesDuJour.Last();
        Assert.That(vote.Titre, Is.EqualTo("Vote du village contre Bruno"));
        Assert.That(vote.Lignes, Has.Count.EqualTo(2));
        Assert.That(vote.Lignes[1], Is.EqualTo("Emma perd sa carte Sorcière."));
        Assert.That(vote.PourLeMJ, Is.EqualTo(new[] { "Emma perd Sorcière : son amoureux Bruno a perdu une carte." }));
    }
}

public class VoleurEnPremierTests
{
    [Test]
    public void Le_Voleur_agit_en_tout_premier_et_peut_utiliser_Cupidon_la_meme_nuit()
    {
        var partie = new Partie(Variante.CBEA, new OptionsPartie(), new[]
        {
            new AttributionJoueur("A", C.LoupGarou, C.Voleur), new AttributionJoueur("B", C.Villageois, C.Voyante),
            new AttributionJoueur("C", C.Villageois, C.Salvateur), new AttributionJoueur("D", C.Villageois, C.Corbeau),
            new AttributionJoueur("E", C.Villageois, C.Sorciere),
        }, new[] { C.Cupidon, C.Chasseur });
        var p = new PiloteMJ(partie);
        var (a, b, c) = (partie.Joueurs[0], partie.Joueurs[1], partie.Joueurs[2]);

        Assert.That(p.EtapeCourante.Role.Id, Is.EqualTo(IdsCartes.Voleur));
        Assert.That(p.ValiderEtape(new ChoixEtape { Carte = C.Cupidon }), Is.True);

        // Juste après son vol, il est appelé comme Cupidon.
        var cupidon = p.EtapeCourante;
        Assert.That(cupidon.Role.Id, Is.EqualTo(IdsCartes.Cupidon));
        Assert.That(cupidon.Joueurs, Is.EqualTo(new[] { a }));
        Assert.That(p.ValiderEtape(new ChoixEtape { Joueur1 = b, Joueur2 = c }), Is.True);
        Assert.That(partie.AmoureuxDe(b), Is.EqualTo(c));
    }

    [Test]
    public void Si_Cupidon_est_distribue_le_Voleur_passe_quand_meme_avant_lui()
    {
        var partie = new Partie(Variante.CBEA, new OptionsPartie(), new[]
        {
            new AttributionJoueur("A", C.LoupGarou, C.Voleur), new AttributionJoueur("B", C.Villageois, C.Cupidon),
            new AttributionJoueur("C", C.Villageois, C.Salvateur), new AttributionJoueur("D", C.Villageois, C.Corbeau),
            new AttributionJoueur("E", C.Villageois, C.Sorciere),
        }, new[] { C.Chasseur });
        var p = new PiloteMJ(partie);
        var roles = p.EtapesRestantes.Select(e => e.Role.Id).Take(2);
        Assert.That(roles, Is.EqualTo(new[] { IdsCartes.Voleur, IdsCartes.Cupidon }));
    }
}
