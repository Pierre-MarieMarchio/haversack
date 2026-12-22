---
type: feature
title: "Comptes : acceptation"
description: Les scénarios qui prouvent l'inscription, la connexion, le profil et la suppression du compte, story par story.
---

# Comptes : acceptation

Les scénarios du serveur que le template couvre déjà sont signalés avec leurs tests. Les autres n'ont
pas encore de test.

## US-10-01 — S'inscrire avec une adresse et un mot de passe

En tant que MJ ou joueur, je veux créer un compte avec mon adresse et un mot de passe, afin de
sauvegarder en ligne, de partager et de changer d'appareil.

`RegistrationFlowTests` et `RegisterTests` couvrent la partie serveur : code, réponse uniforme, limites.

```gherkin
# language: fr
Fonctionnalité: S'inscrire avec une adresse et un mot de passe

  @US-10-01 @R-ACC-01 @R-ACC-05 @R-ACC-07 @CR-UC10-02
  Scénario: S'inscrire sans donnée locale
    Étant donné que Thomas n'a ni compte, ni donnée locale
    Et qu'il a saisi son adresse et un mot de passe, et attesté avoir 16 ans ou plus
    Quand il saisit le code à huit chiffres reçu par e-mail
    Alors son compte est créé et il est connecté
    Et il choisit son nom d'affichage
    Et il arrive sur la création d'une campagne

  @US-10-01 @R-ACC-05 @CR-UC10-01 @CR-TRANS-16
  Scénario: S'inscrire avec des données locales
    Étant donné qu'Émilie a deux espaces en mode local, avec des sessions passées
    Quand elle crée son compte depuis l'invite de sauvegarde
    Alors l'écran de confirmation de migration lui montre ses espaces
    Et rien n'est envoyé avant qu'elle confirme

  @US-10-01 @R-ACC-01
  Scénario: Pas de compte avant le code
    Étant donné que Thomas a saisi son adresse et un mot de passe
    Quand il essaie de se connecter sans avoir saisi le code
    Alors la connexion est refusée avec le message habituel
    Et aucun compte n'existe à son adresse

  @US-10-01 @R-ACC-02
  Scénario: S'inscrire avec une adresse déjà connue
    Étant donné qu'un compte existe pour "emilie@exemple.fr"
    Quand quelqu'un s'inscrit avec cette adresse
    Alors l'écran demande le code, comme pour une adresse libre
    Et "emilie@exemple.fr" reçoit un e-mail qui oriente vers la connexion

  @US-10-01 @R-ACC-03
  Scénario: Ne pas attester son âge
    Étant donné que l'attestation des 16 ans n'est pas cochée
    Quand la personne soumet l'inscription
    Alors rien n'est envoyé
    Et l'écran dit que l'attestation est nécessaire

  @US-10-01 @R-ACC-20
  Plan du scénario: La longueur est la seule règle du mot de passe
    Étant donné que Thomas remplit l'inscription
    Quand il choisit un mot de passe <mot de passe>
    Alors il est <résultat>

    Exemples:
      | mot de passe                               | résultat |
      | de 11 caractères                           | refusé   |
      | de 12 lettres minuscules, sans autre signe | accepté  |

  @US-10-01 @R-SPA-53 @CR-UC10-04
  Scénario: Un invité crée son compte
    Étant donné que Lucas suit une session comme invité
    Quand il crée un compte depuis la vue joueur
    Alors il revient dans la même session, avec les mêmes droits
    Et une demande attend le MJ
    Et il n'est membre de l'espace qu'une fois accepté par le MJ

  @US-10-03 @R-ACC-05 @R-SPA-53
  Scénario: « Créer un compte » retrouve un compte existant
    Étant donné que Lucas suit une session comme invité, et a déjà un compte à son adresse Google
    Quand il choisit « Créer un compte » dans la vue joueur, puis « Continuer avec Google »
    Alors il revient dans la même session, connecté à ce compte
    Et une demande attend le MJ, comme pour un compte neuf

  @US-10-01 @R-ACC-05 @R-SPA-53
  Scénario: S'inscrire depuis l'écran d'un lien de session
    Étant donné que Lucas a ouvert un lien de session valide, sans donner de nom
    Quand il crée son compte depuis cet écran
    Alors il arrive dans la session, avec un accès relié à son compte
    Et aucune demande n'attend le MJ

  @US-10-01 @R-ACC-05
  Scénario: S'inscrire depuis un lien d'espace
    Étant donné que Lucas a ouvert un lien d'espace valide
    Quand il crée son compte
    Alors il est membre de l'espace
    Et il arrive dans cet espace
```

La migration elle-même a ses scénarios dans la feature mode local. La reprise des notes de l'invité
attend ces notes, après le MVP.

## US-10-02 — Se connecter avec une adresse et un mot de passe

En tant que titulaire d'un compte, je veux me connecter, afin de retrouver mes espaces.

Le serveur est couvert par `LoginTests`, `LoginUniformityTests`, `AccountLockoutTests`,
`RateLimitingTests` et `RefreshTokenTests`.

```gherkin
# language: fr
Fonctionnalité: Se connecter avec une adresse et un mot de passe

  @US-10-02 @CR-UC10-05
  Scénario: Identifiants valides
    Étant donné qu'Émilie a un compte
    Quand elle saisit son adresse et son mot de passe
    Alors elle est connectée
    Et elle arrive au tableau de bord

  @US-10-02 @R-ACC-05 @RB-11-03
  Plan du scénario: Se connecter depuis un lien d'espace
    Étant donné que Lucas a un compte, mais n'est pas connecté
    Et qu'il a ouvert un lien d'espace valide
    Quand il se connecte <moyen>
    Alors il est membre de l'espace
    Et il arrive dans cet espace, sans rouvrir le lien

    Exemples:
      | moyen                                |
      | avec son adresse et son mot de passe |
      | avec Google                          |

  @US-10-02 @R-ACC-05
  Scénario: Se connecter depuis un lien de session
    Étant donné que Lucas a un compte, mais n'est pas connecté
    Et qu'il a ouvert un lien de session utilisable
    Quand il choisit "Se connecter" et se connecte
    Alors il arrive dans cette session, sans rouvrir le lien

  @US-10-02 @R-ACC-02 @CR-UC10-06 @CR-TRANS-10
  Plan du scénario: Un refus ne dit jamais pourquoi
    Étant donné une connexion refusée parce que "<cause>"
    Quand la réponse arrive
    Alors le message est le même dans tous les cas
    Et il propose "Mot de passe oublié ?"

    Exemples:
      | cause                          |
      | l'adresse est inconnue         |
      | le mot de passe est faux       |
      | le compte est verrouillé       |
      | le compte a été supprimé       |

  @US-10-02 @R-ACC-02 @CR-UC10-07
  Scénario: Un compte verrouillé par un administrateur
    Étant donné qu'un administrateur a verrouillé le compte de Thomas
    Quand Thomas saisit son adresse et son bon mot de passe
    Alors la connexion est refusée
    Et le message ne dit pas que le compte est verrouillé

  @US-10-02 @R-ACC-16
  Scénario: Se déconnecter
    Étant donné que Thomas est connecté et qu'il est sur son profil
    Quand il choisit "Se déconnecter"
    Alors il arrive à l'accueil
    Et revenir à l'un de ses espaces lui demande de se connecter

  @US-10-02 @R-ACC-24
  Scénario: Se déconnecter avec deux onglets ouverts
    Étant donné que Thomas est connecté et que l'application est ouverte dans deux onglets
    Quand il se déconnecte dans le premier
    Alors le second montre aussi l'accueil
    Et plus rien de son compte n'y est affiché

  @US-10-02 @R-ACC-23
  Plan du scénario: La connexion prend fin pendant une saisie
    Étant donné que Thomas écrit dans un document et que sa connexion a pris fin
    Et que l'écran lui a demandé de se reconnecter, sans fermer le document
    Quand <personne> se connecte
    Alors <résultat>

    Exemples:
      | personne           | résultat                                            |
      | Thomas             | sa saisie est là, et elle s'enregistre              |
      | une autre personne | rien de la saisie de Thomas n'est affiché ni gardé  |

  @US-10-02 @R-ACC-02
  Scénario: Trop de demandes depuis la même adresse
    Étant donné que trop de connexions ont été demandées depuis l'adresse de Thomas
    Quand il essaie de se connecter
    Alors un message lui dit de réessayer plus tard
    Et ce message est le même pour une adresse e-mail sans compte

  @US-10-02 @R-ACC-18
  Plan du scénario: Se déconnecter avec une saisie non envoyée
    Étant donné que le réseau est coupé et qu'une saisie de Thomas n'est pas envoyée
    Et que l'écran l'a prévenu quand il a choisi "Se déconnecter"
    Quand il choisit "<choix>"
    Alors <résultat>

    Exemples:
      | choix                       | résultat                                                             |
      | Rester                      | il est toujours connecté, et sa saisie est là                        |
      | Partir et perdre la saisie  | il est déconnecté, et rien de cette saisie ne reste sur l'appareil   |

  @US-10-02 @R-ACC-19
  Plan du scénario: Une connexion dure 30 jours au plus
    Étant donné que Thomas s'est connecté il y a <durée> et utilise l'application chaque jour
    Quand il ouvre son tableau de bord
    Alors <résultat>

    Exemples:
      | durée    | résultat                             |
      | 29 jours | il le voit                           |
      | 31 jours | il doit se connecter de nouveau      |

  @US-10-02 @R-ACC-19
  Plan du scénario: Une connexion inutilisée finit après 14 jours
    Étant donné que Thomas s'est connecté il y a <durée> et n'est pas revenu depuis
    Quand il ouvre son tableau de bord
    Alors <résultat>

    Exemples:
      | durée    | résultat                             |
      | 13 jours | il le voit                           |
      | 15 jours | il doit se connecter de nouveau      |

  @US-10-02 @CR-UC10-21
  Scénario: Trop d'essais
    Étant donné que cinq mots de passe faux ont été essayés sur le compte de Thomas
    Quand un essai suit avec le bon mot de passe dans les 15 minutes
    Alors la connexion est refusée avec le message habituel

  @US-10-02 @CR-UC10-22
  Scénario: Rejouer un jeton de renouvellement
    Étant donné un jeton de renouvellement déjà utilisé
    Quand il est présenté à nouveau
    Alors il est refusé
    Et toutes les sessions du compte prennent fin

  @US-10-02 @CR-UC10-23
  Scénario: Changer la clé de signature
    Étant donné que Thomas est connecté
    Quand la clé de signature est remplacée, l'ancienne restant déclarée
    Alors Thomas reste connecté
```

## US-10-03 — Entrer avec Google

En tant que MJ ou joueur, je veux entrer avec mon compte Google, afin de ne pas gérer un mot de passe de
plus.

Le serveur est couvert par `ExternalIdentityVerifierTests` et `ConfirmedAccountEnrolmentTests`.

```gherkin
# language: fr
Fonctionnalité: Entrer avec Google

  @US-10-03 @R-ACC-04 @R-ACC-05 @R-ACC-07 @CR-UC10-08
  Scénario: Premier accès sans donnée locale
    Étant donné que Thomas n'a ni compte, ni donnée locale
    Quand il choisit "Continuer avec Google" et autorise l'accès
    Alors un compte est créé, sans code ni mot de passe
    Et il confirme son nom d'affichage, prérempli, et atteste avoir 16 ans ou plus
    Et il arrive sur la création d'une campagne

  @US-10-03 @R-ACC-15
  Scénario: Ne pas attester son âge avec Google
    Étant donné que Thomas vient d'entrer avec Google pour la première fois
    Quand il valide son nom sans attester avoir 16 ans ou plus
    Alors son nom n'est pas enregistré
    Et l'écran dit que l'attestation est nécessaire
    Et il ne va pas plus loin, même à sa connexion suivante

  @US-10-03 @R-ACC-17
  Plan du scénario: Un compte Google resté sans nom
    Étant donné que Thomas est entré avec Google il y a <durée>
    Et qu'il <état>
    Quand le passage régulier s'exécute
    Alors son compte <résultat>

    Exemples:
      | durée   | état                                         | résultat      |
      | 8 jours | n'a donné ni son nom, ni l'attestation       | n'existe plus |
      | 6 jours | n'a donné ni son nom, ni l'attestation       | existe encore |
      | 8 jours | a donné son nom et l'attestation             | existe encore |

  @US-10-03 @CR-UC10-09
  Scénario: Un compte existe à cette adresse
    Étant donné qu'Émilie a un compte créé par e-mail
    Quand elle entre avec Google, à la même adresse
    Alors Google est relié à son compte
    Et elle arrive au tableau de bord, sans second compte

  @US-10-03 @R-ACC-01 @CR-UC10-10 @CR-TRANS-11
  Scénario: Quelqu'un d'autre a commencé une inscription à cette adresse
    Étant donné une inscription en attente pour "emilie@exemple.fr", dont le code n'a jamais été saisi
    Quand Émilie entre avec Google à cette adresse
    Alors un compte neuf est créé pour elle
    Et l'inscription en attente prend fin, avec son mot de passe
    Et rien ne lui signale cette inscription

  @US-10-03 @R-ACC-05 @CR-UC10-11
  Scénario: Premier accès avec des données locales
    Étant donné qu'Émilie a des espaces en mode local et pas de compte
    Quand elle entre avec Google
    Alors l'écran de confirmation de migration lui montre ses espaces
    Et rien n'est envoyé avant qu'elle confirme

  @US-10-03 @RB-10-10 @CR-UC10-20 @CR-TRANS-13
  Scénario: Donner un premier mot de passe depuis une session
    Étant donné que Thomas est connecté et que son compte n'a pas de mot de passe
    Quand une demande de changement de mot de passe part de sa session
    Alors elle est refusée, faute de mot de passe actuel
    Et seul le lien envoyé à son adresse permet d'en créer un
```

## US-10-04 — Réinitialiser son mot de passe

En tant que titulaire d'un compte, je veux réinitialiser un mot de passe oublié, afin de retrouver mon
compte sans aide.

`PasswordManagementTests` couvre le serveur.

```gherkin
# language: fr
Fonctionnalité: Réinitialiser son mot de passe

  @US-10-04 @R-ACC-02 @CR-UC10-12 @CR-TRANS-10
  Scénario: Demander un lien
    Étant donné qu'Émilie a oublié son mot de passe
    Quand elle saisit son adresse depuis "Mot de passe oublié ?"
    Alors elle reçoit un e-mail avec un lien
    Et l'écran dit la même chose que pour une adresse inconnue

  @US-10-04 @RB-10-12 @CR-UC10-13 @CR-TRANS-12
  Scénario: Le lien a plus de 15 minutes
    Étant donné qu'Émilie a reçu un lien il y a 16 minutes
    Quand elle l'utilise pour choisir un mot de passe
    Alors l'écran dit que le lien n'est plus valable
    Et il propose d'en demander un autre

  @US-10-04 @RB-10-12 @CR-UC10-14 @CR-TRANS-12
  Scénario: Choisir un nouveau mot de passe
    Étant donné qu'Émilie a un lien valable
    Quand elle choisit un nouveau mot de passe
    Alors l'ancien ne fonctionne plus
    Et toutes ses sessions prennent fin
    Et elle arrive sur la connexion

  @US-10-04 @RB-10-12 @CR-UC10-24 @CR-TRANS-12
  Scénario: Un lien déjà utilisé
    Étant donné qu'Émilie a changé son mot de passe avec un lien
    Quand ce lien est utilisé à nouveau
    Alors il est refusé

  @US-10-04 @RB-10-12 @CR-UC10-25 @CR-TRANS-12
  Scénario: Plusieurs liens demandés
    Étant donné qu'Émilie a demandé deux liens
    Quand elle change son mot de passe avec l'un des deux
    Alors l'autre est refusé

  @US-10-04 @RB-10-10
  Scénario: Premier mot de passe d'un compte Google
    Étant donné que Thomas a un compte créé avec Google, sans mot de passe
    Quand il choisit un mot de passe par le lien reçu à son adresse
    Alors il peut entrer avec ce mot de passe ou avec Google
```

## US-10-05 — Mettre à jour son profil

En tant que personne connectée, je veux changer mon nom d'affichage, afin que les autres me
reconnaissent.

```gherkin
# language: fr
Fonctionnalité: Mettre à jour son profil

  @US-10-05 @RB-10-14 @RB-10-16 @CR-UC10-15
  Scénario: Changer son nom
    Étant donné qu'Émilie est membre de deux espaces partagés
    Quand elle change son nom d'affichage
    Alors une confirmation s'affiche
    Et le MJ de chaque espace voit le nouveau nom dès sa lecture suivante

  @US-10-05 @R-ACC-06
  Plan du scénario: Un nom refusé
    Étant donné qu'Émilie est sur son profil
    Quand elle enregistre un nom "<nom>"
    Alors le nom est refusé et l'ancien reste

    Exemples:
      | nom                    |
      | vide                   |
      | fait d'espaces         |
      | de 101 caractères      |

  @US-10-05 @CR-UC10-16 @CR-TRANS-13
  Scénario: Changer son mot de passe
    Étant donné que Thomas est connecté
    Quand il saisit son mot de passe actuel et un nouveau
    Alors le mot de passe est changé et une confirmation s'affiche
    Et ses autres sessions prennent fin

  @US-10-05 @CR-UC10-26
  Scénario: Se tromper de mot de passe actuel
    Étant donné que Thomas est connecté
    Quand il saisit un mot de passe actuel faux, ou le laisse vide
    Alors le changement est refusé

  @US-10-05 @RB-10-14 @R-ACC-09
  Scénario: Atteindre le profil d'un autre compte
    Étant donné que Lucas connaît l'identifiant du compte d'Émilie
    Quand il essaie de lire ou de changer le profil d'Émilie
    Alors la réponse est la même que pour un compte qui n'existe pas

  @US-10-05 @R-ACC-09
  Plan du scénario: Le nom du MJ sur l'écran d'un lien
    Étant donné que Lucas n'a accès à aucun espace d'Émilie
    Quand il ouvre un lien <lien> de son espace
    Alors l'écran <résultat>

    Exemples:
      | lien                    | résultat                       |
      | de session, utilisable  | nomme Émilie                   |
      | d'espace, utilisable    | nomme Émilie                   |
      | révoqué                 | ne nomme ni Émilie, ni l'espace |
```

## US-10-06 — Supprimer son compte

En tant que personne connectée, je veux supprimer mon compte pour toujours, afin d'exercer mon droit à
l'effacement.

Le template couvre la suppression du compte, la preuve d'identité et le balayage (`SweepOrphanedUserDataTests`,
`RecentSignInTests`), et `SpaceErasureTests` l'effacement des espaces. L'effet sur les documents reste à tester avec
leur feature. « Ce qui reste dans l'espace d'un autre » attend l'après-MVP : d'ici là, personne n'écrit dans l'espace
d'un autre, et un test crée ces documents directement.

```gherkin
# language: fr
Fonctionnalité: Supprimer son compte

  @US-10-06 @RB-10-18 @R-ACC-10 @R-ACC-11 @CR-UC10-17 @CR-TRANS-17
  Scénario: Supprimer son compte
    Étant donné qu'Émilie a un espace personnel et une campagne sans autre membre
    Et que l'écran lui a montré ce qui sera effacé
    Et qu'il lui a dit qu'une copie peut rester 30 jours dans les sauvegardes, avec un lien vers la politique
    Quand elle prouve son identité et confirme
    Alors un e-mail de confirmation part vers son adresse
    Et son compte, ses sessions, son nom et ses espaces n'existent plus
    Et elle revient à l'accueil, déconnectée
    Et se reconnecter avec les mêmes identifiants échoue avec le message habituel

  @US-10-06 @RB-10-18 @R-ACC-12 @CR-UC10-17 @CR-TRANS-17
  Scénario: Ce qui reste dans l'espace d'un autre
    Étant donné que Nadia est membre de "Les Ombres du Passé", qu'elle ne possède pas
    Et qu'elle y est l'auteur d'un document PUBLIC et d'un document PLAYER_PRIVATE lié à son personnage
    Quand elle supprime son compte
    Alors le document PUBLIC reste, avec "Compte supprimé" comme auteur
    Et le document PLAYER_PRIVATE n'existe plus
    Et la fiche du personnage reste, et le MJ peut l'associer à un autre joueur

  @US-10-06 @RB-10-17 @CR-UC10-18
  Scénario: Des espaces ont d'autres membres
    Étant donné que Thomas possède une campagne avec quatre autres membres
    Quand il ouvre la suppression de son compte
    Alors l'écran nomme cette campagne et demande de la régler d'abord
    Et le serveur accepte la suppression s'il la confirme quand même
    Et la campagne est alors supprimée pour tous, et ses membres reçoivent un e-mail (R-SPA-45)

  @US-10-06 @RB-10-17 @CR-UC10-27
  Scénario: Le seul espace avec des membres est en corbeille
    Étant donné que la seule campagne de Thomas avec d'autres membres est en corbeille
    Quand il ouvre la suppression de son compte
    Alors aucun espace n'est signalé
    Et s'il confirme, la campagne est effacée avec le compte

  @US-10-06 @R-ACC-10 @CR-TRANS-13
  Scénario: Ne pas prouver son identité
    Étant donné que la session de Thomas est ouverte sur un poste partagé
    Quand quelqu'un demande la suppression avec un mot de passe faux
    Alors la suppression est refusée
    Et aucun e-mail de confirmation ne part

  @US-10-06 @R-ACC-11
  Scénario: L'e-mail de confirmation ne part pas
    Étant donné que l'envoi des e-mails échoue
    Quand Émilie prouve son identité et confirme la suppression
    Alors son compte est supprimé quand même

  @US-10-06 @R-ACC-22
  Scénario: Un compte inactif est prévenu
    Étant donné qu'Émilie ne s'est pas connectée depuis 24 mois
    Quand le passage régulier s'exécute
    Alors elle reçoit un e-mail qui annonce la suppression de son compte
    Et son compte existe encore

  @US-10-06 @R-ACC-22 @RB-10-18
  Plan du scénario: Trente jours après l'e-mail
    Étant donné qu'Émilie a reçu cet e-mail il y a 30 jours
    Et qu'elle <geste>
    Quand le passage régulier s'exécute
    Alors son compte <résultat>

    Exemples:
      | geste                        | résultat                          |
      | ne s'est pas connectée       | n'existe plus, ni ses espaces     |
      | s'est connectée entre-temps  | existe, et rien n'est effacé      |

  @US-10-06 @R-ACC-13
  Scénario: L'annonce de la suppression se perd
    Étant donné qu'un compte est supprimé et que le serveur s'arrête juste après
    Quand le balayage régulier passe
    Alors les données de ce compte sont effacées ou anonymes dans chaque feature

  @US-10-06 @R-ACC-13
  Scénario: Un effacement joué deux fois
    Étant donné que l'annonce et le balayage traitent le même compte supprimé
    Quand les deux sont passés
    Alors le résultat est celui d'un seul passage
```

## Règles sans scénario

| Règle | Comment on la vérifie |
|---|---|
| R-ACC-08 | Un test d'architecture : hors de profiles, aucune table ne garde le nom d'affichage d'un compte |
| R-ACC-21 | Un test lit le nombre de tours réglé ; la recommandation de l'OWASP se vérifie à la main au moment de coder |
| R-ACC-14 | Les tests du template pour le journal de sécurité ; une relecture à la main pour tout nouveau journal |
