# Documentation site

Publishes `docs/` and `conception/` as a site: navigation, French search, Mermaid diagrams and the HTML
wireframes. The pages stay written for GitHub, and nothing here edits them.

```bash
dotnet run --project docs-site -- --serve
```

It serves the site on <http://localhost:8080/>. Without `--serve`, it builds and checks, then stops.

## What a build does

1. It copies `README.md`, `docs/` and `conception/` into a working folder, without `docs/plans/`, the page
   templates nor the drafts of the public legal texts. It rewrites there the links DocFX cannot follow: a
   folder leads to its landing page, a file that is not published to the repository on GitHub.
2. It writes the navigation from the folders and each page's title. A new page needs nothing; a new folder
   under `docs/` needs a line in `TableOfContents.cs`.
3. It builds with DocFX, used as a library. One warning fails the build.
4. It checks every link and anchor of the built pages, which DocFX does not.

A folder with both a `README.md` and the `index.md` that `docs-index` writes keeps both: the first opens the
section, the second answers the folder's address.

## Settings

- The repository's address is written once, as `_repoUrl` in `docfx.json`.
- `modele-fr/` holds the French labels and the French search. After a newer DocFX, look at a deep page: both
  depend on its "modern" template.
- The project is not in the solution: its packages never reach a host, and `dotnet cleanarch check` does not
  build it. The workflow `docs-site.yml` does, on every pull request that touches a page. `Haversack.Tools.Tests`
  compiles `SiteFiles.cs` and `PreviewServer.cs` too, so CI builds and tests those two through it; `check` and
  `check-change` do not see them when nothing else changes.

## Publish

Publishing is done by hand: run the `Documentation site` workflow on `main` from the Actions tab. A pull request
builds the site and checks its links, and publishes nothing. The pages hold the privacy
file: read them as a stranger would before the first publication.
