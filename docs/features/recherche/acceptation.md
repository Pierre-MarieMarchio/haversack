---
type: feature
title: "Recherche : acceptation"
description: Les scénarios qui prouvent que la recherche fait ce qui est demandé, story par story.
---

# Recherche : acceptation

Côté API, `SearchTests` prouve ce que la route trouve et refuse ; les scénarios qui passent par l'écran ont des specs
dans le front pour la vue campagne et pour l'écran d'un document. Les parcours
`src/Web/packages/browser-journeys/journeys/search.spec.ts` et
`src/Web/packages/browser-journeys/journeys/search-failure.spec.ts` jouent au clavier, depuis ces deux écrans, le titre
qui correspond, plus de 20 documents, aucun titre avec la création, et l'échec. Le titre corrigé, c'est
`DocumentRenameTests` qui le prouve côté API, et le parcours
`src/Web/packages/browser-journeys/journeys/rename-document.spec.ts` dans un navigateur, où la recherche affichée est
aussi redemandée. Les repères `@` relient chaque scénario à sa story, à ses [règles](regles.md) et à son cas de recette.

## US-14-01 — Rechercher un document par titre

En tant que MJ, je veux taper une partie d'un titre dans mon espace, afin de retrouver le document sans
parcourir les dossiers.

```gherkin
# language: fr
Fonctionnalité: Rechercher un document par titre

  @US-14-01 @RB-14-01 @RB-14-02 @CR-UC14-01
  Scénario: Le titre correspond
    Étant donné que l'espace ouvert contient le PNJ "Seigneur Varek", en GM_ONLY
    Quand le MJ saisit "Varek" dans la barre de recherche
    Alors "Seigneur Varek" apparaît dans les résultats
    Et le MJ peut ouvrir ce document depuis les résultats

  @US-14-01 @R-SEA-02 @CR-UC14-02
  Scénario: Une partie du titre suffit, sans tenir compte des majuscules
    Étant donné que l'espace ouvert contient la note de session "Note de session 3"
    Quand le MJ saisit "note de session"
    Alors "Note de session 3" apparaît dans les résultats

  @US-14-01 @R-SEA-02
  Scénario: Une majuscule accentuée ne gêne pas
    Étant donné que l'espace ouvert contient le document "Épée de Corâr"
    Quand le MJ saisit "épée"
    Alors "Épée de Corâr" apparaît dans les résultats

  @US-14-01 @R-SEA-02
  Scénario: Les accents ne comptent pas
    Étant donné que l'espace ouvert contient le lieu "Forêt des Cœurs"
    Quand le MJ saisit "foret des coeurs"
    Alors "Forêt des Cœurs" apparaît dans les résultats

  @US-14-01 @R-SEA-03
  Scénario: Un caractère spécial est pris tel quel
    Étant donné que l'espace ouvert contient "Taxe de 10 %" et "Taxe de 10 pièces"
    Quand le MJ saisit "10 %"
    Alors seul "Taxe de 10 %" apparaît dans les résultats

  @US-14-01 @R-SEA-03
  Scénario: L'apostrophe courbe vaut la droite
    Étant donné que l'espace ouvert contient le lieu "L’auberge du Pont"
    Quand le MJ saisit "l'auberge"
    Alors "L’auberge du Pont" apparaît dans les résultats

  @US-14-01 @R-SEA-02
  Scénario: Un document créé avant la recherche se trouve
    Étant donné que le document "Forêt des Cœurs" a été créé avant que la recherche existe
    Quand le MJ saisit "foret"
    Alors "Forêt des Cœurs" apparaît dans les résultats

  @US-14-01 @R-SEA-02
  Scénario: Un titre corrigé se trouve, l'ancien non
    Étant donné que le titre du document "Ancien donjon" a été corrigé en "Tour noire"
    Quand le MJ saisit "tour"
    Alors "Tour noire" apparaît dans les résultats
    Et la saisie "donjon" ne trouve plus ce document

  @US-14-01
  Scénario: Plus de 20 documents correspondent
    Étant donné que 23 titres de l'espace ouvert contiennent "Garde"
    Quand le MJ saisit "Garde"
    Alors les 20 premiers par titre s'affichent
    Et le total affiché est 23
    Et l'écran invite à préciser la recherche

  @US-14-01 @R-SEA-05
  Plan du scénario: L'API refuse un texte vide ou trop long
    Quand une recherche part avec <texte>
    Alors la réponse est 400

    Exemples:
      | texte                      |
      | un texte vide              |
      | un texte de 101 caractères |

  @US-14-01
  Scénario: L'écran n'envoie pas un texte trop long
    Quand le MJ saisit 101 caractères
    Alors l'écran affiche "100 caractères au plus."
    Et aucune recherche ne part

  @US-14-01 @R-SEA-03
  Scénario: Il ne reste rien du texte une fois simplifié
    Quand le MJ saisit "¨"
    Alors la réponse est 400
    Et l'écran affiche "Aucun titre ne correspond" et "Modifiez votre saisie."
    Et il ne propose pas de créer un document

  @US-14-01 @CR-UC14-03
  Scénario: Aucun titre ne correspond
    Étant donné qu'aucun titre de l'espace ouvert ne contient "Dragon rouge"
    Quand le MJ saisit "Dragon rouge"
    Alors un état vide s'affiche
    Et il propose de modifier la recherche ou de créer un document

  @US-14-01 @R-LIB-31
  Scénario: Aucun titre ne correspond dans un espace archivé
    Étant donné un espace archivé dont aucun titre ne contient "Dragon rouge"
    Quand le MJ saisit "Dragon rouge"
    Alors l'état vide propose de modifier la recherche
    Et il ne propose pas de créer un document

  @US-14-01 @RB-14-03 @R-SEA-07 @CR-UC14-04 @CR-TRANS-07
  Scénario: Un joueur ne trouve pas un document caché
    Étant donné que l'espace contient "Plan secret" en GM_ONLY et "Plan de la ville" en PUBLIC
    Quand un joueur de l'espace saisit "plan"
    Alors "Plan de la ville" est son seul résultat
    Et le total affiché est 1

  @US-14-01 @RB-14-03 @CR-TRANS-07
  Scénario: Un joueur trouve sa fiche, pas celle d'un autre
    Étant donné que la fiche "Lyra la Rôdeuse", en GM_ONLY, est associée à Lucas
    Et que la fiche "Lyrandar", en GM_ONLY, est associée à un autre joueur
    Quand Lucas saisit "Lyra"
    Alors "Lyra la Rôdeuse" est son seul résultat

  @US-14-01 @R-SEA-06 @CR-TRANS-07
  Scénario: Le MJ ne trouve pas un document privé de joueur
    Étant donné qu'un joueur est l'auteur de "Soupçons sur Varek", en PLAYER_PRIVATE
    Quand le MJ saisit "Varek"
    Alors "Soupçons sur Varek" n'est ni dans les résultats, ni dans le total

  @US-14-01 @RB-14-04 @CR-UC14-05
  Scénario: Une note d'une session passée se retrouve
    Étant donné qu'une session terminée contient la note "Révélation faction Corbeau"
    Quand le MJ saisit "Corbeau"
    Alors "Révélation faction Corbeau" apparaît dans les résultats

  @US-14-01 @R-SEA-04
  Scénario: Un document en corbeille ne se trouve pas
    Étant donné que le document "Ancien donjon" est en corbeille
    Quand le MJ saisit "donjon"
    Alors "Ancien donjon" n'apparaît pas dans les résultats

  @US-14-01 @RB-14-01
  Scénario: Un autre espace du MJ n'est pas fouillé
    Étant donné que le MJ possède deux espaces, et que "Varek" n'est que dans le second
    Quand il saisit "Varek" dans le premier
    Alors l'état vide s'affiche

  @US-14-01 @R-SEA-01
  Scénario: Le texte d'un document n'est pas fouillé
    Étant donné que le document "Chapitre 2" contient "Varek" dans son texte, pas dans son titre
    Quand le MJ saisit "Varek"
    Alors "Chapitre 2" n'apparaît pas dans les résultats

  @US-14-01 @R-SEA-05
  Scénario: Effacer la saisie
    Étant donné que des résultats sont affichés
    Quand le MJ efface le texte
    Alors la zone de résultats se ferme
    Et aucune recherche ne part

  @US-14-01 @CR-UC14-13
  Scénario: La recherche échoue
    Étant donné que la recherche ne peut pas aboutir
    Quand le MJ ou un joueur lance une recherche
    Alors un message d'erreur s'affiche
    Et il propose de passer par les dossiers ou les documents affichés
```

## US-14-02 — Filtrer les résultats par type

En tant que MJ, je veux ne garder qu'un type de document, afin de réduire vite la liste.

```gherkin
# language: fr
Fonctionnalité: Filtrer les résultats par type

  @US-14-02 @RB-14-05 @CR-UC14-06
  Scénario: Garder les PNJ
    Étant donné que la recherche "Varek" rend le PNJ "Seigneur Varek" et la scène "Confrontation Varek"
    Quand le MJ choisit le type "PNJ"
    Alors seul "Seigneur Varek" reste dans les résultats

  @US-14-02 @RB-14-05 @CR-UC14-07
  Scénario: Le filtre ne laisse rien
    Étant donné que la recherche "donjon" rend des résultats, mais aucun PNJ
    Quand le MJ choisit le type "PNJ"
    Alors un état vide s'affiche
    Et il propose de retirer le filtre

  @US-14-02 @CR-UC14-08
  Scénario: Retirer le filtre
    Étant donné que le type "PNJ" est choisi
    Quand le MJ retire ce filtre
    Alors les résultats de tous les types réapparaissent

  @US-14-02 @RB-14-06
  Scénario: Les types proposés sont ceux de l'espace
    Étant donné que l'espace ouvert a les huit types fournis
    Quand le MJ ouvre le filtre de type
    Alors le filtre propose ces types
    Et il ne propose aucun type d'un autre espace

  @US-14-02 @R-LIB-58
  Scénario: Un joueur n'a pas de filtre par type
    Étant donné que la recherche "Varek" rend à un joueur un PNJ et une scène, tous deux PUBLIC
    Quand il lit ses résultats
    Alors ils sont regroupés par type
    Et aucun filtre n'est proposé

  @US-14-02 @R-SEA-09
  Scénario: Un document sans type reste trouvable
    Étant donné que le document "Pacte de Corâr" n'a pas de type
    Quand le MJ saisit "Corâr"
    Alors "Pacte de Corâr" apparaît dans le groupe "Sans type"
```

## US-14-03 — Rechercher depuis la vue session

En tant que MJ, je veux chercher un document sans quitter la session, afin de garder le rythme de la
partie.

```gherkin
# language: fr
Fonctionnalité: Rechercher depuis la vue session

  Contexte:
    Étant donné qu'une session est en cours dans l'espace

  @US-14-03 @RB-14-08 @CR-UC14-09
  Plan du scénario: Les documents de la session viennent en tête
    Étant donné que "Seigneur Varek" est <lien>
    Et que "Varek le marchand" n'a aucun lien avec la session
    Quand le MJ saisit "Varek" depuis la vue session
    Alors "Seigneur Varek" précède "Varek le marchand"

    Exemples:
      | lien                                     |
      | épinglé dans la session                  |
      | une note de cette session                |
      | le scénario associé à la session         |
      | un document que relie le scénario associé |

  @US-14-03 @R-SEA-10
  Scénario: Un document épinglé qui ne correspond pas n'apparaît pas
    Étant donné que "Auberge du Pont" est épinglé dans la session
    Quand le MJ saisit "Varek" depuis la vue session
    Alors "Auberge du Pont" n'apparaît pas dans les résultats

  @US-14-03 @RB-14-07 @CR-UC14-10
  Scénario: Le document s'ouvre à côté de la session
    Étant donné que le MJ a saisi "Corbeau" depuis la vue session
    Quand il choisit "Faction des Corbeaux"
    Alors le document s'ouvre dans le panneau latéral
    Et la vue session reste active

  @US-14-03 @RB-14-07 @CR-UC14-11
  Scénario: Fermer le panneau
    Étant donné que le panneau latéral de recherche est ouvert
    Quand le MJ le ferme
    Alors la vue session est telle qu'il l'avait laissée

  @US-14-03 @RB-14-09 @CR-UC14-12 @CR-TRANS-07
  Scénario: Un joueur cherche pendant la session
    Étant donné que "Document privé MJ" est en GM_ONLY et épinglé dans la session
    Quand un joueur saisit "Document" pendant la session
    Alors "Document privé MJ" n'apparaît pas dans ses résultats

  @US-14-03 @RB-14-08
  Scénario: L'ordre ne dit pas au joueur ce qui est épinglé
    Étant donné que les notes "Corbeau A" et "Corbeau B" sont PUBLIC, et que seule "Corbeau B" est épinglée
    Quand un joueur saisit "Corbeau" pendant la session
    Alors "Corbeau A" vient avant "Corbeau B"
    Et rien dans la réponse ne dit que "Corbeau B" est épinglée

  @US-14-03 @RB-14-10
  Scénario: Les résultats arrivent par pages
    Étant donné que plus de documents correspondent qu'une page n'en contient
    Quand le MJ lance la recherche
    Alors la première page s'affiche, avec les numéros des pages
    Quand il choisit la page 2
    Alors la page 2 remplace la première
    Et aucun document de la première page n'y figure
```

## Accès direct par identifiant

Chaque cas est un test d'intégration. Un `404` se compare en entier avec celui d'un espace absent.

```gherkin
# language: fr
Fonctionnalité: Refuser une recherche hors de son accès

  @US-14-01 @R-SEA-08 @CR-TRANS-07
  Plan du scénario: Chercher dans un espace sans y avoir accès
    Étant donné un appelant dans la situation "<situation>"
    Quand il lance une recherche dans l'espace
    Alors la réponse est 404, identique à celle d'un espace absent

    Exemples:
      | situation                        |
      | jamais membre de l'espace        |
      | membre retiré                    |
      | invité révoqué                   |
      | invité dont l'accès est expiré   |
      | membre d'un espace en corbeille  |

  @US-14-03 @RB-14-01 @CR-TRANS-07
  Scénario: Désigner la session d'un autre espace
    Étant donné une session qui appartient à un autre espace
    Quand le MJ lance une recherche dans son espace en désignant cette session
    Alors la réponse est 404
    Et elle ne dit rien de cette session

  @US-14-03 @R-SEA-08 @CR-TRANS-07
  Scénario: Un invité désigne une autre session que la sienne
    Étant donné un invité d'une session, et une autre session du même espace
    Quand il lance une recherche en désignant cette autre session
    Alors la réponse est 404
    Et elle ne dit rien de cette session

  @US-14-03 @RB-14-08
  Scénario: Un joueur membre désigne une session
    Étant donné un joueur membre, et une session où un document PUBLIC est épinglé
    Quand il lance une recherche en désignant cette session
    Alors il reçoit la même réponse que sans la désigner
```
