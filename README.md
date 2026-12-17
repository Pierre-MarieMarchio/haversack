# Haversack

## What it is

Haversack helps a game master prepare a role-playing game, run it at the table, and show the players what they
choose. It is not a virtual tabletop: no battle map, no dice, no rules of any game system.
[The vision](conception/vision/vision.md) says which problem it solves and for whom.

### Where it stands

The conception is written and the base runs: accounts, files, e-mail and the two web apps the template brings.
**No feature of the product is coded yet.** Each page under `docs/features/` says what is coded and what is not.

### Picking it up

The product pages are in French. Read them in this order:

| Question | Page |
|---|---|
| Why does it exist, and for whom? | [The vision](conception/vision/vision.md), then [the personas](conception/decouverte/personas/README.md) |
| What is in the first version, and what waits? | [The priorities](conception/vision/matrice-de-priorites.md) |
| What do I do next? | [The board](https://github.com/users/Pierre-MarieMarchio/projects/7) for what each ticket asks and where it stands, and [how tickets move](CONTRIBUTING.md#project-management) |
| What must a feature do, and how do I know it works? | Its folder in [the features](docs/features/index.md): `besoin.md`, `regles.md`, `acceptation.md`, `domaine.md`, `ecrans.md` |
| How do I design a feature, or change one, before coding it? | [Designing a feature](docs/guides/concevoir-une-feature.md): from the idea to a ticket ready to code |
| What does a screen look like? | [The mockups](conception/ux/maquettes/README.md) |
| Why was it decided this way? | [The product choices](conception/decisions-produit.md) and [the decisions](docs/decisions/README.md) |
| What could go wrong, and what is still open? | [The risks](docs/reference/dossier-projet/note-de-cadrage.md), [the technical questions](docs/reference/dossier-projet/specifications-techniques.md), and « À décider » in each feature's pages |
| What does this word mean? | [The glossary](docs/reference/glossaire.md) |

### How it is built

This project is a .NET 10 HTTP API on Clean Architecture, with PostgreSQL through EF Core, a problem
document on every failure, and settings validated at start.
Callers sign in with local accounts: rotating refresh tokens, two-factor and passkeys.
This project's code lives in four layers under `src/`, mirrored under `tests/`;
[project layout](docs/reference/organisation-du-projet.md) says where a file goes.
The web apps live in the pnpm workspace `src/Web`.
[The overview](docs/prise-en-main/vue-d-ensemble.md) lists what it contains and the options it was
generated with.

## Run it

You need the .NET SDK `global.json` pins and Docker with Compose v2.
The web workspace also needs Node.js and pnpm (`npm install --global corepack`, then `corepack enable`).

```bash
dotnet tool restore                     # once per clone, online
dotnet cleanarch bootstrap              # once per clone, online; it leaves nothing to commit
cp .env.example .env
docker compose up -d --build --wait
```

| Service | Address |
|---|---|
| API | <http://localhost:8080> |
| Scalar, the OpenAPI UI | <http://localhost:8080/scalar/v1> |
| Mailpit | <http://localhost:8025> |
| Web app, App | <http://localhost:4200> |
| Public site, Landing | <http://localhost:8082> |

[First run](docs/prise-en-main/premier-lancement.md) continues from there: running on the host, a first call
to the API, the tests and a first feature.

## Everyday commands

```bash
dotnet cleanarch test --no-integration   # the tests that need no Docker
dotnet cleanarch verify                  # the whole gate, Docker needed
dotnet cleanarch help                    # every command and its options
dotnet cleanarch verify --help           # one command alone
docker compose down                      # stop the stack
```

## Documentation

- [The documentation index](docs/README.md): every page, by what you are doing.
- [AGENTS.md](AGENTS.md): how to work in this repository, for people and coding agents alike: the
  commands, where code goes, what done means.
- [CONTRIBUTING.md](CONTRIBUTING.md): the pull request rules, and where each rule of this project lives.
- [SECURITY.md](SECURITY.md): what this project protects, and what a deployment must still do.

## Licence

The source is available to read, not open source: all rights are reserved. You may read it, and run it on your own
machine to study or assess it; anything else needs the author's written permission. [LICENSE](LICENSE) holds the terms.
