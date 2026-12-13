using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using MoviesRenamer.Avalonia.Localization;
using MoviesRenamer.Avalonia.Services;
using MoviesRenamer.Avalonia.Views;
using MoviesRenamer.Core.Localization;

namespace MoviesRenamer.Tests;

/// <summary>
/// Vérifie, sur la vraie <see cref="VersionWindow"/>, la mention imposée par les conditions de l'API TMDB.
/// Modifie la langue de toute l'application, rétablie à la fin : pas de parallélisation.
/// </summary>
[TestClass]
[DoNotParallelize]
public class VersionWindowTests
{
    private const string OfficialNotice =
        "This program uses TMDB and the TMDB APIs but is not endorsed, certified, or otherwise approved by TMDB.";

    [TestMethod]
    [DataRow("fr")]
    [DataRow("en")]
    [DataRow("es")]
    public void Open_AnyInterfaceLanguage_ShowsTmdbLogoAndOfficialNotice(string languageCode)
    {
        Dispatcher.UIThread.InvokeAsync(() =>
        {
            //Arrange
            new InterfaceLanguageService(Application.Current!.Resources, CultureInfo.GetCultureInfo("fr-CA")).Apply(languageCode);
            var window = new VersionWindow();
            try
            {
                //Act
                window.Show();

                //Assert
                Assert.IsNotNull(window.FindControl<Image>("TmdbLogo")!.Source);
                Assert.AreEqual(OfficialNotice, window.FindControl<TextBlock>("TmdbAttributionText")!.Text);
            }
            finally
            {
                window.Close();
                CoreTexts.Culture = null;
                UiTexts.Culture = null;
            }
        }).GetAwaiter().GetResult();
    }
}
