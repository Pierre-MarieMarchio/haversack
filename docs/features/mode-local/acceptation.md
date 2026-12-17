---
type: feature
title: "Mode local : acceptation"
description: Les scénarios de recette du mode local et de la migration vers un compte, story par story.
---

# Mode local : acceptation

Aucun scénario n'est automatisé. Chaque étiquette renvoie à une story, à une [règle](regles.md) ou à un cas de
recette.

## US-01-01 — Démarrer sans compte

En tant que MJ, je veux commencer à utiliser Haversack sans créer de compte, afin de découvrir la valeur de
l'outil avant de m'engager.

```gherkin
# language: fr
Fonctionnalité: Démarrage sans compte

  @US-01-01 @RB-01-02 @CR-UC01-01
  Scénario: Le MJ choisit de commencer sans compte
    Étant donné que le MJ ouvre l'application pour la première fois
    Et que l'accueil propose les deux chemins sans en mettre un en avant
    Et qu'un message court y dit que les données restent dans ce navigateur, avec un lien vers la FAQ
    Quand il choisit « Commencer sans compte »
    Alors il arrive dans son espace personnel
    Et le message n'y est plus, mais le bandeau de confidentialité est affiché

  @US-01-01 @CR-UC01-02
  Scénario: Le message de démarrage ne bloque pas
    Étant donné que le MJ ouvre l'accueil pour la première fois et n'a pas réagi au message sur le stockage
    Quand il choisit « Commencer sans compte »
    Alors rien ne lui demande de confirmer qu'il l'a lu
    Et il peut créer du contenu aussitôt

  @US-01-01 @RB-01-01 @R-LOC-01 @R-LOC-03 @CR-UC01-03 @CR-TRANS-02
  Scénario: Le MJ crée une campagne en mode local
    Étant donné que le MJ est en mode local
    Et qu'il a déjà créé trois campagnes
    Quand il crée une quatrième campagne et y ajoute du contenu
    Alors la campagne et son contenu sont disponibles
    Et aucune requête n'est envoyée à l'API, démarrage compris

  @US-01-01 @RB-01-15 @CR-UC01-20 @CR-TRANS-02
  Scénario: Aucun secret n'est gardé
    Étant donné que le MJ utilise l'application en mode local
    Quand on inspecte tout le stockage du navigateur
    Alors on n'y trouve ni jeton, ni secret, ni identifiant de connexion

  @US-01-01 @RB-01-14
  Scénario: Le bandeau de confidentialité est toujours affiché
    Étant donné que le MJ est en mode local
    Et que le navigateur a garanti la conservation des données
    Quand il ouvre une page de préparation
    Alors le bandeau de confidentialité est affiché
    Et le bandeau de durabilité ne l'est pas
    Et le MJ peut travailler sans y répondre

  @US-01-01 @R-LOC-10 @R-LOC-13
  Scénario: Un contenu piégé ne s'exécute pas
    Étant donné qu'un bloc contient le texte « <script>alert(1)</script> »
    Quand le MJ ouvre le document
    Alors le texte s'affiche tel quel
    Et aucun script ne s'exécute
```

## US-01-02 — Retrouver ses données

En tant que MJ, je veux retrouver mes campagnes et mes contenus après avoir fermé le navigateur, afin de ne
pas perdre mon travail de préparation.

```gherkin
# language: fr
Fonctionnalité: Conservation des données locales

  @US-01-02 @RB-01-04 @CR-UC01-05
  Scénario: Retour après fermeture du navigateur
    Étant donné que le MJ a créé du contenu en mode local
    Et qu'il a fermé le navigateur
    Quand il rouvre l'application
    Alors ses campagnes et ses contenus sont disponibles

  @US-01-02 @RB-01-04 @RB-01-14 @R-LOC-05
  Scénario: Le navigateur ne garantit pas la conservation
    Étant donné que le navigateur refuse de garantir la conservation des données
    Quand le MJ entre en mode local
    Alors le bandeau de durabilité s'affiche et propose de créer un compte
    Et il reste séparé du bandeau de confidentialité
    Et le MJ peut continuer à travailler

  @US-01-02 @R-LOC-04
  Scénario: L'application s'ouvre sans réseau
    Étant donné que le MJ a déjà ouvert l'application une fois
    Et que le réseau est coupé
    Quand il rouvre l'application, crée un document et lance une session
    Alors tout fonctionne sans message d'erreur réseau

  @US-01-02 @R-LOC-12
  Scénario: Une nouvelle version garde les données
    Étant donné des données enregistrées par la version précédente du stockage
    Quand l'application se met à jour et s'ouvre
    Alors tous les espaces et documents sont présents et lisibles
```

## US-01-04 — Voir ce qu'un compte apporte

En tant que MJ en mode local, je veux voir quelles fonctions demandent un compte, afin de comprendre ce que
j'y gagnerais sans être bloqué.

```gherkin
# language: fr
Fonctionnalité: Fonctions en ligne visibles en mode local

  @US-01-04 @RB-01-06 @RB-01-07 @RB-01-08 @CR-UC01-06
  Scénario: Le partage est visible mais désactivé
    Étant donné que le MJ est en mode local
    Quand il arrive sur une fonction de partage (UC-08) ou d'accès des joueurs (UC-09)
    Alors la fonction est visible et désactivée
    Et une invite claire propose de créer un compte

  @US-01-04 @RB-01-07 @CR-UC01-07
  Scénario: Le MJ distingue ce qui demande un compte
    Étant donné que le MJ est en mode local
    Quand il parcourt l'application
    Alors les fonctions locales sont pleinement utilisables
    Et les fonctions en ligne se reconnaissent à une marque visible
    Et aucune n'est cachée
```

## US-01-05 — Créer un compte et migrer

En tant que MJ en mode local, je veux créer un compte depuis n'importe quelle page et y retrouver toutes mes
données, afin de passer en ligne sans perdre mon travail.

Ces scénarios couvrent aussi la part migration de US-10-01 et US-10-03. Le reste de ces stories est dans
[comptes](../comptes/acceptation.md).

```gherkin
# language: fr
Fonctionnalité: Migration des données locales vers un compte

  @US-01-05 @US-10-01 @RB-01-09 @RB-10-04 @R-LOC-18 @CR-UC01-08 @CR-UC10-01
  Scénario: Le MJ crée un compte depuis une invite
    Étant donné que le MJ est en mode local
    Et qu'il a deux espaces, des documents et des sessions terminées avec notes et épinglés
    Et qu'il a choisi une fonction qui demande un compte
    Quand il crée son compte et saisit le code reçu par e-mail
    Alors l'application lui montre les espaces trouvés et leur historique de session
    Quand il confirme la migration
    Alors il retrouve ses espaces et ses documents en ligne
    Et ses sessions passées se consultent, notes et épinglés en place

  @US-01-05 @RB-01-10 @CR-UC01-09
  Scénario: Le MJ crée un compte depuis les paramètres
    Étant donné que le MJ est en mode local
    Quand il crée un compte depuis les paramètres
    Alors la même confirmation puis la même migration lui sont proposées

  @US-01-05 @US-10-03 @RB-10-09 @CR-UC10-11
  Scénario: Première connexion avec Google et données locales
    Étant donné qu'une personne a des données locales et pas de compte
    Quand elle se connecte avec Google pour la première fois
    Alors l'application lui montre les espaces trouvés, avec titre, volume, date et historique de session
    Et rien n'est envoyé avant sa confirmation
    Quand elle confirme
    Alors ses espaces sont en ligne

  @US-01-05 @RB-01-09 @RB-10-04 @CR-UC01-10 @CR-TRANS-03
  Scénario: La confirmation précède la migration
    Étant donné que le MJ vient de créer un compte
    Et que des données locales existent
    Quand la création du compte se termine
    Alors les espaces sont présentés avec titre, type, volume, date et historique de session
    Et l'espace personnel y figure comme les autres
    Et l'application prévient que la configuration de la vue session sera à refaire
    Et aucune donnée n'est envoyée avant la confirmation

  @US-01-05 @R-LOC-31
  Scénario: Les compteurs d'usage attendent la confirmation
    Étant donné que le MJ vient de créer un compte et que l'appareil a des compteurs d'usage
    Quand la liste des espaces trouvés s'affiche
    Alors aucun compteur n'est parti
    Quand le MJ confirme la migration
    Alors les compteurs envoyés ne contiennent que des nombres et des dates

  @US-01-05 @RB-10-04 @CR-TRANS-03 @CR-TRANS-16
  Scénario: Le serveur refuse un import sans confirmation
    Étant donné un compte connecté
    Quand un import est demandé directement à l'API sans la confirmation
    Alors la demande est refusée
    Et rien n'est enregistré

  @US-01-05 @R-LOC-15 @R-LOC-28
  Scénario: Le MJ remet la migration à plus tard
    Étant donné que la liste des espaces trouvés est affichée
    Quand le MJ choisit « Plus tard »
    Alors il arrive sur son tableau de bord
    Et rien n'est envoyé ni effacé
    Et il peut reprendre la migration depuis son tableau de bord ou son profil

  @US-01-05 @R-LOC-16
  Scénario: Une session en cours bloque son espace
    Étant donné deux espaces locaux, dont un avec une session en cours
    Quand la liste des espaces trouvés s'affiche
    Alors l'espace bloqué ne peut pas être choisi et en donne la raison
    Et le MJ peut confirmer la migration de l'autre
    Quand il termine la session et revient
    Alors l'espace peut être choisi

  @US-01-05 @R-LOC-19 @RB-02-10 @RB-02-19
  Scénario: Plus d'espaces que le compte n'en accepte
    Étant donné un nouveau compte gratuit
    Et quatre campagnes et un espace personnel dans le navigateur
    Quand le MJ migre trois campagnes et l'espace personnel
    Alors les quatre espaces sont acceptés
    Et la quatrième campagne reste sur l'appareil
    Quand il ouvre de nouveau la liste des espaces trouvés
    Alors la case de cette campagne est désactivée, avec la limite du compte pour raison
    Et un import demandé directement à l'API est refusé, avec la même raison

  @US-01-05 @RB-01-11 @R-LOC-17 @R-LOC-23 @R-LOC-24 @R-LOC-25 @R-LOC-27 @R-LOC-29 @CR-UC01-11 @CR-TRANS-03
  Plan du scénario: Un espace est refusé
    Étant donné que le MJ a confirmé la migration de deux espaces
    Et que l'un d'eux contient <défaut>
    Quand la migration se termine
    Alors l'autre espace est en ligne
    Et rien de l'espace refusé n'est enregistré sur le serveur
    Et le rapport donne la raison pour cet espace
    Et ses données locales sont intactes
    Et le MJ peut réessayer après correction

    Exemples:
      | défaut                                    |
      | des propriétés de document invalides      |
      | un type de document inconnu               |
      | un lien vers un document absent           |
      | une version de format non reconnue        |

  @US-01-05 @R-LOC-26 @R-LOC-28
  Scénario: La migration reprend après une coupure, sans doublon
    Étant donné que le MJ a confirmé la migration de deux espaces
    Et que le réseau tombe après l'import du premier, avant la réponse du serveur
    Quand le MJ relance la migration
    Alors chacun des deux espaces existe une seule fois en ligne

  @US-01-05 @R-LOC-39 @R-LOC-26
  Plan du scénario: Un espace déjà importé n'est pas effacé à tort
    Étant donné un espace importé, dont la réponse du serveur s'est perdue
    Et que, depuis, <changement>
    Quand le MJ relance la migration
    Alors la copie locale est intacte
    Et le rapport dit pourquoi l'espace n'est pas traité comme migré
    Et le MJ peut l'exporter ou l'importer comme un nouvel espace

    Exemples:
      | changement                                          |
      | son contenu a changé sur l'appareil                 |
      | l'espace en ligne a été effacé définitivement       |
      | l'espace en ligne a été mis en corbeille            |

  @US-01-05 @R-LOC-41 @R-LOC-22 @R-LOC-26
  Scénario: Un espace personnel modifié après son import
    Étant donné un espace personnel importé, dont la réponse du serveur s'est perdue
    Et que, depuis, le MJ y a modifié un document sur l'appareil
    Quand il relance la migration
    Alors rien n'est écrit en ligne et la copie locale est intacte
    Et le rapport propose d'exporter l'espace ou de le verser dans un dossier à part
    Quand il choisit de le verser
    Alors l'espace personnel du compte a un nouveau dossier « Import du », suivi de la date, avec ces documents
    Et les documents déjà en ligne n'ont pas changé
    Et le compte a toujours un seul espace personnel
    Quand la même demande est envoyée de nouveau
    Alors aucun deuxième dossier n'est créé

  @US-01-05 @R-LOC-37 @R-LOC-06
  Scénario: La copie locale est effacée après l'import
    Étant donné que la liste des espaces trouvés est affichée
    Et qu'elle annonce l'effacement de la copie locale et propose d'exporter avant
    Quand le MJ migre tous ses espaces et que le serveur les confirme
    Alors aucun de ces espaces n'est encore lisible dans le navigateur
    Quand il se déconnecte et rouvre l'application
    Alors l'accueil s'affiche, sans parler de données introuvables

  @US-01-05 @R-LOC-03
  Scénario: Après une déconnexion, l'application n'appelle plus l'API
    Étant donné qu'une personne s'est connectée, puis déconnectée, sur cet appareil
    Quand elle rouvre l'application et commence sans compte
    Alors aucune requête n'est envoyée à l'API

  @US-01-05 @R-LOC-03
  Plan du scénario: Le témoin de connexion suit l'état de la connexion
    Étant donné qu'un compte s'est connecté sur cet appareil
    Et que <événement>
    Quand la personne rouvre l'application
    Alors l'application <appel> l'API

    Exemples:
      | événement                                              | appel           |
      | le serveur a refusé de renouveler la connexion         | n'appelle pas   |
      | la personne a supprimé son compte                      | n'appelle pas   |
      | le renouvellement a échoué faute de réseau             | appelle         |

  @US-01-05 @R-LOC-36
  Scénario: Deux documents de même titre sont importés
    Étant donné un espace local avec deux documents de même type, tous deux intitulés « Taverne »
    Quand le MJ migre cet espace
    Alors les deux documents sont en ligne
    Et leurs titres n'ont pas changé

  @US-01-05 @R-LOC-35
  Scénario: Un espace trop lourd reste sur l'appareil
    Étant donné un espace local de plus de 30 Mio
    Quand la liste des espaces trouvés s'affiche
    Alors la case de cet espace est désactivée, avec la limite de 30 Mio pour raison
    Et un import demandé directement à l'API est refusé
    Et l'espace est intact sur l'appareil et s'exporte toujours

  @US-01-05 @R-LOC-38 @RB-02-13
  Scénario: Un espace archivé arrive archivé
    Étant donné un compte gratuit qui a 3 espaces partagés actifs
    Et une campagne archivée sur l'appareil
    Quand la liste des espaces trouvés s'affiche
    Alors cette campagne est cochée et porte « archivé »
    Quand le MJ confirme la migration
    Alors elle est en ligne, archivée
    Et les 3 espaces actifs ne changent pas

  @US-01-05 @R-LOC-22
  Scénario: L'espace personnel rejoint celui du compte
    Étant donné un compte neuf, avec son espace personnel vide
    Et un espace personnel local de trois documents
    Quand le MJ migre son espace personnel
    Alors le compte a toujours un seul espace personnel
    Et il contient les trois documents

  @US-01-05 @R-LOC-20
  Scénario: Le contenu reçu ne choisit pas son propriétaire
    Étant donné un compte A connecté
    Quand il importe un espace dont le contenu cite l'identifiant d'un compte B et celui d'un espace existant de B
    Alors un nouvel espace appartient à A
    Et l'espace de B est inchangé

  @US-01-05 @R-LOC-40 @R-LOC-20
  Scénario: Les notes importées gardent leur ordre
    Étant donné une session locale terminée, avec une note écrite à 20 h et une autre à 22 h
    Quand le MJ migre cet espace, puis ouvre la session
    Alors la note de 22 h est en tête
    Et la date de création des deux documents est celle que le serveur leur a donnée

  @US-01-05 @R-LOC-42
  Scénario: Un espace importé garde ses dossiers, sans ajout
    Étant donné une campagne locale où le MJ a supprimé le dossier Joueurs et créé le dossier Factions
    Quand il migre cette campagne et que la réaction à « espace créé » a eu lieu
    Alors la campagne en ligne a les mêmes dossiers que sur l'appareil
    Et aucun n'est en double, et Joueurs n'est pas revenu
```

## US-01-06 — Comprendre une perte de données

En tant que MJ de retour sur l'application, je veux savoir clairement quand mes données locales manquent,
afin de comprendre ce qui s'est passé et de savoir comment continuer.

```gherkin
# language: fr
Fonctionnalité: Données locales introuvables ou stockage plein

  @US-01-06 @RB-01-12 @R-LOC-06 @CR-UC01-12
  Scénario: Les données ont disparu
    Étant donné que le MJ a déjà utilisé l'application en mode local
    Et que ses espaces ont disparu du navigateur, mais pas le témoin « déjà venu »
    Quand il rouvre l'application
    Alors un message dit que ses données précédentes sont introuvables
    Et ce message n'est pas celui d'une première visite
    Et il peut recommencer sans compte ou se connecter

  @US-01-06 @RB-01-12 @CR-UC01-13
  Scénario: Vraie première visite
    Étant donné que le MJ ouvre l'application pour la première fois
    Quand l'application ne trouve aucune donnée
    Alors l'accueil s'affiche, sans parler de perte

  @US-01-06 @RB-01-05 @RB-01-13 @R-LOC-07 @CR-UC01-14
  Scénario: Le stockage est plein
    Étant donné que le MJ est en mode local
    Quand le navigateur refuse un enregistrement faute de place
    Alors un message dit que l'enregistrement a échoué et que l'existant est intact
    Et il propose de créer un compte pour migrer, ou d'exporter
```

## US-01-07 — Exporter un espace

En tant que MJ, je veux exporter un espace, espace personnel compris, dans un format ouvert, afin d'avoir une
copie et de ne pas être enfermé dans l'outil.

```gherkin
# language: fr
Fonctionnalité: Export d'un espace

  @US-01-07 @RB-01-16 @RB-01-17 @R-LOC-14 @CR-UC01-15
  Scénario: Export en mode local
    Étant donné que le MJ est en mode local et a au moins une campagne
    Quand il exporte cette campagne depuis les paramètres
    Alors un fichier JSON est enregistré sur son poste
    Et il contient toutes les données de la campagne, session en cours comprise

  @US-01-07 @RB-01-16
  Scénario: Export de l'espace personnel
    Étant donné que le MJ a des documents dans son espace personnel, avec ou sans compte
    Quand il exporte cet espace
    Alors un fichier est enregistré sur son poste, en JSON sans compte et en ZIP avec un compte
    Et il contient tous les documents de l'espace personnel

  @US-01-07 @RB-01-16 @RB-01-17 @R-LOC-14 @CR-UC01-16
  Scénario: Export avec un compte
    Étant donné que le MJ est connecté
    Quand il exporte une campagne depuis les paramètres
    Alors un fichier ZIP est enregistré sur son poste, avec le même JSON que sans compte
    Et il contient toutes les données de la campagne, sauf les documents privés d'autres personnes et ceux en corbeille
    Et les images des documents exportés y sont jointes

  @US-01-07 @RB-01-16 @CR-TRANS-14
  Scénario: On n'exporte pas l'espace d'une autre personne
    Étant donné un compte connecté qui n'a aucun accès à un espace
    Quand il demande l'export de cet espace
    Alors la réponse est 404, comme pour un espace qui n'existe pas

  @US-01-07 @RB-01-16 @CR-TRANS-14
  Scénario: Un joueur n'exporte pas l'espace où il joue
    Étant donné un joueur membre de la campagne et un invité sans compte
    Quand chacun demande l'export de la campagne
    Alors le membre reçoit 403 et l'invité 401
    Et aucun fichier n'est produit
```

## US-01-09 — Capturer une idée sans campagne

En tant que MJ, je veux noter une idée tout de suite, sans créer de campagne, afin de ne pas la perdre.

```gherkin
# language: fr
Fonctionnalité: Capture dans l'espace personnel

  @US-01-09 @RB-01-18 @RB-01-01 @CR-UC01-17 @CR-TRANS-02
  Scénario: Le MJ crée un document sans campagne
    Étant donné que le MJ est en mode local et n'a aucune campagne
    Quand il crée un lieu, un PNJ, un scénario ou un objet
    Alors le document est enregistré dans l'espace personnel
    Et aucune campagne ne lui est demandée
    Et aucune requête n'est envoyée à l'API

  @US-01-09 @RB-01-19 @CR-UC01-18
  Scénario: Le MJ retrouve ce qu'il a capturé
    Étant donné que le MJ a capturé du contenu dans l'espace personnel
    Quand il ouvre l'espace personnel
    Alors tous ces documents sont visibles et s'ouvrent

  @US-01-09 @RB-01-19 @R-LIB-37 @CR-UC01-19
  Scénario: Le MJ range un document dans une campagne
    Étant donné que le MJ a un document dans l'espace personnel et une campagne
    Quand il range ce document dans la campagne
    Alors le document est dans la campagne, en GM_ONLY
    Et il n'est plus dans l'espace personnel

  @US-01-09 @R-LOC-08
  Scénario: Un document sans titre est refusé
    Étant donné que le MJ est en mode local
    Quand il enregistre un document sans titre
    Alors l'enregistrement est refusé et le titre est demandé
```

## Supprimer et ajouter une image en mode local

Ces scénarios viennent des règles ; aucune story ne les porte.

```gherkin
# language: fr
Fonctionnalité: Limites du mode local

  @R-LOC-34
  Plan du scénario: Supprimer efface aussitôt
    Étant donné que le MJ est en mode local
    Quand il demande à supprimer <élément>
    Alors l'écran dit que l'effacement est immédiat et sans corbeille
    Et rien n'est effacé avant sa confirmation
    Quand il confirme
    Alors <élément> n'existe plus et aucune restauration n'est proposée

    Exemples:
      | élément       |
      | un document   |
      | une campagne  |

  @R-LOC-33
  Scénario: Une image demande un compte
    Étant donné que le MJ est en mode local
    Quand il veut ajouter une image à un document
    Alors l'image est refusée
    Et l'éditeur propose de créer un compte
    Et le document est inchangé
```

Copier un document au lieu de le déplacer relève des scénarios réutilisables (UC-13), après le MVP.

## Ce qu'un test automatique ne prouve pas

| Sujet | Ce qui se teste | Ce qui reste à vérifier à la main |
|---|---|---|
| Garantie de conservation | La réaction de l'app à un accord et à un refus simulés | La décision réelle de chaque navigateur |
| Effacement par le navigateur | Le message, quand la base manque et que le témoin reste | Ce que chaque navigateur efface, et quand |
| Longue absence | Rien | Safari peut effacer les données d'un site non visité pendant quelques jours : à mesurer sur la version courante |
| Mise à jour du stockage | Le passage de chaque version à la suivante, avec des données d'essai | Les données réelles d'un vieux navigateur |

Un export avant chaque mise à jour de version du stockage reste la sauvegarde la plus sûre.

## Règles sans scénario

| Règle | Comment on la vérifie |
|---|---|
| R-LOC-02 | Un test de composant : sans compte, aucune action d'invitation ni de partage, et aucune route de la vue joueur |
| R-LOC-09 | Les mêmes exemples, acceptés et refusés, joués par les tests du navigateur et par ceux du serveur |
| R-LOC-11 | Une relecture à la main : le bandeau de confidentialité le dit, et la page aussi |
| R-LOC-30 | Une relecture à la main des écrans du mode local : aucun champ ne demande une adresse |
| R-LOC-21 | Un test d'architecture : l'import ne crée aucun objet sans passer par les méthodes du domaine |
| R-LOC-32 | Un test de bout en bout : après la migration, un document écrit en ligne n'apparaît pas dans le stockage du navigateur |
