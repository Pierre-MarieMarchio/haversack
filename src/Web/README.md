# Web workspace

The pnpm workspace holding every web app under `apps/` and every internal package under `packages/`,
with one lockfile. pnpm is the version `package.json` pins in `packageManager`, which Corepack runs;
Node is the version in `.node-version`, which every app's image runs too, as
[supply chain](../../docs/guides/build-et-ci.md#chaîne-dapprovisionnement) says. Nothing in the .NET build needs
either.

## Commands

From this folder:

```bash
npm install --global corepack   # once per machine
corepack enable                 # once per machine
pnpm install --frozen-lockfile
pnpm lint
pnpm test
pnpm build
pnpm api                 # regenerate packages/api-client from the API's OpenAPI document
pnpm --filter "*browser-smoke" smoke   # drive every app in Chromium; needs the stack, as below
```

`bootstrap` creates each framework app that still holds its scaffold.json, with its framework's
official CLI, then installs and runs `pnpm api`; `dotnet cleanarch add web-app --name <App>` at the
project root does the same for one app.

## Lint

`packages/eslint-config` holds the lint rules of the workspace's own packages, those
`dotnet new cleanarch-webpackage` adds among them, and `pnpm lint` runs them. The Angular apps and `ui`
take theirs from `@haversack/eslint-config/angular`, which adds angular-eslint, the folder boundaries of
[the front's architecture](../../docs/architecture/front.md) and what `ui` may not import; a new app takes
it by its own `eslint.config.mjs`. `stylelint.config.js` refuses a colour, a text size or a spacing written
outside `tokens`, in every app and package. The rules are typescript-eslint's type-checked ones and one rule of
`eslint-plugin-sonarjs`, `sonarjs/cognitive-complexity`, which fails on a function whose cognitive
complexity is over 15. It is the measure of Sonar's S3776 for C#, with the same ceiling: each break
in the linear flow costs, more when nested, and length costs nothing, so a function that nests deeply
is split while a long flat one stays whole. A finding is fixed in the code, never silenced.

## The browser smoke

`packages/browser-smoke` drives every app `cleanarch.json` records in Chromium, against the running
Compose stack: its page loads, the browser reports no Content-Security-Policy violation, console
error or uncaught exception, and a call through its `/api/` relay reaches the API. It finds each
app's port from `WEB_<APP>_HOST_PORT` in the environment, then in `.env`, then in `.env.example`
(`SMOKE_ENV_FILE` names another file), so a new app needs no edit. `dotnet cleanarch end-to-end`
runs it after the end-to-end suite. `pnpm test` runs only the unit tests of how the apps are found.

Chromium comes apart from `pnpm install`; install it once per machine, adding `--with-deps` on a
Linux that lacks the system libraries:

```bash
pnpm --filter "*browser-smoke" exec playwright install --only-shell chromium
```

## The browser journeys

`packages/browser-journeys` plays acceptance criteria in Chromium against the Compose stack. Each
test that asks for the `account` fixture gets an account of its own, signed up through the App's
relay, and each screen a journey visits goes through axe in both themes.
`dotnet cleanarch journeys` starts the stack with the sign-in rate limit raised, runs the
end-to-end suite and the smoke, then the journeys, and removes the stack.

## Adding an app or a package

At the project root, `@haversack` being this workspace's scope:

```bash
dotnet cleanarch add web-app --name BackOffice --framework vite-react --audience admin
dotnet cleanarch add web-package --name tokens
```

Each runs `dotnet new cleanarch-webapp` or `dotnet new cleanarch-webpackage` with the options
`cleanarch.json` records. For an app, it first makes the lines that join it to the project, its
`include:` line in `docker-compose.yml` and its port in `.env.example` among them, leaving those in
place already; then it records the app or the package in `cleanarch.json`, with the values the app
was given, and creates a framework app with its framework's official CLI. After a `dotnet new` of
its own, the same command with the item's name completes it.
