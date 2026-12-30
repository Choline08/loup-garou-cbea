# Étape 15 : Ancien, Loup blanc, Renard et Fossoyeur

Règles validées par Coline le 30 décembre 2026. En classique, ce sont les mêmes, avec une seule vie.

| Rôle | En CBEA | Ce que fait l'application |
| --- | --- | --- |
| Ancien | Race, village | La première attaque des loups ne lui retire rien. Si le village le tue, il meurt du premier coup et tous les villageois perdent leurs pouvoirs. |
| Loup blanc | Race, solitaire | Il joue avec les loups. Les nuits 2, 4, 6…, il peut attaquer un autre loup. Il gagne s'il est le dernier en jeu. |
| Renard | Pouvoir | Chaque nuit, après la Voyante, il désigne un joueur : l'application dit s'il y a un loup parmi ce joueur et ses deux voisins. |
| Fossoyeur | Pouvoir | Une fois par partie, dès la 2e nuit et en tout premier, il déterre un Pouvoir perdu et le garde jusqu'à la fin. |

## Les cas particuliers

**Ancien**

- Protégé par le Salvateur ou sauvé par la Sorcière, il garde sa résistance. Une tentative d'infection l'utilise et échoue.
- Seul le MJ sait qu'il a résisté.
- « Le village » : un vote, la potion de mort ou le tir du Chasseur. Il meurt du premier coup : en CBEA, il perd ses deux
  cartes à la fois (correction de Coline). Les loups et la mort de son amoureux ne punissent personne.
- Punition : tous les joueurs qui ne sont pas des loups à ce moment-là perdent leur Pouvoir jusqu'à la fin. Les loups gardent
  le leur, Pouvoir déterré compris. Les cartes éteintes restent des vies. Les races (sœurs, Enfant sauvage…) ne changent pas.

**Loup blanc**

- Le Salvateur et la potion de vie arrêtent son attaque. S'il y a deux victimes, la Sorcière n'en sauve qu'une.
- Son attaque et la potion de mort sur le même joueur : deux cartes perdues.
- Tant qu'il est en jeu, ni le village ni les loups ne gagnent. Amoureux, il gagne à deux.
- L'application prévient, sans bloquer, s'il y a moins de 9 joueurs ou moins de deux autres loups.

**Renard**

- S'il n'y a aucun loup, il perd son flair. Le MJ le réveille encore, pour la forme.
- Il ne se compte pas lui-même. Bloqué par la Gourgandine ou s'il passe son tour, il garde son flair.

**Fossoyeur**

- Il peut attendre. S'il perd sa carte avant, il ne déterre rien.
- Il prend le Pouvoir tel quel : une potion utilisée le reste. Cupidon et le Voleur ne se déterrent pas.

## Choix faits en codant, à confirmer

- Une carte Chasseur ou Chevalier perdue en même temps que l'Ancien fait encore effet ; ensuite, plus rien. La blessure
  du Chevalier et la marque du Corbeau déjà posées restent.
- Les loups et la potion de mort touchent l'Ancien la même nuit : l'attaque des loups passe d'abord. S'il ne lui restait
  qu'une carte, ce sont eux qui le tuent, sans punition.
- Le Salvateur arrête toujours la potion de mort. Un Ancien qui a le Pouvoir Idiot du village survit à son premier vote.
- Punition : le Loup blanc compte comme un loup et garde son Pouvoir ; l'Ange perd le sien. Devenir loup après ne le rend pas.
- Les joueurs punis sont encore réveillés, pour la forme : sinon, la table saurait quels pouvoirs restent aux loups.
- L'attaque du Loup blanc compte comme une attaque des loups pour le Chevalier.
- Les loups et le Loup blanc attaquent le même joueur : une seule carte perdue.
- Le MJ appelle « le Fossoyeur », et non le nom du Pouvoir déterré, pour que la table ne devine pas lequel c'est.
- L'immunité de l'Idiot ne sert qu'une fois par partie, même déterrée.
- Le Renard et le Fossoyeur retrouvent leurs informations dans « Mes notes ».

## Mettre à jour

1. Dans Unity, arrête le mode **Play**.
2. Décompresse le ZIP, copie son dossier `LoupGarou` dans le dossier `Assets` de ton projet et réponds
   **Remplacer les fichiers**. Ne supprime pas l'ancien dossier.
3. Reviens dans Unity et attends la fin de l'importation.
4. Publie de nouveau la version Web : le MJ et les joueurs doivent avoir la même version.

## Vérifier, sans téléphone

1. Lance **Play**, choisis **Je suis le MJ**, puis **Options** et **Remplir avec une partie d'essai**.
2. Dans **Cartes**, remplace 1 Villageois par l'Ancien et l'autre par le Loup blanc, puis ajoute le Renard et le
   Fossoyeur. L'application prévient que le Loup blanc se joue plutôt à 9 : c'est normal.
3. Les Pouvoirs sont tirés au hasard : si le Renard ou le Fossoyeur reste hors jeu, retire deux autres Pouvoirs.
4. Nuit 1 : les loups attaquent l'Ancien. Au réveil, il ne perd rien et toi seul vois pourquoi.
5. Fais perdre un Pouvoir par un vote. Nuit 2 : le Fossoyeur est appelé en premier, et le Loup blanc après les loups.
