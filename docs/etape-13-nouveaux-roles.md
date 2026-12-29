# Étape 13 : quatre nouveaux rôles

Règles validées par Coline le 29 décembre 2026.

| Rôle | En CBEA | Ce que fait l'application |
| --- | --- | --- |
| Chevalier à l'épée rouillée | Pouvoir | Si les loups lui font perdre sa carte Chevalier, le premier loup encore en jeu à sa gauche perd une carte au réveil suivant (en classique, il meurt). |
| Chien-loup | Race | La 1re nuit, avant les loups, il indique au MJ s'il est villageois ou loup. |
| Villageois-villageois | Race | Sa Race est affichée sur tous les téléphones dès la distribution. Sur le sien, cette carte n'est jamais de dos. Elle reste une vie. |
| Infecte père des loups | Race | Une fois par partie, juste après le choix des loups, il peut infecter la victime au lieu de l'éliminer. |

## Les cas particuliers

**Chevalier**

- Un vote, une potion ou la perte de son amoureux ne déclenchent rien. S'il est protégé, sauvé ou infecté non plus.
- La perte s'ajoute aux attaques de la nuit. Le Salvateur ne l'empêche pas.
- Le pouvoir marche même si la Gourgandine a bloqué le Chevalier.
- Si le loup blessé est éliminé avant le réveil, personne ne le remplace.
- « À gauche » dépend de l'ordre des joueurs : saisis-les dans le sens des aiguilles d'une montre, vu du dessus.

**Chien-loup** : la Voyante et le village voient seulement « Chien-loup », même à son élimination.

**Infecte père des loups**

- La victime ne perd pas de carte et garde son Pouvoir. Elle est loup dès le réveil (ours, victoire), l'apprend dans
  « Mes notes » et se réveille avec les loups la nuit suivante. Elle gagne avec eux, même si elle était l'Ange.
- Si le Salvateur ou la Sorcière la sauve, l'infection échoue et le pouvoir est utilisé quand même.
- L'application prévient, sans bloquer, si l'Infecte est choisi avec un Loup-garou ou un Chien-loup.

## Mettre à jour

1. Dans Unity, arrête le mode **Play**.
2. Décompresse le ZIP, copie son dossier `LoupGarou` dans le dossier `Assets` de ton projet et réponds
   **Remplacer les fichiers**. Ne supprime pas l'ancien dossier.
3. Reviens dans Unity et attends la fin de l'importation.
4. Publie de nouveau la version Web : le MJ et les joueurs doivent avoir la même version.

## Vérifier, sans téléphone

1. Lance **Play**, choisis **Je suis le MJ**, puis **Options** et **Remplir avec une partie d'essai**.
2. Dans **Cartes**, retire les 2 Loups-garous et 1 Villageois. Ajoute Infecte père des loups, Villageois-villageois et
   Chien-loup : l'application te prévient que l'Infecte se joue sans Chien-loup.
3. Distribue, puis joue la première nuit. Le Chien-loup choisit son camp, puis l'Infecte est appelé juste après les loups.
