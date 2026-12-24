---
type: feature
title: "Bibliothèque : acceptation"
description: Les scénarios qui prouvent que documents, scénarios, dossiers et visibilité se comportent comme prévu.
---

# Bibliothèque : acceptation

Six scénarios d'US-04-01 sont des tests : « Un document sans titre est refusé » (`DocumentTests`,
`DocumentFieldTests` et le parcours `src/Web/packages/browser-journeys/journeys/create-document-refusal.spec.ts`), « Un
titre sans contenu est un brouillon valide » (`DocumentFieldTests`), « La place d'un bloc est son rang dans le
document » (`DocumentContentSaveTests`), « Un document trop lourd n'est pas enregistré » (`DocumentContentSaveTests` et
le parcours `src/Web/packages/browser-journeys/journeys/write-document-refusal.spec.ts`), « Le document s'enregistre
sans action du MJ » (`src/Web/apps/App/src/app/pages/document/components/document-writing/document-writing.spec.ts` et
le parcours `src/Web/packages/browser-journeys/journeys/write-document.spec.ts`) et « Quitter le document enregistre la
dernière saisie » (`src/Web/apps/App/src/app/app.document-routes.spec.ts` et le parcours
`src/Web/packages/browser-journeys/journeys/leave-document.spec.ts`). « Créer un document avec un titre seul » l'est en partie : le parcours
`src/Web/packages/browser-journeys/journeys/create-document.spec.ts` le crée, et
`src/Web/apps/App/src/app/pages/document/document.spec.ts` tient que l'éditeur s'ouvre. Des dossiers de départ d'un
espace partagé, `FolderFieldTests` tient les noms et leur ordre, et le parcours
`src/Web/packages/browser-journeys/journeys/create-space.spec.ts` que « Non classés », vide, n'est pas affiché. Les
quatre scénarios qui corrigent un titre le sont aussi : `DocumentRenameTests` tient ce qu'en fait l'API,
`src/Web/apps/App/src/app/pages/document/document.spec.ts` et
`src/Web/apps/App/src/app/features/library/stores/document-writing.store.spec.ts` ce qu'en fait l'écran, et les parcours
`src/Web/packages/browser-journeys/journeys/rename-document.spec.ts` et
`src/Web/packages/browser-journeys/journeys/rename-document-refusal.spec.ts` les jouent dans un navigateur. Les autres
scénarios ne sont pas encore des tests. Chacun porte sa story, ses [règles](regles.md) et son cas de recette. Les
scénarios du partage pendant une séance (UC-08) sont dans la feature sessions. Ceux d'UC-13 et de US-04-06 attendent
[après le MVP](besoin.md#après-le-mvp).

## UC-03 — Structurer un scénario

### US-03-01 — Créer un scénario dans un espace

En tant que MJ, je veux créer un scénario dans mon espace, afin de disposer d'un document de préparation
rattaché à cet espace.

```gherkin
@US-03-01 @RB-03-01 @RB-03-02 @CR-UC03-01
Scénario: Créer un scénario avec un titre seul
  Étant donné que le MJ est dans le dossier Scénarios de son espace
  Quand il crée un scénario en saisissant uniquement un titre
  Alors le scénario est créé
  Et il apparaît dans la liste des scénarios de l'espace

@US-03-01 @RB-03-01 @R-LIB-44 @CR-UC03-02
Scénario: Le titre est le seul champ obligatoire
  Étant donné que le MJ est dans le formulaire de création de scénario
  Quand il valide avec un titre
  Alors le scénario est créé sans erreur et l'éditeur s'ouvre
  Et le résumé, le contexte et l'objectif narratif y sont vides, sans être réclamés

@US-03-01 @RB-03-02 @CR-UC03-03
Scénario: Un scénario improvisé est utilisable aussitôt
  Étant donné que le MJ crée un scénario avec un titre seul
  Quand la création est confirmée
  Alors le scénario s'ouvre et se modifie sans autre réglage

@US-03-01 @R-LIB-41
Scénario: Un scénario créé sans dossier va avec les scénarios
  Étant donné un espace dont le dossier "Actes" a le type par défaut scénario
  Quand le MJ crée un scénario depuis l'accueil de l'espace, sans choisir de dossier
  Alors le scénario se trouve dans "Actes"
  Et il va dans "Non classés" si aucun dossier n'a ce type par défaut

@US-03-01 @RB-03-01 @R-LIB-01 @CR-UC03-21
Scénario: Un scénario sans titre est refusé
  Étant donné que le MJ est dans le formulaire de création de scénario
  Quand il valide sans titre
  Alors la création est refusée
  Et un message indique que le titre est obligatoire
```

### US-03-02 — Ajouter et ordonner des scènes dans un scénario

En tant que MJ, je veux ajouter des scènes à mon scénario et les ordonner, afin de structurer ma séance en
étapes distinctes.

```gherkin
@US-03-02 @RB-03-03 @R-LIB-16 @CR-UC03-04
Scénario: Ajouter une scène à un scénario existant
  Étant donné que le MJ est dans l'éditeur d'un scénario
  Quand il ajoute une scène en donnant son titre
  Alors une nouvelle scène est créée et liée au scénario
  Et elle apparaît à la place attendue

@US-03-02 @RB-03-03 @CR-UC03-05
Scénario: Les scènes respectent leur ordre
  Étant donné un scénario avec plusieurs scènes ordonnées
  Quand le MJ ouvre le scénario
  Alors les scènes s'affichent dans cet ordre

@US-03-02 @RB-03-03
Scénario: Déplacer une scène
  Étant donné un scénario avec les scènes "Arrivée", "La Forge" et "Confrontation"
  Quand le MJ fait monter "Confrontation" d'une place
  Alors les scènes sont, dans l'ordre, "Arrivée", "Confrontation" et "La Forge"
  Et cet ordre est le même à la prochaine ouverture

@US-03-02 @CR-UC03-06
Scénario: Modifier le titre et le contenu d'une scène
  Étant donné que le MJ est dans l'éditeur d'une scène
  Quand il modifie son titre et son contenu
  Alors les modifications sont enregistrées et visibles depuis le scénario

@US-03-02 @RB-03-04 @CR-UC03-07
Scénario: Retirer une scène du scénario
  Étant donné un scénario contenant une scène
  Quand le MJ retire cette scène du scénario
  Alors le lien entre le scénario et la scène est supprimé
  Et la scène existe toujours dans l'espace

@US-03-02 @RB-03-05 @CR-UC03-08
Scénario: Un scénario peut n'avoir aucune scène
  Étant donné un scénario sans aucune scène
  Quand le MJ ouvre ce scénario
  Alors il est valide et modifiable
```

### US-03-03 — Écrire un scénario libre sans découpage en scènes

En tant que MJ, je veux écrire mon scénario d'un seul tenant, sans scènes, afin de préparer librement sans
contrainte de structure.

```gherkin
@US-03-03 @RB-03-06 @CR-UC03-09
Scénario: Écrire un scénario sans scènes
  Étant donné que le MJ a créé un scénario
  Quand il écrit dans les blocs du scénario sans ajouter de scène
  Alors le scénario est valide et accessible dans l'espace

@US-03-03 @RB-03-07 @CR-UC03-10
Scénario: Ajouter des scènes après coup
  Étant donné un scénario sans scène qui contient déjà du texte
  Quand le MJ y ajoute des scènes
  Alors les scènes sont ajoutées
  Et le texte existant n'a pas changé
```

### US-03-04 — Distinguer le contenu privé du contenu partageable dans une scène

En tant que MJ, je veux ajouter des révélations pour les joueurs à une scène sans y mêler ce qui reste privé MJ,
afin de préparer le contenu partageable depuis l'éditeur de scène.

```gherkin
@US-03-04 @RB-03-09 @R-LIB-15 @CR-UC03-11
Scénario: Ajouter une révélation depuis l'éditeur de scène
  Étant donné que le MJ modifie une scène de son scénario
  Quand il choisit "Ajouter une révélation" et donne son titre
  Alors un document de type REVEAL, lié à la scène et GM_ONLY, est créé
  Et il apparaît dans la section "Révélations joueurs"
  Et le MJ peut y écrire ce qui est destiné aux joueurs

@US-03-04 @RB-03-08 @RB-03-09 @CR-UC03-12
Scénario: Le privé et le partageable restent séparés
  Étant donné une scène GM_ONLY qui contient ce que le MJ garde pour lui
  Et une révélation liée à cette scène, partagée avec les joueurs
  Quand un joueur consulte les documents de l'espace
  Alors il voit la révélation
  Et il ne voit ni la scène, ni son titre, ni le lien qui les relie
```

### US-03-05 — Lier des documents existants à un scénario ou une scène

En tant que MJ, je veux lier des PNJ, des lieux ou des notes existants à mon scénario ou à une scène, afin de
centraliser les références sans dupliquer le contenu.

```gherkin
@US-03-05 @R-LIB-18 @CR-UC03-13
Scénario: Lier un document existant à un scénario
  Étant donné que le MJ est dans l'éditeur d'un scénario
  Quand il cherche un document de l'espace et le choisit
  Alors ce document apparaît dans les documents liés du scénario

@US-03-05 @R-LIB-18 @CR-UC03-14
Scénario: Lier un document existant à une scène
  Étant donné que le MJ est dans l'éditeur d'une scène
  Quand il cherche un document de l'espace et le choisit
  Alors ce document apparaît dans les documents liés de la scène

@US-03-05 @R-LIB-16 @RB-03-04
Scénario: Une scène partagée entre deux scénarios
  Étant donné une scène "La Forge" du scénario "Acte 1"
  Et que le MJ la lie aussi au scénario "Acte 2"
  Quand il la retire de "Acte 1"
  Alors "La Forge" reste une scène de "Acte 2"

@US-03-05 @R-LIB-19 @CR-UC03-15
Scénario: Retirer un lien sans supprimer le document cité
  Étant donné un scénario lié à un PNJ
  Quand le MJ retire ce lien depuis l'éditeur
  Alors le lien est supprimé
  Et le PNJ reste accessible dans l'espace
```

### US-03-06 — Gérer le statut d'un scénario

En tant que MJ, je veux donner un statut à mon scénario (brouillon, prêt, joué, archivé), afin de suivre
l'état de ma préparation.

La liste des scénarios et son filtre sont dans la [navigation par dossiers](ecrans.md#navigation-par-dossiers), pour
tout dossier dont le type par défaut est scénario.

```gherkin
@US-03-06 @RB-03-10 @CR-UC03-17
Scénario: Choisir le statut d'un scénario
  Étant donné que le MJ a ouvert un scénario
  Quand il choisit un statut parmi brouillon, prêt, joué et archivé
  Alors le statut est enregistré et visible dans la liste des scénarios

@US-03-06 @RB-03-11 @CR-UC03-18
Scénario: Un scénario commence en brouillon
  Étant donné que le MJ crée un scénario sans choisir de statut
  Quand le scénario est créé
  Alors son statut est "brouillon"

@US-03-06 @RB-03-10 @CR-UC03-19
Scénario: Filtrer les scénarios par statut
  Étant donné que le MJ consulte la liste des scénarios de son espace
  Quand il filtre sur le statut "prêt"
  Alors seuls les scénarios prêts sont affichés

@US-03-06 @R-LIB-52
Scénario: Un dossier de scénarios montre les statuts
  Étant donné le dossier "Actes", dont le type par défaut est scénario
  Et un scénario "prêt" et un scénario "brouillon" dans ce dossier
  Quand le MJ ouvre ce dossier
  Alors chaque ligne montre le statut du scénario
  Et un filtre par statut est proposé

@US-03-06 @R-LIB-52
Scénario: Le nom du dossier ne suffit pas
  Étant donné un dossier nommé "Scénarios", sans type par défaut
  Quand le MJ l'ouvre
  Alors aucun statut ni filtre par statut n'est affiché

@US-03-06 @R-LIB-52
Scénario: Aucun scénario n'a le statut choisi
  Étant donné un dossier dont le type par défaut est scénario, et dont tous les scénarios sont en "brouillon"
  Quand le MJ filtre sur le statut "joué"
  Alors la liste dit qu'aucun scénario n'a ce statut
  Et elle propose de retirer le filtre
```

### US-03-07 — Créer un document depuis l'éditeur de scénario

En tant que MJ, je veux créer un PNJ ou une note depuis l'éditeur de mon scénario, afin de capturer un élément
sans quitter ma préparation.

```gherkin
@US-03-07 @RB-03-12 @RB-03-13 @R-LIB-44 @CR-UC03-20
Scénario: Créer un PNJ depuis l'éditeur
  Étant donné que le MJ est dans l'éditeur d'un scénario ou d'une scène
  Et que le dossier Personnages a le type par défaut PNJ
  Quand il crée un PNJ depuis l'éditeur
  Alors le PNJ est créé et lié au scénario ou à la scène en cours
  Et le MJ est toujours dans l'éditeur du scénario
  Et il se trouve dans le dossier Personnages

@US-03-07 @RB-03-13
Scénario: Créer un document dont aucun dossier ne porte le type
  Étant donné un scénario rangé dans le dossier Scénarios
  Et qu'aucun dossier n'a le type par défaut lieu
  Quand le MJ crée un lieu depuis l'éditeur du scénario
  Alors le lieu se trouve dans le dossier Scénarios

@US-03-07 @R-LIB-57 @RB-03-12
Plan du scénario: Créer une note depuis l'éditeur
  Étant donné un scénario rangé dans le dossier Scénarios, dans un espace <espace>
  Quand le MJ crée une note depuis l'éditeur du scénario
  Alors la note est liée au scénario
  Et elle se trouve dans <dossier>

  Exemples:
    | espace                                           | dossier        |
    | dont le dossier Notes a été renommé "Rumeurs"    | "Rumeurs"      |
    | dont le dossier Notes a été supprimé             | "Non classés"  |
```

## UC-04 — Gérer les documents d'un espace

### US-04-01 — Créer et modifier un document d'espace

En tant que MJ, je veux créer un document dans mon espace, y écrire librement en blocs et le modifier à tout
moment, afin de représenter mes éléments sans structure imposée.

```gherkin
@US-04-01 @RB-04-01 @RB-04-04 @R-LIB-01 @R-LIB-44 @CR-UC04-03 @CR-TRANS-05
Scénario: Créer un document avec un titre seul
  Étant donné que le MJ est dans la bibliothèque, un dossier ou un raccourci de création
  Quand il demande un nouveau document et saisit son titre dans le formulaire
  Alors le document est créé, sans type, sans propriété et sans tag
  Et sa visibilité est GM_ONLY
  Et l'éditeur s'ouvre sur ce document

@US-04-01 @R-LIB-01 @CR-UC04-19
Scénario: Un document sans titre est refusé
  Étant donné que le MJ crée un document
  Quand il valide avec un titre vide ou fait d'espaces
  Alors la création est refusée
  Et un message indique que le titre est obligatoire

@US-04-01 @R-LIB-01 @CR-UC04-19
Scénario: Un titre sans contenu est un brouillon valide
  Étant donné que le MJ saisit un titre sans ajouter de bloc
  Quand il enregistre
  Alors le document est créé

@US-04-01 @RB-04-04 @RB-04-05 @CR-UC04-04
Scénario: Changer le type garde le contenu
  Étant donné un document sans type qui contient trois blocs
  Quand le MJ lui donne le type PNJ, puis retire ce type
  Alors le document contient toujours les trois mêmes blocs

@US-04-01 @RB-04-05 @CR-UC04-05
Scénario: Modifier un document existant
  Étant donné un scénario existant
  Quand le MJ modifie son titre, ses blocs, ses propriétés et ses tags
  Alors les modifications sont enregistrées sur le même document

@US-04-01 @R-LIB-01 @R-LIB-49
Scénario: Corriger un titre et le retrouver
  Étant donné le document "Le gadre", ouvert dans l'éditeur depuis son dossier, en ligne
  Quand le MJ corrige son titre en "Le garde", puis sort du champ
  Alors son titre est enregistré
  Et la liste de son dossier montre "Le garde", et non "Le gadre"

@US-04-01 @R-LIB-01
Plan du scénario: Un titre corrigé vide, fait d'espaces ou trop long est refusé
  Étant donné le document "Le garde", ouvert dans l'éditeur
  Quand le MJ remplace son titre par <titre>
  Alors la correction est refusée, et un message sous le champ dit pourquoi
  Et le titre enregistré reste "Le garde"
  Et le texte qu'il écrit ensuite s'enregistre

  Exemples:
    | titre                      |
    | un titre vide              |
    | des espaces                |
    | un titre de 501 caractères |

@US-04-01 @R-LIB-04
Scénario: Une propriété inconnue du type est refusée
  Étant donné un document de type SCENARIO
  Quand une écriture lui donne une propriété que ce type ne connaît pas
  Alors l'écriture est refusée
  Et le document n'a pas changé

@US-04-01 @R-LIB-05
Scénario: Un type fourni ne change pas
  Étant donné le type fourni PNJ
  Quand une requête tente de le modifier ou de le supprimer
  Alors elle est refusée
  Et le type PNJ n'a pas changé

@US-04-01 @R-LIB-45
Scénario: Un document trop lourd n'est pas enregistré
  Étant donné un document ouvert dans l'éditeur
  Quand le MJ y colle un texte qui porte le document à plus de 1 Mio
  Alors l'enregistrement est refusé, avec un message qui donne la limite
  Et tout le texte reste à l'écran
  Et la version déjà enregistrée n'a pas changé

@US-04-01 @R-LIB-47
Scénario: La place d'un bloc est son rang dans le document
  Étant donné un document qui contient deux blocs
  Quand une requête les enregistre dans l'autre ordre
  Alors le document se relit dans ce nouvel ordre

@US-04-01 @R-LIB-48
Plan du scénario: Le même document est modifié dans deux onglets
  Étant donné un document ouvert dans deux onglets, dont le texte est modifié et enregistré dans le premier
  Quand le MJ modifie le texte dans le second
  Alors rien n'est écrasé, et l'écran propose "Garder ma version" et "Prendre la version enregistrée"
  Et le texte de chaque version reste affiché et peut être copié
  Et s'il choisit "<choix>", le document contient <texte>

  Exemples:
    | choix                          | texte               |
    | Garder ma version              | le texte du second  |
    | Prendre la version enregistrée | le texte du premier |

@US-04-01 @R-LIB-48
Scénario: Le titre et le texte changés dans deux onglets sont gardés tous les deux
  Étant donné un document ouvert dans deux onglets, dont le titre est corrigé et enregistré dans le premier
  Quand le MJ écrit dans le texte du second
  Alors le texte est enregistré, sans choix à faire
  Et le document porte le titre du premier et le texte du second

@US-04-01 @R-LIB-48
Scénario: Le même titre changé dans deux onglets n'écrase rien
  Étant donné un document ouvert dans deux onglets, dont le titre est corrigé et enregistré dans le premier
  Quand le MJ corrige le titre dans le second
  Alors le titre du premier reste enregistré
  Et le titre saisi dans le second reste à l'écran, avec un message qui le dit non enregistré

@US-04-01 @R-LIB-49
Scénario: Le document s'enregistre sans action du MJ
  Étant donné un document ouvert dans l'éditeur, en ligne
  Quand le MJ écrit, puis s'arrête deux secondes
  Alors son texte est enregistré, et la mention "Enregistré" s'affiche

@US-04-01 @R-LIB-49
Scénario: Quitter le document enregistre la dernière saisie
  Étant donné un document ouvert dans l'éditeur, en ligne
  Quand le MJ écrit, puis quitte le document avant deux secondes
  Alors son texte est enregistré

@US-04-01 @R-LIB-50
Scénario: Fermer l'onglet hors ligne avec une saisie non envoyée
  Étant donné que le réseau est coupé et qu'une saisie du MJ n'est pas envoyée
  Quand il ferme l'onglet
  Alors le navigateur l'avertit et lui demande de confirmer
  Et s'il annule, sa saisie est toujours à l'écran

@US-04-01
Scénario: Le réseau tombe pendant l'écriture
  Étant donné que le MJ écrit dans un document en ligne, hors session
  Quand le réseau tombe, puis qu'il modifie deux blocs
  Alors son texte reste à l'écran et modifiable, et une notification dit que la synchronisation attend
  Et au retour du réseau, les deux modifications partent dans l'ordre, sans action de sa part

@US-04-01 @R-LIB-38
Scénario: Un PNJ n'a pas de propriétés au MVP
  Étant donné un document de type PNJ
  Quand le MJ l'ouvre dans l'éditeur
  Alors aucune zone de propriétés n'est affichée
  Et une écriture qui lui donne une propriété est refusée

@US-04-01 @R-LIB-39
Scénario: Un scénario change de type
  Étant donné un scénario dont le résumé et le statut sont remplis
  Quand le MJ lui donne le type PNJ
  Alors l'écran nomme le résumé et le statut, et demande de confirmer
  Et s'il confirme, ces propriétés sont retirées et les blocs ne changent pas
  Et s'il annule, le document n'a pas changé

@US-04-01 @R-LIB-59
Scénario: Deux documents peuvent avoir le même titre
  Étant donné un document "Le garde" sans type
  Quand le MJ crée un autre document "Le garde" sans type
  Alors les deux documents existent

@US-04-01 @RB-01-19 @R-LIB-37
Scénario: Ranger un document de l'espace personnel dans une campagne
  Étant donné un MJ avec un compte et un document de son espace personnel, lié à un autre document de cet espace
  Quand il le range dans une campagne
  Alors la campagne contient une copie du document, en GM_ONLY, sans ce lien
  Et l'original est dans la corbeille de l'espace personnel

@US-04-01 @R-LIB-37
Scénario: Un rangement interrompu ne change rien
  Étant donné un MJ avec un compte et un document de son espace personnel
  Quand il le range dans une campagne et que l'enregistrement échoue
  Alors la campagne n'a pas de copie
  Et l'original est toujours dans l'espace personnel

@US-04-01 @R-LIB-03
Scénario: Un document sans dossier choisi va dans Non classés
  Étant donné que le MJ crée un document sans choisir de dossier
  Quand le document est créé
  Alors il se trouve dans le dossier "Non classés" de l'espace

@US-04-01 @RB-04-03 @CR-UC04-02
Scénario: Déplacer un document vers un autre dossier
  Étant donné un document dans un dossier
  Quand le MJ le déplace vers un autre dossier de l'espace
  Alors le document apparaît dans le dossier cible
  Et il n'apparaît plus dans le dossier d'origine

@US-04-01 @RB-04-02 @R-LIB-28 @CR-UC04-01
Scénario: Supprimer un document
  Étant donné un document visible dans l'espace
  Quand le MJ le supprime
  Alors le document quitte la bibliothèque et les listes
  Et un document qui le cite montre au MJ qu'il est en corbeille (R-LIB-20)
  Et il apparaît dans la corbeille de l'espace

@US-04-01 @R-LIB-29
Scénario: Restaurer un document supprimé
  Étant donné un document PUBLIC supprimé depuis 29 jours
  Quand le MJ demande à le restaurer
  Alors l'écran rappelle que les joueurs le verront de nouveau
  Et s'il confirme, le document revient dans son dossier, avec ses liens
  Et les joueurs le voient de nouveau

@US-04-01 @R-LIB-29 @RB-05-09
Scénario: Restaurer un document dont le dossier a été supprimé
  Étant donné un document en corbeille, rangé dans le dossier "Indices"
  Et que le MJ a supprimé "Indices" en laissant ses documents dans "Non classés"
  Quand il restaure le document
  Alors le document se trouve dans "Non classés"

@US-04-01 @R-LIB-30
Scénario: La corbeille s'efface après 30 jours
  Étant donné un document supprimé depuis plus de 30 jours
  Quand le passage d'effacement s'exécute
  Alors le document, ses blocs, ses tags et ses liens n'existent plus
  Et les documents qui le citaient existent toujours

@US-04-01 @R-LIB-43
Scénario: Effacer un document efface ses images
  Étant donné un document avec une image de 2 Mo, supprimé depuis plus de 30 jours
  Quand le passage d'effacement s'exécute
  Alors le fichier de l'image n'existe plus
  Et le compte du MJ a 2 Mo de plus sur ses 500 Mo

@US-04-01 @R-LIB-43
Scénario: Une image encore citée par une copie n'est pas effacée
  Étant donné un document et sa copie, qui citent la même image
  Quand l'un des deux est effacé définitivement
  Alors l'autre montre toujours l'image
  Et le fichier n'est effacé qu'avec le second

@US-04-01 @R-LIB-53
Scénario: Ajouter une image à un document
  Étant donné un MJ avec un compte et un document ouvert dans l'éditeur
  Quand il ajoute une image d'un format et d'une taille permis
  Alors l'image passe par l'API
  Et elle s'affiche dans le document dès la réponse, sans état d'attente

@US-04-01 @R-LIB-53
Plan du scénario: Une image refusée n'est pas gardée
  Étant donné un document avec du texte
  Quand <envoi>
  Alors la réponse à l'envoi est un refus
  Et aucun fichier n'est gardé, la place du compte n'a pas changé, et le document non plus

  Exemples:
    | envoi                                                        |
    | le MJ envoie un fichier trop lourd                           |
    | le MJ envoie un fichier d'un format non permis               |
    | le MJ envoie un texte renommé en ".png"                      |
    | un joueur qui lit ce document envoie une image               |

@US-04-01 @R-LIB-54
Plan du scénario: Une image que plus rien ne cite
  Étant donné une image de 2 Mo <état>
  Quand le passage régulier s'exécute
  Alors son fichier <résultat>

  Exemples:
    | état                                                    | résultat                               |
    | retirée de son document depuis plus de 24 heures        | n'existe plus, et 2 Mo sont libérés    |
    | déposée et jamais citée depuis plus de 24 heures        | n'existe plus, et 2 Mo sont libérés    |
    | retirée de son document depuis une heure                | existe encore                          |
    | citée seulement par un document en corbeille            | existe encore                          |

@US-04-01 @R-LIB-55
Scénario: La version réduite d'une image
  Étant donné une image de 2 Mo et sa version réduite
  Quand la place du compte est calculée
  Alors seuls les 2 Mo comptent
  Et effacer l'image efface aussi sa version réduite
```

### US-04-02 — Créer une note rapide sans configuration

En tant que MJ, je veux créer une note sans remplir de formulaire, afin de capturer une idée sans interrompre
le jeu.

```gherkin
@US-04-02 @R-LIB-07 @CR-UC04-06 @CR-UC04-07
Scénario: Créer une note sans rien remplir
  Étant donné que le MJ est dans la bibliothèque, le 15 mai 2026 à 21:34
  Quand il choisit "Note rapide"
  Alors l'éditeur s'ouvre aussitôt sur une note de type NOTE
  Et son titre est "Note — 15 mai 2026 21:34"

@US-04-02 @R-LIB-07
Scénario: Le titre d'une note rapide ne change pas seul
  Étant donné une note rapide titrée "Note — 15 mai 2026 21:34"
  Quand le MJ y écrit du texte, puis la rouvre le lendemain
  Alors son titre est toujours "Note — 15 mai 2026 21:34"

@US-04-02 @R-LIB-08 @R-LIB-23 @CR-UC04-08
Scénario: La note rapide va dans le dossier Notes
  Étant donné un espace partagé dont le dossier Notes a été renommé "Rumeurs"
  Quand le MJ crée une note rapide sans choisir de dossier
  Alors la note se trouve dans "Rumeurs"

@US-04-02 @R-LIB-08
Scénario: La note rapide sans dossier Notes
  Étant donné un espace personnel, ou un espace dont le dossier Notes a été supprimé
  Quand le MJ crée une note rapide sans choisir de dossier
  Alors la note se trouve dans "Non classés"
  Et le dossier Notes n'est pas recréé

@US-04-02 @CR-UC04-09 @CR-UC04-10
Scénario: La note rapide est un document comme un autre
  Étant donné que le MJ a créé une note rapide
  Quand il la recherche, la modifie, la lie et la renomme
  Alors chaque action se passe comme pour tout autre document

@US-04-02 @R-LIB-07
Scénario: La note rapide se crée depuis la bibliothèque
  Étant donné que le MJ veut capturer une note hors séance
  Quand il la saisit depuis la bibliothèque
  Alors la note est créée avec un titre tiré de la date
  Et elle n'est rattachée à aucune session
```

Ce que le MJ saisit dans la zone de notes de la vue session est une note de session
([R-SES-34](../sessions/regles.md#notes-de-session)), testée dans la feature sessions.

### US-04-03 — Contrôler la visibilité d'un document

En tant que MJ, je veux choisir si un document est privé ou visible par tous les membres de mon espace, afin
de partager certains éléments en gardant mes notes pour moi.

```gherkin
@US-04-03 @RB-08-01 @RB-08-02 @RB-08-04 @CR-UC04-11
Scénario: Partager un document
  Étant donné un document GM_ONLY d'un espace partagé
  Quand le MJ le partage
  Alors sa visibilité est PUBLIC
  Et tous les membres de l'espace et ses invités actifs peuvent le lire

@US-04-03 @RB-08-06 @RB-08-07 @CR-UC04-12
Scénario: Retirer le partage
  Étant donné un document PUBLIC
  Quand le MJ retire le partage
  Alors sa visibilité est GM_ONLY
  Et les joueurs ne peuvent plus le lire

@US-04-03 @RB-06-09 @CR-UC04-13
Scénario: Un joueur ne voit pas un document privé
  Étant donné un document GM_ONLY
  Quand un joueur consulte les documents de l'espace
  Alors le document n'apparaît pas
  Et aucun total ni compteur ne tient compte de lui

@US-04-03 @RB-08-03
Scénario: Un partage dure entre les séances
  Étant donné un document partagé pendant une séance maintenant terminée
  Quand un joueur membre ouvre l'espace une semaine plus tard
  Alors il lit le document

@US-04-03 @R-LIB-51
Scénario: La liste dit qui voit chaque document
  Étant donné un dossier de campagne avec un document GM_ONLY et un document PUBLIC
  Quand le MJ ouvre ce dossier
  Alors la première ligne montre "privé MJ" et la seconde "visible"

@US-04-03 @R-LIB-51 @RB-12-01
Plan du scénario: Une fiche que son joueur lit n'est pas dite privée
  Étant donné une fiche de personnage GM_ONLY <association>
  Quand le MJ ouvre son dossier, puis la fiche
  Alors la ligne et l'éditeur montrent "<repère>"

  Exemples:
    | association                  | repère              |
    | associée à un joueur membre  | lu par son joueur   |
    | associée à un invité         | lu par son joueur   |
    | associée à personne          | privé MJ            |

@US-04-03 @R-LIB-27
Scénario: Rien ne se partage dans l'espace personnel
  Étant donné un document de l'espace personnel
  Quand son propriétaire demande à le partager
  Alors la demande est refusée
  Et le document reste GM_ONLY
```

### US-04-04 — Taguer un document

En tant que MJ, je veux associer librement des tags à mes documents, afin de les organiser selon mes propres
catégories, sans dépendre des dossiers, des types ou des liens.

```gherkin
@US-04-04 @R-LIB-09 @CR-UC04-14
Scénario: Ajouter un tag à un document
  Étant donné un document
  Quand le MJ lui ajoute un tag
  Alors le document porte ce tag

@US-04-04 @R-LIB-09 @CR-UC04-14
Scénario: Retirer un tag d'un document
  Étant donné un document qui porte un tag
  Quand le MJ retire ce tag
  Alors le document ne le porte plus

@US-04-04 @R-LIB-09 @CR-UC04-15
Scénario: Un document sans tag est complet
  Étant donné un document sans tag
  Quand le MJ le consulte ou le modifie
  Alors le document s'utilise normalement

@US-04-04 @R-LIB-10
Scénario: La casse ne crée pas de second tag
  Étant donné un document qui porte le tag "pnj"
  Quand le MJ ajoute le tag "PNJ"
  Alors le document porte toujours un seul tag, "pnj"

@US-04-04 @R-LIB-40
Scénario: Un document porte 50 tags au plus
  Étant donné un document qui porte 50 tags
  Quand le MJ lui en ajoute un autre
  Alors l'ajout est refusé, avec un message qui donne la limite
  Et le document garde ses 50 tags
```

### US-04-05 — Lier un document à d'autres éléments d'espace

En tant que MJ, je veux lier mes documents entre eux, afin de passer d'un PNJ à ses scènes et à ses notes sans
dupliquer le contenu.

```gherkin
@US-04-05 @R-LIB-18 @CR-UC04-16
Scénario: Lier un document existant depuis un document
  Étant donné que le MJ consulte un document
  Quand il cherche un autre document de l'espace et le choisit
  Alors ce document apparaît dans les documents liés

@US-04-05 @R-LIB-19 @CR-UC04-17
Scénario: Retirer un lien garde le document cité
  Étant donné un document lié à un autre
  Quand le MJ retire ce lien
  Alors le lien est supprimé
  Et l'autre document reste accessible

@US-04-05 @R-LIB-18
Scénario: Lier un document à plusieurs autres
  Étant donné un document
  Quand le MJ le lie à plusieurs documents
  Alors tous ces liens sont visibles depuis son éditeur

@US-04-05 @R-LIB-17
Scénario: Aucun lien entre deux espaces
  Étant donné deux espaces du même MJ
  Quand une requête lie un document du premier à un document du second
  Alors la requête est refusée
  Et aucun lien n'est créé
```

## UC-05 — Organiser par dossiers

### Les dossiers à la création d'un espace

```gherkin
@RB-02-03 @R-LIB-21 @R-LIB-24
Scénario: Les dossiers de départ d'un espace partagé
  Étant donné que le MJ crée une campagne ou un one-shot
  Quand l'espace est prêt
  Alors il contient Personnages, Joueurs, Scénarios, Notes et "Non classés"
  Et les trois premiers proposent le type PNJ, personnage joueur et scénario
  Et "Non classés", vide, n'est pas affiché

@R-LIB-21
Scénario: Un espace importé garde ses dossiers
  Étant donné un espace local avec ses dossiers
  Quand il est importé dans un compte, puis que la création de l'espace est annoncée
  Alors l'espace a les dossiers importés et un seul "Non classés"
  Et aucun dossier de départ ne s'y ajoute

@RB-02-20 @R-LIB-21 @R-LIB-22
Scénario: Le dossier de départ d'un espace personnel
  Étant donné un espace personnel qui vient d'être créé
  Quand son propriétaire l'ouvre
  Alors "Non classés" est son seul dossier
  Et il est affiché, même vide

@R-LIB-22
Scénario: Non classés s'efface quand un autre dossier existe
  Étant donné un espace personnel dont "Non classés" est vide
  Quand son propriétaire crée le dossier "Idées"
  Alors "Non classés" n'est plus affiché
  Et il réapparaît dès qu'un document y est placé

@R-LIB-22
Scénario: Une campagne dont tous les dossiers sont supprimés
  Étant donné une campagne dont "Non classés" est vide
  Quand le MJ supprime tous les autres dossiers
  Alors "Non classés" est affiché, même vide
```

### US-05-01 — Créer un dossier dans un espace

En tant que MJ, je veux créer un dossier nommé dans mon espace, afin de regrouper mes documents par thème.

```gherkin
@US-05-01 @RB-05-01 @RB-05-02 @RB-05-12 @CR-UC05-01
Scénario: Créer un dossier avec un nom valide
  Étant donné que le MJ dispose d'un espace
  Quand il crée un dossier "Factions"
  Alors le dossier "Factions" existe dans l'espace
  Et il apparaît en dernier dans l'ordre des dossiers

@US-05-01 @RB-05-03
Scénario: Un dossier ne se crée pas dans un autre
  Étant donné un MJ dans le dossier "Scénarios"
  Quand il crée un dossier
  Alors le nouveau dossier est au même niveau que "Scénarios"
  Et aucun écran ne propose de le ranger dans un autre dossier

@US-05-01 @RB-05-01 @CR-UC05-02
Scénario: Créer un dossier sans nom est refusé
  Étant donné que le MJ dispose d'un espace
  Quand il valide la création d'un dossier avec un nom vide
  Alors la création est refusée
  Et un message d'erreur est affiché
```

### US-05-02 — Renommer un dossier, y compris de départ

En tant que MJ, je veux renommer n'importe quel dossier de mon espace, afin d'adapter les noms à mon système
de jeu.

```gherkin
@US-05-02 @RB-05-04 @CR-UC05-03
Scénario: Renommer un dossier de départ
  Étant donné un espace qui a le dossier de départ "Personnages"
  Quand le MJ le renomme "Factions"
  Alors le dossier s'appelle "Factions" dans la navigation
  Et il reste reconnu comme un dossier de départ
  Et ses documents n'ont pas changé

@US-05-02 @RB-05-13 @CR-UC05-04
Scénario: Renommer avec un nom vide est refusé
  Étant donné un dossier "Notes"
  Quand le MJ valide un nom vide
  Alors le renommage est refusé
  Et un message d'erreur est affiché

@US-05-02 @RB-05-05
Scénario: Renommer Non classés ne change pas son rôle
  Étant donné que le MJ a renommé "Non classés" en "À trier"
  Quand il crée un document sans choisir de dossier
  Alors le document se trouve dans "À trier"
  Et "À trier" ne propose pas de suppression
```

### US-05-03 — Associer un modèle par défaut à un dossier

En tant que MJ, je veux associer un modèle à un dossier, afin que tout nouveau document de ce dossier parte
d'une structure prête.

```gherkin
@US-05-03 @RB-05-06 @R-LIB-25 @CR-UC05-05
Scénario: Associer un modèle à un dossier
  Étant donné un dossier "Factions" sans modèle
  Et un document "Fiche Faction" du même espace, marqué comme modèle
  Quand le MJ choisit "Fiche Faction" comme modèle du dossier
  Alors le modèle du dossier "Factions" est "Fiche Faction"

@US-05-03 @R-LIB-26 @CR-UC05-06
Scénario: Créer un document dans un dossier qui a un modèle
  Étant donné un dossier "Factions" dont le modèle est "Fiche Faction"
  Quand le MJ crée un document dans ce dossier
  Alors le document a le type du modèle, et une copie de ses blocs, de ses propriétés et de ses liens
  Et modifier l'un ne change pas l'autre
  Et le document est GM_ONLY et n'est pas un modèle

@US-05-03 @R-LIB-26
Scénario: Créer un document dans un dossier sans modèle
  Étant donné un dossier sans modèle
  Quand le MJ crée un document dans ce dossier
  Alors le document est vide

@US-05-03 @R-LIB-56
Scénario: Le type du modèle passe avant celui du dossier
  Étant donné un dossier dont le type par défaut est lieu et dont le modèle est de type PNJ
  Quand le MJ crée un document depuis ce dossier
  Alors le document est de type PNJ

@US-05-03 @R-LIB-56
Plan du scénario: Le modèle d'un dossier ne sert pas ailleurs
  Étant donné un dossier Scénarios qui a un modèle de type scénario, et un scénario rangé dedans
  Et un dossier Notes qui a aussi un modèle
  Quand le MJ crée <document>
  Alors le document n'a ni le contenu, ni le type, ni les propriétés d'un modèle

  Exemples:
    | document                                  |
    | une scène de ce scénario                  |
    | une révélation dans une scène             |
    | un lieu depuis l'éditeur de ce scénario   |
    | une note rapide                           |

@US-05-03 @RB-05-07
Scénario: Changer de modèle laisse les documents en l'état
  Étant donné un dossier avec un modèle et trois documents
  Quand le MJ change ou retire le modèle
  Alors les trois documents n'ont pas changé

@US-05-03 @RB-05-08 @CR-UC05-07
Scénario: Supprimer un modèle utilisé par un dossier
  Étant donné un dossier "Factions" qui a un modèle
  Quand le MJ supprime ce modèle
  Alors le dossier "Factions" n'a plus de modèle, sans erreur
  Et les documents du dossier n'ont pas changé
```

### US-05-04 — Supprimer un dossier

En tant que MJ, je veux supprimer un dossier dont je n'ai plus besoin, afin de garder une structure lisible.

```gherkin
@US-05-04 @CR-UC05-08
Scénario: Supprimer un dossier vide
  Étant donné un dossier "Indices" vide
  Quand le MJ le supprime
  Alors le dossier n'existe plus
  Et il disparaît de la navigation

@US-05-04 @RB-05-09 @CR-UC05-09
Scénario: Supprimer un dossier en laissant ses documents dans Non classés
  Étant donné un dossier "Indices" qui contient 3 documents
  Quand le MJ le supprime et choisit "Laisser dans Non classés"
  Alors le dossier n'existe plus
  Et les 3 documents se trouvent dans "Non classés"

@US-05-04 @RB-05-09 @CR-UC05-10
Scénario: Supprimer un dossier en déplaçant ses documents
  Étant donné un dossier "Indices" qui contient 3 documents
  Quand le MJ le supprime et choisit de les déplacer vers "Notes"
  Alors le dossier n'existe plus
  Et les 3 documents se trouvent dans "Notes"

@US-05-04 @RB-05-09
Scénario: Supprimer un dossier non vide sans choisir est refusé
  Étant donné un dossier "Indices" qui contient 3 documents
  Quand une suppression arrive sans dire où vont les documents
  Alors elle est refusée
  Et le dossier et ses documents n'ont pas changé

@US-05-04 @RB-05-10 @CR-UC05-11
Scénario: Supprimer un dossier de départ
  Étant donné que le dossier de départ "Scénarios" existe
  Quand le MJ le supprime
  Alors il est supprimé comme tout autre dossier

@US-05-04 @RB-05-11
Scénario: Non classés ne se supprime pas
  Étant donné le dossier "Non classés" d'un espace
  Quand une requête demande sa suppression
  Alors elle est refusée
  Et le dossier existe toujours
```

### US-05-05 — Réordonner les dossiers

En tant que MJ, je veux changer l'ordre d'affichage de mes dossiers, afin de mettre en avant ceux que
j'utilise le plus.

```gherkin
@US-05-05 @RB-05-12 @CR-UC05-12
Scénario: Réordonner les dossiers
  Étant donné un espace dont les dossiers ont un ordre
  Quand le MJ change cet ordre
  Alors le nouvel ordre est enregistré
  Et la navigation le suit à la prochaine ouverture
  Et "Non classés" n'apparaît pas parmi les dossiers à ordonner
```

### L'ordre des documents

```gherkin
@UC-05 @R-LIB-58
Scénario: Le document modifié en dernier vient en tête
  Étant donné un dossier qui contient "Auberge", puis "Forge", modifiée plus récemment
  Quand le MJ modifie "Auberge" et revient au dossier
  Alors "Auberge" vient avant "Forge"

@UC-05 @R-LIB-58
Scénario: La liste d'un dossier ne se filtre pas par type
  Étant donné un dossier qui contient un PNJ et un lieu, sans type par défaut
  Quand le MJ l'ouvre
  Alors la liste montre les deux documents et ne propose aucun filtre
```

## Accès, isolation et contenu sûr

Ces scénarios sont la part de la feature dans
[les cas d'accès direct par identifiant](../../architecture/acces-aux-espaces.md#les-cas-daccès-direct-par-identifiant).
« Introuvable » veut dire `404`, avec la même réponse entière que pour un identifiant absent.

```gherkin
@UC-04 @RB-06-09 @CR-UC04-20 @CR-UC04-21 @CR-TRANS-07
Plan du scénario: Un joueur demande un document qu'il ne voit pas
  Étant donné un document <visibilite> de l'espace
  Quand <appelant> demande ce document par son identifiant
  Alors la réponse est introuvable
  Et elle est identique à celle d'un identifiant qui n'existe pas

  Exemples:
    | visibilite                                   | appelant                |
    | GM_ONLY                                      | un joueur membre        |
    | GM_ONLY, épinglé dans la session en cours    | un invité               |
    | PLAYER_PRIVATE d'un autre joueur             | un joueur membre        |
    | PLAYER_PRIVATE d'un joueur                   | le MJ                   |
    | GM_ONLY, fiche d'un personnage d'autrui      | un joueur membre        |
    | PUBLIC, en corbeille                         | un joueur membre        |

@UC-04 @RB-12-01
Plan du scénario: Un joueur lit la fiche de son personnage
  Étant donné la fiche <visibilite> du personnage associé à <appelant>
  Quand il demande cette fiche
  Alors il la lit

  Exemples:
    | visibilite | appelant         |
    | GM_ONLY    | un joueur membre |
    | GM_ONLY    | un invité        |
    | PUBLIC     | un invité        |

@UC-04 @RB-08-01
Scénario: Un joueur ne modifie pas un document partagé
  Étant donné un document PUBLIC
  Quand un joueur membre ou un invité tente de le modifier, de le supprimer ou d'en retirer le partage
  Alors la réponse est 403, ou 401 pour un invité sans compte
  Et le document n'a pas changé

@UC-04 @RB-08-01
Scénario: Un joueur ne partage pas un document privé
  Étant donné un document GM_ONLY
  Quand un joueur tente de le partager
  Alors la réponse est introuvable
  Et le document reste GM_ONLY

@UC-04 @R-LIB-02
Scénario: Un document demandé par la route d'un autre espace
  Étant donné un membre de deux espaces
  Et un document PUBLIC du premier
  Quand il demande ce document par la route du second
  Alors la réponse est introuvable

@UC-04
Scénario: Une personne extérieure à l'espace
  Étant donné un compte sans accès à l'espace
  Quand il demande un document ou un dossier de cet espace
  Alors la réponse est introuvable

@UC-05 @R-LIB-36
Plan du scénario: Un joueur ne voit pas les dossiers
  Étant donné un dossier qui contient des documents PUBLIC
  Quand <appelant> demande les dossiers de l'espace, ou ce dossier par son identifiant
  Alors la réponse est introuvable

  Exemples:
    | appelant         |
    | un joueur membre |
    | un invité        |

@UC-05 @R-LIB-36
Scénario: Un document partagé ne révèle pas son dossier
  Étant donné un document PUBLIC rangé dans le dossier "Traîtres"
  Quand un joueur membre ou un invité lit ce document
  Alors la réponse ne contient ni le dossier, ni son nom

@UC-04 @R-LIB-20
Scénario: Un lien vers un document caché ne se voit pas
  Étant donné un document PUBLIC qui cite un document GM_ONLY
  Quand un joueur lit le document PUBLIC
  Alors la réponse ne contient ni ce lien, ni son nombre, ni son titre

@UC-04 @R-LIB-20
Scénario: Le MJ restaure un document depuis un lien
  Étant donné une scène qui cite un PNJ en corbeille
  Quand le MJ ouvre la scène
  Alors le lien dit que le PNJ est en corbeille et propose de le restaurer
  Et s'il le restaure, le lien est de nouveau ordinaire

@UC-04 @R-LIB-20
Scénario: Un joueur ne voit pas un lien vers la corbeille
  Étant donné un document PUBLIC qui cite un autre document PUBLIC, en corbeille
  Quand un joueur lit le premier
  Alors la réponse ne contient ni ce lien, ni son nombre, ni son titre

@UC-04 @R-LIB-42
Scénario: L'image d'un document suit son partage
  Étant donné un document PUBLIC qui contient une image
  Et un joueur membre et un invité qui la voient
  Quand le MJ retire le partage, puis que chacun demande de nouveau l'image à la même adresse
  Alors la réponse est introuvable
  Et le MJ la voit toujours

@UC-04 @R-LIB-31
Scénario: Un espace archivé se lit sans se modifier
  Étant donné un espace archivé
  Quand le MJ lit un document, puis tente de le modifier, de le supprimer ou de le partager
  Alors la lecture réussit
  Et chaque écriture répond 409
  Et les mêmes écritures réussissent après que le propriétaire a désarchivé l'espace

@UC-04 @R-LIB-12 @R-LIB-13
Scénario: Un contenu inconnu est refusé
  Étant donné un document du MJ
  Quand une requête y enregistre un bloc avec un nœud ou un attribut hors de la liste permise
  Alors la requête est refusée
  Et le document n'a pas changé
  Et un texte qui ressemble à une balise script s'affiche comme du texte

@UC-04 @R-LIB-60
Scénario: Le découpage ne perd rien
  Étant donné un document avec du texte, une image, une liste et un séparateur
  Quand le MJ l'enregistre puis le rouvre
  Alors tout est à la même place, avec la même mise en forme
  Et il a pu sélectionner et annuler d'un bout à l'autre du document

@UC-04 @R-LIB-61
Scénario: Un vieil onglet reçoit un contenu plus récent
  Étant donné un onglet ouvert avant une mise à jour de l'application
  Et un document qui contient un type de bloc ajouté par cette mise à jour
  Quand le MJ ouvre ce document dans cet onglet
  Alors il le lit sans pouvoir le modifier, et l'écran propose de recharger
  Et le bloc existe toujours sur le serveur

@UC-04 @R-LIB-64
Scénario: Coller un texte venu d'ailleurs
  Étant donné un texte copié d'un autre site, avec du gras, des couleurs et un script
  Quand le MJ le colle dans son document
  Alors le texte et le gras sont là
  Et les couleurs et le script n'y sont pas

@US-04-01 @R-LIB-62
Scénario: Un espace plein
  Étant donné un espace qui a 2 000 documents, corbeille comprise
  Quand le MJ en crée un de plus
  Alors la création est refusée, et l'écran donne la limite
  Et les documents existants se modifient toujours

@UC-04 @R-LIB-11
Scénario: Du HTML n'est pas un contenu
  Étant donné un document du MJ
  Quand une requête y enregistre un bloc dont le contenu est du HTML, et non un arbre de nœuds
  Alors la requête est refusée
  Et le document n'a pas changé

@UC-04 @R-LIB-33 @R-LIB-34 @R-LIB-35
Scénario: Supprimer un compte efface ses documents privés
  Étant donné un joueur auteur d'un document PLAYER_PRIVATE dans la campagne d'une autre personne
  Et d'un document PUBLIC dans cette même campagne
  Quand son compte est supprimé et que le passage d'effacement s'est exécuté
  Alors le document PLAYER_PRIVATE n'existe plus en base
  Et le document PUBLIC existe, sans auteur
  Et un joueur associé plus tard au même personnage ne retrouve aucun document privé

@UC-04 @R-LIB-32 @R-LIB-43
Scénario: Effacer un espace efface son contenu
  Étant donné un espace supprimé dont le délai de corbeille est passé
  Quand l'espace est effacé
  Alors il ne reste ni document, ni dossier, ni lien de cet espace
  Et ses fichiers image n'existent plus une fois passé l'effacement des fichiers
```

Au MVP, un document `PLAYER_PRIVATE` ne peut pas naître par l'interface, et personne n'écrit dans l'espace d'un autre :
ces tests créent leurs documents directement.

## Mesure d'usage

```gherkin
@R-LIB-46
Scénario: Constater qu'un MJ prépare vraiment
  Étant donné un MJ qui a atteint l'activation "préparation" de la matrice
  Quand on mesure l'usage de la préparation
  Alors ce MJ compte comme actif
  Et un MJ resté sous ce seuil ne compte pas
  Et la mesure ne contient ni titre, ni texte, ni nom
```

## Règles sans scénario

| Règle | Comment on la vérifie |
|---|---|
| R-LIB-63 | Un test unitaire à chaque borne : 1 000 blocs et 5 niveaux passent, un de plus est refusé |
| R-LIB-14 | Un test unitaire : un bloc n'a aucune visibilité, seul le document en porte une |
