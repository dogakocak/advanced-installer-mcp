<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/images/logo-dark.png">
    <img src="docs/images/logo.png" width="260" alt="A sketched setup wizard window; a blue arrow whose tail is a cable ending in a plug clicks its Next button">
  </picture>
</p>

<h1 align="center">advanced-installer-mcp</h1>

<p align="center">
  An <a href="https://modelcontextprotocol.io">MCP</a> server that lets AI coding agents <b>see</b> the setup dialogs
  they work on:<br>
  lint, draw, mock and play the pages of an
  <a href="https://www.advancedinstaller.com">Advanced Installer</a> project, and build it with structured results.
</p>

<p align="center">
  <img alt="License: MIT" src="https://img.shields.io/badge/license-MIT-blue">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4">
  <img alt="Windows" src="https://img.shields.io/badge/platform-Windows-0078D4">
  <img alt="MCP server" src="https://img.shields.io/badge/MCP-server-000000">
  <img alt="Status: early development" src="https://img.shields.io/badge/status-early%20development-orange">
</p>

<table align="center">
  <tr>
    <td><img src="docs/images/readme/wireframe-database.png" width="432" alt="Dark wireframe of a setup page 'Database connection': server and port boxes, Windows authentication selected, user name and password disabled, a check box, a Test connection button and Back / Next / Cancel"></td>
    <td><img src="docs/images/readme/wireframe-database-sql.png" width="432" alt="The same wireframe with SQL Server authentication selected: user name filled in, password shown as dots"></td>
  </tr>
</table>

<p align="center">
  <sub>A page that does not exist yet, as the agent shows it for approval: the <a href="#skill">skill</a>'s
  <a href="docs/images/readme/wireframe.html">HTML wireframe</a>, one picture per state. Once you agree,
  <a href="#mock_dialog"><code>mock_dialog</code></a> draws the same page from <a href="docs/images/readme/hero.json">a JSON spec</a>
  as Windows Installer shows it. No project edited, nothing built, nothing installed.</sub>
</p>

## Coffee

`lint_dialog` has one finding left that I cannot fix in code:

```json
{
  "rule": "coffee-cup-empty",
  "severity": "Warning",
  "message": "'Maintainer' has no coffee left. Fits at 250 ml (now 0).",
  "control": "CoffeeCup"
}
```

<table align="center">
  <tr>
    <td align="center">
      Suggested fix. It works unattended, too.<br><br>
      <a href="https://www.buymeacoffee.com/dogakocak">
        <img src="https://cdn.buymeacoffee.com/buttons/v2/default-blue.png" alt="Buy Me A Coffee" height="50">
      </a>
    </td>
    <td align="center">
      <a href="https://www.buymeacoffee.com/dogakocak">
        <img src="https://github.com/user-attachments/assets/7e515680-28ed-49e3-b662-f72fee5c1316" alt="Buy Me A Coffee QR code" width="110">
      </a>
    </td>
  </tr>
</table>

## How it fits together

```mermaid
flowchart TD
    wire([Agent draws the screens<br>as an HTML wireframe]) --> approve{You approve}
    approve -- change it --> wire
    approve -- yes --> mock[mock_dialog<br>draw + lint the agreed pages]
    mock --> edit[Agent edits the .aip]
    edit --> build[build<br>structured result]
    build --> lint[lint_dialog<br>clipped text, overlaps,<br>tab order, unattended inputs]
    build --> render[render_dialog<br>PNG of a page]
    build --> drive[drive_dialog<br>click through the wizard]
```

The wireframe step comes from the [skill](#skill); the rest are this server's tools. Nothing in this chain installs
the package. `lint_dialog`, `render_dialog` and `drive_dialog` read only the standard
Windows Installer tables, so they work on any `.msi`, also one built with WiX or another tool; `build` is for Advanced
Installer projects.

Status: early development. The tech stack and the first version's scope:
[ADR 0001](docs/adr/0001-tech-stack-and-v0.1-scope.md).

## Tools

| Tool | In one line |
|---|---|
| [`mock_dialog`](#mock_dialog) | Shows proposed pages as pictures before the project changes. |
| [`lint_dialog`](#lint_dialog) | Finds labels that do not fit, overlaps, broken tab order and inputs that fail unattended. |
| [`render_dialog`](#render_dialog) | Draws one page of a built `.msi` as a PNG. |
| [`drive_dialog`](#drive_dialog) | Plays the wizard of a built `.msi`: set values, click buttons, see what happens. |
| [`build`](#build) | Builds an `.aip` and returns a structured result instead of a log. |
| `ping` | Checks that the server runs. |

### `mock_dialog`

Takes proposed pages as Windows Installer table rows, adds Advanced Installer's wizard frame (banner, lines,
Back / Next / Cancel), and draws each page from a throw-away MSI, so only what Windows Installer can show appears.
`properties` shows another state of the same page:

<table>
  <tr>
    <th>As it opens</th>
    <th>With <code>properties: { "DB_AUTH": "sql", … }</code></th>
  </tr>
  <tr>
    <td><img src="docs/images/readme/mock-database.png" width="400" alt="The page as it opens: Windows authentication selected, user name and password disabled"></td>
    <td><img src="docs/images/readme/mock-database-sql.png" width="400" alt="The same page with SQL Server authentication selected: user name filled in, password shown as dots"></td>
  </tr>
</table>

The pictures come with `lint_dialog`'s findings. For the page above:

```json
{
  "rule": "password-not-hidden",
  "severity": "Warning",
  "message": "'DB_PASSWORD' is a password field but not in MsiHiddenProperties, so a verbose log shows the value in clear text. Add it to MsiHiddenProperties.",
  "dialog": "DatabaseDlg",
  "control": "PasswordEdit"
}
```

<details>
<summary>The spec behind the picture (excerpt)</summary>

```json
{
  "properties": { "DB_AUTH": "windows", "DB_SERVER": "localhost", "DB_PORT": "1433", "DB_ENCRYPT": "1" },
  "dialogs": [
    {
      "name": "DatabaseDlg",
      "bannerTitle": "Database connection",
      "bannerText": "Choose the SQL Server the service will use.",
      "controls": [
        { "name": "ServerLabel", "type": "Text", "x": 25, "y": 62, "width": 60, "height": 11, "text": "&Server:" },
        { "name": "ServerEdit", "type": "Edit", "x": 90, "y": 60, "width": 170, "height": 16,
          "property": "DB_SERVER", "rationale": "Free text: a host name." },
        { "name": "AuthGroup", "type": "RadioButtonGroup", "x": 25, "y": 88, "width": 315, "height": 34,
          "property": "DB_AUTH", "rationale": "Two fixed choices.",
          "items": [
            { "value": "windows", "text": "&Windows authentication (the service account)" },
            { "value": "sql", "text": "S&QL Server authentication" }
          ] }
      ],
      "conditions": [
        { "control": "UserEdit", "action": "Disable", "condition": "DB_AUTH <> \"sql\"" }
      ]
    }
  ]
}
```

The whole spec: [`docs/images/readme/hero.json`](docs/images/readme/hero.json).

</details>

<details>
<summary>More about <code>mock_dialog</code></summary>

Returns a picture per page and `lint_dialog`'s findings; with `outputDir` it also writes an approval page with each
input, why its control was chosen, and the `msiexec /qn` command line. Refuses control types Windows Installer does
not have and lower-case input properties. The banner picture is a plain white stand-in: Advanced Installer's own is
not ours to ship. How a spec becomes pages: [ADR 0008](docs/adr/0008-mock-dialog.md).

</details>

### `lint_dialog`

Reads the setup dialogs of a built `.msi` and reports what a user would see wrong, measured with the package's own
font as Windows draws it, at 100, 125 and 150 % scaling. Each finding gives the smallest size in installer units that
fits. These two were found in the setup package of Advanced Installer 24.0 ([the whole example](#example-hidden-clipped-labels-in-a-fallback-ui)):

| `lint_dialog` said | msiexec shows |
|---|---|
| Wraps to 2 lines in a 1-line area; Windows shows 1 line ending in "...". Fits at height 56 (now 32). | <img src="docs/images/advinst-24-userexit-clipped.png" width="380" alt="UserExit title cut to 'Advanced Installer 24.0 Setup was I...'"> |
| Wraps to 3 lines, 60 px, in a 59 px area; Windows shows 2 lines ending in "...". Fits at height 45 (now 44). | <img src="docs/images/advinst-24-upgradedlg-clipped.png" width="380" alt="UpgradeDlg question cut to 'Do you also want to re...'"> |

<details>
<summary>Everything <code>lint_dialog</code> checks</summary>

- Labels of Text, CheckBox and PushButton controls that do not fit.
- Controls cut off by the dialog's edge, and controls whose visible content overlaps.
- A tab order that is not a closed cycle or misses controls.
- Packages whose embedded UI replaces these dialogs.
- For the inputs (edit boxes, check boxes, radio buttons, lists), what breaks an unattended install
  (`msiexec /qn PROP=value`): private or non-secure properties the install uses, password fields missing from
  `MsiHiddenProperties`, choices without a default, and a control that does not suit the number of choices.

Pass `dialog` to check one dialog. How the measurement works and where its numbers come from:
[ADR 0003](docs/adr/0003-installer-units-and-text-measurement.md) and the
[control calibration](docs/research/2026-10-11-control-calibration.md). The layout rules and why they compare what
controls paint instead of their rectangles: [ADR 0005](docs/adr/0005-dialog-layout-rules.md). The rules for inputs
that must work unattended: [ADR 0009](docs/adr/0009-unattended-input-rules.md).

</details>

### `render_dialog`

Draws one dialog of a built `.msi` as a PNG the way msiexec shows it when it opens: the package's fonts and texts,
Windows-styled buttons, check boxes, radio buttons and edit boxes, pictures from the `Binary` table, at 100, 125 or
150 % scaling. It is the painter behind the `mock_dialog` pictures on this page.

<details>
<summary>More about <code>render_dialog</code></summary>

Text is laid out exactly as `lint_dialog` measures it. `ControlCondition` rows are evaluated; pass `properties` to
see another state of the page. Returns the image and a report of what it could not show (run-time lists as labelled
frames, unresolved `[Property]` references, conditions it could not evaluate). How it draws and which controls it
shows: [ADR 0006](docs/adr/0006-render-dialog.md).

</details>

### `drive_dialog`

Plays the setup wizard of a built `.msi` without installing, in a restricted Windows Installer session: opens it as
msiexec would, then `set` values and `click` controls. Each click plays the control's `ControlEvent` rows with Windows
Installer evaluating every condition.

<details>
<summary>More about <code>drive_dialog</code></summary>

It opens the UI sequence up to the first page, or the Change wizard. Property-setting and built-in actions run;
custom actions that run package code are refused by the engine, and `actionResults` says what they would set. Returns
a report per step (property changes, events, dialogs opened, controls enabled or disabled) and the final page as a
PNG. Password properties are masked. How it plays a wizard and why it never runs the package's code:
[ADR 0007](docs/adr/0007-drive-dialog.md).

</details>

### `build`

Builds an `.aip` with `AdvancedInstaller.com` and returns a structured result instead of the log: status, the exit
code with its documented name, each build with the package it produced, build errors, and validator notes
(`ERROR: AI_ICE…`, which do not fail a build) kept apart.

<details>
<summary>More about <code>build</code></summary>

Pass `builds` to run some builds, `rebuild` to skip the cache. Lines it does not recognise are returned, never
dropped. How it runs the command line and reads its output: [ADR 0002](docs/adr/0002-build-tool.md).

</details>

## Control gallery

Every control type `mock_dialog` accepts (the Windows Installer control types), as it and `render_dialog` draw them.
Each picture is the tool's own output from [`docs/images/readme/gallery.json`](docs/images/readme/gallery.json), at
150 % scaling. A spec with any other `type` is refused.

**Input** means the control sets a property, which must be upper case so that `msiexec /qn PROP=value` can set it.
**Items** means the control takes an `items` list (its `RadioButton`, `ComboBox` or `ListBox` rows).

### Drawn as Windows shows them

| Type | Picture | Input | Items |
|---|---|:-:|:-:|
| `Text` | <img src="docs/images/readme/control-text.png" width="250" alt="Two lines of wrapped text"> | | |
| `PushButton` | <img src="docs/images/readme/control-pushbutton.png" width="250" alt="A button labelled Browse..."> | | |
| `CheckBox` | <img src="docs/images/readme/control-checkbox.png" width="250" alt="A checked check box"> | ✓ | |
| `RadioButtonGroup` | <img src="docs/images/readme/control-radiobuttongroup.png" width="250" alt="Two radio buttons, the first selected"> | ✓ | ✓ |
| `GroupBox` | <img src="docs/images/readme/control-groupbox.png" width="250" alt="A group box titled Options"> | | |
| `Line` | <img src="docs/images/readme/control-line.png" width="250" alt="A horizontal separator line"> | | |
| `Bitmap`, `Icon` | From the package's `Binary` table. A mock has no pictures of its own, so these stay empty there. | | |

### Drawn as a frame with the property's value

| Type | Picture | Input | Items |
|---|---|:-:|:-:|
| `Edit` | <img src="docs/images/readme/control-edit.png" width="250" alt="An edit box containing localhost"> | ✓ | |
| `MaskedEdit` | <img src="docs/images/readme/control-maskededit.png" width="250" alt="An edit box containing 555-0100"> | ✓ | |
| `PathEdit` | <img src="docs/images/readme/control-pathedit.png" width="250" alt="An edit box containing a folder path"> | ✓ | |
| `ComboBox` | <img src="docs/images/readme/control-combobox.png" width="250" alt="A combo box showing Test"> | ✓ | ✓ |

A password `Edit` shows dots. A `ComboBox` shows the selected entry's text.

### Drawn in a simpler form

What the control says is there; how the real control behaves (scrolling, the text's own fonts, a moving bar) is not.

| Type | Picture | Input | Items |
|---|---|:-:|:-:|
| `ListBox` | <img src="docs/images/readme/control-listbox.png" width="250" alt="A list of three entries, the second one selected"> | ✓ | ✓ |
| `ScrollableText` | <img src="docs/images/readme/control-scrollabletext.png" width="250" alt="A box with two paragraphs of plain text"> | | |
| `Hyperlink` | <img src="docs/images/readme/control-hyperlink.png" width="250" alt="A line of text with an underlined blue link in it"> | | |
| `ProgressBar` | <img src="docs/images/readme/control-progressbar.png" width="250" alt="An empty progress bar"> | | |

A `ListBox` shows its entries with the selected one highlighted. `ScrollableText` shows the words of its rich text in
the dialog's font. A `ProgressBar` is empty, as it is when the page opens.

### Drawn as a labelled placeholder

`ListView`, `SelectionTree`, `DirectoryList`, `DirectoryCombo`, `VolumeCostList`, `VolumeSelectCombo` and `Billboard`
get their content while the install runs (feature trees, folders, disk lists). The frame has the right place and size
and says what it is, so nobody takes it for the real content. They all look like this one:

<img src="docs/images/readme/control-selectiontree.png" width="250" alt="A sunken frame with the word SelectionTree inside">

## Install

Requirements:

- Windows
- .NET 10 SDK
- Advanced Installer (for the `build` tool)

Publish to a folder of its own and point the client at that executable:

```
dotnet publish src/AdvancedInstallerMcp -c Release -o "%LOCALAPPDATA%\advinst-mcp"
claude mcp add advinst -- "%LOCALAPPDATA%\advinst-mcp\AdvancedInstallerMcp.exe"
```

- Not `bin\Debug`: the client keeps the server running for the whole session, which locks the file and breaks the
  next `dotnet build`. Publish again (with the session closed) to update the registered server.
- Not `dotnet run`: build output on stdout would corrupt the stdio protocol.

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
skill + server ([results](docs/research/2026-10-14-arms-b-and-c.md)). Every run succeeded in every arm.

On the setup UI task (add a check box to a page, gate Next on a connection test, nothing clipped):

| | Skill alone | Skill + server |
|---|---|---|
| Median cost (cache-read tokens) | 9.7M | **4.5M** |
| Median time | 16 min | **11 min** |

`lint_dialog` found a label that was already clipped in every run. On build, packaging, service and install tasks the
tools were not called and made no difference.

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
