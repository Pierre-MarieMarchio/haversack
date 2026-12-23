---
type: guide
title: Tester
description: Quel type de test tient quel risque, où va un nouveau test, et comment les suites se lancent.
---

# Tester

Chaque risque que porte ce projet est tenu par un seul type de test, le moins coûteux qui puisse échouer pour sa
vraie cause. Un second type ne s'ajoute que s'il peut échouer pour une cause que le premier ne voit pas
([les risques que ce projet tient](#les-risques-que-ce-projet-tient)). Les outils sont xUnit v3 sur
Microsoft.Testing.Platform, Shouldly, NSubstitute, NetArchTest pour les règles d'architecture, l'API de syntaxe
de Roslyn pour les règles qui lisent du source C#, afin qu'un commentaire ou une chaîne ne compte jamais comme
du code, et Testcontainers pour PostgreSQL. Ces outils sont des lignes de
[la pile technique](../architecture/README.md#la-pile).

## Les types de test

| Type | Ce qu'il prouve ici | Jamais utilisé pour | Emplacement |
|---|---|---|---|
| Unitaire | une décision d'un seul type : un invariant, un refus avec son témoin, un choix que fait un mapper ou une politique | le câblage, une garantie du framework ou du compilateur, un argument transmis, l'isolation entre propriétaires | `tests/<Layer>/<Initials>.<Layer>[.<Module>].UnitTests/Features/<Feature>/`, qui reflète `src/` |
| Architecture | une propriété d'une population (« chaque use case… », « aucun type du domaine… ») et la composition du vrai host | le comportement d'un seul type | `tests/Architecture/H.Architecture.Tests` |
| Intégration | ce que seule la vraie pile décide : l'authentification, la propriété dans la requête, les courses, le schéma, les vrais stores | une logique qu'un test unitaire décide déjà branche par branche | `tests/Integration/` |
| Contrat | la surface dont dépend un client : les routes, les statuts, les `code` des problèmes, le document OpenAPI, chaque membre de réponse tel qu'il est transmis | les détails internes | `tests/Integration/H.Api.IntegrationTests/OpenApi/`, les tests des codes d'erreur, une lecture de la réponse transmise par feature |
| Bout en bout | la pile telle qu'elle est livrée se compose et fonctionne : le fichier Compose, les images, les migrations au démarrage, le trajet des e-mails, le stockage d'objets, le relais web | tout ce qu'un type inférieur peut prouver | `tests/EndToEnd/H.EndToEnd.Tests`, en HTTP contre la pile Compose |
| Smoke test de charge | rien ne se défait sous la concurrence | une barrière ; il ne fait jamais échouer un build | `tests/Load/smoke.js`, un script k6 contre une pile en marche |
| Smoke test du navigateur | ce qu'un navigateur bloque ou casse dans chaque application web servie : une violation de la Content-Security-Policy, une erreur de console, une exception non interceptée, un appel au relais qui échoue, un premier chargement au-dessus de son budget, une page de développement livrée par erreur | ce qu'un type inférieur peut prouver ; un parcours ou le contenu d'un écran | `src/Web/packages/browser-smoke`, Playwright dans Chromium contre la pile Compose |
| Parcours | ce que vit une personne dans un vrai navigateur : le parcours d'un ticket et son refus, au clavier, sans défaut d'accessibilité qu'une machine peut voir | une règle qu'un type inférieur prouve déjà ; un cas de plus par champ | `src/Web/packages/browser-journeys`, Playwright dans Chromium contre la pile Compose |

Les tests unitaires et d'architecture n'ont besoin de rien et durent quelques secondes. Les tests d'intégration
et de contrat ont besoin de Docker et durent quelques minutes. La suite de bout en bout a besoin de toute la
pile, construite et démarrée, et se lance à part des deux autres. Le smoke test du navigateur a besoin de la
pile et de Chromium, et se lance avec la suite de bout en bout. Les parcours aussi : `dotnet cleanarch journeys` lance
cette suite, puis eux.

## Les risques que ce projet tient

Un risque, un type : un second type de test ne tient un risque que pour une cause que le premier ne voit pas.
Une suite qui grossit par habitude, une ligne par membre d'enum, un test par garde contre null, un test de
mapping par champ, oblige chaque changement à toucher des tests qui n'échouent que si la ligne qu'ils recopient
est modifiée exprès. Pendant ce temps, les risques qu'un client rencontre, un contrat changé, une route laissée
ouverte, une doublure qui s'est écartée de son adaptateur, restent sans test ; un nombre de tests ou un objectif
de couverture récompenserait exactement cette croissance. Le tableau est relu quand un défaut atteint un
déploiement alors qu'un test d'un autre type l'aurait attrapé, ou quand la suite d'intégration devient trop
lente pour se lancer à chaque changement.

| Risque | Type | Tenu par |
|---|---|---|
| Invariants du domaine et réhydratation | unitaire | les suites du domaine, un test par invariant et par ligne refusée |
| Les décisions d'un use case | unitaire | les suites de l'application, un test par branche de son handler, chaque refus avec son témoin |
| Un message que son validateur refuse n'atteint jamais son handler | unitaire ; architecture pour « chaque message » et « chaque validateur » | `UseCasePipelineTests` ; `ContainerCompositionTests`, `ValidatorTargetTests` |
| Validation des requêtes et de la configuration | unitaire ; architecture pour « chaque section a un validateur » | les tests des validateurs, lignes aux bornes seulement ; `ConfigurationSurfaceTests` |
| Couches, dossiers, listes fermées, composition | architecture | `tests/Architecture/H.Architecture.Tests`, dont `ContainerCompositionTests` |
| Un record écrit un secret dans un journal | architecture | `SecretPrintingTests` |
| Le contrat HTTP | contrat | `OpenApiDocumentTests` face à la référence committée ; `ErrorCodeTableTests` et `ErrorCodeStatusTests` face à [la référence de l'API](../reference/api.md#error-codes) |
| Refus par défaut | intégration sur chaque endpoint mappé ; architecture pour la liste des anonymes | `DefaultDenyAuthorizationTests`, `HttpSurfaceTests` |
| Propriété des données, dans la requête ([ADR 0004](../decisions/0004-la-propriete-est-dans-la-requete.md)) | intégration, chaque route qui nomme une ligne, trouvée seule ; architecture pour la signature du chargement par propriétaire | `ForeignRecordTests`, sur ce que la classe de tests de chaque feature déclare par `IDeclaresForeignRecords` ; `OwnedAggregateLoadTests` |
| Connexion, sessions, double authentification, passkeys, verrouillage | intégration ; unitaire pour les refus de chaque use case | les dossiers d'intégration `Security/` et `Auth/`, `tests/Integration/H.Infrastructure.Auth.IntegrationTests` |
| Les routes anonymes ne révèlent rien ([inscription](../features/comptes.md#inscription-et-confirmation-de-ladresse-e-mail)) | intégration | `LoginUniformityTests`, `RegistrationFlowTests` et les tests « répond comme un absent » |
| Concurrence optimiste | intégration là où deux écritures se rencontrent ; unitaire pour la décision de précondition | les tests de concurrence de chaque feature, `ApiControllerBaseTests` |
| Idempotence | intégration pour le bail ; architecture pour l'adhésion explicite des `POST` | `IdempotencyLeaseTests`, `IdempotentActionTests` |
| Migrations et écart du modèle | unitaire, et chaque passage d'intégration migre une vraie base | `PendingModelChangesTests` |
| Tâches de fond sous un bail | intégration ; architecture pour les services hébergés | `LeaderLeaseTests`, `BackgroundWorkTests` |
| Des doublures qui disent la vérité | des tests de contrat lancés contre la doublure et chaque adaptateur | `FileContentStoreContract`, `FileContentInventoryContract` |
| Sûreté des fichiers stockés : clés, autorisations, inspection | unitaire pour la politique et la machine à états ; intégration pour les stores | les suites des fichiers ([stockage](../features/fichiers.md#stockage)) |
| La pile telle qu'elle est livrée | bout en bout, un test par parcours | `tests/EndToEnd/H.EndToEnd.Tests` |
| Ce que le navigateur bloque ou casse dans une application web | smoke test du navigateur, un test par application | `src/Web/packages/browser-smoke` |
| Des couleurs lisibles, dans les deux thèmes | unitaire, un test par paire de rôles | `src/Web/packages/tokens/test/contrast.test.ts` |
| Le parcours d'un ticket, au clavier et sans défaut d'accessibilité visible par une machine | parcours, un par critère « testé dans un navigateur » d'un ticket | `src/Web/packages/browser-journeys` |

Une feature qui apporte un risque à elle ajoute une ligne ici.

## Où vont les tests d'une nouvelle feature

- **Domaine :** un test par invariant, un par réhydratation refusée.
- **Use case :** un test par branche de décision, chaque refus avec le témoin qui montre le même appel réussir.
- **Validateurs :** un test par règle, à ses bornes.
- **Intégration :** la propriété sur chaque point d'entrée qui nomme une ligne ; la concurrence là où deux
  écritures se rencontrent ; un test qui lit chaque membre de chaque réponse que sert la feature.
- **Contrat :** les codes de la feature, en lignes de [la référence de l'API](../reference/api.md#error-codes),
  et la référence OpenAPI réécrite par `dotnet cleanarch openapi` et lue pendant la revue.
- **Bout en bout :** rien, sauf si la feature change ce que la pile fait tourner : un nouveau service, un e-mail,
  un relais.
- **Parcours :** le chemin principal du ticket et son refus, rien de plus.
- **Rien** pour la composition, le refus par défaut ou les conventions de dossiers : les tests sur toute la
  surface prennent la feature en compte.

## Ce qu'il ne faut pas tester

- Une propriété d'une population avec une ligne par membre : écrire un seul test qui trouve les membres et nomme
  chaque fautif.
- Une garantie du framework ou du compilateur : un `ThrowIfNull`, la nullabilité, le conteneur qui résout.
- Une constante, un modificateur ou une signature répétés.
- Un argument transmis à un substitut, jeton d'annulation compris : CA2016 fait échouer le build.
- La propriété face à un substitut qui renvoie tout ce que le test a préparé.
- Tout ce qui est écrit pour le chiffre de couverture.

## Doublures

Remplacer un port avec NSubstitute quand le test ne fait que préparer une réponse. Écrire une doublure à la main
quand le test dépend d'un comportement qu'un substitut devrait simuler : un logger qui enregistre, un store en
mémoire. Une doublure écrite à la main qui remplace un adaptateur passe les tests de contrat de cet adaptateur,
pour qu'elle ne puisse pas s'écarter de ce qu'elle remplace. Les bases de contrat se trouvent sous
`tests/Infrastructure/H.Infrastructure.Storage.UnitTests/Features/Files/Contracts/` et sont liées dans les
suites en mémoire et d'intégration.

## Les lancer

```bash
dotnet cleanarch test                                          # la solution
dotnet cleanarch test --no-integration                         # les projets qui n'ont pas besoin de Docker
dotnet test --project tests/Architecture/H.Architecture.Tests # les règles d'architecture seules
dotnet test --project <projet de test> --filter-class '*<Classe>' # une seule classe de test
dotnet cleanarch openapi                                       # réécrit la référence OpenAPI après un changement de contrat
dotnet cleanarch end-to-end                                    # la suite de bout en bout contre une pile à elle
```

Hors de Windows, `test`, `check`, `coverage` et `verify` laissent de côté un projet de test qui cible Windows et
le nomment avant et après le passage, comme le dit
[les tests qui ne tournent que sous Windows](build-et-ci.md#les-tests-qui-ne-tournent-que-sous-windows).

Chaque projet d'intégration démarre un conteneur PostgreSQL et un host pour toute la suite, et chaque classe rejoint
une même collection : les tests se lancent donc l'un après l'autre. `IntegrationTestBase` remet à zéro la base, la
boîte aux lettres, le journal capturé et l'horloge avant chaque test ; `TestDatabase` vide les schémas qu'il liste, et
un schéma qu'il ne liste pas laisse fuir des lignes dans le test suivant. La suite `Storage/` démarre le stockage
d'objets que la pile fait tourner, sur l'image que `ComposeImages.Of` lit dans `docker-compose.yml`.

`global.json` désigne Microsoft.Testing.Platform comme exécuteur : chaque projet de test est une application
console, et la plateforme lance les modules que liste la solution. Un projet de test absent de `Haversack.slnx`
ne se lance jamais : un nouveau projet a donc besoin de `<IsTestProject>true</IsTestProject>` et d'une entrée
dans la solution ; la CI échoue quand il en manque une.

Avec cet exécuteur, `dotnet test` prend la solution par `--solution <path>` et un projet par
`--project <path>` ;
[la référence de l'exécuteur](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-mtp) liste les
deux depuis le SDK 10.0.100, et un SDK plus récent refuse le chemin positionnel. `DotnetTestTargetTests` lit les
tâches, les workflows, les scripts et les pages, et échoue sur un `dotnet test` qui nomme sa cible d'une autre
façon.

Un passage tué brutalement laisse ses conteneurs derrière lui, car le nettoyeur de ressources est désactivé
(`ResourceReaperSwitch`). Les supprimer par label :

```bash
docker rm -f $(docker ps -aq --filter label=org.testcontainers=true)
```

## La suite de bout en bout

`dotnet cleanarch end-to-end` vérifie le manifeste Compose face à `.env.example`, construit les images et
vérifie que celle de chaque host tourne sous un autre utilisateur que root et n'expose que le port 8080, démarre
la pile sous un nom de projet à elle, et attend que chaque host qui sert du HTTP réponde à `/health` depuis
l'extérieur, puisqu'aucun host .NET ne déclare de healthcheck. La commande lance ensuite la suite, affiche les
journaux de la pile en cas d'échec, et supprime la pile avec ses volumes. `--keep-stack` la laisse tourner, et
`--wait-timeout` borne chaque attente, à 300 secondes par défaut. Elle publie les mêmes ports que la pile de
développement : à côté de celle-ci, lancer `dotnet cleanarch journeys`, qui fait tourner toute la suite sur une pile
déplacée. Un host qui ne sert pas de HTTP, comme un worker, est vu en marche une fois la pile démarrée, et rien de
plus : qu'il termine ou non une passe se voit dans ses journaux, pas dans cette vérification.

La suite lit les ports dans l'environnement, puis dans `.env.example`, comme le fait Compose : une variable
définie avant la commande déplace donc la pile et la suite ensemble. Elle trouve chaque application web par sa
ligne `WEB_<APP>_HOST_PORT`. La commande et la suite atteignent la pile sur `localhost`, ou sur l'hôte que nomme
`STACK_HOST`, pour un démon Docker placé dans un autre conteneur, dont la pile publie ses ports sur l'adresse
que nomme `STACK_PUBLISH_ADDRESS`. Elle règle l'inspection des fichiers sur un passage toutes les dix secondes,
pour qu'un dépôt devienne lisible en quelques secondes.

| Classe de test | Risque qu'elle tient |
|---|---|
| `StackTests` | la pile démarre, migre et se déclare prête ; une route non mappée est refusée avec le code de problème de l'API |
| `SessionTests` | l'e-mail d'inscription atteint Mailpit avec un code qui crée le compte ; la connexion, `/auth/me`, le rafraîchissement et la déconnexion fonctionnent sur la vraie pile, et le jeton de rafraîchissement est refusé après la déconnexion |
| `FileTransferTests` | un dépôt sur l'autorisation signée atteint le stockage d'objets, la passe d'inspection se lance, et le contenu revient par son URL signée |
| `WebAppTests` | chaque application web sert sa page et relaie `/api` vers l'API |

Le projet met `IsTestingPlatformApplication` à `false` : `dotnet test` sur la solution, et avec lui `verify` et
`coverage`, le laisse donc de côté ; il reste dans `Haversack.slnx`, donc il est construit et formaté avec le
reste. `test --no-integration` et `check` le construisent, avec chaque projet qui a besoin de Docker, et le
nomment comme construit et non lancé ; `test --no-integration` ne lance que les projets qui définissent
`IsTestProject` et n'ont pas besoin de Docker. La CI lance la commande dans le job `end-to-end`, et échoue sur
un test rouge.

## Le smoke test de charge

`tests/Load/smoke.js` fait monter dix utilisateurs virtuels de k6 contre une pile en marche, sous des seuils qui
décrivent un système cassé : moins de 1 % de requêtes en échec, 99 % de vérifications réussies, et le 95e centile sous
dix secondes. Sa préparation inscrit un compte, le vérifie avec le code de l'e-mail que garde Mailpit, lu par l'API de
Mailpit comme un utilisateur le lit, et se connecte ; chaque utilisateur lit ensuite les endpoints de santé et une
page de fichiers. Un `429` y compte comme une réponse : tous les utilisateurs envoient depuis une seule adresse,
au-delà de ce que le limiteur de débit lui accorde. Le limiteur répond avant la vérification du jeton et de la route :
la préparation lit donc d'abord une page, et arrête le passage si elle n'obtient pas un `200`.

```bash
k6 run -e BASE_URL=http://localhost:8080 -e MAILPIT_URL=http://localhost:8025 tests/Load/smoke.js
```

## Le smoke test du navigateur

Après la suite de bout en bout, `end-to-end` pilote chaque application web dans Chromium, par
`pnpm --filter "*browser-smoke" smoke` dans `src/Web`. Le paquet lit les applications que `cleanarch.json`
enregistre et le port de chacune dans `WEB_<APP>_HOST_PORT`, dans l'environnement puis dans `.env.example` : une
application ajoutée plus tard est donc pilotée sans modification. Il ouvre chaque application sur `127.0.0.1`,
ou sur l'hôte que nomme `STACK_HOST`, que Chromium traite alors comme une origine sûre, comme il traite la
boucle locale. Pour chaque application, un premier test :

- charge `/`, qui répond avec un statut de succès et affiche du texte ;
- échoue sur tout `securitypolicyviolation` que lève la page, toute erreur de console et toute exception non
  interceptée ;
- appelle `/api/v1/relay-check` depuis la page et attend la réponse de problème de l'API, `route.notFound` ou
  `auth.required`, pour que le relais et le `connect-src` de la page soient tous deux tenus.

Un second test pèse le premier chargement de `/` avec un cache vide, et échoue au-delà des requêtes ou des
kilo-octets que permet `src/Web/packages/browser-smoke/page-budget.json`. Une application dont le dépassement
est connu y nomme sa propre limite, avec la raison ; une fois revenue sous le budget commun à toutes, le test
échoue jusqu'au retrait de cette ligne, pour que l'exception ne survive pas à sa cause.

`pnpm --filter "*browser-smoke" measure` fait la même pesée cinq fois par application, sur un profil de bureau
et sur un profil lent (processeur ralenti quatre fois, 512 kbit/s), et écrit un fichier par passage dans le
dossier `measurements` du paquet, avec le commit, le navigateur et chaque passe. La commande pèse la pile qui
tourne : construire d'abord ses images depuis le commit. Ce n'est pas une barrière, et la CI ne la lance pas.

Deux tests de plus ouvrent chaque application : la page que son serveur a rendue est gardée par le navigateur, et aucune
page de développement n'est livrée. D'autres mesurent les composants de `ui` sur la page `/ui`, que Playwright sert
lui-même par le serveur de développement de l'App, car elle n'est dans aucune image.

Une page rendue sur le serveur est pilotée de la même façon, au port de son serveur Node. Le smoke test a besoin
de la pile, donc `pnpm test` le laisse de côté ; `pnpm test` lance les tests unitaires de la recherche des
applications et de leurs ports.

`pnpm install` n'installe pas Chromium. L'installer une fois par machine avec
`pnpm --filter "*browser-smoke" exec playwright install --only-shell chromium` dans `src/Web`, en ajoutant
`--with-deps` sur un Linux auquel manquent les bibliothèques système qu'il charge.

`end-to-end` échoue avec cette commande dans son message quand le navigateur manque, et n'a pas d'option pour
sauter le smoke test. La CI installe Chromium dans le job `end-to-end` et le met en cache selon la version de
Playwright que résout le lockfile.

## Les parcours dans un navigateur

Un parcours joue un critère d'acceptation comme le ferait une personne, et non une ligne de plus par champ. Il vit dans
`src/Web/packages/browser-journeys`, car le smoke test ne prouve ni parcours ni contenu d'écran.
`dotnet cleanarch journeys` démarre la pile par `end-to-end --keep-stack`, lance les parcours contre elle, puis la
supprime avec ses volumes, même après un échec, et affiche ses journaux quand un parcours échoue. La CI lance cette
commande dans le job `End-to-end`, et garde le rapport et la trace de chaque parcours qui échoue. La suite de bout en bout
et le smoke y partagent la pile des parcours, limite de connexions relevée : un test de la limite elle-même n'y a pas sa
place.

Cette pile tourne à côté de la pile de développement, sans l'arrêter ni toucher à ses données : son nom de projet lui
donne ses volumes, et `tools/journeys/SuiteStack.cs` lui donne le reste, à partir de `docker-compose.yml`, des fichiers
qu'il inclut ou étend, et de `.env.example`. Chaque port publié y est décalé de 10000 (8080 devient 18080), chaque
valeur qui nomme ce port sur la boucle locale (`localhost` ou `127.0.0.1`) le suit, comme `STORAGE_PUBLIC_ENDPOINT`, et
chaque sous-réseau fixe passe au bloc suivant de sa taille, Docker refusant deux réseaux qui se chevauchent. Une
variable définie avant la commande n'est pas déplacée : la pile de la suite la prend telle quelle, et les valeurs qui
nomment son port le suivent. Un port ajouté à un fichier Compose est déplacé sans être nommé ailleurs, s'il est écrit
`${<NOM>_PORT:-<port>}` : `SuiteStackTests` refuse un port publié écrit autrement, hors celui de SonarQube, que la suite
ne démarre pas, et une valeur de `.env.example` qui nommerait un port publié sans le suivre ; `JourneysPlanTests`
vérifie que chaque étape de la commande reçoit ces variables. Les deux piles construisent les mêmes étiquettes d'image :
après la suite, relancer la pile de développement avec `--build` pour qu'elle reprenne les images de sa branche.

- **Un compte par test**, créé par l'API. La fixture `account` de `src/Web/packages/browser-journeys/src/account.ts`
  inscrit une adresse à elle, lit le code dans mailpit et le confirme en mode cookie à travers le relais de l'App : le
  navigateur porte la session. Deux tests qui partageraient un compte se gêneraient, ce que tient
  `src/Web/packages/browser-journeys/journeys/accounts.spec.ts`.
- **La limite de 10 connexions par minute et par adresse** est relevée pour la seule pile des parcours : la pile Compose
  la lit dans `RATE_LIMITING_AUTHENTICATION_PERMIT_LIMIT`, 10 sans elle, et `dotnet cleanarch journeys` la pose. Un
  compte coûte deux appels comptés.
- **La limite de 300 requêtes par minute et par adresse**, elle, reste celle de la pile, et tous les parcours partent de
  la même adresse. Un parcours qui demanderait beaucoup de données sert la réponse dans le navigateur au lieu de les
  créer, comme `src/Web/packages/browser-journeys/journeys/document-pages.spec.ts` sa liste de documents.
- **Axe** (`@axe-core/playwright`, licence MPL-2.0, jamais livré) contrôle chaque écran visité, en thème clair puis
  sombre : un parcours appelle `expectNoAccessibilityViolations`, de
  `src/Web/packages/browser-journeys/src/accessibility.ts`, sur chaque écran. Il ne voit qu'une partie des défauts :
  l'usage au clavier est un parcours à part.
- **Attendre un état visible**, jamais une durée.

## Couverture

```bash
dotnet cleanarch coverage
```

La commande lance la suite avec la couverture et compare la couverture de lignes fusionnée au plancher de
`coverage.minimum`. Elle fusionne les rapports Cobertura de chaque module en une union sur (fichier, ligne) : un
assembly que deux modules exercent compte donc une seule fois. Les réglages atteignent la plateforme par
`--coverage-settings` ; `--settings` est accepté et ignoré.

`coverage.runsettings` laisse de côté les assemblies de test, les commandes de `tools/`, les migrations, ce
qu'un générateur de source a écrit sous `obj/`, le code que Kiota écrit pour un client .NET, les auto-propriétés
et un membre marqué
`[ExcludeFromCodeCoverage]`. Chaque source laissé de côté est nommé par son dossier sous le projet, car le
collecteur compare le chemin complet d'un source sans tenir compte de la casse : un projet extrait sous un
dossier nommé generated serait sinon écarté en entier. Il garde les types que génère le compilateur : une
méthode async, un itérateur et une lambda ont leur corps dans l'un d'eux, et les exclure fait sortir du rapport
un fichier dont tout le code est async. Une commande de `tools/` est un outil du développeur, pas le produit,
et ses tests, dans `tests/Tools`, la gardent : ils compilent la logique de `pm` dans l'assembly de test, que la
mesure laisse de côté, et lancent `check-change` par processus, sous le dossier `runfile` où `dotnet run` la
construit. Mesurée, une commande ne dirait que ce qu'en touchent ces processus.
`CoverageSettingsTests` tient ces règles.

Le plancher est une alarme : il attrape une zone livrée sans aucun test, ce qu'aucune revue de tests isolés ne
voit. Il est mesuré, jamais inventé : un passage en Debug avec Docker présent, les deux suites d'intégration
prises en compte, quelques points sous le chiffre. La CI applique le plancher à un passage en Release : le
chiffre est donc celui mesuré en local, et la barrière celle que la CI impose. Le mesurer à nouveau quand votre
propre code arrive, dans les mêmes conditions. Il n'est jamais relevé pour récompenser des tests, et une baisse
se traite en nommant le risque désormais sans test, pas par un test écrit pour le chiffre.

Le profileur de couverture ne démarre pas depuis une copie de travail dont le chemin est long, ce qu'un worktree
imbriqué ou un dossier temporaire profond provoque facilement : lancer `coverage` depuis un chemin court, et
sous WSL garder aussi `TMPDIR` court.

## Règles de la maison

Un test qui achète une garantie doit pouvoir échouer : casser le code de production, regarder le test passer au
rouge, rétablir le code, et vérifier que l'échec nommait bien ce qui était visé. Pour un défaut, le test s'écrit
avant la correction et se voit rouge sur le code tel qu'il est.

| Règle | Exemple |
|---|---|
| Une propriété d'une population est un seul test qui nomme chaque fautif | `ErrorCodeTableTests` |
| Une règle d'architecture prouve que son ensemble de candidats n'est pas vide avant d'affirmer | `RuleAssertions.RequireTypes` |
| Une population est mesurée dans l'arborescence, jamais saisie comme un nombre | les planchers de `BackgroundWorkTests` |
| Une limite est comparée une fois à un littéral ; tous les autres tests lisent la constante | les tests de longueur et de plafond de la suite du domaine |
| Un test fixe ce qu'une règle laisse exprès sans contrôle | les validateurs des routes anonymes, qui ne vérifient que la présence |
| Un test de refus porte son témoin : le même appel qui réussit, ou une lecture qui montre que rien n'a changé | les tests de propriété et de refus de la suite de l'API |
| Une réponse est lue en texte brut puis analysée ; deux documents de problème se comparent sans leur `traceId` | `ApiJson` |
| Un test atteint le stockage par un port ou par du SQL, jamais par un type de persistance | les aides de chargement des tests d'intégration |
| Une course est rendue certaine avec `Rendezvous`, jamais espérée avec `Task.WhenAll` | les tests de concurrence des suites d'intégration |
| Une garantie que produit le framework se prouve à travers le framework | les réponses polymorphes, lues telles qu'elles sont transmises |
| Une doublure garde le vrai comportement dont dépend une garantie | les constructeurs d'agrégats sous `TestDoubles` |
| Une doublure écrite à la main remplace un substitut qui cacherait ce qui est testé | les loggers qui enregistrent |
| La réhydratation est testée comme un acte à part : elle ne lève aucun événement et refuse une ligne impossible | la suite du domaine |
| Les tests d'instruments affirment avec `ShouldContain` sur une file concurrente | les tests d'observabilité |
| Un test de configuration écrit le budget qu'il affirme | les tests de la politique HTTP sortante |
| Une valeur lue hors du dépôt est ancrée au nom du type | les noms des sections de configuration |
| Un projet de présentation n'ouvre ses éléments internes qu'à ses propres tests unitaires | un `InternalsVisibleTo` chacun |
| Une partie retirée emporte ses faits, jamais un fichier de test dont les autres faits tiennent encore | le fait qui a besoin de la partie s'en va, les faits voisins restent |
| Les routes anonymes sont testées sur l'uniformité de leurs réponses, pas seulement sur le refus | `LoginUniformityTests` |
| Un changement d'identifiants de connexion se prouve en rejouant le jeton en circulation | `SecurityStampRotationTests` |

Les appels async passent `TestContext.Current.CancellationToken` ; les arguments génériques de NSubstitute
utilisent `Arg.Any<CancellationToken>()`.

## Pièges

- `Result<TValue>.Value` lève une exception sur un échec : un motif qui le lit pendant le filtrage lève donc
  aussi. Tester d'abord `IsFailure`.
- FluentValidation lance les règles suivantes d'une propriété après l'échec de `NotNull()` ; un `Must` qui
  déréférence a besoin de `.Cascade(CascadeMode.Stop)`.
- `Arg.Is<T>` prend un arbre d'expression, qui refuse le filtrage par motif (CS8122).
- L'horloge injectable ne déplace ni la validation des jetons ni le store des comptes, qui lisent l'horloge
  système. Un test qui fait vieillir une session recule l'horloge avant de se connecter, puis l'avance, pour que
  chaque jeton qu'il émet soit déjà valide à l'horloge système.
- La fenêtre du limiteur de débit suit le temps réel ; `RateLimiting:Window` permet à un host de test de
  l'élargir.
- La suite de bout en bout appelle les routes de connexion jusqu'à neuf fois, sous les dix par minute que
  `RateLimiting:AuthenticationPermitLimit` permet à une adresse : un second passage contre une pile conservée,
  dans la même minute, échoue avec `429`.
- Un dossier qui porte le nom du type qu'il contient rend la recherche de nom ambiguë (CS0118), et un dossier
  `Options/` masque `Options.Create` : utiliser `new OptionsWrapper<T>(…)`.
- Une cérémonie de passkey a besoin d'un en-tête `Origin`, que TestServer n'envoie pas ; `PasskeyTestSupport`
  l'ajoute.
- Un e-mail de compte part après la réponse : un test le lit donc avec `RequireLastEmailToAsync`, qui attend que
  la file se vide, et appelle `Fixture.SettleMailAsync()` avant d'affirmer qu'aucun e-mail n'est parti.
- Un projet de tests unitaires sans aucun test se termine avec le code 8 ; les projets du domaine et de
  l'application ne l'ignorent que tant qu'ils ne contiennent aucun dossier de test.
- Les fichiers `.cs` sont en UTF-8 avec BOM, et un fichier sans BOM fait échouer `format --check` ; les fichiers
  `.md` sont en UTF-8 sans BOM, et un fichier qui en a un, ou qui contient un CR, fait échouer
  `MarkdownEncodingTests`.
- Un `using` inutilisé et un `<see cref="…"/>` périmé font échouer le build, puisque chaque projet génère son
  fichier de documentation.
