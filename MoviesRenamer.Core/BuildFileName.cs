using System.Globalization;
using System.Text.RegularExpressions;
using MoviesRenamer.Core.Interfaces;

namespace MoviesRenamer.Core;

public class BuildFileName : IBuildFileName
{
    private readonly string? _movieFileFormat;
    private readonly List<string> _tags;
    private string _separator = ", ";

    public BuildFileName()
    {
        _movieFileFormat = SettingsManager.Load(SettingsManager.DefaultPath).DefaultMovieFileFormat;
        _tags = ExtractTags('{', '}', _movieFileFormat);
    }

    public BuildFileName(string format)
    {
        _movieFileFormat = format;
        _tags = ExtractTags('{', '}', _movieFileFormat);
    }

    public string? Build(MovieInformation? movieInformation)
    {
        if (movieInformation == null) return string.Empty;

        var name = _movieFileFormat;

        // Extract separator if exists, Attention on cosidère qu'il se trouve à la fin et non dans un tag.
        var separatorTag = _tags.LastOrDefault(t => t.Contains("{s'"));
        if (separatorTag != null)
        {
            _separator = ExtractSubStringValue(separatorTag);
        }

        foreach (var tag in _tags)
        {
            var t = ExtractBaseTag(tag);

            var temporarySeparator = string.Empty;
            if (tag.Contains("s'"))
            {
                temporarySeparator = ExtractSubStringValue(tag);
            }

            name = t switch
            {
                "t" => name?.Replace(tag, movieInformation.Title),
                "y" => name?.Replace(tag, movieInformation.Year.ToString()),
                "c" => name?.Replace(tag, movieInformation.ProductionCountry),
                "r" => name?.Replace(tag, RatingStr(movieInformation)),
                "d" => name?.Replace(tag, ListStr(tag, movieInformation.Directors, temporarySeparator)),
                "a" => name?.Replace(tag, ListStr(tag, movieInformation.Actors, temporarySeparator)),
                "w" => name?.Replace(tag, movieInformation.VideoWidth.ToString()),
                "h" => name?.Replace(tag, movieInformation.VideoHeight.ToString()),
                "l" => name?.Replace(tag, ListStr(tag, movieInformation.AudioTracks, temporarySeparator)),
                "g" => name?.Replace(tag, ListStr(tag, movieInformation.Genres, temporarySeparator)),
                "s" => name?.Replace(tag, string.Empty), // On supprime le tag de séparation
                "ac" => name?.Replace(tag, string.Empty), // TODO: Need to implemented
                "vc" => name?.Replace(tag, movieInformation.VideoCodec),
                "vf" => name?.Replace(tag, string.Empty), // TODO: Need to implemented 
                "sl" => name?.Replace(tag, string.Empty), // TODO: Need to implemented 
                _ => name
            };
        }

        return name;
    }

    private static string ExtractBaseTag(string tag)
    {
        if (tag is { Length: <= 1 }) return tag;

        char[] separators = ['{', '[', ':', '\''];

        var identityTag = tag.Substring(1, tag.Length - 2); // Retrait du premier et du dernier caractère
        foreach (var s in separators)
        {
            var index = identityTag.IndexOf(s, StringComparison.Ordinal);
            if (index != -1)
            {
                identityTag = identityTag[..index];
            }
        }
        return identityTag;
    }

    private string ListStr(string tag, IEnumerable<string?>? items, string temporarySeparator)
    {
        var list = items?.ToList();
        if (list == null || list.Count == 0) return string.Empty;

        var number = ExtractInTagValueN(tag);
        if (number == -1) number = 1;

        var separator = temporarySeparator != string.Empty
            ? temporarySeparator
            : _separator;
        
        return string.Join($"{separator}", list.Take(number));
    }

    private static string RatingStr(MovieInformation movieInformation)
    {
        if (movieInformation.Rating == null) return string.Empty;

        var rating = decimal.Parse(movieInformation.Rating, CultureInfo.InvariantCulture);
        var ratingStr = Math.Round(rating, 1).ToString(CultureInfo.InvariantCulture).Replace(',', '.');
        return ratingStr;
    }

    private static List<string> ExtractTags(char startChar, char endChar, string? input)
    {
        var contents = new List<string>();
        var stack = new Stack<int>();
        var currentContent = new List<char>();

        if (input == null) return contents;
        
        for (var i = 0; i < input.Length; i++)
        {
            var ch = input[i];

            if (ch == startChar)
            {
                if (stack.Count > 0)
                {
                    currentContent.Add(ch);
                }

                stack.Push(i);
            }
            else
            {
                if (ch == endChar)
                {
                    if (stack.Count <= 0) continue;

                    stack.Pop();
                    if (stack.Count == 0)
                    {
                        contents.Add($"{startChar}{new string(currentContent.ToArray())}{endChar}");
                        currentContent.Clear();
                    }
                    else
                    {
                        currentContent.Add(ch);
                    }
                }
                else
                {
                    if (stack.Count > 0)
                    {
                        currentContent.Add(ch);
                    }
                }
            }
        }

        return contents;
    }

    private static int ExtractInTagValueN(string input)
    {
        // Définir l'expression régulière pour capturer le nombre entre les crochets
        var regex = new Regex(@"\{([a-zA-Z]{1,2})\[(\d+)\]");

        // Rechercher la correspondance dans la chaîne d'entrée
        var match = regex.Match(input);

        // Si la correspondance est trouvée, retourner la valeur capturée
        if (match.Success)
        {
            // match.Groups[1] contient la valeur capturée dans la première parenthèse de l'expression régulière
            return int.Parse(match.Groups[2].Value);
        }

        // Aucune correspondance n'est trouvée
        return -1;
    }

    private static string ExtractSubStringValue(string input)
    {
        var regex = new Regex("s'([^']+)'}");
        var match = regex.Match(input);
        var matchSuccess = match.Success 
            ? match.Groups[1].Value 
            : string.Empty;
        return matchSuccess;
    }
}