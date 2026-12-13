using MoviesRenamer.Core;

namespace MoviesRenamer.Tests
{
    [TestClass]
    public class FileNameCleanerTests
    {
        readonly FileNameCleaner _fileNameCleaner = new();

        [TestMethod]
        public void TitleStandard_HappyPath()
        {
            //Arrange
            const string fileName = "La maison verte (1985).mkv";

            //Act
            var result = _fileNameCleaner.Cleanup(fileName);

            //Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("La maison verte", result.Name);
            Assert.AreEqual(1985, result.Year);
            Assert.AreEqual(".mkv", result.Extension);
        }

        [TestMethod]
        public void TitleWithProductDate_HappyPath()
        {
            //Arrange
            const string fileName = "La maison verte 1985.mkv";

            //Act
            var result = _fileNameCleaner.Cleanup(fileName);

            //Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("La maison verte", result.Name);
            Assert.AreEqual(1985, result.Year);
            Assert.AreEqual(".mkv", result.Extension);
        }

        [TestMethod]
        public void TitleWithYearAndProductDate_HappyPath()
        {
            //Arrange
            const string fileName = "Station Nord 1997 (1980).mkv";

            //Act
            var result = _fileNameCleaner.Cleanup(fileName);

            //Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("Station Nord 1997", result.Name);
            Assert.AreEqual(1980, result.Year);
        }

        [TestMethod]
        public void TitleWithSuffixeAtRemoved()
        {
            //Arrange
            const string fileName = "Station Nord 1997 (1980) Multi BDRip.mkv";

            //Act
            var result = _fileNameCleaner.Cleanup(fileName);

            //Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("Station Nord 1997", result.Name);
            Assert.AreEqual(1980, result.Year);
        }

        [TestMethod]
        public void TitleWithPrefixAtRemoved()
        {
            //Arrange
            const string fileName = "Station Nord 1997 (1980) BDRip.mkv";

            //Act
            var result = _fileNameCleaner.Cleanup(fileName);

            //Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("Station Nord 1997", result.Name);
            Assert.AreEqual(1980, result.Year);
        }

        [TestMethod]
        public void YearInTitleButWithoutProductYear()
        {
            //Arrange
            const string fileName = "Station Nord 1997 BDRip.mkv";

            //Act
            var result = _fileNameCleaner.Cleanup(fileName);

            //Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("Station Nord", result.Name);
            Assert.AreEqual(1997, result.Year);
            //Assert.AreEqual("Station Nord 1997", result.Name); // Dans le meilleur ds cas le bon chemin serait ici
            //Assert.AreEqual(0, result.Year); // Dans le meilleur ds cas le bon chemin serait ici
        }

        [TestMethod]
        public void TitleWithoutProductDate()
        {
            //Arrange
            const string fileName = "La maison verte.mkv";

            //Act
            var result = _fileNameCleaner.Cleanup(fileName);

            //Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("La maison verte", result.Name);
            Assert.AreEqual(0, result.Year);
            Assert.AreEqual(".mkv", result.Extension);
        }

        [TestMethod]
        public void TitleStartWithYear()
        {
            //Arrange
            const string fileName = "2001 l'arriv� de l'automne.mkv";

            //Act
            var result = _fileNameCleaner.Cleanup(fileName);

            //Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("2001 l'arriv� de l'automne", result.Name);
            Assert.AreEqual(0, result.Year);
        }

        [TestMethod]
        public void TitleStartWithYear_2()
        {
            //Arrange
            const string fileName = "1900 (Millenove) 1976 (Paul Martin)[Jean Dupont, G�rard Durand].mkv";

            //Act
            var result = _fileNameCleaner.Cleanup(fileName);

            //Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("1900", result.Name);
            Assert.AreEqual(1976, result.Year);
        }

        [TestMethod]
        public void TitleStartWithYear_3()
        {
            //Arrange
            const string fileName = "1900 (Millenove) (Paul Martin)[Jean Dupont, G�rard Durand].mkv";

            //Act
            var result = _fileNameCleaner.Cleanup(fileName);

            //Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("1900", result.Name);
            Assert.AreEqual(0, result.Year);
        }

        [TestMethod]
        public void TitleWithYear_1()
        {
            //Arrange
            const string fileName = "Soleil vent et poussière (Martinelli) (1953) test.mkv";

            //Act
            var result = _fileNameCleaner.Cleanup(fileName);

            //Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("Soleil vent et poussière", result.Name);
            Assert.AreEqual(1953, result.Year);
        }

        [TestMethod]
        public void TitleWithYear_2()
        {
            //Arrange
            const string fileName = "Soleil vent et poussière (Martinelli) 1953 test.mkv";

            //Act
            var result = _fileNameCleaner.Cleanup(fileName);

            //Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("Soleil vent et poussière", result.Name);
            Assert.AreEqual(1953, result.Year);
        }

        [TestMethod]
        public void TitleWithYear_3()
        {
            //Arrange
            const string fileName = "Soleil vent et poussière (Martinelli 1953) test.mkv";

            //Act
            var result = _fileNameCleaner.Cleanup(fileName);

            //Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("Soleil vent et poussière", result.Name);
            Assert.AreEqual(1953, result.Year);
        }
    }
}