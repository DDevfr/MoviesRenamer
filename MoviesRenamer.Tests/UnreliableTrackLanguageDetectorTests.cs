using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

[TestClass]
public class UnreliableTrackLanguageDetectorTests
{
    [TestMethod]
    public void Find_SameLanguageWithTitlesOfDifferentLanguages_ReturnsConflictingTrack()
    {
        //Arrange — « French AC3 » et « English AC3 », toutes deux en Language « French »
        (string?, string?)[] tracks = [("Français", "Français"), ("Anglais", "Français")];

        //Act
        var unreliable = UnreliableTrackLanguageDetector.Find(tracks);

        //Assert
        CollectionAssert.AreEquivalent(new[] { 1 }, unreliable.ToArray());
    }

    [TestMethod]
    public void Find_FrenchAndQuebecoisTitlesOnSameLanguage_OnlyEnglishTrackReturned()
    {
        //Arrange — VFF, VFQ et VO anglaise, toutes en Language « French »
        (string?, string?)[] tracks = [("Français", "Français"), ("Québécois", "Français"), ("Anglais", "Français")];

        //Act
        var unreliable = UnreliableTrackLanguageDetector.Find(tracks);

        //Assert
        CollectionAssert.AreEquivalent(new[] { 2 }, unreliable.ToArray());
    }

    [TestMethod]
    public void Find_CrossedTags_ReturnsBothTracks()
    {
        //Arrange — « FR VFi » / English puis « ENG VO » / French
        (string?, string?)[] tracks = [("Français", "Anglais"), ("Anglais", "Français")];

        //Act
        var unreliable = UnreliableTrackLanguageDetector.Find(tracks);

        //Assert
        CollectionAssert.AreEquivalent(new[] { 0, 1 }, unreliable.ToArray());
    }

    [TestMethod]
    public void Find_ThreeWayRotation_ReturnsAllTracks()
    {
        //Arrange — les trois pistes se décalent leurs langues
        (string?, string?)[] tracks = [("Français", "Anglais"), ("Anglais", "Allemand"), ("Allemand", "Français")];

        //Act
        var unreliable = UnreliableTrackLanguageDetector.Find(tracks);

        //Assert
        CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, unreliable.ToArray());
    }

    [TestMethod]
    [DataRow("Français", "Anglais", DisplayName = "Une seule piste en conflit")]
    [DataRow("Anglais", "Japonais", DisplayName = "Title anglais, Language japonais")]
    public void Find_SingleConflict_ReturnsNothing(string titleLanguage, string languageLanguage)
    {
        //Arrange — un conflit isolé est tranché piste par piste (TrackLanguageConflictResolver)
        (string?, string?)[] tracks = [("Français", "Français"), (titleLanguage, languageLanguage)];

        //Act
        var unreliable = UnreliableTrackLanguageDetector.Find(tracks);

        //Assert
        Assert.IsEmpty(unreliable);
    }

    [TestMethod]
    public void Find_TracksWithoutTitleLanguage_ReturnsNothing()
    {
        //Arrange — Title techniques (« Surround »), aucun conflit possible
        (string?, string?)[] tracks = [(null, "Français"), (null, "Anglais")];

        //Act
        var unreliable = UnreliableTrackLanguageDetector.Find(tracks);

        //Assert
        Assert.IsEmpty(unreliable);
    }
}
