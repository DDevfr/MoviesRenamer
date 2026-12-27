using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

/// <summary>Affichage du niveau de confiance d'une langue dans le journal.</summary>
[TestClass]
public class LanguageResolutionTests
{
    [TestMethod]
    [DataRow(LanguageResolutionLevel.Certaine, "Certaine", "●●●●●")]
    [DataRow(LanguageResolutionLevel.Forte, "Forte", "●●●●○")]
    [DataRow(LanguageResolutionLevel.Moyenne, "Moyenne", "●●●○○")]
    [DataRow(LanguageResolutionLevel.Faible, "Faible", "●●○○○")]
    [DataRow(LanguageResolutionLevel.Deduite, "Déduite", "●○○○○")]
    [DataRow(LanguageResolutionLevel.Inconnue, "Inconnue", "○○○○○")]
    [DataRow(LanguageResolutionLevel.Ignoree, "Ignorée", "○○○○○")]
    public void ToString_EachLevel_ShowsLabelAndGauge(LanguageResolutionLevel level, string expectedLabel, string expectedGauge)
    {
        //Arrange
        var resolution = new LanguageResolution("Langue", level, "raison");

        //Act
        var text = resolution.ToString();

        //Assert
        Assert.AreEqual($"Langue - {expectedLabel} {expectedGauge} (raison)", text);
    }

    [TestMethod]
    public void ToString_ContestedTrack_ShowsWarning()
    {
        //Arrange
        var resolution = new LanguageResolution("Anglais", LanguageResolutionLevel.Forte, "nom explicite « English » dans Title", IsContested: true);

        //Act
        var text = resolution.ToString();

        //Assert
        Assert.AreEqual("Anglais - Forte ●●●●○ ⚠ contestée (nom explicite « English » dans Title)", text);
    }

    [TestMethod]
    public void Downgrade_LevelDeduite_StaysDeduite()
    {
        //Arrange
        var resolution = new LanguageResolution("Langue", LanguageResolutionLevel.Deduite, "raison");

        //Act
        var downgraded = resolution.Downgrade();

        //Assert
        Assert.AreEqual(LanguageResolutionLevel.Deduite, downgraded.Level);
    }
}
