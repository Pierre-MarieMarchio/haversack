---
type: guide
title: Écrire du code
description: À quoi se reconnaît ici un code bien conçu et bien écrit, les questions que se posent le codeur puis le relecteur, et ce que les contrôles ne voient pas.
---

# Écrire du code

## Quand

À trois moments d'un ticket : avant de coder, pour écrire la conception ; avant de dire « fini », quand le codeur relit
son diff et que l'orchestrateur vérifie que chaque critère a sa preuve ; puis à la relecture par un autre.
[Travailler avec des agents](travailler-avec-des-agents.md) dit qui le fait et quand.

Cette page pose des questions ; la règle elle-même reste sur la page citée. Un code qui passe tous les contrôles peut
encore être mal conçu : les contrôles tiennent la forme, ces questions cherchent le reste.

## Concevoir

| Question | Ce qui est attendu | Où est la règle |
|---|---|---|
| Où va chaque chose ? | Le projet et le dossier de chaque fichier se déduisent de la règle, sans exception inventée | [organisation du projet](../reference/organisation-du-projet.md) |
| La feature protège-t-elle un état ? | Oui : un agrégat et un use case par opération. Non : un service sur un store. La taille n'entre pas en compte | [formes d'une feature](../architecture/formes-d-une-feature.md#la-question) |
| Qui protège chaque règle ? | Une règle sur l'état d'un objet vit dans cet objet. Une règle de format vit dans le validateur. Une règle d'accès vit dans la requête qui charge. Aucune n'est répétée dans le contrôleur ou l'écran pour « plus de sûreté » | [agrégats](../architecture/domaine-et-resultats.md#agrégats) |
| De quoi répond chaque type ? | D'une chose, qui se dit en une phrase sans « et ». Un type qui en demande deux se coupe | |
| Qu'est-ce qui existe déjà ? | Le générateur, un port, un mécanisme partagé, un composant de `ui` sont repris avant d'écrire. Un modèle voisin n'est copié que s'il répond au même besoin | [ajouter une feature](ajouter-une-feature.md), [mécanismes partagés](../architecture/mecanismes-partages.md) |
| Comment la feature parle-t-elle aux autres ? | Par un port ou par un événement, jamais par un type d'une autre feature | [appeler une autre feature](appeler-une-autre-feature.md) |
| Est-ce le plus simple qui tient les critères ? | Pas d'option, de paramètre ni de couche pour un besoin que personne n'a. Une abstraction attend deux cas réels | |
| Qu'est-ce qui coûtera à défaire ? | Un schéma, un contrat public, un événement : pour ceux-là, une autre solution a été regardée, et la raison de l'écarter est écrite. Pour le reste, non | [migrations](migrations.md), [API HTTP](../architecture/api-http.md) |

« Plus simple » ne veut pas dire « plus vite fait aujourd'hui » : une solution se choisit pour ce qu'elle coûte sur
la durée du projet, et la dernière version stable d'un outil se prend dès le départ.

`StoredFile.cs` montre un agrégat qui protège son état : un constructeur privé, une fabrique pour créer et une
pour relire, et des méthodes qui refusent un passage d'état impossible ; l'heure y arrive en paramètre.

## Écrire

| Question | Ce qui est attendu |
|---|---|
| La méthode fait-elle une seule chose ? | Elle se lit de haut en bas sans revenir en arrière : les refus d'abord, chacun avec sa sortie, puis l'action, puis la réponse. Une étape qui demande un commentaire pour être comprise devient une méthode qui porte ce nom |
| Le nom dit-il l'intention ? | Un mot du [glossaire](../reference/glossaire.md) pour le métier ; un nom qui dit pourquoi, pas comment. Ni abréviation, ni `Helper`, `Manager` ou `Utils`, ni booléen dont le sens se lit à l'appel |
| Un état invalide peut-il exister ? | Non : l'objet se construit complet ou pas du tout. Côté front, l'absence est `null` ou `undefined`, jamais `""` ni `0` |
| Les effets se voient-ils ? | L'heure, un identifiant, un fichier, le réseau arrivent par un paramètre ou un port. Une méthode qui lit ne change rien |
| Les échecs sont-ils traités ? | Un échec attendu est un `Result` qui remonte jusqu'à la réponse ; une exception est un défaut. Aucun `catch` n'avale une erreur, aucun résultat n'est ignoré |
| Le coût est-il borné ? | Pas de requête ni de sauvegarde dans une boucle, pas de liste sans limite, le jeton d'annulation transmis à chaque appel, une seule opération à la fois sur un contexte de base |
| Reste-t-il du superflu ? | Ni code mort, ni paramètre « au cas où », ni reste d'un modèle copié, ni commentaire qui redit le code. Un commentaire dit une raison, une contrainte extérieure ou une référence |
| Le test prouve-t-il un comportement ? | Son nom dit ce qui est garanti, il échoue pour une seule raison, et il ne recopie pas l'implémentation qu'il teste. [Tester](tester.md#règles-de-la-maison) donne les règles de la maison |
| Le code ressemble-t-il à son voisin ? | Même forme, mêmes mots, même ordre que le code qui fait la même chose à côté. Une différence a une raison qui se dit |

`DeleteStoredFile.cs` montre un use case écrit ainsi : il charge avec le droit d'accès, sort au premier refus, demande
l'action à l'agrégat, enregistre, répond. `StoredFileService.cs` montre une condition devenue une méthode qui porte
son nom, `CategoriesOpenToEverySignedInUser`.

Pour le front, [l'architecture du front](../architecture/front.md) et [le système de
design](../architecture/systeme-de-design.md) donnent les règles : un store par sujet, les données par un port, un
composant de `ui` sans store ni appel, chaque texte marqué pour la traduction.

## Ce que les contrôles tiennent déjà

Ce qui suit ne se vérifie pas à l'œil : `dotnet cleanarch check-change` le dit pour ce que le changement touche.

| Sujet | Contrôle |
|---|---|
| Les couches, les modules, les noms et les dossiers, les listes fermées | `tests/Architecture` |
| Un avertissement du compilateur ou d'un analyseur, plus de sept paramètres, une complexité cognitive au-dessus de 15, une tâche attendue par `.Result` | le build, où tout avertissement est une erreur |
| Une sauvegarde synchrone, une horloge lue sans `TimeProvider` | `SynchronousSaveTests`, `ClockUsageTests` |
| Les frontières des dossiers du front, une API expérimentale, un signal mal lu, un texte de template non marqué | le lint du front |
| Le rangement du front : la place d'un composant et d'un fichier, les suffixes, la taille d'un dossier, les `index.ts` | `FrontLayoutTests` |
| Les couleurs et les tailles hors des tokens | Stylelint |
| Un diagnostic réduit au silence | `SilencedDiagnosticTests`, `FrontDiagnosticTests` |

## Ce que nul contrôle ne voit

Le relecteur regarde donc ceci en premier :

- une règle métier placée au mauvais endroit, ou écrite deux fois ;
- un type qui répond de deux choses, une méthode qui en fait deux ;
- un nom qui trompe ;
- une requête ou une sauvegarde dans une boucle, une liste sans limite ;
- deux opérations lancées en même temps sur le même contexte de base ;
- une méthode `async` qui ne reçoit pas ou ne transmet pas le jeton d'annulation ;
- un texte montré à l'utilisateur écrit dans un fichier TypeScript sans `$localize` ;
- un test qui passerait encore si le comportement cassait ;
- un reste d'un modèle copié, ou une option que rien n'utilise.

## Faire vivre cette page

Une remarque de relecture qui revient deux fois devient un contrôle : une règle de lint, un test d'architecture, ou un
changement du template d'un générateur, comme le dit [changer le code généré](changer-le-code-genere.md). Sa ligne
quitte alors « ce que nul contrôle ne voit » pour le tableau du dessus. Si aucun contrôle ne peut la tenir, elle
devient une ligne de cette page. Une ligne que plus aucun constat ne cite se retire.

## Vérifier

Le relecteur peut dire, pour chaque question, où il a regardé. Une remarque de conception dit quel changement à venir
elle rendrait plus difficile ; sinon, c'est une préférence.

## Annuler

Rien à annuler.
