# Étape 5 : les visuels

## 1. Copier la nouvelle version

1. Dans Unity, arrête le mode **Play**.
2. Télécharge le ZIP de la branche et décompresse-le.
3. Copie son dossier `Assets/LoupGarou` dans le dossier `Assets` de ton projet, et réponds
   **Remplacer les fichiers**. Ne supprime pas l'ancien dossier.
4. Reviens dans Unity et attends la fin de l'importation des images et des polices.
   Il n'y a rien à ajouter dans la scène.

## 2. Vérifier

1. Appuie sur **Play** : l'accueil est rouge, avec la lune et le village.
2. **Je suis le MJ** : fond noir, boutons bruns, action attendue en orange. Chaque carte de la
   préparation a sa petite image.
3. Refais **File > Build Profiles > Build And Run** pour voir l'écran du joueur dans
   l'application Windows : cartes cachées, cartes révélées, puis « Le village dort » la nuit.

Si l'aspect est tout gris, les images n'ont pas été copiées : vérifie que le dossier
`Assets/LoupGarou/Ecran/Resources/LoupGarou` existe dans Unity.

## 3. Mettre tes propres images (facultatif)

Une image placée dans `Assets/LoupGarou/Ecran/Resources/LoupGarou/CartesPerso` remplace celle de
l'application si elle porte le même nom (par exemple `loup-garou.jpg`, `voyante.png`). Les noms sont ceux
du dossier `Cartes`. Une image `logo.png` placée dans `Resources/LoupGarou` remplace le titre de l'accueil.
Pour revenir aux dessins de l'application, supprime le dossier `CartesPerso`.

Ces fichiers sont exclus du dépôt GitHub : ils restent sur ton ordinateur et dans les applications que tu
fabriques.
