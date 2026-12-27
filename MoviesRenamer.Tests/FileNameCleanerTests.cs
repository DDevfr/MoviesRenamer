using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

[TestClass]
public class FileNameCleanerTests
{
    private readonly FileNameCleaner _fileNameCleaner = new();

    [TestMethod]
    public void Cleanup_YearInParentheses_ReadsTitleYearAndExtension()
    {
        //Arrange
        const string fileName = "La maison verte (1985).mkv";

        //Act
        var result = _fileNameCleaner.Cleanup(fileName);

        //Assert
        Assert.AreEqual("La maison verte", result.Name);
        Assert.AreEqual(1985, result.Year);
        Assert.AreEqual(".mkv", result.Extension);
    }

    [TestMethod]
    public void Cleanup_YearWithoutParentheses_ReadsTitleYearAndExtension()
    {
        //Arrange
        const string fileName = "La maison verte 1985.mkv";

        //Act
        var result = _fileNameCleaner.Cleanup(fileName);

        //Assert
        Assert.AreEqual("La maison verte", result.Name);
        Assert.AreEqual(1985, result.Year);
        Assert.AreEqual(".mkv", result.Extension);
    }

    [TestMethod]
    public void Cleanup_NoYear_ReturnsZeroYear()
    {
        //Arrange
        const string fileName = "La maison verte.mkv";

        //Act
        var result = _fileNameCleaner.Cleanup(fileName);

        //Assert
        Assert.AreEqual("La maison verte", result.Name);
        Assert.AreEqual(0, result.Year);
        Assert.AreEqual(".mkv", result.Extension);
    }

    [TestMethod]
    public void Cleanup_YearInTitleAndInParentheses_KeepsYearOfTitle()
    {
        //Arrange
        const string fileName = "Station Nord 1997 (1980).mkv";

        //Act
        var result = _fileNameCleaner.Cleanup(fileName);

        //Assert
        Assert.AreEqual("Station Nord 1997", result.Name);
        Assert.AreEqual(1980, result.Year);
    }

    [TestMethod]
    public void Cleanup_TextAfterYear_IsRemoved()
    {
        //Arrange
        const string fileName = "Station Nord 1997 (1980) Multi BDRip.mkv";

        //Act
        var result = _fileNameCleaner.Cleanup(fileName);

        //Assert
        Assert.AreEqual("Station Nord 1997", result.Name);
        Assert.AreEqual(1980, result.Year);
    }

    [TestMethod]
    public void Cleanup_TechnicalSuffixWithoutYear_IsRemoved()
    {
        //Arrange
        const string fileName = "La maison verte Multi BDRip.mkv";

        //Act
        var result = _fileNameCleaner.Cleanup(fileName);

        //Assert
        Assert.AreEqual("La maison verte", result.Name);
        Assert.AreEqual(0, result.Year);
    }

    [TestMethod]
    public void Cleanup_OnlyYearInTitle_IsReadAsProductionYear()
    {
        //Arrange
        // Le titre complet serait « Station Nord 1997 », mais rien ne le distingue d'une année de production
        const string fileName = "Station Nord 1997 BDRip.mkv";

        //Act
        var result = _fileNameCleaner.Cleanup(fileName);

        //Assert
        Assert.AreEqual("Station Nord", result.Name);
        Assert.AreEqual(1997, result.Year);
    }

    [TestMethod]
    public void Cleanup_TitleStartingWithYear_IsKept()
    {
        //Arrange
        const string fileName = "2001 l'arrivée de l'automne.mkv";

        //Act
        var result = _fileNameCleaner.Cleanup(fileName);

        //Assert
        Assert.AreEqual("2001 l'arrivée de l'automne", result.Name);
        Assert.AreEqual(0, result.Year);
    }

    [TestMethod]
    public void Cleanup_TitleThatIsAYearThenYear_ReadsBoth()
    {
        //Arrange
        const string fileName = "1900 (Millenove) 1976 (Paul Martin)[Jean Dupont, Gérard Durand].mkv";

        //Act
        var result = _fileNameCleaner.Cleanup(fileName);

        //Assert
        Assert.AreEqual("1900", result.Name);
        Assert.AreEqual(1976, result.Year);
    }

    [TestMethod]
    public void Cleanup_TitleThatIsAYearWithoutYear_ReturnsZeroYear()
    {
        //Arrange
        const string fileName = "1900 (Millenove) (Paul Martin)[Jean Dupont, Gérard Durand].mkv";

        //Act
        var result = _fileNameCleaner.Cleanup(fileName);

        //Assert
        Assert.AreEqual("1900", result.Name);
        Assert.AreEqual(0, result.Year);
    }

    [TestMethod]
    public void Cleanup_DirectorThenYearInParentheses_RemovesDirector()
    {
        //Arrange
        const string fileName = "Soleil vent et poussière (Martinelli) (1953) test.mkv";

        //Act
        var result = _fileNameCleaner.Cleanup(fileName);

        //Assert
        Assert.AreEqual("Soleil vent et poussière", result.Name);
        Assert.AreEqual(1953, result.Year);
    }

    [TestMethod]
    public void Cleanup_DirectorThenYear_RemovesDirector()
    {
        //Arrange
        const string fileName = "Soleil vent et poussière (Martinelli) 1953 test.mkv";

        //Act
        var result = _fileNameCleaner.Cleanup(fileName);

        //Assert
        Assert.AreEqual("Soleil vent et poussière", result.Name);
        Assert.AreEqual(1953, result.Year);
    }

    [TestMethod]
    public void Cleanup_DirectorAndYearInSameParentheses_RemovesDirector()
    {
        //Arrange
        const string fileName = "Soleil vent et poussière (Martinelli 1953) test.mkv";

        //Act
        var result = _fileNameCleaner.Cleanup(fileName);

        //Assert
        Assert.AreEqual("Soleil vent et poussière", result.Name);
        Assert.AreEqual(1953, result.Year);
    }
}
