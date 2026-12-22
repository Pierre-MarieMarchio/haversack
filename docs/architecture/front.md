---
type: concept
title: Architecture du front
description: Comment le code de l'App est rangé, où vit son état, d'où viennent ses données, et comment elle tient ses adresses, ses formulaires, sa session et ses textes.
---

# Architecture du front

**Cinq parties de cette page sont codées** : le lint (dossiers, entrée `/resource`), le marquage des textes, la session,
son premier store (`SessionStore`) et les écrans pour se connecter et se déconnecter : l'accueil, la connexion, la page
principale, encore vide, et le profil. Le reste de la page fixe les règles que le code de l'App devra suivre. Comment l'App tourne à côté de l'API et l'appelle est dans
[Front web](../features/front-web.md) ; ses couleurs, ses composants et ses tailles sont dans
[le système de design](systeme-de-design.md).

Une règle vaut partout : prendre la dernière version stable d'Angular et de ses paquets, jamais une API marquée
expérimentale.

## Les dossiers

| Dossier, sous celui de l'app | Contient | Peut importer |
|---|---|---|
| `pages` | un écran par dossier, qui assemble des features | `features`, `shared`, `core` |
| `features` | un dossier par sujet : compte, espaces, bibliothèque, recherche | `shared`, `core` |
| `shared` | les briques propres à l'App, sans règle métier | `core` |
| `core` | la technique : session, navigateur, erreurs | rien de l'App |

- `src/Web/apps/App/src/dev`, à côté de ces dossiers, contient ce qui ne sert qu'au développement et n'est
  [jamais livré](systeme-de-design.md#voir-les-composants).
- Une feature n'importe jamais une autre feature. Ce qu'elles partagent descend dans `shared` ou `core`, ou s'assemble
  dans une page.
- Un dossier de rôle (composants, stores, ports) se crée quand il sert, pas d'avance.
- Les composants sans lien avec Haversack vivent dans le paquet `ui`, pas dans `shared`.

Le lint tient ces frontières : une règle du projet suit chaque import relatif jusqu'à son dossier. Sans elles, une app qui grossit finit par
ne plus pouvoir changer un sujet seul.

## L'état

L'état vit dans des stores [NgRx SignalStore](../decisions/1008-l-etat-du-front-dans-signalstore.md).

| Sujet | Règle |
|---|---|
| Découpage | Un store par sujet, jamais un store unique |
| Accès | Les pages et les composants de feature lisent les stores. Un composant de `ui` n'en connaît aucun |
| Écriture | Seul le store change son état : SignalStore le protège par défaut, et cette protection ne se désactive pas |
| Listes | `withEntities` pour toute liste d'objets qui ont un identifiant |
| Durée de vie | Un store global pour la session et un pour l'espace ouvert. Tout autre store vit avec son écran |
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
1000](../decisions/1000-sans-compte-l-app-marche-sans-serveur.md)). Le port se définit avec la première feature en
ligne, et l'adaptateur local arrive avec le mode local.

Toute création envoie un en-tête [`Idempotency-Key`](api-http.md#idempotency-key), et toute écriture sur une ressource
versionnée envoie l'`If-Match` de la version lue.

## Les adresses

`App` et `Landing` ont chacune leur origine. Un navigateur ne partage pas son stockage entre deux origines : la
page publique ne peut donc pas savoir si un travail local existe. Elle porte un seul bouton vers l'App, et c'est
[l'accueil](../features/mode-local/ecrans.md#accueil), premier écran de l'App, qui propose la suite. L'origine de l'App doit être
définitive avant son ouverture : en changer ferait perdre l'accès aux données locales.

| Adresse | Écran |
|---|---|
| `/` | l'accueil à une personne non connectée, la page principale à une personne connectée |
| `/sign-in` | la connexion |
| `/profile` | le profil, réservé à une personne connectée : sinon la connexion s'ouvre |

- Les adresses sont en anglais, comme le code : `/spaces/<spaceId>/documents/<documentId>`.
- Un espace local et un espace en ligne ont la même forme d'adresse. Le store choisit la source.
- L'écran, le dossier et l'onglet ouverts sont dans l'adresse, pour que recharger et « Retour » rendent le même écran.
- Aucun titre ni texte cherché n'y figure : une adresse se partage, et finit dans un historique et dans les journaux d'un
  serveur. Les données d'un MJ contiennent des secrets pour ses joueurs.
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

## La session

| Moment | Ce que fait l'App |
|---|---|
| Démarrage | Elle n'appelle le serveur que si le témoin de [R-LOC-03](../features/mode-local/regles.md) dit qu'un compte s'est connecté ici |
| Plusieurs onglets | Un seul rafraîchit à la fois, sous un verrou du navigateur (Web Locks), que `createBrowserSession` prend lui-même |
| Déconnexion | Tous les onglets se déconnectent et vident leurs stores, puis reviennent à l'accueil |
| Session finie, quelle qu'en soit la cause, hors saisie en cours | Déconnexion, refus du serveur de renouveler, onglet voisin déconnecté : `OnlineSession` retire le témoin et dit au store, par `onSignedOut` du port, de se vider ; l'onglet revient à l'accueil. Retirer le témoin prévient les autres onglets, qui oublient leur jeton sans appel |
| Session finie pendant une saisie | Reste à coder ([R-ACC-23](../features/comptes/regles.md), [ticket T69](https://github.com/Pierre-MarieMarchio/haversack/issues/80)) : l'écran restera en place, une fenêtre demandera de se reconnecter, et la saisie sera gardée. Si un autre compte se connecte, elle sera effacée. D'ici là, l'onglet revient à l'accueil comme ci-dessus |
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
| Les frontières des dossiers, `ui` sans store, et `/resource` interdit | le lint, prouvé par `src/Web/packages/eslint-config/test/angular.test.js` |
| Le client d'API ne s'importe que sous `core/session/online/` d'une app, jamais depuis un store, un garde ni une page | le lint, prouvé par le même test |
| Un texte de template marqué pour la traduction | le lint, prouvé par le même test |
| Aucune API d'Angular marquée expérimentale ou en aperçu | le lint, qui lit la marque sur la déclaration appelée, prouvé par le même test |
| Un `computed` sans valeur, une méthode de cycle de vie `async`, un `switch` qui oublie un cas | le lint, prouvé par le même test |
| Un signal lu sans être appelé, un `effect` qui ne lit aucun signal | le lint ; le même test tient que ces deux règles sont actives, sans leur donner de code fautif : elles lisent les types d'Angular, que le paquet du lint n'a pas |
| Une erreur de template que le compilateur ne donnait qu'en avertissement | le build, où `extendedDiagnostics` en fait une erreur ; `FrontDiagnosticTests` tient l'option dans chaque projet Angular |
| Aucun diagnostic du front réduit au silence, aucun test sauté | `FrontDiagnosticTests` |
| Les stores globaux se vident à la déconnexion | un test unitaire par store : pour `SessionStore`, `src/Web/apps/App/src/app/core/session/stores/session.store.spec.ts` |
| Deux onglets ne ferment pas la session | `src/Web/packages/api-client/test/session.test.ts` pour le verrou, et le [parcours](../guides/tester.md#les-parcours-dans-un-navigateur) `src/Web/packages/browser-journeys/journeys/session.spec.ts`, qui recharge deux onglets en même temps |
| Aucun appel à l'API sans le témoin d'un compte connecté ici | le parcours `src/Web/packages/browser-journeys/journeys/session.spec.ts`, qui observe les requêtes de l'accueil, et `src/Web/apps/App/src/app/core/session/online/online-session.spec.ts` |
| Se connecter, un refus qui ne dit jamais pourquoi, se déconnecter de tous les onglets | les parcours `sign-in.spec.ts`, `sign-in-refusal.spec.ts` et `sign-out.spec.ts` de `src/Web/packages/browser-journeys/journeys`, au clavier seul et sans défaut qu'axe voie |

Chacun s'écrit avec le code qu'il tient, et se voit échouer une fois.
