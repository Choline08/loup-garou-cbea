using LoupGarou.MJ;
using LoupGarou.Salon;

namespace LoupGarou.Moteur.Tests;

public class SalonTests
{
    PreparationPartie preparation = null!;
    SalleAttente salon = null!;

    [SetUp]
    public void Ouvrir()
    {
        preparation = new PreparationPartie();
        salon = new SalleAttente(preparation);
    }

    [Test]
    public void Un_joueur_qui_entre_apparait_dans_la_preparation()
    {
        var r = salon.Entrer(1, "a", "  Alice ");
        Assert.That(r.Accepte, Is.True);
        Assert.That(r.Joueur.EstConnecte, Is.True);
        Assert.That(preparation.Pseudos, Is.EqualTo(new[] { "Alice" }));
    }

    [Test]
    public void Deux_joueurs_ne_peuvent_pas_avoir_le_meme_pseudo()
    {
        salon.Entrer(1, "a", "Alice");
        var r = salon.Entrer(2, "b", "ALICE");
        Assert.That(r.Accepte, Is.False);
        Assert.That(r.Refus, Does.Contain("déjà pris"));
        Assert.That(preparation.Pseudos, Has.Count.EqualTo(1));
    }

    [Test]
    public void Un_pseudo_ajoute_a_la_main_par_le_MJ_est_pris_aussi()
    {
        preparation.AjouterJoueur("Bruno");
        Assert.That(salon.Entrer(1, "a", "bruno").Accepte, Is.False);
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("\n\t")]
    [TestCase(null)]
    public void Un_pseudo_vide_est_refuse(string? pseudo) =>
        Assert.That(salon.Entrer(1, "a", pseudo).Accepte, Is.False);

    [Test]
    public void La_salle_est_limitee_a_18_joueurs()
    {
        for (int i = 0; i < 18; i++) Assert.That(salon.Entrer((ulong)i + 1, "j" + i, "P" + i).Accepte, Is.True);
        var r = salon.Entrer(99, "trop", "Zoé");
        Assert.That(r.Refus, Does.Contain("complète"));
    }

    [Test]
    public void Apres_une_coupure_le_telephone_retrouve_sa_place()
    {
        salon.Entrer(1, "a", "Alice");
        salon.Entrer(2, "b", "Bruno");
        salon.Deconnecter(1);
        Assert.That(salon.Joueurs[0].EstConnecte, Is.False);
        Assert.That(preparation.Pseudos, Is.EqualTo(new[] { "Alice", "Bruno" }));

        var r = salon.Entrer(3, "a", "Alice");
        Assert.That(r.Joueur, Is.SameAs(salon.Joueurs[0]));
        Assert.That(r.ConnexionRemplacee, Is.Null);
        Assert.That(preparation.Pseudos, Is.EqualTo(new[] { "Alice", "Bruno" }));
    }

    [Test]
    public void Le_retour_avant_que_la_coupure_soit_vue_remplace_l_ancienne_connexion()
    {
        salon.Entrer(1, "a", "Alice");
        var r = salon.Entrer(3, "a", "Alice");
        Assert.That(r.ConnexionRemplacee, Is.EqualTo(1));

        // La coupure de l'ancienne connexion arrive ensuite : elle ne déconnecte pas la nouvelle.
        salon.Deconnecter(1);
        Assert.That(salon.Joueurs[0].Connexion, Is.EqualTo(3));
    }

    [Test]
    public void Apres_la_distribution_seuls_les_joueurs_connus_entrent_et_gardent_leur_pseudo()
    {
        salon.Entrer(1, "a", "Alice");
        salon.LancerPartie();
        salon.Deconnecter(1);

        Assert.That(salon.Entrer(2, "b", "Bruno").Refus, Does.Contain("déjà commencé"));
        var r = salon.Entrer(3, "a", "Autre");
        Assert.That(r.Joueur.Pseudo, Is.EqualTo("Alice"));
        Assert.That(preparation.Pseudos, Is.EqualTo(new[] { "Alice" }));
    }

    [Test]
    public void Connaitre_un_pseudo_ne_suffit_pas_pour_prendre_la_place_d_un_autre()
    {
        salon.Entrer(1, "a", "Alice");
        salon.LancerPartie();
        salon.Deconnecter(1);
        Assert.That(salon.Entrer(2, "intrus", "Alice").Accepte, Is.False);

        salon.AutoriserReprise(salon.Joueurs[0]);
        Assert.That(salon.Entrer(3, "nouveau", "alice").Accepte, Is.True);
        Assert.That(salon.Joueurs, Has.Count.EqualTo(1));
        Assert.That(salon.Joueurs[0].Pseudo, Is.EqualTo("Alice"));

        // L'accord ne sert qu'une fois, et l'ancien téléphone n'a plus la place.
        salon.Deconnecter(3);
        Assert.That(salon.Entrer(4, "intrus", "Alice").Accepte, Is.False);
        Assert.That(salon.Entrer(5, "a", "Alice").Accepte, Is.False);
    }

    [Test]
    public void Un_joueur_connecte_ne_peut_pas_etre_remplace()
    {
        salon.Entrer(1, "a", "Alice");
        salon.AutoriserReprise(salon.Joueurs[0]);
        Assert.That(salon.Entrer(2, "b", "Alice").Accepte, Is.False);
    }

    [Test]
    public void Avant_la_distribution_on_peut_revenir_avec_un_autre_pseudo()
    {
        salon.Entrer(1, "a", "Alice");
        salon.Entrer(2, "b", "Bruno");
        Assert.That(salon.Entrer(1, "a", "Alicia").Accepte, Is.True);
        Assert.That(preparation.Pseudos, Is.EqualTo(new[] { "Alicia", "Bruno" }));
        Assert.That(salon.Entrer(1, "a", "Bruno").Accepte, Is.False);
        Assert.That(preparation.Pseudos, Is.EqualTo(new[] { "Alicia", "Bruno" }));
        Assert.That(salon.Entrer(1, "a", "ALICIA").Accepte, Is.True);
    }

    [Test]
    public void Une_connexion_n_occupe_qu_une_place()
    {
        salon.Entrer(1, "a", "Alice");
        Assert.That(salon.Entrer(1, "b", "Bruno").Accepte, Is.False);
    }

    [Test]
    public void Le_MJ_retire_un_joueur_avant_la_distribution_seulement()
    {
        salon.Entrer(1, "a", "Alice");
        salon.Entrer(2, "b", "Bruno");
        Assert.That(salon.Retirer("Alice"), Is.EqualTo(1));
        Assert.That(preparation.Pseudos, Is.EqualTo(new[] { "Bruno" }));

        salon.LancerPartie();
        Assert.That(salon.Retirer("Bruno"), Is.Null);
        Assert.That(salon.Joueurs, Has.Count.EqualTo(1));
    }

    [Test]
    public void Une_nouvelle_preparation_garde_les_joueurs_de_la_salle()
    {
        salon.Entrer(1, "a", "Alice");
        salon.Entrer(2, "b", "Zoé");
        var autre = new PreparationPartie();
        foreach (var n in new[] { "alice", "Bruno", "Chloé" }) autre.AjouterJoueur(n);
        salon.ChangerPreparation(autre);
        Assert.That(autre.Pseudos, Is.EqualTo(new[] { "Alice", "Zoé", "Bruno", "Chloé" }));
        salon.Entrer(3, "c", "David");
        Assert.That(autre.Pseudos, Does.Contain("David"));
        Assert.That(preparation.Pseudos, Does.Not.Contain("David"));
    }

    [Test]
    public void Quand_la_salle_se_ferme_les_places_restent()
    {
        salon.Entrer(1, "a", "Alice");
        salon.LancerPartie();
        salon.ToutDeconnecter();
        Assert.That(salon.Joueurs.Any(j => j.EstConnecte), Is.False);
        Assert.That(salon.Entrer(1, "a", "Alice").Accepte, Is.True);
    }

    [Test]
    public void Les_pseudos_et_les_codes_sont_nettoyes()
    {
        Assert.That(SalleAttente.NettoyerPseudo(" Jean \n  Paul "), Is.EqualTo("Jean Paul"));
        Assert.That(SalleAttente.NettoyerPseudo(new string('x', 30)), Has.Length.EqualTo(20));
        Assert.That(SalleAttente.NettoyerPseudo(new string('x', 19) + "🐺"), Is.EqualTo(new string('x', 19)));
        Assert.That(SalleAttente.NettoyerCode(" ab-c 12d "), Is.EqualTo("ABC12D"));
    }
}

public class MessagesTests
{
    [Test]
    public void Une_demande_d_entree_fait_l_aller_retour()
    {
        var d = (DemandeEntree)Messages.Lire(Messages.Ecrire(new DemandeEntree("clé", "Gaëlle 🐺")));
        Assert.That((d.Jeton, d.Pseudo), Is.EqualTo(("clé", "Gaëlle 🐺")));
    }

    [Test]
    public void L_etat_et_le_refus_font_l_aller_retour()
    {
        var e = (EtatSalle)Messages.Lire(Messages.Ecrire(new EtatSalle("Zoé", true, new[] { "Zoé", "Hugo" })));
        Assert.That(e.TonPseudo, Is.EqualTo("Zoé"));
        Assert.That(e.PartieLancee, Is.True);
        Assert.That(e.Pseudos, Is.EqualTo(new[] { "Zoé", "Hugo" }));
        Assert.That(((RefusEntree)Messages.Lire(Messages.Ecrire(new RefusEntree("non")))).Raison, Is.EqualTo("non"));
    }

    [Test]
    public void L_etat_envoye_ne_contient_ni_carte_ni_cle_secrete()
    {
        var p = new PreparationPartie();
        p.ChangerQuantite(CatalogueCartes.LoupGarou, 2);
        var salon = new SalleAttente(p);
        var alice = salon.Entrer(1, "cle-alice", "Alice").Joueur;
        salon.Entrer(2, "cle-bruno", "Bruno");
        var texte = System.Text.Encoding.UTF8.GetString(Messages.Ecrire(salon.EtatPour(alice)));
        Assert.That(texte, Does.Contain("Bruno"));
        Assert.That(texte, Does.Not.Contain("cle-").And.Not.Contain("Loup"));
    }

    [Test]
    public void Un_message_abime_ou_d_une_autre_version_est_ignore()
    {
        var bon = Messages.Ecrire(new EtatSalle("Zoé", false, new[] { "Zoé", "Hugo" }));
        for (int n = 0; n < bon.Length; n++) Assert.That(Messages.Lire(bon[..n]), Is.Null, "coupé à " + n);
        var autreVersion = (byte[])bon.Clone();
        autreVersion[0]++;
        Assert.That(Messages.Lire(autreVersion), Is.Null);
        Assert.That(Messages.Lire(null), Is.Null);
        Assert.That(Messages.Lire(new byte[Messages.TailleMax + 1]), Is.Null);

        var hasard = new System.Random(1);
        for (int i = 0; i < 2000; i++)
        {
            var bruit = new byte[hasard.Next(2, 60)];
            hasard.NextBytes(bruit);
            bruit[0] = Messages.Version;
            bruit[1] = (byte)hasard.Next(0, 5);
            Assert.DoesNotThrow(() => Messages.Lire(bruit));
        }
    }

    [Test]
    public void Le_signal_et_sa_reponse_circulent()
    {
        foreach (var reponse in new[] { false, true })
            Assert.That(((Signal)Messages.Lire(Messages.Ecrire(new Signal(reponse)))).EstReponse, Is.EqualTo(reponse));
    }
}
