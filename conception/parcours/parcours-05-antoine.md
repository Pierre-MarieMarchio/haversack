# Parcours bout-en-bout — Antoine, MJ multi-groupe multi-système

> Objet : vérifier les coutures inter-UC sur le parcours propre à Antoine.
> Renvoi : [README](README.md) · [Fiche persona](../decouverte/personas/persona-05-antoine.md)

**Sommaire**

- [Présentation du parcours](#présentation-du-parcours)
- [Étape 1 — Création de compte et accès au tableau de bord](#étape-1--création-de-compte-et-accès-au-tableau-de-bord)
- [Étape 2 — Création de trois espaces de campagne distincts](#étape-2--création-de-trois-espaces-de-campagne-distincts)
- [Étape 3 — Adaptation de la structure documentaire par système](#étape-3--adaptation-de-la-structure-documentaire-par-système)
- [Étape 4 — Constitution du contenu de préparation](#étape-4--constitution-du-contenu-de-préparation)
- [Étape 5 — Configuration de la vue session par campagne](#étape-5--configuration-de-la-vue-session-par-campagne)
- [Étape 6 — Conduite d'une session multi-campagnes](#étape-6--conduite-dune-session-multi-campagnes)
- [Étape 7 — Invitation des joueurs réguliers et gestion des membres](#étape-7--invitation-des-joueurs-réguliers-et-gestion-des-membres)
- [Étape 8 — Session avec joueurs : partage d'informations en direct](#étape-8--session-avec-joueurs--partage-dinformations-en-direct)
- [Points de friction propres à Antoine](#points-de-friction-propres-à-antoine)
- [Table récapitulative des coutures](#table-récapitulative-des-coutures)

---

## Présentation du parcours

Antoine mène trois campagnes simultanées avec trois groupes différents. Chaque système — D&D 5e, Call of Cthulhu, Blades in the Dark — a sa propre logique de préparation, ses propres entités centrales, son propre vocabulaire documentaire. Aujourd'hui, il utilise trois outils différents. Sa douleur : la fragmentation.

Si Haversack lui dit qu'il est agnostique au système, il va tester ça immédiatement. La question directe qu'il pose à l'outil : les dossiers par défaut peuvent-ils être supprimés ou renommés ? Peut-on vraiment adapter la structure par campagne ?

Ce parcours couvre trois temps : la mise en place initiale de trois espaces distincts avec des structures adaptées à
chaque système, la conduite de sessions multi-campagnes, et l'invitation de ses joueurs réguliers. Il ne couvre pas
les scénarios réutilisables — UC-13 est explicitement hors première livraison
([matrice](../vision/matrice-de-priorites.md#uc-13--utiliser-un-scénario-réutilisable)).

Le parcours suppose qu'Antoine crée directement un compte dès le départ — il n'est pas dans un profil d'évaluation
méfiant. Il a trois groupes de joueurs, un compte est le prérequis naturel.

---

## Étape 1 — Création de compte et accès au tableau de bord

**UC porteur :** UC-10 | **UJ porteur :** UJ-UC-10

### Ce qu'Antoine cherche à faire

Antoine découvre Haversack. Il n'a pas de données locales préexistantes — il s'inscrit directement.

### Comportements observables

- Antoine accède à la page d'inscription.
- Il renseigne e-mail et mot de passe, atteste avoir 16 ans ou plus (R-ACC-03), saisit le code reçu par e-mail, puis
  choisit son nom d'affichage. Son compte est créé, gratuit.
- Son **espace personnel** (`SpaceType.PERSONAL`) est créé automatiquement à cette étape — conteneur de premier ordre,
  hors quota, mono-membre, dont Antoine est propriétaire.
- Aucune donnée locale n'existe — la confirmation de migration n'apparaît pas (UC-10).
- Il arrive sur la création d'une campagne, sans écran de bienvenue (UC-10, R-ACC-05). Son espace personnel figure déjà au tableau de bord : créer une campagne reste optionnel.
- Avec un compte gratuit : 3 campagnes ou one-shots actifs au plus. Antoine a besoin de trois campagnes simultanées —
  elles tiennent dans la limite gratuite ; seule une quatrième campagne active exigerait l'offre Pro, vendue après le
  MVP ([vision](../vision/vision.md#3-modèle-de-monétisation)).

### État laissé

- Antoine est `User` authentifié, avec un compte gratuit (limite à 3 espaces partagés actifs).
- Son **espace personnel** existe déjà, créé automatiquement à la création du compte — Antoine en est le propriétaire
  (`MemberRole.OWNER`, pas « MJ » : le glossaire réserve ce raccourci aux espaces partagés où des joueurs existent).
  Aucune `Campagne` (`SpaceType.CAMPAIGN`) n'existe encore.

### Couture vers l'étape 2

UC-02 demande seulement que l'application soit accessible, avec ou sans compte. Satisfait.

**Couture continue.** Note : la limite de 3 espaces partagés actifs couvre exactement ses trois campagnes en cours —
son espace personnel n'est pas décompté de ce plafond, qui ne porte que sur les espaces `CAMPAIGN`/`ONE_SHOT`
(RB-02-10). Si Antoine voulait une quatrième campagne, il devrait en archiver une, ou attendre l'offre Pro, vendue
après le MVP.

---

## Étape 2 — Création de trois espaces de campagne distincts

**UC porteur :** UC-02 | **UJ porteur :** UJ-UC-02

### Ce qu'Antoine cherche à faire

Créer ses trois campagnes. Chacune sera configurée différemment à l'étape suivante — pour l'instant, il crée les conteneurs.

### Comportements observables

- Antoine accède à son tableau de bord.
- Il crée successivement trois campagnes en renseignant uniquement le nom (champ obligatoire) et le système de jeu (optionnel) :
  - « Les Profondeurs de Barovia » (D&D 5e)
  - « La Maison Dorchester » (Call of Cthulhu 7e)
  - « Les Fils de l'Anguille » (Blades in the Dark)
- Pour chaque campagne, quatre dossiers de départ sont créés automatiquement : Personnages, Joueurs, Scénarios, Notes.
- Une `SessionViewConfig` est créée une fois les dossiers de départ en place, pour chaque campagne (RB-06-07).

### État laissé

- Trois `Campagne` existent, toutes `ACTIVE`.
- Chaque campagne a ses quatre dossiers de départ et son dossier virtuel « Non classés ».
- Le compte `FREE` atteint sa limite de 3 espaces partagés actifs.

### Couture vers l'étape 3

UC-05 demande une campagne dont Antoine est le propriétaire. Satisfait pour les trois.

**Couture continue.**

---

## Étape 3 — Adaptation de la structure documentaire par système

**UC porteur :** UC-05

### Ce qu'Antoine cherche à faire

C'est le test direct de l'agnosticisme système. Antoine vérifie que chaque campagne peut avoir une structure documentaire adaptée à sa logique propre. La première question de la fiche persona : les dossiers par défaut peuvent-ils être supprimés ou renommés ?

### Comportements observables — Campagne D&D 5e

Les dossiers de départ correspondent approximativement à la logique D&D (personnages, scénarios, notes). Antoine les adapte légèrement :
- Il renomme « Personnages » en « PNJ ».
- Il crée des dossiers « Lieux », « Factions », « Artefacts ».
- Il réordonne selon sa priorité.

### Comportements observables — Campagne Call of Cthulhu

L'organisation naturelle de CoC est par scénario puis par acte. La structure documentaire par défaut est trop générique :
- Antoine supprime « Joueurs » (ses joueurs ont des comptes — la gestion est dans UC-11).
- Il renomme « Scénarios » en « Arcs ».
- Il crée des dossiers « Suspects », « Indices », « Lieux du crime ».
- Les dossiers de départ supprimés : si le dossier contient des documents, le système propose de les déplacer ou de
  les laisser dans « Non classés » (UC-05 E2). Les dossiers de départ sont supprimables librement (leur origine est
  informative, non restrictive — UC-05 E3).

### Comportements observables — Campagne Blades in the Dark

Les factions et les clocks sont les entités centrales de Blades. Les dossiers par défaut ne correspondent pas :
- Antoine supprime « Personnages » et « Scénarios ».
- Il renomme « Joueurs » en « Scoundrels ».
- Il crée des dossiers « Factions », « Turf », « Clocks », « Rumeurs ».
- Il renomme « Notes » en « Flashbacks ».

> Les types de document personnalisés (ex. : un type « Faction » avec des propriétés propres à Blades) relèvent de
> Could Have post-MVP — ils ne sont pas disponibles dans la première livraison. Antoine modélise ses factions comme
> des `Document` libres dans le dossier « Factions ». La valeur existe ; elle est moins différenciante qu'avec les
> types personnalisés.

### État laissé

- Trois campagnes avec des structures de dossiers distincts et adaptés.
- Les dossiers renommés apparaissent avec leur nouveau nom dans la `SessionViewConfig`.

### Couture vers l'étape 4

UC-04 demande un espace dont Antoine est le MJ. Satisfait pour les trois campagnes.

**Couture continue.**

---

## Étape 4 — Constitution du contenu de préparation

**UC porteurs :** UC-04, UC-03

### Ce qu'Antoine cherche à faire

Remplir ses campagnes avec son contenu. Il a déjà du contenu dans ses outils précédents — il le recrée ou le ressaisit ici. Il veut des fiches de PNJ, des scénarios, des notes.

### Comportements observables

- Antoine crée des `Document` dans chaque campagne, organisés dans leurs dossiers respectifs.
- Il peut créer un `Document` typé `NPC` pour ses PNJ, `SCENARIO` pour ses arcs narratifs, `NOTE` pour ses notes libres.
- Il peut lier des documents entre eux (`DocumentLink`) — ex. : un arc Call of Cthulhu référençant ses scènes, ses suspects et ses lieux.
- Chaque `Document` est créé avec `visibility = GM_ONLY` par défaut.
- Pour la campagne D&D, il peut structurer un scénario (UC-03) : `Document` de type `SCENARIO` liant des `Document` de type `SCENE`, chaque scène référençant des PNJ et des lieux.

### État laissé

- Trois campagnes avec leurs `Document`.
- Des `DocumentLink` organisent la structure narrative de chaque campagne.
- Tout le contenu est `GM_ONLY` — rien n'est encore partagé aux joueurs.

### Couture vers l'étape 5

UC-06 demande un espace partagé dont Antoine est le MJ. Satisfait.

**Couture continue.**

---

## Étape 5 — Configuration de la vue session par campagne

**UC porteur :** UC-06 | **UJ porteur :** UJ-UC-06

### Ce qu'Antoine cherche à faire

Antoine veut que sa vue session soit immédiatement opérationnelle à l'ouverture — les bons panneaux dans le bon ordre. Pour D&D, il veut ses PNJ et ses lieux en premier. Pour Blades, ses factions et ses clocks. Pour Call of Cthulhu, ses suspects et ses indices.

### Comportements observables

- Antoine configure la `SessionViewConfig` de chaque campagne dans la vue session elle-même, en mode configuration — hors session, avant la première séance. Les paramètres de campagne n'en montrent qu'un résumé et un lien (AR-18).
- Pour chaque campagne, il sélectionne les dossiers qui apparaissent dans les panneaux de la vue session et les ordonne.
- La configuration est mémorisée par campagne (UC-06).
- Les dossiers renommés à l'étape 3 apparaissent avec leur nouveau nom dans les panneaux.

### État laissé

- La `SessionViewConfig` de chaque campagne est configurée avec les `focusedFolders` voulus.
- Cette configuration est persistée et sera retrouvée à l'identique à chaque session.

### Couture vers l'étape 6

La `SessionViewConfig` configurée garantit une ouverture sans friction (UC-06).

**Couture continue.**

---

## Étape 6 — Conduite d'une session multi-campagnes

**UC porteurs :** UC-06, UC-07 | **UJ porteurs :** UJ-UC-06, UJ-UC-07

### Ce qu'Antoine cherche à faire

Antoine mène 2 à 3 sessions par semaine. Il passe d'une campagne à l'autre. Pour chaque session, il veut un accès rapide à sa campagne et une vue session immédiatement opérationnelle.

### Comportements observables

- Antoine accède à son tableau de bord. Ses trois campagnes sont visibles — le tableau de bord est multi-campagnes
  (UC-02).
- Il ouvre la campagne du soir, lance une session.
- La vue session s'ouvre avec ses panneaux configurés — les dossiers Factions, Clocks et Scoundrels pour Blades in the Dark, par exemple.
- Il consulte ses fiches, épingle des documents dans `pinnedDocumentIds`.
- Si une faction inattendue émerge en session, il la crée à la volée (UC-07) : panneau de création rapide, titre seul obligatoire, type `NOTE` ou document libre. Le document est automatiquement épinglé.
- Un document créé à la volée est placé selon son type (R-SES-19) : une `NOTE` va dans « Flashbacks », le dossier
  Notes renommé ; un document libre va dans « Non classés ». Antoine le range ensuite dans « Factions ».

### État laissé

- Une `Session` par campagne, cycle de vie indépendant.
- Plusieurs `Document` créés à la volée, liés à leur campagne respective.
- Des `LIVE_NOTE` créées pendant les sessions.

### Couture vers l'étape 7

UC-11 demande un espace partagé dont Antoine est le propriétaire, et des joueurs qui ont un compte ou en créent un en
suivant le lien (UC-10). Satisfait.

**Couture continue.**

---

## Étape 7 — Invitation des joueurs réguliers et gestion des membres

**UC porteur :** UC-11 | **UJ porteur :** UJ-UC-11

### Ce qu'Antoine cherche à faire

Antoine a des groupes stables pour chaque campagne. Il veut inviter ses joueurs réguliers comme membres — ils accèdent à l'historique de la campagne entre les sessions et trouvent leurs personnages directement.

### Comportements observables

- Pour chaque campagne, Antoine ouvre les paramètres de campagne.
- Il y génère un lien d'invitation de périmètre `SPACE` (accès durable).
- Il peut configurer une date d'expiration ou un nombre maximum d'utilisations.
- Il partage le lien à ses joueurs.
- Quand un joueur utilise le lien avec un compte existant, un `SpaceMembership` est créé en statut `ACTIVE` (UC-09). Le lien d'espace vaut accord du MJ : il n'a rien à valider (RB-11-03). La vue cohérente que le joueur obtient ensuite relève d'UC-12 (vue joueur).
- Quand un joueur sans compte utilise le lien, il crée son compte dans le même parcours (UC-10 A3), puis devient membre de l'espace (RB-09-12). Aucun `GuestAccess` n'intervient : le lien d'espace n'en crée pas.
- Antoine associe chaque joueur membre à son personnage (`SpaceMembership` + personnage associé, UC-11 A1).
- Il peut révoquer une invitation active (UC-11 A2) ou retirer un membre (UC-11 A3) sans perdre ses données. L'écran des membres sert à suivre et à retirer.

### État laissé

- Des `SpaceMembership` actifs existent dans chaque campagne, associés à des personnages.
- Les joueurs ont accès aux contenus `PUBLIC` de leur campagne et à leur propre fiche de personnage.

### Couture vers l'étape 8

UC-08 demande des joueurs qui peuvent entrer dans l'espace, et un contenu à partager. Satisfait : des membres existent
dans chaque campagne.

**Couture continue.**

---

## Étape 8 — Session avec joueurs : partage d'informations en direct

**UC porteurs :** UC-06, UC-08, UC-09

### Ce qu'Antoine cherche à faire

Pendant la session, Antoine veut partager des informations aux joueurs au bon moment — une carte, un document de lore, une révélation. Il contrôle ce qui est visible.

### Comportements observables

- Antoine lance une session depuis sa campagne. Les joueurs membres y ont accès via leur compte.
- Pour les joueurs occasionnels ou les sessions ponctuelles, Antoine génère un lien de session ponctuel (portée
  `SESSION`, un `GuestAccess` par personne qui l'ouvre) depuis la vue session (UC-09).
- Depuis la vue session, il ouvre un document et clique « Partager ». La `visibility` passe de `GM_ONLY` à `PUBLIC` — changement durable au-delà de la session (UC-08).
- Les joueurs voient immédiatement le document dans leur vue session joueur.
- Antoine peut retirer le partage à tout moment (`Unshare()`).
- Limite compte `FREE` : 6 joueurs par session. Si Antoine a plus de 6 joueurs pour une session, le septième est refusé (RB-09-21) ; l'offre Pro lève la limite, mais après le MVP.

### État laissé

- Des `Document` avec `visibility = PUBLIC` existent dans les campagnes.
- Les joueurs membres ont accès à l'historique des sessions et au lore partagé entre les sessions.

---

## Points de friction propres à Antoine

Ces points viennent de la [fiche persona](../decouverte/personas/persona-05-antoine.md) et de UJ-UC-07.

1. **Dashboard multi-campagnes** : la fiche persona pose directement la question « Y a-t-il un dashboard multi-campagnes ou faut-il naviguer campagne par campagne ? » Oui : le tableau de bord liste tous ses espaces et permet de passer de l'un à l'autre. Il est décrit dans les [écrans des espaces](../../docs/features/espaces/ecrans.md) et dans [l'interface](../../docs/reference/interface.md).

2. **Types personnalisés absents du MVP** : Antoine veut créer un type « Faction » avec les propriétés propres à
   Blades in the Dark. Les types personnalisés sont Could Have post-MVP
   ([matrice](../vision/matrice-de-priorites.md#types-de-document-personnalisés)). En première livraison, il modélise
   ses factions comme des documents libres — valeur réelle, mais moins différenciante.

3. **Dossiers par défaut imposés au premier regard** : la fiche persona indique qu'Antoine va tester l'agnosticisme
   système immédiatement. Si les dossiers de départ sont renommables et supprimables (ce qu'ils sont, UC-05), la
   friction disparaît. Si ce n'était pas le cas, Antoine abandonnerait.

4. **Associer un modèle à un dossier, sans attendre UC-13** : un dossier peut avoir un modèle par défaut dès le MVP, choisi parmi les documents du même espace marqués comme modèles (RB-05-06, R-LIB-25). Antoine doit donc refaire son modèle dans chaque campagne. C'est un élément « important », que la matrice coupe en premier si le temps manque.

5. **Limite de 6 joueurs par session (FREE)** : la fiche persona ne dit pas la taille des groupes d'Antoine. Si l'un
   d'eux dépasse 6 joueurs, le septième est refusé (RB-09-21).

6. **Réutilisation cross-campagne via l'espace personnel, sans instanciation dans le MVP** : la fiche persona demande
   explicitement un espace personnel où stocker ses contenus réutilisables — templates de PNJ, factions génériques,
   fragments de lore — pour les instancier ensuite dans la campagne qui en a besoin, sans les dupliquer. L'espace
   personnel d'Antoine existe dès l'étape 1 (créé automatiquement à la création du compte) et peut porter ce contenu
   réutilisable (`isReusable`). Mais l'instanciation indépendante d'un document de l'espace personnel vers une
   campagne cible relève d'UC-13, explicitement hors première livraison. Dans le MVP, ranger un document personnel
   dans une campagne l'y copie et met l'original à la corbeille (R-LIB-37). Pour servir une fiche à ses trois
   campagnes, Antoine doit donc la ressaisir ou en garder plusieurs exemplaires.

---

## Table récapitulative des coutures

| # | Couture | Étapes | Statut | Détail |
|---|---|---|---|---|
| C1 | Inscription → création de campagnes | 1 → 2 | **Continue** | UC-02 précondition = application accessible. Antoine est authentifié. Satisfait. |
| C2 | Campagnes créées → adaptation des dossiers | 2 → 3 | **Continue** | UC-05 précondition = campagne existante + MJ propriétaire. Satisfait pour les trois campagnes. |
| C3 | Dossiers adaptés → création du contenu | 3 → 4 | **Continue** | UC-04 précondition = campagne existante + MJ y ayant accès. Satisfait. Les dossiers renommés sont immédiatement utilisables. |
| C4 | Contenu créé → configuration vue session | 4 → 5 | **Continue** | UC-06 (SessionViewConfig) précondition = campagne existante. Satisfait. Les dossiers renommés apparaissent avec leur nouveau nom. |
| C5 | Vue session configurée → conduite de session | 5 → 6 | **Continue** | UC-06 lancement : campagne existante + MJ authentifié. La SessionViewConfig configurée est retrouvée à l'identique. |
| C6 | Conduite de session → invitation membres | 6 → 7 | **Continue** | UC-11 précondition = campagne existante + MJ propriétaire + joueurs disposant d'un compte (ou en créant un via UC-09/UC-10). Satisfait. L'octroi (`SpaceMembership`) relève d'UC-09 (joueur) et UC-11 (MJ) ; la vue joueur post-accès relève d'UC-12. |
| C7 | Membres invités → partage en session | 7 → 8 | **Continue** | UC-08 préconditions = espace existant + joueurs ou accès invités pouvant y accéder + contenu à partager existant. `SpaceMembership` actifs existent. Satisfait. |
| C8 | Modèles de dossier | 3 | **Continue** | Antoine peut donner un modèle à ses dossiers Factions, Suspects ou Clocks dès le MVP (RB-05-06, R-LIB-25, R-LIB-26). Le modèle vient du même espace. Seule la réutilisation d'une campagne à l'autre attend UC-13. |
| C9 | Dashboard multi-campagnes | 2, 6 | **Continue (couture)** | Le tableau de bord montre tous les espaces où le MJ est propriétaire ou membre (UC-02). Étape 2 : création des trois campagnes. Étape 6 : Antoine accède à son tableau de bord et retrouve ses trois campagnes, puis navigue entre elles pour conduire ses sessions. La navigation multi-espaces est continue — pas de rupture de parcours. |
