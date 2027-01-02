using LoupGarou.MJ;
using LoupGarou.Salon;
using C = LoupGarou.Moteur.CatalogueCartes;

namespace LoupGarou.Moteur.Tests;

/// <summary>Le Voleur choisit sa carte sur son téléphone, le MJ valide (Alice est le Voleur).</summary>
public class VoleurSurTelephoneTests
{
    PiloteMJ p = null!;
    Joueur Alice => p.Partie.Joueurs[0];
    Joueur Bruno => p.Partie.Joueurs[1];

    [SetUp]
    public void Preparer() => Commencer(C.Chasseur, C.Cupidon);

    void Commencer(params DefinitionCarte[] horsJeu)
    {
        p = new PiloteMJ(new Partie(Variante.CBEA, Aide.SansMaire, new[]
        {
            new AttributionJoueur("Alice", C.LoupGarou, C.Voleur), new AttributionJoueur("Bruno", C.Villageois, C.Voyante),
            new AttributionJoueur("Chloé", C.Villageois, C.Salvateur), new AttributionJoueur("David", C.Villageois, C.Corbeau),
            new AttributionJoueur("Emma", C.Villageois, C.Sorciere),
        }, horsJeu));
        p.TerminerDistribution();
    }

    EtatJoueur Vue(Joueur j) => (EtatJoueur)Messages.Lire(Messages.Ecrire(EtatJoueur.Pour(p, j.Pseudo)));

    /// <summary>Choisit comme le fait un téléphone : par un message qui passe en octets.</summary>
    bool Envoyer(Joueur j, DefinitionCarte? carte) =>
        ((ChoixCarteJoueur)Messages.Lire(Messages.Ecrire(new ChoixCarteJoueur(carte?.Id ?? "")))).Deposer(p, j.Pseudo);

    [Test]
    public void Seul_le_Voleur_recoit_les_cartes_et_seulement_quand_le_MJ_l_appelle()
    {
        foreach (var j in p.Partie.Joueurs) Assert.That(Vue(j).Offre, Is.Null, "avant l'appel, rien ne s'allume");
        Assert.That(p.FaireChoisirSurTelephone(), Is.True);

        var v = Vue(Alice);
        Assert.That(v.Moment, Is.EqualTo(MomentPartie.Nuit));
        Assert.That(v.Cartes, Is.Empty);
        Assert.That(v.Offre.Cartes.Select(c => (c.Etiquette, c.Nom)), Is.EqualTo(new[] { ("Pouvoir", "Chasseur"), ("Pouvoir", "Cupidon") }));
        Assert.That(v.Offre.Recu, Is.False);

        var nuit = Messages.Ecrire(new EtatJoueur(MomentPartie.Nuit));
        foreach (var j in p.Partie.Joueurs.Skip(1))
            Assert.That(Messages.Ecrire(EtatJoueur.Pour(p, j.Pseudo)), Is.EqualTo(nuit));
    }

    [Test]
    public void Le_choix_remonte_au_MJ_et_l_echange_attend_sa_validation()
    {
        p.FaireChoisirSurTelephone();
        Assert.That(p.ValiderChoixRecu(), Is.False, "rien n'est encore choisi");
        Assert.That(Envoyer(Alice, C.Cupidon), Is.True);
        Assert.That(p.ChoixRecu.Carte, Is.EqualTo(C.Cupidon));
        Assert.That(Alice.AEncore(IdsCartes.Voleur), Is.True);
        Assert.That(Vue(Alice).Offre.Recu, Is.True);

        Assert.That(p.ValiderChoixRecu(), Is.True);
        Assert.That(Alice.AEncore(IdsCartes.Cupidon), Is.True);
        Assert.That(p.Partie.CartesHorsJeu, Is.EquivalentTo(new[] { C.Chasseur, C.Voleur }));
        Assert.That(Vue(Alice).Offre, Is.Null);
        Assert.That(p.EtapeCourante.Role.Id, Is.EqualTo(IdsCartes.Cupidon), "la carte volée sert dès cette nuit");
    }

    [Test]
    public void Le_Voleur_peut_garder_sa_carte()
    {
        p.FaireChoisirSurTelephone();
        Assert.That(Envoyer(Alice, null), Is.True);
        Assert.That(p.ChoixRecu.Carte, Is.Null);
        Assert.That(p.ValiderChoixRecu(), Is.True);
        Assert.That(Alice.AEncore(IdsCartes.Voleur), Is.True);
        Assert.That(p.EtapeCourante.Role.Id, Is.Not.EqualTo(IdsCartes.Voleur));
    }

    [Test]
    public void Les_choix_qui_ne_sont_pas_permis_sont_ignores()
    {
        Commencer(C.Chasseur, C.Villageois);
        Assert.That(Envoyer(Alice, C.Chasseur), Is.False, "le MJ ne l'a pas encore appelé");
        p.FaireChoisirSurTelephone();
        Assert.That(Vue(Alice).Offre.Cartes.Select(c => c.Nom), Is.EqualTo(new[] { "Chasseur" }), "jamais une Race");
        Assert.That(Envoyer(Bruno, C.Chasseur), Is.False);
        Assert.That(Envoyer(Alice, C.Villageois), Is.False);
        Assert.That(Envoyer(Alice, C.Sorciere), Is.False);
        Assert.That(p.ChoixRecu, Is.Null);
        Assert.That(p.Erreur, Is.Null, "le MJ n'a rien fait de mal");
        Assert.That(Envoyer(Alice, C.Chasseur), Is.True);
        Assert.That(Envoyer(Alice, null), Is.False, "un choix reçu ne change plus sous les yeux du MJ");
        Assert.That(p.ChoixRecu.Carte, Is.EqualTo(C.Chasseur));
    }

    [Test]
    public void Le_MJ_peut_faire_rechoisir_ou_saisir_lui_meme()
    {
        p.FaireChoisirSurTelephone();
        Envoyer(Alice, C.Chasseur);
        Assert.That(p.FaireChoisirSurTelephone(), Is.True);
        Assert.That(Vue(Alice).Offre.Recu, Is.False);
        Assert.That(p.ValiderEtape(new ChoixEtape { Carte = C.Cupidon }), Is.True);
        Assert.That(Alice.AEncore(IdsCartes.Cupidon), Is.True);
        Assert.That(Envoyer(Alice, C.Chasseur), Is.False, "trop tard");
    }

    [Test]
    public void Le_Voleur_ne_choisit_plus_les_nuits_suivantes_ni_sans_carte_hors_jeu()
    {
        p.PasserEtape();
        Assert.That(p.FaireChoisirSurTelephone(), Is.False);
        Commencer();
        Assert.That(p.FaireChoisirSurTelephone(), Is.False);
        Assert.That(Vue(Alice).Offre, Is.Null);
    }

    [Test]
    public void En_classique_le_Voleur_voit_aussi_les_Races_sans_que_l_etiquette_le_dise()
    {
        p = new PiloteMJ(new Partie(Variante.Classique, Aide.SansMaire, new[] { C.Voleur, C.LoupGarou, C.Voyante, C.Villageois, C.Villageois, C.Villageois }
            .Select((c, i) => new AttributionJoueur("J" + i, c)), new[] { C.LoupGarou, C.Chasseur }));
        p.TerminerDistribution();
        p.FaireChoisirSurTelephone();
        Assert.That(Vue(Alice).Offre.Cartes.Select(c => (c.Etiquette, c.Nom)), Is.EqualTo(new[] { ("Carte", "Loup-garou"), ("Carte", "Chasseur") }));
        Envoyer(Alice, C.LoupGarou);
        Assert.That(p.ValiderChoixRecu(), Is.True);
        Assert.That(Alice.EstLoup, Is.True);
    }

    [Test]
    public void Un_message_coupe_est_ignore()
    {
        p.FaireChoisirSurTelephone();
        foreach (var octets in new[] { Messages.Ecrire(EtatJoueur.Pour(p, "Alice")), Messages.Ecrire(new ChoixCarteJoueur("chasseur")) })
            for (int n = 0; n < octets.Length; n++) Assert.That(Messages.Lire(octets[..n]), Is.Null, "coupé à " + n);
    }

    [Test]
    public void Sur_le_telephone_il_faut_selectionner_puis_confirmer()
    {
        var vol = new ChoixEnMain();
        vol.Actualiser(Vue(Alice));
        Assert.That(vol.DoitChoisir, Is.False);
        p.FaireChoisirSurTelephone();
        vol.Actualiser(Vue(Alice));
        Assert.That(vol.Confirmer(), Is.Null);
        vol.Selectionner("sorciere");
        Assert.That(vol.Selection, Is.Null);
        vol.Selectionner("chasseur");
        vol.Selectionner("chasseur");
        Assert.That(vol.Selection, Is.Null);
        vol.Selectionner("");
        vol.Selectionner("cupidon");
        Assert.That(vol.Confirmer().Carte, Is.EqualTo("cupidon"));
        Assert.That((vol.DoitChoisir, vol.Selection), Is.EqualTo((false, (string?)null)));

        // Coupure avant l'arrivée du message : le MJ renvoie l'offre, il faut recommencer.
        vol.Actualiser(Vue(Alice));
        Assert.That(vol.DoitChoisir, Is.True);

        Envoyer(Alice, C.Cupidon);
        vol.Actualiser(Vue(Alice));
        Assert.That((vol.DoitChoisir, vol.Offre.Recu), Is.EqualTo((false, true)));
        p.ValiderChoixRecu();
        vol.Actualiser(Vue(Alice));
        Assert.That(vol.Offre, Is.Null);
    }
}
