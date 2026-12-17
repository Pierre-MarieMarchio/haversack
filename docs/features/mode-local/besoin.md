---
type: feature
title: "Mode local : besoin"
description: UC-01 et la migration des données locales vers un compte (UC-10), pas à pas, avec le parcours et ce qui vient après le MVP.
---

# Mode local : besoin

Rien n'est codé. Les règles citées sont dans la page [règles](regles.md).

## Pourquoi

Demander un compte avant de montrer le produit fait fuir. En mode local, le MJ crée un lieu, un PNJ ou une
note dès la première minute. Créer une campagne est un acte séparé, facultatif.

| Persona | Ce qui compte pour cette personne |
|---|---|
| [Nadia](../../../conception/decouverte/personas/persona-04-nadia.md) | Essayer sans s'engager ; l'outil ne doit rien coûter entre deux parties |
| [Thomas](../../../conception/decouverte/personas/persona-01-thomas.md) | Pouvoir repartir avec ses données, sans compte de plus |
| [Rémi](../../../conception/decouverte/personas/persona-06-remi.md) | Une entrée simple : se méfie de l'interface et la compare à son carnet |

Le mode local n'est pas une offre et n'a pas de limite. Les offres sont dans la
[vision](../../../conception/vision/vision.md#3-modèle-de-monétisation).

| Avec le mode local | Seulement avec un compte |
|---|---|
| Espace personnel, campagnes et one-shots | Partage avec les joueurs (UC-08) |
| Documents, dossiers, scénarios (UC-03, UC-04, UC-05) | Accès des joueurs et des invités (UC-09) |
| Vue session et création à la volée, pour le MJ seul (UC-06, UC-07) | Gestion des membres (UC-11) |
| Recherche (UC-14), export d'un espace | Sauvegarde en ligne, plusieurs appareils, images, corbeille |

Le mode local est plus pauvre que le serveur : il ne contrôle que l'essentiel. Un contenu accepté ici peut
donc être refusé à la migration. C'est voulu, et le rapport de migration l'explique.

## Stories

| Story | En bref | Passe par |
|---|---|---|
| US-01-01 | Démarrer sans compte | Nominal |
| US-01-02 | Retrouver ses données | A2 |
| US-01-04 | Voir ce qu'un compte apporte | A1 |
| US-01-05 | Créer un compte et migrer | A1, migration |
| US-01-06 | Comprendre une perte de données | A3, E1 |
| US-01-07 | Exporter un espace | A4 |
| US-01-09 | Capturer une idée sans campagne | Nominal |

```mermaid
flowchart LR
    US0101["US-01-01<br/>Démarrer sans compte"]
    US0102["US-01-02<br/>Retrouver ses données"]
    US0104["US-01-04<br/>Voir les fonctions en ligne"]
    US0105["US-01-05<br/>Migrer après confirmation"]
    US0106["US-01-06<br/>Données introuvables"]
    US0107["US-01-07<br/>Exporter un espace"]
    US0109["US-01-09<br/>Capturer sans campagne"]
    UC10["UC-10<br/>Création de compte"]

    US0101 --> US0102
    US0101 --> US0104
    US0101 --> US0106
    US0101 --> US0109
    US0101 --> US0107
    US0104 --> US0105
    UC10 --> US0105
```

US-01-05 attend la création de compte. L'export (US-01-07) sert aussi avec un compte : le serveur écrit alors un
fichier ZIP, avec le même JSON et les images (R-LOC-14).

## UC-01 — Utiliser l'application sans compte

**But** : commencer tout de suite, sans formulaire, avec des données gardées dans le navigateur.

**Acteur** : le MJ. **Préconditions** : aucune. **Déclencheur** : l'application est ouverte par une personne
non connectée.

```mermaid
flowchart TD
    A["Le MJ ouvre l'application"] --> B{"Première visite ?"}
    B -- Oui --> C["Accueil : deux choix"]
    B -- Non --> E{"Données trouvées ?"}
    E -- Oui --> Q["Reprendre son travail"]
    E -- Non --> G["Message : données introuvables<br/>US-01-06"]
    C --> H["Commencer sans compte"]
    C --> I["Créer un compte ou se connecter"]
    H --> K["Espace personnel,<br/>avec les bandeaux du mode local"]
    K --> L["Le MJ prépare"]
    Q --> L
    G --> H
    G --> I
    L --> M{"Fonction qui demande<br/>un compte ?"}
    M -- Non --> L
    M -- Oui --> N["Fonction visible, désactivée<br/>et invite — US-01-04"]
    N --> O{"Créer un compte ?"}
    O -- Non --> L
    O -- Oui --> P["Compte, puis confirmation<br/>et migration — US-01-05"]
```

### Nominal

1. Le MJ ouvre l'application.
2. L'accueil propose « Commencer sans compte » et « Créer un compte » ou « Se connecter ». Un message court y dit
   que les données restent dans ce navigateur, avec un lien vers la FAQ.
3. Le MJ choisit « Commencer sans compte ».
4. Les [bandeaux du mode local](ecrans.md#bandeaux-du-mode-local) rappellent ensuite les risques, sans rien bloquer.
5. Le MJ arrive dans son espace personnel. Il crée aussitôt un lieu, un PNJ, un scénario, un objet ou une note.
6. S'il veut préparer une partie, il crée une campagne ou un one-shot (UC-02).
7. Il utilise le reste de l'application : UC-02 à UC-07 et UC-14.

### Alternatives

**A1 — Vers un compte**

1. Le MJ choisit une fonction qui demande un compte : partager, ou travailler sur un autre appareil.
2. L'[invite à créer un compte](ecrans.md#ar-13--invite-à-créer-un-compte) s'affiche.
3. Il crée son compte (UC-10, dans la feature [comptes](../comptes/besoin.md)), ou ferme l'invite et continue.
4. La [migration](#uc-10--migrer-ses-données-locales) commence.
5. Après la migration, il travaille avec son compte. Il ne crée plus d'espace local sur cet appareil tant
   qu'il est connecté.

**A2 — Retour après fermeture**

1. Le MJ ferme le navigateur, puis revient.
2. L'accueil annonce qu'un travail existe sur cet appareil et propose de le reprendre.
3. Il retrouve ses espaces et ses documents intacts.

**A3 — Données introuvables**

1. Le MJ revient, mais ses données ont disparu : il a vidé son navigateur, ou le navigateur a fait de la place.
2. Un message le dit sans dramatiser. Ce n'est pas l'accueil d'une première visite.
3. Il peut recommencer sans compte, ou se connecter.

Quand le navigateur a tout effacé, l'application ne peut pas toujours faire la différence : voir
[R-LOC-06](regles.md#données-du-navigateur).

**A4 — Export d'un espace**

1. Le MJ choisit d'exporter un espace, dans les paramètres d'une campagne ou sur l'écran de l'espace personnel.
2. Un fichier est enregistré sur son poste : du JSON sans compte, un ZIP avec un compte. Il en est propriétaire.

### Exception

**E1 — Stockage plein.** Le navigateur refuse d'enregistrer. Un message le dit : le dernier enregistrement a
échoué, l'existant est intact. Il propose de créer un compte pour migrer, ou d'exporter. C'est un échec
immédiat, alors que le bandeau de durabilité annonce un risque.

### Résultat

- Le MJ prépare et conduit ses parties sans compte.
- Ses données se retrouvent d'une ouverture à l'autre.
- L'invitation à créer un compte est là, sans insister.

## UC-10 — Migrer ses données locales

Seule la migration est décrite ici. L'inscription, la connexion et le compte sont dans
[comptes](../comptes/besoin.md).

**But** : retrouver en ligne le travail fait sans compte, sessions passées comprises, puis inviter ses joueurs.

**Acteur** : le MJ. **Préconditions** : un compte connecté, et des espaces dans ce navigateur. Le compte
n'existe qu'après la saisie du code reçu par e-mail, ou une première connexion avec Google.

### Nominal

1. Le compte vient d'être créé. L'application trouve des espaces dans le navigateur.
2. Elle les montre tous, espace personnel compris : titre, type, sessions terminées, notes, documents
   épinglés, résumés, volume et date.
3. Elle prévient que la configuration de la vue session sera à refaire, et que la copie sur l'appareil sera
   effacée dès que l'espace est en ligne. Elle propose d'exporter avant.
4. Le MJ garde ou décoche chaque espace, puis confirme une seule fois.
5. Les espaces choisis sont importés l'un après l'autre, chacun en entier ou pas du tout.
6. Un rapport dit ce qui est migré, et pourquoi le reste ne l'est pas.
7. Le MJ arrive sur son tableau de bord. Ses sessions passées se consultent, notes et épinglés en place.

Sans donnée locale, il n'y a pas d'étape de migration : le nouveau compte arrive sur la création d'une campagne.

### Alternatives

- **A1 — Plus tard.** Le MJ ne confirme pas. Rien n'est envoyé, rien n'est effacé. Il reprend la migration
  depuis son tableau de bord ou son profil (R-LOC-15).
- **A2 — Session en cours.** L'espace concerné ne peut pas être choisi. Le MJ ouvre la vue session, termine la
  session et revient. Il peut aussi migrer les autres espaces sans attendre. Une session oubliée se termine
  d'elle-même à l'ouverture de l'application (R-SES-32).
- **A3 — Trop d'espaces.** Le compte gratuit garde 3 campagnes ou one-shots actifs en ligne (RB-02-10). Le MJ
  choisit lesquels migrer ; les autres restent sur l'appareil. L'espace personnel ne compte pas.

### Exceptions

**E5 — Échec ou coupure.** Le réseau tombe, le serveur ne répond pas ou le navigateur se ferme. Un espace
importé le reste. Un espace en échec est refusé en entier, et ses données locales sont intactes. Le rapport
donne la raison, espace par espace. La migration reste en attente, et le MJ la reprend quand il veut, sans
doublon. Si l'espace était déjà arrivé mais a changé depuis sur l'appareil, ou s'il n'existe plus en ligne ou y est
en corbeille, rien n'est effacé : le MJ l'exporte, ou l'importe comme un nouvel espace (R-LOC-39). L'espace
personnel, lui, se verse dans un dossier à part de celui du compte (R-LOC-41).

### Résultat

- Les espaces acceptés sont en ligne, avec tout leur historique de session. Leur copie locale est effacée.
- Les espaces refusés, décochés ou bloqués sont toujours sur l'appareil.

## Parcours UJ-UC-01

```mermaid
journey
    title Mode local sans compte
    section Découverte
      Ouvrir l'application: 4: Nadia, Thomas
      Ouvrir l'application avec méfiance: 2: Rémi
      Choisir sans compte: 5: Nadia, Thomas
      Lire le message de démarrage: 4: Nadia, Thomas, Rémi
    section Capture
      Créer un lieu, un PNJ, un scénario: 5: Nadia, Thomas
      Le retrouver dans l'espace personnel: 5: Nadia, Thomas
    section Prise en main
      Créer une campagne: 4: Nadia, Thomas
      Explorer l'interface: 4: Thomas
    section Retour
      Fermer et rouvrir le navigateur: 3: Nadia
      Retrouver son contenu intact: 5: Nadia
    section Limite
      Tenter de partager: 2: Nadia, Rémi
      Voir l'invite à créer un compte: 3: Nadia, Rémi
      Rester en mode local: 4: Thomas
    section Conversion
      Créer un compte et migrer: 4: Nadia
```

```mermaid
flowchart TD
    A(["Ouvre l'application"]) --> B["Commencer sans compte"]
    B --> C{"Que faire d'abord ?"}
    C -->|"Capturer, le plus souvent"| D["Crée une idée<br/>dans l'espace personnel"]
    C -->|"Facultatif, UC-02"| E["Crée une campagne"]
    D --> F["Ajoute du contenu,<br/>prépare une session"]
    E --> F
    F --> G["Revient le lendemain"]
    G -->|"Contenu intact"| H["Veut partager avec ses joueurs"]
    G -->|"Données perdues, A3"| I["Message clair, deux choix"]
    F -->|"Stockage plein, E1"| J["Message, compte ou export"]
    H --> K{"Décision"}
    K -->|"Crée un compte"| L["Confirme la migration"]
    L --> M["Invite ses joueurs<br/>UC-08, UC-09, UC-11"]
    K -->|"Continue sans compte"| N["Reste en mode local"]
```

| Étape | Friction | Réponse |
|---|---|---|
| Accueil | Méfiance, crainte d'un outil compliqué | Deux choix clairs, à égalité |
| Choix sans compte | Mot technique, ou ton qui culpabilise | « Commencer sans compte » |
| Message de démarrage | Trop long ou alarmiste | Court et factuel, sur l'accueil seulement. Deux bandeaux le rappellent ensuite |
| Première idée | « Créez d'abord une campagne » | Tout va dans l'espace personnel, sans étape |
| Ranger ensuite | Le geste pour déplacer vers une campagne ne se voit pas | Il doit se trouver sans mode d'emploi |
| Retour | Peur d'avoir tout perdu | Reprendre directement son travail |
| Partage | Fonction absente, ou blocage agressif | Visible, désactivée, invite discrète |
| Migration | Longue, ou en erreur sans explication | Progression par espace, rapport lisible |

Le compte se propose quand il répond à un besoin : partager, changer d'appareil, manquer de place ou avoir
perdu des données. Thomas, qui reste sans compte, ne doit pas être relancé à chaque geste.

## Mesures

L'application compte des usages pour valider le MVP, sans lire aucun contenu. Les compteurs restent dans le
navigateur et partent avec la migration. La
[matrice](../../../conception/vision/matrice-de-priorites.md#instrumentation-de-validation-du-mvp) les
définit, et dit le biais qui en découle : on ne mesure que les personnes qui créent un compte.

Côté serveur, les compteurs auront leur propre feature, usage. Elle se conçoit avec [le ticket T17](https://github.com/Pierre-MarieMarchio/haversack/issues/25).
Un compte créé sans passer par le mode local y est compté à part.

## Après le MVP

- **US-01-08 — Réimporter un fichier de sauvegarde** (UC-01 A4b). « En tant que MJ, je veux réimporter un fichier que
  j'ai exporté, afin de retrouver mes campagnes sur un autre navigateur ou après une perte. » Le fichier vient de
  l'extérieur : sa structure est contrôlée d'abord (version, champs, types), puis son contenu est nettoyé, et
  seulement ensuite il est enregistré. Un fichier mal formé ou d'une version inconnue est refusé avec un message. Le
  nettoyage s'appuiera sur DOMPurify en plus des protections d'Angular. D'ici là, l'export et la migration servent de
  filet (NFR-OFF-02, NFR-OFF-03).
- **US-01-03 — Comprendre le risque du mode local.** « En tant que MJ, je veux savoir que le stockage local est
  fragile, afin de comprendre le risque sans être interrompu. » Les deux bandeaux la couvrent au MVP
  (RB-01-14).
- **Chiffrer les données du navigateur.** Il faudrait un secret que le mode local n'a pas.
- **Travailler hors connexion avec un compte, puis synchroniser.** C'est
  [UC-F04](../../../conception/vision/exclusions.md#uc-f04--application-desktop-avec-synchronisation-crdt), un projet
  à part entière.
- **Lire un format ancien.** Convertir un export d'une version abandonnée.

## À vérifier en entretien

- Des données liées à un seul navigateur sont-elles acceptables pour essayer l'outil ?
- L'avertissement sur la perte de données informe-t-il, ou fait-il fuir ?
- Après quel geste, ou quel délai, le MJ est-il prêt à créer un compte ?
- Le fichier JSON suffit-il à rassurer, ou faut-il un format lisible, texte ou PDF ?
- Créer du contenu sans campagne est-il le geste naturel d'une première visite ?
