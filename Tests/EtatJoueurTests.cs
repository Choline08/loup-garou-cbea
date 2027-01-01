using System.Text;
using LoupGarou.MJ;
using LoupGarou.Salon;
using C = LoupGarou.Moteur.CatalogueCartes;

namespace LoupGarou.Moteur.Tests;

/// <summary>Ce que chaque joueur reçoit sur son téléphone (joueurs et cartes : voir Aide).</summary>
public class EtatJoueurTests
{
    Aide a = null!;
    PiloteMJ pilote = null!;

    [SetUp]
    public void Distribuer()
    {
        a = new Aide();
        pilote = new PiloteMJ(a.Partie);
    }

    EtatJoueur Vue(Joueur j) => EtatJoueur.Pour(pilote, j.Pseudo);

    void PremierMatin(Action<Nuit>? actions = null, params Joueur[] pertes)
    {
        pilote.TerminerDistribution();
        actions?.Invoke(pilote.Nuit);
        Assert.That(pilote.CalculerAube(), Is.True);
        Assert.That(pilote.ConfirmerAube(pertes), Is.True);
    }

    [Test]
    public void Des_la_distribution_le_joueur_recoit_sa_Race_et_son_Pouvoir()
    {
        var v = Vue(a.Alice);
        Assert.That(v.Moment, Is.EqualTo(MomentPartie.Distribution));
        Assert.That(v.Cartes.Select(c => (c.Etiquette, c.Nom, c.Perdue)),
            Is.EqualTo(new[] { ("Race", "Loup-garou", false), ("Pouvoir", "Sorcière", false) }));
        Assert.That(v.Vies, Is.EqualTo(2));
        Assert.That(v.Notes, Is.Empty);
    }

    [Test]
    public void Un_joueur_ne_recoit_jamais_les_cartes_des_autres()
    {
        void Verifier()
        {
            foreach (var j in a.Partie.Joueurs)
            {
                var v = Vue(j);
                var siennes = j.Cartes.Select(c => c.Definition.Id).ToList();
                Assert.That(v.Cartes.Select(c => c.Id), Is.SubsetOf(siennes));
                // Aucun nom de carte d'un autre joueur, hors du texte de ses propres cartes.
                var reste = string.Join("|", v.Notes);
                foreach (var c in C.Toutes.Where(c => c.Id != IdsCartes.Soeur)) Assert.That(reste, Does.Not.Contain(c.Nom));
            }
        }
        Verifier();
        PremierMatin(n => { n.EnfantSauvageChoisitMentor(a.David); n.LoupsChoisissent(a.Chloe); }, a.Chloe);
        Verifier();
    }

    [Test]
    public void En_classique_l_etiquette_ne_dit_pas_si_la_carte_est_une_Race_ou_un_Pouvoir()
    {
        var cartes = new[] { C.LoupGarou, C.Voyante, C.Villageois, C.Villageois, C.Villageois, C.Villageois };
        var p = new Partie(Variante.Classique, Aide.SansMaire, cartes.Select((c, i) => new AttributionJoueur("J" + i, c)));
        var pil = new PiloteMJ(p);
        foreach (var j in p.Joueurs)
            Assert.That(EtatJoueur.Pour(pil, j.Pseudo).Cartes.Single().Etiquette, Is.EqualTo("Carte"));
    }

    [Test]
    public void La_nuit_et_jusqu_a_la_confirmation_de_l_aube_rien_n_est_envoye()
    {
        pilote.TerminerDistribution();
        void Vide()
        {
            var v = Vue(a.Alice);
            Assert.That(v.Moment, Is.EqualTo(MomentPartie.Nuit));
            Assert.That(v.Cartes, Is.Empty);
            Assert.That(v.Notes, Is.Empty);
        }
        Vide();
        pilote.CalculerAube();
        Vide();
        pilote.ConfirmerAube();
        Assert.That(Vue(a.Alice).Moment, Is.EqualTo(MomentPartie.Jour));
    }

    [Test]
    public void Une_carte_perdue_arrive_face_visible_et_retire_une_vie()
    {
        PremierMatin(null, a.Chloe);
        var v = Vue(a.Chloe);
        Assert.That(v.Cartes.Select(c => c.Perdue), Is.EqualTo(new[] { false, true }));
        Assert.That(v.Vies, Is.EqualTo(1));
    }

    [Test]
    public void Les_liens_secrets_ne_sont_donnes_qu_aux_joueurs_concernes()
    {
        a = new Aide(pouvoirDeChloe: C.Cupidon);
        pilote = new PiloteMJ(a.Partie);
        PremierMatin(n =>
        {
            n.CupidonLie(a.Alice, a.David);
            n.EnfantSauvageChoisitMentor(a.Bruno);
        });
        Assert.That(Vue(a.Alice).Notes, Does.Contain("Ton amoureux : David."));
        Assert.That(Vue(a.David).Notes, Does.Contain("Ton amoureux : Alice."));
        Assert.That(Vue(a.Emma).Notes, Is.EqualTo(new[] { "Ta sœur : Farid." }));
        Assert.That(Vue(a.Hugo).Notes, Is.EqualTo(new[] { "Ton mentor : Bruno." }));
        Assert.That(Vue(a.Bruno).Notes, Is.Empty);
        Assert.That(Vue(a.Chloe).Notes, Is.Empty);
    }

    [Test]
    public void Les_notes_rappellent_a_chacun_ce_qu_il_a_fait_de_son_pouvoir()
    {
        Assert.That(Vue(a.Alice).Notes, Is.Empty);
        PremierMatin(n =>
        {
            n.GourgandineBloque(a.Hugo);
            n.VoyanteRegarde(a.Bruno);
            n.LoupsChoisissent(a.Emma);
            n.SalvateurProtege(a.Gaelle);
            n.SorciereUtilisePotionDeVie();
            n.CorbeauDesigne(a.Alice);
        });
        Assert.That(Vue(a.Alice).Notes, Is.EqualTo(new[] { "Potion de vie : déjà utilisée.", "Potion de mort : encore disponible." }));
        Assert.That(Vue(a.Bruno).Notes, Is.EqualTo(new[] { "Dernière cible : Hugo. Tu ne peux pas choisir ce joueur la nuit prochaine." }));
        Assert.That(Vue(a.Chloe).Notes, Is.EqualTo(new[] { "Dernier joueur protégé : Gaëlle. Tu ne peux pas le protéger la nuit prochaine." }));
        Assert.That(Vue(a.David).Notes, Is.EqualTo(new[] { "Nuit 1, tu as vu la carte de Bruno : Gourgandine." }));
        Assert.That(Vue(a.Farid).Notes, Does.Contain("Cette nuit, tu as désigné Alice : deux voix en plus au vote."));
        Assert.That(Vue(a.Emma).Notes, Is.EqualTo(new[] { "Ta sœur : Farid." }), "la victime sauvée n'apprend rien");
    }

    [Test]
    public void Sans_sa_carte_un_joueur_n_a_plus_les_rappels_de_son_pouvoir_mais_la_Voyante_garde_ce_qu_elle_a_vu()
    {
        PremierMatin(n => n.VoyanteRegarde(a.Bruno), a.Alice, a.David);
        Assert.That(Vue(a.Alice).Notes, Is.Empty);
        Assert.That(Vue(a.David).Notes, Has.Count.EqualTo(1));
    }

    [Test]
    public void Vote_en_cours_s_affiche_quand_le_MJ_l_annonce_et_s_arrete_apres_le_vote()
    {
        PremierMatin();
        Assert.That(Vue(a.Alice).Moment, Is.EqualTo(MomentPartie.Jour));
        pilote.VoteAnnonce = true;
        Assert.That(Vue(a.Alice).Moment, Is.EqualTo(MomentPartie.Vote));
        pilote.ElireMaire(a.Alice);
        Assert.That(Vue(a.Alice).Moment, Is.EqualTo(MomentPartie.Jour));
        Assert.That(Vue(a.Alice).EstMaire, Is.True);
        Assert.That(Vue(a.Bruno).EstMaire, Is.False);

        pilote.VoteAnnonce = true;
        pilote.EliminerParVote(a.Gaelle);
        // Gaëlle est aussi l'Ange : elle gagne. Le MJ continue pour regarder la suite de la journée.
        pilote.ContinuerMalgreLaVictoire();
        Assert.That(Vue(a.Gaelle).Moment, Is.EqualTo(MomentPartie.Jour));
        Assert.That(Vue(a.Gaelle).NeVotePlus, Is.True);
        Assert.That(Vue(a.Gaelle).Vies, Is.EqualTo(2));
    }

    [Test]
    public void Un_pseudo_inconnu_ne_recoit_rien() => Assert.That(EtatJoueur.Pour(pilote, "Intrus"), Is.Null);

    [Test]
    public void L_etat_du_joueur_fait_l_aller_retour_et_un_message_coupe_est_ignore()
    {
        PremierMatin(null, a.Emma);
        pilote.SaisirDecision(a.Chloe);
        pilote.ElireMaire(a.Emma);
        var octets = Messages.Ecrire(Vue(a.Emma));
        var r = (EtatJoueur)Messages.Lire(octets);
        Assert.That(r.EstMaire, Is.True);
        Assert.That(r.NeVotePlus, Is.False);
        Assert.That(r.Notes, Is.EqualTo(new[] { "Ta sœur : Farid." }));
        Assert.That(Messages.Ecrire(r), Is.EqualTo(octets));
        Assert.That(Encoding.UTF8.GetString(octets), Does.Contain("Chasseur"));
        for (int n = 0; n < octets.Length; n++) Assert.That(Messages.Lire(octets[..n]), Is.Null, "coupé à " + n);
    }
}

public class CartesEnMainTests
{
    static EtatJoueur Etat(MomentPartie moment, bool pouvoirPerdu = false) => new(moment, new[]
    {
        new CarteJoueur("ange", "Race", "Ange", "", false),
        new CarteJoueur("voyante", "Pouvoir", "Voyante", "", pouvoirPerdu),
    });

    CartesEnMain main = null!;

    [SetUp]
    public void Recevoir()
    {
        main = new CartesEnMain();
        main.Actualiser(Etat(MomentPartie.Distribution));
    }

    [Test]
    public void Les_cartes_arrivent_cachees_puis_toucher_revele_et_retoucher_cache()
    {
        Assert.That((main.EstVisible(0), main.EstVisible(1), main.NotesVisibles), Is.EqualTo((false, false, false)));
        main.Toucher(0);
        Assert.That((main.EstVisible(0), main.EstVisible(1)), Is.EqualTo((true, false)));
        main.Toucher(0);
        Assert.That(main.EstVisible(0), Is.False);
        main.ToucherNotes();
        Assert.That(main.NotesVisibles, Is.True);
        main.ToucherNotes();
        Assert.That(main.NotesVisibles, Is.False);
    }

    [Test]
    public void La_nuit_ou_la_fin_de_partie_recache_tout()
    {
        foreach (var suite in new[] { new EtatJoueur(MomentPartie.Nuit), null })
        {
            main.Actualiser(Etat(MomentPartie.Jour));
            main.Toucher(0);
            main.ToucherNotes();
            main.Actualiser(suite);
            main.Actualiser(Etat(MomentPartie.Jour));
            Assert.That((main.EstVisible(0), main.NotesVisibles), Is.EqualTo((false, false)));
        }
    }

    [Test]
    public void Une_carte_perdue_reste_visible_et_revient_cachee_si_le_MJ_la_rend()
    {
        main.Toucher(1);
        main.Actualiser(Etat(MomentPartie.Jour, pouvoirPerdu: true));
        Assert.That(main.EstVisible(1), Is.True);
        main.Toucher(1);
        Assert.That(main.EstVisible(1), Is.True);
        main.Actualiser(Etat(MomentPartie.Jour));
        Assert.That(main.EstVisible(1), Is.False);
    }

    [Test]
    public void Le_cadenas_ferme_recache_les_cartes_et_empeche_de_les_retourner()
    {
        main.Toucher(0);
        main.ToucherCadenas();
        Assert.That((main.Verrouille, main.EstVisible(0)), Is.EqualTo((true, false)));
        main.Toucher(0);
        main.Toucher(1);
        Assert.That((main.EstVisible(0), main.EstVisible(1)), Is.EqualTo((false, false)));
        main.ToucherCadenas();
        Assert.That((main.Verrouille, main.EstVisible(0)), Is.EqualTo((false, false)));
        main.Toucher(0);
        Assert.That(main.EstVisible(0), Is.True);
    }

    [Test]
    public void Le_cadenas_reste_ferme_apres_la_nuit_et_apres_une_coupure()
    {
        main.ToucherCadenas();
        foreach (var suite in new[] { new EtatJoueur(MomentPartie.Nuit), null })
        {
            main.Actualiser(suite);
            main.Actualiser(Etat(MomentPartie.Jour));
            main.Toucher(0);
            Assert.That((main.Verrouille, main.EstVisible(0)), Is.EqualTo((true, false)));
        }
    }

    [Test]
    public void Le_cadenas_ne_cache_ni_les_cartes_perdues_ni_les_notes()
    {
        main.ToucherCadenas();
        main.Actualiser(Etat(MomentPartie.Jour, pouvoirPerdu: true));
        main.ToucherNotes();
        Assert.That((main.EstVisible(0), main.EstVisible(1), main.NotesVisibles), Is.EqualTo((false, true, true)));
    }
}
