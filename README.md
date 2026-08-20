# QuickFind

A [Flow Launcher](https://www.flowlauncher.com/) plugin for fast file and folder search, powered by [Everything](https://www.voidtools.com/) or the built-in Windows Search index.

## Features

- Search files and folders by name, with optional path filters
- Switch between the **Everything** search engine or the **Windows Search index**
- Content search — find files containing specific text
- Browse folders directly by typing a path ending in `\` or `/`
- Rich context menu on results:
  - Open / Open Containing Folder
  - Open Terminal (or as Administrator) in folder
  - Copy path (with backslash or forward slash)
  - Copy filename
  - Open with Visual Studio Code
  - Open with...

## Requirements

- [Flow Launcher](https://www.flowlauncher.com/)
- [Everything](https://www.voidtools.com/) (optional, but recommended for best performance). Enable **"Run as a service"** in Everything's options — this is how Everything indexes NTFS volumes without needing to run elevated every time; without it, Everything can only fully index if launched as Administrator on every start.

## Usage

Activate the plugin with the action keyword `qf`, followed by your search:

```
qf report.docx
```

### Search syntax

| Syntax | Description |
|---|---|
| `qf <name>` | Search by filename |
| `qf <path> <name>` | Search by filename within a path |
| `qf <path>  <name1> <name2>` | Double space: everything after it must match the filename (incl. extension) itself, not the path |
| `qf <name> ` | Trailing space: the filename (incl. extension) must end exactly with `<name>` |
| `qf <path>\` | List contents of a folder |
| `qf <name>>text` | Search filenames, filtering by file content |
| `qf !<name>` | Exhaustive search (ignores the Everything exclusion filters) |

By default, every chunk except the last is matched against the path (anywhere), and the last chunk is matched against the filename ("contains"). Two space-separated modifiers refine this, and both are ignored in the `>text` content-search suffix:
- A **double space** switches every following chunk to filename-only matching (multiple chunks can now all be required to match the filename, instead of just the single last one).
- A **single trailing space** turns the last filename chunk into an exact-end match — the filename must literally end with it — instead of a "contains" match. Combine it with the extension (e.g. `qf report.pdf `) to match only that exact file type at the end of the name.

## Settings

- **Search Engine** — choose between `Everything` and `Windows Search index`
- **Everything Append** — extra query filters appended to every Everything search (defaults to excluding `Program Files`, `AppData`, `.git`, `.svn`, `node_modules`, and `C:\Windows`)

## Installation

1. Download the latest release `.zip` from the [Releases](../../releases) page
2. Extract it into your Flow Launcher `Plugins` folder
3. Restart Flow Launcher

Or install via Flow Launcher's plugin store (if published):

```
pm install QuickFind
```

## Building from source

```
dotnet build Flow.Launcher.Plugin.QuickFind
```

## Troubleshooting

### Path chunks (e.g. `qf <path> <name>`) don't narrow results by path

Fixed — this was a real bug in `EverythingSearch.cs`, present since before the double-space/trailing-space syntax existed.

**Symptom:** a query like `qf externprojects ps1` (path chunk + filename chunk) returned nothing, or ignored the path chunk entirely, even though matching files clearly existed.

**Root cause:** `matchPath` tokens were turned into the Everything query term `*{x}*\|{x}` — a wildcard pattern OR'd with a bare fallback. Verified directly against a live Everything index: the wildcard half (`*{x}*\`) always matched **zero** items on its own, because as a full-match wildcard pattern it required the entire path to literally *end* with a backslash, which real file/folder paths never do. So path matching was silently running on the bare `|{x}` fallback alone — which is filename-scoped (Everything's default for a plain term), not path-scoped. A query only ever matched if a *single item's own filename* happened to contain every path chunk and the filename chunk together.

**Fix:** replaced the wildcard hack with Everything's own `path:` modifier (`path:{x}`), which does a correct, working full-path substring match. No more custom wildcard trickery needed.

### Trailing-space syntax (`qf <name> `) does nothing

Fixed — this is a Flow Launcher platform behavior, not a plugin bug, and easy to rediscover if `Query.Search` is used naively.

**Symptom:** a query ending in a single space (meant to trigger the exact-end filename match — see [Search syntax](#search-syntax)) behaved identically to the same query without the trailing space.

**Root cause:** Flow Launcher trims trailing whitespace before exposing the query as `Query.Search` — confirmed directly in Flow Launcher's own source (`Flow.Launcher.Core/Plugin/QueryBuilder.cs`): `Search` is sliced from an already-trimmed `trimmedQuery` string, so a trailing space the user types never survives into it.

**Fix:** `Main.cs`'s `GetSearchTextWithTrailingWhitespace` reads `Query.OriginalQuery` instead, which preserves exactly what the user typed, and strips the action keyword from the front itself (mirroring what `QueryBuilder` does) instead of trimming the end. `OriginalQuery` isn't declared on the `Flow.Launcher.Plugin` NuGet version this project compiles against (4.4.0) — the next version that adds it requires bumping the target framework to net9.0 — but it *is* present on the `Query` type the installed Flow Launcher app actually loads plugins with (confirmed by inspecting `Flow.Launcher.Plugin.dll` shipped with the app), so it's read via reflection, falling back to `Query.Search` if a future/older host doesn't have it at all.

### Everything engine returns no results, Windows Search engine still works

If `qf` produces no results (or no reaction at all) with the search engine set to **Everything**, while switching to **Windows Search index** works fine, the plugin itself is very likely not at fault.

**Symptom:** `EverythingSearch.cs` spawns the bundled `Flow.Launcher.Plugin.QuickFind.EverythingHelper.exe`, which calls the bundled `Everything64.dll`'s `Everything_QueryW`. In the broken state, that call succeeds (`GetLastError() == 0`, `Everything_IsDBLoaded() == true`) but always returns **zero results**, for any query — even trivial ones like a single-letter search that should match almost every file.

**Root cause:** an outdated/incompatible `Everything64.dll` bundled with the plugin. Replacing it with a fresh copy downloaded from the [voidtools SDK](https://www.voidtools.com/support/everything/sdk/) resolved it. Two things worth knowing if you hit this again, since they're easy to misread as the cause but aren't:
- The Everything Windows **service is not the problem** — it's actually required (see [Requirements](#requirements)); disabling it isn't a fix.
- Stopping and restarting the Everything service was tried as a "fix" at one point and appeared to work, but this turned out to be coincidental — the DLL swap is what actually fixed it. A service restart is not expected to reliably help.

**Fix:** update `Everything64.dll` — see [Keeping Everything64.dll up to date](#keeping-everything64dll-up-to-date) below — then rebuild/redeploy with `debug.ps1` or `release.ps1`.

### Keeping Everything64.dll up to date

There is exactly **one** copy of `Everything64.dll` checked into source control: [`Flow.Launcher.Plugin.QuickFind/Everything64.dll`](Flow.Launcher.Plugin.QuickFind/Everything64.dll). Every other copy you'll find under `bin/` or `obj/` folders (in either project, including `Flow.Launcher.Plugin.QuickFind.EverythingHelper`) is a **build artifact**, not a separate source — `Flow.Launcher.Plugin.QuickFind.EverythingHelper.csproj` pulls its copy in via a `Content Include` **`Link`** pointing back at that same single file, and both projects' `.csproj` files copy it into their `bin`/`publish` output automatically on every build. You should never need to manually edit or copy the DLL into a `bin/` folder — those get regenerated and would just be overwritten on the next build.

To roll out a new `Everything64.dll` (e.g. after a voidtools SDK update):

1. Download the new DLL from the [voidtools SDK](https://www.voidtools.com/support/everything/sdk/) (`Everything64.dll` for the 64-bit build this plugin targets).
2. Replace the single source copy: `Flow.Launcher.Plugin.QuickFind/Everything64.dll`.
3. Run [`debug.ps1`](debug.ps1) from the `QuickFind` folder — it publishes both projects (which re-copies the new DLL into their output) and deploys straight into your live Flow Launcher plugins folder (`%APPDATA%\FlowLauncher\Plugins\QuickFind`), restarting Flow Launcher for you.
4. For a release build/zip instead, run [`release.ps1`](release.ps1), which does the same publish and packages `Flow.Launcher.Plugin.QuickFind/bin/QuickFind.zip`.

Do **not** patch the DLL directly inside `%APPDATA%\FlowLauncher\Plugins\QuickFind` — that copy gets silently overwritten the next time `debug.ps1`/`release.ps1` runs (or the next release is installed), since it isn't the source of truth. Always update the DLL in the repo and redeploy through the scripts, so the fix is captured in source control and survives the next build.

## License

MIT
