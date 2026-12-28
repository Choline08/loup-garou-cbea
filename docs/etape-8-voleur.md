# Étape 8 : le Voleur choisit sur son téléphone

## 1. Copier la nouvelle version

1. Dans Unity, arrête le mode **Play**.
2. Télécharge le ZIP de la branche et décompresse-le.
3. Copie son dossier `Assets/LoupGarou` dans le dossier `Assets` de ton projet, et réponds
   **Remplacer les fichiers**. Ne supprime pas l'ancien dossier.
4. Reviens dans Unity et attends la fin de l'importation. Il n'y a rien à ajouter dans la scène.
5. Ferme l'ancienne application Windows, puis refais **File > Build Profiles > Build And Run**.
   L'ancienne application ne peut pas entrer dans une salle ouverte avec le nouveau code.

## 2. Tester

Fais entrer un joueur dans la salle (l'application Windows), remplis avec la partie d'essai, puis ajoute
la carte **Voleur** dans la liste des Pouvoirs. Lance la partie et regarde qui a le Voleur : les cartes
sont distribuées au hasard, donc si ce n'est pas le joueur connecté, choisis **Nouvelle partie…** et relance.

| Ce que tu fais | Ce que tu dois voir |
| --- | --- |
| MJ : commence la première nuit | Tous les joueurs : « Le village dort », Voleur compris |
| MJ : **Envoyer les cartes sur son téléphone** | Voleur : les cartes Pouvoir hors jeu. Les autres : rien ne change |
| Voleur : touche une carte, puis **Confirmer mon choix** | Voleur : « Le MJ a ton choix ». MJ : « … veut prendre la carte … » |
| MJ : **Valider l'échange** | MJ : le rôle suivant. Voleur : « Le village dort » |
| MJ : termine la nuit | Voleur : au matin, sa carte Pouvoir est la carte volée |

## Bon à savoir

- Les cartes n'arrivent que lorsque le MJ appuie sur le bouton : un écran qui s'allumerait pendant que
  le village ferme les yeux trahirait le Voleur.
- Le Voleur peut aussi toucher **Garder ma carte Voleur**.
- Rien n'est échangé avant la validation du MJ, qui peut aussi **faire rechoisir le Voleur**.
- Si le Voleur n'a pas de téléphone, ou s'il perd la connexion, le MJ saisit le choix comme avant.
- Variante CBEA : seules les cartes Pouvoir hors jeu sont proposées. Variante classique : toutes les cartes hors jeu.
