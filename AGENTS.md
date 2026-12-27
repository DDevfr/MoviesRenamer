# AGENTS.md — MoviesRenamer

Source unique des instructions pour les agents IA (Claude Code, GitHub Copilot, …).
`CLAUDE.md` et `.github/copilot-instructions.md` ne font que pointer ici : **toute nouvelle règle s'ajoute dans ce fichier**, jamais dans ces deux-là.

Ce fichier ne contient que ce qu'un agent doit savoir pour travailler. Le détail (architecture, pipeline, MVVM, tokens de format, dépannage) se trouve dans [README.fr.md](README.fr.md) (français) et [README.md](README.md) (anglais) : le lire à la section concernée plutôt que de deviner.

## Projet

Renommeur de fichiers vidéo (Windows + Linux) : nettoyage du nom → recherche TMDB ou OMDb → extraction média (MediaInfo + TagLib) → nouveau nom construit selon un format à tokens.

| Projet | Rôle |
|---|---|
| `MoviesRenamer.Core` | Toute la logique métier (providers, nettoyage, extraction, build du nom, renommage, settings) |
| `MoviesRenamer.Avalonia` | UI unique Windows + Linux, MVVM — ne fait que câbler les commandes vers Core |
| `MoviesRenamer.Tests` | Tests MSTest + Moq, environnement Avalonia headless |

Tous les projets ciblent **net10.0** (Nullable et ImplicitUsings activés). La version de l'application est dans `Directory.Build.props`.

## Commandes

```bash
dotnet build                                  # toute la solution
dotnet test MoviesRenamer.Tests               # doit rester vert avant toute livraison
dotnet run --project MoviesRenamer.Avalonia   # lancer l'UI (Linux : DISPLAY requis)
./publish-windows.sh                          # archive win-x64 autonome (zip + .sha256), cross-compilée depuis Linux
./publish-linux.sh                            # archive linux-x64 autonome (tar.gz + .sha256, libmediainfo embarquée ; requiert patchelf et libmms0)
```

Prérequis Linux : `libmms0 libzen0t64` (`libmediainfo.so` vient du paquet NuGet `MediaInfo.Core.Native`, dossier `runtimes/linux-x64`, mais cherche ses dépendances `libzen.so.0` et `libmms.so.0` dans le système). En publication, `publish-linux.sh` les embarque : ne pas retirer la cible `KeepMediaInfoOutsideSingleFileBundle` de `MoviesRenamer.Avalonia.csproj`.

## Règles d'architecture

- **Logique métier dans Core uniquement.** Le code-behind Avalonia (`*.axaml.cs`) se limite à la glue UI ; la ViewModel délègue à Core ou à `MoviesRenamer.Avalonia/Services/`.
- Un nouveau provider de métadonnées implémente `IMovieApi` et s'ajoute à la sélection faite dans `MainViewModel.BuildSearchService()` ; pour les séries, il implémente `ISeriesApi` et s'ajoute dans `SeriesSearchServiceFactory`. Les settings sont relus à chaque recherche : ne pas les mettre en cache.
- Les trois extracteurs (`AudioTrackExtractor`, `VideoCodecExtractor`, `VideoResolutionExtractor`) partagent une seule `MediaInfoSession` : ne jamais rouvrir le fichier dans un extracteur.
- Les chemins non-ASCII sous Linux passent par `MediaInfoPathHelper` (lien symbolique temporaire).
- Les extensions vidéo supportées ne sont définies qu'à un seul endroit : `Services/SupportedVideoFileTypes.cs`.
- Journalisation via `ILogger` (`[TAG] message`, ex. `[BUILD]`, `[META - Audio]`). `ObservableCollectionLogger` est volontairement bloquant pour garantir l'ordre des logs : ne pas le remplacer par un `Post`.
- Ne pas activer `PublishTrimmed` (MediaInfo et Avalonia ne le supportent pas).
- `MoviesRenamer.WinForms` a été supprimé : ne jamais le recréer ni le référencer.

## Principes SOLID

Obligatoires pour **tout code nouveau ou réécrit**. Le code existant ne les respecte pas partout (`MainViewModel`, `AudioTrackExtractor`) : ne pas le refactorer sans demande explicite, mais ne pas aggraver l'écart quand on y touche.

- **S — Responsabilité unique** : une classe a une seule raison de changer. Pour un nouveau comportement, créer une classe dédiée plutôt que de grossir `MainViewModel` ou un extracteur existant. Exemple déjà en place : le glisser-déposer est réparti entre le code-behind (glue UI), `DroppedFilesExtractor` (filtrage) et la ViewModel (état).
- **O — Ouvert/fermé** : on étend sans modifier ce qui fonctionne. Un nouveau provider est une nouvelle implémentation de `IMovieApi` ; une nouvelle langue est une nouvelle entrée de table, pas un `if` de plus dans l'algorithme de détection.
- **L — Substitution de Liskov** : toute implémentation respecte le contrat de son interface. Pas de `NotImplementedException`, et la même sémantique pour les cas limites : par exemple, quand une recherche ne trouve aucun résultat, `TmdbApi` et `OmdbApi` doivent réagir de la même façon.
- **I — Ségrégation des interfaces** : des interfaces petites et ciblées, comme les trois `I*Extractor`. Ne pas ajouter une méthode à une interface existante si certaines implémentations n'en ont pas l'usage : créer une autre interface.
- **D — Inversion des dépendances** : chaque service de Core a son interface dans `MoviesRenamer.Core/Interfaces/` (un fichier par interface) et reçoit ses dépendances par constructeur (constructeur primaire). Ne pas instancier de service concret ni appeler un membre statique à effet de bord (`File`, `SettingsManager`, `DateTime.Now`) au cœur d'une logique qu'on veut tester : l'injecter, ce qui permet de la mocker avec Moq. Le câblage concret reste aux points d'entrée (`MainViewModel.BuildSearchService()`, `App`).

Garder la proportion : pas d'interface ni d'abstraction pour un simple modèle de données (`MovieInformation`, `AppSettingsData`) ou une fonction pure sans dépendance.

## Configuration et secrets

- Le fichier lu à l'exécution est le fichier **utilisateur** : `~/.config/MoviesRenamer/AppSettings.json` (Linux) ou `%USERPROFILE%\Documents\MoviesRenamer\AppSettings.json` (Windows).
- `MoviesRenamer.Avalonia/AppSettings.json` n'est qu'un modèle versionné : **ne jamais y mettre de clé API**, et savoir que le modifier n'a plus d'effet après le premier lancement.
- Un nouveau setting s'ajoute dans `AppSettingsData` (`AppSettingsModel.cs`) avec une valeur par défaut, pour que les anciens fichiers restent compatibles sans migration.

## Textes affichés et langues de l'interface

- **Aucun texte affiché en dur** (vue, message d'erreur, journal) : il va dans `MoviesRenamer.Core/Localization/CoreTexts.resx` ou `MoviesRenamer.Avalonia/Localization/UiTexts.resx` (anglais, langue de repli) **et** dans les `.fr.resx` et `.es.resx` voisins, avec la même clé. `LocalizationResourcesTests` échoue en cas d'oubli.
- En C# : `CoreTexts.Cle` / `UiTexts.Cle`, avec `string.Format` pour les paramètres (classes générées à la compilation, ne pas créer de `Designer.cs`). Dans une vue : `{DynamicResource Txt.Cle}`, jamais `x:Static`, qui ne suivrait pas un changement de langue.
- Un texte calculé par la ViewModel doit être relu dans `MainViewModel.ApplyInterfaceLanguage()` (écran Films) ou `SeriesViewModel.ApplySettings()` (écran Séries).
- Un texte qui cite un bouton ou une carte emploie son libellé dans la langue concernée (« Film trouvé », "Movie Match").
- Les préfixes du journal (`[META - Audio]`) et tout ce qui entre dans un **nom de fichier** (langues audio, genres OMDb) ne se traduisent pas.

## Tables de langues

`LanguagesByCountry.cs`, `LanguagesByIso6392.cs`, `LanguagesByIso6391.cs` et `LanguagesByIso31661.cs` sont ordonnées à peu près alphabétiquement (`FreeTextLanguages`, elle, est regroupée en blocs par langue) : insérer une nouvelle entrée à sa place, pas en fin de liste. Le matching se fait sur des mots entiers (lookarounds `(?<![A-Za-z0-9])…(?![A-Za-z0-9])`), pas par sous-chaîne. Toute correction de détection s'accompagne d'un test dans `AudioTrackExtractorTests.cs`, construit à partir du cas réel (titre de piste et langue tels que fournis par MediaInfo).

## Tests

- MSTest avec le motif `//Arrange`, `//Act`, `//Assert`. Pour un nouveau test, nommer la méthode `Methode_Contexte_ResultatAttendu` (ex. `Rename_TitleWithForbiddenWindowsCharacters_AreAllSanitized`).
- **Un test = une action et un comportement.** Un seul `//Act`, aucun `Assert` avant l'action, ni condition ni boucle. Plusieurs `Assert` sont permis s'ils décrivent le même résultat ; deux étapes à vérifier font deux tests.
- `[DataRow]` sert à vérifier une même règle sur plusieurs valeurs. Des lignes qui vérifient des règles différentes se séparent en plusieurs tests.
- Pas de redondance : les variantes d'une règle se testent dans la classe de tests de cette règle, et l'appelant garde un seul test de branchement. Avant de retirer un test, vérifier qu'un autre échoue quand on casse la règle.
- La parallélisation est activée au niveau méthode ; une classe qui instancie un vrai `MainViewModel`, change `SettingsManager.PathOverride` ou ouvre un fichier avec MediaInfo doit porter `[DoNotParallelize]`. Les options de MediaInfo sont globales à la bibliothèque native : deux sessions en parallèle font planter le processus.
- Les tests ne doivent jamais dépendre du fichier de config de la machine : `AvaloniaTestSetup` force `SettingsManager.PathOverride` sur `MoviesRenamer.Tests/AppSettings.json`.
- Les textes attendus sont en français : `AvaloniaTestSetup` en fait la langue par défaut. Pour tester une autre langue, fixer `CultureInfo.CurrentUICulture` dans le test.
- Les tests qui touchent le disque travaillent dans `Directory.CreateTempSubdirectory()` et nettoient dans un `finally` ou un `[TestCleanup]`. Pour un fichier de configuration temporaire, utiliser `TestSettingsFile.Run`.

## Style

- Identifiants en anglais ; commentaires, documentation et messages de commit en **français**.
- Respecter le style du fichier modifié (namespaces à portée de fichier dans le code récent, expressions de collection `[]`, `var`).
- Réponses à l'utilisateur en français.

## Documentation à tenir à jour

Une modification visible (fonctionnalité, comportement, setting, dépendance) n'est terminée que lorsque la documentation suit, dans la même modification :

### Deux langues, deux fichiers

- La documentation existe en deux langues : [README.fr.md](README.fr.md) en français et [README.md](README.md) en anglais (la page affichée par défaut sur GitHub et Gitea).
- Toute mise à jour de la documentation se fait en français **et** en anglais, dans le même changement : rédiger le texte français dans README.fr.md, puis sa traduction anglaise dans README.md. Ne jamais mettre à jour une seule langue, ni mélanger les deux langues dans un même fichier.
- Les deux fichiers ont la même structure : chaque titre `##` et `###` de l'un a son équivalent traduit dans l'autre, au même niveau et dans le même ordre. Ajouter, supprimer, renommer ou déplacer une section se fait donc des deux côtés. Les tableaux, blocs de code et listes d'une section se correspondent aussi ligne à ligne.
- Le sommaire en tête de chaque fichier suit ses titres. Vérifier que les liens internes (ancres) de chaque fichier pointent vers ses propres titres traduits : `#vue-densemble` dans README.fr.md, `#overview` dans README.md.
- Chaque fichier cite les boutons et les cartes avec leur libellé dans sa langue : « Ouvrir », « Film trouvé » dans README.fr.md, "Open", "Movie Match" dans README.md.

### Quoi mettre à jour

Une modification visible (fonctionnalité, comportement, setting, dépendance) n'est terminée que lorsque la documentation suit, dans les deux README :

- la section concernée **et** une ligne dans le tableau « Historique du projet » / « Project history » (quoi, pourquoi, avec le symptôme d'origine pour un fix) ;
- la liste « Vue d'ensemble » / « Overview » si une fonctionnalité apparaît ou disparaît ;
- l'arborescence « Structure du projet » / « Project structure » en cas d'ajout ou de suppression de fichier ;
- toute montée de version NuGet se reporte à quatre endroits : le `.csproj`, le tableau « Dépendances NuGet » / « NuGet dependencies » des deux README, et la liste de `Views/VersionWindow.axaml.cs`.

### Licence et mention TMDB

- Le projet est sous GPL-3.0 : vérifier la compatibilité de la licence de toute nouvelle dépendance.
- La phrase `TmdbAttribution` et le logo de la fenêtre Version sont imposés par TMDB : ne pas les traduire, les modifier ni les retirer.
- Un cas réel tiré d'un fichier se décrit sans citer le titre du film ni le groupe de diffusion (« VFQ marquée Canadian »), dans les tests, les commentaires et la documentation. Si un nom est nécessaire, l'inventer.
