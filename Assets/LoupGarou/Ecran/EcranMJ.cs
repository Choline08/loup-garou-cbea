using System.Collections.Generic;
using System.Linq;
using LoupGarou.MJ;
using LoupGarou.Moteur;
using LoupGarou.Reseau;
using LoupGarou.Salon;
using UnityEngine;

namespace LoupGarou.Ecran
{
    /// <summary>
    /// Écran du MJ. Il marche hors ligne, sur un seul appareil, ou avec une salle ouverte (SalleMJ)
    /// que les joueurs rejoignent avec un code.
    /// Interface en OnGUI : elle ne demande aucun réglage dans l'éditeur. L'habillage est dans Theme,
    /// toute la logique est dans PiloteMJ.
    /// À placer sur un GameObject vide de la scène.
    /// </summary>
    public sealed class EcranMJ : MonoBehaviour
    {
        PreparationPartie preparation = new PreparationPartie();
        SalleMJ salleMJ;
        PiloteMJ pilote;

        string nouveauPseudo = "";
        int onglet;
        Vector2 defilement;
        float zoom = 1f;
        bool confirmerNouvellePartie;
        float finMessageCopie;

        // Saisie de l'étape de nuit en cours
        string idEtapeDuChoix;
        ChoixEtape choix = new ChoixEtape();

        // Aube : joueurs cochés comme perdant une carte
        HashSet<Joueur> pertesAube = new HashSet<Joueur>();

        // Jour
        Joueur selectionJour;

        // Vote dans l'application
        int urneAffichee;
        Joueur votantSaisi;
        bool detailVisible, revoteOuvert;

        // Léger fondu quand l'écran change ; il ne bloque jamais les boutons
        const float DureeFondu = 0.18f;
        object momentAffiche;
        float debutFondu = -1;

        GUIStyle titre, petit, erreur, encadre;

        void Start()
        {
            // Sur téléphone, on agrandit l'interface selon la densité de l'écran.
            zoom = PageWeb.Zoom();

            salleMJ = gameObject.AddComponent<SalleMJ>();
            salleMJ.Salle = new SalleAttente(preparation);
            salleMJ.EtatPour = j => pilote == null ? null : EtatJoueur.Pour(pilote, j.Pseudo);
            salleMJ.SurBulletin = (j, bulletin) => { if (pilote != null) bulletin.Deposer(pilote, j.Pseudo); };
            salleMJ.SurChoixVoleur = (j, vol) => { if (pilote != null) vol.Deposer(pilote, j.Pseudo); };
        }

        void Update()
        {
            PageWeb.Actualiser();
            PageWeb.GarderAllume(salleMJ.Ouverte);
        }

        // ==================================================================
        // Boucle d'affichage

        void OnGUI()
        {
            Theme.Appliquer();
            PreparerStyles();
            GUI.matrix = Matrix4x4.Scale(new Vector3(zoom, zoom, 1f));
            float largeur = Screen.width / zoom, hauteur = Screen.height / zoom;

            // Sur téléphone, glisser le doigt fait défiler la page.
            if (Application.isMobilePlatform && Event.current.type == EventType.MouseDrag)
                defilement.y -= Event.current.delta.y;

            // La carte vue par la Voyante occupe tout l'écran, sans aucune autre information,
            // pour que le MJ puisse tourner son téléphone vers elle.
            if (pilote != null && pilote.Phase == Phase.Nuit && pilote.CarteAMontrer != null)
            {
                DessinerCarteAMontrer(largeur, hauteur);
                DessinerFondu(new Rect(0, 0, largeur, hauteur));
                return;
            }

            DessinCarte.Fond(new Rect(0, 0, largeur, hauteur), Theme.Noir);
            DessinCarte.Fond(new Rect(0, 0, largeur, 4), Theme.Orange);
            GUILayout.BeginArea(new Rect(8, 8, largeur - 16, hauteur - 16));
            DessinerEnTete();
            defilement = GUILayout.BeginScrollView(defilement);
            PageWeb.DebutZone(largeur, hauteur, new Vector2(8, 8), defilement);

            if (pilote == null) DessinerPreparation();
            else if (onglet == 1) DessinerJoueurs();
            else if (onglet == 2) DessinerJournal();
            else if (!pilote.DistributionTerminee) DessinerDistribution();
            else DessinerDeroule();

            GUILayout.EndScrollView();
            PageWeb.FinZone();
            if (Event.current.type == EventType.Repaint) DessinerFondu(GUILayoutUtility.GetLastRect());
            GUILayout.EndArea();
        }

        /// <summary>Le nouveau contenu s'éclaire en un instant quand on change d'onglet ou d'étape.</summary>
        void DessinerFondu(Rect zone)
        {
            if (Event.current.type != EventType.Repaint) return;
            object moment = pilote == null ? (object)"préparation" : (onglet, pilote.DistributionTerminee, pilote.Phase,
                pilote.EtapeCourante?.Role.Id, pilote.CarteAMontrer?.Id, pilote.InfoAMontrer, pilote.EtapeDuJour);
            if (!moment.Equals(momentAffiche))
            {
                momentAffiche = moment;
                debutFondu = Time.realtimeSinceStartup;
            }
            float reste = 1 - (Time.realtimeSinceStartup - debutFondu) / DureeFondu;
            if (reste > 0) DessinCarte.Fond(zone, new Color(Theme.Noir.r, Theme.Noir.g, Theme.Noir.b, 0.75f * reste));
        }

        void PreparerStyles()
        {
            if (titre != null) return;
            titre = new GUIStyle(GUI.skin.label) { font = Theme.PoliceTitre, fontSize = 26 };
            Theme.Couleur(titre, Theme.Ocre);
            petit = new GUIStyle(GUI.skin.label) { fontSize = 16 };
            erreur = new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.MiddleLeft };
            Theme.Couleur(erreur, new Color(1f, 0.6f, 0.45f));
            encadre = new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.MiddleLeft };
        }

        void DessinerEnTete()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(TitreDuMoment(), titre);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("A−", GUILayout.Width(44))) zoom = Mathf.Max(0.6f, zoom - 0.2f);
            if (GUILayout.Button("A+", GUILayout.Width(44))) zoom = Mathf.Min(4f, zoom + 0.2f);
            GUILayout.EndHorizontal();

            if (pilote == null) return;

            onglet = GUILayout.Toolbar(onglet, new[] { "Déroulé", "Joueurs", "Journal" });
            DessinerAlertesReseau();

            if (pilote.Erreur != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(pilote.Erreur, erreur);
                if (GUILayout.Button("OK", GUILayout.Width(50))) pilote.EffacerErreur();
                GUILayout.EndHorizontal();
            }
        }

        string TitreDuMoment()
        {
            if (pilote == null) return "Préparer la partie";
            var p = pilote.Partie;
            switch (pilote.Phase)
            {
                case Phase.Nuit: return $"Nuit {p.NumeroNuit}";
                case Phase.Aube: return $"Réveil après la nuit {p.NumeroNuit}";
                case Phase.Jour: return $"Jour {p.NumeroNuit}";
                default: return "Fin de la partie";
            }
        }

        // ==================================================================
        // Salle en ligne

        /// <summary>Le code à donner aux joueurs, et qui est connecté.</summary>
        void DessinerSalle()
        {
            Section("Salle en ligne");
            if (salleMJ.Erreur != null) GUILayout.Label(salleMJ.Erreur, erreur);
            if (salleMJ.Detail != null) GUILayout.Label(salleMJ.Detail, petit);

            if (salleMJ.EnCours) { GUILayout.Label(salleMJ.Etape); return; }
            if (!salleMJ.Ouverte)
            {
                GUILayout.Label("Facultatif : les joueurs rejoignent la partie depuis leur téléphone.", petit);
                if (GUILayout.Button("Ouvrir la salle", Theme.Principal, GUILayout.Height(44))) salleMJ.Ouvrir();
            }
            else
            {
                GUILayout.Label("Code à donner aux joueurs :");
                GUILayout.Label(salleMJ.Code, new GUIStyle(titre) { fontSize = 40, alignment = TextAnchor.MiddleCenter });
                bool vientDeCopier = Time.realtimeSinceStartup < finMessageCopie;
                // Un navigateur n'ouvre pas son presse-papiers à Unity.
                if (!PageWeb.Active && GUILayout.Button(vientDeCopier ? "Code copié" : "Copier le code", GUILayout.Height(44)))
                {
                    GUIUtility.systemCopyBuffer = salleMJ.Code;
                    finMessageCopie = Time.realtimeSinceStartup + 2f;
                }
                if (salleMJ.RelaisInjoignable)
                    GUILayout.Label("Les joueurs ne peuvent pas entrer : cet appareil n'atteint pas le relais de Unity. " +
                                    "Un pare-feu ou le réseau le bloque peut-être. Essaie un autre réseau, par exemple un partage de connexion.", erreur);
                else GUILayout.Label(salleMJ.RelaisJoint ? "Relais Unity : connecté" : "Relais Unity : connexion…", petit);
            }

            foreach (var j in salleMJ.Salle.Joueurs)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{j.Pseudo} : {(j.EstConnecte ? "connecté" : "déconnecté")}");
                if (!j.EstConnecte && salleMJ.Ouverte)
                {
                    if (j.RepriseAutorisee) GUILayout.Label("peut revenir depuis un autre téléphone", petit);
                    else if (GUILayout.Button("Autoriser un autre téléphone", GUILayout.Width(230))) salleMJ.Salle.AutoriserReprise(j);
                }
                GUILayout.EndHorizontal();
            }

            if (salleMJ.Ouverte && GUILayout.Button("Fermer la salle")) salleMJ.Fermer();
        }

        /// <summary>Pendant la partie : une ligne visible seulement s'il manque quelqu'un.</summary>
        void DessinerAlertesReseau()
        {
            if (salleMJ.Erreur != null) GUILayout.Label(salleMJ.Erreur + " (onglet Joueurs)", erreur);
            if (!salleMJ.Ouverte) return;
            var absents = salleMJ.Salle.Joueurs.Where(j => !j.EstConnecte).Select(j => j.Pseudo).ToList();
            if (absents.Count > 0) GUILayout.Label("Déconnectés : " + string.Join(", ", absents), petit);
        }

        // ==================================================================
        // Préparation

        void DessinerPreparation()
        {
            var p = preparation;

            Section("Variante");
            int v = GUILayout.Toolbar(p.Variante == Variante.CBEA ? 0 : 1, new[] { "CBEA (Race + Pouvoir)", "Classique (une carte)" });
            p.Variante = v == 0 ? Variante.CBEA : Variante.Classique;

            DessinerSalle();

            Section($"Joueurs ({p.Pseudos.Count}), dans l'ordre où ils sont assis");
            for (int i = 0; i < p.Pseudos.Count; i++)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{i + 1}. {p.Pseudos[i]}");
                if (GUILayout.Button("Haut", GUILayout.Width(60))) p.DeplacerJoueur(i, -1);
                if (GUILayout.Button("Bas", GUILayout.Width(60))) p.DeplacerJoueur(i, +1);
                if (GUILayout.Button("Retirer", GUILayout.Width(80))) salleMJ.Retirer(p.Pseudos[i]);
                GUILayout.EndHorizontal();
            }
            GUILayout.BeginHorizontal();
            nouveauPseudo = PageWeb.Champ("Nouveau joueur", nouveauPseudo, 20, GUI.skin.textField);
            bool entree = Event.current.type == EventType.KeyDown &&
                          (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            if (GUILayout.Button("Ajouter", GUILayout.Width(90)) || (entree && nouveauPseudo.Trim().Length > 0))
            {
                p.AjouterJoueur(nouveauPseudo);
                nouveauPseudo = "";
            }
            GUILayout.EndHorizontal();

            if (p.Variante == Variante.CBEA)
            {
                Section($"Cartes Race ({p.NombreRaces} / {p.Pseudos.Count})");
                LignesDeCartes(TypeCarte.Race);
                Section($"Cartes Pouvoir ({p.NombrePouvoirs}, au moins {p.Pseudos.Count} ; celles en trop restent hors jeu)");
                LignesDeCartes(TypeCarte.Pouvoir);
            }
            else
            {
                Section($"Cartes ({p.NombreCartes}, au moins {p.Pseudos.Count} ; celles en trop restent hors jeu)");
                LignesDeCartes(TypeCarte.Race);
                LignesDeCartes(TypeCarte.Pouvoir);
            }

            Section("Options");
            GUILayout.Label("Vote :");
            int mv = GUILayout.Toolbar(p.Options.ModeVote == ModeVote.Physique ? 0 : 1, new[] { "Vote physique", "Vote dans l'application" });
            p.Options.ModeVote = mv == 0 ? ModeVote.Physique : ModeVote.DansApplication;
            if (p.Options.ModeVote == ModeVote.DansApplication)
                GUILayout.Label("Chaque joueur vote en secret sur son téléphone. Vous saisissez le bulletin de ceux qui n'en ont pas.", petit);
            if (p.Options.ModeVote == ModeVote.DansApplication)
            {
                GUILayout.Label("Abstention :");
                p.Options.AbstentionPermise = GUILayout.Toolbar(p.Options.AbstentionPermise ? 0 : 1, new[] { "Permise", "Interdite" }) == 0;
                GUILayout.Label("Nombre de voix, après le vote :");
                p.Options.VoixVisibles = GUILayout.Toolbar(p.Options.VoixVisibles ? 1 : 0, new[] { "Visible par le MJ seul", "Montré aux joueurs" }) == 1;
            }
            GUILayout.Label("En cas d'égalité au vote :");
            int me = GUILayout.Toolbar(p.Options.ModeEgalite == ModeEgalite.PersonneElimine ? 0 : 1, new[] { "Personne n'est éliminé", "Le maire tranche" });
            p.Options.ModeEgalite = me == 0 ? ModeEgalite.PersonneElimine : ModeEgalite.MaireTranche;

            GUILayout.Space(12);
            foreach (var probleme in p.Problemes()) GUILayout.Label("• " + probleme, erreur);
            foreach (var avertissement in p.Avertissements()) GUILayout.Label("Attention : " + avertissement, encadre);

            GUI.enabled = p.PeutLancer;
            if (GUILayout.Button("Distribuer les cartes au hasard et commencer", Theme.Principal, GUILayout.Height(48)))
            {
                pilote = new PiloteMJ(p.Creer(new System.Random()));
                salleMJ.Salle.LancerPartie();
                onglet = 0;
                defilement = Vector2.zero;
            }
            GUI.enabled = true;

            GUILayout.Space(12);
            if (GUILayout.Button("Remplir avec une partie d'essai (8 joueurs)")) RemplirPartieDEssai();
        }

        void LignesDeCartes(TypeCarte type)
        {
            foreach (var carte in preparation.CartesDisponibles.Where(c => c.Type == type))
            {
                GUILayout.BeginHorizontal();
                DessinCarte.Vignette(carte, 44);
                GUILayout.Label($"{carte.Nom}", GUILayout.Width(130));
                if (GUILayout.Button("−", GUILayout.Width(40))) preparation.ChangerQuantite(carte, -1);
                GUILayout.Label(preparation.Quantite(carte).ToString(), GUILayout.Width(30));
                if (GUILayout.Button("+", GUILayout.Width(40))) preparation.ChangerQuantite(carte, +1);
                GUILayout.Label(carte.Texte, petit);
                GUILayout.EndHorizontal();
            }
        }

        /// <summary>Remplit la préparation pour tester vite (pas une composition conseillée).</summary>
        void RemplirPartieDEssai()
        {
            var variante = preparation.Variante;
            preparation = new PreparationPartie { Variante = variante, Options = preparation.Options };
            foreach (var n in new[] { "Alice", "Bruno", "Chloé", "David", "Emma", "Farid", "Gaëlle", "Hugo" })
                preparation.AjouterJoueur(n);
            var c = CatalogueCartes.Toutes.ToDictionary(x => x.Id);
            preparation.ChangerQuantite(c[IdsCartes.LoupGarou], 2);
            if (variante == Variante.CBEA)
            {
                preparation.ChangerQuantite(c[IdsCartes.Villageois], 2);
                preparation.ChangerQuantite(c[IdsCartes.Soeur], 2);
                preparation.ChangerQuantite(c[IdsCartes.Ange], 1);
                preparation.ChangerQuantite(c[IdsCartes.EnfantSauvage], 1);
                foreach (var id in new[] { IdsCartes.Sorciere, IdsCartes.Gourgandine, IdsCartes.Salvateur, IdsCartes.Voyante,
                             IdsCartes.Chasseur, IdsCartes.Corbeau, IdsCartes.IdiotDuVillage, IdsCartes.MontreurOurs,
                             IdsCartes.Cupidon, IdsCartes.JugeBegue })
                    preparation.ChangerQuantite(c[id], 1);
            }
            else
            {
                preparation.ChangerQuantite(c[IdsCartes.Villageois], 2);
                foreach (var id in new[] { IdsCartes.Voyante, IdsCartes.Sorciere, IdsCartes.Chasseur, IdsCartes.Cupidon })
                    preparation.ChangerQuantite(c[id], 1);
            }
            // Les joueurs déjà dans la salle prennent les premières places ; il en reste 8 en tout
            // (ou plus, si la salle en compte davantage).
            salleMJ.Salle.ChangerPreparation(preparation);
            int total = Mathf.Max(8, salleMJ.Salle.Joueurs.Count);
            while (preparation.Pseudos.Count > total) preparation.RetirerJoueur(preparation.Pseudos.Count - 1);
        }

        // ==================================================================
        // Distribution

        void DessinerDistribution()
        {
            Section("Distribution des cartes");
            var avecTelephone = salleMJ.Salle.Joueurs.Where(j => j.EstConnecte).Select(j => j.Pseudo).ToList();
            var sansTelephone = pilote.Partie.Joueurs.Select(j => j.Pseudo).Except(avecTelephone).ToList();
            if (avecTelephone.Count > 0)
                GUILayout.Label("Voient leurs cartes sur leur téléphone : " + string.Join(", ", avecTelephone) + ". Attendez que chacun les ait regardées.");
            if (sansTelephone.Count > 0)
                GUILayout.Label("Montrez leurs cartes, en secret, à : " + string.Join(", ", sansTelephone) + ".");
            GUILayout.Label("Toutes les cartes restent visibles dans l'onglet « Joueurs ».", petit);
            foreach (var j in pilote.Partie.Joueurs)
                GUILayout.Label($"{j.Place + 1}. {j.Pseudo}   –   {DescriptionCartes(j, false)}", encadre);
            if (pilote.Partie.CartesHorsJeu.Count > 0)
                GUILayout.Label("Hors jeu : " + string.Join(", ", pilote.Partie.CartesHorsJeu.Select(c => c.Nom)), petit);
            GUILayout.Space(8);
            if (GUILayout.Button("Le village s'endort : commencer la première nuit", Theme.Principal, GUILayout.Height(48)))
                pilote.TerminerDistribution();
            BoutonNouvellePartie();
        }

        // ==================================================================
        // Déroulé

        void DessinerDeroule()
        {
            switch (pilote.Phase)
            {
                case Phase.Nuit: DessinerNuit(); break;
                case Phase.Aube: DessinerAube(); break;
                case Phase.Jour: DessinerJour(); break;
                default: DessinerFin(); break;
            }
        }

        void DessinerNuit()
        {
            var e = pilote.EtapeCourante;
            if (e == null)
            {
                GUILayout.Label(pilote.Consigne(null), encadre);
                DessinerEffetsDeLaNuit();
                if (GUILayout.Button("Calculer le réveil du village", Theme.Principal, GUILayout.Height(48)) && pilote.CalculerAube())
                    pertesAube = new HashSet<Joueur>(pilote.AubeProposee.PerdentUneCarte);
                return;
            }

            if (idEtapeDuChoix != e.Role.Id)
            {
                idEtapeDuChoix = e.Role.Id;
                choix = new ChoixEtape();
            }

            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            DessinCarte.Vignette(e.Role, 96);
            GUILayout.BeginVertical();
            GUILayout.Label(e.Role.Nom + (e.Bloque ? " (bloqué)" : ""), titre);
            GUILayout.Label(pilote.Consigne(e), encadre);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            if (pilote.InfoAMontrer != null)
            {
                GUILayout.Label(pilote.InfoAMontrer, titre);
                if (GUILayout.Button("Suivant", Theme.Principal, GUILayout.Height(44))) pilote.Continuer();
            }
            else
            {
                switch (PiloteMJ.Saisie(e))
                {
                    case TypeSaisie.UnJoueur:
                        choix.Joueur1 = ChoisirJoueur(choix.Joueur1, pilote.JoueursEnJeu);
                        BoutonsValiderOuPasser();
                        break;
                    case TypeSaisie.DeuxJoueurs:
                        GUILayout.Label("Premier amoureux :");
                        choix.Joueur1 = ChoisirJoueur(choix.Joueur1, pilote.JoueursEnJeu);
                        GUILayout.Label("Second amoureux :");
                        choix.Joueur2 = ChoisirJoueur(choix.Joueur2, pilote.JoueursEnJeu);
                        BoutonsValiderOuPasser();
                        break;
                    case TypeSaisie.CarteHorsJeu:
                        if (DessinerChoixDuVoleur(e)) break;
                        var cartes = pilote.CartesPourLeVoleur;
                        if (cartes.Count == 0) GUILayout.Label("Aucune carte hors jeu ne peut être prise.");
                        else
                        {
                            int idx = choix.Carte == null ? -1 : cartes.ToList().IndexOf(choix.Carte);
                            int n = Grille(idx, cartes.Select(c => c.Nom).ToArray(), 2);
                            choix.Carte = n >= 0 && n < cartes.Count ? cartes[n] : null;
                        }
                        if (GUILayout.Button("Valider l'échange", Theme.Principal, GUILayout.Height(44)) && choix.Carte != null) pilote.ValiderEtape(choix);
                        if (GUILayout.Button("Le Voleur garde sa carte")) pilote.PasserEtape();
                        break;
                    case TypeSaisie.Sorciere:
                        DessinerSorciere();
                        break;
                    default:
                        if (GUILayout.Button("Suivant", Theme.Principal, GUILayout.Height(44))) pilote.PasserEtape();
                        break;
                }
            }

            var suite = pilote.EtapesRestantes.Skip(1).Select(x => x.Role.Nom).ToList();
            GUILayout.Space(8);
            GUILayout.Label(suite.Count > 0 ? "Ensuite : " + string.Join(", ", suite) : "C'est le dernier rôle de la nuit.", petit);
            DessinerEffetsDeLaNuit();
        }

        /// <summary>
        /// Le Voleur choisit sur son téléphone ; le MJ valide. Renvoie faux tant qu'aucun choix n'est
        /// arrivé : le MJ peut alors le saisir lui-même.
        /// </summary>
        bool DessinerChoixDuVoleur(EtapeReveil e)
        {
            var recu = pilote.ChoixDuVoleur;
            if (recu != null)
            {
                var voleur = pilote.VoleurQuiChoisit;
                GUILayout.Label(recu.Carte != null ? $"{voleur} veut prendre la carte {recu.Carte.Nom}." : $"{voleur} veut garder sa carte Voleur.", titre);
                if (recu.Carte != null) DessinCarte.Vignette(recu.Carte, 96);
                if (GUILayout.Button(recu.Carte != null ? "Valider l'échange" : "Valider : il n'y a pas d'échange", Theme.Principal, GUILayout.Height(44)))
                    pilote.ValiderChoixDuVoleur();
                if (GUILayout.Button("Faire rechoisir le Voleur")) pilote.FaireChoisirLeVoleur();
                return true;
            }
            if (pilote.CartesPourLeVoleur.Count == 0) return false;
            if (pilote.VoleurQuiChoisit != null)
                GUILayout.Label($"{pilote.VoleurQuiChoisit} choisit sur son téléphone…", encadre);
            else if (salleMJ.Salle.Joueurs.Any(j => j.EstConnecte && e.Joueurs.Any(v => v.Pseudo == j.Pseudo)))
            {
                GUILayout.Label("Quand tout le village a les yeux fermés, réveillez le Voleur, puis :", petit);
                if (GUILayout.Button("Envoyer les cartes sur son téléphone", Theme.Principal, GUILayout.Height(48))) pilote.FaireChoisirLeVoleur();
            }
            GUILayout.Label("Ou saisissez son choix vous-même :", petit);
            return false;
        }

        void DessinerCarteAMontrer(float largeur, float hauteur)
        {
            var carte = pilote.CarteAMontrer;
            DessinCarte.Fond(new Rect(0, 0, largeur, hauteur), Theme.Noir);
            float l = Mathf.Min(largeur - 40, (hauteur - 140) * DessinCarte.Proportion);
            var cadre = new Rect((largeur - l) / 2, 30, l, l / DessinCarte.Proportion);
            DessinCarte.Face(cadre, carte.Id, carte.Type == TypeCarte.Race ? "Race" : "Pouvoir", carte.Nom, carte.Texte);

            var styleBas = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            styleBas.normal.textColor = Color.white;
            GUI.Label(new Rect(0, cadre.yMax + 8, largeur, 30), $"Carte de {pilote.JoueurRegarde}", styleBas);
            if (GUI.Button(new Rect(largeur / 2 - 110, cadre.yMax + 44, 220, 50), "Carte montrée : suivant", Theme.Principal))
                pilote.Continuer();
        }

        void BoutonsValiderOuPasser()
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Valider", Theme.Principal, GUILayout.Height(44))) pilote.ValiderEtape(choix);
            if (GUILayout.Button("Passer sans choix", GUILayout.Height(44))) pilote.PasserEtape();
            GUILayout.EndHorizontal();
        }

        void DessinerSorciere()
        {
            var p = pilote.Partie;
            var victime = pilote.Nuit.VictimeLoups;
            if (victime != null && !p.PotionVieUtilisee)
                choix.Sauver = GUILayout.Toggle(choix.Sauver, $" Potion de vie : sauver {victime}");
            else choix.Sauver = false;

            if (!p.PotionMortUtilisee)
            {
                GUILayout.Label("Potion de mort : empoisonner…");
                choix.Joueur1 = ChoisirJoueur(choix.Joueur1, pilote.JoueursEnJeu);
                if (choix.Joueur1 != null && GUILayout.Button("N'empoisonner personne")) choix.Joueur1 = null;
            }
            else choix.Joueur1 = null;

            if (GUILayout.Button(choix.Sauver || choix.Joueur1 != null ? "Valider" : "La Sorcière ne fait rien", Theme.Principal, GUILayout.Height(44)))
                pilote.ValiderEtape(choix);
        }

        void DessinerEffetsDeLaNuit()
        {
            var n = pilote.Nuit;
            if (n == null) return;
            var lignes = new List<string>();
            if (n.CibleGourgandine != null) lignes.Add($"Bloqué par la Gourgandine : {n.CibleGourgandine}");
            if (n.VictimeLoups != null) lignes.Add($"Victime des loups : {n.VictimeLoups}");
            if (n.Protege != null) lignes.Add($"Protégé par le Salvateur : {n.Protege}");
            if (n.SorciereSauve) lignes.Add("La Sorcière sauve la victime des loups");
            if (n.CibleSorciere != null) lignes.Add($"Empoisonné par la Sorcière : {n.CibleSorciere}");
            if (n.CibleCorbeau != null) lignes.Add($"Désigné par le Corbeau : {n.CibleCorbeau}");
            if (lignes.Count == 0) return;
            GUILayout.Space(8);
            GUILayout.Label("Effets de la nuit en cours", titre);
            foreach (var l in lignes) GUILayout.Label("• " + l, petit);
        }

        void DessinerAube()
        {
            Section("Vérifiez les pertes de la nuit");
            GUILayout.Label("Cochez les joueurs attaqués qui perdent une carte (une seule par joueur pour les attaques de la nuit). " +
                            "À la confirmation, les effets en chaîne sont appliqués automatiquement : l'amoureux perd " +
                            "une carte (ou toutes s'il y a un mort), puis vous annoncez le tout avant le tir d'un éventuel Chasseur.", petit);
            foreach (var j in pilote.JoueursEnJeu)
            {
                bool coche = pertesAube.Contains(j);
                var aime = pilote.Partie.AmoureuxDe(j);
                string chaine = aime != null && aime.EstEnJeu ? $" ; son amoureux {aime} sera touché aussi" : "";
                bool nouveau = GUILayout.Toggle(coche, $" {j} (perdrait : {j.ProchaineCarteAPerdre.Definition.Nom}{chaine})");
                if (nouveau && !coche) pertesAube.Add(j);
                if (!nouveau && coche) pertesAube.Remove(j);
            }
            DessinerEffetsDeLaNuit();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Confirmer : le village se réveille", Theme.Principal, GUILayout.Height(48)))
            {
                pilote.ConfirmerAube(pertesAube.OrderBy(j => j.Place).ToList());
                selectionJour = null;
            }
            if (GUILayout.Button("Revenir à la nuit", GUILayout.Height(48))) pilote.RevenirALaNuit();
            GUILayout.EndHorizontal();
        }

        // ==================================================================
        // Jour

        void DessinerJour()
        {
            var p = pilote.Partie;
            DessinerAnnonces();
            DessinerAnnonceDuVote();

            switch (pilote.EtapeDuJour)
            {
                case EtapeJour.Decision: DessinerDecision(); break;
                case EtapeJour.ElectionMaire: DessinerElection(); break;
                case EtapeJour.Vote: DessinerVote(); break;
                default:
                    Section("Fin de la journée");
                    if (GUILayout.Button($"Le village s'endort : commencer la nuit {p.NumeroNuit + 1}", Theme.Principal, GUILayout.Height(48)))
                        pilote.PasserALaNuit();
                    break;
            }

            if (pilote.JugeBeguePeutAgir && pilote.EtapeDuJour != EtapeJour.Decision && pilote.EtapeDuJour != EtapeJour.ElectionMaire)
            {
                GUILayout.Space(8);
                if (GUILayout.Button($"Le Juge bègue ({p.JoueurAvecCarte(IdsCartes.JugeBegue)}) demande un second vote aujourd'hui"))
                    pilote.JugeBegueDemandeUnSecondVote();
            }
        }

        /// <summary>
        /// Ce que le MJ annonce au village : le réveil, puis chaque vote ou tir du Chasseur,
        /// avec les pertes en chaîne des amoureux. Les décisions (tir du Chasseur…) viennent après.
        /// </summary>
        void DessinerAnnonces()
        {
            foreach (var annonce in pilote.AnnoncesDuJour)
            {
                Section("À annoncer : " + annonce.Titre);
                foreach (var l in annonce.Lignes) GUILayout.Label("• " + l, encadre);
            }
        }

        /// <summary>Quand les débats sont finis, le MJ affiche « Vote en cours » sur les téléphones.</summary>
        void DessinerAnnonceDuVote()
        {
            // Dans l'application, c'est l'ouverture du vote qui l'annonce.
            if (pilote.Partie.Options.ModeVote == ModeVote.DansApplication) return;
            if (!salleMJ.Ouverte || (pilote.EtapeDuJour != EtapeJour.Vote && pilote.EtapeDuJour != EtapeJour.ElectionMaire)) return;
            GUILayout.Space(8);
            if (GUILayout.Button(pilote.VoteAnnonce
                    ? "Retirer « Vote en cours » des téléphones"
                    : "Débats terminés : afficher « Vote en cours » sur les téléphones", GUILayout.Height(40)))
                pilote.VoteAnnonce = !pilote.VoteAnnonce;
        }

        void DessinerDecision()
        {
            var d = pilote.DecisionCourante;
            var p = pilote.Partie;
            IEnumerable<Joueur> candidats;
            if (d.Type == TypeDecision.ChasseurDoitTirer)
            {
                Section("Le Chasseur tire");
                GUILayout.Label($"{d.Joueur} a perdu sa carte Chasseur. Une fois les annonces ci-dessus faites, il désigne un joueur, qui perd une carte.");
                candidats = p.JoueursEnJeu.Where(j => j != d.Joueur);
            }
            else
            {
                Section("Le maire transmet sa carte");
                GUILayout.Label($"{d.Joueur} ne peut plus être maire : il donne la carte Maire au joueur de son choix.");
                candidats = p.JoueursEnJeu.Where(j => j != d.Joueur && j.PeutEtreMaire);
            }
            selectionJour = ChoisirJoueur(selectionJour, candidats.ToList());
            if (GUILayout.Button("Valider", Theme.Principal, GUILayout.Height(44)) && pilote.SaisirDecision(selectionJour))
                selectionJour = null;
        }

        void DessinerElection()
        {
            var p = pilote.Partie;
            Section("Élection du maire");
            VignetteMaire(96);
            GUILayout.Label("Le maire sert uniquement à départager une égalité au vote.", petit);

            if (p.Options.ModeVote == ModeVote.Physique)
            {
                GUILayout.Label("Le village vote à main levée. Saisissez l'élu :");
                selectionJour = ChoisirJoueur(selectionJour, p.JoueursEnJeu.Where(j => j.PeutEtreMaire).ToList());
                if (GUILayout.Button("Valider l'élu", Theme.Principal, GUILayout.Height(44)) && pilote.ElireMaire(selectionJour))
                    selectionJour = null;
                return;
            }

            if (pilote.Election != null && pilote.Election.Tour == 2)
                GUILayout.Label("Revote entre les ex aequo : " + string.Join(", ", pilote.Election.Candidats) +
                                ". Si l'égalité persiste, le maire est tiré au sort.", encadre);
            if (!DessinerUrne()) return;

            var tete = pilote.Election.EnTete();
            if (tete.Count > 1)
                GUILayout.Label("Égalité entre " + string.Join(", ", tete) +
                                (pilote.Election.Tour == 1 ? " : on revotera entre eux." : " : le maire sera tiré au sort."));
            if (GUILayout.Button("Valider l'élection", Theme.Principal, GUILayout.Height(44))) pilote.ValiderElection();
        }

        void DessinerVote()
        {
            var p = pilote.Partie;
            Section(pilote.VotesRestantsAujourdhui > 1 ? "Vote du village (deux votes aujourd'hui)" : "Vote du village");
            if (p.Maire != null) GUILayout.Label($"Maire : {p.Maire}", petit);
            var nePeuventPasVoter = p.JoueursEnJeu.Where(j => !j.PeutVoter).ToList();
            if (nePeuventPasVoter.Count > 0) GUILayout.Label("Ne votent plus : " + string.Join(", ", nePeuventPasVoter), petit);

            if (p.Options.ModeVote == ModeVote.Physique)
            {
                GUILayout.Label("Les joueurs pointent du doigt. Saisissez le joueur désigné :");
                if (p.Options.ModeEgalite == ModeEgalite.MaireTranche)
                    GUILayout.Label("En cas d'égalité, saisissez le joueur choisi par le maire parmi les ex aequo.", petit);
                selectionJour = ChoisirJoueur(selectionJour, pilote.JoueursEnJeu);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Valider", Theme.Principal, GUILayout.Height(44)) && pilote.EliminerParVote(selectionJour)) selectionJour = null;
                if (p.Options.ModeEgalite == ModeEgalite.PersonneElimine &&
                    GUILayout.Button("Égalité : personne n'est éliminé", GUILayout.Height(44)) && pilote.PersonneElimine())
                    selectionJour = null;
                GUILayout.EndHorizontal();
                return;
            }

            if (p.MarqueCorbeau != null && p.MarqueCorbeau.EstEnJeu)
                GUILayout.Label($"Les 2 voix du Corbeau contre {p.MarqueCorbeau} s'ajoutent toutes seules.", petit);
            if (!DessinerUrne()) return;

            var tete = pilote.VoteEnCours.EnTete();
            Joueur choixDuMaire = null;
            if (tete.Count > 1 && p.Options.ModeEgalite == ModeEgalite.MaireTranche)
            {
                GUILayout.Label($"Égalité : le maire ({p.Maire}) choisit parmi les ex aequo :");
                selectionJour = ChoisirJoueur(selectionJour, tete);
                choixDuMaire = selectionJour;
            }
            else if (tete.Count > 1) GUILayout.Label("Égalité : personne ne sera éliminé.");
            else if (tete.Count == 1) GUILayout.Label($"Le village désigne {tete[0]}.");

            if (GUILayout.Button("Valider le résultat", Theme.Principal, GUILayout.Height(44)) && pilote.ValiderVote(choixDuMaire))
                selectionJour = null;
        }

        /// <summary>
        /// Vote dans l'application : le MJ ouvre le vote, suit qui a voté, puis le clôt.
        /// Renvoie vrai quand le vote est clos et que le résultat est à valider.
        /// </summary>
        bool DessinerUrne()
        {
            if (urneAffichee != pilote.NumeroScrutin)
            {
                urneAffichee = pilote.NumeroScrutin;
                votantSaisi = selectionJour = null;
                detailVisible = revoteOuvert = false;
            }
            var urne = pilote.Urne;
            bool aOuvrir = urne == null || (!pilote.UrneOuverte && !revoteOuvert && pilote.Election?.Tour == 2);
            if (aOuvrir)
            {
                if (GUILayout.Button("Débats terminés : ouvrir le vote", Theme.Principal, GUILayout.Height(48)) && pilote.OuvrirUrne())
                {
                    // Ouvrir un premier vote change son numéro ; un revote garde le sien.
                    urneAffichee = pilote.NumeroScrutin;
                    votantSaisi = selectionJour = null;
                    detailVisible = false;
                    revoteOuvert = true;
                }
                return false;
            }

            int total = urne.Votants.Count;
            var attendus = urne.EnAttente;
            GUILayout.Label($"Bulletins : {total - attendus.Count} sur {total}", titre);
            if (attendus.Count > 0) GUILayout.Label("On attend : " + string.Join(", ", attendus), encadre);

            if (pilote.UrneOuverte)
            {
                DessinerSaisieDUnBulletin(urne);
                GUILayout.Space(8);
                if (GUILayout.Button(attendus.Count > 0 ? "Clore le vote sans attendre les autres" : "Tout le monde a voté : clore le vote",
                        Theme.Principal, GUILayout.Height(48)))
                {
                    pilote.CloreUrne();
                    votantSaisi = null;
                }
                return false;
            }

            var voix = urne.CompterLesVoix();
            GUILayout.Label((pilote.Partie.Options.VoixVisibles ? "Résultat, montré aux joueurs quand vous le validez : " : "Résultat, visible par vous seul : ") + (voix.Count == 0 ? "aucune voix"
                : string.Join(", ", voix.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key.Place).Select(kv => $"{kv.Key} {kv.Value}"))), encadre);
            if (urne.Abstentions.Count > 0) GUILayout.Label($"Abstentions : {urne.Abstentions.Count}", petit);
            if (detailVisible)
                foreach (var j in urne.Votants.Where(urne.AVote))
                    GUILayout.Label($"{j} : {(urne.Bulletins.TryGetValue(j, out var cible) ? cible.ToString() : "s'abstient")}", petit);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(detailVisible ? "Cacher qui a voté quoi" : "Voir qui a voté quoi")) detailVisible = !detailVisible;
            if (GUILayout.Button("Rouvrir le vote")) pilote.OuvrirUrne();
            GUILayout.EndHorizontal();
            return true;
        }

        /// <summary>Pour un joueur sans téléphone, ou dont le téléphone est déconnecté.</summary>
        void DessinerSaisieDUnBulletin(Urne urne)
        {
            Section("Saisir un bulletin à la place d'un joueur");
            if (votantSaisi != null && !urne.Votants.Contains(votantSaisi)) votantSaisi = null;
            if (votantSaisi == null)
            {
                GUILayout.Label("Pour un joueur sans téléphone. Les autres votent eux-mêmes.", petit);
                votantSaisi = ChoisirJoueur(null, urne.Votants);
                return;
            }

            GUILayout.Label($"Choix de {votantSaisi} :");
            var cible = ChoisirJoueur(null, urne.CandidatsPour(votantSaisi));
            bool termine = cible != null && pilote.SaisirBulletin(votantSaisi, cible);
            GUILayout.BeginHorizontal();
            if (urne.AbstentionPermise && GUILayout.Button("S'abstient")) termine = pilote.SaisirBulletin(votantSaisi, null);
            if (urne.AVote(votantSaisi) && GUILayout.Button("Annuler son bulletin"))
            {
                pilote.RetirerBulletin(votantSaisi);
                termine = true;
            }
            if (GUILayout.Button("Retour")) termine = true;
            GUILayout.EndHorizontal();
            if (termine) votantSaisi = null;
        }

        void DessinerFin()
        {
            Section("Fin de la partie");
            GUILayout.Label(PiloteMJ.TexteVictoire(pilote.Vainqueur), titre);
            if (GUILayout.Button("Continuer quand même (pour corriger une erreur)")) pilote.ContinuerMalgreLaVictoire();
            BoutonNouvellePartie();
        }

        // ==================================================================
        // Onglet Joueurs : tout ce que le MJ doit voir

        void DessinerJoueurs()
        {
            DessinerSalle();
            var p = pilote.Partie;
            foreach (var j in p.Joueurs)
            {
                GUILayout.BeginVertical(GUI.skin.box);
                var marques = new List<string>();
                if (p.Maire == j) marques.Add("Maire");
                var aime = p.AmoureuxDe(j);
                if (aime != null) marques.Add($"amoureux de {aime}");
                if (p.EnfantSauvage == j) marques.Add($"mentor : {p.Mentor}");
                if (p.Mentor == j) marques.Add($"mentor de {p.EnfantSauvage}");
                if (j.EstDevenuLoup) marques.Add("devenu loup");
                if (!j.PeutVoter) marques.Add("ne vote plus");
                if (!j.EstEnJeu) marques.Add("éliminé");

                GUILayout.Label($"{j.Place + 1}. {j.Pseudo}  –  {j.CartesRestantes} vie(s)  –  camp : {NomCamp(p.CampActuel(j))}" +
                                (marques.Count > 0 ? "  –  " + string.Join(", ", marques) : ""));
                GUILayout.BeginHorizontal();
                foreach (var c in j.Cartes.OrderBy(c => c.Definition.Type)) DessinCarte.Vignette(c.Definition, 56, c.Perdue);
                if (p.Maire == j) VignetteMaire(56);
                GUILayout.Label(DescriptionCartes(j, true));
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                GUI.enabled = j.EstEnJeu;
                if (GUILayout.Button("Correction : retirer une carte")) pilote.RetirerCarte(j);
                GUI.enabled = j.Cartes.Any(c => c.Perdue);
                if (GUILayout.Button("Correction : rendre une carte")) pilote.RendreCarte(j);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
            }

            Section("Pouvoirs et effets");
            GUILayout.Label($"Potion de vie : {(p.PotionVieUtilisee ? "utilisée" : "disponible")}   –   " +
                            $"Potion de mort : {(p.PotionMortUtilisee ? "utilisée" : "disponible")}");
            GUILayout.Label($"Juge bègue : {(p.JugeBegueAUtiliseSonPouvoir ? "pouvoir utilisé" : "pouvoir disponible")}");
            if (p.DernierProtege != null) GUILayout.Label($"Dernier protégé du Salvateur : {p.DernierProtege}");
            if (p.DerniereCibleGourgandine != null) GUILayout.Label($"Dernière cible de la Gourgandine : {p.DerniereCibleGourgandine}");
            if (p.MarqueCorbeau != null) GUILayout.Label($"Marque du Corbeau pour ce vote : {p.MarqueCorbeau}");
            if (p.CartesHorsJeu.Count > 0) GUILayout.Label("Hors jeu : " + string.Join(", ", p.CartesHorsJeu.Select(c => c.Nom)));
            DessinerEffetsDeLaNuit();
            GUILayout.Space(8);
            BoutonNouvellePartie();
        }

        /// <summary>
        /// « Race : … », puis « Pouvoir : … » (variante CBEA), ou « Carte : … » (classique).
        /// </summary>
        string DescriptionCartes(Joueur j, bool avecEtat)
        {
            string Decrire(Carte c, string etiquette) =>
                c == null ? "" : $"{etiquette} : {c.Definition.Nom}" + (avecEtat ? (c.Perdue ? " (perdue)" : " (cachée)") : "");

            if (pilote.Partie.Variante == Variante.Classique) return Decrire(j.Cartes[0], "Carte");
            return Decrire(j.Race, "Race") + "   –   " + Decrire(j.Pouvoir, "Pouvoir");
        }

        static string NomCamp(Camp c)
        {
            switch (c)
            {
                case Camp.Village: return "village";
                case Camp.Loups: return "loups";
                case Camp.Solitaire: return "solitaire";
                default: return "variable";
            }
        }

        void DessinerJournal()
        {
            foreach (var e in pilote.Partie.Journal.Reverse())
                GUILayout.Label($"{e.Moment} – {e.Texte}", petit);
        }

        // ==================================================================
        // Petits outils

        void Section(string texte)
        {
            GUILayout.Space(10);
            GUILayout.Label(texte, titre);
        }

        static void VignetteMaire(float cote) =>
            DessinCarte.Image(GUILayoutUtility.GetRect(cote, cote, GUILayout.Width(cote), GUILayout.Height(cote)), "maire");

        /// <summary>
        /// Grille de boutons assez hauts pour leur texte. Unity attend la hauteur de la grille entière,
        /// pas celle d'une ligne : trop petite, elle écrase les boutons et les noms disparaissent.
        /// </summary>
        int Grille(int index, string[] textes, int colonnes)
        {
            const float ecart = 6;
            float largeurBouton = (Screen.width / zoom - 40) / colonnes - ecart;
            float ligne = Mathf.Max(40, textes.Max(t => GUI.skin.button.CalcHeight(new GUIContent(t), largeurBouton)));
            int lignes = (textes.Length + colonnes - 1) / colonnes;
            return GUILayout.SelectionGrid(index, textes, colonnes, GUILayout.Height(lignes * (ligne + ecart)));
        }

        /// <summary>Grille de boutons, un par joueur ; renvoie le joueur sélectionné.</summary>
        Joueur ChoisirJoueur(Joueur actuel, IReadOnlyList<Joueur> candidats)
        {
            if (candidats.Count == 0) { GUILayout.Label("Aucun joueur possible."); return null; }
            int index = actuel == null ? -1 : candidats.ToList().IndexOf(actuel);
            int choisi = Grille(index, candidats.Select(j => j.Pseudo).ToArray(), 3);
            return choisi >= 0 && choisi < candidats.Count ? candidats[choisi] : null;
        }

        void BoutonNouvellePartie()
        {
            if (!confirmerNouvellePartie)
            {
                if (GUILayout.Button("Nouvelle partie…")) confirmerNouvellePartie = true;
                return;
            }
            GUILayout.Label("Abandonner cette partie et revenir à la préparation ?");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Oui, nouvelle partie"))
            {
                pilote = null;
                salleMJ.Salle.RevenirALaPreparation();
                confirmerNouvellePartie = false;
                defilement = Vector2.zero;
            }
            if (GUILayout.Button("Non")) confirmerNouvellePartie = false;
            GUILayout.EndHorizontal();
        }
    }
}
