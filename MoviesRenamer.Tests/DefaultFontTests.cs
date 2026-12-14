using Avalonia.Fonts.Inter;
using MoviesRenamer.Avalonia;

namespace MoviesRenamer.Tests;

/// <summary>
/// Vérifie que la police par défaut désigne bien une police livrée avec l'application : sur un poste où Avalonia
/// ne trouve aucune police système, l'application s'arrêtait au démarrage.
/// </summary>
[TestClass]
public class DefaultFontTests
{
    [TestMethod]
    public void DefaultFontFamilyName_EmbeddedInterFont_MatchesCollectionKeyAndFamily()
    {
        //Arrange
        using var collection = new InterFontCollection();

        //Act
        var embeddedNames = collection.Select(family => $"{collection.Key}#{family.Name}").ToList();

        //Assert
        CollectionAssert.Contains(embeddedNames, Program.DefaultFontFamilyName);
    }
}
