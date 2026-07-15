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
- [Everything](https://www.voidtools.com/) (optional, but recommended for best performance) with its client service running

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

## License

MIT
