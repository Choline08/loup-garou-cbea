# Étape 11 : des cartes plus nettes

## Ce qui change

- Les images personnelles (dossier `CartesPerso`) passent de 512 à 1024 pixels de côté, redessinées plus
  finement à partir du recueil. Elles ne sont pas dans le dépôt : elles sont dans le ZIP des fichiers du projet.
- Le dos des cartes et la carte Maire sont eux aussi en 1024 pixels.
- `Assets/LoupGarou/Editor/ReglagesDesCartes.cs` règle toute seule l'importation des cartes dans Unity. Il n'y a
  rien à régler à la main.

## Mettre à jour

1. Dans Unity, arrête le mode **Play**.
2. Décompresse le ZIP, copie son dossier `LoupGarou` dans le dossier `Assets` de ton projet et réponds
   **Remplacer les fichiers**. Ne supprime pas l'ancien dossier.
3. Reviens dans Unity et attends la fin de l'importation. Elle est plus longue que d'habitude, une seule fois.

## Vérifier

1. Dans la fenêtre **Project**, ouvre `Assets/LoupGarou/Ecran/Resources/LoupGarou/CartesPerso` et clique sur
   **soeur**. Dans l'**Inspector**, **Generate Mipmaps** est coché, et l'aperçu tout en bas indique **1024x1024**.
2. Si ce n'est pas le cas, fais un clic droit sur le dossier `CartesPerso`, puis **Reimport**.
3. Appuie sur **Play** et ouvre une carte : les contours sont nets.
4. Refais la version Web pour voir le résultat sur iPhone.
