using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

[TestClass]
public class CopiedTrackTitleDetectorTests
{
    private static AudioTrackMetadata Track(int index, string? title, string? languageName) =>
        new(index, title, languageName, null, index == 0);

    [TestMethod]
    public void Find_SameTitleOnDifferentLanguages_ReturnsBothTracks()
    {
        //Arrange — « English AC3 5.1 » sur la VF et sur la VO
        AudioTrackMetadata[] tracks = [Track(0, "English AC3 5.1", "French"), Track(1, "English AC3 5.1", "English")];

        //Act
        var copiedTitles = CopiedTrackTitleDetector.Find(tracks);

        //Assert
        CollectionAssert.AreEquivalent(new[] { 0, 1 }, copiedTitles.ToArray());
    }

    [TestMethod]
    public void Find_SameTitleSameLanguage_ReturnsNothing()
    {
        //Arrange — deux pistes françaises au même Title technique
        AudioTrackMetadata[] tracks = [Track(0, "Surround", "French"), Track(1, "Surround", "French")];

        //Act
        var copiedTitles = CopiedTrackTitleDetector.Find(tracks);

        //Assert
        Assert.IsEmpty(copiedTitles);
    }

    [TestMethod]
    public void Find_DistinctTitles_ReturnsNothing()
    {
        //Arrange — Title différents, même s'ils désignent tous deux le Français
        AudioTrackMetadata[] tracks = [Track(0, "French Stereo", "French"), Track(1, "French Mono", "English")];

        //Act
        var copiedTitles = CopiedTrackTitleDetector.Find(tracks);

        //Assert
        Assert.IsEmpty(copiedTitles);
    }

    [TestMethod]
    public void Find_TrackWithoutLanguage_KeepsItsTitle()
    {
        //Arrange — sans Language, le Title est la seule information de la piste : il est gardé
        AudioTrackMetadata[] tracks = [Track(0, "VFF", "French"), Track(1, "VFF", "English"), Track(2, "VFF", "")];

        //Act
        var copiedTitles = CopiedTrackTitleDetector.Find(tracks);

        //Assert
        CollectionAssert.AreEquivalent(new[] { 0, 1 }, copiedTitles.ToArray());
    }
}
