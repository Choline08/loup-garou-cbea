# Étape 12 : annuler, encarts du matin et vraie fin de partie

## Ce qui change

**Règles**

- L'Ange gagne s'il est désigné au premier vote, même si sa carte Idiot lui évite de perdre une carte.
- Avec l'option « Personne n'est éliminé » en cas d'égalité, il n'y a plus de maire ni d'élection.
- CBEA : si les loups et la potion de mort visent le même joueur, il perd ses deux vies la même nuit. La protection
  du Salvateur annule toujours les deux attaques. Si la Sorcière sauve d'abord ce joueur, il ne perd qu'une carte.
- Juge bègue : il est appelé en dernier la première nuit, pour montrer son signe au MJ. S'il le refait pendant un vote,
  touche **Le Juge bègue a fait son signe**. Les nuits suivantes, il n'est plus appelé.

**Écran du MJ**

- En bas du **Déroulé**, un bouton **Annuler la dernière action** dit ce qu'il va défaire. Il faut le toucher deux
  fois. On peut remonter action par action, jusqu'au début de la partie.
- Au lever du jour, trois encarts : bleu pour ce qui s'est passé la nuit (pour toi seul), ocre pour ce que tu
  révèles au village, vert pour la journée. Les deux premiers se replient quand la journée avance ; touche leur
  titre pour les rouvrir.
- Le texte à dire au village ne donne plus la cause des pertes. La cause est dans l'encart bleu, ou sur une ligne
  « Pour toi seul ».
- À la fin, toutes les cartes sont affichées, avec un bouton **Montrer la fin aux joueurs**.
- Avant le réveil, dès qu'un amoureux perd une carte, l'autre est sélectionné avec lui. Touche l'un ou l'autre pour
  corriger : ils changent ensemble.
- L'application te dit « tu » partout.

**Écran du joueur**

- Une pastille **!** apparaît sur **Mes notes** après chaque annonce, chez tous les joueurs en même temps.
- Quand le MJ montre la fin, le vainqueur et les cartes de tout le monde s'affichent.

**Ajouts après l'essai du 28 décembre**

- MJ, onglet **Cartes** : trois cartes par ligne au lieu de deux. Touche une image pour lire le détail du rôle.
- Joueur : un voile sombre couvre l'écran tant que la première nuit n'a pas commencé. Pour l'éclaircir ou le
  foncer, change `Voile` (0 : aucun, 1 : noir) dans `Ecran/AffichageJoueur.cs`.
- MJ : une icône à côté du code de la salle le copie, aussi dans Safari.
- Partout : les couleurs prévues reviennent (le noir sortait gris et le rouge sortait rose).
- Joueur : la carte se retourne dès que le doigt se pose.
- Partout : un appui reçu deux fois par le téléphone ne compte qu'une fois (cartes, « + » et « − », encarts, votes…).

## Mettre à jour

1. Dans Unity, arrête le mode **Play**.
2. Décompresse le ZIP, copie son dossier `LoupGarou` dans le dossier `Assets` de ton projet et réponds
   **Remplacer les fichiers**. Ne supprime pas l'ancien dossier.
3. Reviens dans Unity et attends la fin de l'importation.
4. Publie de nouveau la version Web : le MJ et les joueurs doivent avoir la même version.

## Vérifier, sans téléphone

1. Lance **Play**, choisis **Je suis le MJ**, puis **Options** et **Remplir avec une partie d'essai**.
2. Dans **Options**, laisse **Personne n'est éliminé**, puis distribue et joue la première nuit.
3. Au réveil, regarde les trois encarts. Aucun maire n'est demandé.
4. Valide un vote, puis touche deux fois **Annuler la dernière action** : la carte est rendue et le vote est à refaire.
