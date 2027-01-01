# Étape 21 : Capitaine, retour du MJ, ordre des joueurs et parties prêtes

Demandes de Coline du 1er janvier 2027.

## Ce qui change

- **Nuit** : le Salvateur est appelé avant les Loups.
- **Capitaine** : il remplace le Maire partout. Il est toujours élu, après la première nuit et avant le premier vote
  d'élimination. À égalité lors d'un vote du village, c'est lui qui tranche. L'option « Égalité » a disparu.
- **Avant de distribuer** : une fenêtre montre l'ordre des joueurs, avec **Modifier l'ordre** et **Valider et distribuer**.
- **Parties prêtes** : en Version Double Cartes, de 5 à 8 joueurs, l'onglet **Cartes** propose trois sélections. Une touche
  choisit les cartes, et tu peux ensuite les changer.

## Mise en veille et connexion perdue

- **L'écran reste allumé** dès que l'on rejoint une partie ou que l'on ouvre l'écran du MJ, à partir du premier toucher.
  Unity Play affiche le jeu dans un cadre qui n'a pas le droit de le demander : une vidéo noire et silencieuse prend alors
  le relais. Le bouton de verrouillage et le changement d'application mettent toujours la page en pause.
- **Au retour sur la page**, l'application vérifie la connexion en 3 secondes et la rétablit si besoin. Rien à ressaisir :
  le joueur retrouve ses cartes, et la salle du MJ se rouvre avec le même code.
- **Si Safari a rechargé la page** pendant l'absence, le joueur et le MJ reviennent aussi sans rien ressaisir, tant que
  l'onglet n'a pas été fermé.
- **Si le MJ a fermé l'onglet**, il rouvre l'application **sur le même appareil et dans le même navigateur**, touche
  **Je suis le MJ**, puis saisit le code de la salle (en petit sur l'écran des joueurs) et son **code secret**.

Le code secret n'apparaît que sur l'écran du MJ, avant et pendant la distribution : il faut le noter. Sans lui, une partie
dont l'onglet a été fermé ne peut pas être reprise. Elle est gardée 24 heures sur l'appareil du MJ seulement, car les cartes
ne sont jamais envoyées aux joueurs. On ne peut donc pas la reprendre depuis un autre téléphone, ni après avoir effacé les
données de Safari.

Les téléphones des joueurs cherchent la salle pendant 15 minutes, et recommencent à chaque retour sur la page.

## Les parties prêtes

| Joueurs | Partie | Races | Pouvoirs |
| --- | --- | --- | --- |
| 5 | Simple | Loup-garou, Enfant sauvage, 3 Villageois | Voyante, Sorcière, Chasseur, Corbeau, Petite fille |
| 5 | Enquête | Loup-garou, Chien-loup, 2 Sœurs, Villageois | Renard, Montreur d'ours, Chevalier, Petite fille, Gourgandine |
| 5 | Surprises | Loup-garou, Chien-loup, Ange, 2 Villageois | Cupidon, Sorcière, Voyante, Chasseur, Juge bègue |
| 6 | Simple | Loup-garou, Chien-loup, 2 Sœurs, 2 Villageois | Voyante, Sorcière, Chasseur, Salvateur, Corbeau, Idiot du village |
| 6 | Enquête | Grand méchant loup, Enfant sauvage, Ancien, Villageois-villageois, 2 Villageois | Renard, Montreur d'ours, Chevalier, Petite fille, Gourgandine, Fossoyeur |
| 6 | Surprises | Loup-garou, Chien-loup, Ange, 3 Villageois | Cupidon, Sorcière, Voyante, Chasseur, Juge bègue, Voleur (de côté : Salvateur, Idiot du village) |
| 7 | Simple | Loup-garou, Chien-loup, Enfant sauvage, 2 Sœurs, 2 Villageois | Voyante, Sorcière, Chasseur, Salvateur, Corbeau, Idiot du village, Cupidon |
| 7 | Enquête | Grand méchant loup, Chien-loup, Enfant sauvage, Ancien, Villageois-villageois, 2 Villageois | Renard, Montreur d'ours, Chevalier, Petite fille, Gourgandine, Fossoyeur, Voyante |
| 7 | Surprises | Infecte père des loups, Ange, 2 Sœurs, 3 Villageois | Voyante, Sorcière, Chasseur, Salvateur, Juge bègue, Corbeau, Renard |
| 8 | Simple | 2 Loups-garous, Enfant sauvage, 2 Sœurs, 3 Villageois | Voyante, Sorcière, Chasseur, Salvateur, Corbeau, Idiot du village, Cupidon, Petite fille |
| 8 | Enquête | Grand méchant loup, Chien-loup, Enfant sauvage, Ancien, Villageois-villageois, 3 Villageois | Renard, Montreur d'ours, Chevalier, Petite fille, Gourgandine, Fossoyeur, Sorcière, Voyante |
| 8 | Surprises | Infecte père des loups, Ange, Ancien, 2 Sœurs, 3 Villageois | Voyante, Sorcière, Chasseur, Salvateur, Juge bègue, Corbeau, Renard, Cupidon |

Elles ont été comparées avec un simulateur simplifié, où le comportement des joueurs est inventé. L'équilibre est donc une
estimation, à ajuster après de vraies parties. Elles sont dans `Assets/LoupGarou/MJ/PartiePrete.cs`.

## Essai

1. Dans Unity, arrête le mode **Play**, copie le dossier `LoupGarou` du ZIP dans `Assets` et réponds
   **Remplacer les fichiers**. Ne supprime pas l'ancien dossier.
2. Attends la fin de l'importation, puis publie une nouvelle version Web. Le MJ et les joueurs doivent tous recharger la
   page : une ancienne version ne peut pas entrer dans la nouvelle.
3. Ouvre une salle, note les deux codes, fais entrer un téléphone, puis distribue.
4. Laisse le téléphone du joueur une minute et demie sans y toucher, avec le verrouillage automatique à 30 secondes :
   l'écran doit rester allumé.
5. Verrouille le téléphone du joueur une minute, puis reviens : ses cartes doivent réapparaître seules. Fais pareil avec le MJ.
6. Recharge la page du MJ : la partie doit revenir sans code, au même réveil.
7. Ferme l'onglet du MJ, rouvre le jeu et touche **Je suis le MJ** : les deux codes te sont demandés.
