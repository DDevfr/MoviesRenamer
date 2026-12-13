using MoviesRenamer.Avalonia.Services;

namespace MoviesRenamer.Tests;

[TestClass]
public class PanelSplitLayoutTests
{
    [TestMethod]
    public void Constructor_NoArguments_UsesDefaultWeights()
    {
        //Arrange
        //Act
        var layout = new PanelSplitLayout();

        //Assert
        Assert.AreEqual(2, layout.MovieMatchWeight);
        Assert.AreEqual(1.3, layout.ActivityLogWeight);
        Assert.AreEqual(2 / 3.3, layout.Ratio, 1e-9);
    }

    [TestMethod]
    public void SetWeights_PixelStarValues_RatioFollowsThem()
    {
        //Arrange
        var layout = new PanelSplitLayout();

        //Act
        layout.SetMovieMatchWeight(300);
        layout.SetActivityLogWeight(500);

        //Assert
        Assert.AreEqual(300 / 800.0, layout.Ratio, 1e-9);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-10)]
    [DataRow(double.NaN)]
    [DataRow(double.PositiveInfinity)]
    public void SetMovieMatchWeight_InvalidWeight_IsIgnored(double weight)
    {
        //Arrange
        var layout = new PanelSplitLayout();

        //Act
        layout.SetMovieMatchWeight(weight);

        //Assert
        Assert.AreEqual(PanelSplitLayout.DefaultMovieMatchWeight, layout.MovieMatchWeight);
    }

    [TestMethod]
    public void ApplyRatio_Null_KeepsDefaultWeights()
    {
        //Arrange
        var layout = new PanelSplitLayout();
        layout.SetMovieMatchWeight(100);

        //Act
        layout.ApplyRatio(null);

        //Assert
        Assert.AreEqual(PanelSplitLayout.DefaultMovieMatchWeight, layout.MovieMatchWeight);
        Assert.AreEqual(PanelSplitLayout.DefaultActivityLogWeight, layout.ActivityLogWeight);
    }

    [TestMethod]
    public void ApplyRatio_NaN_FallsBackToDefaultWeights()
    {
        //Arrange
        var layout = new PanelSplitLayout();

        //Act
        layout.ApplyRatio(double.NaN);

        //Assert
        Assert.AreEqual(PanelSplitLayout.DefaultRatio, layout.Ratio, 1e-9);
    }

    [TestMethod]
    public void ApplyRatio_ValueInRange_IsAppliedAsIs()
    {
        //Arrange
        var layout = new PanelSplitLayout();

        //Act
        layout.ApplyRatio(0.4);

        //Assert
        Assert.AreEqual(0.4, layout.Ratio, 1e-9);
    }

    [TestMethod]
    [DataRow(0.0, PanelSplitLayout.MinRatio)]
    [DataRow(0.05, PanelSplitLayout.MinRatio)]
    [DataRow(1.0, PanelSplitLayout.MaxRatio)]
    [DataRow(3.0, PanelSplitLayout.MaxRatio)]
    public void ApplyRatio_ValueOutOfRange_IsClamped(double ratio, double expected)
    {
        //Arrange
        var layout = new PanelSplitLayout();

        //Act
        layout.ApplyRatio(ratio);

        //Assert
        Assert.AreEqual(expected, layout.Ratio, 1e-9);
    }

    [TestMethod]
    public void Reset_AfterResize_RestoresExactDefaultWeights()
    {
        //Arrange
        var layout = new PanelSplitLayout();
        layout.SetMovieMatchWeight(812.5);
        layout.SetActivityLogWeight(120);

        //Act
        layout.Reset();

        //Assert
        Assert.AreEqual(2, layout.MovieMatchWeight);
        Assert.AreEqual(1.3, layout.ActivityLogWeight);
    }
}
