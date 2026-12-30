using LoupGarou.MJ;
using LoupGarou.Salon;
using C = LoupGarou.Moteur.CatalogueCartes;

namespace LoupGarou.Moteur.Tests;

/// <summary>Le Renard lit la réponse sur son téléphone, la nuit, jusqu'à ce que le MJ touche « Suivant ».</summary>
public class RenardSurTelephoneTests
{
    PiloteMJ p = null!;

    /// <summary>Seul loup : Bruno, entre Alice et Chloé.</summary>
    void Partie(DefinitionCarte pouvoirDAlice, DefinitionCarte pouvoirDeBruno)
    {
        p = new PiloteMJ(new Partie(Variante.CBEA, new OptionsPartie(), new[]
        {
            new AttributionJoueur("Alice", C.Villageois, pouvoirDAlice), new AttributionJoueur("Bruno", C.LoupGarou, pouvoirDeBruno),
            new AttributionJoueur("Chloé", C.Villageois, C.Corbeau), new AttributionJoueur("David", C.Villageois, C.Cupidon),
            new AttributionJoueur("Emma", C.Villageois, C.Gourgandine), new AttributionJoueur("Farid", C.Villageois, C.Voyante),
        }));
        p.TerminerDistribution();
    }

    void JusquAuRenard()
    {
        while (p.EtapeCourante.Role != C.Renard) p.PasserEtape();
    }

    void Flairer(int cible) =>
        Assert.That(p.ValiderEtape(new ChoixEtape { Joueur1 = p.Partie.Joueurs[cible] }), Is.True, p.Erreur);

    EtatJoueur Vue(Joueur j) => (EtatJoueur)Messages.Lire(Messages.Ecrire(EtatJoueur.Pour(p, j.Pseudo)));

    /// <summary>Personne, sauf peut-être Alice, ne reçoit autre chose que « c'est la nuit ».</summary>
    void LesAutresDorment(int aPartirDe = 1)
    {
        var nuit = Messages.Ecrire(new EtatJoueur(MomentPartie.Nuit));
        foreach (var j in p.Partie.Joueurs.Skip(aPartirDe))
            Assert.That(Messages.Ecrire(EtatJoueur.Pour(p, j.Pseudo)), Is.EqualTo(nuit), j.Pseudo);
    }

    [TestCase(2, "Tu as flairé un loup", "Il y a au moins un loup parmi Chloé et ses deux voisins.")]
    [TestCase(4, "Tu perds ton flair", "Il n'y a aucun loup parmi Emma et ses deux voisins.")]
    public void Le_Renard_seul_lit_la_reponse_jusqu_a_Suivant(int cible, string titre, string texte)
    {
        Partie(C.Renard, C.Sorciere);
        JusquAuRenard();
        LesAutresDorment(0);
        Flairer(cible);
        var reponse = Vue(p.Partie.Joueurs[0]).Reponse;
        Assert.That((reponse.Titre, reponse.Texte), Is.EqualTo((titre, texte)));
        LesAutresDorment();
        p.Continuer();
        LesAutresDorment(0);
    }

    [Test]
    public void Annuler_retire_la_reponse_et_la_correction_donne_la_bonne()
    {
        Partie(C.Renard, C.Sorciere);
        JusquAuRenard();
        Flairer(4);
        p.Annuler();
        LesAutresDorment(0);
        Flairer(2);
        Assert.That(Vue(p.Partie.Joueurs[0]).Reponse.Titre, Is.EqualTo("Tu as flairé un loup"));
        Assert.That(p.Partie.FlairPerdu, Is.False);
    }

    [Test]
    public void Le_flair_perdu_ou_un_tour_passe_n_affiche_rien()
    {
        Partie(C.Renard, C.Sorciere);
        JusquAuRenard();
        Flairer(4);
        p.Continuer();
        for (int nuit = 0; nuit < 2; nuit++)
        {
            while (p.EtapeCourante != null) { p.PasserEtape(); LesAutresDorment(0); }
            Assert.That(p.CalculerAube() && p.ConfirmerAube(), Is.True, p.Erreur);
            Assert.That(Vue(p.Partie.Joueurs[0]).Reponse, Is.Null);
            p.PersonneElimine();
            p.PasserALaNuit();
        }
    }

    [Test]
    public void La_reponse_a_la_Voyante_ne_s_affiche_pas_chez_le_Renard()
    {
        Partie(C.Renard, C.Sorciere);
        while (p.EtapeCourante.Role != C.Voyante) p.PasserEtape();
        Flairer(1);
        Assert.That(p.InfoAMontrer, Is.Not.Null);
        LesAutresDorment(0);
    }

    [Test]
    public void Le_Fossoyeur_qui_a_deterre_le_Renard_lit_aussi_la_reponse()
    {
        Partie(C.Fossoyeur, C.Renard);
        while (p.EtapeCourante != null) p.PasserEtape();
        Assert.That(p.CalculerAube() && p.ConfirmerAube(), Is.True, p.Erreur);
        p.EliminerParVote(p.Partie.Joueurs[1]);
        p.PasserALaNuit();
        Assert.That(p.ValiderEtape(new ChoixEtape { Carte = C.Renard }), Is.True, p.Erreur);
        JusquAuRenard();
        Flairer(2);
        Assert.That(Vue(p.Partie.Joueurs[0]).Reponse.Titre, Is.EqualTo("Tu as flairé un loup"));
        LesAutresDorment();
    }
}
