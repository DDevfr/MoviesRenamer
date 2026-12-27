using TMDbLib.Objects.General;
using TMDbLib.Objects.Movies;
using TMDbLib.Objects.Search;
using TMDbLib.Utilities.Serializer;

namespace MoviesRenamer.Tests
{
    /// <summary>
    /// Lecture par TMDbLib de vraies réponses TMDB enregistrées (TestData/Tmdb, film Inception),
    /// sans appel réseau ni clé API. Vérifie les seuls champs utilisés par TmdbApi : sert de
    /// garde-fou à chaque montée de version de TMDbLib (ex. 4.0.0, passage de Newtonsoft.Json
    /// à System.Text.Json).
    /// Réponses obtenues par :
    ///   search/movie?query=Inception&amp;year=2010&amp;language=fr&amp;include_adult=false
    ///   movie/27205?language=fr&amp;append_to_response=credits
    /// </summary>
    [TestClass]
    public class TmdbJsonDeserializationTests
    {
        private static T Deserialize<T>(string fileName)
        {
            var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "Tmdb", fileName));
            return TMDbJsonSerializer.Instance.DeserializeFromString<T>(json)
                   ?? throw new InvalidOperationException($"Désérialisation nulle : {fileName}");
        }

        [TestMethod]
        public void DeserializeSearchMovie_RecordedInceptionResponse_ReadsFieldsUsedByTmdbApi()
        {
            //Arrange
            const string fileName = "search_movie_inception_2010_fr.json";

            //Act
            var results = Deserialize<SearchContainer<SearchMovie>>(fileName);

            //Assert
            Assert.IsNotNull(results);
            Assert.AreEqual(3, results.TotalResults);
            Assert.IsNotNull(results.Results);
            Assert.HasCount(3, results.Results);

            var first = results.Results[0];
            Assert.AreEqual(27205, first.Id);
            Assert.AreEqual("Inception", first.Title);
            Assert.AreEqual("Inception", first.OriginalTitle);
            Assert.AreEqual(new DateTime(2010, 7, 15), first.ReleaseDate);
        }

        [TestMethod]
        public void DeserializeMovie_RecordedInceptionResponse_ReadsFieldsUsedByTmdbApi()
        {
            //Arrange
            const string fileName = "movie_27205_credits_fr.json";

            //Act
            var movie = Deserialize<Movie>(fileName);

            //Assert
            Assert.IsNotNull(movie);
            Assert.AreEqual(27205, movie.Id);
            Assert.AreEqual("Inception", movie.Title);
            Assert.AreEqual("en", movie.OriginalLanguage);
            Assert.AreEqual(new DateTime(2010, 7, 15), movie.ReleaseDate);
            Assert.AreEqual(8.373, movie.VoteAverage, 0.0001);
            Assert.IsNotNull(movie.ProductionCountries);
            Assert.IsNotNull(movie.Genres);
            CollectionAssert.AreEqual(new[] { "GB", "US" }, movie.ProductionCountries.Select(c => c.Iso_3166_1).ToArray());
            CollectionAssert.AreEqual(new[] { "Action", "Science-Fiction", "Crime" }, movie.Genres.Select(g => g.Name).ToArray());
        }

        [TestMethod]
        public void DeserializeMovie_RecordedInceptionCredits_ReadsDirector()
        {
            //Arrange
            const string fileName = "movie_27205_credits_fr.json";

            //Act
            var crew = Deserialize<Movie>(fileName).Credits!.Crew!;

            //Assert — TmdbApi retient les membres de l'équipe dont Job == "Director"
            Assert.HasCount(735, crew);
            var director = crew.Single(c => c.Job == "Director");
            Assert.AreEqual(525, director.Id);
            Assert.AreEqual("Christopher Nolan", director.Name);
            Assert.AreEqual("Christopher Nolan", director.OriginalName);
        }

        [TestMethod]
        public void DeserializeMovie_RecordedInceptionCredits_ReadsCast()
        {
            //Arrange
            const string fileName = "movie_27205_credits_fr.json";

            //Act
            var cast = Deserialize<Movie>(fileName).Credits!.Cast!;

            //Assert
            Assert.HasCount(52, cast);
            Assert.AreEqual(6193, cast[0].Id);
            Assert.AreEqual("Leonardo DiCaprio", cast[0].Name);
            Assert.AreEqual("Leonardo DiCaprio", cast[0].OriginalName);
        }
    }
}
