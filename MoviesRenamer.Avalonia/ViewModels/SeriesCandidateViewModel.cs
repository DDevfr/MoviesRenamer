using MoviesRenamer.Core;

namespace MoviesRenamer.Avalonia.ViewModels;

/// <summary>Série proposée à la place de celle retenue pour un groupe de fichiers.</summary>
public record SeriesCandidateViewModel(SeriesGroup Group, int Index)
{
    private SeriesInformation Series => Group.Candidates[Index];

    public string DisplayText => Series.Year == 0 ? $"{Series.Title}" : $"{Series.Title} ({Series.Year})";
    public bool IsSelected => Index == Group.SelectedIndex;
}

/// <summary>Séries proposées pour un nom cherché : la liste déposée peut mélanger plusieurs séries.</summary>
public record SeriesCandidateGroupViewModel(string SearchedName, IReadOnlyList<SeriesCandidateViewModel> Candidates);
