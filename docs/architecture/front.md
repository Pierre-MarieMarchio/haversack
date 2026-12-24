---
type: concept
title: Architecture du front
description: Comment le code de l'App est rangé, où vit son état, d'où viennent ses données, et comment elle tient ses adresses, ses formulaires, sa session et ses textes.
---

# Architecture du front

**Six parties de cette page sont codées** : le rangement des dossiers et ses contrôles, avec l'entrée `/resource`
interdite, le marquage des textes, la session, son premier store (`SessionStore`), les écrans pour se connecter et se
déconnecter (l'accueil, la connexion, le tableau de bord et le profil), et trois features. `spaces` a son port, son
adaptateur en ligne, ses quatre stores, `NewSpaceStore`, `OpenSpaceStore`, `SpaceListStore` et `SpaceLimitStore`, la
liste des espaces et le compteur de la limite, que le tableau de bord montre, la création d'un espace, qu'il ouvre, et
la vue d'un espace. `library` montre dans cette vue les dossiers, avec leur nombre de documents, et la liste par pages
de ceux du dossier ouvert, y crée un document, et en écrit un sur son propre écran : son port, son adaptateur en ligne,
ses stores `FoldersStore`, `DocumentsStore`, `NewDocumentStore`, `OpenDocumentStore` et `DocumentWritingStore`, et les
règles qui cachent « Non classés », choisissent les pages et passent d'une page d'écriture à ses blocs. Elle a aussi
`DocumentEditor`, avec sa barre `FormattingBar`, seuls à importer Tiptap, et `DocumentReader`, qui montre des blocs sans
lui. L'écran d'un document ne charge l'éditeur, par `@defer`, qu'à l'ouverture d'un document. La vue d'un espace fournit
`FoldersStore`, `DocumentsStore` et `NewDocumentStore`, que lit l'écran du dossier, son écran enfant, et porte la
fenêtre « Nouveau document » : `NewDocumentStore` l'ouvre, avec le titre qu'on lui donne. `search` cherche un document
par son titre : son port, son adaptateur en ligne, `SearchStore` et `TitleSearch`, qui porte la barre, la zone de
résultats et, à côté, le contenu de l'écran. Elle ne connaît pas `library` : la vue d'un espace et celle d'un document
les assemblent. La seconde fournit elle aussi `FoldersStore` et `NewDocumentStore`, et ne lit les dossiers qu'à la
première recherche. La date d'un résultat vient de `core`. Le reste de la page fixe les règles que le code de l'App
devra suivre. Comment l'App tourne à côté de l'API et l'appelle est dans [Front web](../features/front-web.md) ; ses
couleurs, ses composants et ses tailles sont dans [le système de design](systeme-de-design.md).

Une règle vaut partout : prendre la dernière version stable d'Angular et de ses paquets, jamais une API marquée
expérimentale.

## Les dossiers

Sous `<app>/src/app`, le code se range par zone, puis par sujet, puis par rôle, dans `<zone>/<sujet>/<rôle>/`. `App` et
`Landing` suivent les mêmes règles.

| Zone | Ce qui y va | Ce qui n'y va pas | Dossiers de rôle permis | Peut importer |
|---|---|---|---|---|
| `pages` | un dossier par écran ouvert par une adresse : l'écran lit les stores et assemble | un composant qui parle d'un sujet du jeu | `components`, pour ce qui ne sert qu'à cet écran ; l'écran reste à plat | `features`, `shared`, `core` |
| `features` | un dossier par sujet : compte, espaces, bibliothèque, recherche | une brique générique | `components`, `directives`, `stores`, `ports`, `rules`, `models`, `online`, `local` | `shared`, `core` |
| `shared` | des briques génériques, presque des paquets, que les features réutilisent, et qui restent dans l'App parce qu'elles utilisent `core` ; les textes communs de l'App, comme `shared/texts` | un mot du jeu, ou un composant qui ne connaît ni Haversack ni l'App | `components`, `directives`, `services`, `stores`, `ports`, `rules`, `models` ; une petite brique tient à plat | `core`, une autre brique de `shared` |
| `core` | la surcouche du projet sur Angular : session, navigateur, erreurs ; une fonction générique, comme un formatage de date | un mot du jeu, un affichage | `stores`, `ports`, `guards`, `services`, `rules`, `models`, `online`, `local` | `core` seulement |
| le paquet `ui` | un composant générique qui ne connaît ni Haversack ni l'App | un store, un appel à l'API | aucun : un dossier par composant | rien d'une app |

- `src/Web/apps/App/src/dev`, à côté de `app`, contient ce qui ne sert qu'au développement et n'est
  [jamais livré](systeme-de-design.md#voir-les-composants).
- Une feature n'importe jamais une autre feature. Ce qu'elles partagent descend dans `shared` ou `core`, ou s'assemble
  dans une page. Un dossier `features/common` attend un premier cas réel.

Le lint tient ces frontières : une règle du projet suit chaque import relatif jusqu'à son dossier. Sans elles, une app
qui grossit finit par ne plus pouvoir changer un sujet seul.

### Choisir la zone

| Le code | Va dans |
|---|---|
| Une adresse l'ouvre | `pages` |
| Il parle du jeu | `features` |
| Il est générique et utilise `core`, ou c'est un texte commun de l'App, comme `shared/texts` | `shared` |
| C'est un composant générique qui ne connaît ni Haversack ni l'App | `ui` |
| Il n'affiche rien et complète Angular, ou c'est une fonction générique, comme un formatage de date | `core` |

Un composant qui parle d'un sujet du jeu va dans sa feature dès sa création, même utilisé une seule fois. Celui qui ne
sert qu'à disposer un écran reste dans la page.

### Ranger les fichiers

- Un composant a son dossier, à son nom, avec son `.ts`, son `.html`, son `.css` et son `.spec.ts` ; un petit template
  peut rester dans le `.ts`. Un fichier ne déclare qu'un composant.
- Deux composants sont voisins, jamais imbriqués. Deux exceptions : `app.ts`, la racine, et les composants d'un écran,
  sous `pages/<écran>/components/<nom>/`.
- Parmi les dossiers de rôle, seul `components` reçoit des composants : `core`, qui ne l'a pas, n'en a aucun.
- Une brique de `shared` qui prend des dossiers de rôle range son composant principal dans `components` : à plat, il
  aurait les autres sous lui.
- Un dossier de rôle se crée avec son premier fichier, pas d'avance. Ses sous-dossiers sont libres, sauf dans `pages`,
  où chaque composant est directement sous `components`.
- Dans `core` et `features`, aucun fichier n'est à plat dans le dossier d'un sujet.
- À la racine de `<app>/src/app`, seuls restent les fichiers dont le nom commence par `app.`, et `development.routes.ts`.
- Dans cinq dossiers, le nom dit le rôle : `.store` sous `stores`, `.port` sous `ports`, `.guard` sous `guards`,
  `.rules` sous `rules` et `.model` sous `models`, comme `session.store.ts`. Une directive n'a pas de suffixe, comme
  l'écrit `ng generate`, et une petite brique de `shared` nomme ses fichiers librement.
- Un dossier porte huit fichiers `.ts` au plus, specs non comprises ; au-delà, un sous-dossier par sujet.
- Aucun `index.ts` dans une app : un import nomme le fichier qu'il prend.

### Les outils de test

Une spec reste à côté du code qu'elle teste. Ce que plusieurs specs partagent va dans `<app>/src/testing/`, qui se crée
avec le premier outil, et que seuls une spec et ce dossier importent. Un outil qui emploie `vi` l'importe depuis
`vitest` : le build de l'app compile ce dossier sans les globales des specs, et échoue sans cet import.

## L'état

L'état vit dans des stores [NgRx SignalStore](../decisions/1008-l-etat-du-front-dans-signalstore.md).

| Sujet | Règle |
|---|---|
| Découpage | Un store par sujet, jamais un store unique |
| Accès | Les pages et les composants de feature lisent les stores. Un composant de `ui` n'en connaît aucun |
| Écriture | Seul le store change son état : SignalStore le protège par défaut, et cette protection ne se désactive pas |
| Listes | `withEntities` pour toute liste d'objets qui ont un identifiant |
| Durée de vie | Un store global pour la session et un pour l'espace ouvert. Tout autre store vit avec son écran, ou avec le composant qui le fournit |
| Déconnexion | Chaque store global se vide. Un test le prouve pour chacun |
| État d'un composant | Un menu ouvert ou un champ en cours reste un `signal` du composant |
| Événements | Des méthodes sur le store. L'entrée `/events` du paquet ne sert pas au départ : deux styles se gêneraient |
| Lecture en attente | L'entrée `/resource` du paquet est interdite par le lint tant qu'elle est expérimentale |

## Les données

Un store ne parle jamais à l'API ni au navigateur : il passe par un **port**, que deux adaptateurs remplissent.

| Adaptateur | Pour | Parle à |
|---|---|---|
| En ligne | un espace du compte | l'API, par `@haversack/api-client` |
| Local | un espace sans compte | le stockage du navigateur ([mode local](../features/mode-local/domaine.md#stockage-du-navigateur)) |

Les écrans et les stores sont donc les mêmes dans les deux modes ([ADR
1000](../decisions/1000-sans-compte-l-app-marche-sans-serveur.md)). Chaque feature définit son port, comme `SpacesPort`,
et ses issues ne portent aucun statut HTTP. L'adaptateur local arrive avec le mode local.

Un adaptateur en ligne reçoit le client connecté d'`OnlineSession`, qu'`app.config.ts` fournit une seule fois : un second
client aurait sa propre session et ferait tourner le jeton deux fois. `app.config.spec.ts` le tient.

Toute création envoie un en-tête [`Idempotency-Key`](api-http.md#idempotency-key), et toute écriture sur une ressource
versionnée envoie l'`If-Match` de la version lue. Le store qui crée garde la clé dès le premier envoi, tant que la saisie
ne change pas. Sur `409` `idempotency.inProgress`, la première demande tourne encore : l'adaptateur redemande avec la même
clé, une fois par seconde et trois fois au plus, puis rend un échec. Cette reprise est commune aux adaptateurs :
`src/Web/apps/App/src/app/core/idempotency/online/retry-while-in-progress.ts`.

Un adaptateur en ligne lit la version par `entityTag`, de `@haversack/api-client`, qui rend l'`ETag` sous [sa forme
forte](api-http.md#etag-et-if-match), et la donne au store avec la ressource. La version d'une ressource ouverte vit à
côté d'elle, dans le seul store qui l'a ouverte, comme `OpenDocumentStore` : ce qui écrit la ressource l'y lit, et l'y
remplace par la version que l'écriture rend.

L'envoi suivant attend la réponse du précédent : un appel resté muet bloquerait donc l'enregistrement. L'adaptateur en
ligne abandonne au bout de 3 minutes l'enregistrement d'un document, et la relecture qui suit un conflit, avant les cinq
minutes que [le serveur se donne](pipeline-des-requetes.md#taille-du-corps-et-délais). Un document de 1 Mio passe en ce
temps dès environ 50 kbit/s. La limite vaut pour l'appel entier : le renouvellement du jeton qui précède un renvoi
n'écoute aucun signal. Il rend alors la même issue que sans réponse, et le signal coupe ce qui partirait ensuite.
L'attente d'un [départ](#quitter-une-saisie) a sa propre limite, plus courte, qui ne coupe rien. Le store passe aussi à
ces deux appels son propre signal, qu'il ne lève que pour une saisie abandonnée.

## Les adresses

`App` et `Landing` ont chacune leur origine. Un navigateur ne partage pas son stockage entre deux origines : la
page publique ne peut donc pas savoir si un travail local existe. Elle porte un seul bouton vers l'App, et c'est
[l'accueil](../features/mode-local/ecrans.md#accueil), premier écran de l'App, qui propose la suite. L'origine de l'App doit être
définitive avant son ouverture : en changer ferait perdre l'accès aux données locales.

| Adresse | Écran |
|---|---|
| `/` | l'accueil à une personne non connectée, le tableau de bord à une personne connectée |
| `/sign-in` | la connexion |
| `/profile` | le profil, réservé à une personne connectée : sinon la connexion s'ouvre |
| `/spaces/new` | la création d'un espace, réservée à une personne connectée : sinon la connexion s'ouvre |
| `/spaces/<spaceId>` | la vue d'un espace, réservée à une personne connectée : sinon la connexion s'ouvre |
| `/spaces/<spaceId>/folders/<folderId>` | un dossier ouvert dans la vue de son espace |
| `/spaces/<spaceId>/documents/<documentId>` | un document, qui s'y écrit, réservé à une personne connectée : sinon la connexion s'ouvre |

- Les adresses sont en anglais, comme le code : `/spaces/<spaceId>/documents/<documentId>`.
- Un espace local et un espace en ligne ont la même forme d'adresse. Le store choisit la source.
- L'écran, le dossier et l'onglet ouverts sont dans l'adresse, pour que recharger et « Retour » rendent le même écran.
  La page d'une liste aussi, `?page=2`, absente pour la première.
- D'une adresse à une autre du même écran, Angular garde les composants : ils suivent l'adresse et ne la lisent jamais
  une seule fois.
- Aucun titre ni texte cherché n'y figure : une adresse se partage, et finit dans un historique et dans les journaux d'un
  serveur. Les données d'un MJ contiennent des secrets pour ses joueurs.
- Ce qu'un écran dit à un autre sans le mettre dans l'adresse passe par l'état de navigation : la page d'une liste à
  retrouver, ou le focus à placer sur « Dossiers ». Une demande, comme ce focus, ne vaut qu'une fois : « Précédent »,
  « Suivant » et un rechargement rendent l'état d'une entrée, et l'écran l'ignore alors.
- Un jeton ne voyage que dans le fragment, après `#`, que le navigateur n'envoie pas au serveur. La page le lit, puis
  le retire ([les liens des e-mails](../features/comptes.md#les-pages-quouvrent-les-liens-des-e-mails)).

## Les formulaires

Les formulaires utilisent Signal Forms, de `@angular/forms/signals`, public depuis Angular 22 : son modèle est un
signal, comme celui des stores. Reactive Forms est plus éprouvé, mais ajouterait un second modèle de réactivité et une
migration probable.

- Une erreur s'affiche sous son champ, quand on le quitte ou quand on envoie. Elle est annoncée sans déplacer le focus.
- Le bouton d'envoi reste actif. Un envoi refusé par un contrôle place le focus sur le premier champ en erreur.
- Un refus du serveur se traduit depuis son `code` et ses `errors`, jamais depuis `detail`
  ([erreurs et codes](api-http.md#erreurs-et-codes)).
- Un refus ne vide pas la saisie, sauf les mots de passe.
- Une borne de longueur s'écrit en règle `validate`, jamais par `maxLength` : celui de Signal Forms pose l'attribut
  natif, qui coupe la saisie sans rien dire, et le message ne s'afficherait jamais.

## Quitter une saisie

La route d'un écran qui enregistre tout seul porte une garde `canDeactivate`, qui appelle l'écran : la route du document
appelle `DocumentView.mayLeave()`. Tout départ par l'App y passe, un lien, « Précédent » du navigateur, un autre
paramètre de la même route et ce que la [recherche](../features/recherche/ecrans.md#ce-qui-est-livré) ouvre compris. L'écran
envoie ce qui attend et attend la réponse, 30 secondes au plus ; en échec,
ou passé ce délai, une `ui-dialog` demande de rester ou de perdre la saisie, sans couper l'envoi en route. Perdre la
saisie le coupe, et le store du document quitté n'envoie plus rien et ne touche plus au document ouvert. La garde est
rappelée quand un second départ survient : il partage le délai déjà en cours, et la fenêtre répond pour le dernier. Si
tout finit par être enregistré pendant qu'elle est ouverte, elle se ferme et ce départ se poursuit. La garde laisse
passer quand la session est finie, sans quoi le texte d'un compte déconnecté resterait à l'écran.

Ce qui ne quitte l'écran qu'après avoir écrit ailleurs, comme créer un document depuis la recherche, pose la question
avant d'écrire : après coup, « Rester » laisserait un document que la personne n'a pas voulu ouvrir. « Partir » n'y coupe
rien tant que l'écran n'est pas quitté, et la navigation qui suit porte dans son `info` que la question est réglée.

Le routeur est réglé sur `canceledNavigationResolution: 'computed'` : par défaut, un « Précédent » que la garde refuse
écrit l'adresse refusée par-dessus la précédente dans l'historique.

Ce qui attend part aussi quand l'onglet est caché (`visibilitychange`), car il peut ensuite être fermé.

## La session

| Moment | Ce que fait l'App |
|---|---|
| Démarrage | Elle n'appelle le serveur que si le témoin de [R-LOC-03](../features/mode-local/regles.md) dit qu'un compte s'est connecté ici |
| Plusieurs onglets | Un seul rafraîchit à la fois, sous un verrou du navigateur (Web Locks), que `createBrowserSession` prend lui-même |
| Déconnexion | Tous les onglets se déconnectent et vident leurs stores, puis reviennent à l'accueil |
| Session finie, quelle qu'en soit la cause, hors saisie en cours | Déconnexion, refus du serveur de renouveler, onglet voisin déconnecté : `OnlineSession` retire le témoin et dit aux stores globaux, par `onSignedOut` du port, de se vider ; l'onglet revient à l'accueil. Retirer le témoin prévient les autres onglets, qui oublient leur jeton sans appel |
| Session finie pendant une saisie | Reste à coder ([R-ACC-23](../features/comptes/regles.md), [ticket T69](https://github.com/Pierre-MarieMarchio/haversack/issues/80)) : l'écran restera en place, une fenêtre demandera de se reconnecter, et la saisie sera gardée. Si un autre compte se connecte, elle sera effacée. D'ici là, l'onglet revient à l'accueil comme ci-dessus : la [garde de départ](#quitter-une-saisie) laisse passer, et la saisie non envoyée est perdue |
| Serveur injoignable | L'App le dit et propose de réessayer. Elle ne déconnecte pas et garde le témoin |

`refresh()` rend `signedIn`, `refused` ou `unavailable` : seul un `401` est un refus et efface le jeton ; une panne, un
`429`, un `5xx` ou une réponse illisible laissent le jeton et rendent `unavailable`. Quand une connexion ou une
déconnexion survient pendant l'appel, il rend l'état du moment. Sans verrou, deux onglets pourraient présenter le même
jeton, ce que l'API lit comme un vol et qui ferme toutes les sessions du compte : `createBrowserSession` passe donc le
rafraîchissement, et la déconnexion avec lui, par `navigator.locks` sous un nom fixe, ou par une file de la page quand le
navigateur n'a pas de verrou ; l'option `lock` le remplace, dans une spec par exemple. `forget()` oublie le jeton sans
appel réseau, pour l'onglet qu'un autre a déconnecté.

**Reporté à l'ouverture au public** : une rotation dont la réponse se perd ferme aussi toutes les sessions
(`SECURITY.md`). L'accepter, ou tolérer un court délai, est un choix de sécurité du serveur. Il ne change rien au code
de l'App, et les premiers testeurs diront si le cas arrive.

## Les messages

| Cas | Où |
|---|---|
| Une saisie refusée | sous le champ |
| Un chargement en échec | dans la page, avec « Réessayer » |
| L'envoi d'un formulaire en échec, comme la connexion ou la création d'un espace | dans la page, ou dans la fenêtre du formulaire, la saisie gardée |
| Le résultat d'une action | une notification, qui ne bloque rien ; dans une fenêtre, un message |

Les textes disent « vous ». Une connexion refusée donne toujours le même message, quelle que soit la cause ; seul « trop
d'essais » a le sien, qui dit d'attendre, car il ne révèle rien sur le compte.

## Les textes

Les textes s'écrivent dans les templates et le code, marqués pour `@angular/localize`, le paquet officiel d'Angular.
Le français est la langue source.

- Dans un template, un texte porte `i18n`, et un attribut `i18n-<attribut>` : le lint refuse un oubli. Dans le code, il
  s'écrit avec `$localize`, qu'aucun contrôle ne vérifie.
- Le build sort en français seul, par `localize` dans le `angular.json` de chaque app.
- Au MVP, aucune autre langue, et aucun sélecteur à un seul choix.
- Ensuite, la langue du navigateur sert au premier passage, puis le choix se fait dans le profil et suit le compte.
- Changer de langue recharge l'App, après avoir enregistré la saisie en attente ou prévenu.
- Un build par langue, ou des traductions chargées au démarrage par `loadTranslations()` : le choix attend la
  deuxième langue, car les textes se marquent de la même façon.

Transloco et ngx-translate changent de langue sans recharger. C'est un geste rare, qui ne vaut pas une dépendance hors
d'Angular à suivre à chaque version.

## Ce que tient chaque contrôle

| Règle | Tenue par |
|---|---|
| Les frontières des dossiers, `<app>/src/testing/` réservé aux specs, `ui` sans store, et `/resource` interdit | le lint, prouvé par `src/Web/packages/eslint-config/test/angular.test.js` |
| Un composant dans un dossier à son nom, les dossiers de rôle de chaque zone, les suffixes, huit fichiers au plus par dossier, aucun `index.ts` dans une app, une garde générée nommée `<nom>.guard.ts` | `FrontLayoutTests` |
| Le client d'API ne s'importe que sous `core/session/online/` ou `features/<sujet>/online/` d'une app, jamais depuis un store, un garde ni une page | le lint, prouvé par le même test |
| Un texte de template marqué pour la traduction | le lint, prouvé par le même test |
| Aucune API d'Angular marquée expérimentale ou en aperçu | le lint, qui lit la marque sur la déclaration appelée, prouvé par le même test |
| Un `computed` sans valeur, une méthode de cycle de vie `async`, un `switch` qui oublie un cas | le lint, prouvé par le même test |
| Un signal lu sans être appelé, un `effect` qui ne lit aucun signal | le lint ; le même test tient que ces deux règles sont actives, sans leur donner de code fautif : elles lisent les types d'Angular, que le paquet du lint n'a pas |
| Une erreur de template que le compilateur ne donnait qu'en avertissement | le build, où `extendedDiagnostics` en fait une erreur ; `FrontDiagnosticTests` tient l'option dans chaque projet Angular |
| Aucun diagnostic du front réduit au silence, aucun test sauté | `FrontDiagnosticTests` |
| Les stores globaux se vident à la déconnexion | un test unitaire par store : pour `SessionStore`, `src/Web/apps/App/src/app/core/session/stores/session.store.spec.ts` ; pour `OpenSpaceStore`, `src/Web/apps/App/src/app/features/spaces/stores/open-space.store.spec.ts` |
| Deux onglets ne ferment pas la session | `src/Web/packages/api-client/test/session.test.ts` pour le verrou, et le [parcours](../guides/tester.md#les-parcours-dans-un-navigateur) `src/Web/packages/browser-journeys/journeys/session.spec.ts`, qui recharge deux onglets en même temps |
| Aucun appel à l'API sans le témoin d'un compte connecté ici | le parcours `src/Web/packages/browser-journeys/journeys/session.spec.ts`, qui observe les requêtes de l'accueil, et `src/Web/apps/App/src/app/core/session/online/online-session.spec.ts` |
| Se connecter, un refus qui ne dit jamais pourquoi, se déconnecter de tous les onglets | les parcours `sign-in.spec.ts`, `sign-in-refusal.spec.ts` et `sign-out.spec.ts` de `src/Web/packages/browser-journeys/journeys`, au clavier seul et sans défaut qu'axe voie |
| Quitter un document envoie la saisie et attend la réponse, 30 secondes au plus, demande avant de partir quand elle échoue ou tarde, garde alors l'éditeur, son annulation et l'historique du navigateur, coupe l'envoi en route quand on part sans lui, et laisse passer une session finie. La recherche n'y échappe pas, et ne recrée pas l'éditeur en s'ouvrant ; créer depuis elle pose la question avant que rien soit créé | `src/Web/apps/App/src/app/app.document-routes.spec.ts` |
| Écrire puis ouvrir un résultat avant le délai, les départs de la recherche quand l'envoi échoue, et l'état et la barre en vue sans couvrir les résultats | le parcours `search-while-writing.spec.ts` du même dossier, au clavier et sans défaut qu'axe voie |
| Créer un espace, son refus sans requête, sa panne qui garde la saisie et la clé, la lecture en échec que « Réessayer » relance, et l'espace d'un autre montré comme une adresse qui ne nomme rien | les parcours `create-space.spec.ts`, `create-space-refusal.spec.ts`, `space-unavailable.spec.ts` et `space-not-found.spec.ts` du même dossier, au clavier seul et sans défaut qu'axe voie |
| La liste des espaces, le dernier créé en tête, qui en ouvre un, sa liste vide, et sa lecture en échec que « Réessayer » relance | le parcours `space-list.spec.ts` du même dossier, au clavier seul et sans défaut qu'axe voie |
| Les dossiers d'une campagne neuve, dans leur ordre, avec leur nombre de documents et sans « Non classés » ; leur lecture en échec et leur liste vide, que « Réessayer » relance en laissant le focus sur le titre | les parcours `create-space.spec.ts` et `folders-unavailable.spec.ts` du même dossier, au clavier seul et sans défaut qu'axe voie |
| Créer un document dans le dossier ouvert, qui s'ouvre vide, le curseur dans le texte, le relire à son adresse et le trouver en tête de la liste, un titre répété compris ; son refus sous le champ sans requête, et la limite ou la panne, dont la réponse est simulée, qui gardent le titre et la clé | les parcours `create-document.spec.ts` et `create-document-refusal.spec.ts` du même dossier, au clavier seul et sans défaut qu'axe voie |
| Écrire dans un document, au clavier seul : un titre, une liste, du gras et de l'italique, enregistrés à travers nginx, qui affaiblit l'`ETag` de la lecture, puis retrouvés après un rechargement | le parcours `write-document.spec.ts` du même dossier, sans défaut qu'axe voie |
| Sur un long document, l'état et la barre restent en vue, et ne cachent ni la ligne écrite en bas ni celle où l'on remonte | le parcours `write-document.spec.ts` du même dossier |
| Le texte et sa barre, au clavier : Tab entre et sort, la barre est une seule étape que les flèches parcourent, l'infobulle suit le focus, le menu de style, « Annuler » et « Rétablir », toute la mise en forme sans quitter le texte, Retour arrière au début d'un titre, les raccourcis qui changent le niveau d'une liste ; la barre sur une ligne à la largeur d'un document, puis par groupes entiers, ses cibles de 44 px | le parcours `document-keyboard.spec.ts` du même dossier, sans défaut qu'axe voie |
| Quitter un document avant le délai, par « Retour » puis pour un autre document, la liste à jour au retour ; l'envoi coupé, « Rester » puis « Partir et perdre la saisie » ; un envoi retenu en route, que « Partir » abandonne avant que le document rouvert reprenne la saisie | le parcours `leave-document.spec.ts` du même dossier, au clavier et sans défaut qu'axe voie |
| Un enregistrement refusé, le texte restant à l'écran : trop lourd, changé par une autre page, et une panne, simulée, que « Réessayer » répare | le parcours `write-document-refusal.spec.ts` du même dossier, sans défaut qu'axe voie |
| Un titre long qui passe à la ligne sans rien couper ; corriger un titre, puis le relire après rechargement, dans la liste du dossier et dans la recherche ; une recherche affichée redemandée sans déplacer le focus ; Entrée ; un collage et un dépôt sur plusieurs lignes, annulés par `Ctrl+Z` ; le titre et le texte changés dans deux onglets | le parcours `rename-document.spec.ts` du même dossier, au clavier seul et sans défaut qu'axe voie |
| Un titre vide ou trop long, dit sous le champ pendant que le texte s'enregistre, qui fait demander avant de partir ; le même titre changé dans deux onglets | le parcours `rename-document-refusal.spec.ts` du même dossier, au clavier seul et sans défaut qu'axe voie |
| Un collage qui ne garde que le permis et n'exécute rien, sous la politique d'nginx, et se relit pareil | le parcours `paste-document.spec.ts` du même dossier, sans défaut qu'axe voie |
| Un contenu plus récent que l'App, dont la lecture est simulée, en lecture seule, puis « Recharger » | le parcours `newer-document.spec.ts` du même dossier, au clavier seul et sans défaut qu'axe voie |
| Les pages d'une liste de documents, servie par le parcours : leur adresse, le focus et l'annonce au changement de page, la page retrouvée au retour d'un document, et une page trop loin qui mène à la dernière | le parcours `document-pages.spec.ts` du même dossier, au clavier seul et sans défaut qu'axe voie |
| La recherche depuis la campagne et depuis un document, sa création, son échec, sa largeur de 320 px, et le texte cherché absent de l'adresse de la page comme de l'URL de chaque requête | les parcours `search.spec.ts` et `search-failure.spec.ts` du même dossier, au clavier seul et sans défaut qu'axe voie |
| La liste des documents en échec, que « Réessayer » relance en laissant le focus sur le nom du dossier, et un document ou un dossier introuvable | les parcours `documents-unavailable.spec.ts` et `document-not-found.spec.ts` du même dossier, au clavier seul et sans défaut qu'axe voie |

Chacun s'écrit avec le code qu'il tient, et se voit échouer une fois.
