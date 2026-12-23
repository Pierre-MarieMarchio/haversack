# Agents

This project is a .NET 10 HTTP API on Clean Architecture whose callers sign in with local accounts.
Your request comes first, then the `AGENTS.md` nearest the file you change, then this one; a folder
holding its own, such as `src/Web`, adds what that folder needs.

## Start here

[The documentation index](docs/README.md) says which page answers which question: open the page
before reading code to find the answer. Before you:

| Do this | Read |
|---|---|
| Add your first type | [the overview](docs/prise-en-main/vue-d-ensemble.md), then [the architecture](docs/architecture/README.md) |
| Start, frame, resume, review or deliver a ticket | [working with agents](docs/guides/travailler-avec-des-agents.md) |
| Design a feature, or change what one must do | [designing a feature](docs/guides/concevoir-une-feature.md) |
| Decide where code goes and how it is written, or reread it | [writing code](docs/guides/ecrire-du-code.md) |
| Code a feature | [adding a feature](docs/guides/ajouter-une-feature.md), [feature shapes](docs/architecture/formes-d-une-feature.md) |
| Touch the front | `src/Web/AGENTS.md`, [the front architecture](docs/architecture/front.md), [the design system](docs/architecture/systeme-de-design.md) |
| Call another feature | [reaching another feature](docs/guides/appeler-une-autre-feature.md) |
| Change the model | [migrations](docs/guides/migrations.md) |
| Add a setting | [adding a setting](docs/guides/ajouter-un-reglage.md) |
| Pick, write or move a ticket | the `/pm` skill in `.claude/skills/pm/`, which runs `dotnet cleanarch pm`, [project management](CONTRIBUTING.md#project-management), [writing a ticket](docs/guides/concevoir-une-feature.md#écrire-un-ticket) |
| Write a test | [the house rules](docs/guides/tester.md#règles-de-la-maison) |
| Ask why a choice was made | [the decisions](docs/decisions/README.md) |

When two sources disagree, the first wins and the other is a defect to fix in the same change: tests
and code, then the ADRs in `docs/decisions/`, then the pages, then the tables in `docs/reference/`.

## Commands

| When | Run |
|---|---|
| Once per clone | `dotnet tool restore`, then `dotnet cleanarch bootstrap`; it leaves nothing to commit |
| While you work, after each slice | `dotnet cleanarch check-change`: the checks of all the change touched, none of which needs Docker |
| For the .NET part alone | `dotnet cleanarch check`: format, build and tests; it reads neither `src/Web` nor the docs indexes |
| Over the whole tree, without Docker | `dotnet cleanarch test --no-integration` |
| After creating or moving a file | `dotnet cleanarch format` |
| After adding a page under `docs/` or changing its frontmatter | `dotnet cleanarch docs-index` |
| After changing the model | `dotnet cleanarch migrations add <Name>` |
| After changing a route or a contract | `dotnet cleanarch openapi`: the reference and all it generates |
| After changing the stack, a mail or a relay | `dotnet cleanarch end-to-end`, with Docker; with a development stack up, `dotnet cleanarch journeys`, which runs it and the journeys beside it |
| Before calling a change done | `dotnet cleanarch verify`, then `dotnet cleanarch coverage`, with Docker |
| Before taking a newer template version | `dotnet cleanarch upgrade-report --keep <folder>`, which writes nothing |
| To read or move the tickets | `dotnet cleanarch pm next`, `status` or `check`; a command that writes, `--dry-run` first |
| Any other command | `dotnet cleanarch help`, `dotnet cleanarch <command> --help`, or [the project tool](docs/reference/cli.md) |

## Generators first

A feature, a field, a use case, a setting or an event comes from its generator, which writes its
tests, its page and every registration; write by hand only what it leaves to you.

```bash
dotnet cleanarch add feature <Features> <Feature> --access owner --deletion delete|anonymise
dotnet cleanarch add feature <Features> <Feature> --access shared --fields "Title:string(120), Budget:decimal>=0"
dotnet cleanarch add field <Features> "Code:string(20)='none', Notes:text?"
dotnet cleanarch add use-case <Features> <UseCase> --kind command|query
dotnet cleanarch add setting <Features> <Section> --keys "MaxItems:int(1..100)=10"
dotnet cleanarch add event <Features> <Event> --consumer <Features>:<Reaction>
dotnet cleanarch remove feature <Features>   # reports; --apply removes it, once committed
```

- `--dry-run` first: it writes everything or nothing, and refuses while a model change awaits a migration.
- Without `--fields`, the fields are `Name` and `Description`: placeholders to rewrite.
- `add use-case` and `add event` need the rich shape; promote a simple feature first.
- In a front app, `ng generate` creates every component, directive, guard or service:
  [the commands](src/Web/AGENTS.md#new-files).
- To change the code it writes: `templates copy`, [the guide](docs/guides/changer-le-code-genere.md).

## Working on a ticket

[Working with agents](docs/guides/travailler-avec-des-agents.md) holds the method; this is what never bends.

- Every change to code has a ticket, and a route chosen by its risk: a small fix, a simple ticket, or a
  risky one. A change to pages alone has neither: it follows
  [changing a feature already written](docs/guides/concevoir-une-feature.md#changer-une-feature-déjà-écrite).
- Outside a small fix, no production code before the framing is written and the owner has approved it:
  `dotnet cleanarch pm gate code` says what it still lacks, and `dotnet cleanarch pm gate pr` what the pull request
  waits for.
- The documentation is the project's long-term memory: read
  [the pages to read](docs/guides/travailler-avec-des-agents.md#les-pages-à-lire) before a question, a brief, an open
  choice, the code or a review, and write a lasting answer back to its page.
- No silent assumption: what would change the model, a contract, a text shown to someone or the scope, if
  it were false, is confirmed by a source or decided by the owner before the code that rests on it.
- The main session orchestrates and writes no production code, test or page: it decides with the owner, frames,
  designs, cuts into slices, keeps the brief, launches the agents and commits. It is objective and critical, separates
  what is verified from what is supposed, says when a request seems wrong, costly or against a rule, and does not
  contradict on principle.
- One agent writes: the `codeur`, one slice at a time, never two at once. The other agents read, measure and judge. A
  fresh agent gets facts and a question, never your conclusion, except the second look, which critiques the brief.
  The reviewer, which wrote none of the change, follows `.claude/skills/review-ticket/SKILL.md` with the ticket number
  and nothing else.
- Each agent's model and effort are in its file in `.claude/agents/`, and [working with agents](docs/guides/travailler-avec-des-agents.md#les-agents) says when each runs and which
  gate waits for its report. Launch an agent without a model or an effort of your own: the call would override the file.
- Stop and ask when `check-change` says so, when the code shows the approved design does not hold, or
  when the work outgrows the brief.
- What you find stays: in the ticket's brief while you work, in the ticket and the pull request
  afterwards, and in a test or a page when it must hold for every ticket. What holds for the project is
  written in the repository, not in a tool's private memory.

## Where code goes

- Domain references nothing; Application, the domain; Infrastructure, the application; Presentation,
  the application, and only a host references the infrastructure modules.
- [Project layout](docs/reference/organisation-du-projet.md): the project, folder and name of each file.
- [Feature shapes](docs/architecture/formes-d-une-feature.md): an aggregate when the feature has rules that
  protect a state, a service otherwise, over its store or only other features' ports; size does not enter into it.
- [Modules and boundaries](docs/architecture/modules-et-frontieres.md): how features meet.
- [HTTP API](docs/architecture/api-http.md): the contract every endpoint offers.
- A registration, an anonymous endpoint, a folder word, a domain event or a project joins a list a
  test reads: [the closed lists](docs/guides/ajouter-une-feature.md#les-listes-fermées-quune-feature-rejoint).

## Changing code

- Before the code, say where each rule of the ticket lives and what each new type answers for, in one
  sentence each: a rule on the state of an object lives in that object, not around it.
- Before calling it done, reread your whole diff against [writing code](docs/guides/ecrire-du-code.md),
  and remove what does not serve. "Nothing to simplify" is a valid outcome; so is "no finding" for a
  reviewer.
- The code reads by itself. A comment says only what the code cannot: a reason, an outside
  constraint, a reference. One that explains what the code does asks for a rename or an extraction.
- Extract an abstraction only once two real cases prove its shape.
- A test that buys a guarantee is seen failing once: break the code, watch it go red, restore it.
- A rule checked by hand becomes a test in `tests/Architecture`; a decision is written down with the
  test that holds it, changed together.

## Never

- Silence a diagnostic with `#pragma`, `<NoWarn>`, a lowered severity or a skipped test: fix the
  code, or ask. [The gate](docs/guides/build-et-ci.md#la-barrière) lists the silences kept.
- Edit by hand what a command writes: `.feature-manifest/`, `code-templates/manifest.json`,
  `docs/<folder>/index.md`, and `cleanarch.json` outside the one step
  [taking a newer template](docs/guides/mettre-a-jour-le-template.md) gives; nor rewrite a migration a
  database has applied.
- Lower `coverage.minimum` to pass: [re-measure it](docs/guides/tester.md#couverture).
- Answer `403` for another caller's record: it answers `404`, the owner being in the query
  ([ADR 0004](docs/decisions/0004-la-propriete-est-dans-la-requete.md)).

## Writing docs

- `docs/` and `conception/` are in French: text, titles, page and folder names. Everything else is in English: code,
  comments, commits, `.github/`, this file and every page outside those two folders. `DocumentationLanguageTests`
  holds it. A ticket is in French, and so are the labels of `ticket.yml`, which become its headings. A code name stays
  as it is: the feature `Spaces` has its page in `docs/features/espaces.md`.
- A generator writes its page and its table rows in English, under the code's name: translate and rename them in the
  same change. [The project tool](docs/reference/cli.md#ce-que-loutil-lit-mot-pour-mot) lists what must stay in English.
- One question per page, in the voice of "this project": no history, no plan vocabulary.
- A page starts from `docs/_page-templates/` with [its frontmatter](docs/README.md#ajouter-une-page),
  then `dotnet cleanarch docs-index` lists it.
- A choice goes on the page it concerns; an ADR only as a last resort, as
  [the criteria](docs/decisions/README.md#quand-en-écrire-un) say.
- Every path in backticks exists; write an illustration as a placeholder (`<Feature>`) or as prose.

## Done means

- `verify`, then `coverage`, pass without overrides. `.github/workflows/ci.yml` and
  `.github/workflows/web.yml` run the same checks on every pull request.
- Without Docker, or when a gate stops on the machine rather than on a test, run what can run
  (`test --no-integration`, the failing step by hand) and say what did not run and why.
- The report names what ran, with its result, and the test that holds each guarantee: a change that
  compiles proves nothing.
- The docs move with the code: a moved file's citations, a new capability's page, a new setting's
  row, a new choice on the page it concerns.
- One concern per change, as [pull requests](CONTRIBUTING.md#pull-requests) asks, on a branch that starts from
  `develop`, as [branches](CONTRIBUTING.md#branches) says.
- No `Co-Authored-By` nor "Generated with" in a commit or pull request. You are a tool, so your commits
  carry the `Assisted-by: <tool>:<model>` trailer that [pull requests](CONTRIBUTING.md#pull-requests)
  recommends; the author answers for every line.

## This project

Written by this project's team: what no page above holds.

- Domain and words: Haversack helps a game master prepare a role-playing game, run it and show the players
  what they choose. Read [the conception](conception/README.md) for why, and
  [the glossary](docs/reference/glossaire.md) before naming anything.
- Systems it talks to: none yet outside the local stack. Planned: Google sign-in, an e-mail relay to choose, and
  OVH as the host ([the deployment view](docs/reference/dossier-projet/dossier-d-architecture.md#déploiement)).
- Tickets: on GitHub only, read with `dotnet cleanarch pm` or `gh`, never `gh api`, which always asks; [the board](https://github.com/users/Pierre-MarieMarchio/projects/7) says
  what is next. A page never copies a ticket.
- Leave alone: `conception/ux/maquettes/support.js`, which is generated and shared by every mockup; and the meaning of
  an identifier (`T`, `UC-`, `US-`, `RB-`, `R-`, `NFR-`), since pages and tests cite it. A retired number is never reused.
- Ask first: a new dependency, a public route, a new kind of personal data, a change to a rule already decided
  ([the decisions](conception/decisions-produit.md)), and anything that leaves the machine: push, pull request, issue, board.
- Departures: access to a space's content comes from the space, not from an owner in the query
  ([ADR 1004](docs/decisions/1004-l-acces-passe-par-l-espace.md)); a guest is known by a cookie of their own, without an
  account ([ADR 1006](docs/decisions/1006-un-invite-n-est-pas-un-compte.md)); the landing page is to become static files
  ([ADR 1007](docs/decisions/1007-angular-pour-les-deux-apps.md)). The first is coded for reading a space and its
  folders, and for creating, reading, listing and writing documents; `SpaceAccessTests` holds that the handler of a use
  case on a space takes `ISpaceAccess`, and the unit test of that handler proves the call. The other two are not coded
  yet.
