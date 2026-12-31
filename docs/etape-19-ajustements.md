# Étape 19 : journal, Fossoyeur, voile et distribution

Demandes de Coline du 31 décembre 2026.

## Ce qui change

- **Journal** : un encart bleu par nuit, un encart ocre par jour, le plus récent en haut. Un joueur qui n'a plus aucune
  carte y apparaît en rouge et en gras, avec son nom et ses rôles.
- **Voile noir** pendant la consultation des cartes : 80 % au lieu de 60 %.
- **Distribution** : les cartes en trop sont tirées au hasard, puis écartées. Il y a toujours au moins un loup
  (Loup-garou, Grand méchant loup ou Infecte père des loups). L'onglet **Joueurs** du MJ montre les cartes écartées.
- **Images** : elles ne sont pas dans le dépôt, seulement dans le ZIP.

## Le Fossoyeur : un seul réveil, deux questions

À partir de la 2e nuit, le MJ le réveille une fois, en tout premier, et pose toujours les deux questions :

1. « Souhaites-tu prendre un pouvoir cette nuit ? » Il répond par un geste. S'il dit oui, il choisit sur son téléphone,
   ou le MJ saisit son choix.
2. « Souhaites-tu utiliser ton pouvoir ? » Le MJ lit en petit le pouvoir récupéré et le geste à mimer, sans le nommer.

- Il garde un seul Pouvoir jusqu'à la fin de la partie. Il s'en sert à ce réveil, y compris la nuit où il le prend : le
  rôle déterré n'est plus appelé ensuite.
- Sans pouvoir, ou puni par la mort de l'Ancien, il entend quand même les deux questions.
- Sorcière : potion de mort seulement, si elle n'a pas déjà servi.

## Choix faits en codant, à confirmer

- Avec le Voleur aussi, les cartes en trop sont écartées : le Voleur peut donc ne pas être distribué. Ses 2 cartes de
  côté ne changent pas, et une carte écartée ne lui est jamais proposée. Avant, il fallait le nombre exact.
- Une Sœur n'est jamais distribuée seule quand les deux ont été choisies et que d'autres cartes peuvent la remplacer.
- La Gourgandine passe après le Fossoyeur : ce qu'il a déjà fait cette nuit-là reste valable. Un Pouvoir qui agit tout
  seul est bloqué comme avant.
- Le Chien-loup et le Loup blanc ne comptent pas comme le loup garanti.

## Essai sur iPhone

1. Remplace les fichiers dans Unity, puis republie la version Web.
2. Choisis plus de cartes que de joueurs : le texte « seront tirées au hasard » apparaît. Lance la partie.
3. Nuit 2 : les deux questions du Fossoyeur s'affichent, même sans pouvoir à prendre.
4. Élimine un joueur : son nom est en rouge dans l'onglet **Journal**.
