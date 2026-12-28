using LoupGarou.Salon;

namespace LoupGarou.Tests;

public class AnimationsJoueurTests
{
    static EtatJoueur Etat(MomentPartie moment, bool pouvoirPerdu = false, string pouvoir = "voyante") => new(moment, new[]
    {
        new CarteJoueur("ange", "Race", "Ange", "", false),
        new CarteJoueur(pouvoir, "Pouvoir", pouvoir, "", pouvoirPerdu),
    });

    static readonly EtatJoueur Nuit = new(MomentPartie.Nuit);

    CartesEnMain main = null!;
    AnimationsJoueur anim = null!;

    [SetUp]
    public void Commencer()
    {
        main = new CartesEnMain();
        anim = new AnimationsJoueur(main);
        Recevoir(Etat(MomentPartie.Distribution));
    }

    void Recevoir(EtatJoueur? etat)
    {
        main.Actualiser(etat);
        anim.Avancer(0.01f);
    }

    void Attendre(float secondes)
    {
        for (float t = 0; t < secondes; t += 0.02f) anim.Avancer(0.02f);
    }

    [Test]
    public void Toucher_retourne_la_carte_peu_a_peu_et_retoucher_la_recache()
    {
        main.Toucher(0);
        Attendre(AnimationsJoueur.Retournement / 2);
        Assert.That(anim.Face(0), Is.InRange(0.3f, 0.7f));
        Attendre(1);
        Assert.That((anim.Face(0), anim.Face(1)), Is.EqualTo((1f, 0f)));
        main.Toucher(0);
        Attendre(1);
        Assert.That(anim.Face(0), Is.EqualTo(0f));
    }

    [Test]
    public void La_nuit_cache_les_cartes_tout_de_suite_puis_la_lune_se_leve_apres_le_fondu()
    {
        main.Toucher(0);
        Attendre(1);
        Recevoir(Nuit);
        Assert.That(anim.Face(0), Is.EqualTo(0f));
        Assert.That(anim.Nuit, Is.InRange(0.001f, 0.1f));
        Assert.That(anim.Lune, Is.EqualTo(0f));
        Attendre(AnimationsJoueur.Fondu + AnimationsJoueur.LeverDeLune / 2);
        Assert.That(anim.Nuit, Is.EqualTo(1f));
        Assert.That(anim.Lune, Is.InRange(0.4f, 0.6f));
    }

    [Test]
    public void Une_carte_perdue_dans_la_nuit_se_retourne_puis_se_dechire_une_fois_le_jour_leve()
    {
        Recevoir(Nuit);
        Attendre(10);
        Recevoir(Etat(MomentPartie.Jour, pouvoirPerdu: true));
        Attendre(AnimationsJoueur.Fondu / 2);
        Assert.That((anim.Face(1), anim.Perte(1)), Is.EqualTo((0f, 0f)));
        Attendre(AnimationsJoueur.Fondu / 2 + AnimationsJoueur.Retournement + AnimationsJoueur.Dechirure / 2);
        Assert.That(anim.Face(1), Is.EqualTo(1f));
        Assert.That(anim.Perte(1), Is.InRange(0.3f, 0.7f));
        Attendre(1);
        Assert.That((anim.Perte(1), anim.Face(0), anim.Perte(0)), Is.EqualTo((1f, 0f, 0f)));
        // Le jour suivant, la déchirure ne se rejoue pas.
        Recevoir(Nuit);
        Attendre(3);
        Recevoir(Etat(MomentPartie.Jour, pouvoirPerdu: true));
        Assert.That((anim.Face(1), anim.Perte(1)), Is.EqualTo((1f, 1f)));
    }

    [Test]
    public void Apres_une_reconnexion_rien_ne_se_rejoue()
    {
        Recevoir(null);
        Recevoir(Etat(MomentPartie.Jour, pouvoirPerdu: true));
        Assert.That((anim.Face(1), anim.Perte(1), anim.Nuit), Is.EqualTo((1f, 1f, 0f)));
        Recevoir(null);
        Recevoir(Nuit);
        Assert.That((anim.Nuit, anim.Lune), Is.EqualTo((1f, 1f)));
    }

    [Test]
    public void Une_carte_rendue_ou_remplacee_ne_montre_jamais_sa_nouvelle_face()
    {
        Recevoir(Etat(MomentPartie.Jour, pouvoirPerdu: true));
        Attendre(3);
        Recevoir(Etat(MomentPartie.Distribution, pouvoir: "sorciere"));
        Assert.That((anim.Face(1), anim.Perte(1)), Is.EqualTo((0f, 0f)));
    }

    [Test]
    public void Telephone_verrouille_les_cartes_secretes_sont_de_dos_aussitot()
    {
        main.Toucher(0);
        Attendre(1);
        main.ToutCacher();
        anim.RetournerSansAttendre();
        Assert.That(anim.Face(0), Is.EqualTo(0f));
    }
}
