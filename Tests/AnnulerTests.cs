using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using LoupGarou.MJ;
using LoupGarou.Salon;
using C = LoupGarou.Moteur.CatalogueCartes;

namespace LoupGarou.Moteur.Tests;

/// <summary>Le bouton « Annuler » : chaque action du MJ se défait entièrement, une par une.</summary>
public class AnnulerTests
{
    /// <summary>
    /// Décrit tous les champs de la partie et du pilote, même privés. Un champ ajouté plus tard et oublié
    /// dans Memoriser fait échouer la comparaison.
    /// </summary>
    internal static string Photo(PiloteMJ pilote, bool tout = false)
    {
        // Ce qui ne revient volontairement pas en arrière (voir PiloteMJ.Memoriser).
        var exclus = new HashSet<string> { "faites", "hasard", "Erreur", "NumeroScrutin", "NumeroAnnonce", "bulletinsRecus", "Enregistrement" };
        // Une partie reprise, elle, retrouve tout (le hasard et l'historique sont vérifiés en la continuant).
        if (tout) exclus = new HashSet<string> { "faites", "hasard", "Erreur" };
        var texte = new StringBuilder();
        var vus = new Dictionary<object, int>(ReferenceEqualityComparer.Instance);
        void Voir(object? o)
        {
            if (o == null) { texte.Append("null;"); return; }
            var type = o.GetType();
            if (type.IsPrimitive || type.IsEnum || o is string) { texte.Append(o).Append(';'); return; }
            if (o is DefinitionCarte d) { texte.Append(d.Id).Append(';'); return; }
            if (vus.TryGetValue(o, out int n)) { texte.Append('#').Append(n).Append(';'); return; }
            vus[o] = vus.Count;
            if (o is IDictionary dico)
            {
                foreach (DictionaryEntry e in dico) { Voir(e.Key); Voir(e.Value); }
                texte.Append('|');
                return;
            }
            if (o is IEnumerable suite)
            {
                foreach (var e in suite) Voir(e);
                texte.Append('|');
                return;
            }
            foreach (var c in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).OrderBy(c => c.Name))
            {
                var nom = c.Name.StartsWith('<') ? c.Name[1..c.Name.IndexOf('>')] : c.Name;
                if (exclus.Contains(nom) && type == typeof(PiloteMJ)) continue;
                texte.Append(nom).Append('=');
                Voir(c.GetValue(o));
            }
        }
        Voir(pilote);
        return texte.ToString();
    }

    static T Un<T>(Random r, IReadOnlyList<T> liste) => liste[r.Next(liste.Count)];

    /// <summary>Une action au hasard parmi celles que l'écran du MJ propose.</summary>
    internal static void Agir(PiloteMJ p, Random r)
    {
        var enJeu = p.JoueursEnJeu;
        if (r.Next(12) == 0)
        {
            var j = Un(r, p.Partie.Joueurs);
            if (r.Next(2) == 0) p.RetirerCarte(j); else p.RendreCarte(j);
            return;
        }
        switch (p.Phase)
        {
            case Phase.Nuit when !p.DistributionTerminee: p.TerminerDistribution(); break;
            case Phase.Nuit when p.InfoAMontrer != null: p.Continuer(); break;
            case Phase.Nuit when p.EtapeCourante == null: p.CalculerAube(); break;
            case Phase.Nuit when r.Next(6) == 0: p.PasserEtape(); break;
            case Phase.Nuit:
                p.ValiderEtape(new ChoixEtape
                {
                    Joueur1 = Un(r, p.Candidats(p.EtapeCourante).DefaultIfEmpty(enJeu[0]).ToList()), Joueur2 = Un(r, enJeu), Sauver = r.Next(2) == 0,
                    DevenirLoup = r.Next(2) == 0, Infecter = r.Next(2) == 0,
                    Carte = p.SaisieCourante == TypeSaisie.CartePerdue ? Un(r, p.Partie.PouvoirsADeterrer)
                        : p.CartesPourLeVoleur.Count == 0 ? null : Un(r, p.CartesPourLeVoleur),
                });
                break;
            case Phase.Aube: p.ConfirmerAube(); break;
            case Phase.Fin: if (r.Next(2) == 0) p.RevelerLaFin(); else p.ContinuerMalgreLaVictoire(); break;
            default:
                if (r.Next(5) == 0) p.JugeBegueDemandeUnSecondVote();
                else if (p.EtapeDuJour == EtapeJour.Decision) { if (enJeu.Count > 0) p.SaisirDecision(Un(r, enJeu)); }
                else if (p.EtapeDuJour == EtapeJour.FinDeJour) p.PasserALaNuit();
                else if (p.Urne == null) p.OuvrirUrne();
                else
                {
                    foreach (var v in p.Urne.Votants)
                        p.RecevoirBulletin(v, p.NumeroScrutin, Un(r, p.Urne.Candidats));
                    p.CloreUrne();
                    if (p.EtapeDuJour == EtapeJour.ElectionMaire) p.ValiderElection();
                    else p.ValiderVote(p.VoteEnCours.EnTete().FirstOrDefault());
                }
                break;
        }
    }

    internal static PiloteMJ PartieAuHasard(int graine, out Random r)
    {
        r = new Random(graine);
        var races = new[] { C.LoupGarou, C.LoupGarou, C.Villageois, C.Villageois, C.Soeur, C.Soeur, C.Ange, C.EnfantSauvage };
        if (graine % 2 == 1) races = new[] { C.InfectePereDesLoups, C.ChienLoup, C.VillageoisVillageois, C.Villageois, C.Soeur, C.Soeur, C.Ange, C.EnfantSauvage };
        if (graine % 4 == 2) races = new[] { C.LoupGarou, C.LoupGarou, C.LoupBlanc, C.Ancien, C.InfectePereDesLoups, C.Villageois, C.Villageois, C.EnfantSauvage };
        if (graine % 4 == 0) races = new[] { C.GrandMechantLoup, C.LoupGarou, C.Ancien, C.Villageois, C.Soeur, C.Soeur, C.Ange, C.EnfantSauvage };
        var pouvoirs = C.Toutes.Where(c => c.Type == TypeCarte.Pouvoir).ToList();
        var partie = Distribution.CreerPartieCBEA(races.Select((_, i) => "J" + i).ToList(), races, pouvoirs, new OptionsPartie
        {
            ModeVote = ModeVote.DansApplication,
            ModeEgalite = graine % 3 == 0 ? ModeEgalite.PersonneElimine : ModeEgalite.MaireTranche,
        }, r);
        return new PiloteMJ(partie, graine);
    }

    [Test]
    public void Chaque_action_s_annule_entierement_dans_des_parties_au_hasard()
    {
        var libelles = new HashSet<string>();
        for (int graine = 0; graine < 150; graine++)
        {
            var p = PartieAuHasard(graine, out var r);
            for (int coup = 0; coup < 90; coup++)
            {
                // Pendant un vote, les bulletins des téléphones arrivent en dehors des actions du MJ.
                if (p.UrneOuverte)
                {
                    foreach (var v in p.Urne.Votants) p.RecevoirBulletin(v, p.NumeroScrutin, Un(r, p.Urne.Candidats));
                    p.CloreUrne();
                }
                var avant = Photo(p);
                int faites = Compter(p);
                Agir(p, r);
                if (Compter(p) == faites + 1)
                {
                    libelles.Add(p.DerniereAction.Split(' ')[0]);
                    Assert.That(p.Annuler(), Is.True);
                    Assert.That(Photo(p), Is.EqualTo(avant), $"graine {graine}, coup {coup}");
                    Agir(p, r);
                }
            }
        }
        // Le hasard a bien essayé les actions importantes.
        Assert.That(libelles, Is.SupersetOf(new[] { "Cupidon", "Voleur", "Loup-garou", "Sorcière", "réveil", "ouverture", "résultat", "tir", "carte", "fin", "second", "Chien-loup", "Infecte" }));
    }

    static int Compter(PiloteMJ p) =>
        ((ICollection)typeof(PiloteMJ).GetField("faites", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(p)!).Count;

    [Test]
    public void On_remonte_jusqu_au_debut_de_la_partie()
    {
        var a = new Aide();
        var p = new PiloteMJ(a.Partie);
        var debut = Photo(p);
        p.TerminerDistribution();
        while (p.EtapeCourante != null) p.PasserEtape();
        p.CalculerAube();
        p.ConfirmerAube(new[] { a.Emma });
        p.SaisirDecision(a.Alice);
        p.ElireMaire(a.Chloe);
        p.EliminerParVote(a.Farid);
        p.PasserALaNuit();
        while (p.DerniereAction != null) Assert.That(p.Annuler(), Is.True);
        Assert.That(Photo(p), Is.EqualTo(debut));
        Assert.That(p.Annuler(), Is.False);
    }

    [Test]
    public void Au_moment_de_verifier_le_reveil_annuler_rouvre_le_dernier_role()
    {
        var a = new Aide();
        var p = new PiloteMJ(a.Partie);
        p.TerminerDistribution();
        while (p.EtapeCourante.Role.Id != IdsCartes.LoupGarou) p.PasserEtape();
        p.ValiderEtape(new ChoixEtape { Joueur1 = a.Chloe });
        while (p.EtapeCourante != null) p.PasserEtape();
        p.CalculerAube();
        p.Annuler();
        Assert.That(p.Phase, Is.EqualTo(Phase.Nuit));
        Assert.That(p.EtapeCourante.Role.Id, Is.EqualTo(IdsCartes.MontreurOurs));
        while (p.EtapeCourante.Role.Id != IdsCartes.LoupGarou) p.Annuler();
        Assert.That(p.Nuit.VictimeLoups, Is.Null);
    }

    [Test]
    public void Le_choix_de_la_Voyante_s_annule_en_une_fois()
    {
        var a = new Aide();
        var p = new PiloteMJ(a.Partie);
        p.TerminerDistribution();
        while (p.EtapeCourante.Role.Id != IdsCartes.Voyante) p.PasserEtape();
        p.ValiderEtape(new ChoixEtape { Joueur1 = a.Alice });
        p.Continuer();
        Assert.That(p.DerniereAction, Is.EqualTo("Voyante : Alice"));
        p.Annuler();
        Assert.That(p.EtapeCourante.Role.Id, Is.EqualTo(IdsCartes.Voyante));
        Assert.That(a.Partie.Visions, Is.Empty);
    }

    [Test]
    public void Un_vote_valide_par_erreur_se_rouvre_avec_ses_bulletins()
    {
        var a = new Aide(new OptionsPartie { ModeVote = ModeVote.DansApplication, ModeEgalite = ModeEgalite.PersonneElimine });
        var p = new PiloteMJ(a.Partie);
        p.TerminerDistribution();
        p.CalculerAube();
        p.ConfirmerAube();
        p.OuvrirUrne();
        p.SaisirBulletin(a.Alice, a.Chloe);
        p.CloreUrne();
        p.ValiderVote();
        Assert.That(a.Chloe.CartesRestantes, Is.EqualTo(1));
        p.Annuler();
        Assert.That(a.Chloe.CartesRestantes, Is.EqualTo(2));
        Assert.That(p.OuvrirUrne(), Is.True);
        Assert.That(p.SaisirBulletin(a.Alice, a.David), Is.True);
        p.ValiderVote();
        Assert.That(a.David.CartesRestantes, Is.EqualTo(1));
    }

    [Test]
    public void Une_correction_annulee_pendant_le_vote_garde_les_bulletins_arrives_entre_temps()
    {
        var a = new Aide(new OptionsPartie { ModeVote = ModeVote.DansApplication, ModeEgalite = ModeEgalite.PersonneElimine });
        var p = new PiloteMJ(a.Partie);
        p.TerminerDistribution();
        p.CalculerAube();
        p.ConfirmerAube();
        p.OuvrirUrne();
        p.RetirerCarte(a.Bruno);
        Assert.That(p.RecevoirBulletin(a.Alice, p.NumeroScrutin, a.Chloe), Is.True);
        p.Annuler();
        Assert.That(a.Bruno.CartesRestantes, Is.EqualTo(2));
        Assert.That(p.Urne.AVote(a.Alice), Is.True);
    }

    [Test]
    public void Une_action_refusee_ne_change_rien_et_ne_s_ajoute_pas()
    {
        var a = new Aide();
        var p = new PiloteMJ(a.Partie);
        p.TerminerDistribution();
        while (p.EtapeCourante.Role.Id != IdsCartes.Sorciere) p.PasserEtape();
        var avant = Photo(p);
        // La potion de vie sans victime est refusée : la potion de mort ne doit pas partir non plus.
        Assert.That(p.ValiderEtape(new ChoixEtape { Sauver = true, Joueur1 = a.Chloe }), Is.False);
        Assert.That(p.Erreur, Is.Not.Null);
        Assert.That(Photo(p), Is.EqualTo(avant));
    }
}

/// <summary>Les choix de Coline du 28 décembre 2026, après le regard critique sur la version précédente.</summary>
public class ChoixDu28DecembreTests
{
    static void Matin(PiloteMJ p, params Joueur[] pertes)
    {
        p.TerminerDistribution();
        while (p.EtapeCourante != null) p.PasserEtape();
        p.CalculerAube();
        p.ConfirmerAube(pertes);
    }

    [Test]
    public void L_Ange_qui_a_l_Idiot_gagne_s_il_est_vote_au_premier_vote()
    {
        var a = new Aide();
        var p = new PiloteMJ(a.Partie);
        Matin(p);
        p.ElireMaire(a.Chloe);
        p.EliminerParVote(a.Gaelle);
        Assert.That(a.Gaelle.CartesRestantes, Is.EqualTo(2));
        Assert.That(p.Phase, Is.EqualTo(Phase.Fin));
        Assert.That(p.Vainqueur, Is.EqualTo(Victoire.Ange));
    }

    [Test]
    public void L_Ange_qui_a_l_Idiot_ne_gagne_plus_au_second_vote()
    {
        var a = new Aide();
        a.AllerAuPremierVote(a.Chloe);
        a.Partie.EliminerParVote(a.David);
        a.Partie.EliminerParVote(a.Gaelle);
        Assert.That(a.Partie.AngeAGagne, Is.False);
        Assert.That(a.Partie.CampActuel(a.Gaelle), Is.EqualTo(Camp.Village));
    }

    [Test]
    public void Sans_departage_il_n_y_a_ni_election_ni_maire()
    {
        var a = new Aide(new OptionsPartie { ModeEgalite = ModeEgalite.PersonneElimine });
        var p = new PiloteMJ(a.Partie);
        Matin(p);
        Assert.That(p.EtapeDuJour, Is.EqualTo(EtapeJour.Vote));
        Assert.That(p.ElireMaire(a.Chloe), Is.False);
        Assert.Throws<RegleException>(() => a.Partie.CommencerElectionMaire());
        Assert.That(p.EliminerParVote(a.David), Is.True);
        Assert.That(p.EtapeDuJour, Is.EqualTo(EtapeJour.FinDeJour));
    }

    [Test]
    public void Le_matin_les_faits_de_la_nuit_restent_chez_le_MJ_et_l_annonce_ne_justifie_rien()
    {
        var a = new Aide();
        var p = new PiloteMJ(a.Partie);
        p.TerminerDistribution();
        while (p.EtapeCourante != null)
        {
            var role = p.EtapeCourante.Role.Id;
            if (role == IdsCartes.LoupGarou) p.ValiderEtape(new ChoixEtape { Joueur1 = a.Chloe });
            else if (role == IdsCartes.Corbeau) p.ValiderEtape(new ChoixEtape { Joueur1 = a.David });
            else p.PasserEtape();
        }
        p.CalculerAube();
        p.ConfirmerAube();
        Assert.That(p.FaitsDeLaNuit.Select(f => f.Role), Is.EqualTo(new[] { C.LoupGarou, C.Corbeau, C.MontreurOurs }));
        var annonce = p.AnnoncesDuJour.Single();
        Assert.That(annonce.Lignes[0], Is.EqualTo("Chloé perd sa carte Salvateur."));
        Assert.That(string.Join(" ", annonce.Lignes), Does.Not.Contain("attaque").And.Not.Contain("loups"));
        Assert.That(annonce.PourLeMJ, Is.EqualTo(new[] { "Chloé perd Salvateur : attaque de la nuit." }));

        // La nuit suivante repart de zéro.
        p.ElireMaire(a.David);
        p.EliminerParVote(a.David);
        p.PasserALaNuit();
        Assert.That(p.FaitsDeLaNuit, Is.Empty);
    }

    [Test]
    public void L_Enfant_sauvage_devenu_loup_est_signale_au_MJ_et_la_pastille_s_allume_chez_tous()
    {
        var a = new Aide();
        var p = new PiloteMJ(a.Partie);
        var mains = a.Partie.Joueurs.ToDictionary(j => j, _ => new CartesEnMain());
        void Recevoir()
        {
            foreach (var (j, m) in mains) m.Actualiser((EtatJoueur)Messages.Lire(Messages.Ecrire(EtatJoueur.Pour(p, j.Pseudo))));
        }
        bool[] Pastilles() => mains.Values.Select(m => m.NotesARelire).Distinct().ToArray();
        Recevoir();
        Assert.That(Pastilles(), Is.EqualTo(new[] { false }));

        p.TerminerDistribution();
        p.ValiderEtape(new ChoixEtape { Joueur1 = a.Chloe }); // le mentor de Hugo
        while (p.EtapeCourante != null) p.PasserEtape();
        Recevoir();
        Assert.That(Pastilles(), Is.EqualTo(new[] { false }), "rien pendant la nuit");
        p.CalculerAube();
        p.ConfirmerAube(new[] { a.Chloe });
        Recevoir();
        Assert.That(Pastilles(), Is.EqualTo(new[] { true }));
        foreach (var m in mains.Values) { m.ToucherNotes(); m.ToucherNotes(); }
        Assert.That(Pastilles(), Is.EqualTo(new[] { false }));

        p.ElireMaire(a.David);
        Recevoir();
        Assert.That(Pastilles(), Is.EqualTo(new[] { false }));
        p.EliminerParVote(a.Chloe);
        Recevoir();
        Assert.That(a.Hugo.EstDevenuLoup, Is.True);
        Assert.That(p.AnnoncesDuJour.Last().PourLeMJ.Single(), Does.StartWith("Hugo (Enfant sauvage) devient Loup-Garou."));
        Assert.That(string.Join(" ", p.AnnoncesDuJour.Last().Lignes), Does.Not.Contain("Hugo"));
        Assert.That(Pastilles(), Is.EqualTo(new[] { true }));
    }

    [Test]
    public void La_fin_n_est_montree_aux_joueurs_que_si_le_MJ_le_decide()
    {
        var a = new Aide();
        var p = new PiloteMJ(a.Partie);
        Matin(p);
        p.RevelerLaFin();
        Assert.That(p.FinRevelee, Is.False, "la partie n'est pas finie");
        p.ElireMaire(a.Chloe);
        p.EliminerParVote(a.Gaelle);
        Assert.That(EtatJoueur.Pour(p, "Alice").Fin, Is.Null);

        p.RevelerLaFin();
        foreach (var j in a.Partie.Joueurs)
        {
            var fin = ((EtatJoueur)Messages.Lire(Messages.Ecrire(EtatJoueur.Pour(p, j.Pseudo)))).Fin;
            Assert.That(fin.Vainqueur, Does.StartWith("L'Ange a gagné"));
            Assert.That(fin.Joueurs.Select(r => r.Pseudo), Is.EqualTo(a.Partie.Joueurs.Select(x => x.Pseudo)));
            Assert.That(fin.Joueurs[0].Cartes.Select(c => c.Nom), Is.EqualTo(new[] { "Loup-garou", "Sorcière" }));
        }
        p.Annuler();
        Assert.That(EtatJoueur.Pour(p, "Alice").Fin, Is.Null);
    }

    [Test]
    public void La_fin_a_18_joueurs_tient_dans_un_message()
    {
        var pseudo = new string('é', SalleAttente.LongueurPseudoMax - 2);
        var cartes = C.Toutes.Where(c => c.Type == TypeCarte.Pouvoir).ToList();
        var partie = new Partie(Variante.CBEA, Aide.SansMaire, Enumerable.Range(10, 18)
            .Select(i => new AttributionJoueur(pseudo + i, i < 12 ? C.Ange : C.EnfantSauvage, cartes[i % cartes.Count])));
        var p = new PiloteMJ(partie);
        Matin(p);
        p.EliminerParVote(partie.Joueurs[0]);
        p.RevelerLaFin();
        var octets = Messages.Ecrire(EtatJoueur.Pour(p, partie.Joueurs[3].Pseudo));
        Assert.That(octets.Length, Is.LessThan(Messages.TailleMax));
        Assert.That(((EtatJoueur)Messages.Lire(octets)).Fin.Joueurs, Has.Count.EqualTo(18));
    }
}
