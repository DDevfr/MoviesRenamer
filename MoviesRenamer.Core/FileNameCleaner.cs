using System.Diagnostics;
using System.Text.RegularExpressions;
using MoviesRenamer.Core.Interfaces;
using MoviesRenamer.Core.Localization;

namespace MoviesRenamer.Core
{
    public class FileNameCleaner(ILogger? logger = null) : IFileNameCleaner
    {
        public FileNameInformation Cleanup(string fileName)
        {
            var sw = Stopwatch.StartNew();

            var fileNameInfo = new FileNameInformation();
            var fileInfo = new FileInfo(fileName);
            var name = fileInfo.Name;

            //Retrait de l'extension
            var indexOf = name.LastIndexOf(fileInfo.Extension, StringComparison.Ordinal);
            if (indexOf != 0)
                name = name.Remove(indexOf);

            //Retrait des "." ou  ".." sauf les "..."  //Pose problème si le titre du film finit par un point
            name = Regex.Replace(name, @"\.+", m => m.Value.Length != 3 ? " " : m.Value);

            //Retrait des "_"
            name = name.Replace("_", " ");

            //Retrait des "+"
            name = name.Replace("+", " ");

            //Retrait des prefix suivant
            name = _prefixWordAtRemoveds.Aggregate(name,
                (current, word) => current.Replace(word, " ", StringComparison.InvariantCultureIgnoreCase));

            //si on démarre avec un tiret on le retire.
            indexOf = name.IndexOf("-", StringComparison.Ordinal);
            if (indexOf == 0)
                name = name.Remove(indexOf, 1);

            //Cleanup des espaces de plus de 1 blanc pour 1 blanc
            name = Regex.Replace(name, @"\ +", m => m.Value.Length != 1 ? " " : m.Value);

            //Recherche s'il existe une année dans le nom du fichier
            //Template: (yyyy)
            var year = ExtractYearFromPattern(ref name, @"(\(19[0-9]{2}\))|(\(20[0-9]{2}\))");

            if (year == 0)
            {
                //Template: yyyy
                year = ExtractYearFromPattern(ref name, "(19[0-9]{2})|(20[0-9]{2})");
            }

            //Si on démarre avec une parenthése, on la retire et on supprime sa fin.
            indexOf = name.IndexOf("(", StringComparison.Ordinal);
            if (indexOf == 0)
            {
                name = name.Remove(indexOf, 1);
                indexOf = name.IndexOf(")", StringComparison.Ordinal);
                if (indexOf != -1)
                    name = name.Remove(indexOf);
            }
            if (indexOf > 0)
                name = name.Remove(indexOf);

            //Cleanup des espaces de plus de 1 blanc pour 1 blanc
            name = Regex.Replace(name, @"\ +", m => m.Value.Length != 1 ? " " : m.Value);

            //Si pas d'année trouvée
            //if (year == 0)
            //{
                // retrait de tout ce qui se trouve après les suffix suivant
                foreach (var word in _suffixWordAtRemoveds)
                {
                    indexOf = name.LastIndexOf(word, StringComparison.InvariantCultureIgnoreCase);
                    if (indexOf > 0)
                        name = name.Remove(indexOf);
                }
            //}

            ////TEST: Retrait du titre original du film si présent entre parenthèse.
            //var originalTitle = Regex.Matches(name, @"(\([a-z',?!\- A-Z]+\))").LastOrDefault()?.Value;
            //if (!string.IsNullOrWhiteSpace(originalTitle))
            //    name = name.Replace(originalTitle, string.Empty);

            //TEST: Retrait des sections entre parenthèse. Ex: (Millenove) (Paul Martin)
            var matches = Regex.Matches(name, @"(\([a-z',.èéôûàçÉÈÀÖÏîêÇïë?&!^¨°\- A-Z]+\))");
            foreach (Match match in matches)
            {
                name = name.Replace(match.Value, string.Empty);
            }

            //TEST: Retrait des sections entre []. Ex: [Jean Dupont, Gérard Durand]
            matches = Regex.Matches(name, @"(\[[a-z',.èéôûàçÉÈÀÖÏîêÇïë?&!^¨°\- A-Z]+\])");
            foreach (Match match in matches)
            {
                name = name.Replace(match.Value, string.Empty);
            }

            //Retrait des "--" et plus
            name = Regex.Replace(name, @"\--+", _ => "");

            //Remplacement des doublement ou plus de " " par un seul blanc
            name = Regex.Replace(name, @"\  +", " ");

            name = name.Trim();
            indexOf = name.LastIndexOf("-", StringComparison.Ordinal);
            if (indexOf != -1 && indexOf == name.Length - 1)
                name = name.Remove(indexOf);

            fileNameInfo.OriginalName = fileName;
            fileNameInfo.OriginalPath = fileInfo.DirectoryName;
            fileNameInfo.Name = name.Trim();
            fileNameInfo.Year = year;
            fileNameInfo.Extension = fileInfo.Extension;

            var yearStr = year == 0 ? string.Empty : $" ({year})";
            sw.Stop();
            logger?.Log($"[INFO - FileNameCleanup] {string.Format(CoreTexts.FileNameCleaned, fileNameInfo.Name, yearStr)}   | {sw.Elapsed.Hours}h {sw.Elapsed.Minutes}m {sw.Elapsed.Seconds}s {sw.Elapsed.Milliseconds}ms");

            return fileNameInfo;
        }

        private static int ExtractYearFromPattern(ref string input, string pattern)
        {
            var yearMatched = Regex.Matches(input, pattern).LastOrDefault()?.Value;

            if (string.IsNullOrEmpty(yearMatched)) return 0;

            //Unvalid year finded if after year we have x for eliminate size of video ex: 1920x...
            var indexOf = input.IndexOf(yearMatched, StringComparison.Ordinal);
            //Don't try to extract char after year if year it's at end of string, cuz no char after
            if (indexOf + 4 < input.Length)
            {
                var firstCharAfterYear = input.Substring(indexOf + 4, 1);
                if (string.Equals(firstCharAfterYear, "x", StringComparison.InvariantCultureIgnoreCase))
                {
                    input = input.Replace(yearMatched + firstCharAfterYear, string.Empty);
                    yearMatched = Regex.Matches(input, pattern).LastOrDefault()?.Value;
                }
            }

            if (string.IsNullOrEmpty(yearMatched)) return 0;

            var yearTemp = yearMatched
                .Replace("(", string.Empty)
                .Replace(")", string.Empty);

            var yearExtracted = int.Parse(yearTemp);

            if (yearExtracted is < 1900 or >= 2099) return 0;

            if (input.IndexOf(yearMatched, StringComparison.Ordinal) <= 0) return 0; // Si le nom du film démarre par une année, on touche à rien

            input = input.Remove(indexOf).Trim();

            return yearExtracted;
        }

        private readonly List<string> _prefixWordAtRemoveds =
        [
            //"_",
            //"_20", //Attention avec les années s'il y a un _ avant l'année
            //"_27",
            //"_28",
            //"_29",
            "%28",
            "%29",
            "Original version",
            "version restauree",
            "Remastered",
            "Restored",
            "Extended",
            "Uncuted",
            "Long version",
            "Full version",
            "( )",
            "()",
            "[ ]",
            "[]"
            //"[",
            //"]"
        ];

        private readonly List<string> _suffixWordAtRemoveds =
        [
            "BDRip",
            "WEBRip",
            "DVDRip",
            "TVRip",
            "HDTV",
            "BluRay",
            "VDC",
            "XVid",
            "WEB-DL",
            "DVDRip",
            "1080p",
            "2160p",
            "720p",
            "1920x",
            "1918x",
            "1916x",
            "1908x",
            //"1884x",
            //"1798x",
            //"1796x",
            //"1792x",
            //"1788x",
            //"1764x",
            "HD1080",
            "HD720",
            "HDLight",
            "HD Light",
            "4KLight",
            "4K Light",
            "Multi",
            "Remux",
            "Repax",
            "VOSTFR",
            "x264",
            "x265",
            "h264",
            "h265",
            "AC3",
            "AAC",
            "DTS-HD",
            "DTS",
            "DD5.1",
            "VFF",
            "VF2",
            "VFQ",
            "VFI",
            "DVD9",
            "DVD",
            "Doldby vision",
            "Unrated Color",
            "TrueFrench",
            "True French",
            //"French",
            "Uncut"
        ];
    }
}
