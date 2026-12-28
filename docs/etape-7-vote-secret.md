# Étape 7 : le vote secret sur téléphone

## 1. Copier la nouvelle version

1. Dans Unity, arrête le mode **Play**.
2. Télécharge le ZIP de la branche et décompresse-le.
3. Copie son dossier `Assets/LoupGarou` dans le dossier `Assets` de ton projet, et réponds
   **Remplacer les fichiers**. Ne supprime pas l'ancien dossier.
4. Reviens dans Unity et attends la fin de l'importation. Il n'y a rien à ajouter dans la scène.
5. Ferme l'ancienne application Windows, puis refais **File > Build Profiles > Build And Run**.
   L'ancienne application ne peut pas entrer dans une salle ouverte avec le nouveau code.

## 2. Les options, en début de partie

Dans **Options**, choisis **Vote dans l'application**. Deux réglages apparaissent :

| Réglage | Choix de départ | Autre choix |
| --- | --- | --- |
| Abstention | **Permise** : les joueurs ont un bouton « Je m'abstiens » | **Interdite** : le bouton n'existe pas |
| Nombre de voix | **Visible par le MJ seul** | **Montré aux joueurs**, une fois le résultat validé par le MJ |

Ils valent pour le vote du village et pour l'élection du maire.

## 3. Tester

Il faut au moins un joueur connecté (l'application Windows) et le MJ dans l'éditeur. Remplis avec la
partie d'essai, choisis **Vote dans l'application** et **Montré aux joueurs**, puis passe la première nuit.

| Ce que tu fais | Ce que tu dois voir |
| --- | --- |
| MJ : **Débats terminés : ouvrir le vote** | Joueur : la liste « Qui sera maire ? », avec son propre nom |
| Joueur : touche un nom, puis **Confirmer mon vote** | Joueur : « Ton vote est enregistré », sans le nom. MJ : le nombre de bulletins augmente |
| Joueur : **Modifier**, un autre nom, **Confirmer** | MJ : le nombre de bulletins ne change pas |
| MJ : touche le nom d'un joueur sans téléphone, puis son choix | MJ : le nombre de bulletins augmente |
| MJ : **Clore le vote** | Joueur : la liste disparaît. MJ : le résultat |
| MJ : **Valider l'élection** | Joueur : le nombre de voix s'affiche. Une touche le ferme |
| MJ : ouvre le vote du village | Joueur : « Qui veux-tu éliminer ? », sans son propre nom |

## Bon à savoir

- Une fois confirmé, le nom choisi n'est plus affiché ni gardé sur le téléphone.
- Le MJ voit qui a voté, puis le nombre de voix. Le détail « qui a voté quoi » reste caché derrière un
  bouton, pour que personne ne le lise par-dessus son épaule.
- Les 2 voix du Corbeau sont ajoutées automatiquement.
- Si tout le monde s'abstient, personne n'est éliminé, sauf le joueur désigné par le Corbeau.
- Le MJ peut clore sans attendre tout le monde : les bulletins manquants ne comptent pas. Il peut aussi
  **rouvrir le vote** tant qu'il n'a pas validé.
- Après une coupure, le joueur retrouve le vote en cours et son bulletin est gardé.
