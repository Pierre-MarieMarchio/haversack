---
type: feature
title: "Espaces : acceptation"
description: Les scénarios qui prouvent que la feature espaces fait ce qu'on attend, pour US-02-00, 01, 03 et US-11-01 à 04.
---

# Espaces : acceptation

Les scénarios déjà couverts, en tout ou en partie, sont signalés avec leurs tests. Les autres n'ont pas encore de
test. Une étiquette relie un scénario à sa story (`@US`), à sa règle (`@RB`, `@R-SPA`) et à son cas de recette
(`@CR`). Les stories d'après le MVP sont dans [le besoin](besoin.md#après-le-mvp).

## US-02-00 — Disposer d'un espace personnel

En tant que MJ, je veux disposer d'un espace personnel sans avoir à le créer, afin d'avoir un endroit privé
dès l'ouverture.

```gherkin
Fonctionnalité: Espace personnel par défaut

  @US-02-00 @RB-02-18 @RB-02-20 @CR-UC02-01
  Scénario: Un compte neuf a déjà un espace personnel
    Étant donné qu'un MJ vient de créer son compte
    Quand il ouvre son tableau de bord pour la première fois
    Alors un espace PERSONAL est déjà présent
    Et cet espace contient seulement le dossier « Non classés »
    Et le MJ n'a rien eu à créer

  @US-02-00 @RB-02-18 @RB-02-20 @CR-UC02-02
  Scénario: Le mode local a un espace personnel dès le départ
    Étant donné qu'un MJ utilise l'application sans compte
    Quand il l'ouvre pour la première fois
    Alors un espace PERSONAL est présent
    Et cet espace contient seulement le dossier « Non classés »

  @US-02-00 @R-SPA-05
  Scénario: L'espace personnel naît avec le compte
    Étant donné une personne qui vient de créer son compte et n'a pas ouvert ses espaces
    Quand la feature espaces apprend la naissance du compte
    Alors un espace PERSONAL existe pour ce compte

  @US-02-00 @R-SPA-05
  Scénario: L'espace personnel manquant est créé une seule fois
    Étant donné un compte qui n'a pas encore d'espace PERSONAL
    Quand il ouvre ses espaces dans deux onglets au même moment
    Alors il a un espace PERSONAL, et un seul

  @US-02-00 @RB-02-19 @CR-UC02-03 @CR-TRANS-06
  Scénario: L'espace personnel ne compte pas dans la limite
    Étant donné un MJ avec un compte gratuit et son seul espace PERSONAL
    Quand il consulte sa limite d'espaces
    Alors l'espace PERSONAL n'est pas compté
    Et il peut encore créer 3 espaces partagés

  @US-02-00 @R-SPA-06
  Plan du scénario: Un espace personnel n'accueille personne
    Étant donné l'espace PERSONAL d'un MJ
    Quand il tente de <action>
    Alors la demande est refusée

    Exemples:
      | action               |
      | créer une invitation |
      | démarrer une session |

  @US-02-00 @R-SPA-06 @R-LIB-51
  Scénario: Aucun repère de visibilité dans l'espace personnel
    Étant donné l'espace PERSONAL d'un MJ, avec un document
    Quand il ouvre la liste des documents
    Alors la ligne montre le titre et le type
    Et elle ne montre ni « privé MJ », ni « visible »

  @US-02-00 @R-SPA-07
  Plan du scénario: Un espace personnel reste actif
    Étant donné l'espace PERSONAL d'un MJ
    Quand il tente de <action> cet espace
    Alors la demande est refusée
    Et l'espace reste ACTIVE

    Exemples:
      | action    |
      | archiver  |
      | supprimer |
```

## US-02-01 — Créer une campagne

En tant que MJ, je veux créer un espace en donnant seulement un nom, afin de commencer à préparer sans
configuration longue.

`SpaceFieldTests`, `SpaceTests`, `src/Web/apps/App/src/app/features/spaces/components/space-form/space-form.spec.ts`
et les parcours `src/Web/packages/browser-journeys/journeys/create-space.spec.ts` et
`src/Web/packages/browser-journeys/journeys/create-space-refusal.spec.ts` couvrent la création avec un nom seul ou
tous les champs, le one-shot, le refus sans nom ou d'un texte trop long, et la saisie gardée quand la création échoue.
`FolderFieldTests` et le parcours `create-space.spec.ts` couvrent les dossiers à la création. La limite est sous
[US-02-03](#us-02-03--être-bloqué-et-guidé-à-la-limite). Le mode local se testera avec son code.
« Être MJ ici et joueur ailleurs » et « Deux campagnes du même nom » n'ont pas encore de test.

```gherkin
Fonctionnalité: Création d'une campagne

  @US-02-01 @RB-02-01 @RB-02-02 @RB-02-03 @CR-UC02-04
  Scénario: Créer avec le nom seul
    Étant donné un MJ connecté qui n'a pas atteint sa limite
    Quand il choisit « Nouvelle campagne »
    Et il donne seulement un nom
    Et il valide
    Alors une campagne est créée, dont il est le propriétaire
    Et les dossiers Personnages, Joueurs, Scénarios et Notes y sont
    Et le dossier « Non classés » y est aussi
    Et le nouvel espace s'ouvre

  @US-02-01 @RB-02-01 @CR-UC02-05
  Scénario: Créer avec tous les champs
    Étant donné un MJ connecté qui n'a pas atteint sa limite
    Quand il choisit « Nouvelle campagne »
    Et il donne un nom, une description et un système de jeu
    Et il valide
    Alors la campagne est créée avec ces informations
    Et les quatre dossiers et « Non classés » y sont

  @US-02-01 @RB-10-03
  Scénario: Être MJ ici et joueur ailleurs
    Étant donné une personne propriétaire de la campagne "Les Brumes"
    Et membre PLAYER de la campagne "Le Phare" d'un autre MJ
    Quand elle ouvre chacune des deux campagnes
    Alors elle conduit "Les Brumes" avec la surface du MJ
    Et elle voit seulement la vue joueur dans "Le Phare"

  @US-02-01 @RB-02-06
  Scénario: Créer un one-shot par le même formulaire
    Étant donné un MJ connecté qui n'a pas atteint sa limite
    Quand il donne un nom, choisit le type one-shot et valide
    Alors un espace ONE_SHOT est créé, avec les mêmes dossiers qu'une campagne

  @US-02-01 @RB-02-01 @CR-UC02-06
  Scénario: Refuser une création sans nom
    Étant donné un MJ dans le formulaire de création
    Quand il valide sans donner de nom
    Alors un message dit que le nom est obligatoire
    Et aucun espace n'est créé

  @US-02-01 @R-SPA-56
  Plan du scénario: Refuser un texte trop long
    Étant donné un MJ dans le formulaire de création
    Quand il donne <champ> de <longueur> caractères et valide
    Alors aucun espace n'est créé
    Et le message sous ce champ donne la limite de <limite> caractères
    Et sa saisie est toujours là

    Exemples:
      | champ             | longueur | limite |
      | un nom            | 101      | 100    |
      | un système de jeu | 101      | 100    |
      | une description   | 1001     | 1000   |

  @US-02-01 @RB-02-04 @CR-UC02-07
  Scénario: Créer sans système de jeu
    Étant donné un MJ dans le formulaire de création
    Quand il valide avec un nom et sans système de jeu
    Alors l'espace est créé en mode générique
    Et ses dossiers portent leurs noms neutres

  @US-02-01 @RB-02-05 @CR-UC02-08
  Scénario: Créer en mode local
    Étant donné un MJ sans compte
    Quand il crée une campagne avec un nom
    Alors l'espace est créé et complet
    Et les quatre dossiers et « Non classés » y sont

  @US-02-01 @CR-UC02-13
  Scénario: Garder la saisie quand la création échoue
    Étant donné un MJ qui a rempli le formulaire
    Quand une erreur survient à l'enregistrement
    Alors un message d'erreur s'affiche
    Et sa saisie est conservée
    Et aucun espace incomplet n'est créé

  @US-02-01 @RB-02-01
  Scénario: Deux campagnes du même nom
    Étant donné un MJ propriétaire de la campagne "Les Brumes"
    Quand il crée une autre campagne "Les Brumes"
    Alors les deux campagnes existent
```

## Modifier un espace

Ces scénarios viennent de la règle ; aucune story ne les porte.

```gherkin
Fonctionnalité: Nom et description d'un espace

  @R-SPA-48
  Scénario: Changer le nom, la description et le système de jeu
    Étant donné une campagne "Les Brumes", sans système de jeu
    Quand son propriétaire la renomme "Les Brumes d'Ivoire", change sa description et donne un système de jeu
    Alors ses paramètres montrent les trois nouvelles valeurs
    Et le tableau de bord et les écrans d'invitation montrent le nouveau nom

  @R-SPA-48 @RB-02-01
  Scénario: Refuser un nom vide
    Étant donné le propriétaire de la campagne "Les Brumes"
    Quand il efface son nom et valide
    Alors un message dit que le nom est obligatoire
    Et la campagne garde son nom

  @R-SPA-48 @R-SPA-10
  Scénario: Ne pas renommer un espace archivé
    Étant donné un espace archivé
    Quand son propriétaire tente de changer son nom
    Alors la réponse est 409
    Et le nom ne change pas

  @R-SPA-48
  Scénario: Un joueur tente de renommer l'espace
    Étant donné un membre PLAYER
    Quand il tente de changer le nom de l'espace
    Alors la réponse est 403
```

## Retrouver ses espaces

Ces scénarios viennent de la règle R-SPA-46, de
[l'accès aux espaces](../../architecture/acces-aux-espaces.md#les-listes) et du
[tableau de bord](ecrans.md#tableau-de-bord) ; aucune story ne les porte.

`SpaceListTests` couvre, sur le serveur, l'ordre après une création, les espaces d'un autre absents de la liste et de son
total, et la demande sans compte. Le parcours
`src/Web/packages/browser-journeys/journeys/space-list.spec.ts` couvre, dans un navigateur et au clavier, la liste (le
dernier espace créé en tête, le type de chacun, et l'ouverture de l'un d'eux), la liste vide, et la panne que
« Réessayer » relance. `DocumentContentSaveTests` tient qu'enregistrer un document ne change ni la date ni l'ordre des
espaces ; « Trier par dernière modification de l'espace » attend encore l'archivage
([ticket T27](https://github.com/Pierre-MarieMarchio/haversack/issues/35)).

```gherkin
Fonctionnalité: Liste de ses espaces

  @R-SPA-46
  Scénario: Un espace créé passe en premier
    Étant donné la campagne "Les Brumes", modifiée après la création de la campagne "Le Phare"
    Quand leur MJ crée la campagne "La Cale"
    Alors la liste de ses espaces montre "La Cale", puis "Les Brumes", puis "Le Phare"

  Scénario: Les espaces d'un autre n'y sont pas
    Étant donné deux comptes qui ont chacun une campagne
    Quand l'un demande la liste de ses espaces
    Alors il y trouve la sienne seule
    Et le total compte un espace

  Scénario: La liste demande un compte
    Étant donné une personne qui n'est pas connectée
    Quand elle demande la liste des espaces
    Alors la réponse est 401

  Scénario: Aucune campagne encore
    Étant donné un MJ connecté dont le compte est neuf
    Quand il ouvre son tableau de bord
    Alors il lit « Aucune campagne pour l'instant »
    Et « Nouvelle campagne » mène à la création

  Scénario: La liste ne se lit pas
    Étant donné un MJ connecté dont la liste ne peut pas être lue
    Quand il ouvre son tableau de bord
    Alors l'écran le dit et propose « Réessayer »
    Quand la liste peut de nouveau être lue et qu'il choisit « Réessayer »
    Alors la liste de ses espaces s'affiche

  @R-SPA-46
  Scénario: Trier par dernière modification de l'espace
    Étant donné un MJ dont la campagne "Le Phare" a été modifiée après "Les Brumes"
    Quand il écrit un document dans "Les Brumes"
    Alors son tableau de bord montre encore "Le Phare" en premier
    Quand il archive puis désarchive "Les Brumes"
    Alors "Les Brumes" passe en premier
```

## US-02-03 — Être bloqué et guidé à la limite

En tant que MJ, je veux un message clair quand je ne peux plus créer d'espace, afin de comprendre pourquoi et
de savoir quoi faire.

`SpaceLimitPolicyTests` et `SpaceLimitTests` couvrent, sur le serveur, le refus du quatrième espace, deux créations en
même temps et les espaces d'un autre compte, qui ne comptent pas. `src/Web/apps/App/src/app/pages/home/home.spec.ts`,
`src/Web/apps/App/src/app/pages/new-space/new-space.spec.ts` et le parcours
`src/Web/packages/browser-journeys/journeys/space-limit.spec.ts` couvrent, dans l'App, « Nouvelle campagne » qui
explique la limite sans ouvrir le formulaire, et le même message dans un formulaire ouvert avant qu'elle soit atteinte.
La présentation de l'offre Pro et l'espace personnel à côté du compte se testeront avec leur code, comme « Archiver
libère une place » et « Aucune limite en mode local ».

```gherkin
Fonctionnalité: Limite de 3 espaces partagés actifs

  @US-02-03 @RB-02-10 @RB-02-12 @RB-02-19 @CR-UC02-09 @CR-TRANS-06
  Scénario: Refuser le quatrième espace
    Étant donné un MJ avec un compte gratuit et 3 espaces partagés actifs
    Quand il tente d'en créer un autre
    Alors la création est refusée
    Et un message dit que la limite de 3 est atteinte
    Et l'offre Pro lui est présentée
    Et son espace personnel n'est pas cité dans le compte

  @US-02-03 @RB-02-12
  Scénario: « Nouvelle campagne » explique la limite
    Étant donné un MJ avec un compte gratuit et 3 espaces partagés actifs
    Quand il choisit « Nouvelle campagne », qui est resté actif
    Alors un message explique la limite et présente Pro
    Et le formulaire de création ne s'ouvre pas

  @US-02-03 @RB-02-13 @CR-UC02-10
  Scénario: Archiver libère une place
    Étant donné un MJ avec un compte gratuit et 3 espaces partagés actifs
    Quand il archive l'un d'eux
    Et il crée une nouvelle campagne
    Alors la création réussit

  @US-02-03 @RB-02-12
  Scénario: Aucune limite en mode local
    Étant donné un MJ sans compte qui a déjà 3 espaces partagés
    Quand il en crée un quatrième
    Alors la création réussit
    Et aucun message de limite ne s'affiche

  @US-02-03 @R-SPA-08
  Scénario: Deux créations en même temps
    Étant donné un MJ avec un compte gratuit et 2 espaces partagés actifs
    Quand il envoie deux créations au même moment
    Alors une seule réussit

  @R-SPA-42
  Scénario: Refuser un fichier au-delà de 500 Mo
    Étant donné un compte gratuit dont les fichiers pèsent 500 Mo, corbeille comprise
    Quand le MJ ajoute une image à un document
    Alors l'image est refusée, avec la limite
    Et aucun fichier ni document n'est supprimé
    Et il peut encore écrire du texte

  @R-SPA-42 @R-SPA-14
  Scénario: Effacer définitivement libère la place
    Étant donné un compte gratuit à la limite de 500 Mo, dont une campagne avec images est en corbeille
    Quand l'effacement régulier efface cette campagne
    Alors ses fichiers image n'existent plus
    Et le MJ peut de nouveau ajouter une image
```

## Archiver et désarchiver

Ces scénarios viennent de UC-02 ; aucune story ne les porte.

```gherkin
Fonctionnalité: Archivage d'un espace

  @RB-02-21
  Scénario: Ne pas archiver pendant une session
    Étant donné un espace qui a une session LIVE
    Quand le propriétaire tente de l'archiver
    Alors l'archivage est refusé
    Et un message lui demande de clore la session d'abord

  @RB-02-08 @RB-02-09 @RB-02-22
  Scénario: Désarchiver rend l'espace tel qu'il était
    Étant donné un espace archivé dont le propriétaire n'a pas atteint sa limite
    Quand il le désarchive
    Alors l'espace redevient ACTIVE
    Et son contenu est inchangé et de nouveau modifiable

  @RB-02-23
  Scénario: Ne pas désarchiver au-delà de la limite
    Étant donné un MJ avec un compte gratuit, 3 espaces partagés actifs et un espace archivé
    Quand il tente de désarchiver ce dernier
    Alors la demande est refusée, avec le message de limite
    Et l'espace reste archivé, sans aucun changement

  @R-SPA-10
  Scénario: Un membre lit un espace archivé
    Étant donné un joueur membre d'un espace archivé
    Quand il ouvre un document PUBLIC
    Alors il le lit

  @R-SPA-10
  Scénario: Personne n'écrit dans un espace archivé
    Étant donné un espace archivé
    Quand son propriétaire tente de modifier un document
    Alors la réponse est 409

  @R-SPA-10 @RB-11-07 @RB-11-11 @R-SPA-36
  Plan du scénario: Retirer un accès dans un espace archivé
    Étant donné un espace archivé, avec un membre, un lien ACTIVE et un accès invité en cours
    Quand son propriétaire choisit de <action>
    Alors <résultat>
    Et l'espace reste archivé

    Exemples:
      | action                  | résultat                             |
      | retirer le membre       | le membre ne lit plus l'espace       |
      | révoquer le lien        | l'invitation passe à REVOKED         |
      | révoquer l'accès invité | l'invité n'a plus accès à la session |

  @R-SPA-10 @RB-11-01 @RB-11-16
  Plan du scénario: Ne rien ajouter dans un espace archivé
    Étant donné un espace archivé qui a un membre
    Quand son propriétaire tente de <action>
    Alors la réponse est 409

    Exemples:
      | action                             |
      | créer une invitation               |
      | associer un personnage à ce membre |

  @R-SPA-10 @R-SPA-53
  Scénario: Créer un compte depuis une session dont l'espace vient d'être archivé
    Étant donné une invitée dont l'accès est encore valide, dans un espace que le MJ vient d'archiver
    Quand elle crée son compte depuis la vue joueur
    Alors son accès est relié à son compte, avec la même échéance
    Et aucune appartenance PENDING n'est créée
    Et l'écran lui dit qu'aucune demande n'est partie

  @R-SPA-10 @R-SPA-37
  Scénario: Refuser une demande dans un espace archivé, sans pouvoir l'accepter
    Étant donné un espace archivé qui a une demande PENDING
    Quand son propriétaire tente de l'accepter
    Alors la réponse est 409
    Et la demande reste PENDING
    Quand il la refuse
    Alors la demande passe à REMOVED

  @R-SPA-10 @R-SPA-11
  Scénario: Supprimer un espace archivé
    Étant donné un espace archivé
    Quand son propriétaire le supprime et confirme
    Alors l'espace passe en corbeille

  @RB-11-09 @RB-09-08
  Scénario: Le lien d'un espace archivé ne sert plus
    Étant donné une invitation ACTIVE d'un espace archivé
    Quand une personne sans accès à cet espace ouvre le lien
    Alors elle voit « Ce lien n'est pas utilisable »
    Et rien n'est dit de l'espace

  @RB-11-06 @RB-11-09
  Scénario: Le lien d'un espace archivé laisse entrer un membre
    Étant donné une invitation ACTIVE d'un espace archivé
    Quand un joueur membre, connecté, ouvre le lien
    Alors l'espace s'ouvre en lecture seule
    Et aucune utilisation du lien n'est comptée

  @R-SPA-12 @RB-11-09 @RB-09-08
  Scénario: Le lien d'un espace en corbeille ne sert plus
    Étant donné une invitation ACTIVE d'un espace en corbeille
    Quand un joueur ouvre le lien
    Alors il voit « Ce lien n'est pas utilisable »
    Et rien n'est dit de l'espace

  @RB-11-09
  Scénario: Le lien sert de nouveau après le désarchivage
    Étant donné une invitation ACTIVE d'un espace archivé
    Quand le propriétaire désarchive l'espace
    Et un joueur ouvre le lien
    Alors le lien est accepté
```

## Supprimer et restaurer un espace

Ces scénarios viennent des règles ; aucune story ne les porte.

De « Supprimer son compte efface ses espaces », `SpaceErasureTests` couvre l'effacement sans délai de la campagne et
`FolderErasureTests` celui de ses dossiers et de ses documents ; l'espace personnel, les images et les membres attendent
leur code.

```gherkin
Fonctionnalité: Corbeille des espaces

  @R-SPA-11 @R-SPA-12 @R-SPA-16
  Scénario: Supprimer met en corbeille
    Étant donné le propriétaire d'une campagne qui a un membre
    Quand il supprime la campagne et confirme
    Alors l'écran confirme et donne la date d'effacement
    Et la campagne est introuvable pour le membre
    Et le propriétaire la retrouve dans la restauration

  @R-SPA-40
  Scénario: Ne pas supprimer pendant une session
    Étant donné une campagne qui a une session LIVE
    Quand son propriétaire la supprime
    Alors la demande est refusée, et l'écran propose de terminer la session
    Et la campagne ne change pas

  @R-SPA-13
  Scénario: Restaurer pendant 30 jours
    Étant donné une campagne archivée, puis supprimée il y a 29 jours
    Quand son propriétaire la restaure
    Alors elle est de nouveau archivée, avec tout son contenu

  @R-SPA-13 @R-SPA-08
  Scénario: Ne pas restaurer au-delà de la limite
    Étant donné un MJ avec un compte gratuit, 3 espaces partagés actifs et une campagne supprimée quand elle était active
    Quand il tente de la restaurer
    Alors la demande est refusée, avec le message de limite
    Et la campagne reste en corbeille

  @R-SPA-14 @R-SPA-15
  Scénario: Effacer après 30 jours
    Étant donné une campagne supprimée il y a plus de 30 jours
    Quand l'effacement régulier est passé
    Alors rien ne reste d'elle, ni dans espaces, ni dans bibliothèque, ni dans sessions, ni parmi les fichiers
    Et elle ne peut plus être restaurée

  @R-SPA-15
  Scénario: Restaurer au moment de l'effacement
    Étant donné une campagne supprimée il y a plus de 30 jours, pas encore effacée
    Quand son propriétaire la restaure pendant que l'effacement régulier la traite
    Alors elle est soit restaurée avec tout son contenu, soit effacée en entier

  @R-SPA-17 @R-SPA-18
  Scénario: Supprimer son compte efface ses espaces
    Étant donné une personne propriétaire d'une campagne et membre de celle de Thomas
    Quand elle supprime son compte
    Alors son espace personnel et sa campagne sont effacés sans délai, images comprises
    Et elle n'est plus membre de la campagne de Thomas
    Et son personnage y reste

  @R-SPA-45
  Scénario: Prévenir les membres d'une campagne effacée avec un compte
    Étant donné une campagne dont Nadia est membre, et une autre déjà en corbeille
    Quand leur propriétaire supprime son compte
    Alors Nadia reçoit un e-mail qui nomme la première campagne et dit qu'elle est effacée
    Et il ne nomme pas la personne qui a supprimé son compte
    Et aucun e-mail ne parle de la campagne en corbeille

  @R-SPA-45
  Scénario: L'e-mail aux membres échoue
    Étant donné que le service d'e-mail ne répond pas
    Quand le propriétaire d'une campagne supprime son compte
    Alors la campagne est effacée quand même
```

## US-11-01 — Créer un lien d'invitation

En tant que MJ, je veux créer un lien pour mon espace, afin d'inviter mes joueurs par le moyen que je veux.

```gherkin
Fonctionnalité: Création d'un lien d'invitation

  @US-11-01 @RB-11-01 @RB-11-02 @RB-11-04 @CR-UC11-01
  Scénario: Créer un lien d'espace
    Étant donné qu'Émilie est propriétaire de la campagne « Les Ombres du Passé »
    Quand elle choisit « Créer un lien » dans les paramètres de la campagne
    Alors un lien d'espace est créé
    Et elle peut le copier, avec un retour visible
    Et l'invitation est dans la liste, avec le statut ACTIVE et des utilisations illimitées

  @US-11-01 @RB-11-02
  Scénario: Limiter un lien
    Étant donné que Thomas crée un lien valable 7 jours et 5 utilisations
    Quand un joueur a rejoint par ce lien
    Alors la liste montre la date d'expiration et 4 utilisations restantes

  @US-11-01 @RB-11-03 @RB-09-11 @RB-09-16 @R-SPA-22
  Scénario: Rejoindre avec un compte
    Étant donné un lien d'espace valide et un joueur connecté
    Quand il ouvre le lien
    Alors il est membre ACTIVE avec le rôle PLAYER, sans autre accord du MJ

  @US-11-01 @RB-09-21 @R-SPA-09
  Scénario: Un lien d'espace à la limite de joueurs
    Étant donné un compte gratuit dont une session a déjà 6 joueurs
    Quand une personne connectée, non membre, ouvre un lien d'espace valide
    Alors elle ne devient pas membre et voit « Ce lien n'est pas utilisable »
    Et le lien ne compte pas d'utilisation de plus
    Et le MJ voit que la limite de 6 joueurs est atteinte

  @R-SPA-49
  Plan du scénario: L'écran d'un lien dit qui invite
    Étant donné un <lien> utilisable de la campagne "Les Brumes", dont Thomas est propriétaire
    Quand une personne non connectée l'ouvre
    Alors elle voit le nom "Les Brumes" et celui de Thomas, avant de rien saisir
    Et le nom de la session n'est ni affiché, ni dans la réponse du serveur

    Exemples:
      | lien            |
      | lien d'espace   |
      | lien de session |

  @US-11-01 @RB-09-12
  Scénario: Rejoindre sans compte
    Étant donné un lien d'espace valide et une personne sans compte
    Quand elle ouvre le lien
    Alors elle est invitée à créer un compte
    Et une fois le compte ouvert, elle est membre de cet espace

  @US-11-01 @R-SPA-21 @CR-UC11-02
  Scénario: Créer un lien de session
    Étant donné que Thomas conduit la session « Session 04 »
    Quand il crée un lien depuis la vue session
    Alors ce lien vise cette seule session
    Et aucun accès n'existe tant que personne ne l'a ouvert

  @US-11-01 @R-SPA-43
  Scénario: Un lien de session ne porte pas de personnage
    Étant donné un lien de session partagé à toute la table
    Quand deux invités entrent par ce lien
    Alors aucun des deux n'a de personnage
    Et Thomas associe à chacun le sien

  @US-11-01 @RB-11-06 @CR-UC11-03
  Scénario: Un membre ouvre un lien d'espace
    Étant donné un joueur déjà membre ACTIVE
    Quand il ouvre un lien d'espace valide
    Alors l'espace s'ouvre
    Et aucun doublon n'est créé
    Et le lien ne compte pas d'utilisation de plus
    Et le MJ voit dans la liste qu'il est déjà membre

  @US-11-01 @RB-11-06
  Plan du scénario: Un membre ouvre un lien qui ne fait plus entrer personne
    Étant donné un joueur membre ACTIVE, connecté, et un lien de son espace <état>
    Quand il ouvre ce lien
    Alors il voit <résultat>
    Et le lien ne compte pas d'utilisation de plus

    Exemples:
      | état                           | résultat                         |
      | expiré                         | son espace                       |
      | épuisé                         | son espace                       |
      | révoqué                        | son espace                       |
      | dont l'espace est en corbeille | « Ce lien n'est pas utilisable » |

  @US-11-01 @R-SPA-55
  Scénario: Retrouver tous les liens actifs
    Étant donné un espace avec trois liens d'espace actifs, un lien de session actif et un lien révoqué
    Quand le MJ ouvre la gestion des membres
    Alors les quatre liens actifs y sont, chacun avec « Copier » et « Révoquer »
    Et le lien révoqué n'a ni « Copier », ni « Révoquer »
    Quand il ouvre les paramètres de l'espace
    Alors seul le plus récent des liens d'espace actifs y est, avec un renvoi à la liste complète

  @US-11-01 @RB-11-05 @RB-11-10 @CR-UC11-04
  Scénario: Une invitation expirée ne se réactive pas
    Étant donné une invitation dont la date est passée
    Quand le MJ ouvre la liste des invitations
    Alors elle est marquée EXPIRED
    Et aucune réactivation n'est proposée
    Et il peut créer un nouveau lien

  @US-11-01 @RB-11-05
  Scénario: La dernière utilisation épuise le lien
    Étant donné un lien à une seule utilisation, déjà utilisé
    Quand un autre joueur l'ouvre
    Alors il voit « Ce lien n'est pas utilisable »
    Et l'invitation est marquée EXPIRED
```

## US-11-02 — Révoquer une invitation

En tant que MJ, je veux révoquer une invitation, afin qu'elle ne serve plus.

```gherkin
Fonctionnalité: Révocation d'une invitation

  @US-11-02 @RB-11-07 @RB-11-08 @CR-UC11-05
  Scénario: Révoquer un lien actif
    Étant donné que Thomas a créé un lien dont le statut est ACTIVE
    Quand il choisit « Révoquer »
    Alors l'invitation passe à REVOKED
    Et le lien ne donne plus de nouvel accès, dès cet instant

  @US-11-02 @RB-11-09 @RB-09-08 @RB-09-09 @CR-UC11-06 @CR-TRANS-10 @CR-TRANS-15
  Scénario: Ouvrir un lien révoqué
    Étant donné une invitation REVOKED
    Quand un joueur sans accès à l'espace ouvre le lien
    Alors il voit « Ce lien n'est pas utilisable », avec l'invitation à contacter le MJ
    Et la réponse est la même que pour un lien qui n'a jamais existé

  @US-09-02 @R-SPA-47 @R-SPA-19 @RB-09-08
  Plan du scénario: La cause d'un refus va dans les journaux
    Étant donné un lien refusé parce que <cause>
    Quand un joueur l'ouvre
    Alors il voit « Ce lien n'est pas utilisable », sans la cause
    Et les journaux donnent la cause et <identifiant>
    Et le jeton n'y figure pas

    Exemples:
      | cause                                            | identifiant                    |
      | sa date est passée                               | l'identifiant de l'invitation  |
      | toutes ses utilisations ont servi                | l'identifiant de l'invitation  |
      | le MJ l'a révoqué                                | l'identifiant de l'invitation  |
      | sa session est terminée depuis plus de 24 heures | l'identifiant de l'invitation  |
      | l'espace est archivé                             | l'identifiant de l'invitation  |
      | l'espace est en corbeille                        | l'identifiant de l'invitation  |
      | la table est complète                            | l'identifiant de l'invitation  |
      | le joueur a été retiré après sa création         | l'identifiant de l'invitation  |
      | l'accès de ce compte à la session a été révoqué  | l'identifiant de l'invitation  |
      | il est mal formé                                 | aucun identifiant d'invitation |

  @US-11-02 @RB-11-10 @CR-UC11-07
  Scénario: Une invitation révoquée ne se réactive pas
    Étant donné une invitation REVOKED
    Quand le MJ ouvre la liste des invitations
    Alors aucune option « Réactiver » n'est proposée
    Et une option « Nouveau lien » est disponible

  @US-11-02 @R-SPA-23
  Scénario: Révoquer un lien garde les membres entrés par lui
    Étant donné un joueur devenu membre par un lien
    Quand le MJ révoque ce lien
    Alors le joueur reste membre
```

## US-11-03 — Retirer un membre

En tant que MJ, je veux retirer un membre, afin de lui ôter l'accès sans perdre ce qui appartient à la partie.

```gherkin
Fonctionnalité: Retrait d'un membre

  @US-11-03 @RB-11-11 @RB-11-12 @CR-UC11-08 @CR-TRANS-15
  Scénario: Retirer un membre
    Étant donné que Julien est membre ACTIVE de l'espace de Thomas
    Quand Thomas choisit « Retirer » pour Julien et confirme
    Alors Julien passe à REMOVED
    Et l'espace répond 404 à Julien dès sa requête suivante

  @US-11-03 @RB-11-13 @RB-11-15 @CR-UC11-09
  Scénario: Le personnage reste
    Étant donné que Julien a un personnage dans l'espace
    Quand Thomas retire Julien
    Alors le personnage reste dans l'espace

  @US-11-03 @RB-11-14 @RB-11-15 @R-SPA-24 @CR-UC11-10
  Scénario: Réinviter un membre retiré
    Étant donné que Julien est REMOVED
    Quand Thomas crée un nouveau lien d'espace et que Julien l'ouvre
    Alors Julien est de nouveau membre ACTIVE, sans doublon
    Et son ancien personnage peut lui être associé de nouveau

  @US-11-03 @R-SPA-25 @CR-UC11-11 @CR-TRANS-15
  Scénario: Un ancien lien ne fait pas revenir un membre retiré
    Étant donné un lien d'espace toujours actif, créé avant le retrait de Julien
    Quand Julien l'ouvre
    Alors il voit « Ce lien n'est pas utilisable »
    Et il reste REMOVED

  @US-11-03 @R-SPA-25
  Scénario: Un ancien lien de session ne fait pas revenir un membre retiré
    Étant donné un lien de session toujours actif, créé avant le retrait de Julien
    Quand Julien l'ouvre avec son compte
    Alors il voit « Ce lien n'est pas utilisable »
    Et aucun accès invité n'est créé

  @US-11-03 @RB-11-12 @R-SPA-31
  Scénario: Retirer un membre coupe aussi son accès d'invité
    Étant donné que Julien, entré comme invité, a créé son compte puis est devenu membre
    Et que la session est close depuis moins de 24 heures
    Quand Thomas retire Julien
    Alors la session répond 404 à Julien dès sa requête suivante

  @US-11-03 @R-SPA-38 @RB-11-12 @RB-11-14
  Scénario: Après un retrait, seul un lien d'espace fait revenir
    Étant donné que Thomas a retiré Julien, dont l'accès invité à la session a été révoqué du même coup
    Quand Julien ouvre un nouveau lien de cette session
    Alors il voit « Ce lien n'est pas utilisable »
    Quand il ouvre un nouveau lien d'espace
    Alors il est de nouveau membre ACTIVE

  @US-11-03 @R-SPA-01
  Scénario: Le propriétaire ne se retire pas
    Étant donné que Thomas est propriétaire de l'espace
    Quand il tente de se retirer des membres
    Alors la demande est refusée
    Et il reste OWNER
```

## US-11-04 — Associer un personnage

En tant que MJ, je veux associer un membre à un personnage, afin qu'il lise sa fiche.

```gherkin
Fonctionnalité: Association d'un personnage

  @US-11-04 @RB-11-16 @RB-11-19 @CR-UC11-12
  Scénario: Associer un membre à un personnage
    Étant donné que Sophie est membre ACTIVE de l'espace de Thomas
    Et que la fiche GM_ONLY d'« Aelindra » s'y trouve
    Quand Thomas associe Sophie à Aelindra
    Alors Sophie lit la fiche d'Aelindra dans sa vue

  @US-11-04 @RB-11-17
  Scénario: Associer plusieurs personnages
    Étant donné que Sophie est déjà associée à Aelindra
    Quand Thomas lui associe aussi « Borin »
    Alors Sophie lit les deux fiches

  @US-11-04 @RB-11-18 @CR-UC11-13
  Scénario: Un personnage n'a qu'un joueur
    Étant donné qu'Aelindra est associée à Sophie
    Quand Thomas tente de l'associer à un autre membre
    Alors la demande est refusée
    Et un message dit qu'Aelindra est déjà associée à Sophie

  @US-11-04 @RB-11-18 @RB-11-19 @R-SPA-31
  Scénario: Une association préparée prend effet à l'activation
    Étant donné un membre PENDING associé à Aelindra
    Quand Thomas tente d'associer Aelindra à Sophie
    Alors la demande est refusée
    Quand Thomas accepte le membre PENDING
    Alors celui-ci lit la fiche d'Aelindra, sans autre geste du MJ

  @US-11-04 @RB-11-20 @R-SPA-27 @CR-UC11-14 @CR-TRANS-08
  Scénario: Un nouvel invité reprend un personnage
    Étant donné que l'accès du précédent invité d'Aelindra a pris fin
    Et qu'un document PLAYER_PRIVATE de son ancien joueur existe
    Quand Thomas associe un nouvel invité à Aelindra
    Alors cet invité lit la fiche d'Aelindra
    Et le document PLAYER_PRIVATE lui répond 404

  @US-11-04 @RB-11-21 @CR-UC11-15
  Scénario: Dissocier sans supprimer
    Étant donné que Sophie est associée à la fiche GM_ONLY d'Aelindra
    Quand Thomas les dissocie
    Alors Aelindra reste dans l'espace
    Et Sophie ne lit plus sa fiche

  @US-11-04 @R-SPA-26
  Scénario: Seul un personnage joueur s'associe
    Étant donné un document de type NPC de l'espace
    Quand Thomas tente de l'associer à Sophie
    Alors la demande est refusée
```

## Accès invité : règles communes

L'entrée de l'invité (US-09-01 à US-09-04) est vérifiée dans la feature sessions. Les scénarios ci-dessous
couvrent ce que l'agrégat `GuestAccess` garantit en plus.

```gherkin
Fonctionnalité: Accès invité

  @RB-09-03 @R-SPA-28
  Scénario: Une personne connectée, non membre, ouvre un lien de session
    Étant donné un lien de session valide
    Et une personne connectée qui n'est pas membre de l'espace
    Quand elle ouvre le lien
    Alors elle reçoit un accès invité relié à son compte, sans saisir de nom
    Et elle n'atteint que cette session
    Et elle ne devient pas membre

  @RB-09-03 @R-SPA-39
  Plan du scénario: Revenir par un lien de session qui ne fait plus entrer personne
    Étant donné une personne <compte> dont l'accès à la session est encore valide
    Et le lien de cette session, <état>
    Quand elle rouvre ce lien dans le même navigateur
    Alors elle voit <résultat>
    Et aucun autre accès n'est créé

    Exemples:
      | compte      | état                           | résultat                         |
      | sans compte | expiré                         | la session                       |
      | sans compte | épuisé                         | la session                       |
      | sans compte | révoqué                        | la session                       |
      | avec compte | épuisé                         | la session                       |
      | sans compte | dont l'espace est en corbeille | « Ce lien n'est pas utilisable » |

  @R-SPA-54
  Plan du scénario: Ce qu'un joueur reçoit de l'espace
    Étant donné une campagne avec une description et un système de jeu
    Quand <personne> la lit
    Alors la réponse du serveur donne son nom et son type
    Et elle ne contient ni la description, ni le système de jeu

    Exemples:
      | personne                 |
      | un membre PLAYER         |
      | un invité avec un compte |
      | un invité sans compte    |

  @R-SPA-28 @RB-09-06
  Scénario: Révoquer un invité sans toucher aux autres
    Étant donné deux invités entrés par le même lien de session
    Quand le MJ révoque l'accès du premier
    Alors le premier reçoit 404 dès sa requête suivante
    Et le second garde son accès

  @R-SPA-44
  Scénario: Le cookie d'un invité ne sert qu'aux routes des invités
    Étant donné un invité sans compte, entré par un lien de session
    Quand il lit un document PUBLIC
    Alors la réponse est 200
    Quand il appelle une route réservée aux comptes
    Alors la réponse est 401
    Et le script de la page ne peut pas lire son cookie

  @R-SPA-44
  Scénario: Deux sessions dans le même navigateur
    Étant donné une personne sans compte, entrée dans deux sessions par deux liens
    Quand elle ouvre l'une puis l'autre
    Alors elle lit les deux
    Quand le MJ révoque son accès à la première
    Alors elle lit encore la seconde

  @R-SPA-44
  Scénario: Une écriture venue d'un autre site
    Étant donné un invité sans compte
    Quand un autre site envoie une écriture avec son cookie
    Alors la demande est refusée et rien n'est enregistré

  @R-SPA-44
  Scénario: La base ne contient pas le jeton d'un invité
    Étant donné un invité sans compte, entré par un lien de session
    Quand on lit son accès en base
    Alors on y trouve l'empreinte du jeton, jamais le jeton

  @R-SPA-33
  Scénario: Un invité n'atteste pas son âge
    Étant donné une personne sans compte qui ouvre un lien de session valide
    Quand elle donne un nom sans attester avoir au moins 16 ans
    Alors aucun accès n'est créé et son nom n'est pas enregistré
    Et l'écran dit que l'attestation est nécessaire

  @R-SPA-20
  Scénario: Trop de liens essayés
    Étant donné la valeur de départ de 60 ouvertures par minute, et une adresse qui a ouvert 60 liens en une minute
    Quand elle en ouvre un autre dans la même minute
    Alors la demande est refusée, que le lien existe ou non
    Quand la minute est passée
    Alors elle peut de nouveau ouvrir un lien

  @R-SPA-31 @RB-09-01
  Scénario: Un accès converti garde son échéance
    Étant donné un invité qui a créé son compte pendant la session
    Et une appartenance encore PENDING
    Quand 24 heures ont passé depuis la clôture de la session
    Alors il n'a plus accès à la session
    Et sa demande attend toujours l'accord du MJ

  @R-SPA-39 @RB-09-01
  Scénario: Un lien de session ouvert deux heures après la clôture
    Étant donné une session clôturée il y a 2 heures et son lien encore actif
    Quand une personne sans compte ouvre le lien et donne son nom
    Alors elle a accès à la session pendant encore 22 heures
    Quand une autre personne ouvre le même lien 24 heures après la clôture
    Alors elle voit « Ce lien n'est pas utilisable »

  @R-SPA-32
  Scénario: L'invité est informé avant de donner son nom
    Étant donné une personne sans compte qui ouvre un lien de session valide
    Quand l'écran d'entrée s'affiche
    Alors elle lit qui garde ses données, pourquoi, combien de temps et comment exercer ses droits
    Et elle lit ce qui est gardé : son nom, la partie rejointe, son personnage, et des traces techniques
    Et rien n'est enregistré sur elle avant qu'elle valide

  @RB-09-16 @R-SPA-37
  Scénario: Le MJ refuse un ancien invité
    Étant donné un invité qui a créé son compte, et sa demande PENDING
    Quand le MJ la refuse
    Alors la demande passe à REMOVED
    Et cette personne n'est pas membre de l'espace

  @R-SPA-51 @R-SPA-25
  Scénario: Un invité refusé garde sa session
    Étant donné un ancien invité refusé comme membre, dont l'accès n'est pas échu
    Quand il rouvre son lien de session, encore actif
    Alors la session s'ouvre, avec ses droits d'invité
    Et le lien ne compte pas d'utilisation de plus

  @R-SPA-51 @R-SPA-36 @R-SPA-38
  Scénario: Le MJ révoque un invité refusé
    Étant donné un ancien invité refusé comme membre, dont l'accès n'est pas échu
    Quand le MJ révoque cet accès
    Alors la session lui répond 404 dès sa requête suivante
    Et son lien de session affiche « Ce lien n'est pas utilisable »

  @RB-09-15
  Scénario: Retrouver sa session depuis le tableau de bord
    Étant donné un invité qui a créé son compte et quitté la session
    Quand il ouvre son tableau de bord avant l'échéance de son accès
    Alors une carte le ramène à la session
    Quand l'échéance est passée
    Alors la carte n'y est plus

  @R-SPA-53 @RB-09-15
  Plan du scénario: Créer un compte depuis la vue joueur
    Étant donné un invité sans compte, entré dans la session sous un nom
    Quand il choisit « Créer un compte » dans la vue joueur et arrive à un compte <compte>
    Alors son accès passe à CONVERTED, avec la même échéance
    Et une demande PENDING attend le MJ

    Exemples:
      | compte                     |
      | neuf                       |
      | retrouvé, qu'il avait déjà |

  @R-SPA-53 @R-SPA-50
  Plan du scénario: Passer par son compte depuis l'écran du lien n'envoie pas de demande
    Étant donné une personne qui ouvre un lien de session valide, sans être membre de l'espace
    Quand elle choisit <geste> sur l'écran du lien
    Alors elle entre avec un accès ACTIVE relié à son compte
    Et aucune appartenance PENDING n'est créée

    Exemples:
      | geste               |
      | « Se connecter »    |
      | « Créer un compte » |

  @R-SPA-50 @RB-09-03
  Scénario: Se connecter depuis le lien de session
    Étant donné une personne qui a un compte, sans être connectée ni membre de l'espace
    Quand elle ouvre un lien de session et choisit « Se connecter »
    Alors, une fois connectée, elle revient à la session sans donner de nom
    Et son accès invité est relié à son compte

  @RB-09-15 @RB-09-03
  Scénario: La carte vaut aussi pour un compte existant
    Étant donné une personne entrée dans une session par un lien, avec un compte qu'elle avait déjà
    Quand elle ouvre son tableau de bord avant l'échéance de son accès
    Alors une carte la ramène à la session

  @R-SPA-52 @R-SPA-09
  Scénario: Se connecter après être entré sous un nom
    Étant donné une personne entrée dans une session sous un nom, et qui a un compte sans accès à cette session
    Quand elle rouvre le lien et se connecte
    Alors son accès est relié à son compte, et aucun autre n'est créé
    Et elle compte une fois dans la limite de 6 joueurs

  @R-SPA-52 @R-SPA-09
  Scénario: Se connecter avec un compte qui a déjà accès
    Étant donné une personne entrée dans une session sous un nom, et dont le compte a déjà accès à cette session
    Quand elle rouvre le lien et se connecte
    Alors elle entre avec l'accès de son compte
    Et l'accès du navigateur passe à REVOKED
    Et elle compte une fois dans la limite de 6 joueurs

  @R-SPA-52 @R-SPA-27
  Plan du scénario: Le personnage de l'accès révoqué
    Étant donné une personne entrée sous un nom, à qui le MJ a associé "Veran"
    Et dont le compte a déjà accès à cette session, <personnage du compte>
    Quand elle rouvre le lien et se connecte
    Alors l'accès de son compte porte <personnage gardé>
    Et "Veran" est <état de Veran>

    Exemples:
      | personnage du compte | personnage gardé | état de Veran            |
      | sans personnage      | "Veran"          | associé à cette personne |
      | avec "Aelindra"      | "Aelindra"       | libre, sans joueur       |

  @R-SPA-50
  Scénario: La connexion échoue depuis le lien de session
    Étant donné une personne qui a choisi « Se connecter » sur un lien de session
    Quand sa connexion est refusée
    Alors aucun accès n'est créé
    Et elle peut encore entrer en donnant un nom

  @R-SPA-41 @RB-11-18
  Scénario: Un invité garde son personnage en devenant membre
    Étant donné un invité associé au personnage "Veran", qui a créé son compte
    Quand le MJ veut associer "Veran" à un autre joueur
    Alors l'association est refusée, car la demande de l'invité le réserve
    Quand le MJ accepte la demande
    Alors le nouveau membre est associé à "Veran"

  @RB-09-21 @RB-09-16
  Scénario: Accepter un invité au-delà de la limite
    Étant donné un compte gratuit, une demande PENDING et une session où 6 autres joueurs ont un accès
    Quand le MJ accepte la demande
    Alors il voit que la limite de 6 joueurs est atteinte
    Et la demande reste PENDING

  @R-SPA-09 @RB-09-21
  Scénario: Membres et invités comptent ensemble
    Étant donné une session d'un compte gratuit avec 4 membres et 2 invités
    Quand une septième personne ouvre le lien de session
    Alors elle voit « Ce lien n'est pas utilisable »
    Et ce refus n'ajoute rien à ce que l'écran du lien montrait déjà : le nom de l'espace et celui du MJ
    Et le MJ voit que la limite de 6 joueurs est atteinte

  @RB-09-18 @R-SPA-34 @R-SPA-35 @CR-TRANS-17
  Scénario: Effacer les données d'un invité
    Étant donné un accès invité terminé depuis plus de 90 jours
    Quand l'effacement régulier est passé
    Alors son nom et son accès n'existent plus
    Et les journaux liés à cet invité ont disparu 30 jours après la fin de l'accès
```

## Accès direct par identifiant

Ces cas complètent ceux de
[l'accès aux espaces](../../architecture/acces-aux-espaces.md#les-cas-daccès-direct-par-identifiant). Un joueur
ne voit ni les invitations ni les membres : les viser par leur identifiant répond `404`, comme s'ils
n'existaient pas. Créer une invitation ne vise rien de caché : la réponse est `403`.

```gherkin
Fonctionnalité: Accès direct par identifiant

  @RB-11-07 @CR-UC11-16 @CR-TRANS-14
  Scénario: Un joueur tente de révoquer une invitation
    Étant donné un membre PLAYER et une invitation du même espace
    Quand il tente de la révoquer par son identifiant
    Alors la réponse est 404
    Et l'invitation reste ACTIVE

  @RB-11-11 @CR-UC11-17 @CR-TRANS-14
  Scénario: Un joueur tente de retirer un membre
    Étant donné deux membres PLAYER du même espace
    Quand l'un tente de retirer l'autre par son identifiant
    Alors la réponse est 404
    Et l'autre reste membre

  @RB-11-16 @CR-UC11-18 @CR-TRANS-14
  Scénario: Un joueur tente d'associer un personnage
    Étant donné un membre PLAYER
    Quand il tente d'associer un membre à un personnage
    Alors la réponse est 404
    Et aucune association n'est créée

  @RB-11-01 @CR-TRANS-14
  Scénario: Un joueur tente de créer une invitation
    Étant donné un membre PLAYER
    Quand il tente de créer une invitation pour son espace
    Alors la réponse est 403

  @RB-11-01 @RB-11-07 @RB-11-11 @RB-01-16 @R-SPA-44 @CR-TRANS-14
  Plan du scénario: Un invité tente de gérer les accès
    Étant donné un invité <compte>, dont l'accès est ACTIVE
    Quand il tente de <action>
    Alors la réponse est <réponse>

    Exemples:
      | compte      | action                  | réponse |
      | avec compte | créer une invitation    | 404     |
      | avec compte | révoquer une invitation | 404     |
      | avec compte | retirer un membre       | 404     |
      | avec compte | exporter l'espace       | 404     |
      | sans compte | créer une invitation    | 401     |
      | sans compte | révoquer une invitation | 401     |
      | sans compte | retirer un membre       | 401     |
      | sans compte | exporter l'espace       | 401     |

  @RB-11-07 @CR-TRANS-14
  Scénario: Viser l'invitation d'un autre espace
    Étant donné un MJ propriétaire de l'espace A
    Et une invitation de l'espace B, dont il n'est pas membre
    Quand il tente de la révoquer par la route de l'espace A
    Alors la réponse est 404

  @R-SPA-11 @CR-TRANS-14
  Plan du scénario: Viser un espace qui n'est pas le sien
    Étant donné une personne qui n'est pas membre de l'espace
    Quand elle tente de <action> cet espace par son identifiant
    Alors la réponse est 404, la même que pour un identifiant absent

    Exemples:
      | action    |
      | lire      |
      | archiver  |
      | supprimer |
      | restaurer |

  @R-SPA-11 @RB-01-16 @CR-TRANS-14
  Plan du scénario: Un joueur tente de gérer son espace
    Étant donné un membre PLAYER
    Quand il tente de <action> l'espace
    Alors la réponse est 403

    Exemples:
      | action      |
      | archiver    |
      | désarchiver |
      | supprimer   |
      | exporter    |

  @R-SPA-36 @R-SPA-37 @CR-TRANS-14
  Plan du scénario: Un joueur tente de décider d'un invité
    Étant donné un membre PLAYER, un accès invité et une appartenance PENDING du même espace
    Quand il tente de <action> par son identifiant
    Alors la réponse est 404

    Exemples:
      | action                  |
      | révoquer l'accès invité |
      | accepter la demande     |

  @R-SPA-12 @CR-TRANS-14
  Scénario: Un ancien membre vise un espace en corbeille
    Étant donné un espace en corbeille et l'un de ses membres
    Quand ce membre tente de le lire ou de le restaurer
    Alors la réponse est 404
```

## Règles sans scénario

| Règle | Comment on la vérifie |
|---|---|
| R-SPA-03 | Un test d'intégration : après le départ d'un membre, les documents de l'espace sont tous là. Le cas `PLAYER_PRIVATE` attend les notes du joueur |
| R-SPA-29 | Un test d'intégration : deux invités du même nom ont deux accès ; un test de composant pour le suffixe |
| R-SPA-30 | Un test d'intégration : un membre et un invité lisent la même session en même temps |
