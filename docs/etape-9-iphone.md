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

1. Menu **File > Build Profiles**, puis **Add Build Profile**.
2. Choisis **Web**, puis la version **Mobile** et **Release**, et ajoute-la. Un profil **Web - Mobile -
   Release** apparaît dans la liste de gauche.
3. Clique dessus, puis sur **Switch Profile**. L'attente peut être longue la première fois.
4. Vérifie que `SampleScene` est dans la liste des scènes. Sinon : **Open Scene List**, puis **Add
   Open Scenes**.
5. Clique sur **Build And Run**. Crée un dossier `BuildWeb` **à côté** du dossier `Assets`, pas dedans,
   et choisis-le. La première fabrication est longue, c'est normal.
6. Le jeu s'ouvre dans le navigateur de ton PC. Vérifie que l'accueil s'affiche.

## 4. Publier avec Unity Play

1. Dans **Build Profiles**, garde le profil Web choisi et clique sur **Publish to Play**, puis sur
   **Publish**. Unity utilise ton compte Unity. Le jeu doit peser moins de 1 Go.
2. Une page Unity Play s'ouvre dans ton navigateur. Mets un titre et une courte description.
3. Active l'option qui dit que le jeu se joue aussi sur **mobile**.
4. Visibilité : choisis **Unlisted** et mets un **mot de passe**. Le jeu n'apparaît alors ni dans la
   recherche ni dans les catégories. Ne choisis pas **Public** : la page contient les images de tes
   cartes. Avec **Private**, toi seule pourrais l'ouvrir.
5. Enregistre, puis garde l'adresse de la page et le mot de passe.

## 5. Jouer

1. Sur le PC, dans Unity : **▶ Play**, **Je suis le MJ**, **Ouvrir la salle**. Attends **Relais
   Unity : connecté**.
2. Sur l'iPhone, ouvre l'adresse dans **Safari**, entre le mot de passe et lance le jeu.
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

### Si le joueur reste bloqué sur « Liaison avec l'appareil du MJ… »

Lors de notre contrôle du 28 décembre 2026, les pages de jeu de Unity Play ne limitaient pas les
adresses qu'un jeu peut joindre. Si la liaison bloque quand même :

1. Garde Unity en **▶ Play** avec la salle ouverte.
2. Sur le PC, ouvre la page Unity Play du jeu et essaie d'entrer comme joueur. Si ça bloque aussi,
   appuie sur **F12**, puis sur l'onglet **Console**, et envoie une capture.
3. Si la capture parle de **Content Security Policy**, la page en est la cause : passe par itch.io.

## En secours : itch.io

1. Ouvre le dossier `BuildWeb`. Sélectionne **tout ce qu'il contient** (pas le dossier lui-même), clic
   droit, puis **Compresser dans un fichier ZIP**.
2. Crée un compte gratuit sur [itch.io](https://itch.io), puis clique sur **Create new project**.
3. **Title** : le nom que tu veux. **Kind of project** : **HTML**. **Pricing** : **No payments**.
4. **Uploads** : envoie le ZIP, puis coche **This file will be played in the browser**.
5. **Embed options** : coche **Mobile friendly**.
6. **Visibility & access** : choisis **Restricted** et mets un **mot de passe**.
7. Enregistre, puis refais la partie 5 avec cette adresse.

## Mettre à jour le jeu publié

1. Refais la partie 2 avec le nouveau ZIP, puis attends la fin de la compilation dans Unity.
2. **File > Build Profiles**, profil **Web - Mobile - Release**, puis **Build And Run** dans le même
   dossier `BuildWeb`. Sans cette étape, Unity Play recevrait l'ancienne version.
3. Vérifie le changement dans la page qui s'ouvre sur ton PC.
4. Clique sur **Publish to Play**, choisis **Update existing game** et ton jeu, puis **Publish**.
   L'adresse reste la même.
5. Vérifie que la visibilité est toujours **Unlisted** avec ton mot de passe, puis enregistre.
6. Sur chaque téléphone, ferme l'onglet du jeu et rouvre l'adresse.

## Bon à savoir

- Si Safari recharge la page et oublie le téléphone, le MJ clique sur **Autoriser un autre téléphone**
  à côté du pseudo, puis le joueur entre de nouveau avec le même pseudo.
- Le bouton **Copier le code** n'existe pas dans la version Web : le MJ dicte le code.
- Pour refaire une application Windows, choisis de nouveau **Windows** dans **Build Profiles**.
