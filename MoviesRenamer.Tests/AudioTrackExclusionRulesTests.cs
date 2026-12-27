using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

/// <summary>Titres de pistes relevés sur des fichiers réels.</summary>
[TestClass]
public class AudioTrackExclusionRulesTests
{
    [TestMethod]
    [DataRow("French [Audiodescription]", "French", DisplayName = "Audiodescription entre crochets")]
    [DataRow("FR AD : AC3 2.0", "French", DisplayName = "AD après le code de langue")]
    [DataRow("FR AD : AAC 2.0", "French (CA)", DisplayName = "AD codée fr-CA, prise pour du Québécois")]
    [DataRow("AD", "French", DisplayName = "AD seul")]
    [DataRow("VFF (AD)", "French", DisplayName = "VFF (AD)")]
    [DataRow("VFF-AD", "French", DisplayName = "VFF-AD")]
    [DataRow("EN [AD]", "English", DisplayName = "EN [AD]")]
    [DataRow("French (Ad)", "French", DisplayName = "French (Ad)")]
    [DataRow("Audio Description", "French", DisplayName = "Audio Description en deux mots")]
    [DataRow("French Audio-Description - AAC LC 2.0 @ 128 kb/s", "French", DisplayName = "Audio-Description et format")]
    [DataRow("French (AudioDescription) France", "French (FR)", DisplayName = "French (AudioDescription) France")]
    [DataRow("français - Vidéodescription", "French (CA)", DisplayName = "Vidéodescription (Québec)")]
    [DataRow("Frnech Audiodescritption", "French", DisplayName = "Faute de frappe")]
    [DataRow("VFQ Descriptive", "French", DisplayName = "VFQ Descriptive")]
    public void IsExcluded_AudioDescriptionVariant_ReturnsTrue(string title, string language)
    {
        //Act
        var excluded = AudioTrackExclusionRules.IsExcluded(title, language);

        //Assert
        Assert.IsTrue(excluded);
    }

    [TestMethod]
    [DataRow("Commentaire audio par Jean Dupont", "French (FR)", DisplayName = "Commentaire d'un critique")]
    [DataRow("Commentaire par le réalisateur", "English", DisplayName = "Commentaire au singulier")]
    [DataRow("Commentaires du réalisateur Paul Martin", "French", DisplayName = "Commentaires du réalisateur")]
    [DataRow("Stéréo (Commentaires)", "French", DisplayName = "Commentaires entre parenthèses")]
    [DataRow("Commentary by Director John Smith", "English", DisplayName = "Commentaire en anglais")]
    [DataRow("EN Commentaries (VO) J. Smith & P. Martin [no sub]", "English", DisplayName = "Commentaire en anglais, pluriel mal orthographié")]
    public void IsExcluded_CommentaryVariant_ReturnsTrue(string title, string language)
    {
        //Act
        var excluded = AudioTrackExclusionRules.IsExcluded(title, language);

        //Assert
        Assert.IsTrue(excluded);
    }

    [TestMethod]
    [DataRow("FR VFF : AC3 5.1", "French", DisplayName = "Piste VFF")]
    [DataRow("Français [Truefrench] AAC-LC 5.1 6 Canaux [320kbps]", "French", DisplayName = "Piste Truefrench")]
    [DataRow("Canadian", "French", DisplayName = "VFQ marquée Canadian")]
    [DataRow("ENG-AC3-5.1-448Kbps  Groupe-GazetteTeam", "", DisplayName = "Nom de groupe de release")]
    [DataRow("Ad.Exemple.2019.MULTI.VFF.1080p", "English", DisplayName = "Nom de release commençant par Ad")]
    [DataRow("ADN AC3 5.1", "French", DisplayName = "Mot contenant AD")]
    [DataRow(null, null, DisplayName = "Champs vides")]
    public void IsExcluded_NormalTrack_ReturnsFalse(string? title, string? language)
    {
        //Act
        var excluded = AudioTrackExclusionRules.IsExcluded(title, language);

        //Assert
        Assert.IsFalse(excluded);
    }
}
