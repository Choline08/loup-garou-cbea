using System.Text;
using LoupGarou.MJ;
using LoupGarou.Moteur;
using LoupGarou.Salon;

namespace LoupGarou.Moteur.Tests;

public class VoteSecretTests
{
    Aide a = null!;
    PiloteMJ p = null!;

    [SetUp]
    public void Preparer() => Commencer(ModeEgalite.MaireTranche);

    void Commencer(ModeEgalite egalite, Action<Nuit>? nuit = null)
    {
        a = new Aide(new OptionsPartie { ModeVote = ModeVote.DansApplication, ModeEgalite = egalite });
        p = new PiloteMJ(a.Partie);
        p.TerminerDistribution();
        nuit?.Invoke(p.Nuit);
        p.CalculerAube();
        p.ConfirmerAube();
    }

    void ElireChloe() => Assert.That(!a.Partie.AvecMaire || p.ElireMaire(a.Chloe), Is.True);

    EtatJoueur Vue(Joueur j) => EtatJoueur.Pour(p, j.Pseudo);

    /// <summary>Vote comme le fait un téléphone : par un message qui passe en octets.</summary>
    bool Envoyer(Joueur votant, Joueur? cible, int? numero = null)
    {
        var b = new BulletinJoueur(numero ?? p.NumeroScrutin, cible?.Pseudo ?? "");
        return ((BulletinJoueur)Messages.Lire(Messages.Ecrire(b))).Deposer(p, votant.Pseudo);
    }

    // ---------------------------------------------------------------- moteur

    [Test]
    public void On_ne_vote_pas_contre_soi_mais_on_peut_voter_pour_soi_a_l_election()
    {
        p.OuvrirUrne();
        Assert.That(Vue(a.Alice).Scrutin.Candidats, Does.Contain("Alice"));
        Assert.That(Envoyer(a.Alice, a.Alice), Is.True);
        p.CloreUrne();
        Assert.That(p.ValiderElection(), Is.True);
        Assert.That(a.Partie.Maire, Is.SameAs(a.Alice));

        p.OuvrirUrne();
        Assert.That(Vue(a.Alice).Scrutin.Candidats, Does.Not.Contain("Alice"));
        Assert.That(Envoyer(a.Alice, a.Alice), Is.False);
        Assert.That(p.Urne.AVote(a.Alice), Is.False);
    }

    [Test]
    public void Les_abstentions_ne_comptent_pour_personne()
    {
        ElireChloe();
        p.OuvrirUrne();
        Envoyer(a.Alice, null);
        Envoyer(a.Bruno, null);
        Envoyer(a.Chloe, a.David);
        p.CloreUrne();
        Assert.That(p.Urne.Abstentions, Is.EqualTo(new[] { a.Alice, a.Bruno }));
        Assert.That(p.ValiderVote(), Is.True);
        Assert.That(a.David.CartesRestantes, Is.EqualTo(1));
    }

    [Test]
    public void Si_tout_le_monde_s_abstient_personne_n_est_elimine([Values] ModeEgalite egalite)
    {
        Commencer(egalite);
        ElireChloe();
        p.OuvrirUrne();
        Assert.That(p.ValiderVote(), Is.False, "aucun bulletin : le MJ a sans doute validé trop tôt");
        foreach (var j in a.Partie.Joueurs) Envoyer(j, null);
        Assert.That(p.ValiderVote(), Is.True);
        Assert.That(a.Partie.Joueurs.Sum(j => j.CartesRestantes), Is.EqualTo(16));
        Assert.That(a.Partie.NombreVotesEffectues, Is.EqualTo(1));
        Assert.That(p.AnnoncesDuJour.Last().Lignes, Is.EqualTo(new[] { "Tout le monde s'est abstenu : personne n'est éliminé." }));
        Assert.That(p.EtapeDuJour, Is.EqualTo(EtapeJour.FinDeJour));
    }

    [Test]
    public void Si_tout_le_monde_s_abstient_les_deux_voix_du_Corbeau_suffisent()
    {
        Commencer(ModeEgalite.PersonneElimine, n => n.CorbeauDesigne(a.David));
        ElireChloe();
        p.OuvrirUrne();
        foreach (var j in a.Partie.Joueurs) Envoyer(j, null);
        Assert.That(p.ValiderVote(), Is.True);
        Assert.That(a.David.CartesRestantes, Is.EqualTo(1));
    }

    [Test]
    public void Un_maire_ne_peut_pas_etre_elu_sans_aucune_voix()
    {
        p.OuvrirUrne();
        foreach (var j in a.Partie.Joueurs) Envoyer(j, null);
        Assert.That(p.ValiderElection(), Is.False);
        Assert.That(a.Partie.MaireDejaElu, Is.False);
        Assert.That(p.UrneOuverte, Is.True, "les joueurs peuvent encore changer leur bulletin");
    }

    [Test]
    public void Une_correction_du_MJ_pendant_le_vote_annule_les_bulletins_devenus_impossibles()
    {
        ElireChloe();
        p.OuvrirUrne();
        Envoyer(a.Alice, a.David);
        Envoyer(a.David, a.Bruno);
        p.RetirerCarte(a.David);
        Assert.That(p.Urne.AVote(a.Alice), Is.True, "David est encore en jeu");
        p.RetirerCarte(a.David);
        Assert.That(p.Urne.Bulletins, Is.Empty);
        Assert.That(p.Urne.EnAttente, Does.Contain(a.Alice).And.Not.Contain(a.David));
        Assert.That(Vue(a.Alice).Scrutin.AVote, Is.False);
        Assert.That(Vue(a.David).Scrutin, Is.Null);
    }

    // ---------------------------------------------------------------- ouverture et clôture

    [Test]
    public void Les_telephones_ne_votent_que_si_le_MJ_a_ouvert_le_vote()
    {
        ElireChloe();
        Assert.That(Vue(a.Alice).Scrutin, Is.Null);
        Assert.That(Envoyer(a.Alice, a.David), Is.False);

        p.OuvrirUrne();
        Assert.That(Vue(a.Alice).Moment, Is.EqualTo(MomentPartie.Vote));
        Assert.That(Envoyer(a.Alice, a.David), Is.True);

        p.CloreUrne();
        Assert.That(Vue(a.Alice).Moment, Is.EqualTo(MomentPartie.Jour));
        Assert.That(Envoyer(a.Alice, a.Bruno), Is.False);
        Assert.That(p.Urne.Bulletins[a.Alice], Is.SameAs(a.David));

        int numero = p.NumeroScrutin;
        p.OuvrirUrne();
        Assert.That(p.NumeroScrutin, Is.EqualTo(numero), "rouvrir garde les bulletins");
        Assert.That(Vue(a.Alice).Scrutin.AVote, Is.True);
        Assert.That(p.Erreur, Is.Null, "un bulletin refusé ne dérange pas le MJ");
    }

    [Test]
    public void On_peut_changer_d_avis_et_seul_le_dernier_bulletin_compte()
    {
        ElireChloe();
        p.OuvrirUrne();
        Envoyer(a.Alice, a.David);
        Envoyer(a.Alice, a.Emma);
        Assert.That(p.VoteEnCours.Decompter().Voix, Is.EqualTo(new Dictionary<Joueur, int> { [a.Emma] = 1 }));
        Assert.That(Vue(a.Alice).Scrutin.Recus, Is.EqualTo(2));
    }

    [Test]
    public void Les_elimines_et_l_Idiot_deja_vote_ne_votent_pas()
    {
        ElireChloe();
        // Gaëlle est aussi l'Ange : elle ne doit pas être désignée au premier vote.
        p.EliminerParVote(a.Farid);
        p.PasserALaNuit();
        p.CalculerAube();
        p.ConfirmerAube();
        p.EliminerParVote(a.Gaelle);
        p.PasserALaNuit();
        p.CalculerAube();
        p.ConfirmerAube();
        p.RetirerCarte(a.David);
        p.RetirerCarte(a.David);
        p.OuvrirUrne();
        foreach (var j in new[] { a.Gaelle, a.David })
        {
            Assert.That(Vue(j).Moment, Is.EqualTo(MomentPartie.Vote));
            Assert.That(Vue(j).Scrutin, Is.Null);
            Assert.That(Envoyer(j, a.Alice), Is.False);
        }
        Assert.That(Vue(a.Alice).Scrutin.Candidats, Does.Contain("Gaëlle").And.Not.Contain("David"));
        Assert.That(p.Urne.EnAttente, Has.Count.EqualTo(6));
    }

    [Test]
    public void Au_revote_du_maire_un_bulletin_du_premier_tour_arrive_trop_tard()
    {
        p.OuvrirUrne();
        int premier = p.NumeroScrutin;
        Envoyer(a.Alice, a.Chloe);
        Envoyer(a.Bruno, a.Emma);
        p.CloreUrne();
        Assert.That(p.ValiderElection(), Is.False);
        Assert.That(p.UrneOuverte, Is.False, "le MJ annonce l'égalité, puis rouvre");
        p.OuvrirUrne();
        Assert.That(Vue(a.Alice).Scrutin.Candidats, Is.EqualTo(new[] { "Chloé", "Emma" }));
        Assert.That(Vue(a.Alice).Scrutin.AVote, Is.False);
        Assert.That(Vue(a.Alice).Scrutin.Recus, Is.Zero);
        Assert.That(Envoyer(a.Alice, a.Chloe, premier), Is.False);
        Assert.That(Envoyer(a.Alice, a.Chloe), Is.True);
        Assert.That(p.ValiderElection(), Is.True);
        Assert.That(p.UrneOuverte, Is.False);
        Assert.That(a.Partie.Maire, Is.SameAs(a.Chloe));
    }

    [Test]
    public void Un_bulletin_en_retard_ne_compte_pas_au_second_vote_du_Juge_begue()
    {
        var c = new Aide(new OptionsPartie { ModeVote = ModeVote.DansApplication, ModeEgalite = ModeEgalite.MaireTranche }, CatalogueCartes.JugeBegue);
        a = c;
        p = new PiloteMJ(a.Partie);
        p.CalculerAube();
        p.ConfirmerAube();
        ElireChloe();
        p.JugeBegueDemandeUnSecondVote();
        p.OuvrirUrne();
        int premier = p.NumeroScrutin;
        Envoyer(a.Alice, a.David);
        Assert.That(p.ValiderVote(), Is.True);
        Assert.That(p.EtapeDuJour, Is.EqualTo(EtapeJour.Vote));
        Assert.That(p.UrneOuverte, Is.False);
        p.OuvrirUrne();
        Assert.That(Envoyer(a.Bruno, a.David, premier), Is.False);
        Assert.That(p.Urne.EnAttente, Has.Count.EqualTo(8));
    }

    [Test]
    public void Le_MJ_peut_saisir_ou_annuler_un_bulletin_meme_apres_la_cloture()
    {
        ElireChloe();
        p.OuvrirUrne();
        p.CloreUrne();
        Assert.That(p.SaisirBulletin(a.Hugo, a.David), Is.True);
        Assert.That(p.SaisirBulletin(a.Hugo, a.Hugo), Is.False);
        Assert.That(p.Erreur, Is.Not.Null);
        Assert.That(p.Urne.AVote(a.Hugo), Is.True);
        p.RetirerBulletin(a.Hugo);
        Assert.That(p.Urne.AVote(a.Hugo), Is.False);
    }

    // ---------------------------------------------------------------- secret et messages

    [Test]
    public void L_etat_envoye_aux_joueurs_ne_dit_rien_des_votes()
    {
        ElireChloe();
        p.OuvrirUrne();
        var avant = a.Partie.Joueurs.ToDictionary(j => j, j => Messages.Ecrire(Vue(j)));
        Envoyer(a.Alice, a.David);
        foreach (var j in a.Partie.Joueurs.Where(j => j != a.Alice))
            Assert.That(Messages.Ecrire(Vue(j)), Is.EqualTo(avant[j]), j + " n'apprend même pas qu'Alice a voté");
        var pourDavid = Messages.Ecrire(Vue(a.Alice));
        Envoyer(a.Alice, a.Emma);
        var pourEmma = Messages.Ecrire(Vue(a.Alice));
        Assert.That(pourEmma.Zip(pourDavid).Count(x => x.First != x.Second), Is.EqualTo(1), "seul le compteur de réception change");
    }

    [Test]
    public void Le_scrutin_fait_l_aller_retour_et_un_message_coupe_est_ignore()
    {
        p.OuvrirUrne();
        Envoyer(a.Alice, a.Emma);
        var octets = Messages.Ecrire(Vue(a.Alice));
        var s = ((EtatJoueur)Messages.Lire(octets)).Scrutin;
        Assert.That(s.Numero, Is.EqualTo(p.NumeroScrutin));
        Assert.That(s.EstElection && s.AVote, Is.True);
        Assert.That(s.Candidats, Has.Count.EqualTo(8));
        for (int n = 0; n < octets.Length; n++) Assert.That(Messages.Lire(octets[..n]), Is.Null, "coupé à " + n);
    }

    [Test]
    public void Un_bulletin_pour_un_inconnu_est_refuse()
    {
        p.OuvrirUrne();
        Assert.That(new BulletinJoueur(p.NumeroScrutin, "Intrus").Deposer(p, "Alice"), Is.False);
        Assert.That(new BulletinJoueur(p.NumeroScrutin, "Alice").Deposer(p, "Intrus"), Is.False);
        Assert.That(p.Urne.EnAttente, Has.Count.EqualTo(8));
    }

    [Test]
    public void Avec_18_joueurs_aux_longs_pseudos_le_message_reste_assez_petit()
    {
        var noms = Enumerable.Range(0, 18).Select(i => new string('é', 18) + i.ToString("00"));
        var etat = new EtatJoueur(MomentPartie.Vote, scrutin: new ScrutinJoueur(1, false, noms, false, 0));
        Assert.That(Messages.Ecrire(etat), Has.Length.LessThan(Messages.TailleMax / 4));
    }

    // ---------------------------------------------------------------- options de début de partie

    [Test]
    public void Sans_abstention_le_bouton_disparait_et_un_bulletin_blanc_est_refuse()
    {
        a.Partie.Options.AbstentionPermise = false;
        p.OuvrirUrne();
        var vue = (EtatJoueur)Messages.Lire(Messages.Ecrire(Vue(a.Alice)));
        Assert.That(vue.Scrutin.AbstentionPermise, Is.False);
        var b = new BulletinEnMain();
        b.Actualiser(vue);
        b.Selectionner("");
        Assert.That(b.Selection, Is.Null);
        Assert.That(Envoyer(a.Alice, null), Is.False);
        Assert.That(p.SaisirBulletin(a.Alice, null), Is.False);
        Assert.That(p.Urne.AVote(a.Alice), Is.False);
    }

    [Test]
    public void Les_options_choisies_a_la_preparation_arrivent_dans_la_partie([Values] bool oui)
    {
        var prepa = new PreparationPartie { Variante = Variante.Classique };
        foreach (var n in new[] { "A", "B", "C", "D", "E", "F" }) prepa.AjouterJoueur(n);
        prepa.ChangerQuantite(CatalogueCartes.LoupGarou, 1);
        prepa.ChangerQuantite(CatalogueCartes.Villageois, 5);
        prepa.Options.AbstentionPermise = oui;
        prepa.Options.VoixVisibles = oui;
        var options = prepa.Creer(new Random(1)).Options;
        Assert.That(options.AbstentionPermise, Is.EqualTo(oui));
        Assert.That(options.VoixVisibles, Is.EqualTo(oui));
    }

    [Test]
    public void Le_nombre_de_voix_n_est_montre_que_si_l_option_le_dit_et_apres_validation([Values] bool visible)
    {
        a.Partie.Options.VoixVisibles = visible;
        ElireChloe();
        p.OuvrirUrne();
        Envoyer(a.Alice, a.David);
        Envoyer(a.Bruno, a.David);
        Envoyer(a.Emma, a.Alice);
        Envoyer(a.Hugo, null);
        p.CloreUrne();
        Assert.That(Vue(a.Alice).Resultat, Is.Null, "le MJ n'a pas encore validé");
        p.ValiderVote();
        var octets = Messages.Ecrire(Vue(a.Alice));
        var r = ((EtatJoueur)Messages.Lire(octets)).Resultat;
        if (visible)
        {
            Assert.That(r.Titre, Is.EqualTo("Vote du village"));
            Assert.That(r.Lignes, Is.EqualTo(new[] { "David : 2 voix", "Alice : 1 voix", "Abstentions : 1" }));
            for (int n = 0; n < octets.Length; n++) Assert.That(Messages.Lire(octets[..n]), Is.Null, "coupé à " + n);
        }
        else Assert.That(r, Is.Null);
        p.PasserALaNuit();
        Assert.That(Vue(a.Alice).Resultat, Is.Null);
        p.CalculerAube();
        p.ConfirmerAube();
        Assert.That(Vue(a.Alice).Resultat, Is.Null, "le vote d'hier n'est plus affiché");
    }

    [Test]
    public void Les_voix_de_l_election_sont_montrees_a_chaque_tour()
    {
        a.Partie.Options.VoixVisibles = true;
        p.OuvrirUrne();
        Envoyer(a.Alice, a.Chloe);
        Envoyer(a.Bruno, a.Emma);
        p.ValiderElection();
        var premier = Vue(a.David).Resultat;
        Assert.That(premier.Titre, Is.EqualTo("Élection du Capitaine"));
        Assert.That(premier.Lignes, Is.EqualTo(new[] { "Chloé : 1 voix", "Emma : 1 voix" }));
        p.OuvrirUrne();
        Envoyer(a.Alice, a.Chloe);
        p.ValiderElection();
        Assert.That(Vue(a.David).Resultat.Lignes, Is.EqualTo(new[] { "Chloé : 1 voix" }));
        Assert.That(Vue(a.David).Resultat.Numero, Is.Not.EqualTo(premier.Numero));
    }

    // ---------------------------------------------------------------- téléphone

    [Test]
    public void Le_telephone_choisit_confirme_puis_oublie_le_nom()
    {
        ElireChloe();
        p.OuvrirUrne();
        var b = new BulletinEnMain();
        b.Actualiser(Vue(a.Alice));
        Assert.That(b.DoitChoisir, Is.True);
        Assert.That(b.Confirmer(), Is.Null, "rien n'est sélectionné");
        b.Selectionner("David");
        b.Selectionner("David");
        Assert.That(b.Selection, Is.Null);
        b.Selectionner("Alice");
        Assert.That(b.Selection, Is.Null, "pas contre soi");
        b.Selectionner("David");
        var bulletin = b.Confirmer();
        Assert.That(bulletin.Choix, Is.EqualTo("David"));
        Assert.That(b.Selection, Is.Null);
        Assert.That(b.EnvoiEnCours, Is.True);
        Assert.That(b.DoitChoisir, Is.False);

        bulletin.Deposer(p, "Alice");
        b.Actualiser(Vue(a.Alice));
        Assert.That(b.EnvoiEnCours, Is.False);
        Assert.That(b.DoitChoisir, Is.False);

        b.Modifier();
        Assert.That(b.DoitChoisir, Is.True);
        b.AnnulerModification();
        Assert.That(b.DoitChoisir, Is.False);
        b.Modifier();
        b.Selectionner("");
        bulletin = b.Confirmer();
        b.Actualiser(Vue(a.Alice));
        Assert.That(b.EnvoiEnCours, Is.True, "le MJ n'a pas encore reçu le changement");
        bulletin.Deposer(p, "Alice");
        b.Actualiser(Vue(a.Alice));
        Assert.That(b.EnvoiEnCours, Is.False);
        Assert.That(p.Urne.Abstentions, Is.EqualTo(new[] { a.Alice }));

        p.CloreUrne();
        b.Actualiser(Vue(a.Alice));
        Assert.That(b.Scrutin, Is.Null);
    }

    [Test]
    public void Le_telephone_repart_de_zero_au_revote_et_si_le_nom_choisi_disparait()
    {
        p.OuvrirUrne();
        var b = new BulletinEnMain();
        b.Actualiser(Vue(a.Alice));
        b.Selectionner("David");
        p.RetirerCarte(a.David);
        p.RetirerCarte(a.David);
        b.Actualiser(Vue(a.Alice));
        Assert.That(b.Selection, Is.Null);

        b.Selectionner("Emma");
        b.Confirmer();
        b.Actualiser(new EtatJoueur(MomentPartie.Vote, scrutin: new ScrutinJoueur(99, true, new[] { "Emma" }, false, 0)));
        Assert.That(b.DoitChoisir, Is.True);
        b.Actualiser(null);
        Assert.That(b.DoitChoisir, Is.False);
    }
}
