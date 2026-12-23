---
type: feature
title: "Recherche : domaine"
description: Comment la recherche interroge les autres features, dans quel ordre elle rend ses résultats, et ce que la base doit offrir.
---

# Recherche : domaine

Sont codés [le titre simplifié](#ce-que-la-base-doit-offrir), dans la bibliothèque, la recherche par titre dans
l'API, pour le MJ, et [sa barre sur la vue campagne et sur l'écran d'un document](ecrans.md#ce-qui-est-livré). Les sessions, le type, la visibilité,
les pages et le mode local ne le sont pas : ce que la page en dit est la cible.

## Ce que la feature possède

Aucun agrégat, aucune table, aucun événement. Un résultat est une vue d'un document, qui appartient à
[bibliothèque](../bibliotheque/domaine.md) :

| Donnée | Sens |
|---|---|
| Identifiant, espace | Ce qui permet d'ouvrir le document |
| Titre | Ce qui a été comparé |
| Type | Ce qui le groupe, ou rien |
| Visibilité | Montrée au MJ seulement |
| Lié à la session | Vrai s'il vient en tête. Donné au MJ seulement (RB-14-08) |
| Date de modification | Aide à reconnaître le bon document |

Aujourd'hui, un résultat porte l'identifiant, le titre et la date du dernier changement.

## Ports demandés

La recherche n'offre aucun port et ne reçoit aucun événement. Elle lit trois features par leurs ports
([guide](../../guides/appeler-une-autre-feature.md#un-port-de-lecture)).

| Feature | Ce que le port rend | Remarque |
|---|---|---|
| [espaces](../espaces/domaine.md) | Le droit de l'appelant dans l'espace | `ISpaceAccess`, décrit dans [l'accès aux espaces](../../architecture/acces-aux-espaces.md#le-port-ispaceaccess) |
| [sessions](../sessions/domaine.md) | Les identifiants liés à une session : épinglés, notes, scénario | Seulement quand le MJ désigne une session. Si elle n'est pas de cet espace, la recherche répond `404` |
| [bibliothèque](../bibliotheque/domaine.md) | Une page de titres visibles, et son total | Reçoit le droit, le texte, le type et les identifiants à mettre en tête |

- **Une session désignée par un joueur** n'appelle jamais ce port. Pour un invité, la recherche la compare à celle que
  rend `ISpaceAccess`, et répond `404` si ce n'est pas la sienne. Pour un joueur membre, elle est ignorée : il reçoit
  la même réponse que sans session (RB-14-08).
- **La visibilité se décide dans la bibliothèque**, dans la requête elle-même. La recherche ne retire jamais un
  résultat après coup : le total serait faux (R-SEA-07).
- **Les identifiants venus de sessions ne donnent aucun droit.** Ils servent à trier (R-SEA-10,
  RB-14-09).
- **Les documents reliés au scénario** sont retrouvés par la bibliothèque, qui possède les liens.
- **Pas de jointure entre sessions et bibliothèque** : les identifiants passent en paramètre.

Ce tableau dit la cible. Aujourd'hui, `SearchService`, derrière `ISearchService`, contrôle le texte
(`SearchInputPolicy`), puis l'appelant, demande à espaces par `ISpaceAccess` s'il est le MJ, et lit les titres par
`IDocumentTitleQueries`, de la bibliothèque. Ce port reçoit l'espace, le texte et le nombre voulu, et rend
`TitleMatches` : les premiers documents et le total. Il rend `null` quand il ne reste rien du texte une fois simplifié,
et la recherche répond alors `400` sur `text`.

## Ordre et pages

1. Pour le MJ, les documents liés à la session, si la recherche en vient.
2. Puis le type, dans l'ordre des types fournis, « Sans type » à la fin.
3. Puis le titre, et l'identifiant pour départager.

Aujourd'hui, seul le troisième critère est codé, sur le titre simplifié ; l'API rend les 20 premiers résultats et le
total.

La pagination est par numéro de page. Le mode curseur du template n'accepte qu'un critère de tri, qui ne
peut pas être vide : il ne convient ni au groupement, ni à un type absent
([pagination](../../architecture/api-http.md#pagination-par-curseur)).

## Ce que la base doit offrir

Une comparaison sans casse ni accents, hors de l'alphabet anglais aussi (R-SEA-02). La bibliothèque garde pour cela
une colonne `SearchTitle`, que PostgreSQL calcule du titre par la fonction `library.simplify_title`. Le texte cherché
passe par la même fonction. Le mode local en aura une jumelle dans le navigateur, testée par les mêmes exemples.

La fonction, dans l'ordre : décompose le texte (NFKD), le met en minuscules, retire les accents et les caractères
invisibles, écrit des lettres simples, puis retire les espaces des bords.

| Ce qui est retiré | Caractères |
|---|---|
| Accents | U+0300 à U+036F, U+1AB0 à U+1AFF, U+1DC0 à U+1DFF, U+20D0 à U+20FF, U+FE20 à U+FE2F |
| Caractères invisibles | U+00AD, U+200B à U+200F, U+202A à U+202E, U+2060, U+2066 à U+2069, U+FE00 à U+FE0F, U+FEFF |

| Ce qui est remplacé | Par |
|---|---|
| « œ », « æ », « ß », « þ » | « oe », « ae », « ss », « th » |
| « ø », « ł », « đ », « ð », « ħ », « ŧ », « ı » | « o », « l », « d », « d », « h », « t », « i » |
| « ς » | « σ » |
| Les apostrophes courbes « ‘ » et « ’ » | L'apostrophe droite |

La décomposition écrit aussi une espace insécable, fine comprise, comme une espace ordinaire.

| Titre | Forme simplifiée |
|---|---|
| « Forêt », le « ê » en un ou en deux caractères | « foret » |
| « Œuvre du Cœur » | « oeuvre du coeur » |
| « Æther æ » | « aether ae » |
| « Øre før » | « ore for » |
| « Straße STRAẞE » | « strasse strasse » |
| « Łódź łuk » | « lodz luk » |
| « Đurđevac » | « durdevac » |
| « Ð óðinn » | « d odinn » |
| « Þór þ » | « thor th » |
| « Ħaħ », « Ŧaŧ » | « hah », « tat » |
| « DİYARBAKIR », « Diyarbakır » | « diyarbakir » |
| « ΟΔΥΣΣΕΎΣ », « Οδυσσεύς » | « οδυσσευσ » |
| « CŒUR ÆTHER ØRE ŁÓDŹ ΣΩ » | « coeur aether ore lodz σω » |
| « L’auberge », « ‘Varek’ » | « l'auberge », « 'varek' » |
| « 10 % », avec une espace insécable ou fine insécable | « 10 % » |
| « Alpha » entouré d'espaces, insécables comprises | « alpha » |
| « № 3 » | « no 3 » |
| « Ёлка », « й » | « елка », « и » |
| « a » et « b » séparés par des accents de chaque plage | « ab » |
| « Drakon » coupé par un caractère invisible de chaque famille | « drakon » |
| « كَتَبَ », « דָג », avec leurs voyelles | Inchangés |
| « が », « か » | « か » suivi de U+3099, et « か » : ils restent distincts |
| Un accent isolé, « ¨ », U+00AD ou U+200B seul | Texte vide |

Aucun index ne sert cette colonne. Mesuré le 23 décembre 2026 avec 2 000 documents par espace, un index à
trigrammes (`pg_trgm`) ne gagne rien : un mot courant prend 0,68 ms sans lui et 9,8 ms avec, un mot absent 0,36 ms
dans les deux cas.

Le texte simplifié est cherché n'importe où dans `SearchTitle`. `%`, `_` et `\` sont pris tels quels, et un « ％ »
pleine chasse, que la simplification écrit « % », n'est pas un joker non plus. Un texte dont il ne reste rien n'est pas
cherché : tous les titres le contiendraient.

Le texte cherché fait 100 caractères au plus, limite du template
([constantes](../../reference/configuration.md#non-configurable)), comptés sans les espaces des bords. Un texte vide,
plus long, ou qui contient U+0000, que PostgreSQL refuse, répond `400`.

## Confidentialité

Le texte cherché peut révéler une intrigue. Il voyage dans le corps d'un `POST`, jamais dans l'adresse, aucun message
d'erreur ne le recopie, et il n'est pas écrit dans les journaux.

## En mode local

Le navigateur compare les titres de ses propres documents. Il n'y a qu'un lecteur, donc ni accès à
demander, ni visibilité à filtrer. Les règles de comparaison, de groupement et d'ordre restent les
mêmes.
