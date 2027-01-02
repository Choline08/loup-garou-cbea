# Étape 20 : ce que le MJ dit, ce qu'il fait sans le dire

Textes validés par Coline le 31 décembre 2026.

- **En normal** : la phrase que le MJ lit à voix haute. Elle ne contient jamais un pseudo ni une information secrète.
- **En italique, en ocre** : ce qu'il fait ou garde pour lui (qui est réveillé, quoi saisir, quel geste faire).

## Ce qui change

- Un rôle bloqué, puni par la mort de l'Ancien ou réveillé pour la forme entend les mêmes phrases que d'habitude. Le MJ
  fait « non » de la tête : la table ne devine rien.
- L'Infecte père des loups est appelé chaque nuit après les loups, même si son pouvoir est utilisé, si la victime est un
  loup ou si les loups n'ont désigné personne.
- Les loups se rendorment une seule fois : après l'Infecte père des loups, et avant que le Grand méchant loup agisse seul.
- La Sorcière entend toujours ses deux questions, même si une potion a déjà servi.

Les textes sont dans `Assets/LoupGarou/MJ/TextesDuReveil.cs`. Pour en changer un, modifie la phrase entre guillemets :
`Demander` et `Dire` sont lus à voix haute, `Faire` est en italique.

## Essai

1. Dans Unity, arrête le mode **Play**, copie le dossier `LoupGarou` du ZIP dans `Assets` et réponds
   **Remplacer les fichiers**. Ne supprime pas l'ancien dossier.
2. Attends la fin de l'importation, puis lance **Play** : **Je suis le MJ**, **Options**, **Remplir avec une partie d'essai**.
3. Distribue et joue la première nuit : chaque réveil montre les deux sortes de texte.
4. Avec la Gourgandine, bloque la Sorcière : ses phrases ne changent pas, et l'italique te dit de faire non de la tête.

## Corrigé au passage

Si un Chasseur est éliminé alors qu'il ne reste plus aucun autre joueur en jeu, l'application attendait un tir impossible.
Elle affiche maintenant la fin de la partie.
