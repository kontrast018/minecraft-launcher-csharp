# Minecraft Launcher (C#, WinForms)

Version 0.5 — a launcher for Minecraft: Java Edition with Microsoft sign-in
and offline accounts. Java is downloaded automatically, and the game and all
data are stored next to the `.exe`.

## Features

- **Microsoft sign-in** via device code: the launcher shows a code and a link,
  and you confirm the sign-in in your browser. The token is stored encrypted
  (DPAPI) and refreshed automatically when the game starts.
- **Offline accounts**: the **Offline** button, nickname of 3–16 characters
  (letters, digits, `_`).
- Account switcher and account removal on the profile card.
- **Multiple builds**: each build has its own game version, loader, and folder
  for worlds and mods. Builds are switched on the left rail (Discord mode) or
  on the build card; the `＋` button creates a new one.
- **Mod loaders**: Vanilla, Fabric, Quilt, Forge and NeoForge. Fabric and Quilt
  are installed directly from metadata, Forge and NeoForge through the official
  installer; the required Java is downloaded automatically.
- **Mods via Modrinth**: search filtered by game version and loader, installing
  the selected mod together with its required dependencies, a list of installed
  mods, and file removal. Results show each mod's avatar, download count, and a
  description that expands when the mod is clicked.
- Automatic installation of the required Java version (Temurin JRE via Adoptium).
- Real installation progress in percent, a log, and the **Open folder** button.
- Fullscreen mode, memory allocation, and game language in settings.
- **Two interfaces** to choose from: classic dark and Discord style. They are
  switched in settings and applied after saving.
- **Holiday themes** based on the PC date: New Year, Valentine's Day, Orthodox
  Easter and Halloween change the palette and add festive artwork while keeping
  the selected interface. The New Year theme has animated snow falling behind
  the interface; the other holidays use festive drawn artwork. Can be turned
  off in settings.

## Holiday themes

The launcher checks the PC's local date at startup and every minute (if the
holiday changes while the launcher is open, the window restarts with the new
theme):

| Theme | When it is shown |
| --- | --- |
| New Year | December 15 – January 15 inclusive |
| Valentine's Day | 10 days before February 14 through 5 days after |
| Orthodox Easter | 10 days before Orthodox Easter through 5 days after |
| Halloween | 10 days before October 31 through 5 days after |

Outside these windows the regular dark theme is used. The **Holiday theme based
on PC date** checkbox in settings turns the automatic holiday styling off or on.
In the New Year theme, snowflakes of different sizes drift and fall continuously
in the background behind cards and controls, in both interfaces and on every
page.

## Microsoft sign-in

1. Click **Microsoft** on the profile card.
2. Open the link shown and enter the code.
3. Once confirmed, the account appears in the list and becomes active.

You can use your own Azure app `client_id` in settings. If the field is empty,
the launcher's built-in public client ID is used.

## Where data is stored

Everything is stored next to the executable, so the launcher can be moved
together with its folders:

```
MinecraftLauncher.exe
launcher_data/        settings, accounts, tokens, builds, downloaded Java
minecraft/            shared game versions, libraries, assets
instances/<id>/       worlds, mods and settings of an individual build
```

- `launcher_data/settings.json` — memory, language, interface, holiday themes,
  Java path.
- `launcher_data/accounts.json` — accounts and encrypted Microsoft tokens.
- `launcher_data/builds.json` — the list of builds and the selected build.
- `launcher_data/runtime/` — automatically downloaded Java.
- `minecraft/` — shared game files, libraries and assets; this is also where
  the folder of the first (vanilla) build lives.
- `instances/` — separate folders for new builds: `mods`, `saves`,
  `options.txt`. Deleting a build erases only its folder in `instances`;
  the shared game files remain.

## Interface

- Sidebar with **Play**, **Mods** and **Settings** sections.
- Account card with an avatar and a switcher.
- Build card with a selector, an **Installed / Not installed** badge, and a
  large **Play** button.
- Dark theme, including the window title bar and scrollbars (where Windows
  supports it).
- **Discord** mode: a server rail with builds, a channel list, a top bar, and a
  user panel; enabled in settings.
- The window is resizable (minimum 900×660); settings apply without a restart,
  and switching the interface applies immediately after saving.

## Builds and mods

1. Click `＋` (on the rail or the build card) and set a name, game version,
   and loader.
2. Click **Install** — the launcher downloads the game, the loader, and the
   required Java.
3. Open **Mods**, enter a name, and click **Search**. Results display the mod's
   avatar, title, and downloads; click a mod to show its description. The
   **Install** button downloads the mod and its required dependencies into that
   build's `mods` folder.
4. **Play** launches the selected build; worlds and mods are separate for each
   build.

The Mods section is unavailable for vanilla builds — first create a build with
Fabric, Quilt, Forge or NeoForge.

## Building

You need the .NET 8 SDK (https://dotnet.microsoft.com/download). Then, in the
`MinecraftLauncher` folder:

```
dotnet publish -c Release
```

Output: `bin\Release\net8.0-windows\win-x64\publish\MinecraftLauncher.exe`.
It is a single file and runs without installing .NET.

The installer is built with [Inno Setup 6](https://jrsoftware.org/isinfo.php)
after `dotnet publish`, from the repository root:

```
iscc installer.iss
```

## Ready builds

Ready-to-use builds are attached to
[GitHub Releases](https://github.com/kontrast018/minecraft-launcher-csharp/releases/latest):

- **Portable** — a single `.exe`; data is created next to it.
- **Setup** — Inno Setup installer. Installs the launcher to
  `%LOCALAPPDATA%\Programs\Minecraft Launcher` by default, creates shortcuts,
  and keeps data next to the installed `.exe`. Uninstalling the launcher does
  not erase worlds and settings.

## Status

The code builds (`dotnet build -c Release`) with no warnings and runs: all
pages, both interfaces, builds, searching and installing mods via Modrinth
together with dependencies, installing Fabric/Forge/NeoForge, adding,
switching and removing accounts, resizing the window, and all holiday themes
(date windows, palettes, festive artwork and New Year snowfall animation) have
been verified. If an unhandled error occurs, a `crash.log` is created next to
the `.exe`.
