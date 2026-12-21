---
type: feature
title: Mode local
description: Utiliser Haversack sans compte, avec les données dans le navigateur, puis les migrer vers un compte.
---

# Mode local

**Rien de ce que décrit cette page n'est codé.** Le mode local n'a pas de feature côté serveur, et
`dotnet cleanarch add feature` ne s'y applique pas : tout se passe dans l'app Angular `src/Web/apps/App`. Le
serveur n'intervient qu'à la migration, par un use case de la feature espaces.

## Ce que cela apporte

Un MJ ouvre l'application et prépare sa partie tout de suite, sans compte. Ses données restent dans son
navigateur. Il peut les exporter dans un fichier JSON. Le jour où il crée un compte, il choisit les espaces à
migrer et les retrouve en ligne, avec leurs sessions passées.

Accès : toute personne qui ouvre l'application. La migration demande un compte connecté.

| Page | Ce qu'elle dit |
|---|---|
| [Besoin](mode-local/besoin.md) | UC-01 et la migration d'UC-10, pas à pas, et ce qui vient après le MVP |
| [Règles](mode-local/regles.md) | Les règles à tenir, avec leur état |
| [Acceptation](mode-local/acceptation.md) | Les scénarios de recette |
| [Domaine](mode-local/domaine.md) | Le stockage du navigateur, le format du fichier, l'import |
| [Écrans](mode-local/ecrans.md) | L'accueil, la migration, les bandeaux et l'invite à créer un compte |

## Fonctionnement

Le mode local enregistre et relit, avec quelques contrôles simples. Il n'exécute pas le domaine C#. Le
domaine du serveur reste la seule autorité : à la migration, il revalide tout, comme une saisie ordinaire.

```mermaid
flowchart LR
    Ecrans["Écrans de l'App"] --> Acces["Services d'accès<br/>un par agrégat"]
    Acces --> Base[("IndexedDB")]
    Base --> Projection["Projection"]
    Projection -->|"export"| Fichier["Fichier JSON"]
    Projection -->|"migration, après confirmation"| Import["Import d'un espace<br/>feature espaces"]
    Import --> Domaine["Domaine du serveur<br/>espaces, bibliothèque, sessions"]
```

Chaque espace est importé en entier ou pas du tout, dans une seule transaction. C'est un passage unique :
rien ne redescend vers le navigateur et rien n'est synchronisé.

**Place de l'import.** Il appartient à [espaces](espaces.md) : l'espace est l'unité importée, et c'est cette
feature qui tient la limite du nombre d'espaces. Elle écrit les documents et les sessions par des ports que
[bibliothèque](bibliotheque.md) et [sessions](sessions.md) déclarent, dans le même commit
([port d'écriture](../guides/appeler-une-autre-feature.md#un-port-décriture)). Le détail est dans la page
[domaine](mode-local/domaine.md#import-dun-espace).

## Utilisation

Aucune route n'existe encore. La route d'import sera décrite avec la feature espaces, et apparaîtra dans la
[référence de l'API](../reference/api.md) quand elle sera codée.

Ce que l'app générée par le template apporte déjà, et ce qui manque
([front web](front-web.md#images-et-en-têtes)) :

| Besoin | Dans l'app aujourd'hui | À ajouter |
|---|---|---|
| Bloquer un script injecté | La Content-Security-Policy de `src/Web/apps/App/nginx.conf` refuse tout script en ligne ou venu d'ailleurs | Rien |
| N'envoyer aucune donnée à un tiers | `connect-src 'self'` refuse toute autre origine | Rien |
| Ne rien envoyer à l'API de Haversack | L'API est relayée sur la même origine : la politique ne la bloque pas, mais un parcours échoue au premier appel à `/api/` d'un accueil sans témoin (R-LOC-03) | Rien |
| Ne pas chercher de session au démarrage | `refresh()` n'est appelé au démarrage que si le témoin de connexion est là (R-LOC-03) | Rien |
| S'ouvrir sans réseau | Rien : l'app se charge depuis le serveur | Un service worker (R-LOC-04) |
| Afficher une image | `img-src 'self' data:` : une image d'un autre site ne s'affiche pas | Rien : [pas d'image en mode local](mode-local/domaine.md#limites-du-mode-local-au-mvp), et en ligne l'image viendra de l'adresse de l'application |
| Interface en français, prête pour une autre langue | Aucun outil de traduction installé | Un choix commun à toute l'app (NFR-I18N-02) |

## Réglages

Rien n'est configurable dans l'app. Côté serveur, l'import demandera :

- une taille maximale propre à sa route, 30 Mio (R-LOC-35) : la limite générale, `RequestLimits:MaxRequestBodyBytes`,
  est de 64 Kio, et un espace pèse plusieurs mégaoctets. Le relais de l'app accepte 31 Mio ;
- la version de format la plus ancienne acceptée : la première, au MVP.

Le registre des imports dure autant que le compte. Aucune de ces valeurs n'est dans la
[référence de configuration](../reference/configuration.md) aujourd'hui.

## Tests

Aucun test n'existe. Les scénarios sont dans la page [acceptation](mode-local/acceptation.md), qui dit aussi
ce qu'aucun test automatique ne peut prouver.

## Décisions

- [ADR 0001](../decisions/0001-le-domaine-n-est-pas-mappe-par-ef.md) : le domaine séparé des lignes permet à l'import de
  passer par les mêmes règles qu'une saisie.
- [ADR 0002](../decisions/0002-les-evenements-apres-le-commit-sans-outbox.md) : les événements d'un espace importé partent
  après son commit.
- [ADR 0004](../decisions/0004-la-propriete-est-dans-la-requete.md) : le propriétaire vient du compte connecté, jamais du
  fichier reçu.
