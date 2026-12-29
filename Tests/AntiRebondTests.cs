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
    public void Un_doigt_qui_glisse_un_peu_a_un_double_aux_deux_endroits([Values(100, 130)] int x)
    {
        filtre.Poser(10, 100, 100, 20);
        filtre.Lever(10.2f, 115, 100);
        Assert.That(Toucher(10.3f, 10.31f, x), Is.False);
    }

    [Test]
    public void Apres_un_defilement_le_toucher_suivant_compte()
    {
        filtre.Poser(10, 100, 300, 20);
        Assert.That(filtre.Lever(10.2f, 100, 100), Is.True);
        Assert.That(Toucher(10.3f, 10.35f), Is.True);
    }

    [Test]
    public void Appuyer_vite_plusieurs_fois_compte_une_fois_par_appui()
    {
        int compte = 0;
        for (int i = 0; i < 10; i++)
        {
            float t = 10 + i * 0.2f;
            if (Toucher(t, t + 0.08f)) compte++;
            if (Toucher(t + 0.09f, t + 0.1f)) compte++; // le double
        }
        Assert.That(compte, Is.EqualTo(10));
    }

    [Test]
    public void Un_double_qui_arrive_avant_que_le_doigt_se_leve_est_ecarte()
    {
        Assert.That(filtre.Poser(10, 100, 100, 20), Is.True);
        Assert.That(filtre.Poser(10.01f, 100, 100, 20), Is.False);
        Assert.That(filtre.Lever(10.1f, 100, 100), Is.True);
        Assert.That(filtre.Lever(10.11f, 100, 100), Is.False);
    }
}
