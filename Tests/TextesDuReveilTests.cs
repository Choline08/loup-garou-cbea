global using static LoupGarou.Moteur.Tests.AideTextes;
using System.Linq;
using LoupGarou.MJ;
using LoupGarou.Moteur;
using C = LoupGarou.Moteur.CatalogueCartes;

namespace LoupGarou.Moteur.Tests;

public static class AideTextes
{
    public static string Textes(PiloteMJ p, EtapeReveil e) => string.Join("\n", p.TextesDe(e));
    public static string[] Voix(PiloteMJ p) => p.TextesDe(p.EtapeCourante).Where(l => l.VoixHaute).Select(l => l.Texte).ToArray();
    public static string Silence(PiloteMJ p) => string.Join("\n", p.TextesDe(p.EtapeCourante).Where(l => !l.VoixHaute));
}

/// <summary>Ce que le MJ dit à voix haute et ce qu'il fait en silence (textes validés par Coline).</summary>
public class TextesDuReveilTests
{
    static AttributionJoueur A(string n, params DefinitionCarte[] c) => new(n, c);

    static PiloteMJ Pilote(params AttributionJoueur[] joueurs)
    {
        var p = new PiloteMJ(new Partie(Variante.CBEA, new OptionsPartie(), joueurs));
        p.TerminerDistribution();
        return p;
    }

    static PiloteMJ AvecInfecte(DefinitionCarte autreLoup) => Pilote(
        A("Alice", C.InfectePereDesLoups, C.Corbeau), A("Bruno", autreLoup, C.Voyante), A("Chloé", C.Villageois, C.Salvateur),
        A("David", C.Villageois, C.Gourgandine), A("Emma", C.Villageois, C.Sorciere), A("Farid", C.Villageois, C.Chasseur));

    static Joueur J(PiloteMJ p, string n) => p.Partie.Joueurs.First(j => j.Pseudo == n);

    static void Jusqua(PiloteMJ p, string id)
    {
        while (p.EtapeCourante != null && p.EtapeCourante.Role.Id != id) p.PasserEtape();
        Assert.That(p.EtapeCourante, Is.Not.Null, id);
    }

    static void NuitSuivante(PiloteMJ p)
    {
        while (p.EtapeCourante != null) p.PasserEtape();
        p.CalculerAube();
        p.ConfirmerAube();
        p.PersonneElimine();
        Assert.That(p.PasserALaNuit(), Is.True, p.Erreur);
    }

    [Test]
    public void Aucun_pseudo_n_est_dit_a_voix_haute_et_chaque_role_a_son_texte()
    {
        // Tous les rôles réveillés, deux nuits de suite, avec un mort pour le Nécromancien.
        var pouvoirs = C.Toutes.Where(c => c.Type == TypeCarte.Pouvoir).ToArray();
        var races = C.Toutes.Where(c => c.Type == TypeCarte.Race).Append(C.Soeur).ToList();
        while (races.Count < pouvoirs.Length) races.Add(C.Villageois);
        var p = Pilote(pouvoirs.Select((c, i) => A($"Pseudo{i}", races[i], c)).ToArray());
        var vus = new HashSet<string>();
        for (int nuit = 1; nuit <= 2; nuit++)
        {
            for (; p.EtapeCourante != null; p.PasserEtape())
            {
                var e = p.EtapeCourante;
                vus.Add(e.Role.Id);
                Assert.That(string.Join("\n", Voix(p)), Does.Not.Contain("Pseudo").And.Not.Contain("bloqué"), e.Role.Nom);
                foreach (var j in e.Joueurs) Assert.That(Silence(p), Does.Contain(j.Pseudo), e.Role.Nom);
                Assert.That(Silence(p), Does.Not.Contain("ne gère pas"), e.Role.Nom);
            }
            if (nuit == 2) break;
            var mort = p.Partie.Joueurs.First(j => j.AEncore(IdsCartes.Villageois));
            p.RetirerCarte(mort);
            p.RetirerCarte(mort);
            NuitSuivante(p);
        }
        var attendus = C.Toutes.Where(c => c.OrdrePremiereNuit != null || c.OrdreNuitsSuivantes != null).Select(c => c.Id);
        Assert.That(attendus.Except(vus), Is.Empty);
    }

    [Test]
    public void Un_role_bloque_entend_les_memes_phrases_et_le_MJ_fait_non_de_la_tete()
    {
        string[] Phrases(bool bloque)
        {
            var p = AvecInfecte(C.Villageois);
            Jusqua(p, IdsCartes.Gourgandine);
            p.ValiderEtape(new ChoixEtape { Joueur1 = J(p, bloque ? "Emma" : "Chloé") });
            Jusqua(p, IdsCartes.LoupGarou);
            p.ValiderEtape(new ChoixEtape { Joueur1 = J(p, "Farid") });
            Jusqua(p, IdsCartes.Sorciere);
            Assert.That(Silence(p).Contains("fais non de la tête"), Is.EqualTo(bloque));
            Assert.That(Silence(p).Contains("Farid"), Is.EqualTo(!bloque), "bloquée, elle ne voit pas la victime");
            return Voix(p);
        }
        Assert.That(Phrases(true), Is.EqualTo(Phrases(false)));
    }

    [Test]
    public void L_Infecte_est_appele_chaque_nuit_avec_la_meme_phrase()
    {
        var p = AvecInfecte(C.Villageois);
        Jusqua(p, IdsCartes.LoupGarou);
        p.ValiderEtape(new ChoixEtape { Joueur1 = J(p, "Farid") });
        var phrases = Voix(p);
        Assert.That(PiloteMJ.Saisie(p.EtapeCourante), Is.EqualTo(TypeSaisie.Infection));
        Assert.That(p.ValiderEtape(new ChoixEtape { Infecter = true }), Is.True, p.Erreur);

        NuitSuivante(p);
        Jusqua(p, IdsCartes.LoupGarou);
        p.ValiderEtape(new ChoixEtape { Joueur1 = J(p, "Chloé") });
        Assert.That(p.EtapeCourante.Role, Is.EqualTo(C.InfectePereDesLoups));
        Assert.That(PiloteMJ.Saisie(p.EtapeCourante), Is.EqualTo(TypeSaisie.Aucune));
        Assert.That(Voix(p), Is.EqualTo(phrases));
        Assert.That(Silence(p), Does.Contain("infection déjà utilisée : fais non de la tête"));
    }

    [Test]
    public void L_Infecte_est_appele_meme_si_la_victime_est_un_loup_ou_s_il_n_y_en_a_pas()
    {
        foreach (var victime in new[] { "Alice", null })
        {
            var p = AvecInfecte(C.Villageois);
            Jusqua(p, IdsCartes.LoupGarou);
            if (victime == null) p.PasserEtape();
            else p.ValiderEtape(new ChoixEtape { Joueur1 = J(p, victime) });
            Assert.That(p.EtapeCourante.Role, Is.EqualTo(C.InfectePereDesLoups));
            Assert.That(Silence(p), Does.Contain(victime == null ? "n'ont désigné personne" : "déjà un loup"));
        }
    }

    [Test]
    public void Les_loups_se_rendorment_une_seule_fois_apres_le_dernier_d_entre_eux()
    {
        foreach (var autre in new[] { C.LoupGarou, C.GrandMechantLoup })
        {
            var p = AvecInfecte(autre);
            Jusqua(p, IdsCartes.LoupGarou);
            var dites = Voix(p).ToList();
            p.ValiderEtape(new ChoixEtape { Joueur1 = J(p, "Farid") });
            dites.AddRange(Voix(p));
            p.PasserEtape();
            if (autre == C.GrandMechantLoup) dites.AddRange(Voix(p));
            Assert.That(dites.Count(l => l.Contains("rendormez-vous", System.StringComparison.OrdinalIgnoreCase)), Is.EqualTo(1), autre.Nom);
        }
    }

    [Test]
    public void Le_Chasseur_sans_personne_a_viser_ne_bloque_pas_la_fin()
    {
        var p = Pilote(A("Alice", C.LoupGarou, C.Cupidon), A("Bruno", C.Villageois, C.Chasseur), A("Chloé", C.Villageois, C.Voyante),
            A("David", C.Villageois, C.Corbeau), A("Emma", C.Villageois, C.Salvateur));
        p.ValiderEtape(new ChoixEtape { Joueur1 = J(p, "Alice"), Joueur2 = J(p, "Bruno") });
        while (p.EtapeCourante != null) p.PasserEtape();
        p.CalculerAube();
        p.ConfirmerAube();
        foreach (var n in new[] { "Chloé", "David", "Emma" }) { p.RetirerCarte(J(p, n)); p.RetirerCarte(J(p, n)); }
        p.ContinuerMalgreLaVictoire();
        p.RetirerCarte(J(p, "Alice"));
        if (p.Phase == Phase.Fin) p.ContinuerMalgreLaVictoire();
        Assert.That(J(p, "Bruno").CartesRestantes, Is.EqualTo(2), "il a encore son Chasseur");
        Assert.That(p.EliminerParVote(J(p, "Alice")), Is.True, p.Erreur);
        Assert.That(p.JoueursEnJeu, Is.Empty);
        Assert.That(p.Phase, Is.EqualTo(Phase.Fin));
    }
}
