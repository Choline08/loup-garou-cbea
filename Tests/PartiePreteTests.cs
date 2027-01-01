using LoupGarou.MJ;
using LoupGarou.Moteur;
using C = LoupGarou.Moteur.CatalogueCartes;

namespace LoupGarou.Tests;

public class PartiePreteTests
{
    static PreparationPartie Avec(int joueurs)
    {
        var p = new PreparationPartie();
        for (int i = 0; i < joueurs; i++) p.AjouterJoueur("J" + i);
        return p;
    }

    [Test]
    public void Chaque_partie_prete_se_lance_sans_rien_changer_ni_avertir()
    {
        foreach (var prete in PartiePrete.Toutes)
        {
            var p = Avec(prete.Joueurs);
            prete.Choisir(p);
            Assert.Multiple(() =>
            {
                Assert.That(p.Problemes(), Is.Empty, $"{prete.Nom} à {prete.Joueurs}");
                Assert.That(p.Avertissements(), Is.Empty, $"{prete.Nom} à {prete.Joueurs}");
                Assert.That((p.NombreRaces, p.NombrePouvoirs), Is.EqualTo((prete.Joueurs, prete.Joueurs)), "aucune carte en trop");
                Assert.That(prete.EstChoisie(p), Is.True);
                Assert.That(PartiePrete.Pour(prete.Joueurs).Count(x => x.EstChoisie(p)), Is.EqualTo(1));
            });
            Assert.That(p.Creer(new Random(1)).CartesEcartees, Is.Empty);
        }
    }

    [Test]
    public void Trois_parties_de_5_a_8_joueurs_et_aucune_ailleurs()
    {
        Assert.That(Enumerable.Range(4, 6).Select(n => PartiePrete.Pour(n).Count), Is.EqualTo(new[] { 0, 3, 3, 3, 3, 0 }));
    }

    [Test]
    public void Le_MJ_peut_changer_les_cartes_ensuite()
    {
        var p = Avec(6);
        p.ChangerQuantite(C.Necromancien, 1);
        var prete = PartiePrete.Pour(6)[2];
        prete.Choisir(p);
        Assert.That(p.Quantite(C.Necromancien), Is.EqualTo(0), "les anciennes cartes sont remplacées");
        Assert.That(p.CartesDuVoleur, Is.EquivalentTo(new[] { C.Salvateur, C.IdiotDuVillage }));
        p.ChangerQuantite(C.JugeBegue, -1);
        p.ChangerQuantite(C.Corbeau, +1);
        Assert.That(prete.EstChoisie(p), Is.False);
        Assert.That(p.PeutLancer, Is.True);
    }
}
