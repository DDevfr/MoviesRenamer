using System.Globalization;
using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

[TestClass]
public class BuildFileNameTests
{
    private static MovieInformation Movie() => new()
    {
        Title = "La Maison verte",
        Year = 1985,
        ProductionCountry = "FR",
        Rating = "7.26",
        Directors = ["Paul Martin", "Anne Petit"],
        Actors = ["Jean Dupont", "Marie Durand", "Luc Bernard", "Eva Morel"],
        Genres = ["Drame", "Comédie", "Policier"],
        VideoCodec = "H265",
        VideoWidth = 1920,
        VideoHeight = 1080,
        AudioTracks = ["Français", "Anglais", "Espagnol"]
    };

    [TestMethod]
    public void Build_CompleteFormat_ReplacesEveryToken()
    {
        //Arrange — format d'exemple du README
        var builder = new BuildFileName("{t} ({y})({c})({r:n.n})({d})[{a[3]}]({g[2]})({vc})({w}x{h})({l[3]{s', '}})");

        //Act
        var name = builder.Build(Movie());

        //Assert
        Assert.AreEqual(
            "La Maison verte (1985)(FR)(7.3)(Paul Martin)[Jean Dupont, Marie Durand, Luc Bernard](Drame, Comédie)(H265)(1920x1080)(Français, Anglais, Espagnol)",
            name);
    }

    // --- Tokens simples ---

    [TestMethod]
    [DataRow("{t}", "La Maison verte")]
    [DataRow("{y}", "1985")]
    [DataRow("{c}", "FR")]
    [DataRow("{vc}", "H265")]
    [DataRow("{w}", "1920")]
    [DataRow("{h}", "1080")]
    public void Build_SimpleToken_IsReplacedByItsValue(string format, string expected)
    {
        //Act
        var name = new BuildFileName(format).Build(Movie());

        //Assert
        Assert.AreEqual(expected, name);
    }

    [TestMethod]
    public void Build_TokenUsedTwice_IsReplacedEverywhere()
    {
        //Act
        var name = new BuildFileName("{y} - {t} - {y}").Build(Movie());

        //Assert
        Assert.AreEqual("1985 - La Maison verte - 1985", name);
    }

    // --- Note ---

    [TestMethod]
    [DataRow("{r}", "7.26", "7.3", DisplayName = "Arrondi supérieur")]
    [DataRow("{r}", "7.24", "7.2", DisplayName = "Arrondi inférieur")]
    [DataRow("{r}", "8.0", "8.0", DisplayName = "Note ronde")]
    [DataRow("{r:n.n}", "7.26", "7.3", DisplayName = "Suffixe n.n non interprété")]
    public void Build_Rating_IsRoundedToOneDecimal(string format, string rating, string expected)
    {
        //Arrange
        var movie = new MovieInformation { Rating = rating };

        //Act
        var name = new BuildFileName(format).Build(movie);

        //Assert
        Assert.AreEqual(expected, name);
    }

    [TestMethod]
    public void Build_RatingWithFrenchCulture_KeepsDecimalPoint()
    {
        //Arrange
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");

        //Act
        var name = new BuildFileName("{r}").Build(Movie());

        //Assert
        Assert.AreEqual("7.3", name);
    }

    // --- Listes ---

    [TestMethod]
    [DataRow("{d}", "Paul Martin", DisplayName = "Réalisateur, un seul sans [n]")]
    [DataRow("{d[2]}", "Paul Martin, Anne Petit", DisplayName = "Réalisateurs")]
    [DataRow("{a}", "Jean Dupont", DisplayName = "Acteur, un seul sans [n]")]
    [DataRow("{a[3]}", "Jean Dupont, Marie Durand, Luc Bernard", DisplayName = "Acteurs")]
    [DataRow("{g}", "Drame", DisplayName = "Genre, un seul sans [n]")]
    [DataRow("{g[2]}", "Drame, Comédie", DisplayName = "Genres")]
    [DataRow("{l}", "Français", DisplayName = "Langue audio, une seule sans [n]")]
    [DataRow("{l[2]}", "Français, Anglais", DisplayName = "Langues audio")]
    [DataRow("{l[10]}", "Français, Anglais, Espagnol", DisplayName = "Plus que la liste n'en contient")]
    public void Build_ListToken_KeepsRequestedCount(string format, string expected)
    {
        //Act
        var name = new BuildFileName(format).Build(Movie());

        //Assert
        Assert.AreEqual(expected, name);
    }

    [TestMethod]
    public void Build_GlobalSeparator_AppliesToEveryList()
    {
        //Act
        var name = new BuildFileName("[{a[2]}]({g[2]}){s' & '}").Build(Movie());

        //Assert
        Assert.AreEqual("[Jean Dupont & Marie Durand](Drame & Comédie)", name);
    }

    [TestMethod]
    public void Build_ListWithOwnSeparator_IgnoresGlobalSeparator()
    {
        //Act
        var name = new BuildFileName("({l[2]{s'-'}})({g[2]}){s' & '}").Build(Movie());

        //Assert
        Assert.AreEqual("(Français-Anglais)(Drame & Comédie)", name);
    }

    [TestMethod]
    public void Build_NoGlobalSeparator_LastListSeparatorAppliesToTheOthers()
    {
        //Act
        var name = new BuildFileName("({g[2]})({a[2]{s'+'}})({l[2]{s'-'}})").Build(Movie());

        //Assert
        Assert.AreEqual("(Drame-Comédie)(Jean Dupont+Marie Durand)(Français-Anglais)", name);
    }

    // --- Valeurs absentes ---

    [TestMethod]
    [DataRow("{t}")]
    [DataRow("{c}")]
    [DataRow("{r}")]
    [DataRow("{vc}")]
    [DataRow("{d}")]
    [DataRow("{a[3]}")]
    [DataRow("{g[2]}")]
    [DataRow("{l[3]}")]
    public void Build_MissingValue_RemovesToken(string token)
    {
        //Act
        var name = new BuildFileName($"<{token}>").Build(new MovieInformation());

        //Assert
        Assert.AreEqual("<>", name);
    }

    [TestMethod]
    public void Build_EmptyList_RemovesToken()
    {
        //Arrange
        var movie = new MovieInformation { AudioTracks = [] };

        //Act
        var name = new BuildFileName("<{l[3]}>").Build(movie);

        //Assert
        Assert.AreEqual("<>", name);
    }

    [TestMethod]
    public void Build_NoMovie_ReturnsEmptyName()
    {
        //Act
        var name = new BuildFileName("{t} ({y})").Build(null);

        //Assert
        Assert.AreEqual("", name);
    }

    // --- Format ---

    [TestMethod]
    [DataRow("{ac}")]
    [DataRow("{vf}")]
    [DataRow("{sl}")]
    public void Build_TokenNotImplementedYet_IsRemoved(string token)
    {
        //Act
        var name = new BuildFileName($"<{token}>").Build(Movie());

        //Assert
        Assert.AreEqual("<>", name);
    }

    [TestMethod]
    [DataRow("{t} {inconnu}", "La Maison verte {inconnu}", DisplayName = "Token inconnu")]
    [DataRow("{t} {y", "La Maison verte {y", DisplayName = "Accolade non fermée")]
    [DataRow("{t} y}", "La Maison verte y}", DisplayName = "Accolade non ouverte")]
    public void Build_TextThatIsNotAToken_IsKept(string format, string expected)
    {
        //Act
        var name = new BuildFileName(format).Build(Movie());

        //Assert
        Assert.AreEqual(expected, name);
    }

    // Remplace le fichier de configuration : pas de parallélisation
    [TestMethod]
    [DoNotParallelize]
    public void Build_NoFormatGiven_UsesSettingsFormat()
    {
        TestSettingsFile.Run(new AppSettingsData { DefaultMovieFileFormat = "{y} - {t}" }, _ =>
        {
            //Act
            var name = new BuildFileName().Build(Movie());

            //Assert
            Assert.AreEqual("1985 - La Maison verte", name);
        });
    }
}
