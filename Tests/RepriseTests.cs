using System.Reflection;
using LoupGarou.MJ;
using LoupGarou.Moteur;
using LoupGarou.Moteur.Tests;
using LoupGarou.Salon;
using C = LoupGarou.Moteur.CatalogueCartes;

namespace LoupGarou.Tests;

/// <summary>Le MJ perd la connexion et revient : rien ne doit manquer.</summary>
public class RepriseTests
{
    static readonly DateTime Midi = new(2027, 1, 1, 12, 0, 0);

    static Sauvegarde Relire(SalleAttente salle, PiloteMJ? pilote, string code = "K7QX2B") =>
        Sauvegarde.Lire(Sauvegarde.Ecrire(code, "4821", salle, pilote, Midi), Midi.AddMinutes(5));

    static SalleAttente SallePour(Partie partie)
    {
        var salle = new SalleAttente(new PreparationPartie { Variante = partie.Variante });
        ulong connexion = 1;
        foreach (var j in partie.Joueurs) salle.Entrer(connexion++, "jeton-" + j.Pseudo, j.Pseudo);
        salle.LancerPartie();
        return salle;
    }

    [Test]
    public void Une_partie_au_hasard_reprise_est_identique_jusqu_a_l_annulation([Range(0, 59)] int graine)
    {
        var p = AnnulerTests.PartieAuHasard(graine, out var r);
        var salle = SallePour(p.Partie);
        for (int coup = 0; coup < 90; coup++)
        {
            AnnulerTests.Agir(p, r);
            if (r.Next(10) == 0) p.Annuler();
            if (coup % 15 != 14) continue;
            var s = Relire(salle, p);
            Assert.That(AnnulerTests.Photo(s.Pilote, tout: true), Is.EqualTo(AnnulerTests.Photo(p, tout: true)), $"coup {coup}");
            // On continue sur la partie reprise : elle doit elle-même pouvoir être reprise.
            p = s.Pilote;
            salle = s.Salle;
        }
        while (p.DerniereAction != null)
        {
            var s = Relire(salle, p);
            Assert.That(s.Pilote.DerniereAction, Is.EqualTo(p.DerniereAction));
            for (int i = 0; i < 20 && p.DerniereAction != null; i++) p.Annuler();
        }
    }

    [Test]
    public void Toute_methode_du_pilote_qui_change_la_partie_est_enregistree()
    {
        // Ajouter ici une méthode publique sans geste est un choix : elle ne doit rien changer à la partie.
        var sansGeste = new[] { "EffacerErreur", "Continuer", "Candidats", "TextesDe", "BulletinsRecus", "Saisie", "TexteVictoire" };
        var gestes = Enum.GetNames<TypeGeste>();
        var autresNoms = new Dictionary<string, string>
        {
            ["FaireChoisirSurTelephone"] = "FaireChoisir", ["RecevoirChoixDeCarte"] = "ChoixDeCarte",
            ["JugeBegueDemandeUnSecondVote"] = "SecondVote",
        };
        var methodes = typeof(PiloteMJ).GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName).Select(m => m.Name).Distinct();
        Assert.That(methodes.Where(m => !sansGeste.Contains(m) && !gestes.Contains(autresNoms.GetValueOrDefault(m, m))), Is.Empty);
    }

    [Test]
    public void L_annonce_du_vote_et_le_choix_du_Voleur_sont_repris()
    {
        var partie = new Partie(Variante.CBEA, new OptionsPartie(), new[]
        {
            new AttributionJoueur("Alice", C.LoupGarou, C.Voleur), new AttributionJoueur("Bruno", C.Villageois, C.Voyante),
            new AttributionJoueur("Chloé", C.Villageois, C.Chasseur), new AttributionJoueur("David", C.Villageois, C.Corbeau),
        }, new[] { C.Cupidon, C.Sorciere });
        var p = new PiloteMJ(partie);
        p.TerminerDistribution();
        p.FaireChoisirSurTelephone();
        p.RecevoirChoixDeCarte(partie.Joueurs[0], C.Sorciere);
        p = Relire(SallePour(partie), p).Pilote;
        Assert.That(p.ChoixRecu.Carte, Is.EqualTo(C.Sorciere));
        Assert.That(p.ValiderChoixRecu(), Is.True);
        p = Relire(SallePour(partie), p).Pilote;
        Assert.That(p.Partie.Joueurs[0].Pouvoir.Definition, Is.EqualTo(C.Sorciere));
        while (p.EtapeCourante != null) p.PasserEtape();
        p.CalculerAube();
        p.ConfirmerAube();
        p.VoteAnnonce = true;
        Assert.That(Relire(SallePour(partie), p).Pilote.VoteAnnonce, Is.True);
    }

    [Test]
    public void Les_joueurs_retrouvent_leur_place_avec_leur_telephone()
    {
        var a = new Aide();
        var s = Relire(SallePour(a.Partie), new PiloteMJ(a.Partie));
        Assert.That(s.Salle.PartieLancee, Is.True);
        Assert.That(s.Salle.Joueurs.Any(j => j.EstConnecte), Is.False);
        Assert.That(s.Salle.Entrer(40, "jeton-Emma", "Emma").Joueur.Pseudo, Is.EqualTo("Emma"));
        Assert.That(s.Salle.Entrer(41, "autre", "Farid").Accepte, Is.False, "un autre téléphone ne prend pas sa place");
    }

    [Test]
    public void Avant_la_distribution_les_reglages_sont_repris()
    {
        var p = new PreparationPartie { Variante = Variante.CBEA };
        p.Options.ModeVote = ModeVote.DansApplication;
        p.Options.VoixVisibles = true;
        var salle = new SalleAttente(p);
        salle.Entrer(1, "a", "Alice");
        p.AjouterJoueur("Bruno");
        p.DeplacerJoueur(0, 1);
        p.ChangerQuantite(C.LoupGarou, 2);
        p.ChangerQuantite(C.Voleur, 1);
        p.ChangerQuantite(C.Voyante, 1);
        p.MettreDeCote(C.Voyante);
        p.MettreDeCote(C.Sorciere);

        var s = Relire(salle, null, "");
        var q = s.Salle.Preparation;
        Assert.That(s.Pilote, Is.Null);
        Assert.That(q.Variante, Is.EqualTo(Variante.CBEA));
        Assert.That(q.Pseudos, Is.EqualTo(new[] { "Bruno", "Alice" }));
        Assert.That(q.EcrireCartes(), Is.EqualTo(p.EcrireCartes()));
        Assert.That(q.Options.ModeVote, Is.EqualTo(ModeVote.DansApplication));
        Assert.That(q.Options.VoixVisibles, Is.True);
        q.RendreDuVoleur(C.Voyante);
        q.RendreDuVoleur(C.Sorciere);
        Assert.That((q.Quantite(C.Voyante), q.Quantite(C.Sorciere)), Is.EqualTo((1, 0)), "la Voyante revient aux cartes principales");
    }

    [Test]
    public void Le_code_de_la_salle_ne_suffit_pas()
    {
        var a = new Aide();
        var s = Relire(SallePour(a.Partie), new PiloteMJ(a.Partie));
        Assert.That(s.Refus("k7q x2b", "4821"), Is.Null);
        Assert.That(s.Refus("K7QX2B", ""), Does.Contain("code secret"));
        Assert.That(s.Refus("K7QX2B", "1234"), Does.Contain("code secret"));
        Assert.That(s.Refus("AAAAAA", "4821"), Does.Contain("code de la salle").Or.Contain("salle gardée"));
    }

    [Test]
    public void Le_code_secret_ne_part_jamais_vers_les_joueurs()
    {
        var a = new Aide();
        var p = new PiloteMJ(a.Partie);
        var salle = SallePour(a.Partie);
        foreach (var j in salle.Joueurs)
        {
            var octets = Messages.Ecrire(salle.EtatPour(j)).Concat(Messages.Ecrire(EtatJoueur.Pour(p, j.Pseudo))).ToArray();
            Assert.That(System.Text.Encoding.UTF8.GetString(octets), Does.Not.Contain("4821"));
        }
    }

    [Test]
    public void Une_sauvegarde_abimee_ou_trop_vieille_est_ignoree()
    {
        var a = new Aide();
        var texte = Sauvegarde.Ecrire("K7QX2B", "4821", SallePour(a.Partie), new PiloteMJ(a.Partie), Midi);
        Assert.That(Sauvegarde.Lire(texte, Midi.AddHours(23)), Is.Not.Null);
        Assert.That(Sauvegarde.Lire(texte, Midi.AddHours(25)), Is.Null);
        Assert.That(Sauvegarde.Lire(texte[..(texte.Length / 2)], Midi), Is.Null);
        Assert.That(Sauvegarde.Lire("n'importe quoi", Midi), Is.Null);
        Assert.That(Sauvegarde.Lire("", Midi), Is.Null);
    }

    [Test]
    public void Le_code_secret_a_quatre_chiffres()
    {
        var r = new Random(1);
        for (int i = 0; i < 200; i++) Assert.That(Sauvegarde.NouveauCodeSecret(r), Does.Match("^[1-9][0-9]{3}$"));
    }
}
