# Setup UI review: wireframes before dialogs

Setup work with screens has three phases, in this order, and the user opens each next one:

1. **Design.** Show every screen of the wizard as a wireframe and agree on it with the user. Do this even when the
   user did not ask for a preview.
2. **Build.** Create or change the `.aip`, build the MSI, check it.
3. **Install test.**

The design phase ends only when the user says, in their own words, that the design is agreed. Until then:

- Do not create or change an `.aip`, do not build, do not install. Not "the parts no screen depends on" either:
  the design can still change what the project needs.
- Show the wireframes, say what you want them to look at, and **end your turn**. Do not keep working while they
  look.
- Ask in plain text what they want changed. Do not put the approval in a multiple-choice question with a
  recommended "approve" option: one click on a default is not an agreed design. Do not ask about the install test
  in the same breath; that question belongs after the build.
- Expect rounds: change the wireframes as they ask, show them again, end your turn again.
- These are your working rules, not something to tell the user. Do not announce what you will not do until they
  approve ("no `.aip`, no build, no install until you approve"), and do not mention this file or a "design phase".
  Present the design the way a colleague would: here are the screens, here is what I chose and why, what would
  you change?

Then build the dialogs to match the agreed wireframes exactly.

## What to show

1. **All screens in wizard order**, the standard ones you keep included, so the user sees the whole flow; which
   standard screens stay is part of the design (see "Which pages the wizard has"). Draw each screen as an HTML dialog with the classes in `wireframe-template.html` (next
   to this file): that HTML page is the review, and the user approves it. Copy the template's `<style>` block character
   for character (only the `:root` blocks may go); do not retype or shorten it. It gives every dialog the same size,
   as in MSI (370 x 270 units), puts the button row at the bottom so the screens line up, and scales the text with
   the dialog. A retyped version loses the scaling and a normal screen gets cut off at the button row. Keep each
   hint to one line.
   - The user must see the dialogs drawn in the conversation itself, without opening anything. Look through your
     tools, deferred ones included, for one that renders HTML inline in the chat (a widget or visualisation tool
     such as `show_widget`, an artifact) and render the wireframes with it. Read that tool's own instructions
     first; most take the markup without `<html>`/`<head>` and supply the colour tokens, so drop the `:root` blocks.
   - Only when no such tool exists: copy the template into the project's scratch area, fill it in and open it for
     the user in a preview pane or their browser. A link or a file path in your message is not showing it.
   - A picture of a screen (`.png`), a page that only embeds pictures, or a description of the screens in a question
     is not the review.
   - Do not call `mock_dialog`, `render_dialog` or any other tool that returns a picture of a dialog while the
     design is open. Such a picture lands in the conversation ahead of the wireframes and looks like a finished
     Advanced Installer screen; the user then thinks the screen was built first and the mock copied from it. In
     this phase the wireframes are the only pictures of the wizard.
2. **One or two lines per screen**: what it asks and how it behaves (what Next checks and what it says when a
   value is missing, which fields a choice enables). For a standard screen: one line on why it is kept or dropped.
3. **An input table** with one row per input:

   | Property | Control | Why this control | Default | Unattended |
   |---|---|---|---|---|

4. **The MSI limits that changed the design**, for example "no file picker in plain MSI" or "check is repeated in
   the execute sequence".

When a screen has a real design choice, show the variants side by side (A/B) and recommend one.

## Draw only what MSI can show

A wireframe is a promise. Draw only these controls: Text, Edit (plain, Password, Integer), MaskedEdit, PathEdit,
PushButton, CheckBox, RadioButtonGroup, ComboBox, ListBox, ListView, GroupBox, ScrollableText, ProgressBar, Bitmap,
Icon, Line, SelectionTree, VolumeCostList, DirectoryCombo/DirectoryList.

MSI has none of the following, so do not draw them:

- toggle switches, chips, cards, rounded or shadowed panels;
- placeholder text inside an edit (write a hint as a separate Text below it);
- validation while typing (Edit controls publish no change events; validate on Next or with a button);
- icons inside buttons or fields (only separate Bitmap/Icon controls);
- coloured or bold text on buttons, check boxes or radio buttons (TextStyle colour and weight apply to Text only);
- a file picker (plain MSI browses folders only; for a file, use Advanced Installer's browse-for-file custom action
  or a typed path);
- text placed inside a RadioButtonGroup's rectangle (the group paints its area and covers it).

Keep the standard layout: banner 370 × 44 units with title and description, body from y 52 to 226, a line at
y 234, and Back / Next / Cancel at y 243.

## Follow Microsoft's setup and wizard guidelines

The rules in the next four sections come from Microsoft's Windows user experience guidelines: *Setup*
(`learn.microsoft.com/windows/win32/uxguide/exper-setup`), *Wizards* (`.../uxguide/win-wizards`) and the control
pages (`.../uxguide/ctrl-radio-buttons`, `ctrl-drop`, `ctrl-check-boxes`, `ctrl-text-boxes`). They were written for
Windows 7 and Microsoft still presents them as valid in principle. Only what a Windows Installer dialog can show is
taken over. They apply to the page flow and to screens you add or change: do not reword or restyle a stock screen
that stays.

## Ask only what setup has to know

Every field is a question each person who installs must answer, and one more value to pass under `/qn`. A value
belongs in setup only if at least one of these holds; otherwise it is written to the config file with a default,
or left to the program's first run:

| Test (Setup guideline) | Example |
|---|---|
| the program cannot be used without it | server address, database, service account, certificate |
| it applies to every user of the machine and has no safe default | a port that must match the server, a data folder on another drive |
| it has to be set once and is unlikely to be changed afterwards | operating mode |

| Do not ask | Instead |
|---|---|
| a value with a conventional default that suits nearly everyone and can be changed later (log level, timeouts, retry counts, tuning) | write the default into the config file and say where to change it |
| something setup can detect or derive from another answer | detect or derive it |
| a per-user preference | leave it to the program's first run |
| whether to put an icon on the desktop; registration or marketing data | do not offer it |
| permission for what the product must do anyway | just do it |

Apply this to values the request lists as well. When the request asks for a field from the second table, leave it
out of the wireframes, say so in one line with the default you will write and where it can be changed, and let the
user put it back. Do not add an option nobody asked for.

## Which pages the wizard has

Fewer pages, each with a real decision. A page the user only clicks through does not belong in the wizard.

| Page | End-user program | Server, service or agent that administrators install |
|---|---|---|
| Welcome | drop it: the first page asks the first question, with the product name in its banner | drop it |
| Licence terms | only when the product has terms to accept | same |
| Installation folder | do not ask; Program Files is assumed | keep it when administrators place software on another drive |
| Your input pages | as few as the inputs need | same |
| "Ready to install" summary | drop it; the last input page commits | keep it when the answers are many or risky enough to review |
| Progress | always | always |
| Finish | keep it (Windows Installer shows its exit dialog) and say what happens next if anything does | same |

- **One sub-task per page.** Group the inputs that belong to one decision (database, certificate); do not pack
  unrelated groups onto one page to save a page, and do not split one group over two.
- **No page for defaults alone.** When every field left for a page has a default that suits nearly everyone, the
  page is one the user clicks through: move a field that must stay onto the page of the decision it belongs to,
  and write the others to the config file.
- **At most one or two branches, never nested.** A page that does not apply is skipped, and Back from the page
  after it skips it too.
- **The button that starts the installation is called `Install`**, not `Next`. It is on the last page before
  Progress.
- **Dropping a stock page is a proposal.** Say in the review which stock pages you dropped or kept and why; the
  user decides. In the project it means changing the page sequence and the Back/Next events of the neighbours;
  `dialogs.md` ("Changing which pages the install wizard has") says how.

## How a page behaves

| Situation | Do | Not |
|---|---|---|
| a required value is missing or wrong when the user clicks Next | leave Next enabled; on click stay on the page and say what is wrong and how to fix it, in a message box or a Text line that appears on the page | a Next button that is greyed out without saying why |
| the reason is obvious and on the page (licence not accepted) | Next may be disabled | |
| a choice makes fields irrelevant | keep them visible, indented under the choice and disabled, labels included | hiding them, or opening another dialog |
| the user goes Back and Next again | everything they entered is still there | resetting to defaults |
| a wrong value | leave it in the box for correction; clear only a wrong password | clearing the page |
| a check that needs the network or a server (test connection) | a button on the page that reports the result next to it; say in the review whether Next also runs it | making it the only way forward unless the user asks for that |
| "start the program when setup finishes" | offer it only for a program a person starts; never start anything under `/qn` | starting a service's console window |

Text on your pages: say what to do in the user's words, not the technology's. Labels are short phrases in sentence
case ending with a colon, each with its own access key (`&Server address:`). The page description under the title
is one line that states the page's goal. A unit goes in the label in parentheses: `Interval (seconds):`.

## Choose the control from the value

| The value is | Use | Not |
|---|---|---|
| a true on/off, where "off" is the plain opposite of "on" | CheckBox, labelled with the "on" state | two radio buttons, a Yes/No combo |
| two options that are not plain opposites (Windows / SQL authentication) | RadioButtonGroup | a check box that hides one of them |
| 2–7 fixed, mutually exclusive values | RadioButtonGroup, options stacked vertically | Edit, a horizontal row of radio buttons |
| 8 or more fixed values, or one value suits nearly everyone and the others should not draw attention | ComboBox, list-only | a long radio list |
| a folder | PathEdit + Browse | Edit |
| a file | Edit + Browse (custom action) or Edit | PathEdit (folders only) |
| a number | Edit with the Integer attribute; MaskedEdit for a fixed shape | plain Edit, a "special" value such as -1 for "off" |
| a secret | Edit with the Password attribute | plain Edit |
| open text (host, user name) | Edit, as wide as the longest normal value, with a hint Text below | ComboBox |

- **A group always has a default**: the safest option, otherwise the most likely one, and it is listed first. Only
  a choice with no safe default starts empty, and then Next says so.
- **A stack that does not fit the page is a ComboBox.** The page is 370 x 270 units; seven radio buttons with
  dependent fields under them do not fit.
- A choice that enables more fields (a "custom" option) is a RadioButtonGroup; the dependent fields sit indented
  under their option and are disabled by ControlCondition while another option is selected.
- Labels go to the left of their control or above it, the same way on every page of the wizard.

## Every input works unattended

Under `/qn` there is no UI. Every input on a dialog must be settable from the command line and checked without
the dialog:

- **Public property**: the name is all upper case (`SERVER_HOST`), or msiexec ignores it on the command line.
- **Secure**: add it to `SecureCustomProperties` when deferred actions or a managed install read it.
- **A default** that is valid when nobody types anything, or an explicit error when it is required and missing.
- **Check boxes map to explicit values**: an unchecked CheckBox leaves its property empty. Bind the box to a UI-only
  property (`START_SERVICE_UI`) and set the public one (`START_SERVICE`) to `1` or `0` in the Next button's events.
- **Validation runs in the execute sequence too**: a "Test connection" button or a Next condition does not run
  under `/qn`. Repeat the check as an immediate action in `InstallExecuteSequence` that fails the install.
- **Secrets** go into `MsiHiddenProperties` so they do not appear in a verbose log.

Show the resulting command line with the review:

```
msiexec /i Product.msi /qn /l*v install.log APPDIR="D:\App" SERVER_HOST=host.example SERVER_PROTOCOL=https START_SERVICE=1
```

## After the design is agreed

The install test is its own phase: when the checks below are done, report them and ask whether to install.

1. Build the dialogs with the controls, texts, properties and conditions of the approved wireframes, nothing more.
   A change you find necessary while building goes back to the user as an updated wireframe. If the `mock_dialog`
   tool (server `advinst`) is available, run it on the agreed screens first (table rows, without `outputDir`): it
   tells you before any project edit whether the texts fit and the inputs work unattended.
2. `build`, then `lint_dialog` on the package (its unattended findings must be empty or explained), then
   `render_dialog` for each changed dialog: compare the render with the approved wireframe, screen by screen, and
   show the user the render of each changed dialog in your report. The work is not done before this comparison.
3. `drive_dialog` for the behaviour the review promised (what Next says when a value is missing, a choice
   enabling fields, a page that is skipped).
4. Check unattended: run the documented command line against the built MSI, or at least verify in the `Property`,
   `ControlEvent` and `InstallExecuteSequence` tables that every input is public, mapped and validated.

A step that needs a person at the wizard (picking a file in a browse window, ticking a box on the Finish page) is
tried once at most. When it does not work at the first attempt, stop: list it for the user with the clicks to make.
Do not load desktop-control tools or script the window for it.
