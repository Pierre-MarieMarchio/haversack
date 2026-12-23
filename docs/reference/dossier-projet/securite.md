---
type: reference
title: Sécurité
description: Les biens à protéger, les menaces, les cas d'abus, les protections faites et prévues, et les limites connues de la sécurité du produit.
---

# Sécurité

[SECURITY.md](../../../SECURITY.md) fait foi sur ce que le socle protège et sur ce que le déploiement doit
encore faire. Cette page ajoute les menaces propres à Haversack.

**Fait** : le code du socle existe, avec ses tests. **Prévu** : décidé, à écrire avec les features.

## Périmètre et biens à protéger

Il y a deux régimes. En **mode local**, les données sont dans le navigateur, sans compte ni serveur. **En
ligne**, elles sont sur le serveur, derrière un accès. Les deux se croisent une seule fois : à la migration.

| Bien | Pourquoi il compte |
|---|---|
| Le compte et ses moyens de connexion | Il ouvre tous les espaces de la personne |
| Ce que le MJ garde secret | Le révéler aux joueurs est le pire échec du produit |
| Les documents privés d'un joueur, après le MVP | Seul leur auteur les lit, pas même le MJ |
| Le nom et l'accès d'un invité | Donnée personnelle d'une personne sans compte |
| Le contenu qui décrit de vraies personnes | Un MJ peut écrire sur ses joueurs |
| Les données locales | Aucune copie n'existe ailleurs |

## Flux de données et frontières de confiance

Chaque cadre est une zone de confiance. Un contrôle a lieu à chaque passage d'un cadre à l'autre.

```mermaid
flowchart LR
    subgraph NAV["Navigateur du MJ"]
        APP["App"]
        IDB[("Stockage local<br/>non chiffré")]
        APP <--> IDB
    end
    subgraph INV["Navigateur d'un joueur"]
        PLAYER["Surface du joueur"]
    end
    subgraph EXT["Services tiers"]
        GOOGLE["Google"]
        MAIL["Relais d'e-mail"]
    end
    subgraph SRV["Serveur"]
        PROXY["Relais HTTPS"]
        API["API<br/>droits et règles"]
        RT["Canal en direct<br/>signal seul"]
        PROXY --> API
        PROXY --> RT
        API --> RT
    end
    subgraph DATA["Données"]
        DB[("PostgreSQL")]
        OBJ[("Fichiers")]
    end
    APP -->|"S1, S3 requêtes"| PROXY
    APP -->|"S6 import confirmé"| PROXY
    APP -->|"S2 connexion"| GOOGLE
    PLAYER -->|"S3 lecture"| PROXY
    RT -.->|"S4 signal"| PLAYER
    RT -.->|"S4 signal"| APP
    API -->|"S2 vérification"| GOOGLE
    API --> MAIL
    API --> DB
    API --> OBJ
```

## Surfaces d'attaque

| Surface | Ce qu'un attaquant vise |
|---|---|
| S1, inscription et connexion | Entrer dans un compte, ou savoir s'il existe |
| S2, connexion Google | Lier son compte Google au compte d'autrui |
| S3, API | Lire ou modifier ce qui n'est pas à lui |
| S4, canal en direct | Écouter sans droit, ou après la perte de son droit |
| S5, stockage local | Lire les données sur un appareil partagé |
| S6, migration | Importer des données falsifiées, ou celles d'autrui |
| S7, réimport d'un fichier | Le même risque. Cette fonction vient après le MVP |
| S8, mesure d'usage | Apprendre ce que fait une personne |
| S9, effacement | Faire supprimer un compte, ou retrouver des données effacées |

## Menaces par type

Le classement suit la méthode STRIDE. « — » : pas de menace notable retenue.

| Surface | Usurpation | Altération | Répudiation | Divulgation | Blocage | Élévation |
|---|---|---|---|---|---|---|
| S1 | Mot de passe volé ou deviné | — | Nier une connexion | Adresse révélée | Verrouiller le compte d'autrui | Jeton falsifié |
| S2 | Adresse non prouvée par le fournisseur | Réponse rejouée | — | Adresse révélée | Fournisseur indisponible | Liaison au compte d'autrui |
| S3 | Session volée | Champ d'autorité falsifié | Nier un partage | Contenu caché, existence révélée | Requêtes en masse | Joueur qui agit en MJ |
| S4 | Lien ou cookie d'invité volé | — | — | Signal reçu après révocation | Connexions en masse | Invité hors de sa session |
| S5 | Autre personne devant l'écran | Données modifiées sur place | — | Lecture directe | Navigateur qui efface | Script injecté |
| S6 | Import des données d'autrui | Auteur ou propriétaire falsifié | — | — | Import énorme | Contenu actif dans un bloc |
| S8 | — | Compteurs faussés | — | Contenu dans une mesure | — | — |
| S9 | Suppression par un tiers | Effacement incomplet | Contester l'effacement | Donnée gardée en sauvegarde | — | — |

## Cas d'abus et réponses

| Cas d'abus | Réponse | État |
|---|---|---|
| Un joueur change l'identifiant dans une requête | L'accès et la visibilité sont dans la requête à la base. Réponse `404` ([accès aux espaces](../../architecture/acces-aux-espaces.md)) | Fait pour la lecture d'un espace et de ses dossiers, la création, la lecture, la liste et l'enregistrement du contenu des documents ; la visibilité et le reste sont prévus |
| Un joueur découvre qu'un document caché existe | Un lien caché est absent, les totaux l'ignorent ([listes](../../architecture/acces-aux-espaces.md#les-listes)) | Prévu |
| Un invité transmet son lien à toute la table voisine | Le MJ voit chaque accès et peut en révoquer un seul, fermer le lien ou limiter ses utilisations ([règles](../../features/espaces/regles.md#accès-invité)) | Prévu |
| Quelqu'un récupère un jeton dans une adresse ou un journal | Invité et canal en direct : un cookie `HttpOnly` chacun, réservé à son usage. Le serveur ne garde que l'empreinte du jeton d'un invité ([accès](../../architecture/acces-aux-espaces.md)). Aucun jeton du canal dans l'adresse ([temps réel](../../architecture/temps-reel.md#le-jeton-et-le-navigateur)) | Prévu |
| Un autre site ouvre le canal avec le cookie de la personne | Le serveur contrôle l'origine de chaque ouverture | Prévu |
| Un autre site écrit avec le cookie d'un invité | Cookie `SameSite=Lax`, et origine vérifiée à chaque écriture | Prévu |
| Un joueur garde l'adresse d'une image après le retrait du partage | L'image passe par le document : le droit est vérifié à chaque demande | Prévu |
| Un robot essaie des liens d'invitation | Jeton impossible à deviner, limite de débit, réponse unique | Prévu |
| Un membre retiré garde une page ouverte | Le droit est relu à chaque envoi et à chaque lecture ([temps réel](../../architecture/temps-reel.md#la-fermeture)) | Prévu |
| Un attaquant s'inscrit avec l'adresse d'autrui | Le compte naît après la preuve de l'adresse ([inscription](../../features/comptes.md#inscription-et-confirmation-de-ladresse-e-mail)) | Fait |
| Un attaquant vole un jeton de rafraîchissement | Rotation ; un rejeu termine toutes les sessions ([jetons](../../features/authentification.md#jetons-daccès-et-de-rafraîchissement)) | Fait |
| Un collègue ouvre l'appareil du MJ | Bandeau de confidentialité, invite à créer un compte. Pas de chiffrement | Prévu, limite admise |
| Une personne importe le travail d'une autre sur un poste partagé | Titres et dates montrés, confirmation exigée aussi par le serveur ([règles](../../features/mode-local/regles.md#migration--confirmer)) | Prévu. Ce n'est pas une preuve d'appartenance |
| Un fichier de migration prétend venir d'un autre auteur | Le serveur attribue auteur, propriétaire et identifiants | Prévu |
| Un document contient un script | Arbre de nœuds d'une liste fermée, jamais de HTML, contrôlé des deux côtés ; politique du navigateur stricte | Fait : le serveur contrôle à l'écriture, l'App à la lecture et au collage, et la politique du navigateur |
| Quelqu'un supprime le compte d'une session laissée ouverte | Preuve d'identité juste avant ([règles](../../features/comptes/regles.md#suppression-du-compte)) | Fait |

## OWASP Top 10

Catégories de l'édition 2021.

| Catégorie | Ce qui est fait | Ce qui reste |
|---|---|---|
| A01 Contrôle d'accès | Refus par défaut ; propriétaire dans la requête ([ADR 0004](../../decisions/0004-la-propriete-est-dans-la-requete.md)) | L'accès par espace, la visibilité, les rôles |
| A02 Cryptographie | Jetons de rafraîchissement hachés, mots de passe hachés par ASP.NET Core Identity, secrets hors du dépôt | HTTPS au déploiement ; chiffrement des disques avec l'hébergeur ; un certificat (`DataProtection:CertificatePath`), sans lequel les clés qui signent les liens de réinitialisation sont en clair dans la base ([détail](../../guides/deploiement.md#le-trousseau-au-repos)) |
| A03 Injection | Requêtes paramétrées ; politique qui refuse les scripts en ligne ; liste fermée des nœuds à l'écriture d'un document ; lecture des blocs sans HTML injecté, dans l'App | — |
| A04 Conception | Menaces décrites ici ; frontières vérifiées par des tests | Revoir cette page à chaque nouvelle surface |
| A05 Configuration | En-têtes, CORS fermé, réglage invalide qui arrête le démarrage | [Liste avant la mise en ligne](../../guides/deploiement.md#avant-la-mise-en-service) |
| A06 Composants vulnérables | Dépendances figées et auditées à chaque construction | Suivre les alertes |
| A07 Authentification | Politique de mot de passe, verrouillage, second facteur, passkeys, sessions révocables | Refus des mots de passe connus comme volés |
| A08 Intégrité | Versions figées, audit | Format de migration versionné et revalidé |
| A09 Journaux et alertes | [Journal de sécurité](../../features/comptes.md#le-journal-de-sécurité), journaux sans secret | Alertes et procédure de réponse |
| A10 Requêtes vers l'intérieur | — | Aucune fonction ne va chercher une adresse fournie par une personne. À revoir si une telle fonction arrive |

## Comptes et sessions

Ce tableau dit ce que fait le code. Les valeurs sont dans [la configuration](../configuration.md).

| Sujet | Comportement fait |
|---|---|
| Jeton d'accès | 15 minutes, signé par une clé symétrique, comparé à chaque requête à l'état du compte et de la session |
| Jeton de rafraîchissement | 7 jours, prolongés à chaque usage, dans un cookie que le script ne lit pas |
| Mot de passe | 12 caractères au moins, 4 différents, règles de composition actives |
| Échecs de connexion | 5 échecs verrouillent le compte 15 minutes |
| Débit par adresse | 300 requêtes par minute, 10 sur les routes de connexion, 60 ouvertures de lien d'invitation (R-SPA-20, à coder), comptées par instance |
| Code d'inscription | 8 chiffres, 15 minutes, 5 essais |

Décidé, pas encore dans le code :

- **Une connexion inutilisée finit après 14 jours** (`LifetimeInDays`), au lieu de 7 : un MJ qui joue chaque semaine
  reste connecté.
- **Une connexion dure 30 jours au plus** depuis son début, même utilisée. Le réglage existe
  (`MaximumSessionLifetimeInDays`), sans valeur par défaut : une session utilisée chaque semaine ne finit donc jamais
  aujourd'hui. Cette borne limite l'usage d'un jeton volé.
- **Le hachage reste celui d'ASP.NET Core Identity** (PBKDF2), sans dépendance de plus. Le nombre de tours augmente
  selon la recommandation OWASP, à vérifier au moment de coder. Argon2id résiste mieux, mais demande une
  bibliothèque externe.
- **Un mot de passe a 12 caractères au moins, sans règle de composition.** Le socle active ces règles ; elles seront
  retirées. Le NIST (SP 800-63B) les déconseille, car elles rendent les mots de passe plus prévisibles.

À régler : le lien de réinitialisation vaut 15 minutes pour Haversack, contre une heure par défaut.

## Chaînes à ne pas casser

1. **Partage** : le droit est vérifié, le changement enregistré, puis le signal part. Le signal ne dit pas ce
   qui a changé ; chaque lecteur relit avec ses propres droits.
2. **Migration** : valider, contrôler le contenu, puis écrire, dans une transaction par espace.
3. **Effacement** : supprimer le compte, puis les données de chaque feature. Un balayage régulier rattrape
   un événement perdu ([décision](../../decisions/0002-les-evenements-apres-le-commit-sans-outbox.md)).
4. **Mesure d'usage** : compter sans contenu, garder sur l'appareil, n'envoyer qu'avec une migration
   confirmée.

## Dettes connues

| Dette | Effet | Suite |
|---|---|---|
| Données locales non chiffrées | Lisibles sur l'appareil | Admis : sans compte, aucun secret ne peut servir de clé |
| Mots de passe déjà volés ailleurs | Acceptés s'ils respectent les règles | Après le MVP |
| Essais répartis sur beaucoup d'adresses | Ni le verrouillage ni la limite ne les voient | [Lacune du socle](../../../SECURITY.md#known-gaps) |
| Verrouillage utilisé contre une personne | Son compte reste fermé | Lacune du socle |
| Journal de sécurité modifiable par l'application | Il ne prouve rien contre elle | Lacune du socle |
| Aucune sauvegarde fournie | Perte possible de toutes les données | À mettre en place avant le passage chez OVH et avant la cohorte pilote, gardées 30 jours |
| Adresse de signalement d'une faille | [La section prévue](../../../SECURITY.md#reporting-a-vulnerability) est vide | À remplir avant l'ouverture |
| Violation de données | Aucune procédure. Le RGPD demande une notification sous 72 heures dans certains cas | À écrire avant l'ouverture |

## Limites

Cette analyse vient des documents et du code du socle. Aucun test d'intrusion ni audit externe n'a eu lieu.
Certains points ne se vérifient pas par un test automatique : ils sont dans
[les limites de la stratégie de test](strategie-de-test.md#limites). La conformité au droit dépend de
[la validation juridique](rgpd/cadrage-validation-pre-lancement-eu.md).
