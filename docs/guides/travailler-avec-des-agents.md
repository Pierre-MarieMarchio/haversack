---
type: guide
title: Travailler avec des agents
description: Comment un ticket va de l'idée à la fusion quand un agent de code y travaille, qui fait quoi et à quelle condition, et où reste la trace de ce qui a été trouvé.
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
| Auteur | un agent, dans la session principale | cadre, conçoit, code, contrôle, se relit, tient le brief à jour | fusionner, pousser ou publier sans un oui |
| Second regard | un agent neuf, qui n'écrit pas | lit le ticket et ses pages, et dit ce qui manque avant de coder | lire le brief de l'auteur avant d'avoir répondu |
| Relecteur | un agent neuf, qui n'écrit pas | juge le changement fini contre le ticket et contre [écrire du code](ecrire-du-code.md) | corriger, ou relire une deuxième fois en entier |
| Chercheur | un agent neuf, qui n'écrit pas | répond à une question de l'auteur sur le dépôt ou sur un outil | écrire dans le dépôt |

Les trois agents neufs gardent le shell, pour lire et lancer les tests : qu'ils n'écrivent pas tient à la consigne. Dans
Claude Code, l'agent `reviewer` n'a en plus pas les outils d'édition.

- **Un seul agent écrit** dans un ticket. Deux agents qui écrivent en même temps sur des règles voisines se
  contredisent, et personne ne le voit avant la fusion.
- **Un agent neuf reçoit des faits et une question**, jamais la conclusion de celui qui le lance : un agent à qui l'on
  donne une hypothèse la confirme. Le relecteur reçoit le numéro du ticket, et rien d'autre.
- **Un rapport se garde tel quel.** Ce que rend un agent neuf est copié sans résumé dans le dossier du ticket ; un
  résumé de résumé perd ce qui gênait.

## Choisir le parcours

L'auteur propose le parcours, avec sa raison, et le propriétaire le confirme ; hors petit correctif, le brief le
note et son approbation vaut confirmation.

| Parcours | Quand | Ce qu'il demande |
|---|---|---|
| Petit correctif | un défaut dont la cause est connue et dont la correction ne demande aucun choix | un ticket, un test vu rouge sur l'ancien code, la relecture de l'auteur ; pas de brief : la pull request dit la cause, la correction et la preuve |
| Ticket simple | un travail qui suit un modèle déjà présent dans le dépôt | un brief court, l'accord du propriétaire, puis la relecture par un agent neuf |
| Ticket risqué | l'un des sujets ci-dessous, quelle que soit la taille | un brief complet, le générateur lancé pour de vrai dans une copie jetable, le second regard sur le cadrage, puis la relecture par un agent neuf |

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
| 1. Cadrer le produit | auteur, propriétaire | `/pm refine T<n>` | le propriétaire a confirmé le but, et le ticket tient [prêt à coder](concevoir-une-feature.md#prêt-à-coder) |
| 2. Démarrer | propriétaire | `/pm start T<n>` | la branche existe, et le squelette du brief aussi, par `dotnet cleanarch pm brief T<n>` |
| 3. Cadrer la technique et concevoir | auteur, second regard si le ticket est risqué | le brief | `dotnet cleanarch pm gate code` ne trouve plus rien : aucune hypothèse n'est `ouverte`, la conception est écrite, et le propriétaire a approuvé |
| 4. Construire | auteur | les générateurs, puis une tranche à la fois | chaque tranche laisse `dotnet cleanarch check-change` vert et sa ligne à jour dans le brief |
| 5. Se relire | auteur | le diff entier, contre les critères et contre [écrire du code](ecrire-du-code.md) | l'auteur a simplifié ce qui pouvait l'être, ou écrit « rien à simplifier » |
| 6. Faire relire | relecteur | le skill `review-ticket`, avec le numéro du ticket | chaque constat a un état dans le brief |
| 7. Livrer | auteur, propriétaire | `dotnet cleanarch pm gate pr`, `dotnet cleanarch verify`, `dotnet cleanarch coverage` | la pull request est ouverte, après un oui pour la poussée et un pour la pull request |
| 8. Fusionner | propriétaire | GitHub | le dossier du ticket est supprimé, après un oui |

Aucune ligne de production ne s'écrit avant la fin de l'étape 3. Un petit correctif passe de l'étape 2 à l'étape 4,
et saute l'étape 6.

## Cadrer

Le cadrage sert à ce qu'aucune hypothèse ne passe en silence et qu'aucune question ne reste en l'air quand le code
commence.

**Le produit d'abord.** L'auteur redit le but, ce que le ticket livre, ce qu'il ne livre pas et ce qui prouvera qu'il
est fini, et le propriétaire confirme : un ticket compris de travers coûte plus que tout le reste. Il lit ensuite le
ticket contre les pages qu'il cite, et y cherche ce qui empêcherait de coder : deux textes qui se contredisent, un cas
que personne n'a écrit, un texte d'écran qui manque. Ne rien trouver est une réponse valable. Ce qu'il trouve part en
une seule fois, chaque question avec ses options, ce que chacune entraîne et celle qu'il recommande. Les réponses
s'écrivent dans le ticket, et une page fausse se corrige dans le premier commit de la branche.

**La technique ensuite**, dans le brief, `docs/plans/T<n>/brief.md`, que git ignore. Ce dossier est celui de l'arbre de
travail principal, même quand le ticket avance dans un worktree : `dotnet cleanarch pm brief` et `gate` le retrouvent
de là, et les rapports s'y écrivent aussi.

| Section du brief | Ce qu'elle contient |
|---|---|
| But, dedans, dehors | ce que le propriétaire a confirmé |
| Faits vérifiés | ce qui surprend ou ce dont la conception dépend, chacun avec sa source : un fichier et sa ligne, une commande et sa sortie |
| Hypothèses et questions | tout ce qui n'est pas un fait, avec ce qui change si c'est faux, et un état |
| Conception | ce que dit [concevoir avant de coder](#concevoir-avant-de-coder) |
| Critères et preuves | chaque critère du ticket, la tranche qui le livre et le test ou la commande qui le prouvera |
| Constats | chaque remarque d'une relecture, et ce qu'elle est devenue |
| Journal | l'état de chaque tranche, ce qui a été tenté sans succès, et la prochaine commande |

- **Un fait se vérifie dans le dépôt**, au commit noté en tête du brief, pas de mémoire. Pour une feature, le
  générateur se lance avec `--dry-run` ; pour un ticket risqué, il se lance pour de vrai dans une copie jetable,
  faite par `git worktree add --detach <dossier temporaire>`, et ce que la copie révèle entre dans les faits.
- **Une hypothèse compte dès que sa fausseté changerait** le modèle, un contrat, un texte montré à quelqu'un ou ce
  que le ticket livre. Elle est alors `confirmée` par une source, ou `décidée` par le propriétaire, avec la date ;
  tant qu'elle est `ouverte`, le code ne commence pas. Un point « à trancher » du ticket en est une.
- **Le reste est un choix de l'auteur**, qu'il note dans la conception pour que le propriétaire le voie. « Aucune
  hypothèse » est une réponse valable, et un tableau vide aussi.
- **Le second regard**, pour un ticket risqué, reçoit le numéro du ticket et cette question : que faut-il savoir ou
  décider avant de coder, et qu'est-ce que le ticket suppose sans le dire ? Il répond sans avoir lu le brief. Sa
  réponse est gardée telle quelle dans le dossier du ticket, et chaque point que le brief n'avait pas y entre.
- **Le propriétaire approuve** le brief entier. L'auteur écrit alors la date après « Cadrage approuvé le », au
  format `2026-12-18`, et `dotnet cleanarch pm gate code` passe : le code peut commencer.

## Concevoir avant de coder

La section « Conception » du brief répond, avant la première ligne, aux questions de [écrire du
code](ecrire-du-code.md#concevoir) :

- où va chaque chose, et la forme de la feature, simple ou riche, avec la raison ;
- chaque type nouveau et ce dont il répond, en une phrase ;
- pour chaque règle du ticket, l'objet qui la protège et le test qui le prouvera ;
- ce qui est repris de l'existant, et ce qui ne doit pas être copié ;
- ce que la feature demande aux autres : ports, événements ;
- pour un choix cher à défaire, l'autre solution regardée et pourquoi elle est écartée.

Pour un ticket simple, « comme `<Feature>`, sauf… » suffit, avec les différences. Si le code montre que la conception
ne tient pas, l'auteur s'arrête, corrige le brief et le montre de nouveau : une conception approuvée ne se change pas
en silence.

## Construire

- **Le générateur d'abord**, comme le dit [ajouter une feature](ajouter-une-feature.md) : ce qu'il écrit a déjà la
  bonne forme.
- **Une tranche à la fois**, chacune avec son test vu rouge une fois, puis `dotnet cleanarch check-change`, qui lance
  les contrôles de ce que le changement touche, et eux seuls. Elle ne lance aucun test qui demande Docker et le dit
  quand le changement les atteint : un test d'intégration cassé ne se voit qu'à `verify`. Dans Claude Code, elle se
  lance seule à la fin du tour quand l'auteur ne l'a pas fait, sur le dépôt où la session travaille, worktree
  compris, et rend à l'agent un rouge qu'il n'a pas encore dit.
- **Le brief suit** : l'état du critère, et dans le journal ce qui a raté et pourquoi, pour que personne ne
  retente la même chose.
- **La documentation bouge avec le code**, dans la même tranche.
- **Une tranche verte peut se committer** sur la branche du ticket : un commit ne sort pas de la machine, et la
  fusion n'en gardera qu'un.

L'auteur s'arrête et demande dans ces cas, et dans ceux que `AGENTS.md` range sous « Ask first » :

| Ce qui arrive | Ce que fait l'auteur |
|---|---|
| `check-change` reste rouge après trois états différents des fichiers | il n'essaie pas une quatrième correction : il dit ce qui échoue, ce qu'il a tenté et la cause qu'il croit |
| Une hypothèse nouvelle apparaît, qui changerait le modèle, un contrat, un texte ou le périmètre | il l'écrit dans le brief, `ouverte`, et pose la question |
| Le travail déborde de ce que le brief prévoyait | il dit ce qui déborde, et propose de couper le ticket |
| Il trouve un défaut qui n'est pas celui du ticket | il propose un ticket ; il ne le corrige ici que si un critère en dépend |

## Relire

**L'auteur d'abord.** Il relit le diff entier, `git diff origin/develop...HEAD`, comme s'il venait d'un autre : chaque
critère a-t-il sa preuve, et le code répond-il aux questions de [écrire du code](ecrire-du-code.md) ? Il retire ce qui
ne sert pas. « Rien à simplifier » est une réponse valable.

**Un agent neuf ensuite**, pour un ticket simple ou risqué, avec le skill `review-ticket`. Le changement est d'abord
committé : le relecteur lit un commit, s'arrête si l'arbre de travail contient autre chose, et nomme son rapport
`relecture-<sha court>.md` d'après ce commit.

- il ne lit le dossier du ticket, brief compris, qu'une fois ses propres constats écrits, et ne lance
  `dotnet cleanarch pm gate pr` qu'après ; il lance `dotnet cleanarch check-change` pour laisser de côté ce qu'elle dit déjà ;
- `check-change` et tout essai se font dans un clone jetable du commit, qui reprend l'`origin/develop` du dépôt relu et
  n'écrit rien dans ce dépôt, jamais dans l'arbre de travail ;
- une preuve qui est un réglage ou un texte se cite par son fichier et sa ligne, et ce que seule une session prouve est
  dit « non prouvé par le dépôt » ;
- quand le ticket ne cite aucune page, il lit celles que `AGENTS.md` donne pour ce que le diff change ;
- il ne reçoit que le numéro du ticket, lit le diff avant toute explication, et peut lancer les tests, pas écrire ;
- il répond à deux questions séparées : le changement fait-il ce que le ticket demande, et est-il bien conçu et bien
  écrit ;
- une remarque de conception dit quel changement à venir elle rendrait plus difficile, et propose plus simple ; sans
  cela, c'est une préférence, et elle est dite comme telle ;
- « rien trouvé » est une réponse valable ;
- il passe une fois. Après les corrections, appelé avec `T<n> corrections`, il part de son rapport et des états du
  brief, vérifie ces corrections, et rien d'autre ; ses constats continuent la numérotation du rapport qu'il vérifie,
  `7.` après `6.`, pour que chaque ligne `R<n>` du brief reste un seul constat.

Son rapport est gardé tel quel dans le dossier du ticket ; l'agent `reviewer`, qui n'a pas d'outil pour écrire, le rend
comme sa réponse, et la session qui l'a lancé l'enregistre sous ce nom. Le rapport numérote ses constats `1.`, `2.`… en
début de ligne, sous `## 3. Constats`. Chaque constat prend une ligne `R<n>` dans le brief, qui nomme le rapport dans
« Venu de », et finit dans l'un de ces états : `corrigé`, `écarté` avec sa preuve, ou `ticket` avec son numéro.
`dotnet cleanarch pm gate pr` refuse tant qu'un constat du dernier rapport n'a pas sa ligne, qu'une ligne est
`ouvert`, que deux lignes portent le même numéro, ou qu'un rapport de corrections renumérote depuis `1.`. Il refuse aussi un ticket simple ou risqué sans rapport `relecture-<sha court>.md` nommé d'après un commit de
la branche, et dit combien de commits ont suivi celui que la relecture a lu. Il ne sait pas qui a écrit le rapport :
que la session soit neuve reste une consigne.

## Livrer

1. `dotnet cleanarch pm gate pr` ne trouve plus rien : chaque critère est `prouvé`, ou `reporté` vers un ticket avec
   l'accord du propriétaire ; chaque constat a son état ; un ticket simple ou risqué a le rapport de sa relecture, nommé
   d'après un commit de la branche ; chaque message de commit suit la forme de `CONTRIBUTING.md`. Un petit correctif n'a
   pas de brief : il se dit `dotnet cleanarch pm gate pr --small-fix`, et sa pull request dit la cause, la correction et
   la preuve.
2. `dotnet cleanarch verify`, puis `dotnet cleanarch coverage`. Sans Docker, l'auteur lance ce qui peut l'être et dit
   ce qui n'a pas tourné.
3. Le texte de la pull request suit son gabarit. Sa section « Design and review » reprend du brief la conception
   retenue, ce qui a été écarté, et chaque constat avec son état : c'est ce qui restera.
4. La poussée et la pull request attendent chacune un oui. L'agent ne fusionne jamais.

## La mémoire

| Durée | Où | Ce qui s'y trouve | Ce qu'elle devient |
|---|---|---|---|
| Le ticket en cours | `docs/plans/T<n>/`, que git ignore : le brief, et les rapports des agents neufs tels quels | faits, hypothèses, conception, preuves, constats, tentatives | supprimée après la fusion, avec un oui, une fois que `dotnet cleanarch pm gate pr` est passé |
| L'epic | le ticket et sa pull request, sur GitHub | les décisions du propriétaire, la conception retenue, les constats et leur état | reste, et se relit à la fin de l'epic |
| Le projet | un test ou une règle de lint ; sinon la page que le sujet concerne ; un ADR en dernier recours ; `AGENTS.md` pour ce que rien d'autre ne porte | ce qui doit valoir pour tous les tickets | reste, et un test le tient quand c'est possible |

- **Rien ne se perd à la suppression du dossier** : un constat y est corrigé, écarté avec sa preuve, ou devenu un
  ticket, et la pull request en garde la liste.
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
| Pas de code avant un cadrage complet et approuvé | `dotnet cleanarch pm gate code` ; la consigne pour le lancer |
| Le changement est vert à chaque tranche | `dotnet cleanarch check-change` ; à la fin du tour dans Claude Code, sans qu'on le demande |
| Aucun constat perdu, aucun critère sans preuve | `dotnet cleanarch pm gate pr` ; la section « Design and review » de la pull request, que `PullRequestReviewSectionTests` garde dans le gabarit |
| Un ticket simple ou risqué est relu avant sa pull request | `dotnet cleanarch pm gate pr`, qui demande le rapport ; la consigne, pour que la session qui relit soit neuve |
| La forme des commits, sans signature d'outil | `dotnet cleanarch pm gate pr` ; le réglage `attribution` dans Claude Code |
| L'architecture, les noms, les listes fermées, la complexité | le compilateur, le lint et `tests/Architecture`, par `check-change`, `verify` et la CI |
| La conception et l'écriture que nul contrôle ne voit | la section « Conception » approuvée, la relecture de l'auteur, puis celle d'un agent neuf |
| Rien ne sort de la machine et rien ne s'efface sans un oui | la consigne, partout. Dans Claude Code, `.claude/settings.json` fait demander en plus, et seulement, avant : `git push` ; `gh pr create`, `gh pr edit`, `gh pr comment`, `gh pr close`, `gh pr merge`, `gh pr review`, `gh pr ready` et `gh pr reopen` ; `gh issue create`, `gh issue edit`, `gh issue comment`, `gh issue close`, `gh issue delete`, `gh issue reopen` et `gh issue transfer` ; `gh release` ; `gh repo delete` et `gh repo edit` ; `gh project create`, `gh project edit`, `gh project close`, `gh project delete`, `gh project copy`, `gh project link`, `gh project unlink`, `gh project mark-template`, `gh project field-create`, `gh project field-delete`, `gh project item-add`, `gh project item-create`, `gh project item-edit`, `gh project item-archive` et `gh project item-delete` ; `gh api`, toujours, lecture comprise, puisqu'une règle par option laisserait passer `-XPOST` ou `--method=PATCH` ; les écritures de `dotnet cleanarch pm` (`start`, `create`, `set`, `note` et `view`), mais pas leur aperçu écrit `dotnet cleanarch pm --dry-run <commande>` ; et pour effacer, `git reset --hard`, `git clean`, `git branch -D`, `git restore`, `git checkout -- <chemin>`, `git stash drop`, `git stash clear`, `docker compose down` et `dotnet ef database drop`. Il ne demande rien pour une lecture, pour un `rm`, ni pour la même écriture lancée par un autre chemin, comme un script ou `git -C` : là, seule la consigne tient. Le tableau se lit donc par `dotnet cleanarch pm` ou `gh project item-list`, jamais par `gh api`. `AskRulesTests` tient cette liste et le réglage d'accord |
| Un fichier qu'une commande écrit ne se modifie pas à la main | la consigne de `AGENTS.md` ; dans Claude Code, l'outil refuse en plus de l'éditer, mais pas de l'écrire par le shell |
| Le relecteur ne corrige rien | dans Claude Code, l'agent `reviewer` n'a pas les outils d'édition, seulement la lecture et le shell ; ailleurs, la consigne |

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
| Le relecteur | l'agent `reviewer`, ou une session neuve | une session neuve, qui suit le skill `review-ticket` |
| L'accord avant ce qui sort de la machine | demandé par l'outil, en plus de la consigne | la consigne, et le bac à sable de l'outil |

## Vérifier

`dotnet cleanarch pm gate pr` répond « nothing stands before the pr gate » quand le brief, la relecture et les commits
sont prêts, et `dotnet cleanarch check-change` finit par « green ».

## Annuler

Rien à annuler : le brief est un fichier local, et aucune étape n'écrit hors de la machine sans un oui.
