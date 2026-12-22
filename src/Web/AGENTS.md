# Agents: the web workspace

What a change under `src/Web` needs beyond [the root AGENTS.md](../../AGENTS.md), which still applies.
Three pages hold the rules of this workspace; read the one you need before the code:

- [the front architecture](../../docs/architecture/front.md): folders, state, data, forms, session, texts,
  and which check holds each rule;
- [the design system](../../docs/architecture/systeme-de-design.md): tokens, the components of `ui`, how
  to restyle or extend one;
- [the web front end](../../docs/features/front-web.md): how the apps run and call the API.

## Commands

From `src/Web`, after `npm install --global corepack`, then `corepack enable`, once per machine:

| When | Command |
|---|---|
| After a clone or a pull | `pnpm install --frozen-lockfile` |
| While you work on one app | `pnpm --filter <app> dev`, `<app>` being the folder's kebab name |
| After a change to the API's routes or bodies | `pnpm api` |
| While you work, and before calling a change done | `pnpm check`: lint, tests and build of the whole workspace, which `dotnet cleanarch check-change` runs with the rest |
| After a change to an app's page, headers or relay | `dotnet cleanarch end-to-end`, which ends with `pnpm --filter "*browser-smoke" smoke` |
| After a change a journey plays, or a new journey | `dotnet cleanarch journeys`: the stack, the end-to-end suite, then `packages/browser-journeys` |

`pnpm api` runs `dotnet cleanarch openapi`, which builds the API and writes the OpenAPI reference,
then writes the schema from it, so it needs the .NET SDK as well as Node; `pnpm api --no-build` reads
the API's last build instead.

## New files

`ng generate` creates every component, directive, guard or service of an app: it names the files as
[the layout](../../docs/architecture/front.md#les-dossiers) asks. Run it from the app's folder, with a path relative to
`<app>/src/app`:

```bash
pnpm exec ng generate component pages/<screen>
pnpm exec ng generate component pages/<screen>/components/<name>
pnpm exec ng generate component features/<subject>/components/<name>
pnpm exec ng generate directive features/<subject>/directives/<name>
pnpm exec ng generate component shared/<brick>
pnpm exec ng generate service core/<subject>/services/<name>
pnpm exec ng generate guard core/<subject>/guards/<name> --functional=true --implements=CanActivate
```

A generated guard declares `route` and `state`, which the lint refuses while unused: drop those it does not read.
Stores, ports, rules and models have no schematic: write them by hand, under their suffix.

## Files not edited by hand

- `src/Web/packages/api-client/src/generated/`: `pnpm api` writes it from the API's OpenAPI document.
  Change the API, run `pnpm api`, commit the result.
- The workspace lockfile: pnpm writes it; commit it with the change that moved it, since CI and every
  image install exactly what it records.
- `src/Web/patches/`: `pnpm patch` and `pnpm patch-commit` write it; when a new release refuses a
  patch, make the patch again from that release.

## Rules

- Angular moves fast: write what `src/Web/apps/App/node_modules/@angular/core/resources/best-practices.md`
  says for the installed version, not what an older version did. The lint refuses an API marked
  experimental or in developer preview.
- A diagnostic of the lint or of the compiler is fixed, never silenced, and no test is skipped:
  `FrontDiagnosticTests` refuses both.
- A framework app starts from its framework's official CLI, which `bootstrap` and `dotnet cleanarch add web-app`
  run once; from then on the app is this project's own, and they leave it alone.
- `packages/browser-smoke` finds the apps in `cleanarch.json` and their ports in the stack's environment:
  an app is never listed in it by hand, and `smoke` stays apart from `pnpm test`, which needs no stack.
- An app calls the API through `@haversack/api-client`, typed from the API's document, and never
  imports another app.
- In a single-page app the access token lives in a variable, never in storage, and the refresh token
  stays in the API's `HttpOnly` cookie ([Authentication](../../docs/features/authentification.md#navigateurs--le-cookie-du-jeton-de-rafraîchissement));
  a server-rendered app keeps both on its server, and its pages send `X-CSRF: 1` through
  `serverSessionMiddleware`.
- A new app or package comes from `dotnet cleanarch add web-app` or `dotnet cleanarch add web-package`,
  which make every edit it needs outside its folder, as [more apps and packages](../../docs/features/front-web.md#dautres-apps-et-paquets) says.

## Done means

`pnpm check` passes here, and the root gate too, which runs its three steps and needs Node.js and
pnpm. A change to what an app serves or relays is done once `end-to-end` passes:
only the browser smoke runs the page.
`.github/workflows/web.yml` runs the same three steps and fails when the committed client differs from what
`pnpm api` writes.
