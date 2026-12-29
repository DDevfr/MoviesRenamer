# MoviesRenamer

**English** | [Français](README.fr.md)

MoviesRenamer is a free, open-source movie and TV series file renamer for Windows and Linux. It renames your video files using TMDB or OMDb metadata.

## Table of contents

- [Overview](#overview)
- [Installation (end user)](#installation-end-user)
  - [Windows](#windows)
  - [Linux](#linux)
  - [First launch](#first-launch)
  - [Updating](#updating)
- [Quick start](#quick-start)
- [Step-by-step developer setup](#step-by-step-developer-setup)
  - [Windows 10/11](#windows-1011)
  - [Linux (Ubuntu 24.04 / Zorin OS 18)](#linux-ubuntu-2404--zorin-os-18)
  - [VS Code extensions](#vs-code-extensions)
  - [Checking the installation](#checking-the-installation)
- [Project structure](#project-structure)
- [Prerequisites](#prerequisites)
- [Building](#building)
- [Running the application](#running-the-application)
- [Publishing a standalone build (Windows / Linux)](#publishing-a-standalone-build-windows--linux)
- [Configuration](#configuration)
  - [Two files, two roles](#two-files-two-roles)
  - [Path resolution (`SettingsManager`)](#path-resolution-settingsmanager)
  - [Getting started as a new user](#getting-started-as-a-new-user)
- [Technical architecture](#technical-architecture)
  - [IMovieApi interface](#imovieapi-interface)
  - [Search pipeline (MovieSearchService)](#search-pipeline-moviesearchservice)
  - [Audio track language detection (AudioTrackExtractor)](#audio-track-language-detection-audiotrackextractor)
  - [Language resolution level](#language-resolution-level)
  - [OMDb → MovieInformation mapping](#omdb--movieinformation-mapping)
  - [Choosing the movie candidate](#choosing-the-movie-candidate)
  - [MVVM (Avalonia)](#mvvm-avalonia)
  - [Interface language](#interface-language)
  - [File drag and drop](#file-drag-and-drop)
  - [Collapsing the Movie Match / Activity Log panels](#collapsing-the-movie-match--activity-log-panels)
  - [Resizing the Movie Match / Activity Log panels](#resizing-the-movie-match--activity-log-panels)
  - [Pinned folder in Original Files](#pinned-folder-in-original-files)
  - [Logging](#logging)
  - [NuGet dependencies](#nuget-dependencies)
- [Action guide](#action-guide)
  - [Workflow](#workflow)
- [Series mode](#series-mode)
- [Format tokens](#format-tokens)
- [Tests](#tests)
- [Troubleshooting](#troubleshooting)
- [Project history](#project-history)
- [License](#license)

---

## Overview

Cross-platform video file renaming tool. The user selects video files, the application queries a metadata API (TMDB or OMDb), suggests a movie candidate (another one can be picked from the result list), extracts information from the media file (codec, resolution, audio tracks), then builds a new file name from a customizable format.

**Movies mode** — the movie found, the proposed new name and the log:

![Movies screen: movie match and proposed new name](screenshots/movies-en.png)

**Series mode** — each file next to its episode:

![Series screen: files on the left, episodes found on the right](screenshots/series-en.png)

*The movies, series and names in these screenshots are made up.*

- **Multilingual interface**: French, English or Spanish, following the system language (English if it is not available) or chosen in Settings, without restarting; the log follows, file names do not change — see [Interface language](#interface-language)
- **Two metadata sources**: TMDB (The Movie Database) or OMDb (Open Movie Database — IMDB data), selectable in Settings without restarting
- **Title language**: French, English, Spanish, Italian or German, chosen in Settings; also applies to genres and to director and actor names (TMDB only) — see [IMovieApi interface](#imovieapi-interface)
- **Movie candidate selection**: the "Movie Match" card shows the best candidate found and lets you pick another movie (title, year, director) from the provider's results before renaming — see [Choosing the movie candidate](#choosing-the-movie-candidate)
- **Series mode**: a **Movies | Series** selector, to the right of the "Original Files" title, switches to renaming the episodes of a series — one row per file with the episode found next to it, the whole list renamed in one click, a file excluded or its name edited on the row, and a name format specific to series — see [Series mode](#series-mode)
- **Loading files**: **Open** button (native picker) or **drag and drop** from the OS file explorer onto the "Original Files" panel (folders and non-video extensions are ignored and counted in the log) — see [File drag and drop](#file-drag-and-drop)
- **Search status**: the "Movie Match" card distinguishes three states — `○ Pending`, `✓ Renamed` and `✗ Not found` (the provider returned no candidate, or the search failed: missing or invalid API key, network…; the error message is shown under the badge)
- **Name cleanup**: regex parsing to extract the title and year from names such as `Inception.2010.1080p.BluRay.mkv`
- **Media extraction**: audio tracks (languages), video codec, resolution via MediaInfo and TagLib — each detected audio language is rated in the log with a confidence level (`Français - Certain ●●●●●` … `? - Unknown ○○○○○`), with disputed tracks flagged and a summary per file — see [Language resolution level](#language-resolution-level)
- **Customizable format**: token system `{t}`, `{y}`, `{d}`, `{a[3]}`, etc. with a live tester in Settings — see [Format tokens](#format-tokens)
- **Copyable activity log**: the text of the ACTIVITY LOG card is selectable (mouse, `Ctrl+C`) and a **COPY** button in its header copies the current selection, or the whole log if nothing is selected
- **Collapsible panels**: the "Movie Match" and "Activity Log" cards can be collapsed/expanded independently (chevron icon in their header) — the panel left open takes the freed space, "Original Files" always keeps the same size. The startup state of "Activity Log" is configurable in Settings
- **Resizable panels**: a bar between "Movie Match" and "Activity Log" lets you enlarge either card. The chosen size can be remembered from one launch to the next (option in Settings), and a Settings button restores the default size
- **Pinnable folder in Original Files**: when all opened files share the same folder, its path is shown in the panel header, next to a **Pin** checkbox that keeps it as the starting folder of the next Open and makes it survive a Clear, even with an empty list — see [Pinned folder in Original Files](#pinned-folder-in-original-files)
- **Cross-platform**: Windows and Linux (Zorin OS / Ubuntu), single Avalonia user interface

---

## Installation (end user)

To use the application without a development environment. Ready-to-use builds are published on the repository's **Releases** page: download the archive matching your system. **Nothing else to install**: the .NET runtime and MediaInfo are included.

Optional check of the downloaded archive, with the `.sha256` file published next to it (placed in the same folder):
```bash
sha256sum -c MoviesRenamer-<version>-linux-x64.tar.gz.sha256
```
On Windows (PowerShell): `Get-FileHash MoviesRenamer-<version>-win-x64.zip`, then compare with the content of the `.sha256`.

### Windows

1. Download `MoviesRenamer-<version>-win-x64.zip` (Windows 10/11, 64-bit).
2. Extract the archive into a folder, for example `%LOCALAPPDATA%\MoviesRenamer`.
3. Run `MoviesRenamer.Avalonia.exe`.

The executable is not signed: on first launch, Windows SmartScreen may show "Windows protected your PC". Click **More info**, then **Run anyway**.

### Linux

For Ubuntu 24.04, Zorin OS 18 and their derivatives (64-bit, X11 or Wayland graphical session):

```bash
mkdir -p ~/.local/opt/MoviesRenamer
tar -xzf MoviesRenamer-<version>-linux-x64.tar.gz -C ~/.local/opt/MoviesRenamer
~/.local/opt/MoviesRenamer/MoviesRenamer.Avalonia
```

Shortcut in the applications menu (optional):

```bash
mkdir -p ~/.local/share/icons/hicolor/128x128/apps ~/.local/share/applications
cp ~/.local/opt/MoviesRenamer/moviesrenamer.png ~/.local/share/icons/hicolor/128x128/apps/
cat > ~/.local/share/applications/moviesrenamer.desktop <<EOF
[Desktop Entry]
Type=Application
Name=Movies Renamer
Comment=Rename video files using TMDB / OMDb metadata
Exec=$HOME/.local/opt/MoviesRenamer/MoviesRenamer.Avalonia
Icon=moviesrenamer
Terminal=false
Categories=AudioVideo;Video;
StartupWMClass=MoviesRenamer.Avalonia
EOF
```

`StartupWMClass` links the application window to this shortcut (right icon in the taskbar).

### First launch

The application creates its configuration file in the user's folder: `~/.config/MoviesRenamer/AppSettings.json` on Linux, `%USERPROFILE%\Documents\MoviesRenamer\AppSettings.json` on Windows. All that is left is to enter a TMDB or OMDb API key in the **Settings** screen — see [Getting started as a new user](#getting-started-as-a-new-user).

### Updating

Download the new archive and replace the files in the installation folder. The configuration and API keys, stored outside this folder, are kept.

---

## Quick start

**Prerequisites**: .NET 10.0 SDK — Linux also requires `libmms0` and `libzen0t64` (see [Prerequisites](#prerequisites))

Brand-new machine with nothing installed: follow [Step-by-step developer setup](#step-by-step-developer-setup) first.

```bash
# Build
dotnet build

# Run
dotnet run --project MoviesRenamer.Avalonia

# Tests
dotnet test MoviesRenamer.Tests
```

On first launch, enter a TMDB or OMDb API key in the **Settings** screen — see [Getting started as a new user](#getting-started-as-a-new-user).

---

## Step-by-step developer setup

To start from a machine with nothing installed. At the end, the project builds, the tests pass and the application starts from VS Code.

| Tool | Role | Windows | Linux |
|---|---|---|---|
| Git | Get the source code | `winget` | `apt` |
| .NET 10 SDK | Build, run, test; includes the NuGet client | `winget` | `apt` |
| VS Code | Editor, debugging, test explorer | `winget` | `.deb` package |
| MediaInfo | Reading video file metadata | nothing to install (provided by NuGet) | provided by NuGet, plus `libmms0` and `libzen0t64` through `apt` (required) |

NuGet does not need to be installed separately: the client is built into the .NET SDK. The project's packages are downloaded from nuget.org on the first `dotnet restore` (or `dotnet build`).

### Windows 10/11

All commands are run in a **PowerShell** terminal. `winget` ships with Windows 11 and recent Windows 10; if it is missing, install "App Installer" from the Microsoft Store.

1. **Git**:
   ```powershell
   winget install --id Git.Git -e
   ```
2. **.NET 10 SDK** (runtime, compiler and NuGet client):
   ```powershell
   winget install --id Microsoft.DotNet.SDK.10 -e
   ```
3. **VS Code**:
   ```powershell
   winget install --id Microsoft.VisualStudioCode -e
   ```
4. **Close and reopen the terminal**, so that `git`, `dotnet` and `code` are found in the `PATH`.
5. **Get the source code**:
   ```powershell
   git clone <repository-url> MoviesRenamer
   cd MoviesRenamer
   ```

MediaInfo needs nothing installed on Windows: the `MediaInfo.Core.Native` NuGet package (a dependency of `MediaInfo.Wrapper.Core`) already contains the native `win-x64` library.

### Linux (Ubuntu 24.04 / Zorin OS 18)

Zorin OS 18 is based on Ubuntu 24.04 (Noble): the same commands apply. They are run in a terminal.

1. **Git**:
   ```bash
   sudo apt update
   sudo apt install -y git
   ```
2. **.NET 10 SDK** (runtime, compiler and NuGet client), available in the official Ubuntu 24.04 repositories (`noble-updates`):
   ```bash
   sudo apt install -y dotnet-sdk-10.0
   ```
   If the package cannot be found (other distribution), Microsoft's official script installs the SDK into `~/.dotnet`:
   ```bash
   wget https://dot.net/v1/dotnet-install.sh
   bash dotnet-install.sh --channel 10.0
   echo 'export DOTNET_ROOT="$HOME/.dotnet"; export PATH="$DOTNET_ROOT:$PATH"' >> ~/.bashrc
   source ~/.bashrc
   ```
3. **MediaInfo dependencies** (required — see [Prerequisites](#prerequisites)):
   ```bash
   sudo apt install -y libmms0 libzen0t64
   ```
4. **VS Code**: download the `.deb` package from https://code.visualstudio.com/download, then install it from the download folder. The installation offers to add the Microsoft repository, which enables automatic updates through `apt`:
   ```bash
   sudo apt install -y ./code_*_amd64.deb
   ```
5. **Get the source code**:
   ```bash
   git clone <repository-url> MoviesRenamer
   cd MoviesRenamer
   ```

The Avalonia interface needs a graphical session (X11 or Wayland); over SSH, see [Troubleshooting](#troubleshooting).

### VS Code extensions

Open the project folder with `code .` (from `MoviesRenamer/`), then install the extensions from the Extensions panel (`Ctrl+Shift+X`) or from the command line:

| Extension | Identifier | Role |
|---|---|---|
| C# Dev Kit | `ms-dotnettools.csdevkit` | **Required**: IntelliSense, solution explorer, build, debugging and test explorer (also installs `ms-dotnettools.csharp`) |
| Avalonia for VS Code | `AvaloniaTeam.vscode-avalonia` | Recommended: completion and preview for `.axaml` files |
| NuGet Gallery | `patcx.vscode-nuget-gallery` | Optional: search, add and update NuGet packages through a graphical interface |
| Claude Code / GitHub Copilot Chat | `anthropic.claude-code` / `GitHub.copilot-chat` | Optional: AI assistants; they apply the repository rules described in `AGENTS.md` |

```bash
code --install-extension ms-dotnettools.csdevkit
code --install-extension AvaloniaTeam.vscode-avalonia
code --install-extension patcx.vscode-nuget-gallery
```

Without an extension, a NuGet package is added from the command line with `dotnet add <project> package <Name>`. Any new dependency must be reported in [NuGet dependencies](#nuget-dependencies).

### Checking the installation

From the `MoviesRenamer/` folder:

```bash
git --version
dotnet --list-sdks                            # should show a 10.0.x line
dotnet restore                                # downloads the NuGet packages
dotnet build
dotnet test MoviesRenamer.Tests               # all tests should pass
dotnet run --project MoviesRenamer.Avalonia   # opens the main window
```

To run and debug from VS Code: `F5`, choose the **C#** debugger, then the `MoviesRenamer.Avalonia` project. On first launch, enter an API key in **Settings** — see [Getting started as a new user](#getting-started-as-a-new-user).

---

## Project structure

```
MoviesRenamer.sln
├── Directory.Build.props            # AssemblyVersion/FileVersion shared by all projects (read by ApplicationInfo.cs)
├── Directory.Build.targets          # Disables the symlink target of MediaInfo.Core.Native (MSB6003 warnings)
├── README.fr.md / README.md        # Documentation (French / English), with an identical structure
├── AGENTS.md                        # AI agent instructions (single source)
├── CLAUDE.md                        # Imports AGENTS.md for Claude Code
├── .github/copilot-instructions.md  # Points to AGENTS.md for GitHub Copilot
├── MoviesRenamer.Core/              # Shared business logic (net10.0)
│   ├── Interfaces/
│   │   ├── IAudioTrackExtractor.cs
│   │   ├── IBuildEpisodeFileName.cs # Builds the name of an episode
│   │   ├── IBuildFileName.cs
│   │   ├── IConfigProvider.cs
│   │   ├── IEpisodeFileNameParser.cs
│   │   ├── IEpisodeRenamer.cs
│   │   ├── IFileNameCleaner.cs
│   │   ├── ILogger.cs
│   │   ├── IMovieApi.cs             # Interface shared by the TMDB and OMDb providers
│   │   ├── ISeriesApi.cs            # Interface shared by the TMDB and OMDb series providers
│   │   ├── ISeriesSearchService.cs
│   │   ├── IVideoCodecExtractor.cs
│   │   └── IVideoResolutionExtractor.cs
│   ├── Localization/                # CoreTexts.resx (English, fallback), .fr.resx, .es.resx: log and error texts
│   ├── InterfaceLanguages.cs        # Interface languages and choice of the one to apply (setting, otherwise system, otherwise English)
│   ├── TmdbApi.cs                   # TMDB client (implements IMovieApi)
│   ├── ApiKeyGuard.cs               # Message shared by the providers when the API key is missing
│   ├── MovieTitleLanguages.cs       # Languages offered for titles (French by default): to add one in Latin script, extend `All`, `DisplayName` and the text files
│   ├── MovieMatchFinder.cs          # Movie with the same title and year as the file, among TMDB results
│   ├── MovieTitleSelector.cs        # Choice between the title in the chosen language and the English title (TMDB)
│   ├── PersonNameSelector.cs        # Choice between the title-language and English name of a director or actor (TMDB)
│   ├── OmdbApi.cs                   # OMDb/IMDB client (MovieCollection.OpenMovieDatabase)
│   ├── MovieSearchService.cs        # Orchestration: cleanup → API → extraction → build
│   ├── FileNameCleaner.cs           # Regex cleanup (title, year, extension)
│   ├── BuildFileName.cs             # Builds the formatted name (tokens)
│   ├── FileRenamer.cs               # Physical rename on disk
│   ├── FileNameSanitizer.cs        # Characters forbidden in a file name (movies and series)
│   ├── Series/                      # Series mode
│   │   ├── EpisodeMarkerDetector.cs    # Season and episode(s) in a file name (S01E05, 1x05, Season 1 Episode 5)
│   │   ├── EpisodeFileNameParser.cs    # Series, year, season and episode(s) of a file
│   │   ├── EpisodeFile.cs              # Model — what the file name says
│   │   ├── EpisodeFileSorter.cs        # Sorts files by series, season, then episode
│   │   ├── SeriesInformation.cs        # Models — series and episode
│   │   ├── SeriesMatchFinder.cs        # Series that best matches the file name
│   │   ├── TmdbSeriesApi.cs            # TMDB client for series (implements ISeriesApi)
│   │   ├── OmdbSeriesApi.cs            # OMDb/IMDB client for series (implements ISeriesApi)
│   │   ├── SeriesSearchService.cs      # Orchestration: files → series → seasons → episodes → names
│   │   ├── SeriesSearchResult.cs       # Models — result per file and per series
│   │   ├── SeriesFileFormat.cs         # Default episode format
│   │   ├── BuildEpisodeFileName.cs     # Builds the name of an episode (tokens)
│   │   └── EpisodeRenamer.cs           # Renames the list on disk
│   ├── AudioTrackExtractor.cs       # Audio track/language extraction (MediaInfo + TagLib) + VideoLanguage class
│   ├── AudioTrackMetadata.cs        # Audio track fields read by MediaInfo (Title, Language/String, Language/String3, Default)
│   ├── AudioTrackExclusionRules.cs  # Excluded tracks: commentary and audio description (AD, Audio Description, Vidéodescription…)
│   ├── TrackLanguageConflictResolver.cs # Settles a Title / Language disagreement (English Language → Title, otherwise Language)
│   ├── CopiedTrackTitleDetector.cs  # Title copied onto tracks of different languages → ignored
│   ├── UnreliableTrackLanguageDetector.cs # Language copied or crossed between tracks → ignored in favour of the Title
│   ├── TitleIsoCodeCredibility.cs   # ISO code in a Title: real language or plain common word (Cat, Mon, Fin…)
│   ├── LanguageResolution.cs        # Confidence level of the language detected for an audio track (Certain → Unknown)
│   ├── VideoCodecExtractor.cs       # Video codec extraction (MediaInfo)
│   ├── VideoResolutionExtractor.cs  # Resolution extraction (MediaInfo, TagLib fallback)
│   ├── MediaInfoSession.cs          # Single file opening (MediaInfo + symlink + TagLib handle) shared by the 3 extractors
│   ├── MediaInfoPathHelper.cs       # Temporary symlink to work around non-ASCII paths on Linux
│   ├── LanguagesByCountry.cs        # English country names + free-text aliases (VF, TrueFrench, QC, ...) -> language
│   ├── LanguagesByIso6392.cs        # ISO 639-2 (alpha-3) codes + related country-code heuristics + MediaInfo Language/String3 codes (strict equality)
│   ├── LanguagesByIso31661.cs       # ISO 3166-1 (alpha-2) country codes + related ISO 639-1 language codes
│   ├── LanguagesByIso6391.cs        # ISO 639-1 language codes: the movie's original language provided by TMDB
│   ├── FileNameInformation.cs       # Model — information extracted from the file name
│   ├── MovieInformation.cs          # Model — movie metadata
│   ├── AppSettingsModel.cs          # AppSettingsData + AppSettingsRoot model
│   ├── SettingsManager.cs           # Path resolution (shipped template ↔ user file), seeding on first launch, JSON Load/Save via System.Text.Json
│   ├── ConfigProvider.cs            # OS-aware (Linux/Windows) path of the user config file, used by SettingsManager
│   ├── ConsoleLogger.cs             # Console logger (used neither by the application nor by the tests)
│   └── ApplicationInfo.cs           # Main window title (name + version of the entry assembly)
├── MoviesRenamer.Avalonia/          # Windows + Linux user interface (net10.0)
│   ├── Assets/                      # Application icons (MoviesRenamer.ico: Windows exe; MoviesRenamer.png: window and Linux shortcut) and TMDB logo (TmdbLogo.png, About)
│   ├── Localization/                # UiTexts.resx (English, fallback), .fr.resx, .es.resx: window and ViewModel texts
│   ├── Views/
│   │   ├── MainWindow.axaml(.cs)    # Main window (MVVM)
│   │   ├── SeriesView.axaml(.cs)       # Series screen: files on the left, episodes on the right
│   │   ├── ModeSelector.axaml(.cs)     # Movies | Series selector
│   │   ├── SettingsWindow.axaml(.cs)# Settings
│   │   └── VersionWindow.axaml(.cs) # About
│   ├── ViewModels/
│   │   ├── AppModeViewModel.cs         # Displayed mode and commands of the header buttons
│   │   ├── SeriesViewModel.cs          # State of the Series screen
│   │   ├── EpisodeRowViewModel.cs      # One row: file and episode, exclusion, name editing
│   │   ├── SeriesCandidateViewModel.cs # Series offered by "Choose another series"
│   │   ├── ObservableViewModel.cs      # Base of the Series mode ViewModels
│   │   └── MainViewModel.cs         # Main ViewModel + RelayCommand + FileEntryViewModel / MovieCandidateItemViewModel
│   ├── Services/
│   │   ├── DroppedFilesExtractor.cs # Drag and drop: IDataTransfer -> valid video paths + ignored item counters
│   │   ├── InterfaceLanguageService.cs # IInterfaceLanguageService: applies the interface language to the whole application
│   │   ├── PanelSplitLayout.cs      # Movie Match / Activity Log height split (Star weights, default 2*/1.3*, bounds, Reset)
│   │   ├── PanelSplitStore.cs       # IPanelSplitStore + SettingsPanelSplitStore: proportion remembered in the settings (when the option is checked)
│   │   ├── AppModeStore.cs             # IAppModeStore + SettingsAppModeStore: last mode used
│   │   ├── SeriesSearchServiceFactory.cs # Assembles the series search from the settings
│   │   ├── VideoFilePicker.cs          # File picker of Series mode
│   │   └── SupportedVideoFileTypes.cs# Single source of video extensions (Open picker + drag & drop filtering)
│   ├── ObservableCollectionLogger.cs# Logger bound to the log ObservableCollection
│   ├── GlobalUsings.cs
│   ├── Program.cs
│   ├── App.axaml(.cs)
│   └── AppSettings.json             # Configuration template (empty keys) — copied next to the exe, seeds the user file; see Configuration
├── MoviesRenamer.Tests/             # MSTest unit tests (net10.0)
│   ├── FileNameCleanerTests.cs
│   ├── AudioTrackExtractorTests.cs
│   ├── AudioTrackExtractorFileTests.cs # Detection on real MKV/MP4 files read by MediaInfo and TagLib ([DoNotParallelize] class)
│   ├── MinimalMediaFile.cs          # Generates these test files (metadata only, no video committed)
│   ├── LanguageResolutionTests.cs   # Label, gauge and lowering of the confidence levels
│   ├── LanguagesByIso6392Tests.cs   # Exact lookup of the ISO 639-2 codes provided by MediaInfo (Language/String3)
│   ├── AudioTrackExclusionRulesTests.cs # Real audio description and commentary variants, and false positives to avoid
│   ├── TrackLanguageConflictResolverTests.cs # Title / Language settling rule
│   ├── CopiedTrackTitleDetectorTests.cs # Detection of copied Titles
│   ├── UnreliableTrackLanguageDetectorTests.cs # Detection of copied or crossed Languages
│   ├── BuildFileNameTests.cs        # Movie tokens, lists and separators, missing values
│   ├── FileRenamerTests.cs
│   ├── DroppedFilesExtractorTests.cs# Partitioning of dropped items (video files / folders / unsupported extensions)
│   ├── MainViewModelTests.cs        # AddFiles / OnFilesDropped / common folder / panel heights ([DoNotParallelize] class)
│   ├── MainViewModelSearchTests.cs  # RENAME after a successful, failed or running search, or if the file is gone; SEARCH after RENAME ([DoNotParallelize] class)
│   ├── MainWindowPanelSplitterTests.cs # The GridSplitter of the real MainWindow sends the heights back to the ViewModel ([DoNotParallelize] class)
│   ├── PanelSplitLayoutTests.cs     # Default weights, bounds, Reset
│   ├── SettingsPanelSplitStoreTests.cs # Reading/writing the proportion depending on the "Remember" option
│   ├── SettingsManagerTests.cs      # Older configuration files: default value of each missing setting
│   ├── SettingsWindowTitleLanguageTests.cs # "Title language" list of the real SettingsWindow ([DoNotParallelize] class)
│   ├── InterfaceLanguagesTests.cs   # System language, explicit choice, invalid value
│   ├── InterfaceLanguageSwitchTests.cs # "Interface language" list and switching without restarting ([DoNotParallelize] class)
│   ├── LocalizationResourcesTests.cs # Text files complete in every language, file names unchanged
│   ├── VersionWindowTests.cs        # TMDB logo and notice in the real VersionWindow ([DoNotParallelize] class)
│   ├── DefaultFontTests.cs          # The default font is shipped with the application
│   ├── MissingApiKeyTests.cs        # Startup and search without an API key ([DoNotParallelize] class)
│   ├── MovieTitleLanguagesTests.cs  # Reading the language code, French by default
│   ├── MovieMatchFinderTests.cs     # Recognizing a movie by its title and year
│   ├── MovieTitleSelectorTests.cs   # Fallback to the English title when the title is not in Latin script
│   ├── PersonNameSelectorTests.cs   # Rule choosing between the title-language and English name (real TMDB cases)
│   ├── TmdbJsonDeserializationTests.cs # TMDbLib reading of the recorded TMDB responses (safeguard for version upgrades)
│   ├── EpisodeMarkerDetectorTests.cs # Recognized numbering forms, and false positives to avoid
│   ├── EpisodeFileNameParserTests.cs # Cleaned series name, unrecognized files
│   ├── EpisodeFileSorterTests.cs   # Sorting by season then episode
│   ├── BuildEpisodeFileNameTests.cs # Series tokens, multiple episodes, missing values
│   ├── SeriesMatchFinderTests.cs   # Choice of the series from the title and year
│   ├── SeriesSearchServiceTests.cs # File/episode matching, duplicates, other series, other format, exclusion, manual name
│   ├── EpisodeRenamerTests.cs      # A failure does not stop the others, nothing overwritten
│   ├── SeriesModeTests.cs          # Mode switch on the real MainWindow ([DoNotParallelize] class)
│   ├── SeriesViewModelTests.cs     # Search, rename, exclusion and typing a name ([DoNotParallelize] class)
│   ├── TestSettingsFile.cs          # Temporary configuration file, for the duration of a test
│   ├── AvaloniaTestSetup.cs         # [AssemblyInitialize]: headless Avalonia environment + dedicated dispatch loop
│   ├── MSTestSettings.cs            # Method-level parallelization
│   ├── AppSettings.json             # Test configuration (OMDB provider + dummy key), targeted by SettingsManager.PathOverride
│   └── TestData/Tmdb/               # Recorded TMDB responses (Inception: search + movie details with credits), read by TmdbJsonDeserializationTests
├── screenshots/                     # Screenshots of the READMEs, in French (-fr) and English (-en)
├── LICENSE                          # GPL-3.0 license
├── publish-windows.sh               # Standalone win-x64 publishing (zip + .sha256)
└── publish-linux.sh                 # Standalone linux-x64 publishing (tar.gz + .sha256, embedded libmediainfo)
```

---

## Prerequisites

- **.NET 10.0 SDK**
- **Windows 10/11** or **Linux/Zorin OS 18** (requires an X11 or Wayland server)
- On Linux only:

```bash
sudo apt install libmms0 libzen0t64
```

> During development (`dotnet build` / `dotnet run`), `libmediainfo.so` and `libzen.so.0` come from the `MediaInfo.Core.Native` NuGet package (`runtimes/linux-x64` folder, resolved automatically by .NET since version 26.10): the system MediaInfo library is no longer used. Since `libmediainfo.so` has no `RUNPATH`, its `libzen.so.0` and `libmms.so.0` dependencies are still looked up in the system, hence these two packages. The build published by `publish-linux.sh` ships its own copies and does not need them — see [Publishing a standalone build (Windows / Linux)](#publishing-a-standalone-build-windows--linux).

---

## Building

```bash
# The whole solution
dotnet build

# A specific project
dotnet build MoviesRenamer.Avalonia
dotnet build MoviesRenamer.Tests
```

---

## Running the application

```bash
dotnet run --project MoviesRenamer.Avalonia
```

A published standalone build (Windows or Linux) can also be run directly, without the SDK (see next section).

---

## Publishing a standalone build (Windows / Linux)

Two scripts, run from Linux, each produce an archive ready to distribute, along with its SHA-256 checksum. Whoever gets it has **nothing to install** (neither .NET nor MediaInfo) — see [Installation (end user)](#installation-end-user).

| Script | Archive produced in `publish/` | Content |
|---|---|---|
| `./publish-windows.sh` | `MoviesRenamer-<version>-win-x64.zip` + `.sha256` | `MoviesRenamer.Avalonia.exe`, `AppSettings.json` |
| `./publish-linux.sh` | `MoviesRenamer-<version>-linux-x64.tar.gz` + `.sha256` | `MoviesRenamer.Avalonia`, `libmediainfo.so`, `libzen.so.0`, `libmms.so.0`, `AppSettings.json`, `moviesrenamer.png` |

Each script first runs the tests (`dotnet test MoviesRenamer.Tests`) and stops if they fail, reads the version from `Directory.Build.props`, then runs:

```bash
dotnet publish MoviesRenamer.Avalonia/MoviesRenamer.Avalonia.csproj \
  -c Release -r <win-x64|linux-x64> --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:PublishReadyToRun=true \
  -p:DebugType=None \
  -o publish/<win-x64|linux-x64>
```

- `--self-contained true`: embedded .NET runtime, nothing to install on the target machine
- `PublishSingleFile` + `IncludeNativeLibrariesForSelfExtract`: a single executable, native libraries extracted temporarily at startup
- `DebugType=None`: no `.pdb` file shipped
- `OutputType` is `WinExe` in `MoviesRenamer.Avalonia.csproj`: on Windows, the application opens without a command-line window (no effect on Linux)
- **Do not enable `PublishTrimmed`**: MediaInfo.Wrapper.Core and Avalonia do not support trimming (reflection crash)
- `AppSettings.json` (the **template**, empty keys) is added to the archive; on first launch it seeds the user configuration file — see [Configuration](#configuration)

**MediaInfo on Windows**: the `MediaInfo.Core.Native` package provides `runtimes/win-x64/native/` (`libmediainfo.dll`, curl, OpenSSL…), picked by `-r win-x64` and embedded in the exe. Prerequisite on the build machine: `zip` (`sudo apt install zip`), which produces the archive.

**MediaInfo on Linux**: the package provides `runtimes/linux-x64/native/` (`libmediainfo.so`, `libzen.so.0`), picked by `-r linux-x64`. Embedded in the single-file bundle, these libraries would be extracted to `~/.cache` at launch, and `libmediainfo.so`, which has no `RUNPATH`, would then look up its dependencies in the system. The `KeepMediaInfoOutsideSingleFileBundle` MSBuild target (`MoviesRenamer.Avalonia.csproj`) therefore keeps them next to the executable (a folder searched at load time); `publish-linux.sh` adds `libmms.so.0`, taken from the build system since the package does not ship it, then sets the `RUNPATH` of `libmediainfo.so` to `$ORIGIN` with `patchelf`, so that it finds `libzen.so.0` and `libmms.so.0` next to it. Its other dependencies (`libcurl-gnutls`, `libz`, `libstdc++`…) are present on any Ubuntu 24.04 / Zorin OS 18 desktop installation: the archive targets these distributions and their derivatives. If the library still fails to load, the application does not crash and uses the TagLib fallback (empty video codec). Prerequisites on the build machine: `sudo apt install patchelf libmms0`.

**Publishing a Release** (by hand, on Gitea or GitHub):
1. Update the version in `Directory.Build.props`, then run `./publish-windows.sh` and `./publish-linux.sh`.
2. Create and push the version tag: `git tag v<version>` then `git push origin v<version>`.
3. On the repository's **Releases** page, create a Release on this tag, with release notes taken from the new rows of [Project history](#project-history).
4. Attach both archives and their `.sha256` files.

Archives are never committed: `publish/` is in `.gitignore`.

---

## Configuration

### Two files, two roles

| File | Tracked by Git? | Role |
|---|---|---|
| `MoviesRenamer.Avalonia/AppSettings.json` | **yes** | **Template** shipped with the application (copied next to the executable via `CopyToOutputDirectory`). Empty keys. Only used as a seed and as a fallback. Never put an API key in it. |
| **User** configuration file (see paths below) | **no** (outside the repository) | File actually read and written by the application: interface language, provider, API keys, title language, initial directory, theme, rename format, interface preferences. It is also what the **Settings** screen saves. |

User file paths (resolved by `ConfigProvider`, directory created if needed):
- **Linux**: `~/.config/MoviesRenamer/AppSettings.json`
- **Windows**: `%USERPROFILE%\Documents\MoviesRenamer\AppSettings.json` (the user's Documents folder: if Windows redirects it, for example to OneDrive, the file follows that redirection)

### Path resolution (`SettingsManager`)

- `SettingsManager.EnsureUserConfig()` is called once at startup (`App.OnFrameworkInitializationCompleted`): if the user file does not exist, it is **created by copying the shipped template** (or with default values if the template cannot be found).
- `SettingsManager.DefaultPath` — path actually used by every reader (`App`, `MainViewModel`, `SettingsWindow`, `SettingsPanelSplitStore`, `TmdbApi`, `BuildFileName`, and for Series mode `SeriesViewModel`, `SettingsAppModeStore`, `SeriesSearchServiceFactory`, `VideoFilePicker`): the user file as soon as it exists, otherwise the shipped template. `SettingsManager.PathOverride` forces this path in tests.
- Once the user file has been created, **the template is never read again**: editing it has no effect, everything is set in the user file (or through Settings).

### Getting started as a new user

1. Launch the application once → the user file is created automatically from the template (empty keys).
2. Get an API key:
   - **TMDB**: https://www.themoviedb.org/settings/api (_→ Get a key on themoviedb.org_ button in the Settings help)
   - **OMDb**: https://www.omdbapi.com/apikey.aspx (_→ Get a key on omdbapi.com_ button in the Settings help)
3. Enter the key, either **through the Settings screen** (recommended — it writes to the right file), or by editing the user file directly:

```json
{
  "AppSettings": {
    "InterfaceLanguage": "Auto",
    "TmdbApiKey": "your_tmdb_key",
    "OmdbApiKey": "your_omdb_key",
    "MovieApiProvider": "TMDB",
    "MovieTitleLanguage": "fr",
    "Note": "free-form field not read by the code — comment",
    "DefaultMovieFileFormat": "{t} ({y})({c})({r:n.n})({d})[{a[3]}]({g[2]})({vc})({w}x{h})({l[3]{s', '}}){s', '}",
    "DefaultSeriesFileFormat": "{sn} ({y})({r:n.n}) - S{sa}E{ep} - {te}",
    "SeriesMode": false,
    "InitialDirectory": "/path/to/your/movies",
    "Theme": "Dark",
    "OpenActivityLogPanelByDefault": true,
    "RememberPanelSplit": false,
    "MovieMatchPanelRatio": null
  }
}
```

- `InterfaceLanguage`: language of the interface and of the log — `"Auto"` (default, system language), `"fr"`, `"en"` or `"es"`, editable in Settings. Missing or unknown, it is `"Auto"` — see [Interface language](#interface-language)
- `MovieApiProvider`: `"TMDB"` or `"OMDB"` — determines which API is used for each search (only the key of the selected provider is required)
- `MovieTitleLanguage`: language of the titles, genres and names requested from TMDB — `"fr"` (default), `"en"`, `"es"`, `"it"` or `"de"`, editable in Settings ("Title language" list, in alphabetical order). Missing or unknown, it is `"fr"`; no effect with OMDb
- `DefaultSeriesFileFormat`: format of episode names, editable in Settings. Missing or empty, it takes the value above — see [Series mode](#series-mode)
- `SeriesMode`: last mode used, restored at the next launch — `false` (default) for Movies, `true` for Series
- `OpenActivityLogPanelByDefault`: state (expanded/collapsed) of the "Activity Log" card at the **next startup** — editable in Settings ("Panels" section); when missing from an existing file it defaults to `true` (lenient JSON deserialization of `System.Text.Json`)
- `RememberPanelSplit`: whether the size of the "Movie Match" / "Activity Log" cards is remembered from one launch to the next — editable in Settings ("Panels" section), `false` by default
- `MovieMatchPanelRatio`: share of "Movie Match" in the height of both cards, written when the application closes if `RememberPanelSplit` is `true` and brought back between `0.15` and `0.85` at the next launch; `null` = default size (`2*`/`1.3*`, i.e. ≈ `0.606`) — see [Resizing the Movie Match / Activity Log panels](#resizing-the-movie-match--activity-log-panels)
- `Note`: free-form field, never read by the code (used as a comment; kept when saving from the Settings screen)

---

## Technical architecture

### IMovieApi interface

Both providers implement the same interface, defined in `Interfaces/IMovieApi.cs`:

```csharp
public interface IMovieApi
{
    string ProviderName { get; }
    MovieSearchCandidates SearchMovies(FileNameInformation fileNameInfo);
}
```

`ProviderName` is `"TMDB"` for `TmdbApi` and `"IMDB via OMDB"` for `OmdbApi`; it is only used in the error message below. The badge of the Movie Match card independently shows `TMDB` / `OMDB`, computed in `MainViewModel` from the `MovieApiProvider` setting (not from `ProviderName`).

If no candidate is found, `MovieSearchService.SearchAsync` throws an
`InvalidOperationException` (`"No movie found on provider {ProviderName}"`);
`MainViewModel.OnSearchAsync` catches it, sets `HasSearchError = true` and shows
the `✗ Not found` badge with the error message (see [Choosing the movie candidate](#choosing-the-movie-candidate)).
A missing API key follows the same path: `ApiKeyGuard`, called at the start of `SearchMovies` by both
providers, throws an `InvalidOperationException` (`"TMDB API key missing: enter it in Settings"`).

`MovieSearchCandidates` (`MovieSearchService.cs`) carries the full list of candidates, already enriched as `MovieInformation` (title, year, directors, actors, genres, rating, country, original language):

```csharp
public class MovieSearchCandidates
{
    public List<MovieInformation> Candidates { get; init; } = [];
    public int BestMatchIndex { get; init; }
    public bool IsExactMatch { get; init; }
}
```

| Implementation | Source | NuGet | List search | Per-candidate details |
|---|---|---|---|---|
| `TmdbApi` | The Movie Database | TMDbLib 4.0.0 | `client.SearchMovieAsync` (2 passes: with then without year; plus one search per other language if the title is not recognized, see below) | `client.GetMovieAsync(id, MovieMethods.Credits)` (title language + English, see below; a single call if the language is English) |
| `OmdbApi` | Open Movie Database (IMDB data) | MovieCollection.OpenMovieDatabase 4.0.4 | `_service.SearchMoviesAsync` (`s=` list endpoint, 2 passes: with then without year) | `_service.SearchMovieByImdbIdAsync` by `imdbID` |

Full details are only fetched for **at most the first 10 candidates** (`MaxCandidatesWithDetails`), **in parallel** (`Task.WhenAll`), to limit latency and the number of API calls. The best match (`BestMatchIndex`) is included in the returned list, even when it falls beyond this cap. With OMDb, a candidate whose detailed record cannot be read is removed from the list.

**Title language (TMDB)**: the `MovieTitleLanguage` setting determines the language requested from TMDB for the title, genres and names. `TmdbApi` receives it through its constructor.

- **Title**: when there is no title in that language, TMDB returns the original title. If it is not in Latin script, `MovieTitleSelector` uses the English title; otherwise the original title is kept.
- **Movie choice**: the file may carry a title in another language than the chosen one. If no result has exactly its title and year, `TmdbApi` repeats the search in the other languages of `MovieTitleLanguages` and keeps the first matching movie. This search only takes place if the file name contains a year and the first pass returned results. Without this, `Seven (1995)` with English titles gave *The Magnificent Seven*; in a simulation on 400 movies searched by their French title, 6 to 8 were wrongly recognized depending on the language, against 0 to 3 with this search.
- **OMDb**: does not allow choosing the language. Its titles are mostly in English (*The Intouchables*), sometimes in the original language (*Das Boot*); the setting has no effect, and genres are still translated into French.

**Director and actor names (TMDB)**: when there is no name in the title language, TMDB returns the original name, sometimes in another script or with the family name first (Hungarian names). `PersonNameSelector` therefore compares the responses in that language and in English; the first rule that applies decides (examples with French titles):

| Case | Name kept | Example |
|---|---|---|
| No English name | Title language | |
| Name not in Latin script (or with an unrecognized letter, such as `ő`) | English | `張震` → `Chang Chen` |
| Original language of the movie identical to the title language | Title language | `László Szabó`, in a French movie |
| Name identical to the original name, and English name made of the same words (accents included) in another order | English | `Enyedi Ildikó` → `Ildikó Enyedi` |
| All other cases | Title language | `Andreï Tarkovski` |

If the English TMDB record is itself in the original order (e.g. `Morcsányi Géza`), the name stays reversed: it has to be fixed on the TMDB website. With titles in Spanish or Italian, such a record can even reverse a correct name in a French movie: `László Szabó` becomes `Szabó László`.

`IsExactMatch` is determined by `MovieMatchFinder` (TMDB, in all the offered languages) or `SearchInResult` (OMDb): true only if the candidate's title, in one of these languages, exactly matches (case-insensitive) the cleaned file name **and** its year exactly matches the year extracted from the file name; otherwise the first result is used by default. The flag is carried up to `MovieSearchResult`, but no code reads it today: only `BestMatchIndex` determines the proposed movie.

### Search pipeline (MovieSearchService)

```
File path
    ↓ FileNameCleaner.Cleanup()
FileNameInformation (title, year, extension)
    ↓ IMovieApi.SearchMovies()         ← TmdbApi or OmdbApi depending on settings
MovieSearchCandidates (list of MovieInformation + best match)
    ↓ Candidates[BestMatchIndex] kept as the initial candidate
    ↓ new MediaInfoSession(path)          ← the file is opened ONCE
    ↓ VideoResolutionExtractor.Extract(session) → VideoScale (width, height)
    ↓ AudioTrackExtractor.Extract(session)      → AudioTracks (languages)
    ↓ VideoCodecExtractor.Extract(session)      → VideoCodec
    ↓ BuildFileName.Build()
Proposed new file name (MovieSearchResult)
```

`MovieSearchResult` carries the candidate list, the selected index and the proposed name; it stays mutable so that `MovieSearchService.SelectCandidate(result, index)` can switch movies **without a new network call or media re-extraction** — the video/codec/audio metadata already extracted is copied onto the new candidate before rebuilding the name through `BuildFileName.Build()`.

The provider, the API keys, the title language and the rename format are read again from the configuration file on **every Search click** (`MainViewModel.BuildSearchService`) — changing them in Settings takes effect immediately, without restarting. **Rename** also creates a new `BuildFileName` (and therefore reads the current format again): `FileRenamer.Rename` rebuilds the name from the selected candidate, replaces the characters forbidden on Windows (`: ? / \ " * < > |`), collapses multiple spaces and appends the original extension. Switching candidates, however, reuses the `BuildFileName` of the last Search: if the format changed in the meantime, the preview keeps the old format until the next Search, whereas **Rename** applies the new one.

The 3 extractors (`VideoResolutionExtractor`, `AudioTrackExtractor`, `VideoCodecExtractor`) run one after the other on a single pool thread (`Task.Run`) — they are not 3 tasks started in parallel. Resolution and audio tracks primarily rely on MediaInfo, with a TagLib fallback if MediaInfo fails (native library missing, file not opened, resolution not found, no audio track, exception). The video codec has **no** TagLib fallback: if MediaInfo fails, `{vc}` is empty. The MediaInfo `Format` of the 1st video track is normalized by `VideoCodecExtractor` (`AVC` → `H264`, `HEVC` → `H265`, `XVID`/`MPEG-4 Visual` → `Xvid`, `MPEG video` → `Mpeg`, otherwise the raw value).

**A single file read for the 3 extractors**: `MediaInfoSession` (`MediaInfoSession.cs`) owns the only open `MediaInfo.MediaInfo` instance, the temporary symlink and the TagLib fallback handle; `MovieSearchService` creates it once and passes it to the 3 `Extract(...)` calls. The native `Open()` is what costs the read time (several seconds on a large file); the `Get(...)` calls that follow are negligible — opening once per extractor therefore multiplied the analysis time by 3 (measured: 275 ms → 77 ms on a 2.8 GB MKV already in the disk cache). The "native library missing" detection and the container format (`GeneralFormat`) are also read only once, when the session is opened.

The `session` parameter of the three `Extract(...)` methods is optional: when no session is provided, the extractor creates a dedicated one for the duration of the call (handy for standalone use or in tests), at the cost of one opening per extractor.

### Audio track language detection (AudioTrackExtractor)

`AudioTrackExtractor.Extract` processes each file in four phases:

| Phase | What happens | Code |
|---|---|---|
| 1. Reading | The fields of each audio track are read from the shared `MediaInfoSession` (TagLib fallback if MediaInfo fails) | `ExtractAudioTracksFromMediaInfo`, `GetAudioTrackFromTagLib` |
| 2. File analysis | Tracks are compared with each other: a field copied or crossed from one track to another is cleared | `DropUnreliableFields` |
| 3. Resolution | Each track goes through steps 1 to 9 and receives a language and a confidence level | `ResolveTracks`, `ResolveTrackLanguage` |
| 4. Summary | Global fallback on the original language if every track was discarded, `"?"` placed last, summary in the log | `ApplyVersionOriginalFallback`, `LogSummaryAndSort` |

**1. Reading** — for each track, MediaInfo provides the following fields, read into an `AudioTrackMetadata`:

| MediaInfo field | Content | Example | Used by |
|---|---|---|---|
| `Title` | Free text written by the encoder or ripper | `FR-AC3-5.1-640Kbps  GroupeDeRelease` | file analysis, steps 1 to 5, 7 and 8 |
| `Language/String` | English language name, computed by MediaInfo from the language code stored in the container; sometimes missing, sometimes more reliable than `Title` | `Norwegian` | file analysis, steps 1 to 5, 7 and 8 |
| `Language/String3` | ISO 639-2 code of the language, computed by MediaInfo from the same language code | `nor` | step 6 |
| `Default` | Default track (`Yes` / `No`) | `Yes` | MP4 track order |

All tracks are read (one `Track` line per track in the log) before being resolved. They are processed in order of appearance, except for MP4/QuickTime containers (MediaInfo format `MPEG-4` or `QuickTime`), where tracks flagged `Default=Yes` come first: the default language thus appears first in `{l}`.

*TagLib fallback* — if MediaInfo cannot open the file, if its native library is missing, if it finds no audio track or if it throws an exception (partial resolutions are then discarded), TagLib takes over, for the Matroska container only (TagLib does not expose the language of MP4 tracks). It provides the track name and language code. This raw code serves both as `Language/String` and as the ISO code (step 6). There is no file analysis: each track is resolved as soon as it is read.

**2. File analysis** — with MediaInfo and from two tracks upwards, `DropUnreliableFields` compares the tracks with each other and clears the fields that do not describe their track (each clearing is logged):
- first, a `Title` identical (ignoring case and surrounding spaces) on tracks whose non-empty `Language/String` differ (`CopiedTrackTitleDetector`): for example `English AC3 5.1` on the French dub as well as on the original. A track without `Language/String` keeps its `Title`, which is then its only information;
- then an unreliable `Language/String` (`UnreliableTrackLanguageDetector`, which compares the language found in each field with the same search as in steps 1 to 3):
  - **copied**: the same language appears in the `Language/String` of tracks whose `Title` name languages of different families. For example `French` on `French AC3` and on `English AC3`; only the tracks where `Title` and `Language/String` contradict each other are affected;
  - **crossed**: the conflicting tracks swap their languages. For example `FR VFi` / `English` and `ENG VO` / `French`.

  The `Language/String3` ISO code, which derives from `Language/String`, is cleared with it: the `Title` then prevails.

**3. Track-by-track resolution** — `ResolveTrackLanguage` first calls **`TryResolveBestLanguageMatch`** (steps 1 to 5), which computes the best match of *each* of the two fields then settles between them: a weak match in one field thus does not hide a more precise match in the other.

In short — the first step that finds a language ends the track's resolution:

| Step | What it does | If it succeeds | Otherwise |
|---|---|---|---|
| 1. Exclusion | Spots a commentary or an audio description in `Title` or `Language/String` | Track ignored | Step 2 |
| 2. Cleanup | Removes noise words (`AC3`, `Dolby`…); `und` with no readable language in the other field → track ignored | — | Step 3, or step 6 if both fields are empty |
| 3. Table lookup | Best match of each field: specific lists, then ISO codes (credible ones for `Title`) | Step 4 | Step 6 |
| 4. Settling | Conflicting fields: `Title` if `Language/String` is English, otherwise `Language/String`; without a conflict, the most specific match | Step 5 | — |
| 5. Québécois | `French` + a Québécois acronym or mention (`VFQ`, `QC`, `Canadian`…) → Québécois | Language selected (Certain to Weak) | — |
| 6. MediaInfo ISO code | `Language/String3` (`nor`, `heb`…) | Language selected (Strong) | Step 7 |
| 7. `VO` tag | `VO` in a field → the movie's original language | Language selected (Inferred) | Step 8 |
| 8. Country code | 2-letter field (`DE`, `IT`…) | Language selected (Weak) | Step 9 |
| 9. Last resort | The movie's original language | Language selected (Inferred) | `"?"` (Unknown) |

Steps 1 to 5 read `Title` and `Language/String`; steps 6 to 9 are fallbacks, used only when neither field names a known language.

In detail:

1. **Exclusion** — the track is considered processed **without** adding a language if `AudioTrackExclusionRules.IsExcluded` recognises a commentary or an audio description in the **raw** values of `Title` or `Language/String` (before the cleanup of step 2, which removes "Audio" and would make `Audiodescription` unrecognisable): case-insensitive substring `Commentaire` (hence `Commentaires`), `Commentary`, `Commentaries`, `Description` (`Audio Description`, `Audio-Description`, `AudioDescription`, `Audiodescription`, `Vidéodescription`), `Descriptive`, two typos found in real files (`Audiodescritption`, `Commenatire`), or the `AD` abbreviation in capitals as a whole word (`FR AD`, `VFF AD`, `VFF-AD`) or in parentheses/brackets whatever the case (`(Ad)`, `[AD]`). A lone `Ad` (`Ad.Astra.2019…`) is not excluded.
2. **Cleanup** — `CleanForMatching` removes from each field the noise words of `WordAtRemoved` (`Dolby`, `Digital`, `AC3`, `DTS`, `Atmos`, `Kbps`, `Unrated`, ...) so they do not skew matching. If both fields are empty (null or blank) from the start, the track goes straight to step 6. If a cleaned field equals `Und` (undetermined language), it is treated as empty when the other field names a known language; otherwise the track is ignored as in step 1.
3. **`FindBestMatchInList`** — for each field, looks for the longest code that appears **as a whole word** (word boundary, not a plain substring) in the value, first in the "specific" lists:
   - `LanguagesByCountry.ByEnglishCountryNames` — English country names (`France` → Français, `United Kingdom` → Anglais, ...)
   - `LanguagesByCountry.FreeTextLanguages` — text aliases and free-form abbreviations found in real file names (`English`, `VF`, `TrueFrench`, `QC`, ...)

   If the field has no match in these specific lists, the same search is run again in the generic ISO lists:
   - `LanguagesByIso6392.Iso6392` — real ISO 639-2 (alpha-3) codes, including the bibliographic/terminology pairs (`Fre`/`Fra`, `Ger`/`Deu`, ...)
   - `LanguagesByIso6392.CodesPaysNonConformes` — 3-letter codes that are not real ISO 639-2 codes (ISO 3166-1 alpha-3 country codes wrongly used as language codes, or invalid codes), used as a heuristic

   A generic ISO code found in `Title` is only kept if `Language/String` confirms it, if it is written in capitals (`HUN`) or if it is the only word of the cleaned field (`Ita AC3 5.1`), because many of these codes are also common words ("Cat", "Mon"): see `TitleIsoCodeCredibility`.

   Outside a conflict between the two fields (step 4), a specific match therefore always beats a generic ISO match, even if the ISO code found in one field is longer than the specific code found in the other — otherwise a generic ISO code such as `"fre"` (3 characters) would wrongly beat a specific but short acronym such as `"QC"` (2 characters). If neither field has a match, the track goes on to step 6.

   `IsWholeWordMatch` prevents false positives such as "Aze" (ISO 639-2 for Azerbaijani) detected inside a release group name like "GazetteTeam", by requiring that no ASCII letter or digit touches the code on either side (the equivalent of the `(?<![A-Za-z0-9])code(?![A-Za-z0-9])` lookarounds, checked by a plain `IndexOf` search without building a `Regex` for each table entry) rather than `\bcode\b`: a classic `\b` fails when the code ends with a non-alphanumeric character directly followed by another non-alphanumeric character (e.g. the code `"French (VFQ)"` followed by a space in `"French (VFQ) - Dolby Digital 5.1"` — the `)` → ` ` transition is not a word boundary in the regex sense, although both characters are non-alphanumeric).

4. **Settling between the two fields** — if `Title` and `Language/String` name two languages of different families (French and Québécois form a single family), `TrackLanguageConflictResolver.ResolveConflict` decides: `Title` wins if `Language/String` is English, a value many tools write by default (`French AC3` / `English` → Français); otherwise `Language/String` wins, because the code was chosen deliberately (`ENG AC3` / `Japanese` → Japonais). Without a conflict, **`PickBestMatch`** keeps the most specific match: specific lists first, then the longest `Code` between the two fields, `Title` on a tie (e.g. `French (CA)` rather than `French`). In a conflict, the result therefore does not depend on word length (`English`, `French`, `Français`).
5. **`OverrideWithQuebecoisIfAcronymPresent`** — special case: if the selected match is one of the raw generic codes `French`/`Français`/`Francais` (case-insensitive comparison, but not accent-insensitive — `Français` and `Francais` are two separate entries), and a short Québécois acronym (`VFQ`, `VOQ`, `VQ`, `QC`) is present as a whole word in either field, the result is forced to "Québécois". The indirect mentions `Canadian`, `Canada`, `Québec` and `Quebec` (`E-AC-3 5.1 (Canadian)`, `Français (Québec)`) have the same effect, unless the same field carries a France or international version marker (`VFF`, `VFI`, `TrueFrench`, `France`, `Parisian`, `VFB`): `VFI (doublée au Québec sans accent)` stays French. This override is needed because the acronym (2-3 characters), which is the most specific information, would always lose to `"French"`/`"Français"` (6-8 characters) in the length sort of step 4.
6. **MediaInfo ISO code** — if neither `Title` nor `Language/String` names a known language, `TryResolveFromIsoCode` looks up the `Language/String3` code by **strict equality**, case-insensitive (`LanguagesByIso6392.FindByMediaInfoCode`): first in `LanguagesByIso6392.MediaInfoCodes` (codes missing from `Iso6392` or diverted there: `nob`, `scc`, `wol`, `yue`, `bel` → Biélorusse whereas `Bel` means Français in a `Title`…), then in `Iso6392`. The pseudo-codes `qaa`-`qtz`, `mul`, `mis`, `und` and `zxx` designate no language: the track goes on to the next step. This step notably finds the languages whose English name is missing from the tables (`Norwegian`, `Hebrew`, `Serbian`…).
7. **VO tag** — otherwise, if `Title` then `Language/String` contains `VO` (in capitals, "version originale"), **`CheckVersionOriginal`** falls back on the movie's original language (`MovieInformation.OriginalLanguage`, a 2-letter language code looked up in `LanguagesByIso6391.Iso6391`, then in the tables of step 8), provided the movie's production country is known. If the provider gives no language, the production country is the fallback and is still read as a country: `BE` means Belgium, not Belarusian.
8. **Country code** — otherwise, if `Title` then `Language/String` is exactly 2 characters long, **`CheckIso3166`** looks for a strict equality (not a substring) in:
   - `LanguagesByIso31661.Iso3166` — real ISO 3166-1 alpha-2 country codes (mapping production country → main language)
   - `LanguagesByIso31661.Iso3166NonConformes` — reused ISO 639-1 codes or misused country codes
   - `LanguagesByIso6391.Iso6391` — ISO 639-1 language codes, last: a known country code keeps priority (`AR` stays Argentina in a `Title`)

9. **Last resort** — the same attempt on the movie's original language as in step 7, this time without a `VO` tag; if it fails (production country or original language unknown), the track is added as `"?"`, only once per file.

A language already in the list is never added a second time: whatever the step, the track is then flagged as a duplicate and considered resolved — resolution stops there instead of going on until `"?"`. A code unknown to the tables, on the other hand, moves on to the next step.

**4. Summary** — if every track read was discarded (steps 1 and 2), a final attempt on the movie's original language is made for the file (`ApplyVersionOriginalFallback`); a file with no audio track at all keeps an empty list. `"?"` entries are placed at the end of the list (`SortAudioTracksWithUnknownAtEnd`) and the log ends with a summary of the selected languages and their reliability (see [Language resolution level](#language-resolution-level)).

`MediaInfoPathHelper.GetSafePath` is called by `MediaInfoSession` (once per file) to work around a MediaInfo bug on Linux: native opening fails silently (null handle) as soon as the file path contains a non-ASCII character (accents); a temporary symbolic link with a 100% ASCII name is then created, and deleted when the session is disposed.

### Language resolution level

The steps above are not all equally reliable: an explicit `French (France)` is safer than a two-letter `DE` country code, which is itself safer than a language inferred from a `VO` tag. In addition to adding the language to the list, `ResolveTrackLanguage` therefore returns a `LanguageResolution` (`LanguageResolution.cs`): the language, its **confidence level** (`LanguageResolutionLevel`) and the reason for that level. This level is only used for diagnostics in the log: it changes neither the selected language, nor the track order, nor the generated file name.

| Level (value in the code) | Gauge | Pipeline step that found the language |
|---|---|---|
| **Certain** (`Certaine`) | ●●●●● | Explicit name (`LanguagesByCountry`) **confirmed** by the other field, which designates the same language (by explicit name or by ISO 639-2 code) |
| **Strong** (`Forte`) | ●●●●○ | Explicit name in a single field, **or** ISO 639-2 code confirmed by both fields, **or** Québécois forced by `OverrideWithQuebecoisIfAcronymPresent`, **or** ISO 639-2 code provided by MediaInfo (`Language/String3`, step 6) |
| **Medium** (`Moyenne`) | ●●●○○ | ISO 639-2 code (or `CodesPaysNonConformes`) in a single field, **or** disputed *Strong* track |
| **Weak** (`Faible`) | ●●○○○ | 2-letter ISO 3166 country code (`CheckIso3166`, step 8), **or** disputed *Medium* track |
| **Inferred** (`Deduite`) | ●○○○○ | Nothing readable on the track: the movie's original language via a `VO` tag (step 7), the track's last resort (step 9) or the final global attempt |
| **Unknown** (`Inconnue`) | ○○○○○ | `"?"` added |
| **Ignored** (`Ignoree`) | ○○○○○ | Commentary / audio description or `und` (steps 1 and 2) |

To measure confirmation, `TryResolveBestLanguageMatch` computes the best match of **each** field (specific list, otherwise generic ISO) even when the other field already has a specific match. The choice of the winner itself does not change (steps 3 to 5).

Additional rules (`RateMatch`):
- **Disputed** — if `Title` and `Language/String` designate two different languages (e.g. `English` / `Italian`), the winner of step 4 is kept, but the level **drops one notch** (`LanguageResolution.Downgrade`, never below *Inferred*) and the log line carries `⚠ disputed` with the detail `Title=X ≠ Language=Y`. These tracks should therefore be checked first.
- **Language family** — French and Québécois do not contradict each other (`AreSameLanguageFamily`): Québécois refines French (e.g. `Title="QC AC3"` + `Language="fre"`, or a corrupted `Title` such as `French (Canada]`). The track is not disputed, but not "confirmed" either: it stays at the *Strong* level.
- **Duplicate** — if the language is already present (2nd French track, `VO` track of a movie whose original language was already found, country code already resolved), the resolution is flagged `IsDuplicate` ("duplicate not added") and keeps its level.

Log output (movie context, one `Track` line per track read, then one `↳` line per resolved track, recalling its track number, then a summary per file):

```
[META - Audio] Movie: ProductionCountry=[US] | OriginalLanguage=[en] → fallback language for VO: Anglais
[META - Audio (MediaInfo)] Track 0: Name=[French (France)] | Language=[French (FR)] | ISO=[fra]   | 0h 0m 0s 0ms
[META - Audio (MediaInfo)] Track 1: Name=[QC AC3 5.1 @448kb] | Language=[fre] | ISO=[fre]   | 0h 0m 0s 3ms
[META - Audio (MediaInfo)] Track 2: Name=[English] | Language=[Italian] | ISO=[ita]   | 0h 0m 0s 5ms
[META - Audio (MediaInfo)] Track 3: Name=[Commentaires du réalisateur] | Language=[eng] | ISO=[eng]   | 0h 0m 0s 7ms
[META - Audio (MediaInfo)] Track 4: Name=[DE] | Language=[] | ISO=[]   | 0h 0m 0s 9ms
[META - Audio (MediaInfo)] Track 5: Name=[Stereo] | Language=[Norwegian] | ISO=[nor]   | 0h 0m 0s 11ms
[META - Audio (MediaInfo)]   ↳ Track 0 : Français - Certain ●●●●● (explicit name “France”, confirmed by Title and Language)
[META - Audio (MediaInfo)]   ↳ Track 1 : Québécois - Strong ●●●●○ (explicit name “QC” in Title)
[META - Audio (MediaInfo)]   ↳ Track 2 : Italien - Medium ●●●○○ ⚠ disputed (explicit name “Italian” in Language ; Title=Anglais ≠ Language=Italien)
[META - Audio (MediaInfo)]   ↳ Track 3 : (ignored track) - Ignored ○○○○○ (commentary / audio description)
[META - Audio (MediaInfo)] Checking ISO 3166 code: TrackName = [DE]   | 0h 0m 0s 42ms
[META - Audio (MediaInfo)]   ↳ Track 4 : Allemand - Weak ●●○○○ (ISO 3166 country code “DE” in Title)
[META - Audio (MediaInfo)]   ↳ Track 5 : Norvégien - Strong ●●●●○ (ISO 639-2 code “nor” provided by MediaInfo)
[META - Audio] Summary: Français ●●●●● · Québécois ●●●●○ · Italien ●●●○○ · Allemand ●●○○○ · Norvégien ●●●●○ → overall reliability: Weak (weakest link: Allemand)
```

The prefix of the `↳` line follows the source: `[META - Audio (MediaInfo)]   ↳ Track n : …`, `[META - Audio (MediaInfo)]   ↳ MP4 - Track n : …` for MP4 containers (whose tracks are resolved after the `Default=Yes` sort), or `[META - Audio (TagLib)]   ↳ …` as a fallback, where each `↳` line directly follows its `Fallback` line. With MediaInfo, all tracks are read before being resolved together (file analysis, see above): the number recalled on the `↳` line links the language found to its `Track` line. The **summary** (`LogSummary`) lists the selected languages (excluding ignored tracks and duplicates); the overall reliability is that of the weakest link ("unidentified track" if it is a `"?"`). If MediaInfo throws an exception during extraction, partial resolutions are discarded before the TagLib fallback.

### OMDb → MovieInformation mapping

OMDb returns full names where TMDB returns ISO codes. `OmdbApi` performs the following transformations:

| OMDb field | Transformation | Result |
|---|---|---|
| `Year` (string "2010") | `int.TryParse(year[..4])` | `int` |
| `Genre` ("Action, Drama") | `Split(", ")` then translation into French via `GenreMapInFrench` (fallback: genre unchanged) | `List<string>` ("Action, Drame") |
| `Director` / `Actors` | `Split(", ")` | `List<string?>` |
| `ImdbRating` ("8.8") | Direct | `string` (read by `{r}`; a non-numeric value such as `N/A` makes building the name fail) |
| `Country` ("United States, UK") | 1st country, `CountryMap` table (~25 entries, fallback: raw value) | "US" |
| `Language` ("English, French") | 1st language, `LanguageMap` table (~20 entries, fallback: raw value) | "EN" |

> OMDb returns at most ~4 actors (versus the full list on TMDB).

### Choosing the movie candidate

After a search, the **"Movie Match"** card (2nd section of the main window) shows the movie selected by default (`Candidates[BestMatchIndex]`): title, year, director(s), badge of the active provider (`TMDB`/`OMDB`) and status badge:

| Badge | Condition (`StatusBadgeText`) |
|---|---|
| `○ Pending` | result found, not renamed yet (`IsStatusPending`) |
| `✓ Renamed` | `IsRenamed` — the file has just been renamed |
| `✗ Not found` | `HasSearchError` — the provider returned no candidate, or the search threw another exception (missing or invalid API key, network…); `SearchErrorMessage` is shown under the badge |

- **Choose another movie**: this button, only active when more than one candidate was found (the number of results is then shown to its left), expands the candidate list (up to 5 visible, scrolling beyond) — title, year and director for each, which helps tell a remake or a namesake from the right movie.
- **Selecting a candidate** **never** does anything on disk: it only updates the preview of the proposed name (`ProposedFileName`), instantly and without a network call (all candidates were already enriched during the Search — see `MovieSearchService.SelectCandidate`). You can switch candidates as many times as you like before renaming.
- **New Search**: the card is cleared as soon as you click. If the search fails or is still running, **Rename** does nothing (`Run a search first` in the log).
- **Rename** writes to disk the name built for the candidate selected at the time of the click, with the current format, after replacing forbidden characters and appending the original extension. The badge switches to `✓ Renamed` and the name label changes from `Proposed new name:` to `Current name on disk:` (`ProposedFileNameLabel`), but the card **stays displayed** — it is no longer cleared automatically after a successful rename. The displayed text remains the proposed name and may therefore differ from the real name (`Mission: Impossible (1996)` on screen, `Mission - Impossible (1996).mkv` on disk). If the chosen movie was the wrong one, you can select another candidate (the badge goes back to `○ Pending`, a sign that the file on disk no longer matches the displayed name) then click **Rename** again: the file is renamed a second time from its current name on disk (`FileNameInformation.OriginalName`/`OriginalPath` are updated after each successful rename). The "Original Files" list also shows the new name, and a new click on **Search** analyzes the renamed file. If the rename fails, for example because the file was moved or deleted since the search, the error is written to the log (`Rename error: File not found: …`) and the badge shows `○ Pending`.
- **Open** now starts by clearing everything (files, selected movie, candidates, badges, logs) before loading the newly selected files — unless the file picker is cancelled, in which case nothing changes.
- Scope: as with Search/Rename, only the **first file** of the "Original Files" list is handled by the Movie Match card (no multi-file processing).

### MVVM (Avalonia)

`MainViewModel` exposes:
- `ObservableCollection<FileEntryViewModel> FilesCollection` ← Open button **and** drag and drop, both through `MainViewModel.AddFiles(IEnumerable<string>)` (single public method: `OnClear()` then refill); after a successful rename, `UseRenamedFile` replaces the first entry (and `_selectedFilePaths[0]`) with the new name. `FileEntryViewModel`: `FileName`, `FullPath`, `SizeInBytes`/`SizeDisplay` (in GB, `—` if the size cannot be read), computed `DirectoryPath`, `ShowDirectorySubtitle` (notifying, driven by `MainViewModel`)
- `ObservableCollection<string> LogsCollection` ← every action; `LogsText` (concatenation, bound to the log's `SelectableTextBlock`)
- `ObservableCollection<MovieCandidateItemViewModel> Candidates` ← candidate list of the Movie Match card (title, year, director, `IsSelected`, `DisplayText`)
- Movie Match card properties: `HasSearchResult`, `HasSearchError`, `SearchErrorMessage`, `ShowMatchBadges` (= `HasSearchResult || HasSearchError`), `IsStatusPending`, `MatchedMovieDisplay`, `ProposedFileName`, `ProposedFileNameLabel`, `ProviderBadge`, `StatusBadgeText`, `IsRenamed`, `IsCandidatesPanelOpen`, `CanChooseAnotherMovie`, `CandidatesCountText`
- Drag and drop: `IsDragOverFiles` (bool, hover feedback) + `OnFilesDropped(DroppedFilesResult)` method — see [File drag and drop](#file-drag-and-drop)
- Panel collapse/expand: `IsMovieMatchPanelExpanded`, `IsActivityLogPanelExpanded` (bool) + their derived properties `MovieMatchToggleIcon`/`ActivityLogToggleIcon` (`▾`/`▸` glyph) and `MovieMatchRowHeight`/`ActivityLogRowHeight` (`GridLength`, `Star` when expanded / `Auto` when collapsed; setters fed TwoWay by the `GridSplitter`) — see [Collapsing the Movie Match / Activity Log panels](#collapsing-the-movie-match--activity-log-panels)
- Panel resizing: `CanResizePanels` (bool, both cards expanded) + `ResetPanelSplit()` and `SavePanelSplit()` methods — see [Resizing the Movie Match / Activity Log panels](#resizing-the-movie-match--activity-log-panels)
- Pinned folder of "Original Files": `CommonDirectoryDisplay`, `HasCommonDirectory`, `KeepDirectoryTemporarily` — see [Pinned folder in Original Files](#pinned-folder-in-original-files)

Commands: `OpenCommand`, `SearchCommand`, `RenameCommand`, `ClearCommand`, `SettingsCommand`, `VersionCommand`, `ToggleCandidatesCommand`, `SelectCandidateCommand`, `CopyLogsCommand`, `ToggleMovieMatchPanelCommand`, `ToggleActivityLogPanelCommand`. (Drag and drop is not a command: it is wired in code-behind — see the dedicated section.)

`SettingsWindow` and `VersionWindow` are modeless (opened with `.Show()`, reused through `.Activate()` if already open). When `MainWindow` closes, the `Closing` event calls `MainViewModel.SavePanelSplit()` (panel size, when the option is checked) then `MainViewModel.CloseChildWindows()`, which closes these two windows if they are still open.

### Interface language

The interface, the error messages and the log exist in French, English and Spanish. The `InterfaceLanguage` setting chooses the language; `"Auto"` (default) follows the system one, reduced to its base language (`fr_CA` gives French), or English if it is not available. On Windows, it is the display language; on Linux, the one set by the `LC_ALL`, `LC_MESSAGES` and `LANG` variables.

| Element | Role |
|---|---|
| `CoreTexts.resx` / `UiTexts.resx` | English texts, used as the fallback. Translations sit next to them: `.fr.resx` and `.es.resx`. The `CoreTexts` and `UiTexts` classes are generated at build time: the code reads `CoreTexts.NoResult`, never a hard-coded text |
| `InterfaceLanguages` | List of languages and `Resolve` method: setting, otherwise system language, otherwise English |
| `InterfaceLanguageService` (`IInterfaceLanguageService`) | Sets the language of both text classes and publishes those of `UiTexts` in the application resources, under the `Txt.<name>` key |
| Views (`.axaml`) | Read their texts with `{DynamicResource Txt.<name>}`, like the theme colors: they update by themselves |
| `MainViewModel.ApplyInterfaceLanguage()` | Called when Settings are saved (`InterfaceLanguageSaved` event): applies the language and reads the computed texts again (badge, name label, number of movies, file size), then raises `SettingsApplied`: `SeriesViewModel.ApplySettings()` then reads the texts of the Series screen again and rebuilds its proposed names |

- The change applies on saving, without restarting. Lines already written to the log and an error message already displayed stay in the previous language.
- **File names do not depend on it**: audio languages (`Français, Anglais`) and OMDb genres stay in French in them. The log therefore shows them in French, as they will be written.
- Not translated: log prefixes (`[META - Audio]`, `[BUILD]`…), MediaInfo field names (`Title`, `Language`) and the details of errors raised by .NET or the system, mostly in English.
- The title language (`MovieTitleLanguage`) is an independent setting.

To add a language: copy `CoreTexts.resx` and `UiTexts.resx` to `CoreTexts.<code>.resx` and `UiTexts.<code>.resx`, translate them, then add the language to `InterfaceLanguages.All`. `LocalizationResourcesTests` reports forgotten texts and lost parameters (`{0}`).

### File drag and drop

The "Original Files" panel (`Border` of `Row 1` in `MainWindow.axaml`) accepts files dropped from the OS file explorer (Windows Explorer, Nautilus, …): `DragDrop.AllowDrop="True"` + `DragEnter`/`DragOver`/`DragLeave`/`Drop` handlers. The `DragOver` style class (bound to `IsDragOverFiles`) provides the visual hover feedback.

Division of responsibilities (SRP):

| Element | Role |
|---|---|
| `MainWindow.axaml.cs` (code-behind) | UI glue only: translates the Avalonia `DragEventArgs`, updates `IsDragOverFiles`, calls the extractor then delegates to the ViewModel |
| `Services/SupportedVideoFileTypes.cs` | Single source of the accepted video extensions (`.mp4 .mkv .avi .mov .flv .wmv .webm`), shared with the `FilePickerFileType` of the Open button |
| `Services/DroppedFilesExtractor.cs` (`IDroppedFilesExtractor`) | `IDataTransfer` → `DroppedFilesResult`: valid video paths + `IgnoredFolderCount` (`IStorageFolder` items are ignored) + `IgnoredUnsupportedFileCount` (case-insensitive extension comparison) |
| `MainViewModel.OnFilesDropped(DroppedFilesResult)` | If there is at least one valid file → `AddFiles(...)` (replaces the list); otherwise the current list is **left untouched**. Logs the ignored item counters in every case |

`AddFiles` is the entry point shared by the Open button and the drop: it calls `OnClear()` then reloads, so a valid drop behaves exactly like an Open (previous state cleared).

### Collapsing the Movie Match / Activity Log panels

The "Movie Match" and "Activity Log" cards each have a chevron icon (`▾`/`▸`) in their header, bound to `ToggleMovieMatchPanelCommand`/`ToggleActivityLogPanelCommand`, which toggles `IsMovieMatchPanelExpanded`/`IsActivityLogPanelExpanded`. These two bools drive the height (`GridLength`) of the matching row: current `Star` weight (`2*`/`1.3*` by default) when expanded, `Auto` (just the header, ~42px) when collapsed.

The root grid of `MainWindow.axaml` isolates "Original Files" from this toggle through a **nested grid**:
```
Root grid:  Auto (header) | 0.8* (Original Files) | 3.3* (container)
                                                       └─ Nested grid: MovieMatchRowHeight | Auto (GridSplitter) | ActivityLogRowHeight
```
"Original Files" and the container are the only two `Star` rows of the root grid, with a fixed ratio (`0.8*`/`3.3*`) — the size of "Original Files" therefore never depends on the state of the two other panels, which share the space **inside** the container only:
- **A single panel collapsed**: the other one becomes the only `Star` row of the nested grid and takes all the container's space.
- **Both collapsed**: the nested grid only has `Auto` rows left; a `Grid` only hands out extra space to `Star` rows, so the unused space simply stays empty under "Activity Log" (native `Grid` behavior, no fill code needed).

The startup state of "Activity Log" comes from `AppSettingsData.OpenActivityLogPanelByDefault` (see [Configuration](#configuration)), read only once in the `MainViewModel` constructor — changing this setting in Settings therefore only takes effect at the next application launch (`SettingsWindow` does not reload the settings into `MainViewModel`; its only links to it are the `InterfaceLanguageSaved` and `PanelSplitResetRequested` events, see the [Interface language](#interface-language) section and the next one). The other settings apply without restarting: the interface language and the theme on save, the provider, the keys and the title language at the next Search, the movie format at the next Search or Rename, the series format on save (the proposed names are rebuilt, except those typed by hand or already applied), the initial directory at the next Open.

### Resizing the Movie Match / Activity Log panels

A bar (`GridSplitter`, middle `Auto` row of the nested grid) separates the "Movie Match" and "Activity Log" cards: dragging it enlarges one at the expense of the other. It is only active (`IsEnabled`), and its grip only visible, when both cards are expanded (`CanResizePanels`). "Original Files" is not affected.

The `GridSplitter` writes the new heights directly to both `RowDefinition`s (as `Star`, pixel values); their `Mode=TwoWay` bindings send them back to the `MovieMatchRowHeight`/`ActivityLogRowHeight` setters of `MainViewModel`, which hand them to `PanelSplitLayout` (an `Auto` value or a collapsed card is ignored). Collapsing then expanding a card therefore brings back the chosen size.

| Element | Role |
|---|---|
| `Services/PanelSplitLayout.cs` | Pure class: `Star` weights of both rows. The default weights are constants (`2` and `1.3`, the original values); `Reset()` returns to them exactly. `ApplyRatio(double?)` applies a remembered proportion, bounded between `0.15` and `0.85` (`null` or invalid → default) |
| `Services/PanelSplitStore.cs` (`IPanelSplitStore`) | `SettingsPanelSplitStore` reads/writes `MovieMatchPanelRatio`, **only** when `RememberPanelSplit` is checked; injected into `MainViewModel` (optional constructor parameter), so it can be replaced by a mock in tests |
| `MainWindow.axaml.cs` | `Closing` calls `SavePanelSplit()`: the proportion is saved when the window closes |
| `SettingsWindow` | **Remember the size of the Movie Match / Activity Log panels** checkbox and **Restore the default size** button (Panels section). The button raises the `PanelSplitResetRequested` event, which `MainViewModel` subscribes to when opening Settings: `ResetPanelSplit()` applies **immediately**, without waiting for **SAVE** |

- **Option unchecked (default)**: the bar works during the session, but every launch starts again from `2*`/`1.3*`. Saving the Settings with the box unchecked clears the remembered proportion.
- **Option checked**: the proportion is saved on close and applied again at the next launch, brought back between `0.15` and `0.85` if needed.

### Pinned folder in Original Files

When all files of `FilesCollection` come from the same folder, its path is shown in the header of the "Original Files" panel, right-aligned just before a **Pin** checkbox. If the files come from different folders (or if the list is empty and no folder is pinned), the header shows nothing and each row of the list shows its own folder as a subtitle (`FileEntryViewModel.ShowDirectorySubtitle`).

Reactive recomputation through `MainViewModel.RefreshCommonDirectory()`, called on every change of `FilesCollection` (`CollectionChanged`):
- Common folder found → `HasCommonDirectory = true`, `CommonDirectoryDisplay` = that folder; if `KeepDirectoryTemporarily` (Pin) is also checked, the folder is stored in the private field `_frozenDirectory`.
- Different folders → `HasCommonDirectory = false`, **Pin** is automatically unchecked (`_frozenDirectory` cleared): the notion of a "single folder" no longer makes sense.
- Empty list → the header then relies on `_frozenDirectory` rather than on `FilesCollection`: if it is set (Pin checked before the Clear), `HasCommonDirectory`/`CommonDirectoryDisplay` keep showing that folder and the box stays checked; otherwise the header disappears.

Effects on existing actions:
- **Clear** (`OnClear`) now **always** empties `FilesCollection`/`_selectedFilePaths`, whatever the Pin state — only the header display (driven by `_frozenDirectory`) survives if Pin was checked.
- **Open** (`OnOpenAsync`) uses `_frozenDirectory` as the starting folder of the file picker (`SuggestedStartLocation`) when it is not empty, otherwise `settings.InitialDirectory` as before.

The `KeepDirectoryTemporarily` setter (checked/unchecked manually) updates `_frozenDirectory` immediately (current folder if checked, empty if unchecked) and triggers `RefreshCommonDirectory()` again, so that the header reflects the change without waiting for a change of `FilesCollection`.

### Logging

```csharp
public interface ILogger
{
    void Log(string message);
    IList<string> GetLogs();
    void Clear();
}
```

Implementations: `ObservableCollectionLogger` (Avalonia), the only one in use, and `ConsoleLogger` (available, but used neither by the application nor by the tests).

For audio tracks, extraction starts with a line `[META - Audio] Movie: ProductionCountry=[…] | OriginalLanguage=[…] → fallback language for VO: …` (the language the "VO" fallbacks will produce, or `none` if the production country is missing or if the code is unknown to the `LanguagesByIso6391` and `LanguagesByIso31661` tables — those tracks will end up as `?`). Then come the `[META - Audio …] Track n` lines of all tracks, followed by one `↳ Track n : language - level ●●●○○ (reason)` line per resolved track (with the TagLib fallback, each `↳` line directly follows its `Fallback` line, without a track number), and extraction ends with a line `[META - Audio] Summary: …` — see [Language resolution level](#language-resolution-level).

`ObservableCollectionLogger.Log` **blocks the calling thread** through `Dispatcher.UIThread.InvokeAsync(...).GetAwaiter().GetResult()` when the call comes from a background thread (instead of a plain fire-and-forget `Post`): this guarantees that the message has actually been added to `LogsCollection` before `Log(...)` returns, so the order shown on screen exactly matches the call order in the code — important because `MediaInfoSession`/the extractors log from the pool thread of the `Task.Run` in `MovieSearchService.SearchAsync`, before what follows (e.g. the `[BUILD]` of `BuildFileName.Build`) logs from the continuation.

### NuGet dependencies

| Package | Version | Role |
|---------|---------|------|
| TMDbLib | 4.0.0 | TMDB API |
| MovieCollection.OpenMovieDatabase | 4.0.4 | OMDb/IMDB API |
| TagLibSharp | 2.3.0 | Audio/video metadata |
| MediaInfo.Wrapper.Core | 26.10.0 | Media inspection |
| Avalonia / Avalonia.Desktop / Avalonia.Themes.Fluent | 12.2.1 | Cross-platform UI |
| Avalonia.Fonts.Inter | 12.2.1 | Embedded Inter font, used by default |

Tests: MSTest 4.5.3, Moq 4.21.0, Avalonia.Headless 12.2.1.

> Configuration is read through `System.Text.Json` (`SettingsManager`); `Microsoft.Extensions.Configuration.Json` was removed, `TmdbApi` and `BuildFileName` now going through `SettingsManager`. This list is also shown in the **Version** window (`VersionWindow.axaml.cs`) — keep it in sync.

---

## Action guide

The table and the workflow below describe Movies mode. For series, see [Series mode](#series-mode).

```
[OPEN]  [SEARCH]  [RENAME]  [CLEAR]  [SETTINGS]  [VERSION]
```

| Button | Function |
|--------|---------|
| **Open** | Opens a native file picker — starting in the pinned folder (**Pin**) if there is one, otherwise in the folder configured in Settings — then, if files were chosen, clears the whole state (like Clear) and loads the videos into **Original Files** (cancelling the picker changes nothing). Alternative: **drag and drop** the files onto the "Original Files" panel (same effect as Open; a drop without any valid video file leaves the list untouched) — see [File drag and drop](#file-drag-and-drop) |
| **Search** | Cleans the name, queries TMDB or OMDb (depending on `MovieApiProvider`), fills the **Movie Match** card (selected movie + candidates + proposed name) |
| **Rename** | Renames the file on disk from the candidate selected in Movie Match and the current format |
| **Clear** | Empties files, Movie Match (candidates, selected movie, badges) and logs — if the **Pin** checkbox in the "Original Files" header is checked, the folder stays displayed and will be the starting point of the next Open |
| **Settings** | Opens the settings (interface language, provider, API keys, title language, directory, theme, movie format, series format, Activity Log panel by default, remembering and resetting the panel size) |
| **Version** | Shows the application version, its features and the list of NuGet packages used |

### Workflow

```
OPEN → clears the previous state, loads the new files
  ↓
SEARCH → cleans + queries TMDB or OMDb → fills "Movie Match" (default candidate + proposed name)
  ↓
(optional) Choose another movie → updates the preview, without touching the disk
  ↓
RENAME → renames the file on disk from the selected candidate
  ↓
(optional) Choose another movie then RENAME again → fixes a wrong match that was already renamed
  ↓
CLEAR → start over
```

See [Choosing the movie candidate](#choosing-the-movie-candidate) for details on how the Movie Match card works.

---

## Series mode

The **Movies | Series** selector, to the right of the "Original Files" title, switches screens. The header buttons stay the same and act on the displayed mode. Each mode keeps its list and results when you switch to the other one; only the log is shared. The application restarts in the last mode used.

The Series screen puts "Original Files" on the left and "Episodes Found" on the right, in a single list: each file stays next to its episode, even when scrolling.

1. **Open** or **drag and drop** several files onto the card. They are sorted by series, then by season and episode; those whose name has no episode marker are placed at the end. The picker starts in the folder configured in Settings: the **Pin** checkbox only exists in Movies mode.
2. **Search**: each series is looked up only once, and its episodes once per season, whatever the number of files. An unrecognized file is flagged on its row and does not stop the others.
3. **Choose another series**, if the selected one is wrong: the choice applies to all the files of that series.
4. **Rename**: all the files that have a new name are renamed. A failure is shown on its row and does not stop the others; no existing file is overwritten.

Buttons at the end of each row:

| Button | Effect |
|--------|-------|
| **Exclude from renaming** (cross) | The row is grayed out: the file stays on disk, but Search and Rename ignore it, and it no longer counts in the total. Excluding one of two files that would get the same name unblocks the other |
| **Restore this file** (arrow) | Puts an excluded file back in the list. If it was already excluded during the search, run the search again |
| **Edit the new name** (pencil) | After a search, opens the whole name for editing, without the extension, even for an episode not found or a file already renamed. `Enter` confirms, `Esc` cancels |
| **Back to the automatic name** (circular arrow) | Replaces the typed name with the one from the format |

A typed name is written to disk only with **Rename**, which first confirms the names being edited; if one is empty, nothing is renamed. Forbidden characters are replaced and duplicates stay blocked. The typed name is kept when the format or series changes; a new search clears it.

Forms recognized in the file name, after the series name:

| Form | Example |
|-------|---------|
| `SxxExx` | `My.Series.S01E05.1080p.mkv` |
| `1x05` | `My Series - 1x05.mkv` |
| Season and episode in words (French, English, Spanish) | `My Series Season 1 Episode 5.mkv` |
| Several episodes in one file | `My.Series.S01E01E02.mkv`, `My.Series.S01E01-03.mkv` |

Tokens of the series format, separate from the movie one:

| Token | Description | Example |
|-------|-------------|---------|
| `{sn}` | Series name | `My Series` |
| `{y}` | Year the series first aired | `2019` |
| `{r}` / `{r:n.n}` | Series rating, with one decimal | `8.1` |
| `{sa}` | Season, two digits | `01` |
| `{ep}` | Episode, two digits (`01E02` if the file contains several) | `05` |
| `{te}` | Episode title | `The Return` |

Default format and result:
```
{sn} ({y})({r:n.n}) - S{sa}E{ep} - {te}
My Series (2019)(8.1) - S01E05 - The Return
```

> **Note**: the year and rating are those of the series, not of the episode: a different rating per file, placed before the season, would prevent episodes from sorting in order. If one is missing, its empty parentheses are removed. Two files that would get the same new name (duplicate episode, or format without `{ep}`) are not renamed. The codec, resolution and audio language tokens are not available for series. With OMDb, episode titles are in English.

In the code, Series mode does not go through `MainViewModel`: `AppModeViewModel` picks the button commands for the current mode, `SeriesViewModel` holds the state of the screen, and `SeriesSearchService` (Core) matches files to episodes with an `ISeriesApi` provider (`TmdbSeriesApi` or `OmdbSeriesApi`).

---

## Format tokens

The rename format uses tokens between `{ }`:

| Token | Description | Example |
|-------|-------------|---------|
| `{t}` | Movie title | `Inception` |
| `{y}` | Release year | `2010` |
| `{c}` | Production country (ISO code) | `US` |
| `{r}` | Provider rating, rounded to 1 decimal | `8.8` |
| `{r:n.n}` | Same as `{r}` (suffix not interpreted) | `8.8` |
| `{d}` / `{d[n]}` | Director(s), n max (1 if `[n]` is missing) | `Christopher Nolan` |
| `{a[n]}` | Actor(s), n max (1 if `[n]` is missing) | `DiCaprio, Page` |
| `{g[n]}` | Genre(s), n max (1 if `[n]` is missing) | `Action, Adventure` |
| `{vc}` | Video codec | `H265` |
| `{w}` / `{h}` | Width / Height in pixels | `1920` / `1080` |
| `{l[n]{s', '}}` | Audio tracks, n max (1 if `[n]` is missing), optional token-specific separator | `Français, Anglais` |
| `{s', '}` | Global list separator (default `, `), to be placed after the last list token | `, ` |

Format example:
```
{t} ({y})({c})({r:n.n})({d})[{a[3]}]({g[2]})({vc})({w}x{h})({l[3]{s', '}})
```
Result (fictitious movie of the Settings tester):
```
Inception (2010)(US)(8.8)(Christopher Nolan)[DiCaprio, Gordon-Levitt, Page](Action, Adventure)(H265)(1920x1080)(Français, Anglais, Espagnol)
```

The live tester in Settings (**▶ Test** button) shows the result on this fictitious movie before saving, and flags an empty format, an empty result or unrecognized tokens left in the result.

> **Note**: the `{r}` token reflects the rating of the active provider — TMDB vote average or IMDB rating depending on the choice in Settings. The `:n.n` suffix of `{r:n.n}` is not yet interpreted differently from `{r}` by `BuildFileName`: the rating is always rounded to 1 decimal. Both TMDB and OMDb provide it with at least one decimal, so a rating of 8 is written `8.0`. Without a `{s'…'}` placed after it, the separator of the last list token that has one applies to every list without its own separator. The `{ac}`, `{vf}` and `{sl}` tokens are recognized (removed from the generated name) but not implemented yet (TODO in the code).

---

## Tests

```bash
dotnet test MoviesRenamer.Tests
```

MSTest tests in:
- `FileNameCleanerTests.cs` — file name cleanup and parsing
- `AudioTrackExtractorTests.cs` — audio track extraction and language detection (track titles and languages taken from real files), VO fallback on the original language, `VO`/empty track already present handled as a duplicate rather than as `"?"`, resolution levels (Certain → Unknown, Ignored, disputed, duplicate), ISO 639-1 original language and country fallback, common words mistaken for an ISO code, `und` and single `?`
- `AudioTrackExtractorFileTests.cs` — end-to-end detection on real MKV and MP4 files generated by `MinimalMediaFile`: track order, commentary only, `?` last, accented path, missing file and TagLib fallback; `[DoNotParallelize]` class, because MediaInfo options are global to the native library, which crashes if one session sets them while another one reads a file
- `LanguageResolutionTests.cs` — label and gauge of each level, `LanguageResolution.ToString()` format, lowering of a level
- `LanguagesByIso6392Tests.cs` — exact lookup of the ISO 639-2 codes provided by MediaInfo (`bel` → Biélorusse, pseudo-codes and empty code → no language)
- `AudioTrackExclusionRulesTests.cs` — real audio description and commentary variants excluded, normal tracks kept
- `TrackLanguageConflictResolverTests.cs` — settling between `Title` and `Language/String`, French / Québécois family
- `CopiedTrackTitleDetectorTests.cs` — `Title` copied onto tracks of different languages; a track without `Language/String` keeps its `Title`
- `UnreliableTrackLanguageDetectorTests.cs` — `Language/String` copied or crossed between tracks
- `BuildFileNameTests.cs` — name of a movie: each token, rounded rating, number of items and separators of the lists, missing values, unknown tokens, format read from the configuration
- `FileRenamerTests.cs` — physical rename, sanitization of characters forbidden on Windows, error if the file no longer exists
- `DroppedFilesExtractorTests.cs` — partitioning of dragged-and-dropped items (valid video files / folders / unsupported extensions), case-insensitive extension
- `MainViewModelTests.cs` — `AddFiles` (list replacement, common folder), `OnFilesDropped` (list left untouched if no valid file, logs of ignored items) and panel heights (loaded proportion, `Star` setter, collapsed card, `ResetPanelSplit`, `SavePanelSplit`, with a mocked `IPanelSplitStore`); `[DoNotParallelize]` class because each test creates a real `MainViewModel` whose logger goes through `Dispatcher.UIThread`
- `MainViewModelSearchTests.cs` — a new search forgets the movie of the previous one: **Rename** does not touch the file if the search fails or is still running, and does not announce `✓ Renamed` if the file is gone; after **Rename**, a new search works on the renamed file; mocked search service (Moq), `[DoNotParallelize]` class
- `MainWindowPanelSplitterTests.cs` — on the real `MainWindow` (headless), dragging the `GridSplitter` does change the heights in `MainViewModel` (safeguard for the TwoWay binding); `[DoNotParallelize]` class
- `PanelSplitLayoutTests.cs` — default weights, invalid weights ignored, `ApplyRatio` bounds, `Reset`
- `SettingsPanelSplitStoreTests.cs` — proportion read/written only when the option is checked, other settings kept
- `SettingsManagerTests.cs` — older configuration file: each missing setting takes its default value
- `SettingsWindowTitleLanguageTests.cs` — on the real `SettingsWindow` (headless), "Title language" list: alphabetical order, French by default, saving and reading back, greyed out with OMDb; `[DoNotParallelize]` class
- `InterfaceLanguagesTests.cs` — system language (`fr-CA` → French, `de-DE` → English), explicit choice, invalid value
- `InterfaceLanguageSwitchTests.cs` — on the real windows (headless): "Interface language" list, saving, buttons, badge and number of movies translated without restarting; `[DoNotParallelize]` class
- `LocalizationResourcesTests.cs` — same keys and same parameters in every language, view texts that exist, audio languages of the file name identical whatever the interface language
- `VersionWindowTests.cs` — on the real `VersionWindow` (headless), TMDB logo and official notice shown identically in French, English and Spanish; `[DoNotParallelize]` class
- Series mode: `EpisodeMarkerDetectorTests.cs` and `EpisodeFileNameParserTests.cs` (reading names), `EpisodeFileSorterTests.cs` (sorting), `SeriesMatchFinderTests.cs` and `SeriesSearchServiceTests.cs` (choice of the series, file/episode matching, duplicates, exclusion, manual name, with a mocked `ISeriesApi`), `BuildEpisodeFileNameTests.cs` (tokens), `EpisodeRenamerTests.cs` (real files in a temporary folder) and `SeriesModeTests.cs` (mode switch on the real `MainWindow`), `SeriesViewModelTests.cs` (search, rename, excluding a file and typing a name); these last two classes are `[DoNotParallelize]`
- `DefaultFontTests.cs` — the default font declared in `Program.cs` is the Inter font shipped with the application
- `MissingApiKeyTests.cs` — without a TMDB or OMDb key, `MainViewModel` starts and the search reports the missing key; `[DoNotParallelize]` class
- `MovieTitleLanguagesTests.cs` — known, empty or unknown language code
- `MovieMatchFinderTests.cs` — movie found by its title and year (*Seven* 1995), case ignored, missing year or date
- `MovieTitleSelectorTests.cs` — Chinese, Korean or Russian title replaced by the English title, Latin titles kept
- `PersonNameSelectorTests.cs` — choice between the title-language and English name, on real names returned by TMDB (Hungarian, Chinese, Russian, Korean, French or Spanish movie, missing English name)
- `TmdbJsonDeserializationTests.cs` — TMDbLib reading (`TMDbJsonSerializer`) of two real TMDB responses recorded in `TestData/Tmdb/` (*Inception* 2010 search and movie details with credits, in French), with no network and no API key: checks the fields used by `TmdbApi` (title, year, rating, original language, country, genres, director, actors). Safeguard to run again at every TMDbLib version upgrade; to refresh the responses, call again the two URLs given at the top of the class

`AvaloniaTestSetup.cs` (`[AssemblyInitialize]`) starts a *headless* Avalonia environment with a dedicated dispatch loop once per assembly; without it, the blocking `Dispatcher.UIThread.InvokeAsync(...).GetAwaiter().GetResult()` calls of `ObservableCollectionLogger` (see [Logging](#logging)) would hang in tests. It also sets `SettingsManager.PathOverride` to the `AppSettings.json` of the test output directory — the one from `MoviesRenamer.Tests` (`OMDB` provider, dummy key), which replaces the application template there — so that tests never depend on the machine's user configuration file. Finally, it sets French as the default language, so that the expected texts do not depend on the language of the machine. `MSTestSettings.cs` enables method-level parallelization; the classes that use real windows or a real `MainViewModel` opt out of it with `[DoNotParallelize]`.

---

## Troubleshooting

**"DISPLAY not set" (Linux, SSH)**
```bash
export DISPLAY=:0
dotnet run --project MoviesRenamer.Avalonia
```

**MediaInfo not found (Linux)**
```bash
sudo apt install libmms0 libzen0t64
```

**Configuration ignored / API keys not taken into account**

Once it exists, the application reads **only** the user configuration file (`~/.config/MoviesRenamer/AppSettings.json` on Linux, `%USERPROFILE%\Documents\MoviesRenamer\AppSettings.json` on Windows) — not the repository template. Editing `MoviesRenamer.Avalonia/AppSettings.json` has no effect after the first launch.

To start from scratch: delete the user file then restart the application (it is recreated from the template). Or recreate it by hand with the minimal structure:
```json
{
  "AppSettings": {
    "TmdbApiKey": "",
    "OmdbApiKey": "",
    "MovieApiProvider": "TMDB",
    "DefaultMovieFileFormat": "{t} ({y})",
    "InitialDirectory": "",
    "Theme": "Dark",
    "OpenActivityLogPanelByDefault": true
  }
}
```
Missing fields take their default value (lenient `System.Text.Json`). `DefaultMovieFileFormat` must be filled in: its default value is empty, and **Rename** would then reduce the file name to its extension (`.mkv`).

**Avalonia not found**
```bash
dotnet restore MoviesRenamer.Avalonia
dotnet clean MoviesRenamer.Avalonia
dotnet build MoviesRenamer.Avalonia
```

---

## Project history

| Step | Description |
|-------|-------------|
| Origin | Monolithic WinForms application (logic + UI coupled) |
| Restructuring | Extraction of `MoviesRenamer.Core`, creation of `MoviesRenamer.Avalonia` with full MVVM |
| WinForms removal | `MoviesRenamer.WinForms` deleted — Avalonia becomes the only UI, published for Windows and Linux |
| OMDb integration | Added `OmdbApi.cs` (MovieCollection.OpenMovieDatabase), `IMovieApi` interface (formerly `ITmdbApi`), `MovieApiProvider` setting, OMDb key in Settings. Provider reloaded on every search |
| net10.0 unification | `MoviesRenamer.Core` moves from `net8.0;net10.0` to `net10.0` only — every consumer targets net10.0, no need for dual compilation |
| Media extraction refactoring | `ExtractMetaData.cs` split into 3 dedicated classes (`AudioTrackExtractor`, `VideoCodecExtractor`, `VideoResolutionExtractor`) + related interfaces; added `MediaInfoPathHelper` (workaround for non-ASCII paths on Linux) |
| Language table cleanup | Fixed wrong ISO 639-2/639-1/3166-1 codes in `AudioTrackExtractor`, added missing languages, then moved the tables into `LanguagesByCountry.cs`, `LanguagesByIso6392.cs` and `LanguagesByIso31661.cs` |
| "Azerbaijani" false-positive fix | `FindLanguage` matched codes by plain substring (`Contains`): a release group name contained "aze", wrongly detected as the ISO 639-2 code for Azerbaijani and winning the length tie-break against the real codes ("FR", "ENG"). Replaced by word-boundary matching (`IsWholeWordMatch`, `\bcode\b` regex) |
| Movie candidate selection | `IMovieApi.SearchMovie` → `SearchMovies` (returns all enriched candidates instead of a single automatically chosen movie); `OmdbApi` extended to use the OMDb list search endpoint (`s=`) like TMDB; added `MovieSearchService.SelectCandidate` (in-memory movie switch, without a network call); `FileRenamer.Rename` now returns the new path; "RENAMED FILES" section replaced by the interactive "Movie Match" card in `MainWindow.axaml`/`MainViewModel` |
| Single metadata read | Each extractor opened and parsed the file on its own (3 native `Open()` calls, 3 temporary symlinks, 2 TagLib handles never released): the read time was paid 3 times. Added `MediaInfoSession` (shared single opening, `IDisposable`), optional `session` parameter on the 3 `Extract(...)` methods — results unchanged, time divided by ~3 |
| Guaranteed log order | `ObservableCollectionLogger.Log` used `Dispatcher.UIThread.Post` (fire-and-forget) for messages sent from a background thread: nothing guaranteed that the `[META - ...]` lines (logged from the `Task.Run` of `MediaInfoSession`) were added to the collection before the `[BUILD]` logged right after, hence a visible inversion in the ACTIVITY LOG panel. Replaced by a blocking dispatch (`InvokeAsync(...).GetAwaiter().GetResult()`): the displayed order now strictly follows the call order in the code |
| Dependency update | TMDbLib 2.3.0 → 3.0.0 and MediaInfo.Wrapper.Core 21.9.3 → 26.1.0 (major upgrades — `TmdbApi.cs` adapted to the new nullable annotations of TMDbLib 3.0.0); Avalonia/Avalonia.Desktop/Avalonia.Themes.Fluent 12.0.4 → 12.1.0, Microsoft.Extensions.Configuration.Json 10.0.1 → 10.0.10, MSTest 4.0.1 → 4.3.2 (minor/patch) |
| Word-boundary fix with punctuation | `IsWholeWordMatch` used `\bcode\b`: a code such as `"French (VFQ)"` followed by a space (e.g. `"French (VFQ) - Dolby Digital 5.1"`) was not detected, because the transition between two consecutive non-alphanumeric characters (`)` then ` `) is not a regex word boundary — a Quebec movie was therefore labeled "Français" instead of "Québécois". Replaced by `(?<![A-Za-z0-9])code(?![A-Za-z0-9])` lookarounds, which are immune to this case |
| Activity log copy | The content of the ACTIVITY LOG card (non-selectable `TextBlock`) becomes a `SelectableTextBlock`, with a **COPY** button added to the card header (`CopyLogsCommand`/`MainViewModel.OnCopyLogsAsync`, through `TopLevel.Clipboard`). If there is a selection in the log, only the selected text is copied (`SelectableTextBlock.Copy()`); otherwise the whole log (`LogsText`) is copied. The button is marked `Focusable="False"` because `SelectableTextBlock` clears its selection in `OnLostFocus` — a focusable button would have emptied the selection before the command ran |
| Collapsible Movie Match / Activity Log panels | Chevron icon in the header of each card (`ToggleMovieMatchPanelCommand`/`ToggleActivityLogPanelCommand`) that toggles the height of its row between its original `Star` weight and `Auto`. "Original Files" isolated from this toggle through a nested grid in `MainWindow.axaml` (fixed `0.8*`/`3.3*` ratio between Original Files and the Movie Match + Activity Log container): its size therefore never changes, and if both cards are collapsed, the free space simply stays empty under Activity Log instead of being absorbed by Original Files — see [Collapsing the Movie Match / Activity Log panels](#collapsing-the-movie-match--activity-log-panels) |
| Pinned folder in Original Files | Display of the folder shared by the files of `FilesCollection` in the panel header (right-aligned), with a **Pin** checkbox (`KeepDirectoryTemporarily`) that stores it in `_frozenDirectory`: this folder is the starting point of the next Open and stays displayed even after a Clear (which now always empties the file list, unconditionally). `FileEntryViewModel` becomes notifying (`INotifyPropertyChanged`) to drive `ShowDirectorySubtitle` per row when files come from different folders — see [Pinned folder in Original Files](#pinned-folder-in-original-files) |
| "Activity Log open by default" setting | New `AppSettingsData.OpenActivityLogPanelByDefault` field (default `true`, backward compatible without migration) + checkbox in an "Interface" section (now "Panels") of `SettingsWindow`. Determines the state (expanded/collapsed) of the Activity Log card at the next startup — not applied live to an already open window |
| File size + "Not found" status | Size column (`SizeInBytes`/`SizeDisplay` in GB) in "Original Files"; when the provider returns no candidate, `MovieSearchService.SearchAsync` throws an `InvalidOperationException` caught by `MainViewModel.OnSearchAsync` → `HasSearchError`/`SearchErrorMessage`, `✗ Not found` badge and message shown under the badge (`StatusError` class in `MainWindow.axaml`). Added `IMovieApi.ProviderName` to name the provider in the message |
| Broader Québécois detection | New free-text aliases in `LanguagesByCountry`: `French (QC)` / `French QC`, then `Français VFQ` — to recognize Québécois from real audio track `Title` fields |
| Fix suffix brought back to the start of the string | `FileNameCleaner`: removing a known suffix could leave the title starting with a residual separator — fixed (2 lines) |
| File drag and drop | Dropping files from the OS file explorer onto the "Original Files" panel (`DragDrop.AllowDrop` + code-behind handlers). New `Services/SupportedVideoFileTypes` (single source of extensions, shared with the Open `FilePicker`) and `Services/DroppedFilesExtractor` (`IDroppedFilesExtractor`: `IDataTransfer` → valid paths + ignored folder/extension counters). `MainViewModel.AddFiles` extracted as the entry point shared by Open + drop; `OnFilesDropped` leaves the list untouched if there is no valid video file. Hover feedback through `IsDragOverFiles`. Tests: `DroppedFilesExtractorTests`, `MainViewModelTests`, `AvaloniaTestSetup` (shared headless Avalonia) — see [File drag and drop](#file-drag-and-drop) |
| Dependency update (2026-09-07) | Avalonia / Avalonia.Desktop / Avalonia.Themes.Fluent / Avalonia.Headless 12.1.0 → 12.1.2, Microsoft.Extensions.Configuration.Json 10.0.10 → 10.0.11, MovieCollection.OpenMovieDatabase 4.0.3 → 4.0.4, MSTest 4.3.2 → 4.4.0 (patch/minor, no API change); MediaInfo.Wrapper.Core, TagLibSharp, TMDbLib and Moq already up to date |
| User configuration file (2026-09-08) | API keys were only read from the `AppSettings.json` copied next to the exe (through `SettingsManager.DefaultPath` = `AppContext.BaseDirectory`, and `ConfigurationBuilder` in `TmdbApi`/`BuildFileName`) — hence real keys committed to the repository. `ConfigProvider` (path `~/.config/MoviesRenamer/…` / `Documents\MoviesRenamer\…`) existed but was never called. Made concrete and wired into `SettingsManager`: `EnsureUserConfig()` (called at startup) seeds the user file from the template on first launch; `DefaultPath` resolves template ↔ user file; `PathOverride` isolates the tests. `TmdbApi` and `BuildFileName` go through `SettingsManager` → `Microsoft.Extensions.Configuration.Json` removed from `MoviesRenamer.Core`. Versioned template emptied of its keys; `VersionWindow` NuGet list resynchronized — see [Configuration](#configuration) |
| Québécois detection: comparing both fields (2026-09-14) | `ResolveTrackLanguage` stopped as soon as `Title` matched anything, without ever looking at `Language/String` — a corrupted `Title` (`"French (Canada]"`, wrong bracket instead of a parenthesis) then only matched the generic code `"French"`, while `Language/String` contained the clean and more specific code `"French (CA)"` (Québécois). Replaced by `TryResolveBestLanguageMatch` (`AudioTrackExtractor.cs`): computes the best match of `Title` **and** of `Language/String` (through `FindBestMatchInList`, prioritizing the specific `LanguagesByCountry` lists over the generic ISO lists), then keeps the longest `Code` between the two fields (`PickBestMatch`) |
| Québécois detection: generic French no longer ousts a short acronym (2026-09-14) | Corollary of the previous point: a short Québécois acronym (`VFQ`, `VOQ`, `VQ`, `QC`, 2-3 characters) lost the length tie-break against `"French"`/`"Français"`/`"Francais"` (6-8 characters) found in the other field, although it is more specific. Added `OverrideWithQuebecoisIfAcronymPresent` (`AudioTrackExtractor.cs`), called after `PickBestMatch`: if the selected match is one of these generic codes (case-insensitive comparison) and a Québécois acronym is present as a whole word in `Title` or `Language/String`, the result is forced to "Québécois" |
| Audio language resolution level (2026-10-09) | The log showed the language found for each track without saying **how** it was found. Added `LanguageResolution` / `LanguageResolutionLevel` (`LanguageResolution.cs`): `ResolveTrackLanguage` and `TryResolveBestLanguageMatch` now return the language, a confidence level (Certain, Strong, Medium, Weak, Inferred, Unknown, Ignored) modeled on the pipeline step that concluded, and the reason. Detection of **disputed** tracks (`Title` and `Language/String` disagree → one notch lower, `⚠ disputed`), French/Québécois handled as the same family. A `↳ language - level ●●●○○ (reason)` line follows each track in the log, and a `Summary` per file gives the overall reliability (weakest link). Selected languages, order and file name unchanged — see [Language resolution level](#language-resolution-level) |
| Missing languages added: Bulgarian, Lithuanian, Georgian, Mongolian (2026-10-09) | MediaInfo returns the English name of the language in `Language/String`, missing from every table for three movies — and the VO fallback failed too (codes `bg`, `lt`, `ka` missing from `LanguagesByIso31661`). The track became `"?"`, hence file names with `(Français, )` (`Bulgarian`, `Lithuanian`) or `()` (`Georgian`, single track). Added the free-text aliases `Bulgarian` → Bulgare, `Lithuanian` → Lituanien and `Georgian` → Géorgien (as well as `Mongolian` → Mongol, same family of English names returned by MediaInfo) to `LanguagesByCountry.FreeTextLanguages`, and the VO fallback codes to `LanguagesByIso31661`: countries `BG`, `LT`, `GE` in `Iso3166`, ISO 639-1 code `KA` (Georgian, no associated country) in `Iso3166NonConformes` |
| Fix duplicate VO track shown as "?" (2026-10-09) | A track without usable information (`Title="VO"` and empty `Language`, or both fields empty) in a movie whose original language was already found on another track ended up as `"?"` (e.g. tracks `English`/`eng`, `VO`/empty, `VFF`/`fre` → `[Anglais, ?, Français]`): `CheckIso3166` returned `false` both for "unknown code" and for "language already present", and the pipeline went on until `"?"`. Same defect for a 2-letter country code already resolved. `CheckIso3166` and `CheckVersionOriginal` now return the language found (`null` if unknown) with an `isDuplicate` flag: a duplicate ends the track's resolution without adding anything (`Anglais - Inferred ●○○○○ (…, duplicate not added)`) |
| Bilingual documentation (2026-10-17) | `README.md` (short presentation) and `DOCUMENTATION.md` (full documentation) overlapped, and the whole documentation only existed in French although `README.md` is the page shown by default on GitHub and Gitea. Both merged into a single README available as `README.fr.md` (French) and `README.md` (English), with an identical structure section by section; `DOCUMENTATION.md` deleted and its references updated (`AGENTS.md`, `publish-windows.sh`, `Note` field of the `AppSettings.json` template) |
| Standalone Windows / Linux publishing (2026-10-17) | The published Linux build depended on the system MediaInfo packages (`apt install libmediainfo…`): `MediaInfo.Core.Native` only provides its library in distribution-specific folders (`ubuntu-x64`…), never in the portable `linux-x64` RID, so nothing was embedded. New `publish-linux.sh`: copies `libmediainfo.so` + `libzen.so.0` (`ubuntu-x64` folder) next to the executable and sets up their lookup with `patchelf --set-rpath '$ORIGIN'` — verified: the embedded v26.01 is loaded instead of the system v24.01. `publish-windows.sh` and `publish-linux.sh` first run the tests, then produce an archive (`.zip` / `.tar.gz`, with the `AppSettings.json` template, missing until then from the Windows output) and its `.sha256` checksum, without `.pdb`. New [Installation (end user)](#installation-end-user) section |
| Dependency update (2026-10-24) | Avalonia / Avalonia.Desktop / Avalonia.Themes.Fluent / Avalonia.Headless 12.1.2 → 12.1.4, MediaInfo.Wrapper.Core 26.1.0 → 26.10.0, MSTest 4.4.0 → 4.5.1, Moq 4.20.72 → 4.21.0 (patch/minor, no API change); TMDbLib, TagLibSharp and MovieCollection.OpenMovieDatabase already up to date. `MediaInfo.Core.Native` 26.10 replaces its distribution-specific folders (`ubuntu-x64`…) with the portable `linux-x64` RID, and `libmediainfo.so` now depends on `libmms.so.0`: `publish-linux.sh` failed (`ubuntu-x64` folder not found), and its library, embedded in the bundle by default and extracted to `~/.cache`, would have looked up `libzen` and `libmms` in the system. Added the `KeepMediaInfoOutsideSingleFileBundle` target to `MoviesRenamer.Avalonia.csproj`; `publish-linux.sh` ships `libmms.so.0` in the archive — verified: all three libraries are loaded from the application folder. During development, the package's v26.10 is used instead of the system one: `libmediainfo0v5` and `libmediainfo-dev` are no longer needed, only `libmms0` and `libzen0t64` remain required — see [Publishing a standalone build (Windows / Linux)](#publishing-a-standalone-build-windows--linux) |
| TMDbLib 4.0.0 upgrade and JSON reading test (2026-10-31) | TMDbLib 3.0.0 → 4.0.0: major version that replaces Newtonsoft.Json with System.Text.Json to read TMDB responses. The classes and methods used by `TmdbApi` are unchanged (the code compiles as is), but a change of JSON reader can leave a field empty without any compilation error. Added `TmdbJsonDeserializationTests`: two real recorded TMDB responses (`TestData/Tmdb/`, *Inception*), read by `TMDbJsonSerializer` with no network and no API key — tests green on 3.0.0 then on 4.0.0. Newtonsoft.Json remains a dependency of MovieCollection.OpenMovieDatabase |
| Audio languages: reading the MediaInfo ISO code (2026-11-08) | MediaInfo returns the English name (`Norwegian`, `Hebrew`, `Serbian`, `Ukrainian`, `Wolof`…), missing from the tables, and the track fell back on the movie's original language, often already present (one movie lost Hebrew, another one Norwegian, and a Serbian track ended as `?`). `AudioTrackExtractor` now also reads `Language/String3` (ISO 639-2 code computed by MediaInfo) into an `AudioTrackMetadata`, and a new `TryResolveFromIsoCode` step looks it up by strict equality (`LanguagesByIso6392.FindByMediaInfoCode`, new `MediaInfoCodes` list: `nob`, `scc`, `wol`, `yue`, `bel` → Biélorusse…) before any VO fallback, at the Strong level. Both MediaInfo paths go through a single `ResolveTracks` method, testable without a video file. Since tracks are read before being resolved, each `↳` log line recalls its track number (`↳ Track 2 : …`) |
| Audio languages: excluding audio description and commentary (2026-11-08) | Audio description and commentary tracks were counted as language tracks: `CleanForMatching` removed "Audio" *before* the exclusion test (`French [Audiodescription]` became `French [description]`), and `AD`, `Audio Description`, `Audio-Description`, `Vidéodescription` or the singular `Commentaire` were not in the list. Visible effect: two movies gained a "Québécois" from their AD track tagged `fr-CA`, a third one a "Français". New `AudioTrackExclusionRules` class (the `AcronymeWordExcluded` list moves there), applied to the raw values, with the `AD` abbreviation as a whole word (in capitals, or in parentheses/brackets). The `FR AD` → Français entry of `FreeTextLanguages` is removed: every AD track is now excluded. |
| Audio languages: new Title / Language conflict rule (2026-11-08) | When `Title` and `Language/String` named two different languages, the longest code won: "English" (7 letters) beat "French" (6) but lost to "Français" (8). French dubs were lost (`French AC3`/`English`, `FR VFi`/`English`, `English DTS-HD`/`French`) as well as Quebec French dubs (`FR VFQ`/`English`). New rule (`TrackLanguageConflictResolver`): `Title` wins if `Language/String` is English (a tool default), otherwise `Language/String` wins. File analysis before resolution: `CopiedTrackTitleDetector` ignores a `Title` copied onto tracks of different languages, `UnreliableTrackLanguageDetector` ignores a `Language/String` that is copied (`fr` on the English original) or crossed. A Québécois forced by an acronym can now be "disputed". |
| Audio languages: Quebec French mentions `Canadian` / `Québec` (2026-11-08) | When the France and Quebec French dubs both carry the `fr` code, only the `Title` tells them apart, and some mentions were not recognised: movies with `(Canadian)` / `(Parisian)`, `Canadian` / `European` or `Français (Québec)` only showed "Français". `OverrideWithQuebecoisIfAcronymPresent` now recognises the mentions `Canadian`, `Canada`, `Québec` and `Quebec`, except when a France or international marker is in the same field (`VFI (doublée au Québec sans accent)` stays French); explicit acronyms (`VFQ`…) always win. |
| Dependency update (2026-11-11) | Avalonia / Avalonia.Desktop / Avalonia.Themes.Fluent / Avalonia.Headless 12.1.4 → 12.1.6, MSTest 4.5.1 → 4.5.3 (patch releases, no API change); the `MoviesRenamer.Core` packages (MediaInfo, TagLibSharp, TMDbLib, MovieCollection.OpenMovieDatabase) and Moq already up to date |
| Resizing the Movie Match / Activity Log panels (2026-11-11) | The Movie Match and Activity Log cards had a fixed size (`2*`/`1.3*`): no way to enlarge the log or the result. Added a `GridSplitter` between them (only active when both cards are expanded), whose heights go back to `MainViewModel` through a TwoWay binding and are held by `PanelSplitLayout`. New Settings option "Remember the size of the panels" (`RememberPanelSplit`, `false` by default): the proportion (`MovieMatchPanelRatio`) is saved on close through `IPanelSplitStore`; "Restore the default size" button applied immediately. Also fixed `SettingsWindow.OnSaveClick`, which created a blank `AppSettingsData`: every Save erased `Note` (and would have erased the proportion); it now starts from the existing file. Finally, the left column of Settings now scrolls (default height raised to 780 px): it overflowed under the Cancel / Save buttons — see [Resizing the Movie Match / Activity Log panels](#resizing-the-movie-match--activity-log-panels) |
| Documentation review (2026-11-20) | Review of both READMEs against the code, running the published examples. Fixes: actual behavior of **Rename** (name written to disk, list not updated), separators and `{r:n.n}`, `IsExactMatch` (read by no code), `MovieMatchPanelRatio` bounds, order of the audio log lines, levels of disputed tracks, folder of the Linux shortcut icon (the image is 128 px), tests and `Assets/` folder missing from the documentation. No code change |
| Audio languages: original language, false ISO codes, `und` and unknown tracks (2026-11-21) | A Japanese, Korean, Swedish or Danish movie with an unlabelled track ended up as `?`, because `OriginalLanguage` (TMDB language code) was looked up in a country code table; an Arabic movie became "Espagnol" (`ar` = Argentina). New `LanguagesByIso6391` table; `TmdbApi` no longer passes the country code in place of a missing language, and `AudioTrackExtractor` falls back on the country without reading it as a language (`BE` is not Belarusian). `TitleIsoCodeCredibility` discards an ISO code that is only a common word ("Cat" in English), `und` no longer erases a readable language, several unknown tracks give a single `?`, and the MP4 branch of the TagLib fallback, which did not work, is removed. 52 test cases added, including real generated MKV/MP4 files (`MinimalMediaFile`): `AudioTrackExtractor` coverage from 72% to 96% of lines and from 56% to 87% of branches. |
| Dependency update (2026-12-09) | Avalonia / Avalonia.Desktop / Avalonia.Themes.Fluent / Avalonia.Headless 12.1.6 → 12.2.1 (minor release, published on 2026-12-01; builds without any code change and all 253 tests pass); all other packages already up to date. Every build also showed 3 MSB6003 warnings: the `CreateMediaInfoCoreNativeSymlinks` target of MediaInfo.Core.Native creates `libmediainfo.26.10.so → libmediainfo.so` links in `bin/` and in a `publish/` folder that does not exist during a build. These links were useless (those in `bin/` were dangling, since the library is loaded from `runtimes/linux-x64/native`, and `publish-linux.sh` only ships `libmediainfo.so`): the new `Directory.Build.targets` replaces this target with an empty one. Build without warnings, Linux archive checked (`libzen`/`libmms` still loaded from the application folder) |
| First name / family name order of TMDB directors and actors (2026-12-12) | A Hungarian movie gave "Enyedi Ildikó" and "Borbély Alexandra": when there is no French name, TMDB returns the Hungarian form (family name first), and the application only used the English name for non-Latin scripts. The rule moves from `TmdbApi` to `PersonNameSelector`: the English name is also used when the French name is only the original name and the English one has the same words in another order, except for a French-language movie. Simulation on TMDB: 806 names changed out of 2,030 in 100 Hungarian movies, 43 out of about 80,000 in 2,200 movies in 21 other languages (mostly Hungarian and Chinese names). 16 test cases added — see [IMovieApi interface](#imovieapi-interface) |
| Movie title language (2026-12-12) | TMDB titles, genres and names were always requested in French. New `MovieTitleLanguage` setting and "Title language" list in Settings (French by default, English, Spanish, Italian, German; TMDB only). `PersonNameSelector` applies its rules to the chosen language: with English, the English name takes precedence. A file carrying a title in another language is still recognized (`MovieMatchFinder`), and a Chinese, Korean or Russian title with no translation is replaced by the English title (`MovieTitleSelector`): these two points also apply in French (*The Godfather* 1972 is now an exact match) |
| Fix crash at startup without an OMDb key (2026-12-12) | With OMDb selected and no key, the application no longer started (`'ApiKey' cannot be null or empty`) and the configuration file had to be fixed by hand: `OmdbApi` created its client in its constructor, called at launch by `MainViewModel`. The client is now created on the first search, and `ApiKeyGuard` shows "OMDb API key missing: enter it in Settings" under the badge. Same message for TMDB, which displayed "Value does not fall within the expected range" |
| Fix rename using the movie of a previous search (2026-12-12) | After a failed search (missing key, network, no movie), the card showed `✗ Not found` but **Rename** still renamed the file with the result of the previous search, hidden but still in memory; same risk while a search was running. `MainViewModel` now clears this result as soon as **Search** is clicked (`ClearSearchResult`, shared with **Clear**). The search service can now be injected through its constructor for tests |
| Multilingual interface (2026-12-12) | The interface mixed English (buttons, card titles, badges) and French (tooltips, help, log). All texts move to `.resx` files in French, English and Spanish; new `InterfaceLanguage` setting and "Interface language" list in Settings, which follows the system language by default and applies without restarting. Avalonia's Cut / Copy / Paste context menu is translated too. Generated file names do not change. Along the way, the `[META - Ouverture]` and `[META - Résolution]` prefixes become `[META - Open]` and `[META - Resolution]`, the window title loses the word "Version", and the minimum width goes from 900 to 1020 px: the **Version** button was cut off below that — see [Interface language](#interface-language) |
| Documentation review (2026-12-12) | Review of both READMEs against the code and against each other, running the published examples (log, messages, format). Fixes: adding a title language (three places to extend, not one), when the title language takes effect, test classes excluded from parallelization, labels left in the other language, including in this history. No code change |
| Fix "Renamed" shown for a missing file (2026-12-12) | If the file was moved or deleted between the search and the click on **Rename**, the application showed `✓ Renamed` and "File renamed successfully" although nothing had been renamed: `FileRenamer.Rename` returned `null` and `MainViewModel` ignored it. It now throws an exception, written to the log, and the badge shows `○ Pending`, even after a first successful rename |
| Fix command-line window on Windows (2026-12-13) | On Windows, an empty command-line window opened with the application and stayed until it was closed: the project was compiled as a console program (`OutputType` set to `Exe`). It is now `WinExe`. No message is lost, the log is shown in the application; nothing changes on Linux |
| GPL-3.0 license and TMDB notice (2026-12-13) | The project had no license, so nobody was allowed to reuse it. It is now under GPL-3.0 (`LICENSE`). The notice required by the TMDB API terms was also missing: the Version window now shows the TMDB logo and the official sentence, in English in every language. See [License](#license) |
| Anonymous movies and names (2026-12-13) | The tests, the code comments and this history mentioned movies and group names taken from real files. They are replaced with a description of the case or with invented names, without changing what the tests check. Only public examples related to TMDB remain (*Inception*, *Seven*…) |
| Fix crash at startup without a system font (2026-12-13) | On a Windows 11 computer, the application stopped at launch (`Default font family name can't be null or empty`): Avalonia found neither a default font nor any installed font. The Inter font is now embedded (`Avalonia.Fonts.Inter`) and declared as the default in `Program.cs`, because `WithInterFont()` alone does not prevent the error. The interface therefore uses the same font on Windows and Linux. If the system provides no font, a few symbols missing from Inter (▼ chevrons) appear as an unknown character. As Inter is slightly wider, the help in the Settings window gets a right margin so that it does not run under the scroll bar |
| Fix new search after a rename (2026-12-21) | After **Search** then **Rename**, a new click on **Search** proposed a name without codec, resolution or audio language: the "Original Files" list and the search kept the old file name, which no longer existed in the folder. The same movie was found, but MediaInfo could not find the file. `MainViewModel` now takes the new name after each successful rename: the list shows it and the next search analyzes the renamed file |
| Series mode (2026-12-23) | The application could only rename movies, one file at a time. New **Movies \| Series** selector to the right of the "Original Files" title and two-column Series screen (one file, one episode), with the whole list renamed at once and its own format (`DefaultSeriesFileFormat`). The series code is separate from the movie code (`ISeriesApi`, `SeriesSearchService`, `SeriesViewModel`…); on the movie side, only the replacement of forbidden characters moves from `FileRenamer` to `FileNameSanitizer`, without changing the names produced. See [Series mode](#series-mode) |
| Series mode: exclude a file, edit a name (2026-12-23) | A suggested name that was not right could be neither corrected nor set aside: **Rename** processed the whole list. Each row now has buttons to exclude the file (grayed-out row, can be restored) and to type its name (`EpisodeMatch.IsExcluded`, `TryUseManualName`). Each row is linked to its result instead of its position in the list, so that an exclusion does not shift the names. See [Series mode](#series-mode) |
| Documentation review (2026-12-26) | Review of both READMEs against the code, running the published examples. Fixes: episode sort order, series lookup, starting folder of **Open** in Series mode, when the series format takes effect, readers of `SettingsManager.DefaultPath`, how `{r}` writes a whole rating (`8.0`, not `8`). No code change |
| Unit test review (2026-12-26) | Some tests chained several actions, others checked the same rule twice, and a few did not prove what their name claimed (technical suffixes, sorting by episode). A test now checks one action and one behavior: 275 methods and 498 cases, up from 213 and 416. Verified by deliberately breaking 184 rules of the code in a copy: the new suite detects 178 of them, the old one 172, with none lost. Fix: the suite sometimes crashed, because several tests opened files with MediaInfo in parallel; they now run one after the other. No change in the application |
| `BuildFileName` tests (2026-12-27) | The class that builds the final name of movies only had one indirect test. New `BuildFileNameTests` class (15 methods, 42 cases): tokens, rating, lists and separators, missing values, format from the configuration. No change in the application |
| Screenshots (2026-12-27) | The READMEs described the application without showing it. Added one screenshot of the Movies screen and one of the Series screen, in French in `README.fr.md` and in English in `README.md`, with a made-up movie and series (`screenshots/` folder). No change in the application |

---

## License

MoviesRenamer is distributed under the [GNU GPL version 3](LICENSE) license: anyone can use it, modify it and redistribute it, provided that modified versions they distribute stay under the same license, with their source code. The libraries used keep their own license (see [NuGet dependencies](#nuget-dependencies)).

**Movie data**: provided by TMDB and OMDb, under their terms of use. The TMDB API is free for non-commercial use. Notice required by TMDB, also shown in the Version window:

<img src="MoviesRenamer.Avalonia/Assets/TmdbLogo.png" alt="TMDB" height="14">

> This program uses TMDB and the TMDB APIs but is not endorsed, certified, or otherwise approved by TMDB.

The TMDB logo belongs to TMDB and is not covered by the project's GPL license. Movie titles are mentioned only as examples.
