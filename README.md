# Nuvol9 Browser Picker (Windows)

A small, auditable link router for Windows. Set it as your default browser and every link you click
(in Outlook, Teams, Slack, a PDF, anywhere) comes here first. It then opens the link in the browser
or browser profile your rules say, or shows a quick picker.

It does the same job as tools like Browser Tamer, but the whole thing is a few hundred lines of C#
you can read in an afternoon.

## What it does

- **Registers as a browser** for your Windows user only (HKCU, no admin rights).
- **Finds your browsers** the way Windows does (`StartMenuInternet` in the registry), including
  each **Chrome, Edge, Brave, Vivaldi and Firefox profile** as its own entry.
- **Rules**, checked top to bottom, first match wins:
  | Match by    | Example pattern                        | Matches |
  |-------------|----------------------------------------|---------|
  | Domain      | `github.com, azure.com`                | the domain and every subdomain |
  | UrlContains | `/teams/`                              | text anywhere in the link |
  | UrlPrefix   | `https://portal.azure.com/`            | links that start with it |
  | Regex       | `^https://(dev\|qa)\.contoso\.com/`    | .NET regular expression |
  | SourceApp   | `outlook, ms-teams`                    | the app that opened the link (best effort) |
- **Picker** near your mouse when no rule matches: keys `1`–`9` pick, `Esc` cancels,
  "Always open *host* in the browser I pick" saves a rule. **Hold Shift** while clicking any link
  to get the picker even when a rule matches.
- **Outlook Safe Links** are understood: rules match the real destination. By default the wrapped
  link is still opened, so Microsoft's click-time scan still runs; you can turn on "open the real link".
- **Fallback**: choose a browser for links no rule matches, or keep the picker.

## Security notes

- **No network access.** The app never makes a network call (search the code for `Http`, `Socket`,
  `WebClient`: there are none).
- **No third-party packages.** The app uses only .NET and Windows. The test project uses MSTest,
  which is Microsoft's, and it is never shipped.
- **Only web links are opened.** Incoming arguments must be `http`, `https`, or a local web page
  (`.html`, `.htm`, `.pdf`, ...). Anything else (`javascript:`, `file://...exe`, other protocols) is
  refused.
- **No argument injection.** Browsers are started with `ProcessStartInfo.ArgumentList`, so a link is
  always passed as one quoted argument.
- **Everything is local and per-user:** registry keys under `HKEY_CURRENT_USER` and one JSON file at
  `%APPDATA%\Nuvol9\BrowserPicker\config.json`.
- **Windows keeps the last word.** Windows doesn't let any app make itself the default browser.
  You choose it yourself in Settings.

## Requirements

- Windows 10 or 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) to build

## Build

```powershell
dotnet build -c Release
dotnet test
```

To try it without installing:

```powershell
dotnet run --project src\BrowserPicker                         # settings window
dotnet run --project src\BrowserPicker -- https://github.com   # route a link
dotnet run --project src\BrowserPicker -- --pick https://github.com
```

## Install

From the repo folder in PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\install.ps1
```

This will:

1. Publish a single `Nuvol9BrowserPicker.exe` to `%LOCALAPPDATA%\Programs\Nuvol9BrowserPicker`
   (add `-SelfContained` to bundle the .NET runtime, or `-InstallDir` for another folder).
2. Add a Start menu shortcut, "Nuvol9 Browser Picker", that opens the settings window.
3. Register the app as a browser and open **Settings > Apps > Default apps**.

Then, in that Settings page, set **Nuvol9 Browser Picker** as the default for **HTTP** and
**HTTPS** (and `.html` if you like). On Windows 11 you can just click "Set default".

The registry points at the exe's location, so if you move it, run `Nuvol9BrowserPicker.exe --register` again.

### Manual install

```powershell
dotnet publish src\BrowserPicker -c Release -r win-x64 -p:PublishSingleFile=true --self-contained false -o C:\Tools\BrowserPicker
C:\Tools\BrowserPicker\Nuvol9BrowserPicker.exe --register
```

## Use

1. Open **Nuvol9 Browser Picker** from the Start menu.
2. **Browsers** tab: check the list. Use "Duplicate as custom" to make variants such as
   "Chrome incognito" (`--incognito`) or "Edge InPrivate" (`--inprivate`), and "Edit" to hide
   ones you never use.
3. **Rules** tab: add rules, e.g. `Domain: dev.azure.com → Edge (Work)`,
   `SourceApp: outlook → Edge (Work)`, `Domain: youtube.com → Firefox`.
4. **General** tab: pick what happens when nothing matches, and use "Test a link" to check rules.
5. Click **Save**.

### Command line

| Command | What it does |
|---------|--------------|
| `Nuvol9BrowserPicker.exe` | Open settings |
| `Nuvol9BrowserPicker.exe <url>` | Route a link (this is what Windows calls) |
| `Nuvol9BrowserPicker.exe --pick <url>` | Always show the picker |
| `Nuvol9BrowserPicker.exe --register [--quiet]` | Register as a browser for this user |
| `Nuvol9BrowserPicker.exe --unregister [--quiet]` | Remove every registry entry it made |

## Uninstall

First pick another default browser in **Settings > Apps > Default apps**, then:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\uninstall.ps1                  # keep your rules
powershell -ExecutionPolicy Bypass -File scripts\uninstall.ps1 -RemoveSettings  # delete rules too
```

### Registry entries it creates (all under `HKEY_CURRENT_USER`)

- `Software\Classes\Nuvol9BrowserPicker.Url` and `...Nuvol9BrowserPicker.Html` (how to open links / pages)
- `Software\Clients\StartMenuInternet\Nuvol9BrowserPicker` (the browser registration and its Capabilities)
- `Software\RegisteredApplications` value `Nuvol9BrowserPicker`
- `Software\Classes\.htm|.html|.xhtml|.shtml\OpenWithProgids` value `Nuvol9BrowserPicker.Html`

`--unregister` (and the uninstall script) remove all of them.

## Project layout

```
src/BrowserPicker.Core/   rules, URL checks, config file (platform-neutral, unit tested)
src/BrowserPicker/        Windows app: registry, browser discovery, picker and settings windows
tests/                    MSTest unit tests for the core
scripts/                  install.ps1 / uninstall.ps1
```

## Known limits

- **SourceApp** rules use the process that launched the app. Outlook, Teams and most desktop apps
  launch links directly, but when Windows brokers the launch (some UWP / Store apps) the parent can
  be `explorer` or `svchost`, and the rule won't match.
- Firefox profiles are started with `-P <name>`; if that profile isn't running, Firefox opens it.
