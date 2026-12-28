# Étape 3 : connecter les joueurs par code, pas à pas

Le MJ ouvre une salle et reçoit un **code**. Les joueurs entrent ce code et un **pseudo**, sans
compte. Leurs pseudos arrivent tout seuls dans la préparation de la partie.

Cette étape ne montre pas encore les cartes aux joueurs : leur écran affiche seulement la salle
d'attente. L'écran joueur complet est l'étape 4.

Fais les parties 1 à 4 **dans l'ordre** : si le code est copié avant les paquets, Unity affiche des
lignes rouges (elles disparaissent une fois les paquets installés).

---

## 1. Installer les deux paquets réseau (une seule fois)

1. Ouvre ton projet dans Unity.
2. Menu **Window > Package Management > Package Manager**.
3. En haut à gauche de cette fenêtre, clique sur **+**, puis sur **Install package by name…**.
4. Dans **Name**, colle `com.unity.netcode.gameobjects`. Laisse **Version** vide. Clique sur **Install**
   et attends la fin.
5. Recommence avec `com.unity.services.multiplayer`.
6. Si Unity propose de redémarrer l'éditeur ou de mettre des scripts à jour, accepte.

## 2. Relier le projet à Unity Cloud (une seule fois)

C'est Unity Cloud qui fournit le code et fait passer les messages entre les téléphones.

1. Menu **Edit > Project Settings**, puis **Services** dans la colonne de gauche.
2. Choisis **Use an existing cloud project**.
3. Choisis ton organisation, puis le projet **Loup-Garou** que tu as déjà créé.
4. Clique sur **Link Unity project to cloud project**.
5. Le nom du projet et un **Unity Project ID** s'affichent : c'est relié.

## 3. Copier le nouveau code

1. Sur GitHub, télécharge le ZIP (bouton vert **Code > Download ZIP**) de la branche indiquée dans la
   pull request, ou de `main` une fois la pull request fusionnée. Décompresse-le.
2. Copie le dossier `Assets/LoupGarou` du ZIP dans le dossier `Assets` de ton projet, et réponds
   **Remplacer les fichiers**. **Ne supprime pas** l'ancien dossier avant : Unity perdrait le lien
   entre l'objet `MJ` et son script.
3. Reviens dans Unity et attends la fin de la compilation. La **Console** ne doit contenir aucune
   ligne rouge. Sinon, envoie-moi une capture.

## 4. Ajouter l'écran d'accueil

1. Dans **Hierarchy**, clique sur l'objet `MJ` (celui qui porte déjà `EcranMJ`).
2. Dans l'**Inspector**, clique sur **Add Component**, tape `EcranAccueil` et clique sur le résultat.
   Garde `EcranMJ` : l'accueil le lance quand on choisit « Je suis le MJ ».
3. Enregistre avec **Ctrl + S**.

Il n'y a pas de NetworkManager à ajouter : le code le crée tout seul.

## 5. Tester avec deux fenêtres sur ton PC

L'éditeur joue le MJ, et une vraie application Windows joue un joueur.

1. Menu **File > Build Profiles**. Choisis **Windows** à gauche (clique sur **Switch Profile** si le
   bouton est là).
2. Vérifie que `SampleScene` est dans la liste des scènes. Sinon : **Open Scene List**, puis
   **Add Open Scenes**.
3. Clique sur **Build And Run**, crée un dossier `Build` **à côté** du dossier `Assets` (pas dedans)
   et choisis-le. L'application s'ouvre. **Alt + Tab** permet de revenir à Unity.
4. Dans l'éditeur, clique sur **▶ Play**, puis **Je suis le MJ**, puis **Ouvrir la salle**. Un code
   s'affiche.
5. Dans l'application Windows, clique sur **Je suis un joueur**, entre le code et un pseudo, puis
   **Rejoindre**.

N'ouvre pas l'application Windows deux fois : les deux fenêtres seraient vues comme la même
personne. Pour un second joueur, utilise un téléphone.

Chaque fois que tu copies une nouvelle version du code, refais **Build And Run** : l'application
Windows garde l'ancien code tant qu'elle n'est pas reconstruite.

### Si le joueur n'arrive pas à entrer

L'écran du joueur dit ce qu'il attend, et s'arrête avec un message au bout d'une minute environ :

| Dernière ligne affichée | Ce qui coince |
| --- | --- |
| Connexion aux services Unity… | Internet, ou le lien avec Unity Cloud (partie 2) |
| Recherche de la partie… | Le code, ou les services Unity |
| Partie trouvée. Liaison avec l'appareil du MJ… | Les deux appareils n'arrivent pas à se parler |
| Le MJ te fait entrer… | L'application du MJ ne répond pas, ou n'a pas la même version |

Côté MJ, regarde la ligne sous le code : elle doit dire **Relais Unity : connecté**. Sinon, le réseau
ou un pare-feu bloque le relais : essaie avec le partage de connexion de ton téléphone.

Pour m'aider à corriger, envoie-moi la dernière ligne affichée côté joueur, la ligne sous le code
côté MJ, et les lignes rouges ou jaunes de la **Console**.

### Erreur « AnalyticsContainer has been destroyed »

Elle vient du paquet **Analytics** de Unity (statistiques d'utilisation), dont le jeu ne se sert pas.
Il peut garder en mémoire un objet du lancement précédent et bloquer l'ouverture de la salle.

1. Arrête le mode Play.
2. Menu **Window > Package Management > Package Manager**, puis **In Project** à gauche.
3. Clique sur **Analytics**, puis sur **Remove**, et attends la fin de la compilation.

### Ce que tu peux vérifier

- Le pseudo apparaît dans la liste du MJ, avec « connecté ».
- **Pseudo déjà pris** : ajoute « Bruno » à la main côté MJ, puis essaie d'entrer avec « bruno ».
- **Mauvais code** : un message en français s'affiche.
- **Coupure** : ferme l'application Windows. Le joueur passe « déconnecté » (cela peut prendre
  une trentaine de secondes) et garde sa place. Rouvre-la avec le même code : il la retrouve.
- **Partie lancée** : le bouton **Remplir avec une partie d'essai** complète la table avec des joueurs
  fictifs. Une fois les cartes distribuées, l'écran du joueur dit que la partie a commencé.
- **Hors ligne** : sans ouvrir de salle, l'écran du MJ marche comme à l'étape 2.

## 6. Tester avec un téléphone Android (quand tu veux)

1. Il faut le module **Android Build Support** : Unity Hub > **Installs** > roue dentée de ta version >
   **Add modules**.
2. Sur le téléphone : Paramètres > À propos > appuie 7 fois sur **Numéro de build**, puis active
   **Débogage USB** dans les options pour les développeurs. Branche-le au PC et accepte la demande.
3. Dans Unity : **File > Build Profiles > Android > Switch Profile**, puis **Build And Run**.

## Bon à savoir

- **Si l'appareil du MJ perd la connexion**, tous les joueurs sont coupés. La partie reste en mémoire
  tant que l'application du MJ n'est pas fermée : il rouvre une salle, donne le **nouveau** code, et
  chacun retrouve sa place. Pendant une partie, le MJ évite donc de changer d'application.
- **Un joueur change de téléphone** : le MJ clique sur **Autoriser un autre téléphone** à côté de son
  nom (onglet Joueurs), puis le joueur entre avec le même pseudo. Sans cet accord, connaître le
  pseudo de quelqu'un ne permet pas de prendre sa place.
