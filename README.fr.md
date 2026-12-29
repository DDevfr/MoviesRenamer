# MoviesRenamer

[English](README.md) | **Français**

MoviesRenamer est un logiciel gratuit et open source pour renommer ses films et séries sous Windows et Linux, à partir des données TMDB ou OMDb.

## Sommaire

- [Vue d'ensemble](#vue-densemble)
- [Installation (utilisateur)](#installation-utilisateur)
  - [Windows](#windows)
  - [Linux](#linux)
  - [Premier lancement](#premier-lancement)
  - [Mise à jour](#mise-à-jour)
- [Démarrage rapide](#démarrage-rapide)
- [Installation pas à pas pour développeur](#installation-pas-à-pas-pour-développeur)
  - [Windows 10/11](#windows-1011)
  - [Linux (Ubuntu 24.04 / Zorin OS 18)](#linux-ubuntu-2404--zorin-os-18)
  - [Extensions VS Code](#extensions-vs-code)
  - [Vérifier l'installation](#vérifier-linstallation)
- [Structure du projet](#structure-du-projet)
- [Prérequis](#prérequis)
- [Compilation](#compilation)
- [Lancer l'application](#lancer-lapplication)
- [Publier une version autonome (Windows / Linux)](#publier-une-version-autonome-windows--linux)
- [Configuration](#configuration)
  - [Deux fichiers, deux rôles](#deux-fichiers-deux-rôles)
  - [Résolution (`SettingsManager`)](#résolution-settingsmanager)
  - [Démarche pour un nouvel utilisateur](#démarche-pour-un-nouvel-utilisateur)
- [Architecture technique](#architecture-technique)
  - [Interface IMovieApi](#interface-imovieapi)
  - [Pipeline de recherche (MovieSearchService)](#pipeline-de-recherche-moviesearchservice)
  - [Détection de la langue des pistes audio (AudioTrackExtractor)](#détection-de-la-langue-des-pistes-audio-audiotrackextractor)
  - [Niveau de résolution des langues](#niveau-de-résolution-des-langues)
  - [Mapping OMDb → MovieInformation](#mapping-omdb--movieinformation)
  - [Sélection du film candidat](#sélection-du-film-candidat)
  - [MVVM (Avalonia)](#mvvm-avalonia)
  - [Langue de l'interface](#langue-de-linterface)
  - [Glisser-déposer de fichiers](#glisser-déposer-de-fichiers)
  - [Repli des panneaux Film trouvé / Journal d'activité](#repli-des-panneaux-film-trouvé--journal-dactivité)
  - [Redimensionnement Film trouvé / Journal d'activité](#redimensionnement-film-trouvé--journal-dactivité)
  - [Dossier épinglé dans Fichiers d'origine](#dossier-épinglé-dans-fichiers-dorigine)
  - [Logging](#logging)
  - [Dépendances NuGet](#dépendances-nuget)
- [Guide des actions](#guide-des-actions)
  - [Flux de travail](#flux-de-travail)
- [Mode Séries](#mode-séries)
- [Tokens de format](#tokens-de-format)
- [Tests](#tests)
- [Dépannage](#dépannage)
- [Historique du projet](#historique-du-projet)
- [Licence](#licence)

---

## Vue d'ensemble

Utilitaire de renommage de fichiers vidéo multi-plateforme. L'utilisateur sélectionne des fichiers vidéo, l'application interroge une API de métadonnées (TMDB ou OMDb), propose un film candidat (avec possibilité d'en choisir un autre dans la liste des résultats), extrait les informations du fichier média (codec, résolution, pistes audio), puis construit un nouveau nom de fichier selon un format personnalisable.

**Mode Films** — le film trouvé, le nouveau nom proposé et le journal :

![Écran Films : film trouvé et nouveau nom proposé](screenshots/movies-fr.png)

**Mode Séries** — chaque fichier en face de son épisode :

![Écran Séries : fichiers à gauche, épisodes trouvés à droite](screenshots/series-fr.png)

*Films, séries et noms de ces captures sont inventés.*

- **Interface multilingue** : français, anglais ou espagnol, selon la langue du système (anglais si elle n'est pas disponible) ou au choix dans les Paramètres, sans redémarrage ; le journal suit, les noms de fichiers ne changent pas — voir [Langue de l'interface](#langue-de-linterface)
- **Double source** : TMDB (The Movie Database) ou OMDb (Open Movie Database — données IMDB), sélectionnable dans les Paramètres sans redémarrage
- **Langue des titres** : français, anglais, espagnol, italien ou allemand, au choix dans les Paramètres ; s'applique aussi aux genres et aux noms des réalisateurs et acteurs (TMDB uniquement) — voir [Interface IMovieApi](#interface-imovieapi)
- **Sélection du film candidat** : la carte "Film trouvé" affiche le meilleur candidat trouvé et permet de choisir un autre film (titre, année, réalisateur) parmi les résultats du provider avant de renommer — voir [Sélection du film candidat](#sélection-du-film-candidat)
- **Mode Séries** : un sélecteur **Films | Séries**, à droite du titre "Fichiers d'origine", passe au renommage des épisodes d'une série — une ligne par fichier avec l'épisode trouvé en face, renommage de toute la liste en un clic, exclusion d'un fichier ou modification de son nom sur la ligne, et format de nom propre aux séries — voir [Mode Séries](#mode-séries)
- **Chargement des fichiers** : bouton **Ouvrir** (sélecteur natif) ou **glisser-déposer** depuis l'explorateur de l'OS sur le panneau "Fichiers d'origine" (dossiers et extensions non vidéo ignorés et comptabilisés dans le journal) — voir [Glisser-déposer de fichiers](#glisser-déposer-de-fichiers)
- **Statut de recherche** : la carte "Film trouvé" distingue trois états — `○ En attente`, `✓ Renommé` et `✗ Introuvable` (le provider n'a renvoyé aucun candidat, ou la recherche a échoué : clé API manquante ou invalide, réseau… ; le message d'erreur est affiché sous le badge)
- **Nettoyage des noms** : parsing regex pour extraire le titre et l'année depuis des noms comme `Inception.2010.1080p.BluRay.mkv`
- **Extraction média** : pistes audio (langues), codec vidéo, résolution via MediaInfo et TagLib — chaque langue audio détectée est notée dans le journal par un niveau de confiance (`Français - Certaine ●●●●●` … `? - Inconnue ○○○○○`), avec signalement des pistes contestées et un bilan par fichier — voir [Niveau de résolution des langues](#niveau-de-résolution-des-langues)
- **Format personnalisable** : système de tokens `{t}`, `{y}`, `{d}`, `{a[3]}`, etc. avec testeur live dans les Paramètres — voir [Tokens de format](#tokens-de-format)
- **Journal d'activité copiable** : le texte de la carte JOURNAL D'ACTIVITÉ est sélectionnable (souris, `Ctrl+C`) et un bouton **COPIER** dans son en-tête copie la sélection courante, ou tout le journal si rien n'est sélectionné
- **Panneaux repliables** : les cartes "Film trouvé" et "Journal d'activité" peuvent être repliées/dépliées indépendamment (icône chevron dans leur en-tête) — le panneau restant ouvert récupère l'espace libéré, "Fichiers d'origine" garde toujours la même taille. L'état du "Journal d'activité" au démarrage est configurable dans les Paramètres
- **Panneaux redimensionnables** : une barre entre "Film trouvé" et "Journal d'activité" permet d'agrandir l'une ou l'autre carte. La taille choisie peut être mémorisée d'un lancement à l'autre (option dans les Paramètres), et un bouton des Paramètres rétablit la taille par défaut
- **Dossier épinglable dans Fichiers d'origine** : quand tous les fichiers ouverts partagent le même dossier, son chemin s'affiche dans l'en-tête du panneau, à côté d'une case **Épingler** qui le garde comme dossier de départ de la prochaine ouverture et le fait survivre à Effacer, même liste vide — voir [Dossier épinglé dans Fichiers d'origine](#dossier-épinglé-dans-fichiers-dorigine)
- **Cross-platform** : Windows et Linux (Zorin OS / Ubuntu), interface Avalonia unique

---

## Installation (utilisateur)

Pour utiliser l'application sans environnement de développement. Les versions prêtes à l'emploi sont publiées sur la page **Releases** du dépôt : télécharger l'archive correspondant à son système. **Rien d'autre à installer** : le runtime .NET et MediaInfo sont inclus.

Vérification facultative de l'archive téléchargée, avec le fichier `.sha256` publié à côté d'elle (placé dans le même dossier) :
```bash
sha256sum -c MoviesRenamer-<version>-linux-x64.tar.gz.sha256
```
Sous Windows (PowerShell) : `Get-FileHash MoviesRenamer-<version>-win-x64.zip`, puis comparer avec le contenu du `.sha256`.

### Windows

1. Télécharger `MoviesRenamer-<version>-win-x64.zip` (Windows 10/11, 64 bits).
2. Extraire l'archive dans un dossier, par exemple `%LOCALAPPDATA%\MoviesRenamer`.
3. Lancer `MoviesRenamer.Avalonia.exe`.

L'exécutable n'est pas signé : au premier lancement, Windows SmartScreen peut afficher « Windows a protégé votre ordinateur ». Cliquer sur **Informations complémentaires**, puis sur **Exécuter quand même**.

### Linux

Pour Ubuntu 24.04, Zorin OS 18 et leurs dérivées (64 bits, session graphique X11 ou Wayland) :

```bash
mkdir -p ~/.local/opt/MoviesRenamer
tar -xzf MoviesRenamer-<version>-linux-x64.tar.gz -C ~/.local/opt/MoviesRenamer
~/.local/opt/MoviesRenamer/MoviesRenamer.Avalonia
```

Raccourci dans le menu des applications (facultatif) :

```bash
mkdir -p ~/.local/share/icons/hicolor/128x128/apps ~/.local/share/applications
cp ~/.local/opt/MoviesRenamer/moviesrenamer.png ~/.local/share/icons/hicolor/128x128/apps/
cat > ~/.local/share/applications/moviesrenamer.desktop <<EOF
[Desktop Entry]
Type=Application
Name=Movies Renamer
Comment=Renommer des fichiers vidéo à partir des métadonnées TMDB / OMDb
Exec=$HOME/.local/opt/MoviesRenamer/MoviesRenamer.Avalonia
Icon=moviesrenamer
Terminal=false
Categories=AudioVideo;Video;
StartupWMClass=MoviesRenamer.Avalonia
EOF
```

`StartupWMClass` relie la fenêtre de l'application à ce raccourci (bonne icône dans la barre des tâches).

### Premier lancement

L'application crée son fichier de configuration dans le dossier de l'utilisateur : `~/.config/MoviesRenamer/AppSettings.json` sous Linux, `%USERPROFILE%\Documents\MoviesRenamer\AppSettings.json` sous Windows. Il reste à saisir une clé API TMDB ou OMDb dans l'écran **Paramètres** — voir [Démarche pour un nouvel utilisateur](#démarche-pour-un-nouvel-utilisateur).

### Mise à jour

Télécharger la nouvelle archive et remplacer les fichiers du dossier d'installation. La configuration et les clés API, enregistrées hors de ce dossier, sont conservées.

---

## Démarrage rapide

**Prérequis** : .NET 10.0 SDK — Linux requiert aussi `libmms0` et `libzen0t64` (voir [Prérequis](#prérequis))

Machine neuve, rien d'installé : suivre d'abord [Installation pas à pas pour développeur](#installation-pas-à-pas-pour-développeur).

```bash
# Build
dotnet build

# Lancer
dotnet run --project MoviesRenamer.Avalonia

# Tests
dotnet test MoviesRenamer.Tests
```

Au premier lancement, renseigner une clé API TMDB ou OMDb dans l'écran **Paramètres** — voir [Démarche pour un nouvel utilisateur](#démarche-pour-un-nouvel-utilisateur).

---

## Installation pas à pas pour développeur

Pour partir d'une machine sur laquelle rien n'est installé. À la fin, le projet compile, les tests passent et l'application se lance depuis VS Code.

| Outil | Rôle | Windows | Linux |
|---|---|---|---|
| Git | Récupérer le code source | `winget` | `apt` |
| SDK .NET 10 | Compiler, lancer, tester ; inclut le client NuGet | `winget` | `apt` |
| VS Code | Éditeur, débogage, explorateur de tests | `winget` | paquet `.deb` |
| MediaInfo | Lecture des métadonnées des fichiers vidéo | rien à installer (fourni par NuGet) | fourni par NuGet, plus `libmms0` et `libzen0t64` par `apt` (obligatoire) |

NuGet n'a pas besoin d'être installé à part : le client est intégré au SDK .NET. Les paquets du projet sont téléchargés depuis nuget.org au premier `dotnet restore` (ou `dotnet build`).

### Windows 10/11

Toutes les commandes se lancent dans un terminal **PowerShell**. `winget` est fourni avec Windows 11 et Windows 10 récent ; s'il est absent, installer « App Installer » depuis le Microsoft Store.

1. **Git** :
   ```powershell
   winget install --id Git.Git -e
   ```
2. **SDK .NET 10** (runtime, compilateur et client NuGet) :
   ```powershell
   winget install --id Microsoft.DotNet.SDK.10 -e
   ```
3. **VS Code** :
   ```powershell
   winget install --id Microsoft.VisualStudioCode -e
   ```
4. **Fermer puis rouvrir le terminal**, pour que `git`, `dotnet` et `code` soient trouvés dans le `PATH`.
5. **Récupérer le code source** :
   ```powershell
   git clone <url-du-dépôt> MoviesRenamer
   cd MoviesRenamer
   ```

MediaInfo n'a rien à installer sous Windows : le paquet NuGet `MediaInfo.Core.Native` (dépendance de `MediaInfo.Wrapper.Core`) contient déjà la bibliothèque native `win-x64`.

### Linux (Ubuntu 24.04 / Zorin OS 18)

Zorin OS 18 est basé sur Ubuntu 24.04 (Noble) : les mêmes commandes s'appliquent. Elles se lancent dans un terminal.

1. **Git** :
   ```bash
   sudo apt update
   sudo apt install -y git
   ```
2. **SDK .NET 10** (runtime, compilateur et client NuGet), disponible dans les dépôts officiels d'Ubuntu 24.04 (`noble-updates`) :
   ```bash
   sudo apt install -y dotnet-sdk-10.0
   ```
   Si le paquet est introuvable (autre distribution), le script officiel de Microsoft installe le SDK dans `~/.dotnet` :
   ```bash
   wget https://dot.net/v1/dotnet-install.sh
   bash dotnet-install.sh --channel 10.0
   echo 'export DOTNET_ROOT="$HOME/.dotnet"; export PATH="$DOTNET_ROOT:$PATH"' >> ~/.bashrc
   source ~/.bashrc
   ```
3. **Dépendances de MediaInfo** (obligatoire — voir [Prérequis](#prérequis)) :
   ```bash
   sudo apt install -y libmms0 libzen0t64
   ```
4. **VS Code** : télécharger le paquet `.deb` sur https://code.visualstudio.com/download, puis l'installer depuis le dossier de téléchargement. L'installation propose d'ajouter le dépôt Microsoft, ce qui permet les mises à jour automatiques par `apt` :
   ```bash
   sudo apt install -y ./code_*_amd64.deb
   ```
5. **Récupérer le code source** :
   ```bash
   git clone <url-du-dépôt> MoviesRenamer
   cd MoviesRenamer
   ```

L'interface Avalonia a besoin d'une session graphique (X11 ou Wayland) ; en SSH, voir [Dépannage](#dépannage).

### Extensions VS Code

Ouvrir le dossier du projet avec `code .` (depuis `MoviesRenamer/`), puis installer les extensions depuis le panneau Extensions (`Ctrl+Shift+X`) ou en ligne de commande :

| Extension | Identifiant | Rôle |
|---|---|---|
| C# Dev Kit | `ms-dotnettools.csdevkit` | **Indispensable** : IntelliSense, explorateur de solution, build, débogage et explorateur de tests (installe aussi `ms-dotnettools.csharp`) |
| Avalonia for VS Code | `AvaloniaTeam.vscode-avalonia` | Recommandée : complétion et aperçu des fichiers `.axaml` |
| NuGet Gallery | `patcx.vscode-nuget-gallery` | Optionnelle : rechercher, ajouter et mettre à jour les paquets NuGet par une interface graphique |
| Claude Code / GitHub Copilot Chat | `anthropic.claude-code` / `GitHub.copilot-chat` | Optionnelles : assistants IA ; ils appliquent les règles du dépôt décrites dans `AGENTS.md` |

```bash
code --install-extension ms-dotnettools.csdevkit
code --install-extension AvaloniaTeam.vscode-avalonia
code --install-extension patcx.vscode-nuget-gallery
```

Sans extension, un paquet NuGet s'ajoute en ligne de commande avec `dotnet add <projet> package <Nom>`. Toute nouvelle dépendance est à reporter dans [Dépendances NuGet](#dépendances-nuget).

### Vérifier l'installation

Depuis le dossier `MoviesRenamer/` :

```bash
git --version
dotnet --list-sdks                            # doit afficher une ligne 10.0.x
dotnet restore                                # télécharge les paquets NuGet
dotnet build
dotnet test MoviesRenamer.Tests               # tous les tests doivent passer
dotnet run --project MoviesRenamer.Avalonia   # ouvre la fenêtre principale
```

Pour lancer et déboguer depuis VS Code : `F5`, choisir le débogueur **C#**, puis le projet `MoviesRenamer.Avalonia`. Au premier lancement, renseigner une clé API dans **Paramètres** — voir [Démarche pour un nouvel utilisateur](#démarche-pour-un-nouvel-utilisateur).

---

## Structure du projet

```
MoviesRenamer.sln
├── Directory.Build.props            # AssemblyVersion/FileVersion communs à tous les projets (lu par ApplicationInfo.cs)
├── Directory.Build.targets          # Neutralise la cible de liens symboliques de MediaInfo.Core.Native (avertissements MSB6003)
├── README.fr.md / README.md        # Documentation (français / anglais), de structure identique
├── AGENTS.md                        # Instructions des agents IA (source unique)
├── CLAUDE.md                        # Importe AGENTS.md pour Claude Code
├── .github/copilot-instructions.md  # Renvoie vers AGENTS.md pour GitHub Copilot
├── MoviesRenamer.Core/              # Logique métier partagée (net10.0)
│   ├── Interfaces/
│   │   ├── IAudioTrackExtractor.cs
│   │   ├── IBuildEpisodeFileName.cs # Construction du nom d'un épisode
│   │   ├── IBuildFileName.cs
│   │   ├── IConfigProvider.cs
│   │   ├── IEpisodeFileNameParser.cs
│   │   ├── IEpisodeRenamer.cs
│   │   ├── IFileNameCleaner.cs
│   │   ├── ILogger.cs
│   │   ├── IMovieApi.cs             # Interface commune aux providers TMDB et OMDb
│   │   ├── ISeriesApi.cs            # Interface commune aux providers de séries TMDB et OMDb
│   │   ├── ISeriesSearchService.cs
│   │   ├── IVideoCodecExtractor.cs
│   │   └── IVideoResolutionExtractor.cs
│   ├── Localization/                # CoreTexts.resx (anglais, repli), .fr.resx, .es.resx : textes du journal et des erreurs
│   ├── InterfaceLanguages.cs        # Langues de l'interface et choix de celle à appliquer (setting, sinon système, sinon anglais)
│   ├── TmdbApi.cs                   # Client TMDB (implémente IMovieApi)
│   ├── ApiKeyGuard.cs               # Message commun aux providers quand la clé API est absente
│   ├── MovieTitleLanguages.cs       # Langues proposées pour les titres (français par défaut) : pour en ajouter une en alphabet latin, compléter `All`, `DisplayName` et les fichiers de textes
│   ├── MovieMatchFinder.cs          # Film au même titre et à la même année que le fichier, parmi des résultats TMDB
│   ├── MovieTitleSelector.cs        # Choix entre titre dans la langue choisie et titre anglais (TMDB)
│   ├── PersonNameSelector.cs        # Choix entre nom dans la langue des titres et nom anglais d'un réalisateur ou d'un acteur (TMDB)
│   ├── OmdbApi.cs                   # Client OMDb/IMDB (MovieCollection.OpenMovieDatabase)
│   ├── MovieSearchService.cs        # Orchestration : nettoyage → API → extraction → build
│   ├── FileNameCleaner.cs           # Nettoyage regex (titre, année, extension)
│   ├── BuildFileName.cs             # Construction du nom formaté (tokens)
│   ├── FileRenamer.cs               # Renommage physique sur le disque
│   ├── FileNameSanitizer.cs        # Caractères interdits dans un nom de fichier (films et séries)
│   ├── Series/                      # Mode Séries
│   │   ├── EpisodeMarkerDetector.cs    # Saison et épisode(s) dans un nom de fichier (S01E05, 1x05, Saison 1 Épisode 5)
│   │   ├── EpisodeFileNameParser.cs    # Série, année, saison et épisode(s) d'un fichier
│   │   ├── EpisodeFile.cs              # Modèle — ce que dit le nom du fichier
│   │   ├── EpisodeFileSorter.cs        # Tri des fichiers par série, saison puis épisode
│   │   ├── SeriesInformation.cs        # Modèles — série et épisode
│   │   ├── SeriesMatchFinder.cs        # Série qui correspond le mieux au nom du fichier
│   │   ├── TmdbSeriesApi.cs            # Client TMDB des séries (implémente ISeriesApi)
│   │   ├── OmdbSeriesApi.cs            # Client OMDb/IMDB des séries (implémente ISeriesApi)
│   │   ├── SeriesSearchService.cs      # Orchestration : fichiers → séries → saisons → épisodes → noms
│   │   ├── SeriesSearchResult.cs       # Modèles — résultat par fichier et par série
│   │   ├── SeriesFileFormat.cs         # Format par défaut des épisodes
│   │   ├── BuildEpisodeFileName.cs     # Construction du nom d'un épisode (tokens)
│   │   └── EpisodeRenamer.cs           # Renommage de la liste sur le disque
│   ├── AudioTrackExtractor.cs       # Extraction des pistes audio/langues (MediaInfo + TagLib) + classe VideoLanguage
│   ├── AudioTrackMetadata.cs        # Champs d'une piste audio lus par MediaInfo (Title, Language/String, Language/String3, Default)
│   ├── AudioTrackExclusionRules.cs  # Pistes écartées : commentaires et audiodescription (AD, Audio Description, Vidéodescription…)
│   ├── TrackLanguageConflictResolver.cs # Départage Title / Language en désaccord (Language anglais → Title, sinon Language)
│   ├── CopiedTrackTitleDetector.cs  # Title recopié sur des pistes de langues différentes → ignoré
│   ├── UnreliableTrackLanguageDetector.cs # Language recopié ou croisé entre pistes → ignoré au profit du Title
│   ├── TitleIsoCodeCredibility.cs   # Code ISO d'un Title : vraie langue ou simple mot courant (Cat, Mon, Fin…)
│   ├── LanguageResolution.cs        # Niveau de confiance de la langue détectée pour une piste audio (Certaine → Inconnue)
│   ├── VideoCodecExtractor.cs       # Extraction du codec vidéo (MediaInfo)
│   ├── VideoResolutionExtractor.cs  # Extraction de la résolution (MediaInfo, fallback TagLib)
│   ├── MediaInfoSession.cs          # Ouverture unique du fichier (MediaInfo + symlink + handle TagLib) partagée par les 3 extracteurs
│   ├── MediaInfoPathHelper.cs       # Symlink temporaire pour contourner les chemins non-ASCII sous Linux
│   ├── LanguagesByCountry.cs        # Noms de pays anglais + alias texte libre (VF, TrueFrench, QC, ...) -> langue
│   ├── LanguagesByIso6392.cs        # Codes ISO 639-2 (alpha-3) + heuristiques de codes pays + codes Language/String3 de MediaInfo (égalité stricte)
│   ├── LanguagesByIso31661.cs       # Codes pays ISO 3166-1 (alpha-2) + codes langue ISO 639-1 associés
│   ├── LanguagesByIso6391.cs        # Codes de langue ISO 639-1 : langue originale du film fournie par TMDB
│   ├── FileNameInformation.cs       # Modèle — info extraite du nom de fichier
│   ├── MovieInformation.cs          # Modèle — métadonnées du film
│   ├── AppSettingsModel.cs          # Modèle AppSettingsData + AppSettingsRoot
│   ├── SettingsManager.cs           # Résolution du chemin (modèle livré ↔ fichier utilisateur), seed au 1ᵉʳ lancement, Load/Save JSON via System.Text.Json
│   ├── ConfigProvider.cs            # Chemin du fichier de config utilisateur, OS-aware (Linux/Windows), utilisé par SettingsManager
│   ├── ConsoleLogger.cs             # Logger console (utilisé ni par l'application ni par les tests)
│   └── ApplicationInfo.cs           # Titre de la fenêtre principale (nom + version de l'assembly d'entrée)
├── MoviesRenamer.Avalonia/          # Interface Windows + Linux (net10.0)
│   ├── Assets/                      # Icônes de l'application (MoviesRenamer.ico : exe Windows ; MoviesRenamer.png : fenêtre et raccourci Linux) et logo TMDB (TmdbLogo.png, À propos)
│   ├── Localization/                # UiTexts.resx (anglais, repli), .fr.resx, .es.resx : textes des fenêtres et de la ViewModel
│   ├── Views/
│   │   ├── MainWindow.axaml(.cs)    # Fenêtre principale (MVVM)
│   │   ├── SeriesView.axaml(.cs)       # Écran Séries : fichiers à gauche, épisodes à droite
│   │   ├── ModeSelector.axaml(.cs)     # Sélecteur Films | Séries
│   │   ├── SettingsWindow.axaml(.cs)# Paramètres
│   │   └── VersionWindow.axaml(.cs) # À propos
│   ├── ViewModels/
│   │   ├── AppModeViewModel.cs         # Mode affiché et commandes des boutons de l'en-tête
│   │   ├── SeriesViewModel.cs          # État de l'écran Séries
│   │   ├── EpisodeRowViewModel.cs      # Une ligne : fichier et épisode, exclusion, saisie du nom
│   │   ├── SeriesCandidateViewModel.cs # Séries proposées par « Choisir une autre série »
│   │   ├── ObservableViewModel.cs      # Base des ViewModels du mode Séries
│   │   └── MainViewModel.cs         # ViewModel principal + RelayCommand + FileEntryViewModel / MovieCandidateItemViewModel
│   ├── Services/
│   │   ├── DroppedFilesExtractor.cs # Glisser-déposer : IDataTransfer -> chemins vidéo valides + compteurs d'éléments ignorés
│   │   ├── InterfaceLanguageService.cs # IInterfaceLanguageService : applique la langue de l'interface à toute l'application
│   │   ├── PanelSplitLayout.cs      # Partage de hauteur Film trouvé / Journal d'activité (poids Star, défaut 2*/1.3*, bornes, Reset)
│   │   ├── PanelSplitStore.cs       # IPanelSplitStore + SettingsPanelSplitStore : proportion mémorisée dans les settings (si l'option est cochée)
│   │   ├── AppModeStore.cs             # IAppModeStore + SettingsAppModeStore : dernier mode utilisé
│   │   ├── SeriesSearchServiceFactory.cs # Assemble la recherche de séries selon les settings
│   │   ├── VideoFilePicker.cs          # Sélecteur de fichiers du mode Séries
│   │   └── SupportedVideoFileTypes.cs# Source unique des extensions vidéo (sélecteur Ouvrir + filtrage drag & drop)
│   ├── ObservableCollectionLogger.cs# Logger lié à l'ObservableCollection des logs
│   ├── GlobalUsings.cs
│   ├── Program.cs
│   ├── App.axaml(.cs)
│   └── AppSettings.json             # Modèle de configuration (clés vides) — copié à côté de l'exe, sert de graine au fichier utilisateur ; voir Configuration
├── MoviesRenamer.Tests/             # Tests unitaires MSTest (net10.0)
│   ├── FileNameCleanerTests.cs
│   ├── AudioTrackExtractorTests.cs
│   ├── AudioTrackExtractorFileTests.cs # Détection sur de vrais MKV/MP4 lus par MediaInfo et TagLib (classe [DoNotParallelize])
│   ├── MinimalMediaFile.cs          # Génère ces fichiers de test (métadonnées seules, aucune vidéo versionnée)
│   ├── LanguageResolutionTests.cs   # Libellé, jauge et abaissement des niveaux de confiance
│   ├── LanguagesByIso6392Tests.cs   # Recherche exacte des codes ISO 639-2 fournis par MediaInfo (Language/String3)
│   ├── AudioTrackExclusionRulesTests.cs # Variantes réelles d'audiodescription et de commentaire, et faux positifs à éviter
│   ├── TrackLanguageConflictResolverTests.cs # Règle de départage Title / Language
│   ├── CopiedTrackTitleDetectorTests.cs # Détection des Title recopiés
│   ├── UnreliableTrackLanguageDetectorTests.cs # Détection des Language recopiés ou croisés
│   ├── BuildFileNameTests.cs        # Tokens des films, listes et séparateurs, valeurs absentes
│   ├── FileRenamerTests.cs
│   ├── DroppedFilesExtractorTests.cs# Partitionnement des éléments déposés (fichiers vidéo / dossiers / extensions non supportées)
│   ├── MainViewModelTests.cs        # AddFiles / OnFilesDropped / dossier commun / hauteur des panneaux (classe [DoNotParallelize])
│   ├── MainViewModelSearchTests.cs  # RENOMMER après une recherche réussie, en échec ou en cours, ou si le fichier a disparu ; RECHERCHER après RENOMMER (classe [DoNotParallelize])
│   ├── MainWindowPanelSplitterTests.cs # Le GridSplitter de la vraie MainWindow remonte les hauteurs à la ViewModel (classe [DoNotParallelize])
│   ├── PanelSplitLayoutTests.cs     # Poids par défaut, bornes, Reset
│   ├── SettingsPanelSplitStoreTests.cs # Lecture/écriture de la proportion selon l'option « Mémoriser »
│   ├── SettingsManagerTests.cs      # Anciens fichiers de configuration : valeur par défaut de chaque réglage absent
│   ├── SettingsWindowTitleLanguageTests.cs # Liste « Langue des titres » de la vraie SettingsWindow (classe [DoNotParallelize])
│   ├── InterfaceLanguagesTests.cs   # Langue du système, choix explicite, valeur invalide
│   ├── InterfaceLanguageSwitchTests.cs # Liste « Langue de l'interface » et changement sans redémarrage (classe [DoNotParallelize])
│   ├── LocalizationResourcesTests.cs # Fichiers de textes complets dans chaque langue, noms de fichiers inchangés
│   ├── VersionWindowTests.cs        # Logo et mention TMDB dans la vraie VersionWindow (classe [DoNotParallelize])
│   ├── DefaultFontTests.cs          # La police par défaut est bien livrée avec l'application
│   ├── MissingApiKeyTests.cs        # Démarrage et recherche sans clé API (classe [DoNotParallelize])
│   ├── MovieTitleLanguagesTests.cs  # Lecture du code de langue, français par défaut
│   ├── MovieMatchFinderTests.cs     # Reconnaissance d'un film par son titre et son année
│   ├── MovieTitleSelectorTests.cs   # Repli sur le titre anglais quand le titre n'est pas en alphabet latin
│   ├── PersonNameSelectorTests.cs   # Règle de choix entre nom dans la langue des titres et nom anglais (cas TMDB réels)
│   ├── TmdbJsonDeserializationTests.cs # Lecture par TMDbLib des réponses TMDB enregistrées (garde-fou des montées de version)
│   ├── EpisodeMarkerDetectorTests.cs # Formes de numérotation reconnues, et faux positifs à éviter
│   ├── EpisodeFileNameParserTests.cs # Nom de série nettoyé, fichiers non reconnus
│   ├── EpisodeFileSorterTests.cs   # Tri par saison puis épisode
│   ├── BuildEpisodeFileNameTests.cs # Tokens des séries, épisodes multiples, valeurs absentes
│   ├── SeriesMatchFinderTests.cs   # Choix de la série selon le titre et l'année
│   ├── SeriesSearchServiceTests.cs # Correspondance fichier/épisode, doublons, autre série, autre format, exclusion, nom manuel
│   ├── EpisodeRenamerTests.cs      # Un échec n'arrête pas les autres, aucun écrasement
│   ├── SeriesModeTests.cs          # Changement de mode sur la vraie MainWindow (classe [DoNotParallelize])
│   ├── SeriesViewModelTests.cs     # Recherche, renommage, exclusion et saisie d'un nom (classe [DoNotParallelize])
│   ├── TestSettingsFile.cs          # Fichier de configuration temporaire, le temps d'un test
│   ├── AvaloniaTestSetup.cs         # [AssemblyInitialize] : environnement Avalonia headless + boucle de dispatch dédiée
│   ├── MSTestSettings.cs            # Parallélisation au niveau méthode
│   ├── AppSettings.json             # Configuration de test (provider OMDB + clé factice), ciblée par SettingsManager.PathOverride
│   └── TestData/Tmdb/               # Réponses TMDB enregistrées (Inception : recherche + fiche avec crédits), lues par TmdbJsonDeserializationTests
├── screenshots/                     # Captures d'écran des README, en français (-fr) et en anglais (-en)
├── LICENSE                          # Licence GPL-3.0
├── publish-windows.sh               # Publication autonome win-x64 (zip + .sha256)
└── publish-linux.sh                 # Publication autonome linux-x64 (tar.gz + .sha256, libmediainfo embarquée)
```

---

## Prérequis

- **.NET 10.0 SDK**
- **Windows 10/11** ou **Linux/Zorin OS 18** (nécessite un serveur X11 ou Wayland)
- Sur Linux uniquement :

```bash
sudo apt install libmms0 libzen0t64
```

> En développement (`dotnet build` / `dotnet run`), `libmediainfo.so` et `libzen.so.0` viennent du paquet NuGet `MediaInfo.Core.Native` (dossier `runtimes/linux-x64`, résolu automatiquement par .NET depuis la version 26.10) : la bibliothèque MediaInfo du système n'est plus utilisée. `libmediainfo.so` n'ayant pas de `RUNPATH`, ses dépendances `libzen.so.0` et `libmms.so.0` sont toutefois cherchées dans le système, d'où ces deux paquets. La version publiée par `publish-linux.sh` embarque ses propres copies et n'a pas ce besoin — voir [Publier une version autonome (Windows / Linux)](#publier-une-version-autonome-windows--linux).

---

## Compilation

```bash
# Toute la solution
dotnet build

# Un projet spécifique
dotnet build MoviesRenamer.Avalonia
dotnet build MoviesRenamer.Tests
```

---

## Lancer l'application

```bash
dotnet run --project MoviesRenamer.Avalonia
```

Une version autonome publiée (Windows ou Linux) peut aussi être lancée directement, sans SDK (voir section suivante).

---

## Publier une version autonome (Windows / Linux)

Deux scripts, à lancer depuis Linux, produisent chacun une archive prête à distribuer, accompagnée de son empreinte SHA-256. La personne qui la récupère n'a **rien à installer** (ni .NET, ni MediaInfo) — voir [Installation (utilisateur)](#installation-utilisateur).

| Script | Archive produite dans `publish/` | Contenu |
|---|---|---|
| `./publish-windows.sh` | `MoviesRenamer-<version>-win-x64.zip` + `.sha256` | `MoviesRenamer.Avalonia.exe`, `AppSettings.json` |
| `./publish-linux.sh` | `MoviesRenamer-<version>-linux-x64.tar.gz` + `.sha256` | `MoviesRenamer.Avalonia`, `libmediainfo.so`, `libzen.so.0`, `libmms.so.0`, `AppSettings.json`, `moviesrenamer.png` |

Chaque script lance d'abord les tests (`dotnet test MoviesRenamer.Tests`) et s'arrête s'ils échouent, lit la version dans `Directory.Build.props`, puis exécute :

```bash
dotnet publish MoviesRenamer.Avalonia/MoviesRenamer.Avalonia.csproj \
  -c Release -r <win-x64|linux-x64> --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:PublishReadyToRun=true \
  -p:DebugType=None \
  -o publish/<win-x64|linux-x64>
```

- `--self-contained true` : runtime .NET embarqué, aucune installation requise sur la machine cible
- `PublishSingleFile` + `IncludeNativeLibrariesForSelfExtract` : un seul exécutable, bibliothèques natives extraites temporairement au lancement
- `DebugType=None` : aucun fichier `.pdb` livré
- `OutputType` vaut `WinExe` dans `MoviesRenamer.Avalonia.csproj` : sous Windows, l'application s'ouvre sans fenêtre de ligne de commande (sans effet sous Linux)
- **Ne pas activer `PublishTrimmed`** : MediaInfo.Wrapper.Core et Avalonia ne supportent pas le trimming (plantage par réflexion)
- `AppSettings.json` (le **modèle**, clés vides) est ajouté à l'archive ; au 1ᵉʳ lancement il sème le fichier de configuration utilisateur — voir [Configuration](#configuration)

**MediaInfo sous Windows** : le paquet `MediaInfo.Core.Native` fournit `runtimes/win-x64/native/` (`libmediainfo.dll`, curl, OpenSSL…), retenu par `-r win-x64` et embarqué dans l'exe. Prérequis sur la machine de build : `zip` (`sudo apt install zip`), qui produit l'archive.

**MediaInfo sous Linux** : le paquet fournit `runtimes/linux-x64/native/` (`libmediainfo.so`, `libzen.so.0`), retenu par `-r linux-x64`. Embarquées dans le bundle single-file, ces bibliothèques seraient extraites dans `~/.cache` au lancement, et `libmediainfo.so`, sans `RUNPATH`, chercherait alors ses dépendances dans le système. La cible MSBuild `KeepMediaInfoOutsideSingleFileBundle` (`MoviesRenamer.Avalonia.csproj`) les laisse donc à côté de l'exécutable (dossier exploré au chargement) ; `publish-linux.sh` y ajoute `libmms.so.0`, reprise du système de build car absente du paquet, puis fixe le `RUNPATH` de `libmediainfo.so` à `$ORIGIN` avec `patchelf`, pour qu'elle trouve `libzen.so.0` et `libmms.so.0` à côté d'elle. Ses autres dépendances (`libcurl-gnutls`, `libz`, `libstdc++`…) sont présentes sur toute installation de bureau d'Ubuntu 24.04 / Zorin OS 18 : l'archive cible ces distributions et leurs dérivées. Si la bibliothèque ne se charge pas malgré tout, l'application ne plante pas et passe par le repli TagLib (codec vidéo vide). Prérequis sur la machine de build : `sudo apt install patchelf libmms0`.

**Publier une Release** (à la main, sur Gitea ou GitHub) :
1. Mettre à jour la version dans `Directory.Build.props`, puis lancer `./publish-windows.sh` et `./publish-linux.sh`.
2. Créer et pousser le tag de la version : `git tag v<version>` puis `git push origin v<version>`.
3. Sur la page **Releases** du dépôt, créer une Release sur ce tag, avec des notes de version tirées des nouvelles lignes de [Historique du projet](#historique-du-projet).
4. Joindre les deux archives et leurs fichiers `.sha256`.

Les archives ne sont jamais committées : `publish/` est dans `.gitignore`.

---

## Configuration

### Deux fichiers, deux rôles

| Fichier | Suivi par Git ? | Rôle |
|---|---|---|
| `MoviesRenamer.Avalonia/AppSettings.json` | **oui** | **Modèle** livré avec l'application (copié à côté de l'exécutable via `CopyToOutputDirectory`). Clés vides. Sert uniquement de graine et de repli. Ne jamais y mettre de clé API. |
| Fichier de configuration **utilisateur** (voir chemins ci-dessous) | **non** (hors dépôt) | Fichier réellement lu et écrit par l'application : langue de l'interface, provider, clés API, langue des titres, répertoire initial, thème, format de renommage, préférences d'interface. C'est aussi ce que l'écran **Paramètres** enregistre. |

Chemins du fichier utilisateur (résolus par `ConfigProvider`, répertoire créé au besoin) :
- **Linux** : `~/.config/MoviesRenamer/AppSettings.json`
- **Windows** : `%USERPROFILE%\Documents\MoviesRenamer\AppSettings.json` (dossier Documents de l'utilisateur : si Windows le redirige, par exemple vers OneDrive, le fichier suit cette redirection)

### Résolution (`SettingsManager`)

- `SettingsManager.EnsureUserConfig()` est appelé une fois au démarrage (`App.OnFrameworkInitializationCompleted`) : si le fichier utilisateur n'existe pas, il est **créé par copie du modèle** livré (ou avec des valeurs par défaut si le modèle est introuvable).
- `SettingsManager.DefaultPath` — chemin effectivement utilisé par tous les lecteurs (`App`, `MainViewModel`, `SettingsWindow`, `SettingsPanelSplitStore`, `TmdbApi`, `BuildFileName`, et pour le mode Séries `SeriesViewModel`, `SettingsAppModeStore`, `SeriesSearchServiceFactory`, `VideoFilePicker`) : le fichier utilisateur dès qu'il existe, sinon le modèle livré. `SettingsManager.PathOverride` force ce chemin en tests.
- Une fois le fichier utilisateur créé, **le modèle n'est plus relu** : le modifier n'a plus d'effet, tout se règle dans le fichier utilisateur (ou via les Paramètres).

### Démarche pour un nouvel utilisateur

1. Lancer l'application une première fois → le fichier utilisateur est créé automatiquement à partir du modèle (clés vides).
2. Obtenir une clé API :
   - **TMDB** : https://www.themoviedb.org/settings/api (bouton _→ Obtenir une clé sur themoviedb.org_ dans l'aide des Paramètres)
   - **OMDb** : https://www.omdbapi.com/apikey.aspx (bouton _→ Obtenir une clé sur omdbapi.com_ dans l'aide des Paramètres)
3. Renseigner la clé, soit **via l'écran Paramètres** (recommandé — il écrit dans le bon fichier), soit en éditant directement le fichier utilisateur :

```json
{
  "AppSettings": {
    "InterfaceLanguage": "Auto",
    "TmdbApiKey": "votre_clé_tmdb",
    "OmdbApiKey": "votre_clé_omdb",
    "MovieApiProvider": "TMDB",
    "MovieTitleLanguage": "fr",
    "Note": "champ libre non lu par le code — commentaire",
    "DefaultMovieFileFormat": "{t} ({y})({c})({r:n.n})({d})[{a[3]}]({g[2]})({vc})({w}x{h})({l[3]{s', '}}){s', '}",
    "DefaultSeriesFileFormat": "{sn} ({y})({r:n.n}) - S{sa}E{ep} - {te}",
    "SeriesMode": false,
    "InitialDirectory": "/chemin/vers/vos/films",
    "Theme": "Dark",
    "OpenActivityLogPanelByDefault": true,
    "RememberPanelSplit": false,
    "MovieMatchPanelRatio": null
  }
}
```

- `InterfaceLanguage` : langue de l'interface et du journal — `"Auto"` (défaut, langue du système), `"fr"`, `"en"` ou `"es"`, modifiable dans les Paramètres. Absent ou inconnu, il vaut `"Auto"` — voir [Langue de l'interface](#langue-de-linterface)
- `MovieApiProvider` : `"TMDB"` ou `"OMDB"` — détermine quelle API est utilisée à chaque recherche (seule la clé du provider choisi est nécessaire)
- `MovieTitleLanguage` : langue des titres, des genres et des noms demandée à TMDB — `"fr"` (défaut), `"en"`, `"es"`, `"it"` ou `"de"`, modifiable dans les Paramètres (liste « Langue des titres », par ordre alphabétique). Absent ou inconnu, il vaut `"fr"` ; sans effet avec OMDb
- `DefaultSeriesFileFormat` : format des noms d'épisodes, modifiable dans les Paramètres. Absent ou vide, il prend la valeur ci-dessus — voir [Mode Séries](#mode-séries)
- `SeriesMode` : dernier mode utilisé, repris au lancement suivant — `false` (défaut) pour Films, `true` pour Séries
- `OpenActivityLogPanelByDefault` : état (ouvert/replié) de la carte "Journal d'activité" au **prochain démarrage** — modifiable dans les Paramètres (section "Panneaux"), absent d'un fichier existant il vaut `true` par défaut (désérialisation JSON tolérante de `System.Text.Json`)
- `RememberPanelSplit` : mémoriser ou non la taille des cartes "Film trouvé" / "Journal d'activité" d'un lancement à l'autre — modifiable dans les Paramètres (section "Panneaux"), `false` par défaut
- `MovieMatchPanelRatio` : part de "Film trouvé" dans la hauteur des deux cartes, écrite à la fermeture de l'application si `RememberPanelSplit` vaut `true` et ramenée entre `0.15` et `0.85` au lancement suivant ; `null` = taille par défaut (`2*`/`1.3*`, soit ≈ `0.606`) — voir [Redimensionnement Film trouvé / Journal d'activité](#redimensionnement-film-trouvé--journal-dactivité)
- `Note` : champ libre, jamais lu par le code (sert de commentaire ; conservé lors d'un enregistrement depuis l'écran Paramètres)

---

## Architecture technique

### Interface IMovieApi

Les deux providers implémentent la même interface définie dans `Interfaces/IMovieApi.cs` :

```csharp
public interface IMovieApi
{
    string ProviderName { get; }
    MovieSearchCandidates SearchMovies(FileNameInformation fileNameInfo);
}
```

`ProviderName` vaut `"TMDB"` pour `TmdbApi` et `"IMDB via OMDB"` pour `OmdbApi` ; il ne sert que dans le message d'erreur ci-dessous. Le badge de la carte Film trouvé affiche indépendamment `TMDB` / `OMDB`, calculé dans `MainViewModel` d'après le setting `MovieApiProvider` (pas d'après `ProviderName`).

Si aucun candidat n'est trouvé, `MovieSearchService.SearchAsync` lève une
`InvalidOperationException` (`"Aucun film trouvé par le fournisseur {ProviderName}"`) ;
`MainViewModel.OnSearchAsync` l'intercepte, passe `HasSearchError = true` et affiche
le badge `✗ Introuvable` avec le message d'erreur (voir [Sélection du film candidat](#sélection-du-film-candidat)).
Une clé API absente suit le même chemin : `ApiKeyGuard`, appelé au début de `SearchMovies` par les deux
providers, lève une `InvalidOperationException` (`"Clé API TMDB manquante : à renseigner dans Paramètres"`).

`MovieSearchCandidates` (`MovieSearchService.cs`) transporte la liste complète des candidats, déjà enrichis en `MovieInformation` (titre, année, réalisateurs, acteurs, genres, note, pays, langue originale) :

```csharp
public class MovieSearchCandidates
{
    public List<MovieInformation> Candidates { get; init; } = [];
    public int BestMatchIndex { get; init; }
    public bool IsExactMatch { get; init; }
}
```

| Implémentation | Source | NuGet | Recherche liste | Détails par candidat |
|---|---|---|---|---|
| `TmdbApi` | The Movie Database | TMDbLib 4.0.0 | `client.SearchMovieAsync` (2 passes : avec puis sans année ; plus une recherche par autre langue si le titre n'est pas reconnu, voir ci-dessous) | `client.GetMovieAsync(id, MovieMethods.Credits)` (langue des titres + anglais, voir ci-dessous ; un seul appel si la langue est l'anglais) |
| `OmdbApi` | Open Movie Database (données IMDB) | MovieCollection.OpenMovieDatabase 4.0.4 | `_service.SearchMoviesAsync` (endpoint liste `s=`, 2 passes : avec puis sans année) | `_service.SearchMovieByImdbIdAsync` par `imdbID` |

Les détails complets ne sont récupérés que pour les **10 premiers candidats maximum** (`MaxCandidatesWithDetails`), **en parallèle** (`Task.WhenAll`) pour limiter la latence et le nombre d'appels API. Le meilleur match (`BestMatchIndex`) est inclus dans la liste retournée même s'il tombe hors de ce plafond. Avec OMDb, un candidat dont la fiche détaillée ne peut pas être lue est retiré de la liste.

**Langue des titres (TMDB)** : le setting `MovieTitleLanguage` fixe la langue demandée à TMDB pour le titre, les genres et les noms. `TmdbApi` la reçoit par son constructeur.

- **Titre** : faute de titre dans cette langue, TMDB renvoie le titre d'origine. S'il n'est pas en alphabet latin, `MovieTitleSelector` prend le titre anglais ; sinon le titre d'origine est gardé.
- **Choix du film** : le fichier peut porter un titre d'une autre langue que celle choisie. Si aucun résultat n'a exactement son titre et son année, `TmdbApi` refait la recherche dans les autres langues de `MovieTitleLanguages` et retient le premier film qui correspond. Cette recherche n'a lieu que si le nom du fichier contient une année et que la première passe a donné des résultats. Sans cela, `Seven (1995)` avec des titres en anglais donnait *The Magnificent Seven* ; dans une simulation sur 400 films recherchés par leur titre français, 6 à 8 étaient mal reconnus selon la langue, contre 0 à 3 avec cette recherche.
- **OMDb** : ne permet pas de choisir la langue. Ses titres sont le plus souvent en anglais (*The Intouchables*), parfois dans la langue d'origine (*Das Boot*) ; le setting n'a pas d'effet, et les genres restent traduits en français.

**Nom des réalisateurs et des acteurs (TMDB)** : faute de nom dans la langue des titres, TMDB renvoie le nom d'origine, parfois dans un autre alphabet ou dans l'ordre nom puis prénom (noms hongrois). `PersonNameSelector` compare donc les réponses dans cette langue et en anglais ; la première règle qui s'applique décide (exemples avec des titres en français) :

| Cas | Nom retenu | Exemple |
|---|---|---|
| Pas de nom anglais | Langue des titres | |
| Nom hors alphabet latin (ou avec une lettre non reconnue, comme `ő`) | Anglais | `張震` → `Chang Chen` |
| Langue originale du film identique à la langue des titres | Langue des titres | `László Szabó`, dans un film français |
| Nom identique au nom d'origine, et nom anglais ayant les mêmes mots (accents compris) dans un autre ordre | Anglais | `Enyedi Ildikó` → `Ildikó Enyedi` |
| Tous les autres cas | Langue des titres | `Andreï Tarkovski` |

Si la fiche anglaise de TMDB est elle-même dans l'ordre d'origine (ex. `Morcsányi Géza`), le nom reste inversé : la correction se fait sur le site de TMDB. Avec des titres en espagnol ou en italien, une telle fiche peut même inverser un nom correct d'un film français : `László Szabó` devient `Szabó László`.

`IsExactMatch` est déterminé par `MovieMatchFinder` (TMDB, dans toutes les langues proposées) ou `SearchInResult` (OMDb) : vrai seulement si le titre du candidat, dans l'une de ces langues, correspond exactement (insensible à la casse) au nom nettoyé du fichier **et** que son année correspond exactement à l'année extraite du nom de fichier ; sinon le premier résultat est utilisé par défaut. Le booléen est transmis jusqu'à `MovieSearchResult`, mais aucun code ne le lit aujourd'hui : seul `BestMatchIndex` détermine le film proposé.

### Pipeline de recherche (MovieSearchService)

```
Chemin de fichier
    ↓ FileNameCleaner.Cleanup()
FileNameInformation (titre, année, extension)
    ↓ IMovieApi.SearchMovies()         ← TmdbApi ou OmdbApi selon settings
MovieSearchCandidates (liste de MovieInformation + meilleur match)
    ↓ Candidates[BestMatchIndex] retenu comme candidat initial
    ↓ new MediaInfoSession(chemin)        ← UNE seule ouverture du fichier
    ↓ VideoResolutionExtractor.Extract(session) → VideoScale (largeur, hauteur)
    ↓ AudioTrackExtractor.Extract(session)      → AudioTracks (langues)
    ↓ VideoCodecExtractor.Extract(session)      → VideoCodec
    ↓ BuildFileName.Build()
Nouveau nom de fichier proposé (MovieSearchResult)
```

`MovieSearchResult` transporte la liste de candidats, l'index sélectionné et le nom proposé ; il reste mutable pour permettre à `MovieSearchService.SelectCandidate(result, index)` de changer de film **sans nouvel appel réseau ni ré-extraction média** — les métadonnées vidéo/codec/audio déjà extraites sont recopiées sur le nouveau candidat avant de reconstruire le nom via `BuildFileName.Build()`.

Le provider, les clés API, la langue des titres et le format de renommage sont relus depuis le fichier de configuration à **chaque clic sur Rechercher** (`MainViewModel.BuildSearchService`) — les changer dans les Paramètres prend effet immédiatement sans redémarrage. **Renommer** recrée lui aussi un `BuildFileName` (donc relit le format courant) : `FileRenamer.Rename` reconstruit le nom à partir du candidat sélectionné, remplace les caractères interdits sous Windows (`: ? / \ " * < > |`), réduit les espaces multiples et ajoute l'extension d'origine. Le changement de candidat réutilise en revanche le `BuildFileName` de la dernière recherche : si le format a changé entre-temps, l'aperçu garde l'ancien format jusqu'à la prochaine recherche, alors que **Renommer** applique le nouveau.

Les 3 extracteurs (`VideoResolutionExtractor`, `AudioTrackExtractor`, `VideoCodecExtractor`) sont exécutés l'un après l'autre sur un unique thread de pool (`Task.Run`) — ce ne sont pas 3 tâches lancées en parallèle. La résolution et les pistes audio s'appuient en priorité sur MediaInfo, avec repli sur TagLib si MediaInfo échoue (bibliothèque native absente, fichier non ouvert, résolution introuvable, aucune piste audio, exception). Le codec vidéo n'a **pas** de repli TagLib : en cas d'échec de MediaInfo, `{vc}` est vide. Le `Format` MediaInfo de la 1ʳᵉ piste vidéo est normalisé par `VideoCodecExtractor` (`AVC` → `H264`, `HEVC` → `H265`, `XVID`/`MPEG-4 Visual` → `Xvid`, `MPEG video` → `Mpeg`, sinon valeur brute).

**Une seule lecture du fichier pour les 3 extracteurs** : `MediaInfoSession` (`MediaInfoSession.cs`) possède l'unique instance `MediaInfo.MediaInfo` ouverte, le symlink temporaire et le handle TagLib du repli ; `MovieSearchService` la crée une fois et la passe aux 3 `Extract(...)`. C'est le `Open()` natif qui coûte le temps de lecture (plusieurs secondes sur un gros fichier), les `Get(...)` qui suivent sont négligeables — ouvrir une fois par extracteur multipliait donc le temps d'analyse par 3 (mesuré : 275 ms → 77 ms sur un MKV de 2,8 Go déjà en cache disque). La détection « bibliothèque native absente » et le format du conteneur (`GeneralFormat`) sont également lus une seule fois, à l'ouverture de la session.

Le paramètre `session` des trois `Extract(...)` est optionnel : sans session fournie, l'extracteur en crée une dédiée le temps de l'appel (pratique pour un usage isolé ou en test), au prix d'une ouverture par extracteur.

### Détection de la langue des pistes audio (AudioTrackExtractor)

`AudioTrackExtractor.Extract` traite chaque fichier en quatre phases :

| Phase | Ce qui se passe | Code |
|---|---|---|
| 1. Lecture | Les champs de chaque piste audio sont lus dans la `MediaInfoSession` partagée (repli TagLib si MediaInfo échoue) | `ExtractAudioTracksFromMediaInfo`, `GetAudioTrackFromTagLib` |
| 2. Analyse du fichier | Les pistes sont comparées entre elles : un champ recopié ou croisé d'une piste à l'autre est effacé | `DropUnreliableFields` |
| 3. Résolution | Chaque piste passe par les étapes 1 à 9 et reçoit une langue et un niveau de confiance | `ResolveTracks`, `ResolveTrackLanguage` |
| 4. Bilan | Repli global sur la langue originale si toutes les pistes ont été écartées, `"?"` placés en dernier, bilan dans le journal | `ApplyVersionOriginalFallback`, `LogSummaryAndSort` |

**1. Lecture** — pour chaque piste, MediaInfo fournit les champs suivants, lus dans un `AudioTrackMetadata` :

| Champ MediaInfo | Contenu | Exemple | Utilisé par |
|---|---|---|---|
| `Title` | Texte libre écrit par l'encodeur ou le ripper | `FR-AC3-5.1-640Kbps  GroupeDeRelease` | analyse du fichier, étapes 1 à 5, 7 et 8 |
| `Language/String` | Nom anglais de la langue, calculé par MediaInfo à partir du code de langue stocké dans le conteneur ; parfois absent, parfois plus fiable que `Title` | `Norwegian` | analyse du fichier, étapes 1 à 5, 7 et 8 |
| `Language/String3` | Code ISO 639-2 de la langue, calculé par MediaInfo à partir du même code de langue | `nor` | étape 6 |
| `Default` | Piste par défaut (`Yes` / `No`) | `Yes` | ordre des pistes MP4 |

Toutes les pistes sont lues (une ligne `Track` par piste dans le journal) avant d'être résolues. Elles sont traitées dans leur ordre d'apparition, sauf pour les conteneurs MP4/QuickTime (format MediaInfo `MPEG-4` ou `QuickTime`) où les pistes marquées `Default=Yes` passent en premier : la langue par défaut apparaît ainsi en tête de `{l}`.

*Repli TagLib* — si MediaInfo n'ouvre pas le fichier, si sa bibliothèque native est absente, s'il ne trouve aucune piste audio ou s'il lève une exception (les résolutions partielles sont alors écartées), TagLib prend le relais, pour le conteneur Matroska uniquement (TagLib n'expose pas la langue des pistes MP4). Il fournit le nom et le code de langue de la piste. Ce code brut tient lieu à la fois de `Language/String` et de code ISO (étape 6). Il n'y a pas d'analyse du fichier : chaque piste est résolue dès sa lecture.

**2. Analyse du fichier** — avec MediaInfo et dès deux pistes, `DropUnreliableFields` compare les pistes entre elles et efface les champs qui ne décrivent pas leur piste (chaque effacement est journalisé) :
- d'abord un `Title` identique (casse et espaces en bordure ignorés) sur des pistes dont les `Language/String` non vides diffèrent (`CopiedTrackTitleDetector`) : par exemple `English AC3 5.1` sur la VF comme sur la VO. Une piste sans `Language/String` garde son `Title`, qui est alors sa seule information ;
- puis un `Language/String` non fiable (`UnreliableTrackLanguageDetector`, qui compare la langue trouvée dans chaque champ avec la même recherche qu'aux étapes 1 à 3) :
  - **recopié** : la même langue figure dans le `Language/String` de pistes dont les `Title` désignent des langues de familles différentes. Par exemple `French` sur `French AC3` et sur `English AC3` ; seules les pistes où `Title` et `Language/String` se contredisent sont touchées ;
  - **croisé** : les pistes en conflit échangent leurs langues. Par exemple `FR VFi` / `English` et `ENG VO` / `French`.

  Le code ISO `Language/String3`, qui dérive du `Language/String`, est effacé avec lui : le `Title` fait alors foi.

**3. Résolution piste par piste** — `ResolveTrackLanguage` appelle d'abord **`TryResolveBestLanguageMatch`** (étapes 1 à 5), qui calcule le meilleur match de *chacun* des deux champs puis les départage : un match faible dans un champ ne masque ainsi pas un match plus précis dans l'autre.

En résumé — la première étape qui trouve une langue arrête la résolution de la piste :

| Étape | Ce qu'elle fait | Si elle aboutit | Sinon |
|---|---|---|---|
| 1. Exclusion | Repère un commentaire ou une audiodescription dans `Title` ou `Language/String` | Piste ignorée | Étape 2 |
| 2. Nettoyage | Retire les mots parasites (`AC3`, `Dolby`…) ; `und` sans langue lisible dans l'autre champ → piste ignorée | — | Étape 3, ou étape 6 si les deux champs sont vides |
| 3. Recherche dans les tables | Meilleur match de chaque champ : listes spécifiques, puis codes ISO (crédibles pour `Title`) | Étape 4 | Étape 6 |
| 4. Départage | Champs en conflit : `Title` si `Language/String` vaut l'anglais, sinon `Language/String` ; sans conflit, le match le plus spécifique | Étape 5 | — |
| 5. Québécois | `French` + acronyme ou mention québécoise (`VFQ`, `QC`, `Canadian`…) → Québécois | Langue retenue (de Certaine à Faible) | — |
| 6. Code ISO de MediaInfo | `Language/String3` (`nor`, `heb`…) | Langue retenue (Forte) | Étape 7 |
| 7. Tag `VO` | `VO` dans un champ → langue originale du film | Langue retenue (Déduite) | Étape 8 |
| 8. Code pays | Champ de 2 lettres (`DE`, `IT`…) | Langue retenue (Faible) | Étape 9 |
| 9. Dernier recours | Langue originale du film | Langue retenue (Déduite) | `"?"` (Inconnue) |

Les étapes 1 à 5 lisent `Title` et `Language/String` ; les étapes 6 à 9 sont des replis, utilisés seulement quand aucun des deux champs ne nomme une langue connue.

En détail :

1. **Exclusion** — la piste est considérée comme traitée **sans** ajout de langue si `AudioTrackExclusionRules.IsExcluded` reconnaît un commentaire ou une audiodescription dans les valeurs **brutes** de `Title` ou `Language/String` (avant le nettoyage de l'étape 2, qui retire « Audio » et rendrait `Audiodescription` méconnaissable) : sous-chaîne insensible à la casse `Commentaire` (et donc `Commentaires`), `Commentary`, `Commentaries`, `Description` (`Audio Description`, `Audio-Description`, `AudioDescription`, `Audiodescription`, `Vidéodescription`), `Descriptive`, deux fautes de frappe rencontrées (`Audiodescritption`, `Commenatire`), ou abréviation `AD` en majuscules comme mot entier (`FR AD`, `VFF AD`, `VFF-AD`) ou entre parenthèses/crochets quelle que soit la casse (`(Ad)`, `[AD]`). Un `Ad` isolé (`Ad.Astra.2019…`) n'est pas écarté.
2. **Nettoyage** — `CleanForMatching` retire de chaque champ les mots parasites de `WordAtRemoved` (`Dolby`, `Digital`, `AC3`, `DTS`, `Atmos`, `Kbps`, `Unrated`, ...) pour ne pas fausser le matching. Si les deux champs sont vides (null ou blancs) dès le départ, la piste passe directement à l'étape 6. Si un champ nettoyé vaut `Und` (langue non déterminée), il est traité comme vide quand l'autre champ nomme une langue connue ; sinon la piste est ignorée comme à l'étape 1.
3. **`FindBestMatchInList`** — pour chaque champ, recherche le code le plus long qui apparaisse **comme mot entier** (limite de mot, pas une simple sous-chaîne) dans la valeur, d'abord dans les listes "spécifiques" :
   - `LanguagesByCountry.ByEnglishCountryNames` — noms de pays en anglais (`France` → Français, `United Kingdom` → Anglais, ...)
   - `LanguagesByCountry.FreeTextLanguages` — alias textuels et abréviations libres rencontrées dans des noms de fichiers réels (`English`, `VF`, `TrueFrench`, `QC`, ...)

   Si le champ n'a aucun match dans ces listes spécifiques, la même recherche est refaite dans les listes ISO génériques :
   - `LanguagesByIso6392.Iso6392` — vrais codes ISO 639-2 (alpha-3), y compris les paires bibliographique/terminologique (`Fre`/`Fra`, `Ger`/`Deu`, ...)
   - `LanguagesByIso6392.CodesPaysNonConformes` — codes à 3 lettres qui ne sont pas de vrais codes ISO 639-2 (codes pays ISO 3166-1 alpha-3 utilisés par erreur comme codes de langue, ou codes invalides), utilisés comme heuristique

   Un code ISO générique trouvé dans `Title` n'est retenu que s'il est confirmé par `Language/String`, écrit en majuscules (`HUN`) ou seul mot du champ nettoyé (`Ita AC3 5.1`), car beaucoup de ces codes sont aussi des mots courants (« Cat », « Mon ») : voir `TitleIsoCodeCredibility`.

   Hors conflit entre les deux champs (étape 4), un match spécifique l'emporte donc toujours sur un match ISO générique, même si le code ISO trouvé dans un champ est plus long que le code spécifique trouvé dans l'autre — sans quoi un code ISO générique comme `"fre"` (3 caractères) l'emporterait à tort sur un acronyme spécifique mais court comme `"QC"` (2 caractères). Si aucun des deux champs n'a de match, la piste passe à l'étape 6.

   `IsWholeWordMatch` évite les faux positifs du type "Aze" (ISO 639-2 de l'azéri) détecté à l'intérieur d'un nom de groupe de release comme "GazetteTeam", en exigeant qu'aucune lettre ni aucun chiffre ASCII ne touche le code de part et d'autre (l'équivalent des lookarounds `(?<![A-Za-z0-9])code(?![A-Za-z0-9])`, vérifié par une simple recherche `IndexOf` sans construire de `Regex` pour chaque entrée des tables) plutôt que `\bcode\b` : un `\b` classique échoue quand le code se termine par un caractère non-alphanumérique directement suivi d'un autre caractère non-alphanumérique (ex. le code `"French (VFQ)"` suivi d'un espace dans `"French (VFQ) - Dolby Digital 5.1"` — la transition `)` → ` ` n'est pas une frontière de mot au sens regex, alors que les deux caractères sont bien non-alphanumériques).

4. **Départage des deux champs** — si `Title` et `Language/String` désignent deux langues de familles différentes (Français et Québécois forment une seule famille), `TrackLanguageConflictResolver.ResolveConflict` tranche : `Title` gagne si `Language/String` vaut l'anglais, valeur que de nombreux outils écrivent par défaut (`French AC3` / `English` → Français) ; sinon `Language/String` gagne, car le code a été choisi délibérément (`ENG AC3` / `Japanese` → Japonais). Sans conflit, **`PickBestMatch`** garde le match le plus spécifique : listes spécifiques d'abord, puis le `Code` le plus long entre les deux champs, `Title` en cas d'égalité (ex. `French (CA)` plutôt que `French`). En cas de conflit, le résultat ne dépend donc pas de la longueur des mots (`English`, `French`, `Français`).
5. **`OverrideWithQuebecoisIfAcronymPresent`** — cas particulier : si le match retenu est un des codes génériques bruts `French`/`Français`/`Francais` (comparaison insensible à la casse, mais pas aux accents — `Français` et `Francais` sont deux entrées distinctes), et qu'un acronyme québécois court (`VFQ`, `VOQ`, `VQ`, `QC`) est présent comme mot entier dans l'un ou l'autre champ, le résultat est forcé à "Québécois". Les mentions indirectes `Canadian`, `Canada`, `Québec` et `Quebec` (`E-AC-3 5.1 (Canadian)`, `Français (Québec)`) ont le même effet, sauf si le même champ porte un marqueur de version de France ou internationale (`VFF`, `VFI`, `TrueFrench`, `France`, `Parisian`, `VFB`) : `VFI (doublée au Québec sans accent)` reste Français. Ce forçage est nécessaire car l'acronyme (2-3 caractères), qui est l'information la plus spécifique, perdrait toujours face à `"French"`/`"Français"` (6-8 caractères) au tri par longueur de l'étape 4.
6. **Code ISO de MediaInfo** — si ni `Title` ni `Language/String` ne nomme une langue connue, `TryResolveFromIsoCode` cherche le code `Language/String3` par **égalité stricte**, insensible à la casse (`LanguagesByIso6392.FindByMediaInfoCode`) : d'abord dans `LanguagesByIso6392.MediaInfoCodes` (codes absents de `Iso6392` ou qui y sont détournés : `nob`, `scc`, `wol`, `yue`, `bel` → Biélorusse alors que `Bel` vaut Français dans un `Title`…), puis dans `Iso6392`. Les pseudo-codes `qaa`-`qtz`, `mul`, `mis`, `und` et `zxx` ne désignent aucune langue : la piste passe à l'étape suivante. Cette étape retrouve notamment les langues dont le nom anglais est absent des tables (`Norwegian`, `Hebrew`, `Serbian`…).
7. **Tag VO** — sinon, si `Title` puis `Language/String` contient `VO` (en majuscules), **`CheckVersionOriginal`** retombe sur la langue originale du film (`MovieInformation.OriginalLanguage`, code de langue à 2 lettres cherché dans `LanguagesByIso6391.Iso6391`, puis dans les tables de l'étape 8), à condition que le pays de production du film soit connu. Si le provider n'indique aucune langue, le pays de production sert de repli et reste lu comme un pays : `BE` désigne la Belgique, pas le biélorusse.
8. **Code pays** — sinon, si `Title` puis `Language/String` fait exactement 2 caractères, **`CheckIso3166`** cherche une égalité stricte (pas de sous-chaîne) dans :
   - `LanguagesByIso31661.Iso3166` — vrais codes pays ISO 3166-1 alpha-2 (mapping pays de production → langue principale)
   - `LanguagesByIso31661.Iso3166NonConformes` — codes ISO 639-1 réutilisés ou codes pays détournés
   - `LanguagesByIso6391.Iso6391` — codes de langue ISO 639-1, en dernier : un code pays connu garde la priorité (`AR` reste l'Argentine dans un `Title`)

9. **Dernier recours** — la même tentative sur la langue originale du film qu'à l'étape 7, cette fois sans tag `VO` ; si elle échoue (pays de production ou langue originale inconnus), la piste est ajoutée comme `"?"`, une seule fois par fichier.

Une langue déjà présente dans la liste n'est jamais ajoutée une seconde fois : quelle que soit l'étape, la piste est alors marquée doublon et considérée comme résolue — la résolution s'arrête là au lieu de poursuivre jusqu'au `"?"`. Un code inconnu des tables fait au contraire passer à l'étape suivante.

**4. Bilan** — si toutes les pistes lues ont été écartées (étapes 1 et 2), une ultime tentative sur la langue originale du film est faite pour le fichier (`ApplyVersionOriginalFallback`) ; un fichier sans aucune piste audio garde une liste vide. Les `"?"` sont placés en fin de liste (`SortAudioTracksWithUnknownAtEnd`) et le journal se termine par un bilan des langues retenues et de leur fiabilité (voir [Niveau de résolution des langues](#niveau-de-résolution-des-langues)).

`MediaInfoPathHelper.GetSafePath` est appelé par `MediaInfoSession` (une seule fois par fichier) pour contourner un bug de MediaInfo sous Linux : l'ouverture native échoue silencieusement (handle nul) dès que le chemin du fichier contient un caractère non-ASCII (accents) ; un lien symbolique temporaire au nom 100% ASCII est alors créé, puis supprimé à la libération de la session.

### Niveau de résolution des langues

Les étapes ci-dessus n'ont pas toutes la même fiabilité : un `French (France)` explicite est plus sûr qu'un code pays `DE` à deux lettres, lui-même plus sûr qu'une langue déduite d'un tag `VO`. `ResolveTrackLanguage` retourne donc, en plus d'ajouter la langue à la liste, un `LanguageResolution` (`LanguageResolution.cs`) : la langue, son **niveau de confiance** (`LanguageResolutionLevel`) et la raison de ce niveau. Ce niveau sert uniquement au diagnostic dans le journal : il ne modifie ni la langue retenue, ni l'ordre des pistes, ni le nom de fichier généré.

| Niveau | Jauge | Étape du pipeline qui a trouvé la langue |
|---|---|---|
| **Certaine** | ●●●●● | Nom explicite (`LanguagesByCountry`) **confirmé** par l'autre champ, qui désigne la même langue (par nom explicite ou par code ISO 639-2) |
| **Forte** | ●●●●○ | Nom explicite dans un seul champ, **ou** code ISO 639-2 confirmé par les deux champs, **ou** Québécois forcé par `OverrideWithQuebecoisIfAcronymPresent`, **ou** code ISO 639-2 fourni par MediaInfo (`Language/String3`, étape 6) |
| **Moyenne** | ●●●○○ | Code ISO 639-2 (ou `CodesPaysNonConformes`) dans un seul champ, **ou** piste de niveau *Forte* contestée |
| **Faible** | ●●○○○ | Code pays ISO 3166 à 2 lettres (`CheckIso3166`, étape 8), **ou** piste de niveau *Moyenne* contestée |
| **Déduite** | ●○○○○ | Rien de lisible sur la piste : langue originale du film via un tag `VO` (étape 7), le dernier recours de la piste (étape 9) ou l'ultime tentative globale |
| **Inconnue** | ○○○○○ | `"?"` ajouté |
| **Ignorée** | ○○○○○ | Commentaire / audiodescription ou `und` (étapes 1 et 2) |

Pour mesurer la confirmation, `TryResolveBestLanguageMatch` calcule le meilleur match de **chaque** champ (liste spécifique, sinon ISO générique) même quand l'autre champ a déjà un match spécifique. Le choix du gagnant, lui, ne change pas (étapes 3 à 5).

Règles complémentaires (`RateMatch`) :
- **Contestée** — si `Title` et `Language/String` désignent deux langues différentes (ex. `English` / `Italian`), le gagnant de l'étape 4 est conservé, mais le niveau **baisse d'un cran** (`LanguageResolution.Downgrade`, sans descendre sous *Déduite*) et la ligne de log porte `⚠ contestée` avec le détail `Title=X ≠ Language=Y`. Ces pistes sont donc à vérifier en priorité.
- **Famille de langue** — Français et Québécois ne se contredisent pas (`AreSameLanguageFamily`) : le Québécois précise le Français (ex. `Title="QC AC3"` + `Language="fre"`, ou un `Title` corrompu comme `French (Canada]`). La piste n'est pas contestée, mais pas non plus « confirmée » : elle reste au niveau *Forte*.
- **Doublon** — si la langue est déjà présente (2ᵉ piste française, piste `VO` d'un film dont la langue originale a déjà été trouvée, code pays déjà résolu), la résolution est marquée `IsDuplicate` (« doublon non ajouté ») et garde son niveau.

Journal produit (contexte du film, une ligne `Track` par piste lue, puis une ligne `↳` par piste résolue, qui rappelle le numéro de sa piste, puis un bilan par fichier) :

```
[META - Audio] Film : ProductionCountry=[US] | OriginalLanguage=[en] → langue de repli VO : Anglais
[META - Audio (MediaInfo)] Track 0: Name=[French (France)] | Language=[French (FR)] | ISO=[fra]   | 0h 0m 0s 0ms
[META - Audio (MediaInfo)] Track 1: Name=[QC AC3 5.1 @448kb] | Language=[fre] | ISO=[fre]   | 0h 0m 0s 3ms
[META - Audio (MediaInfo)] Track 2: Name=[English] | Language=[Italian] | ISO=[ita]   | 0h 0m 0s 5ms
[META - Audio (MediaInfo)] Track 3: Name=[Commentaires du réalisateur] | Language=[eng] | ISO=[eng]   | 0h 0m 0s 7ms
[META - Audio (MediaInfo)] Track 4: Name=[DE] | Language=[] | ISO=[]   | 0h 0m 0s 9ms
[META - Audio (MediaInfo)] Track 5: Name=[Stereo] | Language=[Norwegian] | ISO=[nor]   | 0h 0m 0s 11ms
[META - Audio (MediaInfo)]   ↳ Track 0 : Français - Certaine ●●●●● (nom explicite « France », confirmé par Title et Language)
[META - Audio (MediaInfo)]   ↳ Track 1 : Québécois - Forte ●●●●○ (nom explicite « QC » dans Title)
[META - Audio (MediaInfo)]   ↳ Track 2 : Italien - Moyenne ●●●○○ ⚠ contestée (nom explicite « Italian » dans Language ; Title=Anglais ≠ Language=Italien)
[META - Audio (MediaInfo)]   ↳ Track 3 : (piste ignorée) - Ignorée ○○○○○ (commentaire / audiodescription)
[META - Audio (MediaInfo)] Vérification code ISO 3166 : TrackName = [DE]   | 0h 0m 0s 42ms
[META - Audio (MediaInfo)]   ↳ Track 4 : Allemand - Faible ●●○○○ (code pays ISO 3166 « DE » dans Title)
[META - Audio (MediaInfo)]   ↳ Track 5 : Norvégien - Forte ●●●●○ (code ISO 639-2 « nor » fourni par MediaInfo)
[META - Audio] Bilan : Français ●●●●● · Québécois ●●●●○ · Italien ●●●○○ · Allemand ●●○○○ · Norvégien ●●●●○ → fiabilité globale : Faible (maillon le plus faible : Allemand)
```

Le préfixe de la ligne `↳` suit la source : `[META - Audio (MediaInfo)]   ↳ Track n : …`, `[META - Audio (MediaInfo)]   ↳ MP4 - Track n : …` pour les conteneurs MP4 (dont les pistes sont résolues après tri `Default=Yes`), ou `[META - Audio (TagLib)]   ↳ …` en repli, où chaque ligne `↳` suit directement sa ligne `Repli`. Avec MediaInfo, toutes les pistes sont lues avant d'être résolues ensemble (analyse du fichier, voir plus haut) : le numéro rappelé sur la ligne `↳` relie la langue trouvée à sa ligne `Track`. Le **bilan** (`LogSummary`) liste les langues retenues (hors pistes ignorées et doublons) ; la fiabilité globale est celle du maillon le plus faible (« piste non identifiée » s'il s'agit d'un `"?"`). Si MediaInfo lève une exception en cours d'extraction, les résolutions partielles sont écartées avant le repli TagLib.

### Mapping OMDb → MovieInformation

OMDb retourne des noms complets là où TMDB retourne des codes ISO. `OmdbApi` effectue les transformations suivantes :

| Champ OMDb | Transformation | Résultat |
|---|---|---|
| `Year` (string "2010") | `int.TryParse(year[..4])` | `int` |
| `Genre` ("Action, Drama") | `Split(", ")` puis traduction en français via `GenreMapInFrench` (repli : genre inchangé) | `List<string>` ("Action, Drame") |
| `Director` / `Actors` | `Split(", ")` | `List<string?>` |
| `ImdbRating` ("8.8") | Direct | `string` (lu par `{r}` ; une valeur non numérique comme `N/A` fait échouer la construction du nom) |
| `Country` ("United States, UK") | 1er pays, table `CountryMap` (~25 entrées, repli : valeur brute) | "US" |
| `Language` ("English, French") | 1re langue, table `LanguageMap` (~20 entrées, repli : valeur brute) | "EN" |

> OMDb retourne ~4 acteurs maximum (contre la liste complète sur TMDB).

### Sélection du film candidat

Après une recherche, la carte **"Film trouvé"** (2ᵉ section de la fenêtre principale) affiche le film retenu par défaut (`Candidates[BestMatchIndex]`) : titre, année, réalisateur(s), badge du provider actif (`TMDB`/`OMDB`) et badge de statut :

| Badge | Condition (`StatusBadgeText`) |
|---|---|
| `○ En attente` | résultat trouvé, pas encore renommé (`IsStatusPending`) |
| `✓ Renommé` | `IsRenamed` — le fichier vient d'être renommé |
| `✗ Introuvable` | `HasSearchError` — le provider n'a renvoyé aucun candidat, ou la recherche a levé une autre exception (clé API manquante ou invalide, réseau…) ; `SearchErrorMessage` est affiché sous le badge |

- **Choisir un autre film** : ce bouton, actif seulement si plus d'un candidat a été trouvé (le nombre de résultats s'affiche alors à sa gauche), déroule la liste des candidats (jusqu'à 5 visibles, défilement au-delà) — titre, année et réalisateur pour chacun, ce qui aide à distinguer un remake ou un homonyme du bon film.
- **Sélectionner un candidat** ne fait **jamais** d'action sur le disque : ça met seulement à jour l'aperçu du nom proposé (`ProposedFileName`), instantanément et sans appel réseau (tous les candidats ont déjà été enrichis lors de la recherche — voir `MovieSearchService.SelectCandidate`). On peut changer de candidat autant de fois que voulu avant de renommer.
- **Nouvelle recherche** : la carte est vidée dès le clic. Si la recherche échoue ou n'est pas terminée, **Renommer** ne fait rien (`Effectuez d'abord une recherche` dans le journal).
- **Renommer** écrit sur le disque le nom construit pour le candidat sélectionné au moment du clic, avec le format courant, après remplacement des caractères interdits et ajout de l'extension d'origine. Le badge passe à `✓ Renommé` et le libellé du nom passe de `Nouveau nom proposé :` à `Nom actuel sur le disque :` (`ProposedFileNameLabel`), mais la carte **reste affichée** — elle n'est plus effacée automatiquement après un renommage réussi. Le texte affiché reste le nom proposé et peut donc différer du nom réel (`Mission: Impossible (1996)` à l'écran, `Mission - Impossible (1996).mkv` sur le disque). Si le film choisi était le mauvais, on peut sélectionner un autre candidat (le badge repasse à `○ En attente`, signe que le fichier sur disque ne correspond plus au nom affiché) puis recliquer **Renommer** : le fichier est renommé une seconde fois à partir de son nom actuel sur disque (`FileNameInformation.OriginalName`/`OriginalPath` sont mis à jour après chaque rename réussi). La liste "Fichiers d'origine" affiche aussi le nouveau nom, et un nouveau clic sur **Rechercher** analyse le fichier renommé. Si le renommage échoue, par exemple parce que le fichier a été déplacé ou supprimé depuis la recherche, l'erreur est écrite dans le journal (`Erreur de renommage : Fichier introuvable : …`) et le badge indique `○ En attente`.
- **Ouvrir** commence désormais par tout effacer (fichiers, film sélectionné, candidats, badges, logs) avant de charger les nouveaux fichiers sélectionnés — sauf si le sélecteur de fichiers est annulé, auquel cas rien n'est modifié.
- Périmètre : comme pour Rechercher/Renommer, seul le **premier fichier** de la liste "Fichiers d'origine" est traité par la carte Film trouvé (pas de traitement multi-fichiers).

### MVVM (Avalonia)

`MainViewModel` expose :
- `ObservableCollection<FileEntryViewModel> FilesCollection` ← bouton Ouvrir **et** glisser-déposer, tous deux via `MainViewModel.AddFiles(IEnumerable<string>)` (méthode publique unique : `OnClear()` puis ré-remplissage) ; après un renommage réussi, `UseRenamedFile` remplace la première entrée (et `_selectedFilePaths[0]`) par le nouveau nom. `FileEntryViewModel` : `FileName`, `FullPath`, `SizeInBytes`/`SizeDisplay` (en Go, `—` si la taille est illisible), `DirectoryPath` calculé, `ShowDirectorySubtitle` (notifiant, piloté par `MainViewModel`)
- `ObservableCollection<string> LogsCollection` ← toutes les actions ; `LogsText` (concaténation, liée au `SelectableTextBlock` du journal)
- `ObservableCollection<MovieCandidateItemViewModel> Candidates` ← liste des candidats de la carte Film trouvé (titre, année, réalisateur, `IsSelected`, `DisplayText`)
- Propriétés de la carte Film trouvé : `HasSearchResult`, `HasSearchError`, `SearchErrorMessage`, `ShowMatchBadges` (= `HasSearchResult || HasSearchError`), `IsStatusPending`, `MatchedMovieDisplay`, `ProposedFileName`, `ProposedFileNameLabel`, `ProviderBadge`, `StatusBadgeText`, `IsRenamed`, `IsCandidatesPanelOpen`, `CanChooseAnotherMovie`, `CandidatesCountText`
- Glisser-déposer : `IsDragOverFiles` (bool, feedback de survol) + méthode `OnFilesDropped(DroppedFilesResult)` — voir [Glisser-déposer de fichiers](#glisser-déposer-de-fichiers)
- Repli/dépli des panneaux : `IsMovieMatchPanelExpanded`, `IsActivityLogPanelExpanded` (bool) + leurs propriétés dérivées `MovieMatchToggleIcon`/`ActivityLogToggleIcon` (glyphe `▾`/`▸`) et `MovieMatchRowHeight`/`ActivityLogRowHeight` (`GridLength`, `Star` déplié / `Auto` replié ; setters alimentés en TwoWay par le `GridSplitter`) — voir [Repli des panneaux Film trouvé / Journal d'activité](#repli-des-panneaux-film-trouvé--journal-dactivité)
- Redimensionnement des panneaux : `CanResizePanels` (bool, les deux cartes dépliées) + méthodes `ResetPanelSplit()` et `SavePanelSplit()` — voir [Redimensionnement Film trouvé / Journal d'activité](#redimensionnement-film-trouvé--journal-dactivité)
- Dossier épinglé de "Fichiers d'origine" : `CommonDirectoryDisplay`, `HasCommonDirectory`, `KeepDirectoryTemporarily` — voir [Dossier épinglé dans Fichiers d'origine](#dossier-épinglé-dans-fichiers-dorigine)

Commandes : `OpenCommand`, `SearchCommand`, `RenameCommand`, `ClearCommand`, `SettingsCommand`, `VersionCommand`, `ToggleCandidatesCommand`, `SelectCandidateCommand`, `CopyLogsCommand`, `ToggleMovieMatchPanelCommand`, `ToggleActivityLogPanelCommand`. (Le glisser-déposer n'est pas une commande : il est câblé en code-behind — voir section dédiée.)

`SettingsWindow` et `VersionWindow` sont non-modales (ouvertes via `.Show()`, réutilisées si déjà ouvertes via `.Activate()`). À la fermeture de `MainWindow`, l'événement `Closing` appelle `MainViewModel.SavePanelSplit()` (taille des panneaux, si l'option est cochée) puis `MainViewModel.CloseChildWindows()` qui ferme ces deux fenêtres si elles sont encore ouvertes.

### Langue de l'interface

L'interface, les messages d'erreur et le journal existent en français, en anglais et en espagnol. Le setting `InterfaceLanguage` choisit la langue ; `"Auto"` (défaut) suit celle du système, ramenée à sa langue de base (`fr_CA` donne le français), ou l'anglais si elle n'est pas disponible. Sous Windows, c'est la langue d'affichage ; sous Linux, celle des variables `LC_ALL`, `LC_MESSAGES` et `LANG`.

| Élément | Rôle |
|---|---|
| `CoreTexts.resx` / `UiTexts.resx` | Textes anglais, qui servent de repli. Les traductions sont à côté : `.fr.resx` et `.es.resx`. Les classes `CoreTexts` et `UiTexts` sont générées à la compilation : le code lit `CoreTexts.NoResult`, jamais un texte en dur |
| `InterfaceLanguages` | Liste des langues et méthode `Resolve` : setting, sinon langue du système, sinon anglais |
| `InterfaceLanguageService` (`IInterfaceLanguageService`) | Fixe la langue des deux classes de textes et publie ceux de `UiTexts` dans les ressources de l'application, sous la clé `Txt.<nom>` |
| Vues (`.axaml`) | Lisent leurs textes avec `{DynamicResource Txt.<nom>}`, comme les couleurs du thème : elles se mettent à jour seules |
| `MainViewModel.ApplyInterfaceLanguage()` | Appelée quand les Paramètres sont enregistrés (événement `InterfaceLanguageSaved`) : applique la langue et relit les textes calculés (badge, libellé du nom, nombre de films, taille des fichiers), puis déclenche `SettingsApplied` : `SeriesViewModel.ApplySettings()` relit alors les textes de l'écran Séries et recalcule ses noms proposés |

- Le changement s'applique à l'enregistrement, sans redémarrage. Les lignes déjà écrites dans le journal et un message d'erreur déjà affiché restent dans l'ancienne langue.
- **Les noms de fichiers n'en dépendent pas** : les langues audio (`Français, Anglais`) et les genres OMDb y restent en français. Le journal les montre donc en français, tels qu'ils seront écrits.
- Ne sont pas traduits : les préfixes du journal (`[META - Audio]`, `[BUILD]`…), les noms des champs MediaInfo (`Title`, `Language`) et le détail des erreurs venant de .NET ou du système, le plus souvent en anglais.
- La langue des titres (`MovieTitleLanguage`) est un réglage indépendant.

Pour ajouter une langue : copier `CoreTexts.resx` et `UiTexts.resx` en `CoreTexts.<code>.resx` et `UiTexts.<code>.resx`, les traduire, puis ajouter la langue à `InterfaceLanguages.All`. `LocalizationResourcesTests` signale les textes oubliés et les paramètres (`{0}`) perdus.

### Glisser-déposer de fichiers

Le panneau "Fichiers d'origine" (`Border` de la `Row 1` dans `MainWindow.axaml`) accepte le dépôt de fichiers depuis l'explorateur de l'OS (Windows Explorer, Nautilus, …) : `DragDrop.AllowDrop="True"` + handlers `DragEnter`/`DragOver`/`DragLeave`/`Drop`. La classe de style `DragOver` (liée à `IsDragOverFiles`) donne le feedback visuel de survol.

Répartition des responsabilités (SRP) :

| Élément | Rôle |
|---|---|
| `MainWindow.axaml.cs` (code-behind) | Glue UI uniquement : traduit les `DragEventArgs` Avalonia, met à jour `IsDragOverFiles`, appelle l'extracteur puis délègue à la ViewModel |
| `Services/SupportedVideoFileTypes.cs` | Source unique des extensions vidéo acceptées (`.mp4 .mkv .avi .mov .flv .wmv .webm`), partagée avec le `FilePickerFileType` du bouton Ouvrir |
| `Services/DroppedFilesExtractor.cs` (`IDroppedFilesExtractor`) | `IDataTransfer` → `DroppedFilesResult` : chemins vidéo valides + `IgnoredFolderCount` (les `IStorageFolder` sont ignorés) + `IgnoredUnsupportedFileCount` (comparaison d'extension insensible à la casse) |
| `MainViewModel.OnFilesDropped(DroppedFilesResult)` | Si au moins un fichier valide → `AddFiles(...)` (remplace la liste) ; sinon la liste en cours est **laissée intacte**. Journalise dans tous les cas les compteurs d'éléments ignorés |

`AddFiles` est le point d'entrée commun au bouton Ouvrir et au drop : il appelle `OnClear()` puis recharge, donc un drop valide se comporte exactement comme Ouvrir (état précédent vidé).

### Repli des panneaux Film trouvé / Journal d'activité

Les cartes "Film trouvé" et "Journal d'activité" ont chacune une icône chevron (`▾`/`▸`) dans leur en-tête, liée à `ToggleMovieMatchPanelCommand`/`ToggleActivityLogPanelCommand`, qui bascule `IsMovieMatchPanelExpanded`/`IsActivityLogPanelExpanded`. Ces deux bool pilotent la hauteur (`GridLength`) de la ligne correspondante : poids `Star` courant (`2*`/`1.3*` par défaut) si dépliée, `Auto` (juste l'en-tête ~42px) si repliée.

La grille racine de `MainWindow.axaml` isole "Fichiers d'origine" de cette bascule via une **grille imbriquée** :
```
Grid racine :  Auto (header) | 0.8* (Fichiers d'origine) | 3.3* (conteneur)
                                                          └─ Grid imbriquée : MovieMatchRowHeight | Auto (GridSplitter) | ActivityLogRowHeight
```
"Fichiers d'origine" et le conteneur sont les deux seules lignes `Star` de la grille racine, avec un ratio fixe (`0.8*`/`3.3*`) — la taille de "Fichiers d'origine" ne dépend donc jamais de l'état des deux autres panneaux, qui se redistribuent l'espace **à l'intérieur** du conteneur uniquement :
- **Un seul panneau replié** : l'autre redevient la seule ligne `Star` de la grille imbriquée et absorbe tout l'espace du conteneur.
- **Les deux repliés** : la grille imbriquée n'a plus que des lignes `Auto` ; une `Grid` ne redistribue de l'espace excédentaire qu'aux lignes `Star`, donc l'espace non utilisé reste simplement vide sous "Journal d'activité" (comportement natif de `Grid`, aucun code de remplissage nécessaire).

L'état du "Journal d'activité" au démarrage vient de `AppSettingsData.OpenActivityLogPanelByDefault` (voir [Configuration](#configuration)), lu une seule fois dans le constructeur de `MainViewModel` — un changement de ce réglage dans les Paramètres ne prend donc effet qu'au prochain lancement de l'application (`SettingsWindow` ne recharge pas les settings dans `MainViewModel` ; ses seuls liens avec elle sont les événements `InterfaceLanguageSaved` et `PanelSplitResetRequested`, voir les sections [Langue de l'interface](#langue-de-linterface) et suivante). Les autres réglages s'appliquent sans redémarrage : la langue de l'interface et le thème à l'enregistrement, le provider, les clés et la langue des titres à la prochaine recherche, le format des films à la prochaine recherche ou au prochain renommage, celui des séries à l'enregistrement (les noms proposés sont recalculés, sauf ceux saisis à la main ou déjà appliqués), le répertoire initial à la prochaine ouverture.

### Redimensionnement Film trouvé / Journal d'activité

Une barre (`GridSplitter`, ligne `Auto` du milieu de la grille imbriquée) sépare les cartes "Film trouvé" et "Journal d'activité" : la glisser agrandit l'une au détriment de l'autre. Elle n'est active (`IsEnabled`) et sa poignée n'est visible que si les deux cartes sont dépliées (`CanResizePanels`). "Fichiers d'origine" n'est pas concerné.

Le `GridSplitter` écrit directement les nouvelles hauteurs sur les deux `RowDefinition` (en `Star`, valeurs en pixels) ; leurs liaisons `Mode=TwoWay` les remontent aux setters `MovieMatchRowHeight`/`ActivityLogRowHeight` de `MainViewModel`, qui les confient à `PanelSplitLayout` (une valeur `Auto` ou une carte repliée est ignorée). Replier puis déplier une carte retrouve donc la taille choisie.

| Élément | Rôle |
|---|---|
| `Services/PanelSplitLayout.cs` | Classe pure : poids `Star` des deux lignes. Les poids par défaut sont des constantes (`2` et `1.3`, les valeurs d'origine) ; `Reset()` y revient exactement. `ApplyRatio(double?)` applique une proportion mémorisée, bornée entre `0.15` et `0.85` (`null` ou invalide → défaut) |
| `Services/PanelSplitStore.cs` (`IPanelSplitStore`) | `SettingsPanelSplitStore` lit/écrit `MovieMatchPanelRatio`, **uniquement** si `RememberPanelSplit` est coché ; injecté dans `MainViewModel` (paramètre optionnel du constructeur), donc remplaçable par un mock en test |
| `MainWindow.axaml.cs` | `Closing` appelle `SavePanelSplit()` : la proportion est enregistrée à la fermeture |
| `SettingsWindow` | Case **Mémoriser la taille des panneaux Film trouvé / Journal d'activité** et bouton **Rétablir la taille par défaut** (section Panneaux). Le bouton déclenche l'événement `PanelSplitResetRequested`, auquel `MainViewModel` s'abonne à l'ouverture des Paramètres : `ResetPanelSplit()` s'applique **immédiatement**, sans attendre **ENREGISTRER** |

- **Option décochée (défaut)** : la barre fonctionne pendant la session, mais chaque lancement repart de `2*`/`1.3*`. Enregistrer les Paramètres avec la case décochée efface la proportion mémorisée.
- **Option cochée** : la proportion est enregistrée à la fermeture et réappliquée au lancement suivant, ramenée si besoin entre `0.15` et `0.85`.

### Dossier épinglé dans Fichiers d'origine

Quand tous les fichiers de `FilesCollection` proviennent du même dossier, son chemin s'affiche dans l'en-tête du panneau "Fichiers d'origine", aligné à droite juste avant une case à cocher **Épingler**. Si les fichiers proviennent de dossiers différents (ou si la liste est vide et qu'aucun dossier n'est épinglé), l'en-tête n'affiche rien et chaque ligne de la liste montre son propre dossier en sous-titre (`FileEntryViewModel.ShowDirectorySubtitle`).

Recalcul réactif via `MainViewModel.RefreshCommonDirectory()`, appelée à chaque changement de `FilesCollection` (`CollectionChanged`) :
- Dossier commun trouvé → `HasCommonDirectory = true`, `CommonDirectoryDisplay` = ce dossier ; si en plus `KeepDirectoryTemporarily` (Épingler) est coché, le dossier est mémorisé dans le champ privé `_frozenDirectory`.
- Dossiers différents → `HasCommonDirectory = false`, **Épingler** est automatiquement décoché (`_frozenDirectory` vidé) : la notion de "dossier unique" n'a plus de sens.
- Liste vide → l'en-tête se base alors sur `_frozenDirectory` plutôt que sur `FilesCollection` : s'il est renseigné (Épingler coché avant d'effacer), `HasCommonDirectory`/`CommonDirectoryDisplay` continuent d'afficher ce dossier et la case reste cochée ; sinon l'en-tête disparaît.

Effets sur les actions existantes :
- **Effacer** (`OnClear`) vide désormais **toujours** `FilesCollection`/`_selectedFilePaths`, qu'importe l'état de Épingler — seul l'affichage de l'en-tête (piloté par `_frozenDirectory`) survit si Épingler était coché.
- **Ouvrir** (`OnOpenAsync`) utilise `_frozenDirectory` comme dossier de démarrage du sélecteur de fichiers (`SuggestedStartLocation`) si non vide, sinon `settings.InitialDirectory` comme avant.

Le setter de `KeepDirectoryTemporarily` (coché/décoché manuellement) met à jour `_frozenDirectory` immédiatement (dossier courant si coché, vide si décoché) et redéclenche `RefreshCommonDirectory()`, pour que l'en-tête reflète le changement sans attendre une modification de `FilesCollection`.

### Logging

```csharp
public interface ILogger
{
    void Log(string message);
    IList<string> GetLogs();
    void Clear();
}
```

Implémentations : `ObservableCollectionLogger` (Avalonia), seule utilisée, et `ConsoleLogger` (disponible, mais utilisé ni par l'application ni par les tests).

Pour les pistes audio, l'extraction commence par une ligne `[META - Audio] Film : ProductionCountry=[…] | OriginalLanguage=[…] → langue de repli VO : …` (langue que donneront les replis "VO", ou `aucune` si le pays de production est absent ou si le code est inconnu des tables `LanguagesByIso6391` et `LanguagesByIso31661` — ces pistes finiront en `?`). Viennent ensuite les lignes `[META - Audio …] Track n` de toutes les pistes, puis une ligne `↳ Track n : Langue - Niveau ●●●○○ (raison)` par piste résolue (en repli TagLib, chaque ligne `↳` suit directement sa ligne `Repli`, sans numéro de piste), et l'extraction se termine par une ligne `[META - Audio] Bilan : …` — voir [Niveau de résolution des langues](#niveau-de-résolution-des-langues).

`ObservableCollectionLogger.Log` **bloque le thread appelant** via `Dispatcher.UIThread.InvokeAsync(...).GetAwaiter().GetResult()` quand l'appel vient d'un thread d'arrière-plan (au lieu d'un simple `Post` fire-and-forget) : ça garantit que le message est réellement ajouté à `LogsCollection` avant que `Log(...)` ne retourne, donc que l'ordre affiché à l'écran correspond exactement à l'ordre d'appel dans le code — important puisque `MediaInfoSession`/les extracteurs journalisent depuis le thread de pool du `Task.Run` de `MovieSearchService.SearchAsync`, avant que la suite (ex: le `[BUILD]` de `BuildFileName.Build`) ne journalise depuis la continuation.

### Dépendances NuGet

| Package | Version | Rôle |
|---------|---------|------|
| TMDbLib | 4.0.0 | API TMDB |
| MovieCollection.OpenMovieDatabase | 4.0.4 | API OMDb/IMDB |
| TagLibSharp | 2.3.0 | Métadonnées audio/vidéo |
| MediaInfo.Wrapper.Core | 26.10.0 | Inspection des médias |
| Avalonia / Avalonia.Desktop / Avalonia.Themes.Fluent | 12.2.1 | UI cross-platform |
| Avalonia.Fonts.Inter | 12.2.1 | Police Inter embarquée, utilisée par défaut |

Côté tests : MSTest 4.5.3, Moq 4.21.0, Avalonia.Headless 12.2.1.

> La lecture de la configuration se fait via `System.Text.Json` (`SettingsManager`) ; `Microsoft.Extensions.Configuration.Json` a été retiré, `TmdbApi` et `BuildFileName` passant désormais par `SettingsManager`. Cette liste est aussi affichée dans la fenêtre **Version** (`VersionWindow.axaml.cs`) — la tenir synchronisée.

---

## Guide des actions

Le tableau et le flux de travail ci-dessous décrivent le mode Films. Pour les séries, voir [Mode Séries](#mode-séries).

```
[OUVRIR]  [RECHERCHER]  [RENOMMER]  [EFFACER]  [PARAMÈTRES]  [VERSION]
```

| Bouton | Fonction |
|--------|---------|
| **Ouvrir** | Ouvre un sélecteur de fichiers natif — démarrant dans le dossier épinglé (**Épingler**) s'il y en a un, sinon le dossier configuré dans les Paramètres — puis, si des fichiers ont été choisis, vide tout l'état (comme Effacer) et charge les vidéos dans **Fichiers d'origine** (annuler le sélecteur ne modifie rien). Alternative : **glisser-déposer** les fichiers sur le panneau "Fichiers d'origine" (même effet qu'Ouvrir ; un drop sans fichier vidéo valide ne touche pas la liste) — voir [Glisser-déposer de fichiers](#glisser-déposer-de-fichiers) |
| **Rechercher** | Nettoie le nom, interroge TMDB ou OMDb (selon `MovieApiProvider`), remplit la carte **Film trouvé** (film retenu + candidats + nom proposé) |
| **Renommer** | Renomme le fichier sur le disque d'après le candidat sélectionné dans Film trouvé et le format courant |
| **Effacer** | Vide fichiers, Film trouvé (candidats, film sélectionné, badges) et logs — si la case **Épingler** de l'en-tête "Fichiers d'origine" est cochée, le dossier reste affiché et servira de point de départ à la prochaine ouverture |
| **Paramètres** | Ouvre les paramètres (langue de l'interface, provider, clés API, langue des titres, répertoire, thème, format des films, format des séries, panneau Journal d'activité par défaut, mémorisation et réinitialisation de la taille des panneaux) |
| **Version** | Affiche la version de l'application, ses fonctionnalités et la liste des paquets NuGet utilisés |

### Flux de travail

```
OUVRIR → vide l'état précédent, charge les nouveaux fichiers
  ↓
RECHERCHER → nettoie + interroge TMDB ou OMDb → remplit "Film trouvé" (candidat par défaut + nom proposé)
  ↓
(optionnel) Choisir un autre film → met à jour l'aperçu, sans toucher au disque
  ↓
RENOMMER → renomme le fichier sur le disque d'après le candidat sélectionné
  ↓
(optionnel) Choisir un autre film puis RENOMMER à nouveau → corrige un mauvais match déjà renommé
  ↓
EFFACER → repart de zéro
```

Voir [Sélection du film candidat](#sélection-du-film-candidat) pour le détail du fonctionnement de la carte Film trouvé.

---

## Mode Séries

Le sélecteur **Films | Séries**, à droite du titre "Fichiers d'origine", change d'écran. Les boutons de l'en-tête restent les mêmes et agissent sur le mode affiché. Chaque mode garde sa liste et ses résultats quand on passe à l'autre ; seul le journal est commun. L'application redémarre dans le dernier mode utilisé.

L'écran Séries place "Fichiers d'origine" à gauche et "Épisodes trouvés" à droite, dans une seule liste : chaque fichier reste en face de son épisode, même en défilant.

1. **Ouvrir** ou **glisser-déposer** plusieurs fichiers sur la carte. Ils sont triés par série, puis par saison et par épisode ; ceux dont le nom ne porte aucun repère d'épisode sont placés à la fin. Le sélecteur démarre dans le répertoire des Paramètres : la case **Épingler** n'existe qu'en mode Films.
2. **Rechercher** : chaque série n'est cherchée qu'une fois, et ses épisodes une fois par saison, quel que soit le nombre de fichiers. Un fichier non reconnu est signalé sur sa ligne et n'arrête pas les autres.
3. **Choisir une autre série**, si celle retenue n'est pas la bonne : le choix s'applique à tous les fichiers de cette série.
4. **Renommer** : tous les fichiers qui ont un nouveau nom sont renommés. Un échec est affiché sur sa ligne et n'arrête pas les autres ; aucun fichier existant n'est écrasé.

Boutons au bout de chaque ligne :

| Bouton | Effet |
|--------|-------|
| **Exclure du renommage** (croix) | La ligne est grisée : le fichier reste sur le disque, mais Rechercher et Renommer l'ignorent, et il ne compte plus dans le total. Exclure l'un de deux fichiers qui auraient le même nom débloque l'autre |
| **Rétablir ce fichier** (flèche) | Remet dans la liste un fichier exclu. S'il l'était déjà pendant la recherche, il faut la relancer |
| **Modifier le nouveau nom** (crayon) | Après une recherche, ouvre le nom entier à la saisie, sans l'extension, même pour un épisode introuvable ou un fichier déjà renommé. `Entrée` valide, `Échap` annule |
| **Revenir au nom automatique** (flèche circulaire) | Remplace le nom saisi par celui du format |

Un nom saisi n'est écrit sur le disque qu'avec **Renommer**, qui valide d'abord les saisies ouvertes ; si l'une est vide, rien n'est renommé. Les caractères interdits sont remplacés et les doublons restent bloqués. Le nom saisi est conservé quand on change de format ou de série ; une nouvelle recherche l'efface.

Formes reconnues dans le nom du fichier, après le nom de la série :

| Forme | Exemple |
|-------|---------|
| `SxxExx` | `Ma.Serie.S01E05.1080p.mkv` |
| `1x05` | `Ma Serie - 1x05.mkv` |
| Saison et épisode en toutes lettres (français, anglais, espagnol) | `Ma Serie Saison 1 Episode 5.mkv` |
| Plusieurs épisodes dans un fichier | `Ma.Serie.S01E01E02.mkv`, `Ma.Serie.S01E01-03.mkv` |

Tokens du format des séries, distinct de celui des films :

| Token | Description | Exemple |
|-------|-------------|---------|
| `{sn}` | Nom de la série | `Ma Série` |
| `{y}` | Année de première diffusion de la série | `2019` |
| `{r}` / `{r:n.n}` | Note de la série, avec une décimale | `8.1` |
| `{sa}` | Saison, sur deux chiffres | `01` |
| `{ep}` | Épisode, sur deux chiffres (`01E02` si le fichier en contient plusieurs) | `05` |
| `{te}` | Titre de l'épisode | `Le Retour` |

Format par défaut et résultat :
```
{sn} ({y})({r:n.n}) - S{sa}E{ep} - {te}
Ma Série (2019)(8.1) - S01E05 - Le Retour
```

> **Note** : l'année et la note sont celles de la série, pas de l'épisode : une note différente par fichier, placée avant la saison, empêcherait de trier les épisodes dans l'ordre. Si l'une manque, ses parenthèses vides sont retirées. Deux fichiers qui auraient le même nouveau nom (même épisode en double, ou format sans `{ep}`) ne sont pas renommés. Les tokens de codec, de résolution et de langues audio ne sont pas disponibles pour les séries. Avec OMDb, les titres d'épisodes sont en anglais.

Côté code, le mode Séries ne passe pas par `MainViewModel` : `AppModeViewModel` choisit les commandes des boutons selon le mode, `SeriesViewModel` tient l'état de l'écran, et `SeriesSearchService` (Core) associe les fichiers aux épisodes avec un fournisseur `ISeriesApi` (`TmdbSeriesApi` ou `OmdbSeriesApi`).

---

## Tokens de format

Le format de renommage utilise des tokens entre `{ }` :

| Token | Description | Exemple |
|-------|-------------|---------|
| `{t}` | Titre du film | `Inception` |
| `{y}` | Année de sortie | `2010` |
| `{c}` | Pays de production (code ISO) | `US` |
| `{r}` | Note du provider, arrondie à 1 décimale | `8.8` |
| `{r:n.n}` | Identique à `{r}` (suffixe non interprété) | `8.8` |
| `{d}` / `{d[n]}` | Réalisateur(s), n max (1 si `[n]` absent) | `Christopher Nolan` |
| `{a[n]}` | Acteur(s), n max (1 si `[n]` absent) | `DiCaprio, Page` |
| `{g[n]}` | Genre(s), n max (1 si `[n]` absent) | `Action, Adventure` |
| `{vc}` | Codec vidéo | `H265` |
| `{w}` / `{h}` | Largeur / Hauteur en pixels | `1920` / `1080` |
| `{l[n]{s', '}}` | Pistes audio, n max (1 si `[n]` absent), séparateur propre au token facultatif | `Français, Anglais` |
| `{s', '}` | Séparateur global des listes (défaut `, `), à placer après le dernier token de liste | `, ` |

Exemple de format :
```
{t} ({y})({c})({r:n.n})({d})[{a[3]}]({g[2]})({vc})({w}x{h})({l[3]{s', '}})
```
Résultat (film fictif du testeur des Paramètres) :
```
Inception (2010)(US)(8.8)(Christopher Nolan)[DiCaprio, Gordon-Levitt, Page](Action, Adventure)(H265)(1920x1080)(Français, Anglais, Espagnol)
```

Le testeur live dans les Paramètres (bouton **▶ Tester**) affiche le résultat sur ce film fictif avant de sauvegarder, et signale un format vide, un résultat vide ou des tokens non reconnus restés dans le résultat.

> **Note** : le token `{r}` reflète la note du provider actif — note de vote TMDB ou note IMDB selon le choix dans les Paramètres. Le suffixe `:n.n` de `{r:n.n}` n'est pas encore interprété différemment de `{r}` par `BuildFileName` : la note est toujours arrondie à 1 décimale. TMDB comme OMDb la fournissent avec au moins une décimale : une note de 8 s'écrit donc `8.0`. Sans `{s'…'}` placé après lui, le séparateur du dernier token de liste qui en porte un vaut pour toutes les listes sans séparateur propre. Les tokens `{ac}`, `{vf}` et `{sl}` sont reconnus (supprimés du nom généré) mais pas encore implémentés (TODO dans le code).

---

## Tests

```bash
dotnet test MoviesRenamer.Tests
```

Tests MSTest dans :
- `FileNameCleanerTests.cs` — nettoyage et parsing des noms de fichiers
- `AudioTrackExtractorTests.cs` — extraction et détection de la langue des pistes audio (titres et langues de pistes relevés sur des fichiers réels), repli VO sur la langue originale, piste `VO`/vide déjà présente traitée en doublon plutôt qu'en `"?"`, niveaux de résolution (Certaine → Inconnue, Ignorée, contestée, doublon), langue originale ISO 639-1 et repli sur le pays, mots courants pris pour un code ISO, `und` et `?` unique
- `AudioTrackExtractorFileTests.cs` — détection de bout en bout sur de vrais MKV et MP4 générés par `MinimalMediaFile` : ordre des pistes, commentaire seul, `?` en dernier, chemin accentué, fichier absent et repli TagLib ; classe `[DoNotParallelize]`, car les options de MediaInfo sont globales à la bibliothèque native, qui plante si une session les règle pendant qu'une autre lit un fichier
- `LanguageResolutionTests.cs` — libellé et jauge de chaque niveau, format `LanguageResolution.ToString()`, abaissement d'un niveau
- `LanguagesByIso6392Tests.cs` — recherche exacte des codes ISO 639-2 fournis par MediaInfo (`bel` → Biélorusse, pseudo-codes et code vide → aucune langue)
- `AudioTrackExclusionRulesTests.cs` — variantes réelles d'audiodescription et de commentaire écartées, pistes normales conservées
- `TrackLanguageConflictResolverTests.cs` — départage `Title` / `Language/String` et famille Français / Québécois
- `CopiedTrackTitleDetectorTests.cs` — `Title` recopié sur des pistes de langues différentes ; une piste sans `Language/String` garde son `Title`
- `UnreliableTrackLanguageDetectorTests.cs` — `Language/String` recopié ou croisé entre pistes
- `BuildFileNameTests.cs` — nom d'un film : chaque token, note arrondie, nombre d'éléments et séparateurs des listes, valeurs absentes, tokens inconnus, format lu dans la configuration
- `FileRenamerTests.cs` — renommage physique, sanitation des caractères interdits Windows, erreur si le fichier n'existe plus
- `DroppedFilesExtractorTests.cs` — partitionnement des éléments glissés-déposés (fichiers vidéo valides / dossiers / extensions non supportées), casse d'extension insensible
- `MainViewModelTests.cs` — `AddFiles` (remplacement de liste, dossier commun), `OnFilesDropped` (liste laissée intacte si aucun fichier valide, logs des ignorés) et hauteur des panneaux (proportion chargée, setter `Star`, carte repliée, `ResetPanelSplit`, `SavePanelSplit`, avec un `IPanelSplitStore` mocké) ; classe `[DoNotParallelize]` car chaque test instancie un vrai `MainViewModel` dont le logger passe par `Dispatcher.UIThread`
- `MainViewModelSearchTests.cs` — une nouvelle recherche oublie le film de la précédente : **Renommer** ne touche pas au fichier si elle échoue ou n'est pas terminée, et n'annonce pas `✓ Renommé` si le fichier a disparu ; après **Renommer**, une nouvelle recherche porte sur le fichier renommé ; service de recherche simulé (Moq), classe `[DoNotParallelize]`
- `MainWindowPanelSplitterTests.cs` — sur la vraie `MainWindow` (headless), un glisser du `GridSplitter` modifie bien les hauteurs dans `MainViewModel` (garde-fou de la liaison TwoWay) ; classe `[DoNotParallelize]`
- `PanelSplitLayoutTests.cs` — poids par défaut, poids invalides ignorés, bornes de `ApplyRatio`, `Reset`
- `SettingsPanelSplitStoreTests.cs` — proportion lue/écrite seulement si l'option est cochée, autres settings conservés
- `SettingsManagerTests.cs` — ancien fichier de configuration : chaque réglage absent prend sa valeur par défaut
- `SettingsWindowTitleLanguageTests.cs` — sur la vraie `SettingsWindow` (headless), liste « Langue des titres » : ordre alphabétique, français par défaut, enregistrement et relecture, grisée avec OMDb ; classe `[DoNotParallelize]`
- `InterfaceLanguagesTests.cs` — langue du système (`fr-CA` → français, `de-DE` → anglais), choix explicite, valeur invalide
- `InterfaceLanguageSwitchTests.cs` — sur les vraies fenêtres (headless) : liste « Langue de l'interface », enregistrement, boutons, badge et nombre de films traduits sans redémarrage ; classe `[DoNotParallelize]`
- `LocalizationResourcesTests.cs` — mêmes clés et mêmes paramètres dans toutes les langues, textes des vues existants, langues audio du nom de fichier identiques quelle que soit la langue de l'interface
- `VersionWindowTests.cs` — sur la vraie `VersionWindow` (headless), logo TMDB et mention officielle affichés à l'identique en français, anglais et espagnol ; classe `[DoNotParallelize]`
- Mode Séries : `EpisodeMarkerDetectorTests.cs` et `EpisodeFileNameParserTests.cs` (lecture des noms), `EpisodeFileSorterTests.cs` (tri), `SeriesMatchFinderTests.cs` et `SeriesSearchServiceTests.cs` (choix de la série, correspondance fichier/épisode, doublons, exclusion, nom manuel, avec un `ISeriesApi` simulé), `BuildEpisodeFileNameTests.cs` (tokens), `EpisodeRenamerTests.cs` (fichiers réels dans un dossier temporaire) et `SeriesModeTests.cs` (changement de mode sur la vraie `MainWindow`), `SeriesViewModelTests.cs` (recherche, renommage, exclusion et saisie d'un nom) ; ces deux dernières classes sont `[DoNotParallelize]`
- `DefaultFontTests.cs` — la police par défaut déclarée dans `Program.cs` désigne bien la police Inter livrée avec l'application
- `MissingApiKeyTests.cs` — sans clé TMDB ou OMDb, `MainViewModel` démarre et la recherche signale la clé manquante ; classe `[DoNotParallelize]`
- `MovieTitleLanguagesTests.cs` — code de langue connu, vide ou inconnu
- `MovieMatchFinderTests.cs` — film retrouvé par son titre et son année (*Seven* 1995), casse ignorée, année ou date absente
- `MovieTitleSelectorTests.cs` — titre chinois, coréen ou russe remplacé par le titre anglais, titres latins conservés
- `PersonNameSelectorTests.cs` — choix entre nom dans la langue des titres et nom anglais, sur des noms réels renvoyés par TMDB (hongrois, chinois, russe, coréen, film français ou espagnol, nom anglais absent)
- `TmdbJsonDeserializationTests.cs` — lecture par TMDbLib (`TMDbJsonSerializer`) de deux vraies réponses TMDB enregistrées dans `TestData/Tmdb/` (recherche *Inception* 2010 et fiche du film avec crédits, en français), sans réseau ni clé API : vérifie les champs utilisés par `TmdbApi` (titre, année, note, langue originale, pays, genres, réalisateur, acteurs). Garde-fou à relancer à chaque montée de version de TMDbLib ; pour rafraîchir les réponses, rappeler les deux URL indiquées en tête de la classe

`AvaloniaTestSetup.cs` (`[AssemblyInitialize]`) démarre une fois par assemblée un environnement Avalonia *headless* avec une boucle de dispatch dédiée, sans quoi les appels bloquants `Dispatcher.UIThread.InvokeAsync(...).GetAwaiter().GetResult()` d'`ObservableCollectionLogger` (voir [Logging](#logging)) resteraient bloqués en test. Il fixe aussi `SettingsManager.PathOverride` sur l'`AppSettings.json` du répertoire de sortie des tests — celui de `MoviesRenamer.Tests` (provider `OMDB`, clé factice), qui y remplace le modèle de l'application — pour que les tests ne dépendent jamais du fichier de configuration utilisateur de la machine. Il fixe enfin le français comme langue par défaut, pour que les textes attendus ne dépendent pas de la langue de la machine. `MSTestSettings.cs` active la parallélisation au niveau méthode ; les classes qui utilisent de vraies fenêtres ou un vrai `MainViewModel` s'en excluent avec `[DoNotParallelize]`.

---

## Dépannage

**"DISPLAY not set" (Linux, SSH)**
```bash
export DISPLAY=:0
dotnet run --project MoviesRenamer.Avalonia
```

**MediaInfo introuvable (Linux)**
```bash
sudo apt install libmms0 libzen0t64
```

**Configuration ignorée / clés API non prises en compte**

L'application ne lit **que** le fichier de configuration utilisateur une fois qu'il existe (`~/.config/MoviesRenamer/AppSettings.json` sous Linux, `%USERPROFILE%\Documents\MoviesRenamer\AppSettings.json` sous Windows) — pas le modèle du dépôt. Éditer `MoviesRenamer.Avalonia/AppSettings.json` n'a aucun effet après le premier lancement.

Pour repartir de zéro : supprimer le fichier utilisateur puis relancer l'application (il est recréé depuis le modèle). Ou le recréer à la main avec la structure minimale :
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
Les champs absents prennent leur valeur par défaut (`System.Text.Json` tolérant). `DefaultMovieFileFormat` est à renseigner : sa valeur par défaut est vide, et **Renommer** réduirait alors le nom du fichier à son extension (`.mkv`).

**Avalonia non trouvé**
```bash
dotnet restore MoviesRenamer.Avalonia
dotnet clean MoviesRenamer.Avalonia
dotnet build MoviesRenamer.Avalonia
```

---

## Historique du projet

| Étape | Description |
|-------|-------------|
| Origine | Application WinForms monolithique (logique + UI couplées) |
| Restructuration | Extraction de `MoviesRenamer.Core`, création de `MoviesRenamer.Avalonia` avec MVVM complet |
| Retrait WinForms | `MoviesRenamer.WinForms` supprimé — Avalonia devient l'UI unique, publiée pour Windows et Linux |
| Intégration OMDb | Ajout de `OmdbApi.cs` (MovieCollection.OpenMovieDatabase), interface `IMovieApi` (ex-`ITmdbApi`), setting `MovieApiProvider`, clé OMDb dans les Paramètres. Provider rechargé à chaque recherche |
| Unification net10.0 | `MoviesRenamer.Core` passe de `net8.0;net10.0` à `net10.0` uniquement — tous les consommateurs ciblent net10.0, aucun besoin de double compilation |
| Refacto extraction média | `ExtractMetaData.cs` éclaté en 3 classes dédiées (`AudioTrackExtractor`, `VideoCodecExtractor`, `VideoResolutionExtractor`) + interfaces associées ; ajout de `MediaInfoPathHelper` (contournement des chemins non-ASCII sous Linux) |
| Nettoyage des tables de langue | Correction de codes ISO 639-2/639-1/3166-1 erronés dans `AudioTrackExtractor`, ajout de langues manquantes, puis isolement des tables dans `LanguagesByCountry.cs`, `LanguagesByIso6392.cs` et `LanguagesByIso31661.cs` |
| Fix faux-positif "Azéri" | `FindLanguage` matchait les codes par simple sous-chaîne (`Contains`) : un nom de groupe de release contenait "aze", détecté à tort comme le code ISO 639-2 de l'azéri et gagnant le départage par longueur face aux vrais codes ("FR", "ENG"). Remplacement par un matching à limite de mot (`IsWholeWordMatch`, regex `\bcode\b`) |
| Sélection du film candidat | `IMovieApi.SearchMovie` → `SearchMovies` (retourne tous les candidats enrichis au lieu d'un seul film choisi automatiquement) ; `OmdbApi` étendu pour utiliser l'endpoint de recherche liste OMDb (`s=`) comme TMDB ; ajout de `MovieSearchService.SelectCandidate` (changement de film en mémoire, sans appel réseau) ; `FileRenamer.Rename` retourne désormais le nouveau chemin ; section "RENAMED FILES" remplacée par la carte interactive "Film trouvé" dans `MainWindow.axaml`/`MainViewModel` |
| Lecture unique des métadonnées | Chaque extracteur ouvrait et parsait le fichier de son côté (3 `Open()` natifs, 3 symlinks temporaires, 2 handles TagLib jamais libérés) : le temps de lecture était payé 3 fois. Ajout de `MediaInfoSession` (ouverture unique partagée, `IDisposable`), paramètre `session` optionnel sur les 3 `Extract(...)` — résultats inchangés, temps divisé par ~3 |
| Ordre des logs garanti | `ObservableCollectionLogger.Log` utilisait `Dispatcher.UIThread.Post` (fire-and-forget) pour les messages émis depuis un thread d'arrière-plan : rien ne garantissait que les `[META - ...]` (journalisés depuis le `Task.Run` de `MediaInfoSession`) soient ajoutés à la collection avant le `[BUILD]` journalisé juste après, d'où une inversion visible dans le panneau JOURNAL D'ACTIVITÉ. Remplacé par un dispatch bloquant (`InvokeAsync(...).GetAwaiter().GetResult()`) : l'ordre affiché suit désormais strictement l'ordre d'appel dans le code |
| Mise à jour des dépendances | TMDbLib 2.3.0 → 3.0.0 et MediaInfo.Wrapper.Core 21.9.3 → 26.1.0 (montées majeures — `TmdbApi.cs` adapté aux nouvelles annotations nullable de TMDbLib 3.0.0) ; Avalonia/Avalonia.Desktop/Avalonia.Themes.Fluent 12.0.4 → 12.1.0, Microsoft.Extensions.Configuration.Json 10.0.1 → 10.0.10, MSTest 4.0.1 → 4.3.2 (mineures/patchs) |
| Fix frontière de mot avec ponctuation | `IsWholeWordMatch` utilisait `\bcode\b` : un code comme `"French (VFQ)"` suivi d'un espace (ex. `"French (VFQ) - Dolby Digital 5.1"`) n'était pas détecté, car la transition entre deux caractères non-alphanumériques consécutifs (`)` puis ` `) n'est pas une frontière de mot regex — un film québécois se voyait donc étiqueté "Français" au lieu de "Québécois". Remplacement par des lookarounds `(?<![A-Za-z0-9])code(?![A-Za-z0-9])`, insensibles à ce cas |
| Copie du journal d'activité | Le contenu de la carte JOURNAL D'ACTIVITÉ (`TextBlock` non sélectionnable) devient un `SelectableTextBlock`, avec un bouton **COPIER** ajouté dans l'en-tête de la carte (`CopyLogsCommand`/`MainViewModel.OnCopyLogsAsync`, via `TopLevel.Clipboard`). Si une sélection existe dans le journal, seul le texte sélectionné est copié (`SelectableTextBlock.Copy()`) ; sinon tout le journal (`LogsText`) est copié. Le bouton est marqué `Focusable="False"` car `SelectableTextBlock` efface sa sélection dans `OnLostFocus` — un bouton focusable aurait vidé la sélection avant l'exécution de la commande |
| Panneaux Film trouvé / Journal d'activité repliables | Icône chevron dans l'en-tête de chaque carte (`ToggleMovieMatchPanelCommand`/`ToggleActivityLogPanelCommand`) qui bascule la hauteur de sa ligne entre son poids `Star` d'origine et `Auto`. "Fichiers d'origine" isolé de cette bascule via une grille imbriquée dans `MainWindow.axaml` (ratio `0.8*`/`3.3*` fixe entre Fichiers d'origine et le conteneur Film trouvé + Journal d'activité) : sa taille ne varie donc jamais, et si les deux cartes sont repliées, l'espace libre reste simplement vide sous Journal d'activité plutôt que d'être absorbé par Fichiers d'origine — voir [Repli des panneaux Film trouvé / Journal d'activité](#repli-des-panneaux-film-trouvé--journal-dactivité) |
| Dossier épinglé dans Fichiers d'origine | Affichage du dossier commun aux fichiers de `FilesCollection` dans l'en-tête du panneau (aligné à droite), avec une case **Épingler** (`KeepDirectoryTemporarily`) qui le mémorise dans `_frozenDirectory` : ce dossier sert de point de départ à la prochaine ouverture et reste affiché même après Effacer (qui vide désormais toujours la liste de fichiers, sans condition). `FileEntryViewModel` devient notifiant (`INotifyPropertyChanged`) pour piloter `ShowDirectorySubtitle` par ligne quand les fichiers proviennent de dossiers différents — voir [Dossier épinglé dans Fichiers d'origine](#dossier-épinglé-dans-fichiers-dorigine) |
| Réglage "Journal d'activité ouvert par défaut" | Nouveau champ `AppSettingsData.OpenActivityLogPanelByDefault` (défaut `true`, rétrocompatible sans migration) + case à cocher dans une section "Interface" (aujourd'hui "Panneaux") de `SettingsWindow`. Détermine l'état (ouvert/replié) de la carte Journal d'activité au prochain démarrage — pas d'application à chaud sur une fenêtre déjà ouverte |
| Taille des fichiers + statut "Introuvable" | Colonne taille (`SizeInBytes`/`SizeDisplay` en Go) dans "Fichiers d'origine" ; quand le provider ne renvoie aucun candidat, `MovieSearchService.SearchAsync` lève une `InvalidOperationException` interceptée par `MainViewModel.OnSearchAsync` → `HasSearchError`/`SearchErrorMessage`, badge `✗ Introuvable` et message affiché sous le badge (classe `StatusError` dans `MainWindow.axaml`). Ajout de `IMovieApi.ProviderName` pour nommer le provider dans le message |
| Détection du Québécois élargie | Nouveaux alias texte libre dans `LanguagesByCountry` : `French (QC)` / `French QC`, puis `Français VFQ` — pour reconnaître le québécois à partir de champs `Title` de pistes audio réels |
| Fix suffixe ramené en début de chaîne | `FileNameCleaner` : le retrait d'un suffixe connu pouvait laisser le titre commençant par un séparateur résiduel — corrigé (2 lignes) |
| Glisser-déposer de fichiers | Dépôt de fichiers depuis l'explorateur de l'OS sur le panneau "Fichiers d'origine" (`DragDrop.AllowDrop` + handlers en code-behind). Nouveau `Services/SupportedVideoFileTypes` (source unique des extensions, partagée avec le `FilePicker` du bouton Ouvrir) et `Services/DroppedFilesExtractor` (`IDroppedFilesExtractor` : `IDataTransfer` → chemins valides + compteurs dossiers/extensions ignorés). `MainViewModel.AddFiles` extrait comme point d'entrée commun Ouvrir + drop ; `OnFilesDropped` laisse la liste intacte si aucun fichier vidéo valide. Feedback de survol via `IsDragOverFiles`. Tests : `DroppedFilesExtractorTests`, `MainViewModelTests`, `AvaloniaTestSetup` (Avalonia headless partagé) — voir [Glisser-déposer de fichiers](#glisser-déposer-de-fichiers) |
| Mise à jour des dépendances (2026-09-07) | Avalonia / Avalonia.Desktop / Avalonia.Themes.Fluent / Avalonia.Headless 12.1.0 → 12.1.2, Microsoft.Extensions.Configuration.Json 10.0.10 → 10.0.11, MovieCollection.OpenMovieDatabase 4.0.3 → 4.0.4, MSTest 4.3.2 → 4.4.0 (patchs/mineures, aucun changement d'API) ; MediaInfo.Wrapper.Core, TagLibSharp, TMDbLib et Moq déjà à jour |
| Fichier de configuration utilisateur (2026-09-08) | Les clés API n'étaient lues que depuis `AppSettings.json` copié à côté de l'exe (via `SettingsManager.DefaultPath` = `AppContext.BaseDirectory`, et `ConfigurationBuilder` dans `TmdbApi`/`BuildFileName`) — d'où des clés réelles versionnées dans le dépôt. `ConfigProvider` (chemin `~/.config/MoviesRenamer/…` / `Documents\MoviesRenamer\…`) existait mais n'était jamais appelé. Rendu concret et branché sur `SettingsManager` : `EnsureUserConfig()` (appelé au démarrage) sème le fichier utilisateur depuis le modèle au 1ᵉʳ lancement ; `DefaultPath` résout modèle ↔ fichier utilisateur ; `PathOverride` isole les tests. `TmdbApi` et `BuildFileName` passent par `SettingsManager` → `Microsoft.Extensions.Configuration.Json` retiré de `MoviesRenamer.Core`. Modèle versionné vidé de ses clés ; liste NuGet de `VersionWindow` resynchronisée — voir [Configuration](#configuration) |
| Détection du Québécois : Comparaison des deux champs (2026-09-14) | `ResolveTrackLanguage` s'arrêtait dès que `Title` matchait quoi que ce soit, sans jamais regarder `Language/String` — un `Title` corrompu (`"French (Canada]"`, crochet fautif au lieu d'une parenthèse) ne matchait alors plus que le code générique `"French"`, alors que `Language/String` contenait le code propre et plus spécifique `"French (CA)"` (Québécois). Remplacé par `TryResolveBestLanguageMatch` (`AudioTrackExtractor.cs`) : calcule le meilleur match de `Title` **et** de `Language/String` (via `FindBestMatchInList`, en priorisant les listes spécifiques `LanguagesByCountry` sur les listes ISO génériques), puis retient le `Code` le plus long entre les deux champs (`PickBestMatch`) |
| Détection du Québécois : French générique n'évince plus un acronyme court (2026-09-14) | Corollaire du point précédent : un acronyme québécois court (`VFQ`, `VOQ`, `VQ`, `QC`, 2-3 caractères) perdait le départage par longueur face à `"French"`/`"Français"`/`"Francais"` (6-8 caractères) trouvé dans l'autre champ, alors qu'il est plus spécifique. Ajout de `OverrideWithQuebecoisIfAcronymPresent` (`AudioTrackExtractor.cs`), appelée après `PickBestMatch` : si le match retenu est l'un de ces codes génériques (comparaison insensible à la casse) et qu'un acronyme québécois est présent comme mot entier dans `Title` ou `Language/String`, le résultat est forcé à "Québécois" |
| Niveau de résolution des langues audio (2026-10-09) | Le journal indiquait la langue trouvée pour chaque piste sans dire **comment** elle avait été trouvée. Ajout de `LanguageResolution` / `LanguageResolutionLevel` (`LanguageResolution.cs`) : `ResolveTrackLanguage` et `TryResolveBestLanguageMatch` retournent désormais la langue, un niveau de confiance (Certaine, Forte, Moyenne, Faible, Déduite, Inconnue, Ignorée) calqué sur l'étape du pipeline qui a conclu, et la raison. Détection des pistes **contestées** (`Title` et `Language/String` en désaccord → un cran de moins, `⚠ contestée`), Français/Québécois traités comme une même famille. Une ligne `↳ Langue - Niveau ●●●○○ (raison)` suit chaque piste dans le journal, et un `Bilan` par fichier donne la fiabilité globale (maillon le plus faible). Langues retenues, ordre et nom de fichier inchangés — voir [Niveau de résolution des langues](#niveau-de-résolution-des-langues) |
| Ajout de langues manquantes : bulgare, lituanien, géorgien, mongol (2026-10-09) | MediaInfo renvoie dans `Language/String` le nom anglais de la langue, absent de toutes les tables pour trois films — et le repli VO échouait aussi (codes `bg`, `lt`, `ka` absents de `LanguagesByIso31661`). La piste devenait `"?"`, d'où des noms de fichier en `(Français, )` (`Bulgarian`, `Lithuanian`) ou `()` (`Georgian`, piste unique). Ajout des alias texte libre `Bulgarian` → Bulgare, `Lithuanian` → Lituanien et `Georgian` → Géorgien (ainsi que `Mongolian` → Mongol, même famille de noms anglais renvoyés par MediaInfo) dans `LanguagesByCountry.FreeTextLanguages`, et des codes de repli VO dans `LanguagesByIso31661` : pays `BG`, `LT`, `GE` dans `Iso3166`, code ISO 639-1 `KA` (géorgien, sans pays associé) dans `Iso3166NonConformes` |
| Fix piste VO en doublon affichée « ? » (2026-10-09) | Une piste sans info exploitable (`Title="VO"` et `Language` vide, ou les deux champs vides) dans un film dont la langue originale était déjà trouvée sur une autre piste finissait en `"?"` (ex. pistes `English`/`eng`, `VO`/vide, `VFF`/`fre` → `[Anglais, ?, Français]`) : `CheckIso3166` renvoyait `false` aussi bien pour « code inconnu » que pour « langue déjà présente », et le pipeline continuait jusqu'au `"?"`. Même défaut pour un code pays à 2 lettres déjà résolu. `CheckIso3166` et `CheckVersionOriginal` retournent désormais la langue trouvée (`null` si inconnue) avec un indicateur `isDuplicate` : un doublon termine la résolution de la piste sans rien ajouter (`Anglais - Déduite ●○○○○ (…, doublon non ajouté)`) |
| Documentation bilingue (2026-10-17) | `README.md` (présentation courte) et `DOCUMENTATION.md` (doc complète) se recoupaient, et toute la doc n'existait qu'en français alors que `README.md` est la page affichée par défaut sur GitHub et Gitea. Fusion des deux en un seul README décliné en `README.fr.md` (français) et `README.md` (anglais), de structure identique section par section ; `DOCUMENTATION.md` supprimé et ses références mises à jour (`AGENTS.md`, `publish-windows.sh`, champ `Note` du modèle `AppSettings.json`) |
| Publication autonome Windows / Linux (2026-10-17) | La version Linux publiée dépendait des paquets MediaInfo du système (`apt install libmediainfo…`) : `MediaInfo.Core.Native` ne fournit sa bibliothèque que dans des dossiers propres à une distribution (`ubuntu-x64`…), jamais dans le RID portable `linux-x64`, donc rien n'était embarqué. Nouveau `publish-linux.sh` : copie `libmediainfo.so` + `libzen.so.0` (dossier `ubuntu-x64`) à côté de l'exécutable et règle leur recherche avec `patchelf --set-rpath '$ORIGIN'` — vérifié : la v26.01 embarquée est chargée à la place de la v24.01 du système. `publish-windows.sh` et `publish-linux.sh` lancent d'abord les tests, puis produisent une archive (`.zip` / `.tar.gz`, avec le modèle `AppSettings.json`, absent jusque-là de la sortie Windows) et son empreinte `.sha256`, sans `.pdb`. Nouvelle section [Installation (utilisateur)](#installation-utilisateur) |
| Mise à jour des dépendances (2026-10-24) | Avalonia / Avalonia.Desktop / Avalonia.Themes.Fluent / Avalonia.Headless 12.1.2 → 12.1.4, MediaInfo.Wrapper.Core 26.1.0 → 26.10.0, MSTest 4.4.0 → 4.5.1, Moq 4.20.72 → 4.21.0 (patchs/mineures, aucun changement d'API) ; TMDbLib, TagLibSharp et MovieCollection.OpenMovieDatabase déjà à jour. `MediaInfo.Core.Native` 26.10 remplace ses dossiers par distribution (`ubuntu-x64`…) par le RID portable `linux-x64`, et `libmediainfo.so` dépend désormais de `libmms.so.0` : `publish-linux.sh` échouait (dossier `ubuntu-x64` introuvable), et sa bibliothèque, embarquée d'office dans le bundle et extraite dans `~/.cache`, aurait cherché `libzen` et `libmms` dans le système. Ajout de la cible `KeepMediaInfoOutsideSingleFileBundle` dans `MoviesRenamer.Avalonia.csproj` ; `publish-linux.sh` livre `libmms.so.0` dans l'archive — vérifié : les trois bibliothèques sont chargées depuis le dossier de l'application. En développement, la v26.10 du paquet est utilisée à la place de celle du système : `libmediainfo0v5` et `libmediainfo-dev` ne sont plus nécessaires, seuls `libmms0` et `libzen0t64` restent requis — voir [Publier une version autonome (Windows / Linux)](#publier-une-version-autonome-windows--linux) |
| Montée TMDbLib 4.0.0 et test de lecture JSON (2026-10-31) | TMDbLib 3.0.0 → 4.0.0 : version majeure qui remplace Newtonsoft.Json par System.Text.Json pour lire les réponses TMDB. Les classes et méthodes utilisées par `TmdbApi` sont inchangées (le code compile tel quel), mais un changement de lecteur JSON peut laisser un champ vide sans aucune erreur de compilation. Ajout de `TmdbJsonDeserializationTests` : deux vraies réponses TMDB enregistrées (`TestData/Tmdb/`, *Inception*), relues par `TMDbJsonSerializer` sans réseau ni clé API — tests verts en 3.0.0 puis en 4.0.0. Newtonsoft.Json reste une dépendance de MovieCollection.OpenMovieDatabase |
| Langues audio : lecture du code ISO de MediaInfo (2026-11-08) | MediaInfo renvoie le nom anglais (`Norwegian`, `Hebrew`, `Serbian`, `Ukrainian`, `Wolof`…) absent des tables, et la piste retombait sur la langue originale du film, souvent déjà présente (un film perdait l'hébreu, un autre le norvégien, et une piste serbe finissait en `?`). `AudioTrackExtractor` lit désormais aussi `Language/String3` (code ISO 639-2 calculé par MediaInfo) dans un `AudioTrackMetadata`, et une nouvelle étape `TryResolveFromIsoCode` le cherche par égalité stricte (`LanguagesByIso6392.FindByMediaInfoCode`, nouvelle liste `MediaInfoCodes` : `nob`, `scc`, `wol`, `yue`, `bel` → Biélorusse…) avant tout repli VO, au niveau Forte. Les deux chemins MediaInfo passent par une seule méthode `ResolveTracks`, testable sans fichier vidéo. Comme les pistes sont lues avant d'être résolues, chaque ligne `↳` du journal rappelle le numéro de sa piste (`↳ Track 2 : …`) |
| Langues audio : exclusion de l'audiodescription et des commentaires (2026-11-08) | Des pistes d'audiodescription et de commentaires étaient comptées comme des pistes de langue : `CleanForMatching` retirait « Audio » *avant* le test d'exclusion (`French [Audiodescription]` devenait `French [description]`), et `AD`, `Audio Description`, `Audio-Description`, `Vidéodescription` ou `Commentaire` (singulier) n'étaient pas dans la liste. Effet visible : deux films gagnaient un « Québécois » venu de leur piste AD codée `fr-CA`, un troisième un « Français ». Nouvelle classe `AudioTrackExclusionRules` (la liste `AcronymeWordExcluded` y est déplacée), appliquée aux valeurs brutes, avec l'abréviation `AD` en mot entier (en majuscules, ou entre parenthèses/crochets). L'entrée `FR AD` → Français de `FreeTextLanguages` est retirée : toute piste AD est désormais écartée. |
| Langues audio : nouvelle règle de conflit Title / Language (2026-11-08) | Quand `Title` et `Language/String` désignaient deux langues différentes, le code le plus long gagnait : « English » (7 lettres) battait « French » (6) mais perdait face à « Français » (8). Des VF étaient perdues (`French AC3`/`English`, `FR VFi`/`English`, `English DTS-HD`/`French`) ainsi que des VFQ (`FR VFQ`/`English`). Nouvelle règle (`TrackLanguageConflictResolver`) : `Title` gagne si `Language/String` vaut l'anglais (valeur par défaut des outils), sinon `Language/String` gagne. Analyse du fichier avant la résolution : `CopiedTrackTitleDetector` ignore un `Title` recopié sur des pistes de langues différentes, `UnreliableTrackLanguageDetector` ignore un `Language/String` recopié (`fr` sur la VO anglaise) ou croisé. Un Québécois forcé par acronyme peut désormais être « contesté ». |
| Langues audio : mentions québécoises `Canadian` / `Québec` (2026-11-08) | Quand la VFF et la VFQ portent toutes deux le code `fr`, seul le `Title` les distingue, et certaines mentions n'étaient pas reconnues : des films avec `(Canadian)` / `(Parisian)`, `Canadian` / `European` ou `Français (Québec)` n'affichaient que « Français ». `OverrideWithQuebecoisIfAcronymPresent` reconnaît désormais les mentions `Canadian`, `Canada`, `Québec` et `Quebec`, sauf en présence d'un marqueur France ou international dans le même champ (`VFI (doublée au Québec sans accent)` reste Français) ; les acronymes explicites (`VFQ`…) l'emportent toujours. |
| Mise à jour des dépendances (2026-11-11) | Avalonia / Avalonia.Desktop / Avalonia.Themes.Fluent / Avalonia.Headless 12.1.4 → 12.1.6, MSTest 4.5.1 → 4.5.3 (patchs, aucun changement d'API) ; les paquets de `MoviesRenamer.Core` (MediaInfo, TagLibSharp, TMDbLib, MovieCollection.OpenMovieDatabase) et Moq déjà à jour |
| Redimensionnement Film trouvé / Journal d'activité (2026-11-11) | Les cartes Film trouvé et Journal d'activité avaient une taille fixe (`2*`/`1.3*`) : impossible d'agrandir le journal ou le résultat. Ajout d'un `GridSplitter` entre les deux (actif seulement si les deux cartes sont dépliées), dont les hauteurs remontent à `MainViewModel` par liaison TwoWay et sont portées par `PanelSplitLayout`. Nouvelle option des Paramètres « Mémoriser la taille des panneaux » (`RememberPanelSplit`, `false` par défaut) : la proportion (`MovieMatchPanelRatio`) est enregistrée à la fermeture via `IPanelSplitStore` ; bouton « Rétablir la taille par défaut » appliqué immédiatement. Correction au passage de `SettingsWindow.OnSaveClick`, qui recréait un `AppSettingsData` vierge : chaque Enregistrer effaçait `Note` (et aurait effacé la proportion) ; il repart désormais du fichier existant. Enfin, la colonne de gauche des Paramètres défile désormais (hauteur par défaut portée à 780 px) : elle débordait sous les boutons Annuler / Enregistrer — voir [Redimensionnement Film trouvé / Journal d'activité](#redimensionnement-film-trouvé--journal-dactivité) |
| Revue de la documentation (2026-11-20) | Relecture des deux README face au code, avec exécution des exemples publiés. Corrections : comportement réel de **Renommer** (nom écrit sur le disque, liste non mise à jour), séparateurs et `{r:n.n}`, `IsExactMatch` (lu par aucun code), bornes de `MovieMatchPanelRatio`, ordre des lignes du journal audio, niveaux des pistes contestées, dossier de l'icône du raccourci Linux (l'image fait 128 px), tests et dossier `Assets/` absents de la documentation. Aucun changement de code |
| Langues audio : langue originale, faux codes ISO, `und` et pistes inconnues (2026-11-21) | Un film japonais, coréen, suédois ou danois dont une piste n'a aucune étiquette finissait en `?`, car `OriginalLanguage` (code de langue TMDB) était cherché dans une table de codes pays ; un film arabe devenait « Espagnol » (`ar` = Argentine). Nouvelle table `LanguagesByIso6391` ; `TmdbApi` ne transmet plus le code pays à la place d'une langue absente et `AudioTrackExtractor` se replie sur le pays sans le lire comme une langue (`BE` n'est pas le biélorusse). `TitleIsoCodeCredibility` écarte un code ISO qui n'est qu'un mot courant (« Cat » en anglais), `und` n'efface plus une langue lisible, plusieurs pistes inconnues ne donnent qu'un `?`, et la branche MP4 du repli TagLib, qui ne fonctionnait pas, est retirée. 52 cas de test ajoutés, dont de vrais MKV/MP4 générés (`MinimalMediaFile`) : couverture d'`AudioTrackExtractor` de 72 % à 96 % des lignes et de 56 % à 87 % des branches. |
| Mise à jour des dépendances (2026-12-09) | Avalonia / Avalonia.Desktop / Avalonia.Themes.Fluent / Avalonia.Headless 12.1.6 → 12.2.1 (version mineure, sortie le 2026-12-01 ; compilation sans modification de code et 253 tests verts) ; tous les autres paquets déjà à jour. Chaque build affichait aussi 3 avertissements MSB6003 : la cible `CreateMediaInfoCoreNativeSymlinks` de MediaInfo.Core.Native crée des liens `libmediainfo.26.10.so → libmediainfo.so` dans `bin/` et dans un dossier `publish/` qui n'existe pas pendant un build. Ces liens ne servaient pas (ceux de `bin/` pointaient dans le vide, la bibliothèque étant chargée depuis `runtimes/linux-x64/native`, et `publish-linux.sh` ne livre que `libmediainfo.so`) : le nouveau `Directory.Build.targets` remplace cette cible par une cible vide. Build sans avertissement, archive Linux vérifiée (`libzen`/`libmms` toujours chargées depuis le dossier de l'application) |
| Ordre prénom / nom des réalisateurs et acteurs TMDB (2026-12-12) | Un film hongrois donnait « Enyedi Ildikó » et « Borbély Alexandra » : faute de nom français, TMDB renvoie la forme hongroise (nom puis prénom), et l'application ne prenait le nom anglais que pour les alphabets non latins. La règle quitte `TmdbApi` pour `PersonNameSelector` : le nom anglais est aussi retenu quand le nom français n'est que le nom d'origine et que l'anglais a les mêmes mots dans un autre ordre, sauf pour un film en français. Simulation sur TMDB : 806 noms modifiés sur 2 030 dans 100 films hongrois, 43 sur environ 80 000 dans 2 200 films de 21 autres langues (surtout des noms hongrois et chinois). 16 cas de test ajoutés — voir [Interface IMovieApi](#interface-imovieapi) |
| Langue des titres de films (2026-12-12) | Les titres, genres et noms TMDB étaient toujours demandés en français. Nouveau setting `MovieTitleLanguage` et liste « Langue des titres » dans les Paramètres (français par défaut, anglais, espagnol, italien, allemand ; TMDB uniquement). `PersonNameSelector` applique ses règles à la langue choisie : avec l'anglais, le nom anglais prime. Un fichier portant un titre d'une autre langue reste reconnu (`MovieMatchFinder`), et un titre chinois, coréen ou russe sans traduction est remplacé par le titre anglais (`MovieTitleSelector`) : ces deux points s'appliquent aussi en français (*The Godfather* 1972 est maintenant une correspondance exacte) |
| Fix plantage au démarrage sans clé OMDb (2026-12-12) | Avec OMDb choisi sans clé, l'application ne démarrait plus (`'ApiKey' cannot be null or empty`) et il fallait corriger le fichier de configuration à la main : `OmdbApi` créait son client dans son constructeur, appelé au lancement par `MainViewModel`. Le client est maintenant créé à la première recherche, et `ApiKeyGuard` affiche sous le badge « Clé API OMDb manquante : à renseigner dans Paramètres ». Même message pour TMDB, qui affichait « Value does not fall within the expected range » |
| Fix renommage avec le film d'une recherche précédente (2026-12-12) | Après une recherche en échec (clé absente, réseau, aucun film), la carte affichait `✗ Introuvable` mais **Renommer** renommait quand même le fichier avec le résultat de la recherche précédente, masqué mais toujours en mémoire ; même risque pendant une recherche en cours. `MainViewModel` efface maintenant ce résultat dès le clic sur **Rechercher** (`ClearSearchResult`, partagé avec **Effacer**). Le service de recherche devient injectable dans son constructeur pour les tests |
| Interface multilingue (2026-12-12) | L'interface mélangeait l'anglais (boutons, titres des cartes, badges) et le français (infobulles, aide, journal). Tous les textes passent dans des fichiers `.resx` en français, anglais et espagnol ; nouveau setting `InterfaceLanguage` et liste « Langue de l'interface » dans les Paramètres, qui suit par défaut la langue du système et s'applique sans redémarrage. Le menu contextuel Couper / Copier / Coller d'Avalonia est traduit aussi. Les noms de fichiers générés ne changent pas. Au passage, les préfixes `[META - Ouverture]` et `[META - Résolution]` deviennent `[META - Open]` et `[META - Resolution]`, le titre de la fenêtre perd le mot « Version », et la largeur minimale passe de 900 à 1020 px : le bouton **Version** était coupé en dessous — voir [Langue de l'interface](#langue-de-linterface) |
| Revue de la documentation (2026-12-12) | Relecture des deux README face au code et l'une face à l'autre, avec exécution des exemples publiés (journal, messages, format). Corrections : ajout d'une langue de titres (trois endroits à compléter, pas un seul), moment où s'applique la langue des titres, classes de tests exclues de la parallélisation, libellés restés dans l'autre langue, y compris dans cet historique. Aucun changement de code |
| Fix « Renommé » affiché pour un fichier disparu (2026-12-12) | Si le fichier était déplacé ou supprimé entre la recherche et le clic sur **Renommer**, l'application affichait `✓ Renommé` et « Fichier renommé avec succès » alors que rien n'avait été renommé : `FileRenamer.Rename` renvoyait `null` et `MainViewModel` n'en tenait pas compte. Il lève maintenant une exception, écrite dans le journal, et le badge indique `○ En attente`, même après un premier renommage réussi |
| Fix fenêtre de ligne de commande sous Windows (2026-12-13) | Sous Windows, une fenêtre de ligne de commande vide s'ouvrait avec l'application et restait affichée jusqu'à sa fermeture : le projet était compilé comme un programme console (`OutputType` à `Exe`). Il passe à `WinExe`. Aucun message n'est perdu, le journal s'affiche dans l'application ; rien ne change sous Linux |
| Licence GPL-3.0 et mention TMDB (2026-12-13) | Le projet n'avait pas de licence : personne n'avait le droit de le réutiliser. Il passe sous GPL-3.0 (`LICENSE`). Il manquait aussi la mention imposée par les conditions de l'API TMDB : la fenêtre Version affiche désormais le logo TMDB et la phrase officielle, en anglais dans toutes les langues. Voir [Licence](#licence) |
| Films et auteurs anonymes (2026-12-13) | Les tests, les commentaires du code et cet historique citaient des films et des noms de groupes tirés de vrais fichiers. Ils sont remplacés par une description du cas ou par des noms inventés, sans changer ce que les tests vérifient. Restent seulement des exemples publics liés à TMDB (*Inception*, *Seven*…) |
| Fix plantage au démarrage sans police système (2026-12-13) | Sur un poste Windows 11, l'application s'arrêtait au lancement (`Default font family name can't be null or empty`) : Avalonia n'y trouvait ni police par défaut ni police installée. La police Inter est maintenant embarquée (`Avalonia.Fonts.Inter`) et déclarée par défaut dans `Program.cs`, car `WithInterFont()` seul n'évite pas l'erreur. L'interface a donc la même police sous Windows et Linux. Si le système ne fournit aucune police, quelques symboles absents d'Inter (chevrons ▼) s'affichent comme un caractère inconnu. Inter étant un peu plus large, l'aide de la fenêtre Paramètres reçoit une marge à droite pour ne pas passer sous la barre de défilement |
| Fix nouvelle recherche après renommage (2026-12-21) | Après **Rechercher** puis **Renommer**, un nouveau clic sur **Rechercher** proposait un nom sans codec, sans résolution et sans langue audio : la liste "Fichiers d'origine" et la recherche gardaient l'ancien nom de fichier, qui n'existait plus dans le répertoire. On retrouvait le même film, mais MediaInfo ne trouvait pas le fichier. `MainViewModel` reprend maintenant le nouveau nom après chaque renommage réussi : la liste l'affiche et la recherche suivante analyse le fichier renommé |
| Mode Séries (2026-12-23) | L'application ne savait renommer que des films, un fichier à la fois. Nouveau sélecteur **Films \| Séries** à droite du titre "Fichiers d'origine" et écran Séries à deux colonnes (un fichier, un épisode), avec renommage de toute la liste et format propre (`DefaultSeriesFileFormat`). Le code des séries est séparé de celui des films (`ISeriesApi`, `SeriesSearchService`, `SeriesViewModel`…) ; côté films, seul le remplacement des caractères interdits sort de `FileRenamer` vers `FileNameSanitizer`, sans changer les noms produits. Voir [Mode Séries](#mode-séries) |
| Mode Séries : exclure un fichier, modifier un nom (2026-12-23) | Un nom proposé qui ne convenait pas ne pouvait être ni corrigé ni écarté : **Renommer** traitait toute la liste. Chaque ligne a maintenant ses boutons pour exclure le fichier (ligne grisée, rétablissable) et pour saisir son nom (`EpisodeMatch.IsExcluded`, `TryUseManualName`). Chaque ligne est reliée à son résultat et non plus à sa position dans la liste, pour qu'une exclusion ne décale pas les noms. Voir [Mode Séries](#mode-séries) |
| Revue de la documentation (2026-12-26) | Relecture des deux README face au code, avec exécution des exemples publiés. Corrections : ordre de tri des épisodes, recherche des séries, dossier de départ d'**Ouvrir** en mode Séries, moment où s'applique le format des séries, lecteurs de `SettingsManager.DefaultPath`, écriture d'une note ronde par `{r}` (`8.0`, et non `8`). Aucun changement de code |
| Révision des tests unitaires (2026-12-26) | Certains tests enchaînaient plusieurs actions, d'autres vérifiaient deux fois la même règle, et quelques-uns ne prouvaient pas ce que leur nom annonçait (suffixes techniques, tri par épisode). Un test vérifie maintenant une action et un comportement : 275 méthodes et 498 cas, contre 213 et 416. Contrôle fait en cassant volontairement 184 règles du code dans une copie : la nouvelle suite en détecte 178, l'ancienne 172, sans en perdre aucune. Fix : la suite plantait parfois, car plusieurs tests ouvraient des fichiers avec MediaInfo en parallèle ; ils passent maintenant l'un après l'autre. Aucun changement dans l'application |
| Tests de `BuildFileName` (2026-12-27) | La classe qui construit le nom final des films n'avait qu'un test indirect. Nouvelle classe `BuildFileNameTests` (15 méthodes, 42 cas) : tokens, note, listes et séparateurs, valeurs absentes, format de la configuration. Aucun changement dans l'application |
| Captures d'écran (2026-12-27) | Les README décrivaient l'application sans la montrer. Ajout d'une capture de l'écran Films et d'une de l'écran Séries, en français dans `README.fr.md` et en anglais dans `README.md`, avec un film et une série inventés (dossier `screenshots/`). Aucun changement dans l'application |

---

## Licence

MoviesRenamer est distribué sous licence [GNU GPL version 3](LICENSE) : chacun peut l'utiliser, le modifier et le redistribuer, à condition que les versions modifiées distribuées restent sous la même licence, avec leur code source. Les bibliothèques utilisées gardent leur propre licence (voir [Dépendances NuGet](#dépendances-nuget)).

**Données de films** : fournies par TMDB et OMDb, selon leurs conditions d'utilisation. L'API TMDB est gratuite pour un usage non commercial. Mention demandée par TMDB, affichée aussi dans la fenêtre Version :

<img src="MoviesRenamer.Avalonia/Assets/TmdbLogo.png" alt="TMDB" height="14">

> This program uses TMDB and the TMDB APIs but is not endorsed, certified, or otherwise approved by TMDB.

Le logo TMDB appartient à TMDB et n'est pas couvert par la licence GPL du projet. Les titres de films sont cités uniquement comme exemples.
