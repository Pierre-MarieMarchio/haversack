---
type: feature
title: "Mode local : règles"
description: Les règles que tiennent le stockage du navigateur, l'export et la migration vers un compte, avec leur source et leur état.
---

# Mode local : règles

Une règle RB garde l'identifiant de son cas d'utilisation. Une règle sans RB s'appelle `R-LOC-NN`. « À coder,
App » se tient dans l'app Angular, « à coder, serveur » dans l'import. « Template » : le socle la tient déjà. « Tenue, App »
suivi d'un test : l'app la tient, et le test est nommé.

La limite du nombre d'espaces (RB-02-10) et l'espace personnel hors quota (RB-02-19) sont des règles de
[espaces](../espaces/regles.md).

## Entrer sans compte

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-01-02 | L'accueil propose toujours les deux chemins, avec et sans compte. Aucun n'est mis en avant | UC-01 | À coder, App |
| RB-01-18 | L'espace personnel existe dès le premier démarrage. Il reçoit tout ce qui est créé sans campagne. Il n'a pas de propriétaire avant la migration | UC-01 | À coder, App |
| RB-01-19 | Ce qui est capturé se retrouve toujours dans l'espace personnel, et peut être rangé plus tard dans une campagne | UC-01 | À coder, App |
| R-LOC-01 | Le nombre d'espaces est libre. Seule la place dans le navigateur limite | UC-01 | À coder, App |
| R-LOC-02 | Une session locale ne sert qu'au MJ : ni vue joueur, ni invité, ni note de joueur | UC-01 | À coder, App |

## Rien ne sort du navigateur

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-01-01 | En mode local, aucune donnée n'est envoyée au serveur. C'est une promesse faite à la personne, pas un détail technique | UC-01, NFR-CONF-02 | À coder, App |
| RB-01-15 | Le navigateur ne garde aucun jeton, secret ni identifiant de connexion | UC-01 | À coder, App |
| R-LOC-03 | L'app n'appelle jamais `/api/` en mode local, pas même pour chercher une session au démarrage. Elle ne le fait que si un témoin sans secret dit qu'un compte s'est connecté ici. Ce témoin se retire à la déconnexion, après la suppression du compte, et quand le serveur refuse de renouveler la connexion. Il reste si l'échec vient du réseau | RB-01-01, décision de décembre 2026 | Tenue, App, pour ce que l'App fait aujourd'hui : `src/Web/apps/App/src/app/core/session/online/online-session.spec.ts` (aucun appel sans témoin, témoin gardé sur une panne, retiré sur un refus, que le refus vienne du démarrage ou d'une session déjà ouverte) et le parcours `src/Web/packages/browser-journeys/journeys/session.spec.ts`. Le mode local lui-même reste à coder |
| R-LOC-04 | Après une première visite, l'app s'ouvre et fonctionne sans réseau | NFR-OFF-01 | À coder, App : il faut un service worker |
| R-LOC-31 | Les compteurs d'usage ne contiennent aucun contenu et ne partent qu'avec une migration confirmée | NFR-CONF-02 | À coder, App |

La Content-Security-Policy de l'app interdit les envois vers un autre site. Elle n'interdit pas les appels à
l'API, servie par la même origine : seul un test tient R-LOC-03, le parcours qui observe les requêtes de l'accueil.

## Données du navigateur

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-01-04 | Les données survivent à la fermeture du navigateur. Dès l'entrée en mode local, l'app demande au navigateur de les conserver. S'il refuse, elles sont gardées au mieux et un bandeau le dit | UC-01, NFR-OFF-02 | À coder, App |
| RB-01-05 | La place disponible dépend du navigateur, de l'ordre de 50 à 100 Mo en pratique. Ce n'est pas une règle du produit | UC-01 | À coder, App |
| RB-01-12 | Une première visite et des données perdues ont deux messages différents | UC-01 A3 | À coder, App |
| RB-01-13 | Quand le stockage est plein, l'app propose de migrer vers un compte | UC-01 E1 | À coder, App |
| R-LOC-05 | La garantie de conservation est vérifiée à chaque entrée, pas seulement la première fois : elle peut disparaître | NFR-OFF-03 | À coder, App |
| R-LOC-06 | Un témoin « déjà venu », sans contenu ni secret, vit hors de la base des espaces. Il est retiré quand la migration n'a plus rien laissé sur l'appareil : l'absence d'espaces n'est alors pas une perte | RB-01-12, R-LOC-37 | À coder, App |
| R-LOC-07 | Un enregistrement refusé ne laisse rien à moitié écrit : l'existant reste intact | NFR-OFF-03 | À coder, App |
| R-LOC-08 | Un document a un titre non vide. Un titre sans bloc suffit (R-LIB-01). Deux blocs n'ont jamais la même position | Domaine | À coder, App |
| R-LOC-09 | Le navigateur ne refuse jamais ce que le serveur accepterait. Un contrôle plus strict est un défaut à retirer. Seule exception, annoncée à l'écran : l'image (R-LOC-33) | Domaine | À coder, App |
| R-LOC-12 | Chaque version du stockage vient avec sa procédure de mise à jour, et un test qui part de la version précédente | NFR-OFF-02 | À coder, App |

**Limite de R-LOC-06.** Un navigateur qui manque de place, ou une personne qui vide les données du site,
efface le plus souvent tout ensemble : les espaces et le témoin. L'app voit alors une première visite. Elle
reconnaît la perte seulement quand le témoin a survécu. L'accueil garde donc un lien discret pour qui ne
retrouve plus ses données.

**R-LOC-09 va dans un seul sens.** Le navigateur peut accepter ce que le serveur refusera : la revalidation à
l'import est le filet. Aucun outil ne compare les règles TypeScript et C#. C'est une discipline de revue.

## Sécurité et confidentialité

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-01-14 | Deux bandeaux séparés, non bloquants, jamais fusionnés. Durabilité : affiché si la conservation n'est pas garantie. Confidentialité : toujours affiché. Chacun propose de créer un compte | UC-01, NFR-CONF-04 | À coder, App |
| R-LOC-10 | Le contenu d'un bloc est un arbre de nœuds dont les types forment une liste fermée, jamais du HTML. L'app construit les éléments et n'injecte aucune chaîne de balises. Un type inconnu est refusé, des deux côtés | UC-01 | À coder, App et serveur |
| R-LOC-11 | Les données ne sont pas chiffrées dans le navigateur. La limite est admise au MVP, et annoncée par le bandeau de confidentialité | NFR-CONF-04 | À coder, App |
| R-LOC-13 | Aucun script en ligne ou venu d'un autre site ne s'exécute dans l'app | UC-01 | Template : `src/Web/apps/App/nginx.conf`, vérifié par `WebAppTests` |

Pourquoi ne pas chiffrer : sans compte, aucun secret ne peut servir de clé. Une clé tirée des
caractéristiques de l'appareil serait la même pour toute personne qui l'utilise.

## Vers un compte

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-01-06 | Partager (UC-08) et accueillir des joueurs (UC-09) demandent au moins un compte gratuit | UC-01 | À coder, App |
| RB-01-07 | Ces fonctions sont visibles et désactivées, jamais cachées | UC-01 | À coder, App |
| RB-01-08 | Chacune porte une invite à créer un compte | UC-01 | À coder, App |
| RB-01-10 | On peut créer un compte depuis n'importe quelle page | UC-01 | À coder, App |
| R-LOC-30 | L'application ne demande aucune adresse de contact en mode local. Les personnes à interroger se trouvent par le [plan de recrutement](../../../conception/decouverte/plan-de-recrutement.md) | [Matrice](../../../conception/vision/matrice-de-priorites.md#instrumentation-de-validation-du-mvp), décision de décembre 2026 | À coder, App |

## Export

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-01-16 | Tout espace s'exporte, avec ou sans compte, par son propriétaire. Le fichier est à lui. Les documents `PLAYER_PRIVATE` d'autrui n'y sont pas (RB-06-25) | UC-01 A4 | À coder, App et serveur |
| RB-01-17 | Le format est ouvert, documenté et lisible sans Haversack | UC-01 A4 | À coder, App et serveur |
| R-LOC-14 | L'export contient tout l'espace, y compris une session en cours et la configuration de la vue session. La migration emploie le même format, mais ne reprend pas ces deux éléments. Sans compte, c'est un fichier JSON. En ligne, c'est un ZIP : le même JSON et les images des documents exportés ; les documents en corbeille n'y sont pas | US-01-07, décision de décembre 2026 | À coder, App et serveur |

## Migration : confirmer

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-01-09 | Créer un compte depuis le mode local ouvre la migration. Elle ne démarre qu'après une confirmation explicite. RB-10-04 en donne le détail | UC-01 A1 | À coder, App et serveur |
| RB-10-04 | L'app montre les espaces trouvés : titre, volume, date de dernière modification, et historique de session (sessions terminées, notes, épinglés, résumés). Elle signale toute session en cours. Le serveur refuse tout import sans la confirmation, quel que soit l'outil qui l'appelle | UC-10 | À coder, App et serveur |
| RB-10-09 | Un compte créé avec Google suit exactement la même confirmation | UC-10 | À coder, App |
| R-LOC-15 | La migration se lance à la création du compte, ou plus tard depuis le tableau de bord ou le profil. Jamais toute seule | UC-10, décision de décembre 2026 | À coder, App |
| R-LOC-16 | Une seule confirmation vaut pour tous les espaces choisis. Chacun se décoche. Un espace dont une session est `LIVE` ne peut pas être choisi tant qu'elle n'est pas terminée | UC-10 | À coder, App |
| R-LOC-19 | Le serveur applique les limites du compte : 3 espaces partagés actifs. Un espace actif de trop est refusé et reste sur l'appareil. L'espace personnel et les espaces archivés ne comptent pas dans les trois | UC-10, RB-02-10, RB-02-19 | À coder, serveur |

**Ce que la confirmation protège.** Sur un poste partagé, une personne pourrait importer sans y penser le
travail d'une autre. Voir les titres et les dates l'évite. Ce n'est pas une preuve d'appartenance : des
données créées sans compte n'ont pas de propriétaire, et une signature faite dans le navigateur serait
falsifiable. Une personne devant le poste peut toujours confirmer l'import de données qui ne sont pas à elle.

## Migration : importer

| Règle | Énoncé | Source | État |
|---|---|---|---|
| R-LOC-17 | Un espace est importé en entier, dans une transaction, ou refusé en entier. Le sort d'un espace ne change pas celui des autres | UC-10 | À coder, serveur |
| R-LOC-18 | Tout l'historique de session suit : sessions terminées ou archivées, notes, épinglés, résumés. La configuration de la vue session n'est pas reprise et se refait | UC-10 | À coder, serveur |
| R-LOC-20 | Le contenu reçu n'a aucune autorité. Le serveur attribue les identifiants, le propriétaire, l'auteur et les dates de création et de modification. Les identifiants locaux ne servent qu'à relier les éléments entre eux, et la date locale d'une note qu'à l'ordre (R-LOC-40) | Domaine | À coder, serveur |
| R-LOC-21 | L'import passe par les mêmes objets du domaine qu'une saisie ordinaire. Aucun contrôle n'est écrit deux fois | Domaine | À coder, serveur |
| R-LOC-22 | L'espace personnel local se verse dans celui du compte, qui existe déjà : un compte n'en a jamais deux | Domaine | À coder, serveur |
| R-LOC-23 | Un type de document est désigné par son nom technique. Un type que le serveur ne connaît pas fait refuser l'espace | Domaine | À coder, serveur |
| R-LOC-24 | Le format porte une version. Une version absente, inconnue ou trop ancienne est refusée | Domaine | À coder, serveur |
| R-LOC-25 | Une référence vers un élément absent fait refuser l'espace : rien n'est importé à moitié | UC-10 | À coder, serveur |
| R-LOC-26 | Relancer une migration ne crée jamais de doublon. Cela vaut par compte | UC-10 E5 | À coder, serveur ; en partie [Idempotency-Key](../../architecture/api-http.md#idempotency-key) |

## Migration : après

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-01-11 | Si un espace est refusé, ses données locales restent intactes et un rapport dit pourquoi. Les espaces acceptés sont en ligne | UC-01, UC-10 E5 | À coder, App et serveur |
| R-LOC-27 | Aucune donnée locale n'est effacée avant que le serveur ait confirmé l'import de son espace | UC-10 E5 | À coder, App |
| R-LOC-28 | Une migration refusée, coupée ou remise à plus tard se reprend. D'ici là, un espace local en attente s'ouvre encore, marqué « sur cet appareil ». Il est en lecture seule tant que la réponse à un envoi n'est pas connue | UC-10 E5 | À coder, App |
| R-LOC-29 | Le rapport donne toutes les raisons d'un refus en une fois, en mots simples | UC-10 E5 | À coder, serveur |
| R-LOC-32 | La migration va du navigateur vers le compte, en un passage. Rien ne redescend, rien n'est fusionné ni synchronisé | UC-01 | À coder, App |

Raisons de refus d'un espace :

| Raison | Ce que le MJ peut faire |
|---|---|
| Une session est en cours | La terminer, puis réessayer |
| Limite du compte atteinte | Archiver ou supprimer un espace en ligne, ou garder celui-ci sur l'appareil |
| Espace de plus de 30 Mio | L'alléger, ou le garder sur l'appareil et l'exporter |
| Propriétés d'un document invalides, ou contenu non reconnu | Corriger le document cité |
| Document de plus de 1 Mio (R-LIB-45) | Le découper en plusieurs documents |
| Type de document inconnu | Changer le type |
| Référence vers un élément absent | Retirer le lien |
| Version du format non reconnue | Recharger l'application, puis réessayer |
| Campagne ou one-shot déjà importé, mais modifié depuis sur l'appareil | L'exporter, ou l'importer comme un nouvel espace |
| Espace personnel déjà importé, mais modifié depuis sur l'appareil | L'exporter, ou le verser dans un dossier à part (R-LOC-41) |
| Déjà importé, mais l'espace n'existe plus en ligne ou y est en corbeille | L'exporter, ou l'importer comme un nouvel espace |

## Autres règles

| Règle | Énoncé | Source | État |
|---|---|---|---|
| R-LOC-33 | Le mode local n'accepte pas d'image. L'éditeur le dit et propose de créer un compte | Décision de décembre 2026 | À coder, App |
| R-LOC-34 | Supprimer un document ou un espace en mode local l'efface aussitôt, sans corbeille. L'écran le dit et demande de confirmer | Décision de décembre 2026 | À coder, App |
| R-LOC-35 | Un espace importé pèse 30 Mio au plus. Un espace plus lourd est refusé et reste sur l'appareil ; il s'exporte toujours | Décision de décembre 2026 | À coder, serveur |
| R-LOC-36 | Deux documents de même titre s'importent tous les deux, sans changer leur titre (R-LIB-59) | Décision de décembre 2026 | À coder, serveur |
| R-LOC-37 | Dès que le serveur confirme un espace, sa copie locale est effacée : toute personne qui utilise l'appareil pourrait la lire. L'écran l'annonce avant la confirmation et propose d'exporter. Seule exception : R-LOC-39 | Décision de décembre 2026 | À coder, App |
| R-LOC-38 | Un espace archivé sur l'appareil arrive archivé et ne compte pas dans la limite (RB-02-13). Dans la liste des espaces trouvés, il porte « archivé » et reste coché, même sans place libre | Décision de décembre 2026 | À coder, App et serveur |
| R-LOC-39 | Le registre des imports note l'empreinte du contenu importé. Si le contenu local a changé depuis, ou si l'espace importé n'existe plus en ligne, relancer la migration n'est pas un succès : l'app garde la copie locale et le dit au MJ, qui peut l'exporter ou l'importer comme un nouvel espace. Un espace en corbeille en ligne est traité comme absent. Pour l'espace personnel modifié, voir R-LOC-41 | Décision de décembre 2026 | À coder, App et serveur |
| R-LOC-40 | À l'import, la date locale d'une note de session est gardée sur le lien entre la session et sa note. Elle ne sert qu'à ranger les notes dans l'ordre : la date de création du document reste celle du serveur | Décision de décembre 2026 | À coder, serveur |
| R-LOC-41 | Un espace personnel modifié après son import se verse dans un nouveau dossier de l'espace personnel du compte, nommé `Import du <date>`. Rien de ce qui est déjà en ligne n'est écrasé | Décision de décembre 2026 | À coder, App et serveur |
| R-LOC-42 | L'import crée l'espace et ses dossiers dans une seule transaction. La réaction à « espace créé » n'ajoute aucun dossier à un espace importé | Décision de décembre 2026 | À coder, serveur |
