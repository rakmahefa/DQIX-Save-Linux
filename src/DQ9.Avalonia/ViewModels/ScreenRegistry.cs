using System;
using System.Collections.Generic;
using DQ9.Avalonia.ViewModels.Screens;

namespace DQ9.Avalonia.ViewModels;

/// <summary>
/// Owns the P4 business screens, exposes them for the TabControl and
/// re-broadcasts engine refreshes to the screens.
/// <para>
/// PERF: the visible screen is tracked through <see cref="ActiveIndex"/>
/// (bound to the TabControl). Undo / redo / block changes refresh only the
/// visible screen (<see cref="RefreshActive"/>); the hidden screens are
/// marked stale and re-read at their next activation instead of refreshing
/// all 12 screens every time.
/// </para>
/// </summary>
public sealed class ScreenRegistry : ObservableObject
{
    private int _activeIndex;

    public ScreenRegistry()
    {
        General = new GeneralScreenViewModel();
        Characters = new CharactersScreenViewModel();
        Items = new ItemsScreenViewModel();
        Quests = new QuestsScreenViewModel();
        Titles = new TitlesScreenViewModel();
        Monsters = new MonstersScreenViewModel();
        Flags = new FlagsScreenViewModel();
        Collections = new CollectionsScreenViewModel();
        Inn = new InnScreenViewModel();
        Wifi = new WifiScreenViewModel();
        TreasureMaps = new TreasureMapsScreenViewModel();
        Search = new SearchScreenViewModel();
        Screens = new List<EditorScreenViewModel>
        {
            General,
            Characters,
            Items,
            Quests,
            Titles,
            Monsters,
            Flags,
            Collections,
            Inn,
            Wifi,
            TreasureMaps,
            Search,
        };
    }

    public GeneralScreenViewModel General { get; }
    public CharactersScreenViewModel Characters { get; }
    public ItemsScreenViewModel Items { get; }
    public QuestsScreenViewModel Quests { get; }
    public TitlesScreenViewModel Titles { get; }
    public MonstersScreenViewModel Monsters { get; }
    public FlagsScreenViewModel Flags { get; }
    public CollectionsScreenViewModel Collections { get; }
    public InnScreenViewModel Inn { get; }
    public WifiScreenViewModel Wifi { get; }
    public TreasureMapsScreenViewModel TreasureMaps { get; }
    public SearchScreenViewModel Search { get; }

    public IReadOnlyList<EditorScreenViewModel> Screens { get; }

    /// <summary>Index of the visible screen, bound two-way to the TabControl.
    /// Setting it activates that screen, refreshing it first when it went
    /// stale while hidden.</summary>
    public int ActiveIndex
    {
        get => _activeIndex;
        set => SetActive(value);
    }

    /// <summary>Activates a screen; a screen that went stale while hidden is
    /// re-read here (its visible values must catch up with the engine).</summary>
    public void SetActive(int index)
    {
        if (index < 0 || index >= Screens.Count || index == _activeIndex)
            return;
        _activeIndex = index;
        Raise(nameof(ActiveIndex));
        if (Screens[index].IsStale)
            Screens[index].Refresh();
    }

    /// <summary>Refreshes every screen (file open: every screen must load).</summary>
    public void RefreshAll()
    {
        foreach (var screen in Screens)
            screen.Refresh();
    }

    /// <summary>PERF: refreshes only the visible screen after undo / redo /
    /// block changes; hidden screens are marked stale and refreshed at
    /// their next activation instead of all 12 at once.</summary>
    public void RefreshActive()
    {
        var active = Math.Clamp(_activeIndex, 0, Screens.Count - 1);
        foreach (var screen in Screens)
            screen.IsStale = screen != Screens[active];
        Screens[active].Refresh();
    }
}
