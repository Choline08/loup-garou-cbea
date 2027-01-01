using LoupGarou.Moteur;
using NUnit.Framework;
using C = LoupGarou.Moteur.CatalogueCartes;

namespace LoupGarou.Moteur.Tests;

public class ViesTests
{
    [Test]
    public void La_premiere_elimination_retire_toujours_le_Pouvoir_et_la_Race_reste_cachee()
    {
        var a = new Aide();
        a.Nuit(n => n.LoupsChoisissent(a.David));

        Assert.That(a.David.Pouvoir.Perdue, Is.True);
        Assert.That(a.David.Race.Perdue, Is.False);
        Assert.That(a.David.EstEnJeu, Is.True);
        Assert.That(a.David.CartesRestantes, Is.EqualTo(1));
    }

    [Test]
    public void La_seconde_elimination_retire_la_Race_et_elimine_definitivement()
    {
        var a = new Aide();
        a.Nuit(n => n.LoupsChoisissent(a.David));
        a.Nuit(n => n.LoupsChoisissent(a.David));

        Assert.That(a.David.Race.Perdue, Is.True);
        Assert.That(a.David.EstEnJeu, Is.False);
    }

    [Test]
    public void Sans_sa_carte_Pouvoir_un_joueur_ne_peut_plus_utiliser_son_pouvoir()
    {
        var a = new Aide();
        a.Nuit(n => n.LoupsChoisissent(a.David)); // David perd la Voyante
        var nuit = a.Partie.CommencerNuit();
        Assert.Throws<RegleException>(() => nuit.VoyanteRegarde(a.Alice));
    }

    [Test]
    public void FAQ_sans_pouvoir_on_reste_protegeable()
    {
        var a = new Aide();
        a.Nuit(n => n.LoupsChoisissent(a.David));
        a.Nuit(n => { n.LoupsChoisissent(a.David); n.SalvateurProtege(a.David); });
        Assert.That(a.David.EstEnJeu, Is.True);
    }

    [Test]
    public void Variante_classique_une_seule_vie()
    {
        var noms = new[] { "A", "B", "C", "D", "E" };
        var p = new Partie(Variante.Classique, Aide.SansMaire, new[]
        {
            new AttributionJoueur("A", C.LoupGarou), new AttributionJoueur("B", C.Villageois),
            new AttributionJoueur("C", C.Villageois), new AttributionJoueur("D", C.Voyante),
            new AttributionJoueur("E", C.Sorciere), new AttributionJoueur("F", C.Villageois),
        });
        var nuit = p.CommencerNuit();
        nuit.LoupsChoisissent(p.Joueurs[1]);
        nuit.ConfirmerAube();
        Assert.That(p.Joueurs[1].EstEnJeu, Is.False);
    }

    [Test]
    public void Il_faut_au_moins_4_joueurs_en_CBEA_et_6_en_classique()
    {
        Partie Cbea(int n) => new Partie(Variante.CBEA, Aide.SansMaire, Enumerable.Range(0, n).Select(i => new AttributionJoueur("J" + i, C.Villageois, C.Voyante)));
        Partie Classique(int n) => new Partie(Variante.Classique, Aide.SansMaire, Enumerable.Range(0, n).Select(i => new AttributionJoueur("J" + i, C.Villageois)));
        Assert.Throws<RegleException>(() => Cbea(3));
        Assert.DoesNotThrow(() => Cbea(4));
        Assert.Throws<RegleException>(() => Classique(5));
        Assert.DoesNotThrow(() => Classique(6));
        Assert.Throws<RegleException>(() => Classique(19));
    }

    [Test]
    public void En_CBEA_chaque_joueur_a_une_Race_et_un_Pouvoir()
    {
        var mauvais = Enumerable.Range(0, 5).Select(i => new AttributionJoueur("J" + i, C.Villageois, C.LoupGarou));
        Assert.Throws<RegleException>(() => new Partie(Variante.CBEA, Aide.SansMaire, mauvais));
    }
}

public class NuitTests
{
    [Test]
    public void Loups_et_potion_de_mort_sur_le_meme_joueur_deux_vies_perdues()
    {
        // Règle de Coline (28/12), qui remplace la réponse de la FAQ (une seule carte).
        var a = new Aide();
        a.Nuit(n => { n.LoupsChoisissent(a.David); n.SorciereUtilisePotionDeMort(a.David); });
        Assert.That(a.David.EstEnJeu, Is.False);
        Assert.That(a.Partie.JoueursEnJeu.Sum(j => j.CartesRestantes), Is.EqualTo(14));
    }

    [Test]
    public void Victime_des_loups_sauvee_puis_empoisonnee_une_seule_carte_perdue()
    {
        var a = new Aide();
        a.Nuit(n =>
        {
            n.LoupsChoisissent(a.David);
            n.SorciereUtilisePotionDeVie();
            n.SorciereUtilisePotionDeMort(a.David);
        });
        Assert.That(a.David.CartesRestantes, Is.EqualTo(1));
    }

    [Test]
    public void Le_Chasseur_attaque_par_les_loups_et_la_Sorciere_tire_quand_meme_une_fois()
    {
        var a = new Aide();
        a.Nuit(n => { n.LoupsChoisissent(a.Emma); n.SorciereUtilisePotionDeMort(a.Emma); });
        Assert.That(a.Emma.EstEnJeu, Is.False);
        Assert.That(a.Partie.DecisionsEnAttente.Select(d => d.Type), Is.EqualTo(new[] { TypeDecision.ChasseurDoitTirer }));
    }

    [Test]
    public void FAQ_la_protection_annule_toutes_les_attaques_de_la_nuit()
    {
        var a = new Aide();
        a.Nuit(n =>
        {
            n.LoupsChoisissent(a.David);
            n.SalvateurProtege(a.David);
            n.SorciereUtilisePotionDeMort(a.David);
        });
        Assert.That(a.David.CartesRestantes, Is.EqualTo(2));
    }

    [Test]
    public void FAQ_la_Sorciere_sauve_un_joueur_qui_n_a_plus_que_sa_Race()
    {
        var a = new Aide();
        a.Nuit(n => n.LoupsChoisissent(a.David));
        a.Nuit(n => { n.LoupsChoisissent(a.David); n.SorciereUtilisePotionDeVie(); });
        Assert.That(a.David.EstEnJeu, Is.True);
        Assert.That(a.David.Race.Perdue, Is.False);
    }

    [Test]
    public void La_Sorciere_peut_se_sauver_elle_meme_et_utiliser_ses_deux_potions_la_meme_nuit()
    {
        var a = new Aide();
        a.Nuit(n =>
        {
            n.LoupsChoisissent(a.Alice);
            n.SorciereUtilisePotionDeVie();
            n.SorciereUtilisePotionDeMort(a.David);
        });
        Assert.That(a.Alice.CartesRestantes, Is.EqualTo(2));
        Assert.That(a.David.CartesRestantes, Is.EqualTo(1));
    }

    [Test]
    public void Chaque_potion_ne_sert_qu_une_fois()
    {
        var a = new Aide();
        a.Nuit(n => { n.LoupsChoisissent(a.David); n.SorciereUtilisePotionDeVie(); n.SorciereUtilisePotionDeMort(a.Chloe); });
        var nuit = a.Partie.CommencerNuit();
        nuit.LoupsChoisissent(a.David);
        Assert.Throws<RegleException>(() => nuit.SorciereUtilisePotionDeVie());
        Assert.Throws<RegleException>(() => nuit.SorciereUtilisePotionDeMort(a.Chloe));
    }

    [Test]
    public void Le_Salvateur_ne_protege_pas_la_meme_personne_deux_nuits_de_suite()
    {
        var a = new Aide();
        a.Nuit(n => n.SalvateurProtege(a.David));
        var nuit = a.Partie.CommencerNuit();
        Assert.Throws<RegleException>(() => nuit.SalvateurProtege(a.David));
        Assert.DoesNotThrow(() => nuit.SalvateurProtege(a.Emma));
    }

    [Test]
    public void Un_pouvoir_bloque_ne_se_declenche_pas_mais_le_role_est_reveille()
    {
        var a = new Aide();
        var nuit = a.Partie.CommencerNuit();
        nuit.GourgandineBloque(a.Chloe);

        var etape = nuit.EtapesDeReveil().Single(e => e.Role.Id == IdsCartes.Salvateur);
        Assert.That(etape.Bloque, Is.True);
        Assert.Throws<RegleException>(() => nuit.SalvateurProtege(a.David));
    }

    [Test]
    public void La_Gourgandine_bloque_le_Pouvoir_seulement_les_loups_attaquent_quand_meme()
    {
        var a = new Aide();
        var nuit = a.Partie.CommencerNuit();
        nuit.GourgandineBloque(a.Alice); // Alice est loup et Sorcière
        Assert.That(nuit.EtapesDeReveil().Single(e => e.Role.Id == IdsCartes.LoupGarou).Bloque, Is.False);
        Assert.DoesNotThrow(() => nuit.LoupsChoisissent(a.David));
        Assert.Throws<RegleException>(() => nuit.SorciereUtilisePotionDeVie());
    }

    [Test]
    public void La_Gourgandine_ne_choisit_pas_la_meme_personne_deux_nuits_de_suite()
    {
        var a = new Aide();
        a.Nuit(n => n.GourgandineBloque(a.Chloe));
        var nuit = a.Partie.CommencerNuit();
        Assert.Throws<RegleException>(() => nuit.GourgandineBloque(a.Chloe));
    }

    [Test]
    public void Le_Corbeau_ajoute_deux_voix_au_vote_du_lendemain()
    {
        var a = new Aide(new OptionsPartie { ModeVote = ModeVote.DansApplication, ModeEgalite = ModeEgalite.MaireTranche });
        a.Nuit(n => n.CorbeauDesigne(a.David));
        a.Partie.ElireMaire(a.Chloe);
        var vote = a.Partie.CommencerVote();
        vote.Voter(a.Alice, a.Chloe);
        vote.Voter(a.Bruno, a.Chloe);
        vote.Voter(a.Emma, a.David);
        var r = vote.Decompter();
        Assert.That(r.Voix[a.David], Is.EqualTo(3));
        Assert.That(r.EnTete, Is.EqualTo(new[] { a.David }));
    }
}

public class OrdreDeReveilTests
{
    [Test]
    public void Premiere_nuit_dans_l_ordre_du_PDF_avec_le_Salvateur_avant_les_loups()
    {
        var a = new Aide();
        var ordre = a.Partie.CommencerNuit().EtapesDeReveil().Select(e => e.Role.Id);
        Assert.That(ordre, Is.EqualTo(new[]
        {
            IdsCartes.EnfantSauvage, IdsCartes.Gourgandine, IdsCartes.Voyante, IdsCartes.Salvateur,
            IdsCartes.LoupGarou, IdsCartes.Sorciere, IdsCartes.Corbeau, IdsCartes.Soeur, IdsCartes.MontreurOurs,
        }));
    }

    [Test]
    public void Nuits_suivantes_sans_les_roles_de_premiere_nuit()
    {
        var a = new Aide();
        a.Nuit(n => { });
        var ordre = a.Partie.CommencerNuit().EtapesDeReveil().Select(e => e.Role.Id);
        Assert.That(ordre, Is.EqualTo(new[]
        {
            IdsCartes.Gourgandine, IdsCartes.Voyante, IdsCartes.Salvateur, IdsCartes.LoupGarou,
            IdsCartes.Sorciere, IdsCartes.Corbeau, IdsCartes.Soeur, IdsCartes.MontreurOurs,
        }));
    }

    [Test]
    public void Un_role_dont_la_carte_est_perdue_n_est_plus_appele()
    {
        var a = new Aide();
        a.Nuit(n => n.LoupsChoisissent(a.David)); // David perd la Voyante
        var ordre = a.Partie.CommencerNuit().EtapesDeReveil().Select(e => e.Role.Id);
        Assert.That(ordre, Does.Not.Contain(IdsCartes.Voyante));
    }
}

public class VoyanteTests
{
    [Test]
    public void Elle_voit_la_carte_Pouvoir_tant_qu_elle_est_cachee_meme_apres_deux_nuits()
    {
        var a = new Aide();
        a.Nuit(n => { });
        a.Nuit(n => { });
        var nuit = a.Partie.CommencerNuit();
        Assert.That(nuit.VoyanteRegarde(a.Alice), Is.SameAs(C.Sorciere));
    }

    [Test]
    public void Elle_voit_la_Race_si_le_Pouvoir_est_deja_perdu_meme_la_deuxieme_nuit()
    {
        var a = new Aide();
        a.Nuit(n => n.LoupsChoisissent(a.Chloe)); // Chloé perd le Salvateur
        var nuit = a.Partie.CommencerNuit();
        Assert.That(nuit.VoyanteRegarde(a.Chloe), Is.SameAs(C.Villageois));
    }

    [Test]
    public void En_classique_elle_voit_l_unique_carte()
    {
        var p = new Partie(Variante.Classique, Aide.SansMaire, new[]
        {
            new AttributionJoueur("A", C.LoupGarou), new AttributionJoueur("B", C.Voyante),
            new AttributionJoueur("C", C.Villageois), new AttributionJoueur("D", C.Salvateur),
            new AttributionJoueur("E", C.Sorciere), new AttributionJoueur("F", C.Villageois),
        });
        Assert.That(p.CommencerNuit().VoyanteRegarde(p.Joueurs[0]), Is.SameAs(C.LoupGarou));
    }
}

public class VoleurTests
{
    static Partie PartieAvecVoleur() => new Partie(Variante.CBEA, Aide.SansMaire, new[]
    {
        new AttributionJoueur("Voleur", C.Villageois, C.Voleur),
        new AttributionJoueur("B", C.LoupGarou, C.Voyante),
        new AttributionJoueur("C", C.Villageois, C.Salvateur),
        new AttributionJoueur("D", C.Villageois, C.Corbeau),
        new AttributionJoueur("E", C.Villageois, C.Chasseur),
    }, new[] { C.Sorciere, C.JugeBegue });

    [Test]
    public void FAQ_le_Voleur_echange_sa_carte_Pouvoir_avec_un_Pouvoir_non_distribue()
    {
        var p = PartieAvecVoleur();
        p.CommencerNuit().VoleurEchange(C.Sorciere);
        Assert.That(p.Joueurs[0].Pouvoir.Definition, Is.SameAs(C.Sorciere));
        Assert.That(p.Joueurs[0].Race.Definition, Is.SameAs(C.Villageois));
        Assert.That(p.CartesHorsJeu, Does.Contain(C.Voleur));
    }

    [Test]
    public void FAQ_le_Voleur_ne_prend_jamais_une_Race()
    {
        var p = PartieAvecVoleur();
        Assert.Throws<RegleException>(() => p.CommencerNuit().VoleurEchange(C.LoupGarou));
    }

    [Test]
    public void En_classique_le_Voleur_prend_n_importe_quelle_carte_non_distribuee()
    {
        var p = new Partie(Variante.Classique, Aide.SansMaire, new[]
        {
            new AttributionJoueur("Voleur", C.Voleur), new AttributionJoueur("B", C.LoupGarou),
            new AttributionJoueur("C", C.Villageois), new AttributionJoueur("D", C.Voyante),
            new AttributionJoueur("E", C.Salvateur), new AttributionJoueur("F", C.Villageois),
        }, new[] { C.LoupGarou, C.Sorciere });
        p.CommencerNuit().VoleurEchange(C.LoupGarou);
        Assert.That(p.Joueurs[0].Cartes.Single().Definition, Is.SameAs(C.LoupGarou));
        Assert.That(p.Joueurs[0].EstLoup, Is.True);
        Assert.That(p.CartesHorsJeu, Does.Contain(C.Voleur));
    }

    [Test]
    public void Le_Voleur_n_agit_que_la_premiere_nuit()
    {
        var p = PartieAvecVoleur();
        p.CommencerNuit().ConfirmerAube();
        Assert.Throws<RegleException>(() => p.CommencerNuit().VoleurEchange(C.Sorciere));
    }
}

public class AmoureuxTests
{
    static (Partie p, Joueur cupidon, Joueur x, Joueur y) PartieAvecAmoureux()
    {
        var p = new Partie(Variante.CBEA, Aide.SansMaire, new[]
        {
            new AttributionJoueur("Loup", C.LoupGarou, C.Sorciere),
            new AttributionJoueur("Cupidon", C.Villageois, C.Cupidon),
            new AttributionJoueur("X", C.Villageois, C.Voyante),
            new AttributionJoueur("Y", C.Villageois, C.Salvateur),
            new AttributionJoueur("Z", C.Villageois, C.Corbeau),
        });
        return (p, p.Joueurs[1], p.Joueurs[2], p.Joueurs[3]);
    }

    [Test]
    public void Quand_un_amoureux_perd_une_carte_l_autre_en_perd_une_aussi()
    {
        var (p, _, x, y) = PartieAvecAmoureux();
        var nuit = p.CommencerNuit();
        nuit.CupidonLie(x, y);
        nuit.LoupsChoisissent(x);
        nuit.ConfirmerAube();
        Assert.That(x.CartesRestantes, Is.EqualTo(1));
        Assert.That(y.CartesRestantes, Is.EqualTo(1));
    }

    [Test]
    public void Deux_cartes_et_une_carte_l_un_est_touche_ils_meurent_tous_les_deux()
    {
        var (p, _, x, y) = PartieAvecAmoureux();
        var nuit = p.CommencerNuit();
        nuit.CupidonLie(x, y);
        nuit.ConfirmerAube();
        p.RetirerCarteManuellement(y); // Y n'a plus qu'une carte

        nuit = p.CommencerNuit();
        nuit.LoupsChoisissent(x); // X a 2 cartes
        nuit.ConfirmerAube();
        Assert.That(x.EstEnJeu, Is.False);
        Assert.That(y.EstEnJeu, Is.False);
    }

    [Test]
    public void Si_l_amoureux_a_une_carte_est_touche_l_autre_perd_tout()
    {
        var (p, _, x, y) = PartieAvecAmoureux();
        var nuit = p.CommencerNuit();
        nuit.CupidonLie(x, y);
        nuit.ConfirmerAube();
        p.RetirerCarteManuellement(y);

        nuit = p.CommencerNuit();
        nuit.LoupsChoisissent(y);
        nuit.ConfirmerAube();
        Assert.That(x.EstEnJeu, Is.False);
        Assert.That(y.EstEnJeu, Is.False);
    }

    [Test]
    public void Cupidon_n_agit_que_la_premiere_nuit()
    {
        var (p, _, x, y) = PartieAvecAmoureux();
        p.CommencerNuit().ConfirmerAube();
        Assert.Throws<RegleException>(() => p.CommencerNuit().CupidonLie(x, y));
    }
}

public class ChasseurTests
{
    [Test]
    public void Le_Chasseur_tire_en_perdant_sa_carte_Chasseur()
    {
        var a = new Aide();
        a.Nuit(n => n.LoupsChoisissent(a.Emma));
        Assert.That(a.Partie.DecisionsEnAttente.Single().Type, Is.EqualTo(TypeDecision.ChasseurDoitTirer));

        a.Partie.ChasseurTire(a.Bruno);
        Assert.That(a.Bruno.CartesRestantes, Is.EqualTo(1));
        Assert.That(a.Partie.DecisionsEnAttente, Is.Empty);
    }

    [Test]
    public void On_ne_continue_pas_tant_que_le_Chasseur_n_a_pas_tire()
    {
        var a = new Aide();
        a.Nuit(n => n.LoupsChoisissent(a.Emma));
        Assert.Throws<RegleException>(() => a.Partie.CommencerNuit());
    }

    [Test]
    public void Le_Chasseur_ne_tire_pas_une_seconde_fois_en_perdant_sa_Race()
    {
        var a = new Aide();
        a.Nuit(n => n.LoupsChoisissent(a.Emma));
        a.Partie.ChasseurTire(a.Bruno);
        a.Nuit(n => n.LoupsChoisissent(a.Emma));
        Assert.That(a.Emma.EstEnJeu, Is.False);
        Assert.That(a.Partie.DecisionsEnAttente, Is.Empty);
    }
}

public class EnfantSauvageTests
{
    [Test]
    public void FAQ_il_devient_loup_quand_son_mentor_perd_ses_deux_cartes()
    {
        var a = new Aide();
        a.Nuit(n => { n.EnfantSauvageChoisitMentor(a.David); n.LoupsChoisissent(a.David); });
        Assert.That(a.Hugo.EstLoup, Is.False, "le mentor n'a perdu qu'une carte");

        a.Nuit(n => n.LoupsChoisissent(a.David));
        Assert.That(a.Hugo.EstLoup, Is.True);
        Assert.That(a.Partie.CampActuel(a.Hugo), Is.EqualTo(Camp.Loups));
    }

    [Test]
    public void Il_ne_peut_pas_se_choisir_lui_meme()
    {
        var a = new Aide();
        Assert.Throws<RegleException>(() => a.Partie.CommencerNuit().EnfantSauvageChoisitMentor(a.Hugo));
    }
}

public class MontreurOursTests
{
    [Test]
    public void L_ours_grogne_si_un_voisin_est_un_loup()
    {
        // Hugo (place 7) est voisin de Gaëlle (6) et d'Alice (0, loup) : le cercle boucle.
        var a = new Aide();
        Assert.That(a.Nuit(n => { }).OursGrogne, Is.True);
    }

    [Test]
    public void On_saute_les_joueurs_elimines_pour_trouver_les_voisins()
    {
        var a = new Aide();
        a.Partie.RetirerCarteManuellement(a.Alice);
        a.Partie.RetirerCarteManuellement(a.Alice);
        a.Partie.RetirerCarteManuellement(a.Bruno);
        a.Partie.RetirerCarteManuellement(a.Bruno);
        // Plus de loup : voisins de Hugo = Gaëlle et Chloé.
        Assert.That(a.Nuit(n => { }).OursGrogne, Is.False);
    }

    [Test]
    public void L_ours_ne_grogne_pas_si_le_Montreur_est_bloque()
    {
        var a = new Aide();
        Assert.That(a.Nuit(n => n.GourgandineBloque(a.Hugo)).OursGrogne, Is.False);
    }
}

public class VoteTests
{
    [Test]
    public void Le_maire_est_elu_apres_la_premiere_nuit_avant_le_premier_vote()
    {
        var a = new Aide();
        Assert.Throws<RegleException>(() => a.Partie.ElireMaire(a.Chloe));
        a.Partie.CommencerNuit().ConfirmerAube();
        Assert.Throws<RegleException>(() => a.Partie.EliminerParVote(a.David));
        a.Partie.ElireMaire(a.Chloe);
        Assert.DoesNotThrow(() => a.Partie.EliminerParVote(a.David));
    }

    [Test]
    public void Le_joueur_vote_perd_une_carte()
    {
        var a = new Aide();
        a.AllerAuPremierVote(a.Chloe);
        a.Partie.EliminerParVote(a.David);
        Assert.That(a.David.CartesRestantes, Is.EqualTo(1));
    }

    [Test]
    public void Egalite_personne_n_est_elimine()
    {
        var a = new Aide(new OptionsPartie { ModeVote = ModeVote.DansApplication, ModeEgalite = ModeEgalite.PersonneElimine });
        a.AllerAuPremierVote(a.Chloe);
        var vote = a.Partie.CommencerVote();
        vote.Voter(a.Alice, a.David);
        vote.Voter(a.Bruno, a.Emma);
        Assert.That(vote.Valider(), Is.Null);
        Assert.That(a.David.CartesRestantes + a.Emma.CartesRestantes, Is.EqualTo(4));
    }

    [Test]
    public void Egalite_le_maire_tranche_parmi_les_ex_aequo()
    {
        var a = new Aide(new OptionsPartie { ModeVote = ModeVote.DansApplication, ModeEgalite = ModeEgalite.MaireTranche });
        a.AllerAuPremierVote(a.Chloe);
        var vote = a.Partie.CommencerVote();
        vote.Voter(a.Alice, a.David);
        vote.Voter(a.Bruno, a.Emma);
        Assert.Throws<RegleException>(() => vote.Valider());
        Assert.Throws<RegleException>(() => vote.Valider(a.Farid));
        Assert.That(vote.Valider(a.Emma), Is.SameAs(a.Emma));
        Assert.That(a.Emma.CartesRestantes, Is.EqualTo(1));
    }

    [Test]
    public void L_Idiot_du_village_vote_ne_perd_aucune_carte_mais_ne_vote_plus_et_ne_peut_plus_etre_maire()
    {
        var a = new Aide(new OptionsPartie { ModeVote = ModeVote.DansApplication, ModeEgalite = ModeEgalite.MaireTranche });
        a.AllerAuPremierVote(a.Chloe);
        a.Partie.EliminerParVote(a.Gaelle);
        Assert.That(a.Gaelle.CartesRestantes, Is.EqualTo(2));
        Assert.That(a.Gaelle.PeutVoter, Is.False);
        Assert.That(a.Gaelle.PeutEtreMaire, Is.False);
        Assert.Throws<RegleException>(() => a.Partie.CommencerVote().Voter(a.Gaelle, a.David));
    }

    [Test]
    public void Le_maire_elimine_donne_la_carte_Maire_au_joueur_de_son_choix()
    {
        var a = new Aide();
        a.AllerAuPremierVote(a.David);
        a.Partie.EliminerParVote(a.David);
        a.Partie.EliminerParVote(a.David);
        Assert.That(a.Partie.DecisionsEnAttente.Single().Type, Is.EqualTo(TypeDecision.MaireDoitTransmettre));
        Assert.Throws<RegleException>(() => a.Partie.TransmettreMaire(a.David));
        a.Partie.TransmettreMaire(a.Farid);
        Assert.That(a.Partie.Maire, Is.SameAs(a.Farid));
    }

    [Test]
    public void Le_maire_qui_perd_seulement_son_Pouvoir_reste_maire()
    {
        var a = new Aide();
        a.AllerAuPremierVote(a.David);
        a.Partie.EliminerParVote(a.David);
        Assert.That(a.Partie.Maire, Is.SameAs(a.David));
        Assert.That(a.Partie.DecisionsEnAttente, Is.Empty);
    }

    [Test]
    public void L_Ange_gagne_s_il_perd_une_carte_au_premier_vote()
    {
        var p = new Partie(Variante.CBEA, new OptionsPartie { ModeEgalite = ModeEgalite.MaireTranche }, new[]
        {
            new AttributionJoueur("Ange", C.Ange, C.Voyante),
            new AttributionJoueur("B", C.LoupGarou, C.Salvateur),
            new AttributionJoueur("C", C.Villageois, C.Corbeau),
            new AttributionJoueur("D", C.Villageois, C.Sorciere),
            new AttributionJoueur("E", C.Villageois, C.Gourgandine),
        });
        p.CommencerNuit().ConfirmerAube();
        p.ElireMaire(p.Joueurs[2]);
        p.EliminerParVote(p.Joueurs[0]);
        Assert.That(p.AngeAGagne, Is.True);
    }

    [Test]
    public void L_Ange_non_vote_au_premier_vote_devient_simple_villageois()
    {
        var a = new Aide();
        a.AllerAuPremierVote(a.Chloe);
        Assert.That(a.Partie.CampActuel(a.Gaelle), Is.EqualTo(Camp.Solitaire));
        a.Partie.EliminerParVote(a.David);
        Assert.That(a.Partie.AngeAGagne, Is.False);
        Assert.That(a.Partie.CampActuel(a.Gaelle), Is.EqualTo(Camp.Village));
    }

    [Test]
    public void Le_Juge_begue_ne_demande_un_second_vote_qu_une_fois()
    {
        var p = new Partie(Variante.CBEA, Aide.SansMaire, new[]
        {
            new AttributionJoueur("Juge", C.Villageois, C.JugeBegue),
            new AttributionJoueur("B", C.LoupGarou, C.Salvateur),
            new AttributionJoueur("C", C.Villageois, C.Corbeau),
            new AttributionJoueur("D", C.Villageois, C.Sorciere),
            new AttributionJoueur("E", C.Villageois, C.Gourgandine),
        });
        p.CommencerNuit().ConfirmerAube();
        p.JugeBegueDemandeUnSecondVote();
        Assert.Throws<RegleException>(() => p.JugeBegueDemandeUnSecondVote());
    }
}

public class DistributionTests
{
    [Test]
    public void CBEA_une_Race_et_un_Pouvoir_par_joueur_et_les_Pouvoirs_en_trop_ecartes()
    {
        var pseudos = new[] { "A", "B", "C", "D", "E" };
        var races = new[] { C.LoupGarou, C.Villageois, C.Villageois, C.Soeur, C.Soeur };
        var pouvoirs = new[] { C.Voyante, C.Sorciere, C.Salvateur, C.Corbeau, C.Chasseur, C.Voleur, C.Cupidon };
        var p = Distribution.CreerPartieCBEA(pseudos, races, pouvoirs, Aide.SansMaire, new Random(42));

        Assert.That(p.Joueurs.All(j => j.Race != null && j.Pouvoir != null), Is.True);
        Assert.That(p.CartesHorsJeu, Is.Empty);
        Assert.That(p.CartesEcartees.Count, Is.EqualTo(2));
        var distribuees = p.Joueurs.Select(j => j.Pouvoir.Definition).Concat(p.CartesEcartees);
        Assert.That(distribuees, Is.EquivalentTo(pouvoirs));
    }

    /// <summary>Demande de Coline (31/12) : les cartes en trop sont écartées au hasard, mais il reste toujours un loup.</summary>
    [TestCase(Variante.Classique)]
    [TestCase(Variante.CBEA)]
    public void Les_cartes_en_trop_sont_tirees_au_hasard_avec_toujours_un_loup(Variante variante)
    {
        var pseudos = new[] { "A", "B", "C", "D", "E", "F" };
        var cartes = new[] { C.InfectePereDesLoups, C.ChienLoup, C.LoupBlanc, C.Ange, C.Ancien, C.EnfantSauvage, C.Villageois, C.VillageoisVillageois, C.Soeur, C.Soeur };
        var pouvoirs = new[] { C.Voyante, C.Sorciere, C.Salvateur, C.Corbeau, C.Chasseur, C.Cupidon, C.Renard };
        var ecartees = new HashSet<DefinitionCarte>();
        for (int graine = 0; graine < 300; graine++)
        {
            var p = variante == Variante.CBEA
                ? Distribution.CreerPartieCBEA(pseudos, cartes, pouvoirs, Aide.SansMaire, new Random(graine))
                : Distribution.CreerPartieClassique(pseudos, cartes, Aide.SansMaire, new Random(graine));
            var main = p.Joueurs.SelectMany(j => j.Cartes).Select(c => c.Definition).ToList();
            Assert.That(main, Does.Contain(C.InfectePereDesLoups), $"graine {graine}");
            Assert.That(main.Count(c => c == C.Soeur), Is.Not.EqualTo(1), "jamais une sœur seule");
            Assert.That(main.Concat(p.CartesEcartees), Is.EquivalentTo(variante == Variante.CBEA ? cartes.Concat(pouvoirs) : cartes));
            ecartees.UnionWith(p.CartesEcartees);
        }
        Assert.That(ecartees, Is.SupersetOf(cartes.Distinct().Where(c => c != C.InfectePereDesLoups)), "toutes les autres peuvent être écartées");
    }
}

public class JournalEtCorrectionsTests
{
    [Test]
    public void Chaque_action_est_notee_au_journal()
    {
        var a = new Aide();
        a.Nuit(n => { n.VoyanteRegarde(a.Alice); n.LoupsChoisissent(a.David); });
        var textes = a.Partie.Journal.Select(e => e.ToString()).ToList();
        Assert.That(textes, Has.Some.EqualTo("Nuit 1 – David (Voyante) regarde Alice : Sorcière."));
        Assert.That(textes, Has.Some.Contains("David perd sa carte Voyante"));
        Assert.That(a.Partie.Journal.Any(e => e.EstUneMort), Is.False, "il lui reste une carte");
    }

    [Test]
    public void Le_journal_signale_les_morts_avec_leurs_roles()
    {
        var a = new Aide();
        a.Partie.RetirerCarteManuellement(a.David);
        a.Partie.RetirerCarteManuellement(a.David);
        var mort = a.Partie.Journal.Single(e => e.EstUneMort);
        Assert.That(mort.Texte, Is.EqualTo($"David ({a.David.Race.Definition.Nom} et {a.David.Pouvoir.Definition.Nom}) est mort."));
    }

    [Test]
    public void Le_MJ_peut_corriger_les_pertes_de_l_aube()
    {
        var a = new Aide();
        var nuit = a.Partie.CommencerNuit();
        nuit.LoupsChoisissent(a.David);
        nuit.ConfirmerAube(new[] { a.Chloe });
        Assert.That(a.David.CartesRestantes, Is.EqualTo(2));
        Assert.That(a.Chloe.CartesRestantes, Is.EqualTo(1));
    }

    [Test]
    public void Le_MJ_peut_rendre_une_carte()
    {
        var a = new Aide();
        a.Nuit(n => n.LoupsChoisissent(a.David));
        a.Partie.RendreCarteManuellement(a.David);
        Assert.That(a.David.CartesRestantes, Is.EqualTo(2));
    }
}
