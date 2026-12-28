using LoupGarou.Salon;

namespace LoupGarou.Tests;

public class AntiRebondTests
{
    AntiRebond filtre = null!;

    [SetUp]
    public void Commencer() => filtre = new AntiRebond();

    bool Toucher(float debut, float fin, float x = 100, float y = 100)
    {
        bool pris = filtre.Poser(debut, x, y, 20);
        Assert.That(filtre.Lever(fin, x, y), Is.EqualTo(pris));
        return pris;
    }

    [Test]
    public void Le_premier_toucher_compte_toujours() => Assert.That(Toucher(0, 0.1f), Is.True);

    [TestCase(0.1f)]
    [TestCase(2f)] // appui long : le double arrive quand le doigt se lève
    public void Le_clic_imite_juste_apres_est_ecarte(float duree)
    {
        Assert.That(Toucher(10, 10 + duree), Is.True);
        Assert.That(Toucher(10 + duree + 0.3f, 10 + duree + 0.31f, 104, 97), Is.False);
    }

    [Test]
    public void Toucher_ailleurs_ou_plus_tard_compte()
    {
        Toucher(10, 10.1f);
        Assert.That(Toucher(10.2f, 10.25f, 300), Is.True);
        Assert.That(Toucher(10.7f, 10.8f, 300), Is.True);
    }

    [Test]
    public void Un_double_ne_prolonge_pas_l_attente()
    {
        Toucher(10, 10.1f);
        Assert.That(Toucher(10.3f, 10.4f), Is.False);
        Assert.That(Toucher(10.55f, 10.6f), Is.True);
    }

    [Test]
    public void Le_doigt_a_glisse_le_double_est_ecarte_aux_deux_endroits([Values(100, 200)] int x)
    {
        filtre.Poser(10, 100, 100, 20);
        filtre.Lever(10.2f, 200, 100);
        Assert.That(Toucher(10.3f, 10.31f, x), Is.False);
    }
}
