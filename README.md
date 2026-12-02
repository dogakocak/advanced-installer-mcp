# advanced-installer-mcp

An [MCP](https://modelcontextprotocol.io) server that helps AI coding agents work with
[Advanced Installer](https://www.advancedinstaller.com) projects: lint, render and play setup dialogs, run builds and
return structured results.

Status: early development. See [ADR 0001](docs/adr/0001-tech-stack-and-v0.1-scope.md) for the planned v0.1 scope.

## Requirements

- Windows
- .NET 10 SDK
- Advanced Installer (for the `build` tool)

## Build and register with Claude Code

Publish to a folder of its own and point the client at that executable:

```
dotnet publish src/AdvancedInstallerMcp -c Release -o "%LOCALAPPDATA%\advinst-mcp"
claude mcp add advinst -- "%LOCALAPPDATA%\advinst-mcp\AdvancedInstallerMcp.exe"
```

- Not `bin\Debug`: the client keeps the server running for the whole session, which locks the file and breaks the
  next `dotnet build`. Publish again (with the session closed) to update the registered server.
- Not `dotnet run`: build output on stdout would corrupt the stdio protocol.

## Tools

| Tool | What it does |
|---|---|
| `lint_dialog` | Reads the setup dialogs of a built `.msi` (no install) and reports labels of Text, CheckBox and PushButton controls that do not fit, measured with the package's own font as Windows draws it, at 100, 125 and 150 % scaling; each finding gives the smallest size in installer units that fits. Also reports controls cut off by the dialog's edge, controls whose visible content overlaps, a tab order that is not a closed cycle or misses controls, and packages whose embedded UI replaces these dialogs. For the inputs (edit boxes, check boxes, radio buttons, lists) it reports what breaks an unattended install (`msiexec /qn PROP=value`): private or non-secure properties the install uses, password fields missing from `MsiHiddenProperties`, choices without a default, and a control that does not suit the number of choices. Pass `dialog` to check one dialog. |
| `mock_dialog` | Shows proposed setup pages before any project changes: takes them as Windows Installer table rows, adds Advanced Installer's wizard frame, and draws each page from a throw-away MSI the way `render_dialog` draws a built one, so only what Windows Installer can show appears. Returns a picture per page and `lint_dialog`'s findings; with `outputDir` it also writes an approval page with each input, why its control was chosen, and the `msiexec /qn` command line. Refuses control types Windows Installer does not have and lower-case input properties. |
| `render_dialog` | Draws one dialog of a built `.msi` as a PNG (no install) the way msiexec shows it when it opens: the package's fonts and texts, Windows-styled buttons, check boxes, radio buttons and edit boxes, pictures from the `Binary` table, at 100, 125 or 150 % scaling. Text is laid out exactly as `lint_dialog` measures it. `ControlCondition` rows are evaluated; pass `properties` to see another state of the page. Returns the image and a report of what it could not show (run-time lists as labelled frames, unresolved `[Property]` references, conditions it could not evaluate). |
| `drive_dialog` | Plays the setup wizard of a built `.msi` without installing, in a restricted Windows Installer session: opens it as msiexec would (UI sequence up to the first page, or the Change wizard), then `set` values and `click` controls; each click plays the control's `ControlEvent` rows with Windows Installer evaluating every condition. Property-setting and built-in actions run; custom actions that run package code are refused by the engine, and `actionResults` says what they would set. Returns a report per step (property changes, events, dialogs opened, controls enabled or disabled) and the final page as a PNG. Password properties are masked. |
| `build` | Builds an `.aip` with `AdvancedInstaller.com` and returns a structured result instead of the log: status, the exit code with its documented name, each build with the package it produced, build errors, and validator notes (`ERROR: AI_ICE…`, which do not fail a build) kept apart. Pass `builds` to run some builds, `rebuild` to skip the cache. Lines it does not recognise are returned, never dropped. |
| `ping` | Checks that the server runs. |

`lint_dialog`, `render_dialog` and `drive_dialog` read only the standard Windows Installer tables, so they work on
any `.msi`, also one built with WiX or another tool; `build` is for Advanced Installer projects.

How the measurement works and where its numbers come from: [ADR 0003](docs/adr/0003-installer-units-and-text-measurement.md)
and the [control calibration](docs/research/2026-10-11-control-calibration.md). The layout rules and why they compare
what controls paint instead of their rectangles: [ADR 0005](docs/adr/0005-dialog-layout-rules.md). How `build` runs
the command line and reads its output: [ADR 0002](docs/adr/0002-build-tool.md). How `render_dialog` draws and which
controls it shows: [ADR 0006](docs/adr/0006-render-dialog.md). How `drive_dialog` plays a wizard and why it never runs
the package's code: [ADR 0007](docs/adr/0007-drive-dialog.md). How `mock_dialog` turns a spec into pages and the
approval page: [ADR 0008](docs/adr/0008-mock-dialog.md). The rules for inputs that must work unattended:
[ADR 0009](docs/adr/0009-unattended-input-rules.md).

## Skill

`skills/advanced-installer` is a Claude Code skill with what an agent needs to know about Advanced Installer
projects: build output that looks like errors but is not, editing `.aip` files without breaking them, how much room
dialog text needs, secrets in install logs, service recovery units, and more. Each fact was found the hard way in the
baseline runs (`docs/research`). It works without the server; when the server's tools are available, it tells the
agent to use them.

Install it for your user (all projects) or for one project:

```
xcopy /E /I skills\advanced-installer %USERPROFILE%\.claude\skills\advanced-installer
xcopy /E /I skills\advanced-installer <your project>\.claude\skills\advanced-installer
```

`show-dialog.ps1` in the skill opens one dialog of a built MSI with msiexec on a modified copy, without installing
anything, and saves a screenshot: the real look, when `render_dialog`'s approximation is not enough.

Before an agent builds setup screens, `setup-ui-review.md` has it show every screen, say which control it chose for
each value and why, and give the command line for an unattended install. The review is an HTML page with every
screen drawn as a dialog, only with controls MSI has (`wireframe-template.html`). It builds the dialogs
after the user approves; with the server installed it first runs `mock_dialog` on the agreed screens, as a check
that the texts fit and the inputs work unattended.

## Does it help?

Measured on a real-world setup project, six tasks, three runs each, with Claude Code alone, with the skill, and with
skill + server ([results](docs/research/2026-10-14-arms-b-and-c.md)). Every run succeeded in every arm. On the setup
UI task (add a check box to a page, gate Next on a connection test, nothing clipped) the server cut the median cost
from 9.7M cache-read tokens with the skill alone to 4.5M, and the median time from 16 to 11 minutes; `lint_dialog`
found a label that was already clipped in every run. On build, packaging, service and install tasks the tools were
not called and made no difference.

## Example: hidden clipped labels in a fallback UI

The setup package of Advanced Installer 24.0 has two UIs. Normally it shows its own embedded UI (`MsiEmbeddedUI`).
It also carries classic Windows Installer dialogs, which msiexec draws only when the embedded UI does not run. Users
rarely see those fallback dialogs, so a clipped label there is easy to miss in manual testing.

`lint_dialog` checked the 21 fallback dialogs without installing anything and reported two clipped labels. Both show
up exactly as predicted when msiexec draws the dialogs at 100 % scaling:

| Control | `lint_dialog` | msiexec |
|---|---|---|
| `UserExit` / `ProductNameTitle` | Segoe UI 20 pt bold wraps to 2 lines in a 1-line area; Windows shows 1 line ending in "...". Fits at height 56 (now 32). | ![UserExit title cut to "Advanced Installer 24.0 Setup was I..."](docs/images/advinst-24-userexit-clipped.png) |
| `UpgradeDlg` / `QuestionReplace` | Wraps to 3 lines, 60 px, in a 59 px area; Windows shows 2 lines ending in "...". Fits at height 45 (now 44). | ![UpgradeDlg question cut to "Do you also want to re..."](docs/images/advinst-24-upgradedlg-clipped.png) |

In the same dialogs, the labels that fit (the `Question` text, "Install Advanced Installer?") were not reported. The
full report also has the `embedded-ui` warning described below and two overlap warnings for controls that a condition
shows.

We did not check how the embedded UI shows these texts. To capture the fallback dialogs we ran a copy of the package
with the embedded UI, custom actions and install sequence removed, so that msiexec showed only these two dialogs and
installed nothing. Packages without an embedded UI show their classic dialogs to every user, so there a clipped label
is seen by everyone who reaches that dialog.

## Tests

```
dotnet test
```

The tests build small MSI packages with `msi.dll` itself and read captured `AdvancedInstaller.com` output, so they
do not need Advanced Installer. Two opt-in tests use real files: `ADVINST_MCP_REAL_MSI` (a package to read) and
`ADVINST_MCP_REAL_AIP` (a project that builds cleanly).

## License

MIT. This project is not affiliated with Caphyon or Advanced Installer.
