# Étape 9 : essayer l'application sur iPhone, sans Mac

Unity fabrique une **version Web** du jeu sur ton PC. On la dépose sur une page privée, protégée par
un mot de passe, et l'iPhone l'ouvre dans **Safari**. C'est gratuit, et rien ne s'installe sur le
téléphone.

Pour ce premier essai, le MJ reste dans Unity sur ton PC, et l'iPhone joue un joueur.

## 1. Ajouter le module Web (une seule fois)

1. Enregistre ta scène et ferme Unity.
2. Dans **Unity Hub > Installs**, clique sur la roue dentée de ta version, puis sur **Add modules**.
3. Coche **Web Build Support**, puis **Install**.

## 2. Copier le nouveau code

1. Télécharge le ZIP du code et décompresse-le.
2. Copie `Assets/LoupGarou` dans le dossier `Assets` de ton projet et réponds **Remplacer les
   fichiers**. Ne supprime pas l'ancien dossier.
3. Ouvre Unity. La **Console** ne doit contenir aucune ligne rouge.

## 3. Fabriquer la version Web

1. Menu **File > Build Profiles**. Choisis **Web** à gauche, puis **Switch Platform** (ou **Switch
   Profile**). L'attente peut être longue la première fois.
2. Vérifie que `SampleScene` est dans la liste des scènes.
3. Clique sur **Build**. Crée un dossier `BuildWeb` **à côté** du dossier `Assets`, pas dedans, et
   choisis-le. La première fabrication est longue, c'est normal.
4. Ouvre `BuildWeb`. Il contient `index.html` et des dossiers.
5. Sélectionne **tout ce qu'il y a dans** `BuildWeb` (pas le dossier lui-même), clic droit, puis
   **Compresser dans un fichier ZIP**.

## 4. Déposer le jeu sur une page privée

1. Crée un compte gratuit sur [itch.io](https://itch.io).
2. Dans ton tableau de bord, clique sur **Create new project**.
3. **Title** : le nom que tu veux. **Kind of project** : **HTML**.
4. **Pricing** : **No payments**.
5. **Uploads** : envoie le ZIP, puis coche **This file will be played in the browser**.
6. **Embed options** : coche **Mobile friendly**, et choisis **Portrait** si l'orientation est proposée.
7. **Visibility & access** : choisis **Restricted** et mets un **mot de passe**. Ne choisis pas
   **Public** : la page contient les images de tes cartes.
8. Enregistre. Garde l'adresse de la page et le mot de passe.

## 5. Jouer

1. Sur le PC, dans Unity : **▶ Play**, **Je suis le MJ**, **Ouvrir la salle**. Attends **Relais
   Unity : connecté**.
2. Sur l'iPhone, ouvre la page dans **Safari**, entre le mot de passe et lance le jeu.
3. **Je suis un joueur**, puis touche le champ du code : le clavier doit s'ouvrir. Entre le code et
   un pseudo, puis **Rejoindre**.
4. Avec un second iPhone, recommence avec un autre pseudo.

### À regarder pendant l'essai

- La taille des textes et des boutons.
- Le clavier sur les deux champs.
- Les cartes : toucher pour révéler, retoucher pour cacher.
- Verrouille puis rouvre l'iPhone : les cartes doivent être recachées et le joueur doit revenir.
- L'écran reste-t-il allumé ? Sinon, règle **Réglages > Luminosité et affichage > Verrouillage
  automatique** sur **Jamais** le temps de la partie.

Si quelque chose bloque, envoie une capture de l'iPhone et la dernière ligne affichée.

## Bon à savoir

- À chaque nouvelle version du code, refais les parties 2 et 3, puis remplace le ZIP sur la page.
- Si Safari recharge la page et oublie le téléphone, le MJ clique sur **Autoriser un autre téléphone**
  à côté du pseudo, puis le joueur entre de nouveau avec le même pseudo.
- Le bouton **Copier le code** n'existe pas dans la version Web : le MJ dicte le code.
- Pour refaire une application Windows, choisis de nouveau **Windows** dans **Build Profiles**.
