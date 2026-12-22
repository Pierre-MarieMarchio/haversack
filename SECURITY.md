# Security

What this project protects, what a deployment must still do, and the gaps it knows of. A control
listed under [Before you deploy](#before-you-deploy) is not a suggestion: it is a hole until you close
it.

## Reporting a vulnerability

Replace this section before the first deployment. State the address you monitor for reports, how
soon you acknowledge one, what a reporter may expect after that, and whether you offer a safe harbour.
Until it is replaced, a reporter has no private channel to use.

## What this project protects

Each row links to the page that describes it.

| Protection | Where it is described |
|---|---|
| Default-deny authorisation: an endpoint is protected unless it opts out, and an unknown route answers `401` to an anonymous caller | [Request pipeline › Authorisation](docs/architecture/pipeline-des-requetes.md#autorisation) |
| Another caller's resource answers `404`, never `403`: the owner is in the query | [ADR 0004](docs/decisions/0004-la-propriete-est-dans-la-requete.md) |
| Opaque refresh tokens that rotate on every use; a replay ends every session of the account | [Authentication › Access and refresh tokens](docs/features/authentification.md#jetons-daccès-et-de-rafraîchissement) |
| Sessions an owner can list and end; a credential change ends the others | [Authentication › Sessions](docs/features/authentification.md#sessions) |
| Two-factor sign-in and passkeys | [Authentication › Two-factor](docs/features/authentification.md#second-facteur), [Authentication › Passkeys](docs/features/authentification.md#passkeys) |
| A browser's refresh token in an `HttpOnly`, `SameSite=Strict` cookie, read only beside its header | [Authentication › Browsers](docs/features/authentification.md#navigateurs--le-cookie-du-jeton-de-rafraîchissement) |
| An account exists only once its address proves a code mailed to it; registration and recovery reveal nothing about which addresses exist | [Accounts](docs/features/comptes.md#inscription-et-confirmation-de-ladresse-e-mail) |
| Password policy and lockout | [Authentication › Configure](docs/features/authentification.md#réglages) |
| A security log of sign-ins and credential changes, naming no address | [Accounts › The security log](docs/features/comptes.md#le-journal-de-sécurité) |
| Rate limiting per client address, answering `429` with `Retry-After` | [Request pipeline › Rate limiting](docs/architecture/pipeline-des-requetes.md#limitation-de-débit) |
| An oversized body refused before it is buffered, and logged; a timeout per request | [Request pipeline › Body size and timeouts](docs/architecture/pipeline-des-requetes.md#taille-du-corps-et-délais) |
| Security headers on every response, a default-deny CSP, CORS that allows nothing until told | [Request pipeline › CORS and security headers](docs/architecture/pipeline-des-requetes.md#cors-et-en-têtes-de-sécurité) |
| No exception text reaches a client; every refusal is a problem document with a `code` and a `traceId` | [Request pipeline › Problem details](docs/architecture/pipeline-des-requetes.md#documents-de-problème) |
| Request logs carry a fixed field list: never the `Authorization` header, cookies, the query or the body | [Request pipeline › Request logging](docs/architecture/pipeline-des-requetes.md#log-des-requêtes) |
| Lost updates refused: the row version exposed as `ETag`, checked from `If-Match` | [Persistence model › Concurrency](docs/architecture/modele-de-persistance.md#concurrence) |
| Stored files keyed by a random key, bound to their digest, inspected from their bytes, served through narrow signed grants | [Files › Inspection and scanning](docs/features/fichiers.md#inspection-et-analyse), [Files › Storage](docs/features/fichiers.md#stockage) |
| A setting the host cannot use stops it at start, naming the key | [Deployment › Configuration and secrets](docs/guides/deploiement.md#configuration-et-secrets) |
| Every dependency pinned and audited, NuGet by `NuGetAudit` and the web packages by `pnpm audit`; any known advisory fails the build | [Build and CI › Supply chain](docs/guides/build-et-ci.md#chaîne-dapprovisionnement) |
| An unprivileged image exposing 8080 only | [Deployment › The image](docs/guides/deploiement.md#limage) |

## Before you deploy

Required:

1. **Terminate TLS upstream, enforce HTTPS and send HSTS there.** The API speaks plain HTTP and sends
   no HSTS by design: only the component that terminates TLS knows the domain's commitments.
2. **Configure `ReverseProxy`** on every host that serves HTTP behind a proxy. Until then the host reads
   the proxy's address and scheme as the caller's: every caller shares the proxy's rate-limit window
   and the security log records the proxy. Never enable it with empty trust lists, which ASP.NET Core
   reads as trusting everyone; a host refuses to start that way.
3. **Supply `Jwt:Key`, `ConnectionStrings:Default` and the mail credentials from a secret manager**,
   the key with real entropy, rotated, given only to the hosts that issue sessions.
4. **Set `Cors:AllowedOrigins`** only for a browser that calls the API from another origin, and **narrow `AllowedHosts`** from `*`.
5. **Apply migrations as their own step**, with a principal that holds DDL rights, and give the API's
   runtime user none: [Deployment › Migrations at release](docs/guides/deploiement.md#les-migrations-à-la-release).
6. **Grant the runtime user least privilege**: DML on its own tables, no DDL, no superuser.

Recommended:

- Export the telemetry and alert on it: the `429` and `401` rates show abuse, and the
  `jobs.*.iterations` counters going flat on the instance that runs the jobs show the background work
  has stopped.
- Set a log retention, and check redaction again after adding logging of your own.
- Back up the database and rehearse the restore.
- Put `/health/ready` behind a network policy if the reachability of your database is not public.
- Set `Passkey:ServerDomain` before the first passkey is registered: a passkey belongs to the domain
  it was created under.

## Known gaps

- **Account mails wait in memory**: register, its resend and forgot-password answer before their
  mail leaves, so the relay's round trip stays out of their timing, but a mail still queued when the
  process stops is lost and its caller asks again. Closing it means a durable queue.
- **Nothing bounds distributed credential stuffing.** Lockout is per account and the rate limit per
  address; one password against many accounts from many addresses trips neither.
- **Lockout is itself a denial of service**: with the defaults, five failures lock an account for
  fifteen minutes, so about twenty requests an hour keep a chosen account shut.
- **One symmetric key signs, with no `kid`**: during a rotation the keys of `Jwt:PreviousKeys` only
  validate, until the access-token lifetime has passed
  ([rotating the signing key](docs/guides/remplacer-la-cle-de-signature.md)); a leaked key still ends every
  token signed with it at once, and no single access token can be revoked.
- **A rotation whose response is lost ends every session**, since its retry reads as a replay.
- **On `localhost`, web apps share one refresh-token cookie**, because cookies are not scoped by port.
- **The security log is not tamper-evident**: it lives beside the business data, writable by the same
  user.
- **Domain events are delivered at most once, with no outbox.** A consumer whose effect cannot be
  re-derived later (mail, money, a third party) needs an outbox first:
  [ADR 0002](docs/decisions/0002-les-evenements-apres-le-commit-sans-outbox.md).
- **Nothing alerts when the background jobs stop.** `/health/ready` answers for HTTP only; alert on
  the job heartbeats instead.
- **Idempotency keys expire only where the jobs run.** With the jobs off everywhere, a completed key
  stays replayable and the table grows.
- **Draining on `SIGTERM` is not proved by a test**; only the readiness flip is.
- **A feature added without a deletion policy orphans its rows** when an account goes; the generator
  makes the policy a required choice: [deleting an account](docs/features/comptes.md#supprimer-un-compte).
