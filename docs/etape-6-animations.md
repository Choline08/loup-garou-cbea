# Étape 6 : les animations

## 1. Copier la nouvelle version

1. Dans Unity, arrête le mode **Play**.
2. Télécharge le ZIP de la branche et décompresse-le.
3. Copie son dossier `Assets/LoupGarou` dans le dossier `Assets` de ton projet, et réponds
   **Remplacer les fichiers**. Ne supprime pas l'ancien dossier : tes images de `CartesPerso` y restent.
4. Reviens dans Unity et attends la fin de l'importation. Il n'y a rien à ajouter dans la scène.

## 2. Vérifier

Lance **File > Build Profiles > Build And Run** pour avoir un joueur dans l'application Windows, et
**Play** dans l'éditeur pour le MJ. Ouvre la salle, fais entrer le joueur, puis lance la partie.

1. **Joueur** : touche une carte, elle se retourne. Retouche-la, elle se recache.
2. **MJ** : commence la première nuit. Chez le joueur, les cartes disparaissent aussitôt, la nuit tombe,
   puis la lune se lève derrière le village.
3. **MJ** : fais perdre une carte à ce joueur et confirme le réveil. Chez le joueur, le jour se lève,
   la carte perdue se retourne, se déchire, puis le bandeau « PERDUE » apparaît.
4. **MJ** : change d'onglet. Le contenu s'éclaire en un instant et les boutons répondent tout de suite.

## 3. Changer la vitesse (facultatif)

Les durées, en secondes, sont en haut de `Assets/LoupGarou/Salon/AnimationsJoueur.cs` : `Fondu`,
`LeverDeLune`, `Retournement` et `Dechirure`. Pour l'écran du MJ, c'est `DureeFondu` dans `EcranMJ.cs`.
