# Étape 2 : tester l'écran MJ dans Unity, pas à pas

Cette étape fait tourner l'écran du MJ **hors ligne**, sur un seul appareil (ton ordinateur,
dans l'éditeur Unity). Pas encore de réseau ni d'écran joueur : ce sera l'étape 3.

L'interface est volontairement très simple (boutons gris de Unity). Elle sert à vérifier que
le déroulé d'une partie est juste. Les vrais visuels viendront à la dernière étape.

---

## 1. Installer Unity (une seule fois)

1. Télécharge **Unity Hub** sur <https://unity.com/download> et installe-le.
2. Ouvre Unity Hub et connecte-toi (un compte Unity gratuit suffit).
3. Dans la colonne de gauche, clique sur **Installs**, puis sur **Install Editor** (en haut à droite).
4. Choisis la dernière version **Unity 6 … LTS** (la mention « LTS » veut dire version stable).
5. À l'écran des modules, tu peux cocher **Android Build Support** et **iOS Build Support**
   pour plus tard. Ce n'est pas nécessaire pour cette étape.
6. Clique sur **Install** et attends la fin du téléchargement (cela peut prendre un moment).

## 2. Créer le projet Unity (une seule fois)

1. Dans Unity Hub, clique sur **Projects** à gauche, puis sur **New project** en haut à droite.
2. Vérifie en haut que la version choisie est bien ta version Unity 6 LTS.
3. Choisis le modèle **Universal 2D**.
4. À droite, dans **Project name**, écris `LoupGarouCBEA`. Choisis où le ranger sur ton ordinateur.
5. Clique sur **Create project**. Unity s'ouvre (la première ouverture est longue).

Tu arrives dans l'éditeur. Les zones importantes :

- **Hierarchy** (à gauche) : les objets de la scène.
- **Project** (en bas) : les fichiers du projet, dont le dossier `Assets`.
- **Inspector** (à droite) : les réglages de l'objet sélectionné.
- **Console** : les messages et les erreurs. Si tu ne la vois pas, menu **Window > General > Console**.
- Le bouton **▶ (Play)** en haut, au centre : il lance le jeu dans l'onglet **Game**.

## 3. Copier le code dans le projet

1. Sur GitHub, ouvre le dépôt `Choline08/loup-garou-cbea` (branche indiquée dans la pull request,
   ou `main` une fois la pull request fusionnée).
2. Clique sur le bouton vert **Code**, puis **Download ZIP**. Décompresse le fichier.
3. Dans le dossier décompressé, ouvre `Assets` : il contient un dossier `LoupGarou`.
4. Dans Unity, fenêtre **Project**, fais un clic droit sur le dossier **Assets**, puis
   **Show in Explorer** (Windows) ou **Reveal in Finder** (Mac). Le dossier `Assets` du projet s'ouvre.
5. Copie le dossier `LoupGarou` (celui de l'étape 3) **dans** ce dossier `Assets`.
6. Reviens dans Unity. Une petite roue tourne en bas à droite : Unity compile le code. Attends qu'elle s'arrête.
7. Regarde la **Console** : il ne doit y avoir **aucune ligne rouge**. S'il y en a, fais une capture
   d'écran et envoie-la-moi.

Dans la fenêtre **Project**, tu verras `Assets/LoupGarou` avec trois dossiers : `Moteur` (les règles),
`MJ` (le guide du MJ) et `Ecran` (l'affichage). Unity crée des fichiers `.meta` à côté de chaque
fichier : c'est normal, ne les supprime pas.

À chaque nouvelle version du code, tu refais les points 1 à 6 en choisissant **Remplacer les
fichiers**. Ne supprime pas l'ancien dossier : Unity perdrait le lien entre la scène et ses scripts.

## 4. Mettre l'écran MJ dans la scène

1. En bas, dans **Project**, ouvre le dossier `Assets/Scenes` et double-clique sur `SampleScene`
   (elle est souvent déjà ouverte).
2. Dans **Hierarchy**, fais un clic droit dans le vide, puis **Create Empty**. Un objet
   `GameObject` apparaît.
3. Clique dessus, appuie sur **F2** (ou clic droit > **Rename**) et nomme-le `MJ`.
4. Avec `MJ` sélectionné, dans l'**Inspector**, clique sur **Add Component**, tape `EcranMJ`
   et clique sur le résultat.
5. Enregistre la scène : **Ctrl + S** (Windows) ou **Cmd + S** (Mac).

## 5. Lancer et tester

1. En haut de l'onglet **Game**, ouvre la liste des tailles d'écran (souvent « Free Aspect »)
   et choisis une taille de téléphone en portrait, par exemple **1080x1920 Portrait**.
   Si l'option n'existe pas, clique sur **+** en bas de la liste pour l'ajouter.
2. Clique sur **▶ Play**.
3. Si le texte est trop petit, utilise les boutons **A+** et **A−** en haut à droite de l'écran.
4. Pour arrêter, reclique sur **▶**. Attention : ce que tu modifies dans l'Inspector pendant le
   mode Play est annulé à l'arrêt (c'est normal dans Unity).

### Ce que tu peux tester

- **Préparer une partie** : choisir la variante, ajouter les joueurs dans l'ordre où ils sont
  assis, choisir les cartes et les options de vote. Les problèmes (pas assez de cartes Race…)
  s'affichent en rouge. Le bouton **Remplir avec une partie d'essai** prépare 8 joueurs pour
  aller vite (ce n'est pas une composition conseillée).
- **Distribution** : l'application tire les cartes au hasard et te montre qui a quoi.
- **Nuit** : les rôles sont appelés un par un dans l'ordre de réveil. Tu sélectionnes la cible
  désignée du doigt, puis **Valider**. Un rôle bloqué par la Gourgandine est appelé quand même,
  avec la consigne de lui dire qu'il ne peut pas agir. La Voyante : l'application te dit quelle
  carte lui montrer.
- **Réveil** : l'application propose les pertes de la nuit. Tu peux cocher ou décocher avant
  de confirmer.
- **Jour** : tir du Chasseur, transmission de la carte Maire, élection du maire après la
  1re nuit, vote du village (physique, ou bulletin par bulletin si tu as choisi « vote dans
  l'application »), second vote du Juge bègue.
- **Onglet Joueurs** : tout ce que voit le MJ (cartes cachées et perdues, vies, camp, maire,
  amoureux, mentor, potions…) et les boutons de **correction** pour retirer ou rendre une carte.
- **Onglet Journal** : l'historique de la partie, le plus récent en haut.
- **Fin** : la victoire s'affiche ; tu peux continuer quand même pour corriger une erreur.

Note tout ce qui te paraît faux ou peu clair : c'est le but de cette étape.
