# Étape 10 : des écrans adaptés aux téléphones

## Ce qui change

**Joueurs**

- Toucher l'écran ne sélectionne plus la page.
- Pendant la partie, tout s'affiche à l'horizontale. Safari ne permet pas à une page de tourner l'écran :
  si l'iPhone est debout ou si sa rotation est verrouillée, le jeu se dessine donc lui-même couché, et il
  suffit de tourner le téléphone.
- Les cartes occupent les trois quarts de l'écran, le panneau de droite un quart. Toucher une carte la
  retourne sur place, sans changer sa taille. Retoucher la cache. Une carte perdue se déchire,
  puis reste visible, entièrement grise.

**MJ**

- Textes et boutons plus grands. Le réglage **A− / A+** est dans le **Menu** et reste en mémoire.
- Les onglets sont sur une bande rouge, pour ne pas les confondre avec les boutons des joueurs.
- La préparation a trois onglets : **Joueurs**, **Cartes** et **Options**. Le bouton pour commencer, ou ce
  qui manque, reste visible en bas.
- Les cartes sont des vignettes avec **−**, **+** et **(i)**. Le (i) ouvre le détail du rôle. Pendant la
  partie, toucher l'image d'une carte ouvre le même détail.
- **Menu > Retour à l'accueil** ramène à « Joueur ou MJ » à tout moment. La partie est gardée et les
  joueurs restent connectés : **Reprendre ma partie de MJ** la rouvre. Choisir « Je suis un joueur » demande
  d'abord une confirmation, car cela ferme la salle.

## Mettre à jour

1. Télécharge le ZIP du code et décompresse-le.
2. Copie `Assets/LoupGarou` dans le dossier `Assets` de ton projet et réponds **Remplacer les fichiers**.
   Ne supprime pas l'ancien dossier.
3. Ouvre Unity et vérifie que la **Console** n'a aucune ligne rouge.
4. Publie de nouveau, en suivant « Mettre à jour le jeu publié » dans [le guide iPhone](etape-9-iphone.md).

## À essayer

Dans Unity, la fenêtre **Game** permet de choisir une taille d'écran debout ou couchée, en haut à gauche.
Puis sur l'iPhone :

1. Joueur : touche l'écran partout, longtemps, plusieurs fois. Rien ne doit se sélectionner.
2. Joueur : retourne une carte, téléphone couché, avec puis sans le verrouillage de la rotation.
3. MJ : dans **Cartes**, fais défiler la page en partant d'un bouton **+**. La quantité ne doit pas changer.
4. MJ : pendant une partie, **Menu > Retour à l'accueil**, puis **Reprendre ma partie de MJ**. Les joueurs
   doivent être restés connectés.
