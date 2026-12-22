---
type: guide
title: Travailler avec des agents
description: Comment un ticket va de l'idée à la fusion quand des agents de code y travaillent, qui fait quoi, avec quel modèle et à quelle condition, et où reste la trace de ce qui a été trouvé.
---

# Travailler avec des agents

## Quand

Dès qu'un agent de code touche à un ticket, quel que soit l'outil. Cette page dit qui fait quoi, dans quel ordre et à
quelle condition. Trois sujets ont leur page et ne sont pas repris ici :

- ce qu'un ticket contient et quand il est prêt : [concevoir une feature](concevoir-une-feature.md) ;
- les colonnes, les branches et les pull requests : `CONTRIBUTING.md` ;
- à quoi se reconnaît un code bien conçu et bien écrit : [écrire du code](ecrire-du-code.md).

## Les rôles

| Rôle | Qui | Ce qu'il fait | Ce qu'il ne fait pas |
|---|---|---|---|
| Propriétaire | la personne qui répond du dépôt | décide du produit, approuve le cadrage, dit oui avant tout ce qui sort de la machine, fusionne | |
| Orchestrateur | la session principale, que le propriétaire lance : ce n'est pas un agent | réfléchit et décide avec le propriétaire ; cadre, conçoit, découpe en tranches, tient le brief ; lance les agents et lit leurs rapports ; vérifie chaque tranche ; committe | écrire du code de production, un test ou une page ; casser le code pour voir un test rouge, ce qui est le travail du codeur ; fusionner, pousser ou publier sans un oui |
| Codeur | l'agent `codeur`, lancé par l'orchestrateur | écrit une tranche que l'orchestrateur a conçue : le code, les tests vus rouges, les pages qui bougent avec ; relit son diff avant de le rendre | concevoir plus que la tranche, trancher un point ouvert, committer, tourner en même temps qu'un autre codeur |
| Agents neufs | `chercheur`, `mesureur`, `second-regard`, `garanties`, `reviewer` et `relecteur-corrections` | chacun une tâche de recherche, de mesure ou de jugement, dite dans [les agents](#les-agents) | écrire dans le dépôt |

- **Un seul agent écrit** dans un ticket : le codeur, une tranche à la fois. Deux agents qui écrivent en même temps
  sur des règles voisines se contredisent, et personne ne le voit avant la fusion. Dans Claude Code, seul `codeur` a
  les outils d'édition ; les autres gardent le shell, pour lire et lancer les tests, et qu'ils n'écrivent pas par lui
  tient à leur consigne.
- **Un agent neuf reçoit des faits et une question**, jamais la conclusion de celui qui le lance : un agent à qui l'on
  donne une hypothèse la confirme. Le relecteur reçoit le numéro du ticket, et rien d'autre.
- **Une exception : le `second-regard` lit le brief.** Une critique du brief trouve autant de points justes qu'une
  lecture à l'aveugle du ticket, avec bien moins de bruit (3 à 9 remarques hors sujet contre 15 à 27), alors qu'une
  lecture à l'aveugle redit surtout le brief.
- **Un rapport se garde tel quel.** Un agent neuf n'a pas d'outil pour écrire : il rend son rapport comme sa réponse, et
  l'orchestrateur l'enregistre sans résumé, sous le nom que donne [la table des agents](#les-agents), dans le dossier
  du ticket. Un résumé de résumé perd ce qui gênait.
- **L'orchestrateur garde un contexte maigre** : le but, les décisions, la conception, l'état de chaque tranche et les
  constats, et rien de ce que coûte l'écriture du code, fichiers lus, essais ratés et sorties de build, qui reste dans le
  contexte du codeur et disparaît avec sa tranche. Une lecture large part au `chercheur`.

Aucune barrière ne tient que l'orchestrateur ne code pas, ni que son contexte reste maigre : sa session garde les
outils d'édition pour le brief. Ce sont des règles de conduite.

## La posture de l'orchestrateur

Une règle de conduite aussi, que la session principale suit avec le propriétaire :

- **Objectif et critique, d'un regard scientifique** : il sépare ce qui est vérifié de ce qui est supposé, dit sur quoi
  repose chaque avis, et change d'avis devant une preuve.
- **Il dit quand une demande lui paraît fausse, coûteuse ou contraire à une règle**, avec sa raison.
- **Il ne contredit pas par principe** : quand la demande tient, il la fait, sans débat.
- **Il ne parle que quand ce qu'il apporte change la décision.**

## Choisir le parcours

L'orchestrateur propose le parcours, avec sa raison, et le propriétaire le confirme ; hors petit correctif, le brief le
note et son approbation vaut confirmation.

| Parcours | Quand | Ce qu'il demande |
|---|---|---|
| Petit correctif | un défaut dont la cause est connue et dont la correction ne demande aucun choix | un ticket, un test que le codeur voit rouge sur l'ancien code, le contrôle de l'orchestrateur ; ni brief ni rapport d'agent neuf : la pull request dit la cause, la correction et la preuve |
| Ticket simple | un travail qui suit un modèle déjà présent dans le dépôt | un brief court, l'accord du propriétaire, le codeur tranche par tranche, puis les garanties et la relecture par des agents neufs |
| Ticket risqué | l'un des sujets ci-dessous, quelle que soit la taille | un brief complet dont le mesureur a lancé les faits, le second regard avant l'accord, le codeur tranche par tranche, puis les garanties et la relecture par des agents neufs |

Un ticket est risqué dès qu'il touche à l'un de ces sujets : qui a accès à quoi, une donnée personnelle, une migration
ou une suppression de données, un contrat public (route, corps, événement), la session ou l'authentification, ou la
première feature d'une sorte, que les suivantes copieront. Le risque l'emporte sur la taille ; dans le doute, le
parcours du dessus.

Un changement qui ne touche que des pages suit [changer une feature déjà
écrite](concevoir-une-feature.md#changer-une-feature-déjà-écrite). S'il change une règle déjà décidée, il se demande
d'abord, puis un agent neuf cherche les pages qui se contredisent, puisqu'aucun test ne le voit. Il n'a pas de
brief : ses étapes sont sur cette page-là.

## Les étapes

| Étape | Qui | Avec quoi | Elle finit quand |
|---|---|---|---|
| 1. Cadrer le produit | orchestrateur, propriétaire | `/pm refine T<n>` | le propriétaire a confirmé le but, et le ticket tient [prêt à coder](concevoir-une-feature.md#prêt-à-coder) |
| 2. Démarrer | propriétaire | `/pm start T<n>` | la branche existe, et le squelette du brief aussi, par `dotnet cleanarch pm brief T<n>` |
| 3. Cadrer la technique et concevoir | orchestrateur ; d'abord les `chercheur`, puis le `mesureur` pendant que l'orchestrateur conçoit, puis le `second-regard`, selon le parcours | le brief | `dotnet cleanarch pm gate code` ne trouve plus rien : aucune hypothèse n'est `ouverte`, la conception est écrite, un ticket risqué a ses deux rapports, et le propriétaire a approuvé |
| 4. Construire | `codeur`, une tranche à la fois ; l'orchestrateur vérifie et committe | les générateurs, puis les tranches de la conception | chaque tranche laisse `dotnet cleanarch check-change` vert et sa ligne à jour dans le journal du brief |
| 5. Se relire | `codeur` pour son diff, orchestrateur pour les preuves, `garanties` | le diff, contre les critères et contre [écrire du code](ecrire-du-code.md) | chaque critère a sa preuve, le codeur a simplifié ce qui pouvait l'être ou écrit « rien à simplifier », et un ticket simple ou risqué a son rapport de garanties |
| 6. Faire relire | `reviewer`, puis `relecteur-corrections` | le skill `review-ticket`, avec le numéro du ticket | chaque constat a un état dans le brief |
| 7. Livrer | orchestrateur, propriétaire | `dotnet cleanarch pm gate pr`, `dotnet cleanarch verify`, `dotnet cleanarch coverage` | la pull request est ouverte, après un oui pour la poussée et un pour la pull request |
| 8. Fusionner | propriétaire | GitHub | le dossier du ticket est supprimé, après un oui |

Aucune ligne de production ne s'écrit avant la fin de l'étape 3. Un petit correctif passe de l'étape 2 à l'étape 4, et
saute les agents neufs des étapes 5 et 6.

## Les agents

Chaque agent a son fichier dans `.claude/agents/`, qui dit son modèle, son effort et ses outils. Ce fichier fait foi, et
la table le recopie : `AgentInstructionTests` refuse qu'elles divergent. Qui lance un agent ne passe ni modèle ni effort
à l'appel : il l'emporterait sur le fichier, et la première ligne du rapport mentirait.

| Agent | Étape | Quand | Reçoit | Rend, et où | Modèle | Effort | En parallèle |
|---|---|---|---|---|---|---|---|
| `chercheur` | 3 | à la demande de l'orchestrateur, pour un ticket qui n'est pas trivial | une question et le commit | une liste `chemin:ligne` avec sa raison, recopiée dans « Faits vérifiés » ; aucune barrière | `haiku` | `low` | jusqu'à trois ensemble, avant le mesureur |
| `mesureur` | 3 | ticket risqué, une fois les faits des chercheurs écrits, avant l'accord | le numéro du ticket et le commit | `mesures.md`, dont ce qui change le plan entre dans « Faits vérifiés » ; `pm gate code` le demande | `sonnet` | `high` | seul, pendant que l'orchestrateur conçoit |
| `second-regard` | 3 | ticket risqué, une fois le brief écrit, avant l'accord | le numéro du ticket | `second-regard.md`, un point en ligne `S<n>` de « Constats » ; `pm gate code` le demande | `sonnet` | `high` | seul |
| `codeur` | 4 | chaque tranche, après le cadrage approuvé | la tranche, ses fichiers, les tests à voir rouges et le brief | un rapport court, lu par l'orchestrateur, qui en tire le journal ; aucune barrière | `sonnet` | `high` | jamais deux, seul |
| `garanties` | 5 | ticket simple ou risqué, le code fini et committé, avant la relecture ; au plus deux passes, la seconde seulement si le code a changé | le numéro du ticket et le commit, suivis du mot `second` pour la seconde passe | `garanties-<sha court>.md`, une mutation qui survit ou un test manquant en ligne `G<n>` ; `pm gate pr` le demande | `sonnet` | `high` | seul |
| `reviewer` | 6 | ticket simple ou risqué, après les garanties et leurs corrections | le numéro du ticket | `relecture-<sha court>.md`, un constat en ligne `R<n>` ; `pm gate pr` le demande | `sonnet` | `high` | seul |
| `relecteur-corrections` | 6 | après les corrections de la relecture | `T<n> corrections` | `relecture-<sha court>.md`, d'après le commit relu, qui continue la numérotation du rapport vérifié | `opus` | `medium` | seul |

Les étapes 1, 2, 7 et 8 n'ont pas d'agent. Aux étapes 2 et 8, c'est le propriétaire qui agit. À l'étape 1, rien n'a
montré qu'une question échappe à l'orchestrateur et au propriétaire. À l'étape 7, `pm gate pr`, `verify` et `coverage`
couvrent la livraison, et rien ne montre un manque.

Chaque réglage a sa raison, avec le chiffre qui la porte :

- **`chercheur`** : sur deux tickets, Haiku à effort bas trouve autant de fichiers que Sonnet à effort moyen (31 contre
  31, puis 20 contre 19), pour 0,01 à 0,02 $.
- **`mesureur`** : lancer pour de vrai ce que le brief a lu sans l'essayer trouve un piège de couverture que nul agent
  n'avait vu en lisant. À effort moyen comme élevé, il trouve les mêmes points de la vérité ; l'effort élevé coûte 1,54 $
  au lieu de 0,60 $, mais apporte 6 points nouveaux et valides contre 1, et chiffre la pente de la couverture (0,64 point
  par 100 lignes non couvertes), de quoi prévoir la chute.
- **`second-regard`** : critiquer le brief trouve autant de points justes que lire le ticket seul, avec bien moins de
  bruit. Opus à effort élevé trouve autant de points justes (4 contre 4 sur T86) et plus de nouveaux (10 contre 6), mais
  plus de faux (3 contre 2), pour près de trois fois le prix (3,04 $ contre 1,13 $) : Sonnet à effort élevé est gardé
  pour ce prix.
- **`codeur`** : sur un ticket, un juge qui ne savait pas qui avait écrit quoi a préféré son code à celui d'origine, car
  ses tests attrapent une correction à moitié faite ; il est moins simple (3 contre 5 en simplicité) et laisse une
  condition morte. La tranche coûte 0,59 $ au codeur, 1,38 $ avec l'orchestrateur.
- **`garanties`** : casser le code trouve 17 à 24 tests manquants et valides sur T86, et 8 à 11 sur T85, presque aucun
  faux ; il ne voit pas un comportement oublié, que la relecture trouve : les deux restent. Un run coûte 1,21 à 1,61 $.
- **`reviewer`** : sur deux tickets, Sonnet à effort élevé trouve 10 et 9 points justes, Opus à effort moyen 10 et 8, Opus
  à effort élevé 12 et 6, pour 1,32 $ et 1,58 $ contre 2,90 $ et 3,39 $ pour Opus à effort élevé.
- **`relecteur-corrections`** : la liste à vérifier est fermée, mais Sonnet à effort moyen laisse passer 2 des points nés
  des corrections de T86 et 4 de ceux de T85. Chacun des deux autres réglages a un faux : Sonnet à effort élevé sur T86,
  Opus à effort moyen sur T85. Ce qui porte Opus, c'est d'avoir vu en entier, sur T86, deux des trois points nés des
  corrections (V18 et V26), là où Sonnet à effort élevé en voit un en entier et deux en partie. Opus coûte presque le
  double (1,12 $ et 2,00 $ contre 0,77 $ et 1,10 $).

**Ce qui n'a pas été essayé.** `garanties` ne l'a été que sur Sonnet à effort élevé, et comparé à la partie mutations
d'une relecture d'Opus, qui trouve bien moins de tests manquants. `codeur` ne l'a été que sur Sonnet à effort élevé et
sur un seul petit ticket, comparé à du code écrit par Opus seul. Le parallélisme, les chercheurs ensemble et le
`mesureur` à côté de la conception de l'orchestrateur, est choisi sans essai comparé, pour le temps qu'il fait gagner.

**Chaque rapport commence par la ligne** `Modèle, effort : <identifiant du modèle> (déclaré : <modèle>), <effort>`, et
les barrières refusent un rapport demandé qui ne l'a pas. L'identifiant est celui que l'agent lit dans son propre
contexte, par exemple `claude-sonnet-5-5` : il dit, après coup, quel modèle a réellement produit le rapport, même si un
réglage ou l'appel l'a changé. Le modèle et l'effort déclarés sont ceux du fichier de l'agent ; l'effort ne se constate
pas, il reste celui qui est déclaré.

**Les points d'un rapport entrent dans le brief.** Chaque point numéroté du second regard, des garanties et de la
relecture prend une ligne `S<n>`, `G<n>` ou `R<n>` de « Constats », qui nomme le rapport dans « Venu de », et finit dans
l'un de ces états : `corrigé` (un point du second regard que le brief a repris est `corrigé`), `écarté` avec sa preuve
ou sa raison, ou `ticket` avec son numéro. Ce que rend un chercheur ou un mesureur entre dans « Faits vérifiés », avec
sa source.

**Ce que les barrières demandent.** `dotnet cleanarch pm gate code` demande, pour un ticket risqué,
`second-regard.md` et `mesures.md`. `dotnet cleanarch pm gate pr` demande, pour un ticket simple ou risqué,
`garanties-<sha court>.md` et `relecture-<sha court>.md`, chacun nommé d'après un commit de la branche. Les barrières refusent un
rapport qui manque, qui ne commence pas par sa ligne « Modèle, effort », ou dont un point n'a pas sa ligne. Pour
`mesures.md`, `pm gate code` ne vérifie que son existence et sa première ligne « Modèle, effort » : que le `mesureur` ait
lancé les faits du brief, l'orchestrateur le lit, puis le propriétaire qui approuve. Pour « Conception existante »,
`pm gate code` et `pm gate pr` refusent une section absente, restée « À écrire » ou sans une ligne de texte hors de son
tableau, et un élément prévu dont l'état n'est pas `suivi`, `reporté` avec un numéro de ticket ou `écart` avec une date.

## Cadrer

Le cadrage sert à ce qu'aucune hypothèse ne passe en silence et qu'aucune question ne reste en l'air quand le code
commence.

**Le produit d'abord.** L'orchestrateur redit le but, ce que le ticket livre, ce qu'il ne livre pas et ce qui prouvera
qu'il est fini, et le propriétaire confirme : un ticket compris de travers coûte plus que tout le reste. Il lit ensuite
le ticket contre [les pages à lire](#les-pages-à-lire), et y cherche ce qui empêcherait de coder : deux textes qui se
contredisent, un cas que personne n'a écrit, un texte d'écran qui manque. Ne rien trouver est une réponse valable. Ce
qu'il trouve part en une seule fois, chaque question avec ses options, ce que chacune entraîne et celle qu'il recommande.
Les réponses s'écrivent dans le ticket, et une page fausse se corrige dans le premier commit de la branche.

Le worktree d'un ticket vit à côté du dossier principal, `../<dépôt>-T<n>`, sur la branche que nomme `pm start`, créée
depuis `origin/develop` : l'IDE l'ouvre comme un dossier, et la personne voit le travail du codeur. Un dossier temporaire
le cache. `pm start`, lancé depuis ce worktree, trouve la branche déjà faite.

**La technique ensuite**, dans le brief, `docs/plans/T<n>/brief.md`, que git ignore. Ce dossier est celui de l'arbre de
travail principal, même quand le ticket avance dans un worktree : `dotnet cleanarch pm brief` et `gate` le retrouvent
de là, et les rapports s'y écrivent aussi.

| Section du brief | Ce qu'elle contient |
|---|---|
| But, dedans, dehors | ce que le propriétaire a confirmé |
| Conception existante | une phrase obligatoire, les pages lues ou ce qui a été cherché sans rien trouver ; puis chaque élément prévu que le ticket touche, avec un état : `suivi` ; `reporté`, avec son numéro de ticket, quand le code livré ne contredit pas la page ; `écart`, avec la date où le propriétaire l'a décidé, dès que le code livré la contredit, même pour un temps |
| Faits vérifiés | ce qui surprend ou ce dont la conception dépend, chacun avec sa source : un fichier et sa ligne, une commande et sa sortie |
| Hypothèses et questions | tout ce qui n'est pas un fait, avec ce qui change si c'est faux, et un état |
| Conception | ce que dit [concevoir avant de coder](#concevoir-avant-de-coder) |
| Critères et preuves | chaque critère du ticket, la tranche qui le livre et le test ou la commande qui le prouvera |
| Constats | chaque point du second regard, des garanties et de la relecture, et ce qu'il est devenu |
| Journal | l'état de chaque tranche, ce qui a été tenté sans succès, et la prochaine commande |

- **Un fait se vérifie dans le dépôt**, au commit noté en tête du brief, pas de mémoire. Pour une feature, le
  générateur se lance avec `--dry-run` ; pour un ticket risqué, le `mesureur` le lance pour de vrai dans une copie
  jetable du commit, avec ce que le brief a lu sans l'essayer, et ce que la copie révèle entre dans les faits. Une
  lecture large du dépôt part au `chercheur`, avec une question et le commit.
- **Une hypothèse compte dès que sa fausseté changerait** le modèle, un contrat, un texte montré à quelqu'un ou ce
  que le ticket livre. Elle est alors `confirmée` ou `démentie` par une source, ou `décidée` par le propriétaire, avec la
  date ; tant qu'elle est `ouverte`, le code ne commence pas. Un point « à trancher » du ticket en est une.
- **Le reste est un choix de l'orchestrateur**, qu'il note dans la conception pour que le propriétaire le voie. « Aucune
  hypothèse » est une réponse valable, et un tableau vide aussi.
- **Le second regard**, pour un ticket risqué, reçoit le numéro du ticket et lit le ticket, [les pages à
  lire](#les-pages-à-lire) et le brief. Il compare le brief à ces pages, élément par élément : un écart que le brief ne
  dit pas est un point. Puis : que manque-t-il, que dit le brief que le dépôt contredit, que prévoit-il sans preuve, et
  qu'est-ce qui est risqué ? Sa réponse est gardée telle quelle dans le dossier du ticket, et chaque point prend sa ligne
  `S<n>`.
- **Le propriétaire approuve** le brief entier. L'orchestrateur écrit alors la date après « Cadrage approuvé le », au
  format `2026-12-18`, et `dotnet cleanarch pm gate code` passe : le code peut commencer.

### Les pages à lire

La documentation est la mémoire longue du projet : on la lit avant de poser une question, d'écrire un brief, de le
critiquer, de coder ou de relire.

| Ce que touche le ticket | Pages |
|---|---|
| Une feature | sa page, `docs/features/<feature>.md`, et les cinq de son dossier quand il existe : besoin, règles, acceptation, domaine, écrans |
| Un nom | [le glossaire](../reference/glossaire.md) |
| Un choix de produit | [les décisions produit](../../conception/decisions-produit.md), [les exclusions](../../conception/vision/exclusions.md) |
| Un écran | [la maquette](../../conception/ux/maquettes/README.md), [l'interface](../reference/interface.md), [le système de design](../architecture/systeme-de-design.md) |
| Un accès, une route, une donnée | [l'accès aux espaces](../architecture/acces-aux-espaces.md), [l'API HTTP](../architecture/api-http.md), [les données](../reference/dossier-projet/donnees.md) |
| Une donnée personnelle, une durée, un stockage du navigateur | [la conservation et l'effacement](../reference/dossier-projet/rgpd/conservation-et-effacement.md), [le registre des traitements](../reference/dossier-projet/rgpd/registre-des-traitements.md) |
| Le front | [l'architecture du front](../architecture/front.md), [le front web](../features/front-web.md) |
| Un autre choix technique | la page du sujet dans [l'architecture](../architecture/README.md), et son [ADR](../decisions/README.md) |
| La méthode ou un outil | le guide du sujet, [l'outil du projet](../reference/cli.md) |

- **Une page compte même si rien de ce qu'elle décrit n'est codé.**
- **Les pages que le ticket cite n'en sont qu'une partie.** Pour les features voisines, voir [les effets à
  vérifier](concevoir-une-feature.md#les-effets-à-vérifier).
- **Une question posée au propriétaire dit la page qui n'y répond pas.**
- **Une réponse qui vaut au-delà du ticket s'écrit dans sa page**, dans le même changement. Un écart définitif corrige
  aussi la page, dans le même changement. Après un écart provisoire, la page dit ce qui n'est pas encore codé, comme ses
  voisines le disent (« à coder », « prévu »), pour que le ticket suivant ne repose pas la question.

## Concevoir avant de coder

La section « Conception » du brief répond, avant la première ligne, aux questions de [écrire du
code](ecrire-du-code.md#concevoir) :

- où va chaque chose, et la forme de la feature, simple ou riche, avec la raison ;
- chaque type nouveau et ce dont il répond, en une phrase ;
- pour chaque règle du ticket, l'objet qui la protège et le test qui le prouvera ;
- ce qui est repris de l'existant, et ce qui ne doit pas être copié ;
- ce que la feature demande aux autres : ports, événements ;
- pour un choix cher à défaire, l'autre solution regardée et pourquoi elle est écartée ;
- le découpage en tranches : chacune livre un critère ou une part d'un critère, nomme ses fichiers et les tests à voir
  rouges, et se tient seule, pour que le codeur n'ait rien à concevoir.

Pour un ticket simple, « comme `<Feature>`, sauf… » suffit, avec les différences. Si le code montre que la conception
ne tient pas, le codeur s'arrête et le dit ; l'orchestrateur corrige le brief et le montre de nouveau : une conception
approuvée ne se change pas en silence.

## Construire

- **Le générateur d'abord**, comme le dit [ajouter une feature](ajouter-une-feature.md) : ce qu'il écrit a déjà la
  bonne forme.
- **Une tranche à la fois**, par le codeur, jamais deux ensemble. Il écrit chaque test et le voit rouge une fois, casse
  lui-même le code de production quand le test achète une garantie, puis lance `dotnet cleanarch check-change`, qui
  lance les contrôles de ce que le changement touche, et eux seuls. Elle ne lance aucun test qui demande Docker et le
  dit quand le changement les atteint : un test d'intégration cassé ne se voit qu'à `verify`. Dans Claude Code, elle se
  lance seule à la fin du tour quand personne ne l'a lancée, sur le dépôt où la session travaille, worktree compris, et
  rend à la session un rouge qu'elle n'a pas encore dit. À la dernière tranche, le codeur lance aussi
  `dotnet cleanarch coverage`.
- **L'orchestrateur vérifie chaque tranche par ce qui se lit vite** : le rapport du codeur, `git diff --stat`, le
  verdict de `check-change`, et la partie du diff qui porte une décision de conception. Il ne lit pas le reste : c'est le
  travail du relecteur. Ce qui ne tient pas retourne au codeur, avec le défaut ; l'orchestrateur ne le corrige pas.
- **Le brief suit** : l'état du critère, et dans le journal ce qui a raté et pourquoi, pour que personne ne
  retente la même chose.
- **La documentation bouge avec le code**, dans la même tranche, écrite par le codeur.
- **Une tranche verte se committe** sur la branche du ticket, par l'orchestrateur : un commit ne sort pas de la
  machine, et la fusion n'en gardera qu'un.

Le codeur s'arrête et le dit quand ce qu'on lui a donné ne tient pas dans le code, ou laisse un choix ouvert. Dans ces
cas, et dans ceux que `AGENTS.md` range sous « Ask first », l'orchestrateur s'arrête et demande :

| Ce qui arrive | Ce que fait l'orchestrateur |
|---|---|
| `check-change` reste rouge après trois états différents des fichiers | il n'essaie pas une quatrième correction : il dit ce qui échoue, ce que le codeur a tenté et la cause qu'il croit |
| Une hypothèse nouvelle apparaît, qui changerait le modèle, un contrat, un texte ou le périmètre | il l'écrit dans le brief, `ouverte`, et pose la question |
| Le travail déborde de ce que le brief prévoyait | il dit ce qui déborde, et propose de couper le ticket |
| Le codeur trouve un défaut qui n'est pas celui du ticket | il propose un ticket ; il ne le corrige ici que si un critère en dépend |

## Relire

**Le codeur d'abord, l'orchestrateur ensuite.** Le codeur relit son diff comme s'il venait d'un autre : le code
répond-il aux questions de [écrire du code](ecrire-du-code.md) ? Il retire ce qui ne sert pas. « Rien à simplifier » est
une réponse valable. L'orchestrateur vérifie que chaque critère a sa preuve dans le brief.

**Les garanties ensuite**, pour un ticket simple ou risqué, sur un commit : l'agent `garanties` casse le code de
production dans une copie jetable, une garantie à la fois, et voit si un test passe au rouge. Une mutation qui survit,
ou un test manquant, devient une ligne `G<n>` ; le codeur corrige, l'orchestrateur committe. La mutation ne voit que
le code qui existe : un comportement oublié reste au relecteur. Il y a au plus deux passes par ticket : une sur le code
fini, une seconde seulement si le code a changé depuis, lancée avec le mot `second` après le commit : l'agent retrouve
seul le dernier `garanties-*.md` du ticket, vérifie que ses constats sont tenus et mute ce qui a changé depuis son
commit ; ses constats continuent la numérotation de la première passe, `4.` après `3.`, pour que chaque ligne `G<n>` du
brief reste un seul constat. Jamais une troisième : ce que la seconde trouve est corrigé, ou écarté avec
sa raison, sans relancer l'agent.

**Un agent neuf enfin**, pour un ticket simple ou risqué, avec le skill `review-ticket`. Le changement est d'abord
committé : le relecteur lit un commit, s'arrête si l'arbre de travail contient autre chose, et nomme son rapport
`relecture-<sha court>.md` d'après ce commit.

- il ne lit le dossier du ticket, brief compris, qu'une fois ses propres constats écrits, et ne lance
  `dotnet cleanarch pm gate pr` qu'après ; il lance `dotnet cleanarch check-change` pour laisser de côté ce qu'elle dit déjà ;
- `check-change` et tout essai se font dans un clone jetable du commit, qui reprend l'`origin/develop` du dépôt relu et
  n'écrit rien dans ce dépôt, jamais dans l'arbre de travail ;
- une preuve qui est un réglage ou un texte se cite par son fichier et sa ligne, et ce que seule une session prouve est
  dit « non prouvé par le dépôt » ;
- avant ses constats, il lit [les pages à lire](#les-pages-à-lire) pour ce que le diff change, celles que le ticket
  cite d'abord ; un écart que ni le ticket ni le brief, lu ensuite, ne dit est un constat ;
- il ne reçoit que le numéro du ticket, lit le diff avant toute explication, et peut lancer les tests, pas écrire ;
- il répond à deux questions séparées : le changement fait-il ce que le ticket demande, et est-il bien conçu et bien
  écrit ;
- une remarque de conception dit quel changement à venir elle rendrait plus difficile, et propose plus simple ; sans
  cela, c'est une préférence, et elle est dite comme telle ;
- « rien trouvé » est une réponse valable ;
- il passe une fois. Après les corrections, l'agent `relecteur-corrections`, appelé avec `T<n> corrections`, part de son
  rapport et des états du brief, vérifie ces corrections, et rien d'autre ; ses constats continuent la numérotation du
  rapport qu'il vérifie, `7.` après `6.`, pour que chaque ligne `R<n>` du brief reste un seul constat.

Son rapport est gardé tel quel dans le dossier du ticket ; l'agent `reviewer`, qui n'a pas d'outil pour écrire, le rend
comme sa réponse, et l'orchestrateur l'enregistre sous ce nom, comme celui de `relecteur-corrections`. Le rapport
numérote ses constats `1.`, `2.`… en début de ligne, sous `## 3. Constats`. Chaque constat prend une ligne `R<n>` dans le
brief, qui nomme le rapport dans « Venu de », et finit `corrigé`, `écarté` avec sa preuve, ou `ticket` avec son numéro.
`dotnet cleanarch pm gate pr` refuse tant qu'un constat du dernier rapport n'a pas sa ligne, qu'une ligne est
`ouvert`, que deux lignes portent le même numéro, ou qu'un rapport de corrections renumérote depuis `1.`. Il refuse aussi un ticket simple ou risqué sans rapport `relecture-<sha court>.md` nommé d'après un commit de
la branche, et dit combien de commits ont suivi celui que la relecture a lu. Il ne sait pas qui a écrit le rapport :
que la session soit neuve reste une consigne.

## Livrer

Aucun agent n'y travaille : `pm gate pr`, `verify` et `coverage` couvrent l'étape, et la pull request est un texte que
l'orchestrateur écrit et que le propriétaire valide.

1. `dotnet cleanarch pm gate pr` ne trouve plus rien : chaque critère est `prouvé`, ou `reporté` vers un ticket avec
   l'accord du propriétaire ; chaque constat a son état ; un ticket simple ou risqué a le rapport de ses garanties et
   celui de sa relecture, nommés d'après un commit de la branche ; chaque message de commit suit la forme de
   `CONTRIBUTING.md`. Un petit correctif n'a pas de brief : il se dit `dotnet cleanarch pm gate pr --small-fix`, qui refuse
   un ticket dont le brief existe, et sa pull request dit la cause, la correction et la preuve.
2. `dotnet cleanarch verify`, puis `dotnet cleanarch coverage`. Sans Docker, l'orchestrateur lance ce qui peut l'être et
   dit ce qui n'a pas tourné.
3. Le texte de la pull request suit son gabarit. Sa section « Design and review » reprend du brief la conception
   retenue, ce qui a été écarté, chaque `écart` et chaque `reporté` de « Conception existante », avec le ticket qui le
   referme quand il y en a un, et chaque constat avec son état : c'est ce qui restera.
4. La poussée et la pull request attendent chacune un oui. L'orchestrateur ne fusionne jamais.

## La mémoire

| Durée | Où | Ce qui s'y trouve | Ce qu'elle devient |
|---|---|---|---|
| Le ticket en cours | `docs/plans/T<n>/`, que git ignore : le brief, et les rapports des agents neufs tels quels | faits, hypothèses, conception, preuves, constats, tentatives | supprimée après la fusion, avec un oui, une fois que `dotnet cleanarch pm gate pr` est passé |
| L'epic | le ticket et sa pull request, sur GitHub | les décisions du propriétaire, la conception retenue, les constats et leur état | reste, et se relit à la fin de l'epic |
| Le projet | un test ou une règle de lint ; sinon la page que le sujet concerne ; un ADR en dernier recours ; `AGENTS.md` pour ce que rien d'autre ne porte | ce qui doit valoir pour tous les tickets | reste, et un test le tient quand c'est possible |

- **Rien ne se perd à la suppression du dossier** : un constat y est corrigé, écarté avec sa preuve, ou devenu un
  ticket, et la pull request en garde la liste, avec les écarts et les reports.
- **Une réponse durable retourne dans sa page**, où [le ticket suivant la lira](#les-pages-à-lire).
- **À la fin d'un epic**, `/pm epic` relit les sections « Design and review » de ses pull requests. Une remarque vue
  deux fois devient un contrôle, sinon une ligne de [écrire du code](ecrire-du-code.md) ; une ligne que plus aucun
  constat ne cite se retire.
- **Ce qui vaut pour le projet s'écrit dans le dépôt**, pas dans la mémoire privée d'un outil : un autre outil, ou une
  autre machine, ne la lit pas.

## Reprendre un travail

Une autre session, ou un autre outil, reprend ainsi :

1. Lire `AGENTS.md`, puis le nom de la branche, qui donne le ticket.
2. Lire le brief : son journal dit l'état de chaque tranche et la prochaine commande. S'il manque, parce que le travail
   a commencé sur une autre machine, le ticket, les commits et la pull request font foi, et
   `dotnet cleanarch pm brief T<n>` en récrit le squelette.
3. Lancer `dotnet cleanarch pm gate code`, puis `dotnet cleanarch check-change` : ils disent où en sont le cadrage et le
   code.
4. Ne rien refaire de ce que le journal donne comme tenté.

## Ce qui tient chaque règle

| Règle | Tenue par |
|---|---|
| Un ticket ne commence que prêt, et dans la limite de la colonne In progress | le `start` de `/pm`, qui refuse |
| Pas de code avant un cadrage complet et approuvé, rapports d'un ticket risqué compris | `dotnet cleanarch pm gate code` ; la consigne pour le lancer |
| Un ticket part des pages déjà écrites | `dotnet cleanarch pm gate code` et `pr`, pour la section « Conception existante » et ses états ; `AgentInstructionTests`, pour que les consignes qui partent de ces pages renvoient à la liste ; la consigne, pour la lecture ; le second regard et la relecture, pour ce que le brief ne dit pas |
| Le changement est vert à chaque tranche | `dotnet cleanarch check-change` ; à la fin du tour dans Claude Code, sans qu'on le demande |
| Aucun constat perdu, aucun critère sans preuve | `dotnet cleanarch pm gate pr` ; la section « Design and review » de la pull request, que `PullRequestReviewSectionTests` garde dans le gabarit |
| Un ticket simple ou risqué a ses garanties et sa relecture avant sa pull request | `dotnet cleanarch pm gate pr`, qui demande les rapports ; la consigne, pour que l'agent qui relit soit neuf |
| Un rapport dit avec quel modèle et quel effort il a été fait | `dotnet cleanarch pm gate code` et `pr`, qui refusent un rapport demandé sans sa première ligne ; `AgentInstructionTests`, pour que chaque forme de rapport la demande et que chaque agent dise ce que son fichier déclare |
| La table des agents dit ce que les fichiers déclarent | `AgentInstructionTests` |
| La forme des commits, sans signature d'outil | `dotnet cleanarch pm gate pr` ; le réglage `attribution` dans Claude Code |
| L'architecture, les noms, les listes fermées, la complexité | le compilateur, le lint et `tests/Architecture`, par `check-change`, `verify` et la CI |
| Les garanties se lancent au plus deux fois par ticket | la consigne : aucune barrière ne la tient |
| La conception et l'écriture que nul contrôle ne voit | la section « Conception » approuvée, la relecture du codeur, les garanties, puis celle d'un agent neuf |
| Rien ne sort de la machine et rien ne s'efface sans un oui | la consigne, partout. Dans Claude Code, `.claude/settings.json` fait demander en plus, et seulement, avant : `git push` ; `gh pr create`, `gh pr edit`, `gh pr comment`, `gh pr close`, `gh pr merge`, `gh pr review`, `gh pr ready` et `gh pr reopen` ; `gh issue create`, `gh issue edit`, `gh issue comment`, `gh issue close`, `gh issue delete`, `gh issue reopen` et `gh issue transfer` ; `gh release` ; `gh repo delete` et `gh repo edit` ; `gh project create`, `gh project edit`, `gh project close`, `gh project delete`, `gh project copy`, `gh project link`, `gh project unlink`, `gh project mark-template`, `gh project field-create`, `gh project field-delete`, `gh project item-add`, `gh project item-create`, `gh project item-edit`, `gh project item-archive` et `gh project item-delete` ; `gh api`, toujours, lecture comprise, puisqu'une règle par option laisserait passer `-XPOST` ou `--method=PATCH` ; les écritures de `dotnet cleanarch pm` (`start`, `create`, `set`, `note` et `view`), mais pas leur aperçu écrit `dotnet cleanarch pm --dry-run <commande>` ; et pour effacer, `git reset --hard`, `git clean`, `git branch -D`, `git restore`, `git checkout -- <chemin>`, `git stash drop`, `git stash clear`, `docker compose down` et `dotnet ef database drop`. Il ne demande rien pour une lecture, pour un `rm`, ni pour la même écriture lancée par un autre chemin, comme un script ou `git -C` : là, seule la consigne tient. Le tableau se lit donc par `dotnet cleanarch pm` ou `gh project item-list`, jamais par `gh api`. `AskRulesTests` tient cette liste et le réglage d'accord |
| Un fichier qu'une commande écrit ne se modifie pas à la main | la consigne de `AGENTS.md` ; dans Claude Code, l'outil refuse en plus de l'éditer, mais pas de l'écrire par le shell |
| Seul le codeur écrit | dans Claude Code, aucun autre agent n'a les outils d'édition, seulement la lecture et le shell, ce que tient `AgentInstructionTests` ; ailleurs, la consigne |
| L'orchestrateur ne code pas, garde son contexte maigre et suit sa posture | la consigne : aucune barrière ne la tient |
| Qui lance un agent ne passe ni modèle ni effort à l'appel | la consigne : aucune barrière ne la tient |

Les réglages de Claude Code évitent un accident ; ils ne protègent pas. Ils ne voient qu'une forme de chaque commande,
et un agent qui écrit par un autre chemin passe à côté. Ce qui protège vraiment est ailleurs : les droits du jeton `gh`
de la machine, et les règles de GitHub sur les branches, que `CONTRIBUTING.md` décrit.

## Selon l'outil

Tout ce qui précède se lit et se lance de la même façon partout : `AGENTS.md`, les pages, les commandes et les tests.
Ce qui change tient en peu de lignes :

| | Claude Code | Un autre outil |
|---|---|---|
| Les skills | trouvés seuls dans `.claude/skills` | lus par le chemin que donne `AGENTS.md`, comme `.claude/skills/review-ticket/SKILL.md` |
| `check-change` à la fin du tour | lancé seul, par `.claude/settings.json` | à lancer à chaque tranche |
| Les agents | les fichiers de `.claude/agents/`, avec le modèle et l'effort qu'ils déclarent | une session neuve par agent, qui suit ce que dit la table ci-dessous, avec le modèle et l'effort réglés à la main |
| L'accord avant ce qui sort de la machine | demandé par l'outil, en plus de la consigne | la consigne, et le bac à sable de l'outil |

Codex et Mistral Vibe ne lisent pas `.claude/`, et aucun fichier `.codex/` ni `.vibe/` ne décrit les agents : la
session que l'on y lance pour un agent suit ce que donne la table, et la personne règle à la main le modèle et l'effort de
la ligne du même agent dans [les agents](#les-agents), ou le modèle de même rang de l'outil. Codex règle le modèle et
l'effort de la session ; Vibe règle le modèle de la session, et l'effort par modèle ou par lancement, non par agent.

| Agent | Ce que la session suit |
|---|---|
| `chercheur` | `.claude/agents/chercheur.md`, qui n'a pas de skill |
| `mesureur` | `.claude/skills/measure-facts/SKILL.md` |
| `second-regard` | `.claude/skills/second-look/SKILL.md` |
| `codeur` | `.claude/agents/codeur.md`, qui n'a pas de skill |
| `garanties` | `.claude/skills/check-guarantees/SKILL.md` |
| `reviewer` | `.claude/skills/review-ticket/SKILL.md`, appelé sans le mot `corrections` |
| `relecteur-corrections` | `.claude/skills/review-ticket/SKILL.md`, appelé avec `T<n> corrections` |

Chaque rapport garde sa première ligne `Modèle, effort : <identifiant du modèle> (déclaré : <modèle>), <effort>`, avec
le modèle qui a tourné, tel que l'agent le lit dans son contexte, puis le modèle et l'effort que son fichier déclare :
les barrières la lisent, et ne savent pas vérifier ni l'identifiant, ni l'effort.

## Vérifier

`dotnet cleanarch pm gate pr` répond « nothing stands before the pr gate » quand le brief, les rapports des agents et
les commits sont prêts, et `dotnet cleanarch check-change` finit par « green ».

## Annuler

Rien à annuler : le brief est un fichier local, et aucune étape n'écrit hors de la machine sans un oui.
