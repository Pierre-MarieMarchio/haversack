---
type: concept
title: Système de design
description: Comment le style du site peut changer sans toucher aux composants, et quelles règles suivent les couleurs, les tailles et les composants.
---

# Système de design

**Les paquets `tokens` et `ui` sont codés**, et les deux apps les utilisent. Le lint tient les règles
de cette page.

Le but : changer le style du site sans reprendre les composants. Un composant ne nomme donc jamais une couleur ni une
taille, seulement un rôle.

## Deux paquets

| Paquet | Contient | Ne contient jamais |
|---|---|---|
| `tokens` | les valeurs du style, en variables CSS | un composant |
| `ui` | les composants Angular sans lien avec Haversack : bouton, champ, fenêtre, notification | un store, un appel à l'API, un mot du domaine |

Le générateur crée un paquet indépendant de tout framework
([d'autres apps et paquets](../features/front-web.md#dautres-apps-et-paquets)) : `tokens` en vient, `ui` se configure à la
main. `Landing` utilise les mêmes deux paquets que `App`.

## Les tokens

Ils ont deux niveaux :

1. **les valeurs**, comme une nuance de brun. Seul le paquet `tokens` les lit ;
2. **les rôles**, comme texte, fond, bordure, accent ou danger, qui pointent vers une valeur. Les composants et les écrans
   n'utilisent qu'eux.

Les deux sont dans `src/Web/packages/tokens/src/tokens.css`, que le style global d'une app importe par
`@haversack/tokens/tokens.css`. Le premier mot d'un rôle de couleur dit le contraste qui lui est demandé :

| Rôle | Pour | Contraste minimum |
|---|---|---|
| `--color-surface-…` | un fond | celui de ce qui est posé dessus |
| `--color-text-…` | un texte | 4,5 sur chaque fond |
| `--color-fill-…` | le remplissage d'un contrôle | 3 sur chaque fond |
| `--color-on-…` | le texte posé sur le remplissage du même nom | 4,5 sur ce remplissage et ses variantes, comme le survol |
| `--color-outline-…` | le contour d'un contrôle, le focus | 3 sur chaque fond |
| `--color-separator-…` | un trait décoratif, qui ne porte aucune information | aucun |
| `--color-backdrop-…` | le voile derrière une fenêtre | aucun |

Un rôle qui commence autrement fait échouer le test, tout comme un rôle absent d'un des deux thèmes.

Changer de thème, c'est changer vers quoi pointent les rôles. Le thème sombre répond à `data-theme="dark"` sur la racine
de la page. `stylelint` refuse une couleur, une taille de texte ou un
espacement écrit en dur hors de `tokens`. Comme il ne lit que les fichiers CSS, le lint refuse un style écrit dans un
template ou dans un composant.

## Les couleurs

- La palette de départ est la palette chaude des maquettes. Elle est **provisoire**, et ses contrastes sont corrigés : le
  gris le plus courant des maquettes, `#a39a86` sur `#fbfaf6`, n'a qu'un contraste de 2,67.
- Un texte a un contraste d'au moins 4,5 avec son fond, et 3 pour un grand texte ou le contour d'un contrôle (WCAG AA). Un
  test unitaire calcule chaque paire de rôles, dans chaque thème.
- Une couleur ne porte jamais seule une information.
- Le thème sombre est écrit dans `tokens` dès le départ, pour prouver que le style change sans toucher aux composants. Il
  n'est **pas proposé** tant que chaque écran n'a pas été vérifié avec lui.
  [NFR-ACC-03](../reference/exigences.md#nfr-acc-03--lisibilité-en-faible-éclairage) n'en dépend pas.

Le logo, la palette et la police définitifs sont reportés avant l'ouverture au public. Ce changement ne touchera que
`tokens`.

## Le texte

La police est celle du système : aucun fichier à télécharger. Une police choisie plus tard tiendra dans la limite de
NFR-ECO-07. Les tailles sont en `rem`, pour suivre le réglage du navigateur. La vue session a les siennes, plus
grandes ([NFR-ACC-04](../reference/exigences.md#nfr-acc-04--taille-de-texte-en-session)).

## Les composants

`ui` contient les composants de base. Aucun ne porte de texte à lui : l'app les donne tous, déjà traduits.

| Composant | S'écrit | Ce qu'il garantit |
|---|---|---|
| Bouton | `uiButton` sur un `button` ou un `a`, avec `variant` : `primary`, `secondary`, `danger` ou `quiet` | une cible de 44 px ; il n'envoie un formulaire qu'avec `type="submit"` ; `aria-pressed` le montre enfoncé, et `aria-disabled` sans effet, sans lui retirer le focus. `quiet` n'a ni cadre ni fond au repos ; enfoncé, ou déclencheur d'un menu ouvert (`aria-expanded`), il a un fond et un contour, et le remplissage de sélection du système en couleurs forcées ; sans effet, seuls son icône et son texte pâlissent |
| Infobulle | `ui-tooltip` dans un `uiButton`, avec le nom et, au besoin, le raccourci dans un élément marqué `uiShortcut` | elle se montre sous le bouton quand le pointeur reste 500 ms sur lui, et aussitôt au focus du clavier, sauf menu ouvert ; un appui du pointeur, sur le bouton ou sur elle, la ferme jusqu'au prochain survol, et un doigt n'en ouvre donc pas ; l'attente laisse passer un pointeur qui va ailleurs ; une fois montrée, elle prend le premier appui sur ce qu'elle recouvre, que seul le suivant atteint : le pointeur doit pouvoir passer sur elle, pour qu'on puisse la lire avec un écran agrandi, et y cliquer ne presse pas le bouton ; Échap la ferme où que soit le focus ; elle tient dans la largeur de la fenêtre ; un lecteur d'écran ne la lit pas : le nom est au bouton |
| Menu | `ui-menu`, avec `label`, autour d'un bouton `uiMenuTrigger` et de boutons `uiMenuItem`, chacun avec `isChecked` | la liste s'ouvre sous le déclencheur, au-dessus de la page sans rien déplacer, et dans la largeur de la fenêtre ; le déclencheur l'annonce, et une coche montre le choix en cours ; chaque choix a une cible de 44 px |
| Champ | `ui-field` autour d'un `input`, `textarea` ou `select` qui porte `uiControl` ; `layout="inline"` pour une case à cocher, ou un interrupteur avec `role="switch"` | le libellé, l'aide et l'erreur sont liés au contrôle ; l'erreur est annoncée sans déplacer le focus ; `isLabelHidden` garde le libellé pour un lecteur d'écran seulement |
| Carte | `uiCard` sur l'élément qui dit ce qu'elle contient : `article`, `section` ou `li` | l'élément garde son sens |
| Icône | `ui-icon`, avec `icon`, une constante de `@haversack/ui/icons` | son trait prend la couleur du texte, et sa taille est le rôle `--size-icon` ; un lecteur d'écran ne la lit pas : le nom est au bouton ou au texte voisin |
| Étiquette | `ui-badge`, avec `tone` : `neutral`, `accent` ou `danger` | son texte dit tout, la couleur le répète |
| Chargement | `ui-loading`, avec `label` | l'attente est dite en mots ; rien ne tourne si la personne a réduit les animations |
| État vide | `ui-empty-state`, avec `heading`, une explication et des boutons `uiButton` | l'ordre de lecture : ce qui est vide, pourquoi, quoi faire |
| Message | `ui-message`, avec `tone` : `info` ou `danger` | il reste dans la page ; seul un échec interrompt un lecteur d'écran |
| Fenêtre | `ui-dialog`, ouverte par `open`, ses boutons `uiButton` placés en bas | le focus y entre, Échap la ferme, et le focus revient d'où il vient |
| Notification | `ui-notifications`, une seule fois dans l'app | elle est annoncée sans prendre le focus, et le rend quand on la ferme ; l'app décide de sa durée |

Une fenêtre ouverte rend inactif tout le reste de la page, notifications comprises : dans une fenêtre, le résultat d'une
action s'affiche avec `ui-message`. La notification vient après la fermeture. La page `/ui` montre un échec dans
une fenêtre, et `src/Web/packages/browser-smoke/smoke/components.spec.ts` le lit puis ferme la fenêtre, au clavier et à
la souris.

### Le focus d'un menu

| Geste | La liste | Le focus |
|---|---|---|
| Entrée, Espace ou ↓ sur le déclencheur | s'ouvre | va au choix en cours, ou au premier s'il n'y en a pas |
| Clic du pointeur sur le déclencheur | s'ouvre ou se ferme | ne bouge pas : une app peut annuler `mousedown` pour garder la sélection d'un texte, et le menu marche sans avoir le focus |
| Clic sans pointeur sur le déclencheur (`detail` à 0), comme en envoie un lecteur d'écran, une commande vocale ou un contacteur | s'ouvre ou se ferme | à l'ouverture, va où Entrée le porte : qui envoie ce clic repart de là où est le focus, et ne pourrait pas atteindre les choix sans lui |
| ↑, ↓, Début, Fin dans la liste | reste ouverte | passe d'un choix à l'autre, en tournant aux deux bouts |
| ← et → dans la liste | reste ouverte | ne bouge pas |
| Entrée, Espace ou clic sur un choix | se ferme | va où l'app l'envoie ; si elle n'en fait rien, revient au déclencheur au lieu de se perdre |
| Échap dans la liste | se ferme | revient au déclencheur |
| Tab dans la liste | se ferme | le navigateur continue |
| Appui du pointeur ou touche ailleurs | se ferme | suit le geste ; un Échap ne fait que fermer |

Une touche que la liste traite n'atteint pas la barre d'outils qui entoure le menu. Il n'y a ni recherche par la première
lettre ni choix sans état : aucun écran n'en demande. Le menu s'écrit sans le CDK d'Angular, dont le menu serait une
dépendance à suivre pour quelques choix ; des sous-menus, ou un placement qui change de côté, rouvriraient la question.

### Changer le style d'un composant

Du plus large au plus précis, sans toucher à `ui` :

| Où | Comment | Exemple |
|---|---|---|
| Tout le site | changer la valeur d'un rôle dans `tokens` | `--color-fill-accent` |
| Un composant, partout ou dans une zone | donner une valeur à sa variable, sur `:root` ou sur l'élément qui entoure la zone | `--ui-button-radius: 0;` |
| Un seul élément | lui donner une classe | `<button uiButton class="wide">` |

- Une variable s'appelle `--ui-<composant>-[<état>-]<reste>` : le reste dit la propriété (`background`, `color`,
  `border-color`, `radius`, `padding`), précédée au besoin de la partie du composant, comme `label-color` ou
  `spinner-color`. Le composant donne son nom sans `ui`, celui de son sélecteur : le contrôle d'un champ (`uiControl`) a
  donc les siennes sous `--ui-control-…`. Le fichier CSS du composant les montre toutes, et `stylelint` refuse dans `ui`
  une couleur de fond ou de texte, un arrondi ou un remplissage écrits sans passer par une variable.
- Une variable vaut pour toutes les variantes du composant, et pour un seul état, qui vient juste après le nom du
  composant et se prend dans `hover`, `disabled`, `invalid`, `focus` ou `pressed` : le survol du bouton a la sienne,
  `--ui-button-hover-background`. Seule la variante `quiet` lit celles de l'état enfoncé,
  `--ui-button-pressed-background` et `--ui-button-pressed-color`, en couleurs forcées aussi. Un nouvel état entre
  d'abord dans la liste fermée du test (`src/Web/packages/eslint-config/test/components.test.js`), faute de quoi rien ne
  le garde à sa place.
- Les styles de `ui` sont dans la couche CSS `@layer ui`. Une classe de l'app l'emporte donc toujours, sans `!important`.
  Elle n'atteint que l'élément qui la porte : pour l'intérieur d'une fenêtre, prendre les variables. Pour la même raison,
  le style global d'une app ne vise jamais une balise seule, comme `button` ou `h2`.
- Une variable reçoit un rôle, jamais une couleur en dur. Le test de contraste ne connaît pas le nouveau couple : choisir
  un texte `on-…` avec son `fill-…`, ou un `text-…` avec un `surface-…`.

### Étendre un composant

- **Une variante** : son nom dans le type du composant, comme `ButtonVariant`, et un bloc CSS qui change ses variables
  privées `--_…`. Aucune autre règle ne se répète, sauf quand un état de la variante a son propre aspect, comme le
  bouton `quiet` enfoncé ou sans effet : elle ajoute alors la règle de cet état.
- **Un composant plus riche** : en écrire un nouveau qui contient ceux de `ui`, au lieu d'en hériter. S'il parle du
  jeu, il va dans une feature ; s'il est générique et utilise `core`, dans `shared`
  ([les dossiers](front.md#les-dossiers)).
- **Le code** suit Angular 22 : `input()`, `output()` et `model()`, la détection de changement par défaut (`OnPush`) et
  l'objet `host`. Le lint refuse les anciennes formes.

Les autres composants arrivent avec le premier écran qui les demande. Pour en ajouter un :

1. Partir de l'élément HTML natif : `button`, `dialog`, `input`.
2. Prendre le CDK d'Angular (`@angular/cdk`, licence MIT) quand le natif ne suffit pas, comme pour déplacer un bloc au
   clavier.
3. Ne pas prendre de bibliothèque de composants déjà stylés : son style se battrait avec `tokens`.

L'éditeur de document est [Tiptap](https://tiptap.dev), sous licence MIT comme les paquets ProseMirror qu'il tire. Il
n'apporte aucune apparence, seulement les quelques règles dont ProseMirror a besoin, qu'il ajoute lui-même à la page.
Son texte prend les styles de `.written-text`, dans la feuille globale de l'App, avec le composant de lecture : la
feuille d'un composant n'atteint pas les éléments que l'éditeur construit.

Une icône est un SVG dans `ui`, jamais une police d'icônes. Le jeu est [Lucide](https://lucide.dev), sous licence
ISC ; les icônes qu'il tient du projet Feather restent sous licence MIT. Les tracés copiés sont dans
`src/Web/packages/ui/src/icon/icons.ts`, et la notice des deux licences à côté, dans
`src/Web/packages/ui/src/icon/LICENSE`. Une cible tactile fait au moins 44 px.

Pour ajouter une icône :

1. copier le `d` de chacun de ses `path` dans une constante de `icons.ts` ; un trait (`line`) ou un cercle (`circle`) se
   récrit en tracé ;
2. compléter la notice : la version, ce qui a été récrit, et le nom de l'icône si Lucide la range parmi celles de
   Feather.

Les constantes ont leur propre entrée, `@haversack/ui/icons` : l'index de `ui` ne donne que des composants, que la page
`/ui` montre tous, et une app n'embarque que les icônes qu'elle importe.

### Voir les composants

`pnpm --filter app dev`, puis l'adresse `/ui` : une page montre chaque composant dans ses états, en thème clair ou sombre.
Elle vit dans `src/Web/apps/App/src/dev`, avec ce qui ne sert qu'au développement.

- **Elle n'est jamais livrée.** Le build de développement met ses routes à la place de
  `src/Web/apps/App/src/app/development.routes.ts`, qui n'en contient aucune. Le smoke test ouvre `/ui` sur chaque app
  servie et échoue s'il la trouve.
- **Elle reste complète.** Un test échoue quand un composant exporté par `ui` ou une icône de `@haversack/ui/icons` n'y
  est pas, et le build quand une variante y manque.
- Il n'y a pas de Storybook : ce serait un outil de plus à construire et à suivre, pour le même service.

## Les tailles d'écran

La mise en page a trois tailles : étroite, moyenne et large. Grand écran et tablette d'abord
([AR-07](../reference/interface.md#ar-07--forme-cible-des-écrans)). Le [tableau de
bord](../features/espaces/ecrans.md#tableau-de-bord) fixe la borne entre moyenne et large à `48rem` : une colonne jusque-là,
deux au-delà. La borne entre étroite et moyenne attend le premier écran qui en aura besoin.

- Le cadre commun à tous les écrans plafonne le contenu à `48rem`, centré. Un écran qui montre une zone à côté de son
  contenu, comme la vue d'une campagne et l'écran d'un document avec la [zone de
  résultats](../features/recherche/ecrans.md#ce-qui-est-livré), le lui demande, et son plafond est la somme de trois
  rôles, `--size-content`, `--space-l` pour l'écart et `--size-zone`, soit `74rem`, zone ouverte ou fermée : le contenu
  garde à gauche ses `48rem` au plus, et l'ouverture ne déplace rien au-dessus de lui. Quand la fenêtre n'a pas la place
  des deux colonnes, seul le contenu se resserre. À `48rem` de fenêtre et en dessous, la zone se place avant le contenu,
  qu'elle pousse sans le recouvrir.
- Un composant s'adapte à la largeur de son conteneur, pas à celle de l'écran : un panneau étroit peut s'ouvrir sur un
  grand écran.
- La mise en page d'un écran entier suit la fenêtre, car le cadre plafonne le contenu : passé cette largeur, celle du
  contenu ne dit plus rien de l'écran.
- L'accueil et les écrans de compte et d'erreur marchent dès 320 px : on ouvre souvent un lien reçu par e-mail sur son
  téléphone.

Les navigateurs pris en charge sont la liste par défaut d'Angular, qui avance avec ses versions.

## Ce que tient chaque contrôle

| Règle | Tenue par |
|---|---|
| Aucune valeur en dur hors de `tokens` | `src/Web/stylelint.config.js`, prouvé par `src/Web/packages/eslint-config/test/styles.test.js` |
| Une variable inconnue est refusée | `src/Web/stylelint.config.js`, prouvé par `src/Web/packages/eslint-config/test/styles.test.js` |
| Une variante a son style | `src/Web/packages/eslint-config/test/components.test.js` |
| Une `--ui-*` réglée par une app est lue par un composant | `src/Web/packages/eslint-config/test/components.test.js` |
| Les variables d'un composant portent son nom, et un état (`hover`, `disabled`, `invalid`, `focus` ou `pressed`) est juste après son nom | `src/Web/packages/eslint-config/test/components.test.js` |
| Des contrastes suffisants, dans les deux thèmes | `src/Web/packages/tokens/test/contrast.test.ts` |
| `ui` ne connaît ni store ni API | le lint, prouvé par `src/Web/packages/eslint-config/test/angular.test.js` |
| Les défauts d'accessibilité qu'une machine peut voir, dans les deux thèmes | axe, dans les [parcours](../guides/tester.md#les-parcours-dans-un-navigateur) |
| La page des composants est complète, et jamais livrée | `src/Web/apps/App/src/dev/ui-page/ui-page.spec.ts` et `src/Web/packages/browser-smoke/smoke/apps.spec.ts` |
| Le tableau de bord sur une colonne jusqu'à `48rem`, sur deux au-delà | le parcours `src/Web/packages/browser-journeys/journeys/space-list.spec.ts` |
| Ouvrir la zone de résultats ne déplace ni n'élargit la barre, le titre et l'en-tête, et la barre et le titre ont la largeur du contenu | le parcours `src/Web/packages/browser-journeys/journeys/search.spec.ts` |
| Dans la vue d'une campagne, un nom sans espace plus large que la fenêtre passe à la ligne | le parcours `src/Web/packages/browser-journeys/journeys/create-space.spec.ts` |
| Une case ou un interrupteur se touche sur 44 px, et un contrôle désactivé se voit | `src/Web/packages/browser-smoke/smoke/components.spec.ts` |
| Un bouton `quiet` se touche sur 44 px, et se distingue au repos, enfoncé et sans effet, en couleurs forcées aussi | `src/Web/packages/browser-smoke/smoke/components.spec.ts` |
| Une infobulle tient dans la largeur de la fenêtre sans la faire défiler, et le pointeur peut passer dessus | `src/Web/packages/browser-smoke/smoke/components.spec.ts` |
| Un menu se mène au clavier sans que le focus se perde, et n'écoute la page qu'ouvert | `src/Web/packages/ui/src/menu/menu.spec.ts` |
| Un menu s'ouvre sous son déclencheur, par-dessus la page et dans la fenêtre, se touche sur 44 px et reste lisible en couleurs forcées | `src/Web/packages/browser-smoke/smoke/components.spec.ts` |
| L'usage au clavier | un parcours : axe ne le voit pas |
