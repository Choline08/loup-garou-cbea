# Loup-Garou CBEA

Application Unity du Loup-Garou, variante classique et variante CBEA.

## Étape 1 : le moteur de règles

Le dossier `Moteur/` contient toutes les règles du jeu en C# pur, sans Unity ni réseau.
Le dossier `Tests/` vérifie chaque règle et chaque cas de la FAQ du PDF.

| Fichier | Contenu |
| --- | --- |
| `Moteur/Cartes.cs` | Les cartes (nom, Race ou Pouvoir, camp, ordre de réveil, texte) |
| `Moteur/Joueur.cs` | Un joueur, ses cartes et ses vies |
| `Moteur/Partie.cs` | L'état de la partie : pertes de cartes, amoureux, Chasseur, maire, vote, journal, corrections du MJ |
| `Moteur/Nuit.cs` | Une nuit : ordre de réveil, choix de chaque rôle, résolution de l'aube |
| `Moteur/Vote.cs` | Le vote dans l'application (Corbeau, égalité) |
| `Moteur/ElectionMaire.cs` | L'élection du maire (revote, tirage au sort) |
| `Moteur/Victoire.cs` | Les conditions de victoire |
| `Moteur/Distribution.cs` | La distribution aléatoire des cartes |

Les arbitrages de Coline (questions Q1 à Q16 de la « Fiche des règles du moteur ») sont
testés dans `Tests/ReponsesColineTests.cs`.

## Lancer les tests

Avec le SDK .NET 8 installé :

```
dotnet test
```

Plus tard, le dossier `Moteur/` sera copié dans le projet Unity, et les tests passeront dans
le Test Runner de Unity (ils utilisent NUnit, comme Unity).
