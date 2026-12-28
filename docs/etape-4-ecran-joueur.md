# Étape 4 : les cartes sur le téléphone des joueurs

Dès que le MJ distribue, chaque joueur voit ses cartes **face cachée** sur son téléphone. Il touche
une carte pour la révéler et la retouche pour la cacher.

## 1. Copier le nouveau code

1. Télécharge le ZIP de la branche et décompresse-le.
2. Copie `Assets/LoupGarou` dans le dossier `Assets` de ton projet, et réponds **Remplacer les
   fichiers**. Ne supprime pas l'ancien dossier.
3. Reviens dans Unity et attends la fin de la compilation. Il n'y a rien à ajouter dans la scène.
4. Ferme l'ancienne application Windows, puis refais **File > Build Profiles > Build And Run**.
   L'ancienne application ne peut pas entrer dans une salle ouverte avec le nouveau code.

## 2. Tester

1. Dans l'éditeur : **Play**, **Je suis le MJ**, **Ouvrir la salle**.
2. Dans l'application Windows : **Je suis un joueur**, le code, un pseudo.
3. Dans l'éditeur : **Remplir avec une partie d'essai**, puis **Distribuer les cartes au hasard et
   commencer**.

| Ce que fait le MJ | Ce que montre l'écran du joueur |
| --- | --- |
| Distribue les cartes | Deux cartes cachées (une en classique). Toucher révèle, retoucher cache. |
| Commence la nuit | « Le village dort », écran noir, sans carte |
| Confirme le réveil | Les cartes reviennent, **cachées**. Une carte perdue reste visible, marquée « PERDUE ». |
| Clique sur « Débats terminés : afficher « Vote en cours »… » | « Vote en cours », jusqu'au résultat |

## 3. Le bouton « Mes notes »

Il existe chez tous les joueurs, pour ne rien trahir. Il s'ouvre et se referme d'une touche.
L'application remplit les notes toute seule, à partir du premier matin :

- pour chaque joueur concerné : son amoureux, sa sœur, son mentor (et s'il est devenu Loup-Garou) ;
- Sorcière : potions utilisées ou encore disponibles ;
- Salvateur et Gourgandine : le joueur choisi la nuit précédente, interdit la nuit suivante ;
- Corbeau : le joueur désigné cette nuit ;
- Juge bègue : second vote déjà demandé ou non ;
- Voyante : les cartes qu'elle a vues, nuit par nuit.

## Bon à savoir

- Les cartes se recachent toutes seules la nuit, et quand le téléphone se verrouille ou change
  d'application.
- Après une coupure, le joueur retrouve ses cartes, cachées.
- Le vote secret depuis les téléphones est expliqué dans [etape-7-vote-secret.md](etape-7-vote-secret.md).
