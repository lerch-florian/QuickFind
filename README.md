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
| `qf <path>\` | List contents of a folder |
| `qf <name>>text` | Search filenames, filtering by file content |
| `qf !<name>` | Exhaustive search (ignores the Everything exclusion filters) |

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
