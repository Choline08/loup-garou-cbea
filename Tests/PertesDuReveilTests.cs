using LoupGarou.MJ;
using LoupGarou.Moteur;
using LoupGarou.Moteur.Tests;
using C = LoupGarou.Moteur.CatalogueCartes;

namespace LoupGarou.Tests;

public class PertesDuReveilTests
{
    static Partie Nouvelle(Variante variante = Variante.CBEA)
    {
        bool cbea = variante == Variante.CBEA;
        var pouvoirs = new[] { C.Cupidon, C.Sorciere, C.Salvateur, C.Voyante, C.Corbeau, C.Chasseur };
        var p = new Partie(variante, Aide.SansMaire, pouvoirs.Select((c, i) =>
            cbea ? new AttributionJoueur("J" + i, i == 1 ? C.LoupGarou : C.Villageois, c)
                 : new AttributionJoueur("J" + i, i == 1 ? C.LoupGarou : c)));
        var nuit = p.CommencerNuit();
        nuit.CupidonLie(p.Joueurs[2], p.Joueurs[3]);
        return p;
    }

    [Test]
    public void Les_amoureux_sont_selectionnes_et_liberes_ensemble()
    {
        var p = Nouvelle();
        Joueur a = p.Joueurs[2], b = p.Joueurs[3];
        var pertes = new PertesDuReveil(p, new[] { a });
        Assert.That((pertes.Perdues(a), pertes.Perdues(b)), Is.EqualTo((1, 1)));
        Assert.That((pertes.ParAmour(a), pertes.ParAmour(b)), Is.EqualTo((false, true)));
        pertes.Toucher(b);
        Assert.That((pertes.Perdues(a), pertes.Perdues(b)), Is.EqualTo((2, 2)));
        pertes.Toucher(b);
        Assert.That((pertes.Perdues(a), pertes.Perdues(b)), Is.EqualTo((0, 0)));
        pertes.Toucher(b);
        Assert.That((pertes.Perdues(a), pertes.Perdues(b)), Is.EqualTo((1, 1)));
    }

    [Test]
    public void Un_joueur_seul_passe_par_une_carte_deux_cartes_puis_aucune()
    {
        var p = Nouvelle();
        var j = p.Joueurs[0];
        var pertes = new PertesDuReveil(p, new Joueur[0]);
        foreach (int attendu in new[] { 1, 2, 0 })
        {
            pertes.Toucher(j);
            Assert.That(pertes.Perdues(j), Is.EqualTo(attendu));
        }
    }

    [Test]
    public void Une_correction_faite_pendant_la_verification_est_prise_en_compte()
    {
        var p = Nouvelle();
        Joueur a = p.Joueurs[2], b = p.Joueurs[3];
        var pertes = new PertesDuReveil(p, new[] { a });
        p.RetirerCarteManuellement(b); // il ne lui reste qu'une carte : tous deux seront éliminés
        Assert.That((pertes.Perdues(a), pertes.Perdues(b)), Is.EqualTo((2, 1)));
    }

    [Test]
    public void Le_reveil_applique_exactement_les_pertes_affichees([Values] Variante variante)
    {
        for (int graine = 0; graine < 500; graine++)
        {
            var r = new Random(graine);
            var p = Nouvelle(variante);
            foreach (var j in p.Joueurs.Where(j => j.CartesRestantes > 1 && r.Next(3) == 0)) p.RetirerCarteManuellement(j);
            var pertes = new PertesDuReveil(p, new Joueur[0]);
            for (int i = r.Next(6); i > 0; i--) pertes.Toucher(p.Joueurs[r.Next(p.Joueurs.Count)]);
            var attendu = p.Joueurs.Select(j => j.CartesRestantes - pertes.Perdues(j)).ToList();
            p.NuitEnCours.ConfirmerAube(pertes.Attaques);
            Assert.That(p.Joueurs.Select(j => j.CartesRestantes), Is.EqualTo(attendu), $"graine {graine}");
        }
    }
}
