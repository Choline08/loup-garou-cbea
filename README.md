# Loup-Garou CBEA

Application Unity du Loup-Garou, variante classique et variante CBEA.

## Organisation du dépôt

| Dossier | Contenu |
| --- | --- |
| `Assets/LoupGarou/Moteur/` | Le moteur de règles, en C# pur (assembly `LoupGarou.Moteur`, sans Unity) |
| `Assets/LoupGarou/MJ/` | Le pilote de l'écran MJ, en C# pur (assembly `LoupGarou.MJ`, sans Unity) |
| `Assets/LoupGarou/Salon/` | La salle d'attente et les messages, en C# pur (assembly `LoupGarou.Salon`, sans Unity) |
| `Assets/LoupGarou/Reseau/` | La connexion Unity : session à code, Relay, Netcode (assembly `LoupGarou.Reseau`) |
| `Assets/LoupGarou/Ecran/` | L'accueil et l'écran MJ dans Unity (assembly `LoupGarou.Ecran`) |
| `Moteur/`, `MJ/`, `Salon/` | Projets .NET qui compilent ces sources pour les tests (Unity les ignore) |
| `Tests/` | Les tests NUnit |

Le dossier `Assets/LoupGarou` se copie tel quel dans le dossier `Assets` d'un projet Unity 6.
Le pas à pas est dans [docs/etape-2-ecran-mj.md](docs/etape-2-ecran-mj.md).

## Étape 1 : le moteur de règles

Le dossier `Assets/LoupGarou/Moteur/` contient toutes les règles du jeu en C# pur, sans Unity ni réseau.
Le dossier `Tests/` vérifie chaque règle et chaque cas de la FAQ du PDF.

| Fichier | Contenu |
| --- | --- |
| `Assets/LoupGarou/Moteur/Cartes.cs` | Les cartes (nom, Race ou Pouvoir, camp, ordre de réveil, texte) |
| `Assets/LoupGarou/Moteur/Joueur.cs` | Un joueur, ses cartes et ses vies |
| `Assets/LoupGarou/Moteur/Partie.cs` | L'état de la partie : pertes de cartes, amoureux, Chasseur, Capitaine, vote, journal, corrections du MJ |
| `Assets/LoupGarou/Moteur/Nuit.cs` | Une nuit : ordre de réveil, choix de chaque rôle, résolution de l'aube |
| `Assets/LoupGarou/Moteur/Urne.cs` | Les bulletins secrets et l'abstention, communs au vote et à l'élection |
| `Assets/LoupGarou/Moteur/Vote.cs` | Le vote dans l'application (Corbeau, égalité) |
| `Assets/LoupGarou/Moteur/ElectionMaire.cs` | L'élection du Capitaine (revote, tirage au sort) |
| `Assets/LoupGarou/Moteur/Victoire.cs` | Les conditions de victoire |
| `Assets/LoupGarou/Moteur/Distribution.cs` | La distribution aléatoire des cartes |

Les arbitrages de Coline (questions Q1 à Q16 de la « Fiche des règles du moteur ») sont
testés dans `Tests/ReponsesColineTests.cs`.

## Lancer les tests

Avec le SDK .NET 8 installé :

```
dotnet test
```

Les tests tournent avec `dotnet test` seulement : ils utilisent des tournures de C# plus
récentes que celles de Unity. Le moteur, lui, reste en C# 9, compatible avec Unity 6.

## Étape 2 : l'écran MJ hors ligne

`PiloteMJ` (dans `Assets/LoupGarou/MJ/`) guide le MJ : préparation de la partie, ordre de
réveil de chaque nuit, saisie des choix, vérification de l'aube, décisions du Chasseur et du
Capitaine, élection du Capitaine, votes (physique ou saisis bulletin par bulletin), Juge bègue,
victoire et corrections à la main. Il est testé dans `Tests/PiloteMJTests.cs`.

`EcranMJ` (dans `Assets/LoupGarou/Ecran/`) affiche ce pilote avec l'interface immédiate de Unity
(OnGUI) : aucun réglage dans l'éditeur, il suffit de l'ajouter à un objet de la scène.

## Étape 3 : le réseau

Le pas à pas est dans [docs/etape-3-reseau.md](docs/etape-3-reseau.md). Paquets Unity nécessaires :
`com.unity.netcode.gameobjects` et `com.unity.services.multiplayer`.

`SalleAttente` décide qui entre (pseudos, 18 joueurs au plus, retour après une coupure) et `Messages`
définit ce qui circule ; les deux sont testés dans `Tests/SalonTests.cs`. `SalleMJ` (hôte) et
`EntreeJoueur` (joueur) les relient à Unity. Les joueurs ne reçoivent que des pseudos à cette étape :
aucune carte ne quitte l'appareil du MJ.

## Étape 4 : l'écran joueur

Le pas à pas est dans [docs/etape-4-ecran-joueur.md](docs/etape-4-ecran-joueur.md). `EtatJoueur`
décide de ce qu'un joueur a le droit de voir (ses cartes, ses vies, ses notes) et `CartesEnMain` de ce
qui est retourné sur son écran ; les deux sont testés dans `Tests/EtatJoueurTests.cs`. `SalleMJ` envoie
à chacun son propre état, et rien d'autre que « c'est la nuit » pendant la nuit (sauf au Voleur, voir l'étape 8).

## Étape 5 : les visuels

Le pas à pas est dans [docs/etape-5-visuels.md](docs/etape-5-visuels.md). `Theme` contient les couleurs,
les polices et les boutons ; `DessinCarte` dessine les cartes. Les images et les polices (licence OFL)
sont dans `Assets/LoupGarou/Ecran/Resources/LoupGarou/`. Les illustrations sont des dessins originaux :
`Visuels/cartes.js` les décrit en SVG et `node Visuels/generer.js` les fabrique (paquet npm `playwright`).

## Étape 6 : les animations

`AnimationsJoueur` (dans `Assets/LoupGarou/Salon/`, C# pur, testé) dit où en est chaque animation du
téléphone du joueur : retournement des cartes, tombée de la nuit, lever de lune, carte déchirée.
`DessinCarte` et `Theme` les dessinent. Les durées sont les mêmes pour tous les joueurs.
L'écran du MJ a seulement un fondu de 0,18 seconde. Guide : [docs/etape-6-animations.md](docs/etape-6-animations.md).

## Étape 7 : le vote secret

Chaque joueur vote sur son téléphone ; le MJ ouvre le vote, le clôt et valide le résultat. `Urne` (moteur)
garde les bulletins, `PiloteMJ` les reçoit et `VoteJoueur.cs` (dans `Salon/`) définit ce qui circule. Le
votant est reconnu par sa connexion, jamais par le contenu du message. Tests : `Tests/VoteSecretTests.cs`.
Guide : [docs/etape-7-vote-secret.md](docs/etape-7-vote-secret.md).

## Étape 8 : le Voleur choisit sur son téléphone

La première nuit, le MJ envoie au Voleur les cartes hors jeu, le Voleur en choisit une (ou garde la sienne) et
le MJ valide l'échange. C'est la seule exception à « la nuit, rien d'autre que « c'est la nuit » » : les autres
joueurs ne reçoivent rien. `PiloteMJ` garde le choix en attente et `VoleurJoueur.cs` (dans `Salon/`) définit ce
qui circule. Tests : `Tests/VoleurSurTelephoneTests.cs`. Guide : [docs/etape-8-voleur.md](docs/etape-8-voleur.md).

## Étape 9 : essayer sur iPhone

Une version Web s'ouvre dans Safari, sans Mac ni compte développeur Apple. `Ecran/PageWeb.cs` et
`Plugins/WebGL/LoupGarouWeb.jslib` gèrent ce que Unity ne fait pas seul dans un navigateur : clavier,
taille de l'interface, écran allumé, cartes recachées quand la page est masquée.
Pas à pas : [docs/etape-9-iphone.md](docs/etape-9-iphone.md).

## Étape 10 : écrans adaptés aux téléphones

L'écran du joueur se dessine toujours à l'horizontale (`AffichageJoueur`) sur les trois quarts de
l'écran pour les cartes, qui se retournent sur place (`DessinCarte.Retournee`). L'écran du MJ reste debout, en plus grand, avec un bouton (i) par rôle et un
menu qui ramène à l'accueil sans fermer la salle. Guide : [docs/etape-10-telephones.md](docs/etape-10-telephones.md).

## Étape 11 : cartes plus nettes

Images de cartes en 1024 pixels et importation réglée par `Assets/LoupGarou/Editor/ReglagesDesCartes.cs` (copies
réduites pour les vignettes, format ASTC pour la version Web). Guide :
[docs/etape-11-cartes-nettes.md](docs/etape-11-cartes-nettes.md).

## Étape 12 : annuler, encarts du matin et fin de partie

`PiloteMJ.Annuler` défait les actions du MJ une par une ; `Moteur/Memoire.cs` retient l'état de la partie et
`Tests/AnnulerTests.cs` vérifie, sur des parties au hasard, que tout revient. Tout nouveau champ modifiable doit être
ajouté à `Memoriser`. `Salon/FinPartie.cs` montre toutes les cartes aux joueurs quand le MJ le décide.
Guide : [docs/etape-12-choix-de-coline.md](docs/etape-12-choix-de-coline.md).

## Étape 13 : quatre nouveaux rôles

Chevalier à l'épée rouillée (Pouvoir), Chien-loup, Villageois-villageois et Infecte père des loups (Races). Règles dans
`Nuit`, `Joueur.EstLoup` et `Partie.CampActuel` ; tests : `Tests/NouveauxRolesTests.cs`. Les joueurs sont saisis dans le
sens des aiguilles d'une montre. Guide : [docs/etape-13-nouveaux-roles.md](docs/etape-13-nouveaux-roles.md).

## Étape 14 : le cadenas des cartes

`CartesEnMain.Verrouille` (dans `Salon/`, testé dans `Tests/EtatJoueurTests.cs`) empêche de retourner les cartes par
erreur ; rien ne circule sur le réseau. Guide : [docs/etape-14-cadenas.md](docs/etape-14-cadenas.md).

## Étape 15 : Ancien, Loup blanc, Renard et Fossoyeur

Quatre nouveaux rôles, avec les règles validées par Coline. `Partie.JoueurAvecCarte` dit qui peut se servir d'un
Pouvoir : son porteur, ou le Fossoyeur qui l'a déterré, et personne une fois les pouvoirs éteints par la mort de
l'Ancien. Guide : [docs/etape-15-ancien-loup-blanc-renard-fossoyeur.md](docs/etape-15-ancien-loup-blanc-renard-fossoyeur.md).

## Étape 16 : la préparation de la partie

Variante classique par défaut, « Version Double Cartes » comme nom affiché de la variante CBEA, cartes rangées par camp
(ordre de `CatalogueCartes.Toutes`), bouton Réinitialiser, minimum de joueurs selon la variante (`Partie.JoueursMin`) et
2 cartes mises de côté par le MJ pour le Voleur (`PreparationPartie.MettreDeCote`, testé dans
`Tests/CartesDuVoleurTests.cs`). Guide : [docs/etape-16-preparation.md](docs/etape-16-preparation.md).

## Étape 17 : le Fossoyeur et le Renard sur leur téléphone

Le système du Voleur sert maintenant aux deux rôles : `PiloteMJ.CartesAuChoix` donne les cartes proposées par l'étape en
cours, `OffreCartes` et `ChoixCarteJoueur` (dans `Salon/VoleurJoueur.cs`) circulent entre le MJ et le joueur. La réponse
au Renard (`PiloteMJ.ReponseAuRenard`, `ReponseNuit`) s'affiche chez lui seul, jusqu'à « Suivant ». Tests :
`FossoyeurSurTelephoneTests.cs` et `RenardSurTelephoneTests.cs`. Guide :
[docs/etape-17-fossoyeur-renard-telephone.md](docs/etape-17-fossoyeur-renard-telephone.md).

## Étape 18 : Petite fille, Grand méchant loup et Nécromancien

Trois rôles de plus, et le MJ touche désormais le joueur choisi par la Gourgandine. Tests :
`Tests/PetiteFilleGrandMechantLoupNecromancienTests.cs`. Guide :
[docs/etape-18-petite-fille-grand-mechant-loup-necromancien.md](docs/etape-18-petite-fille-grand-mechant-loup-necromancien.md).

## Étape 19 : journal, Fossoyeur, voile et distribution

Le Fossoyeur est réveillé une fois par nuit, avec deux questions (`MJ/Fossoyeur.cs`). Les cartes en trop sont écartées au
hasard, avec toujours au moins un loup (`Moteur/Distribution.cs`). Guide :
[docs/etape-19-ajustements.md](docs/etape-19-ajustements.md).

## Étape 20 : ce que le MJ dit, ce qu'il fait sans le dire

`MJ/TextesDuReveil.cs` donne, pour chaque réveil, les lignes à lire à voix haute (en normal) et les gestes silencieux (en
italique). L'Infecte père des loups est appelé chaque nuit. Tests : `Tests/TextesDuReveilTests.cs`. Guide :
[docs/etape-20-textes-du-mj.md](docs/etape-20-textes-du-mj.md).

## Étape 21 : Capitaine, retour du MJ, ordre des joueurs et parties prêtes

Le Maire s'appelle « Capitaine » à l'écran (le code garde `Maire`), il est toujours élu et départage les égalités.
`MJ/EnregistrementPartie.cs` note chaque geste du MJ et `Salon/Sauvegarde.cs` les garde sur son appareil : rejoués dans
l'ordre, ils redonnent exactement la même partie. Toute nouvelle action publique de `PiloteMJ` qui change la partie doit
donc commencer par `Geste(...)` (vérifié dans `Tests/RepriseTests.cs`). `MJ/PartiePrete.cs` contient les sélections de
cartes de 5 à 8 joueurs. Guide : [docs/etape-21-capitaine-reconnexion.md](docs/etape-21-capitaine-reconnexion.md).

Au retour d'une mise en veille, `PageWeb.Absence` prévient `Liaison.AuRetour`, qui vérifie la connexion par un `Signal` et la
rétablit. `PageWeb.Marque` garde la place de chacun dans l'onglet, pour survivre à un rechargement de la page par Safari.
