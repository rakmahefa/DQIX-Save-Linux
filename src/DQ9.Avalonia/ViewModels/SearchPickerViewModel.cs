using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.RegularExpressions;
using DQ9_Cheat.GameData;

namespace DQ9.Avalonia.ViewModels;

/// <summary>One selectable row of a search picker. <see cref="Value"/> is the
/// engine object to write back (item, job, title…) or null for the empty row.
/// <see cref="SearchText"/> is the text the incremental filter matches
/// against; null keeps the row always visible (the "(Empty)" pseudo row).</summary>
public sealed class PickerRow
{
    public PickerRow(string display, object? value, string? searchText = null)
    {
        Display = display;
        Value = value;
        SearchText = searchText;
    }

    public string Display { get; }

    public object? Value { get; }

    /// <summary>Text the incremental filter matches against; null means the
    /// row is exempt from filtering (always visible).</summary>
    public string? SearchText { get; }

    public override string ToString() => Display;
}

/// <summary>
/// Pluggable keystroke debounce for <see cref="SearchPickerViewModel"/>: the
/// UI (search box) schedules the filter through it so a burst of keystrokes
/// collapses into one filtering pass after ~200 ms. Test harnesses attach a
/// manual scheduler (or none, for immediate filtering).
/// </summary>
public interface IDebounceScheduler
{
    /// <summary>Schedules (or re-arms) the deferred action.</summary>
    void Schedule(Action action);

    /// <summary>Drops the pending action (new keystroke or detach).</summary>
    void Cancel();
}

/// <summary>
/// Searchable modal list shared by the item and handle pickers (WinForms
/// <c>ItemSelectWindow</c> / <c>HandleSelectWindow</c> parity): a type selector
/// (when several contexts exist), a case-insensitive regular-expression search
/// box and a result list. The Avalonia window is a thin shell around this
/// class so the filtering and selection logic is unit-testable headlessly.
/// <para>
/// PERF: the full row list of the current type is built once and cached
/// (<c>_allRows</c>); the search box then filters those existing rows
/// incrementally (remove / re-insert only the rows that changed) instead of
/// clearing and re-adding ~1,180 rows on every keystroke. The UI can attach an
/// <see cref="IDebounceScheduler"/> to defer the pass by ~200 ms while typing.
/// </para>
/// </summary>
public sealed class SearchPickerViewModel : ObservableObject
{
    private readonly Func<IReadOnlyList<PickerRow>>[] _builders;
    private string _search = "";
    private int _selectedTypeIndex;
    private PickerRow? _selectedRow;
    private bool _confirmed;
    private IReadOnlyList<PickerRow> _allRows = Array.Empty<PickerRow>();
    private IDebounceScheduler? _scheduler;

    public SearchPickerViewModel(string title,
        IReadOnlyList<(string Label, Func<IReadOnlyList<PickerRow>> Build)> types)
    {
        Title = title;
        Types = types.Select(t => t.Label).ToArray();
        _builders = types.Select(t => t.Build).ToArray();
        TypeSelectorVisible = Types.Length > 1;
        Rebuild();
    }

    public string Title { get; }

    public string[] Types { get; }

    public bool TypeSelectorVisible { get; }

    /// <summary>Attaches a keystroke debounce (UI); null filters immediately.</summary>
    public void AttachScheduler(IDebounceScheduler? scheduler)
    {
        _scheduler?.Cancel();
        if (_scheduler is IDisposable disposable)
            disposable.Dispose();
        _scheduler = scheduler;
    }

    public string Search
    {
        get => _search;
        set
        {
            if (!Set(ref _search, value))
                return;
            if (_scheduler is { } scheduler)
            {
                // collapse a typing burst into one filtering pass
                scheduler.Cancel();
                scheduler.Schedule(ApplyFilter);
            }
            else
            {
                ApplyFilter();
            }
        }
    }

    public int SelectedTypeIndex
    {
        get => _selectedTypeIndex;
        set { if (Set(ref _selectedTypeIndex, value)) Rebuild(); }
    }

    public ObservableCollection<PickerRow> Rows { get; } = new();

    public PickerRow? SelectedRow
    {
        get => _selectedRow;
        set { if (Set(ref _selectedRow, value)) Raise(nameof(ConfirmEnabled)); }
    }

    public bool ConfirmEnabled => SelectedRow != null;

    /// <summary>True after <see cref="Confirm"/> ran with a valid selection.</summary>
    public bool Confirmed => _confirmed;

    /// <summary>The picked engine object, or null for the empty row / cancel.</summary>
    public object? Result => _confirmed ? SelectedRow?.Value : null;

    /// <summary>Rebuilds the cached full row list of the current type from
    /// the builders, then applies the current search. UX-09: the preselection
    /// skips the “(Empty — clears slot)” row so a stray Enter / OK cannot
    /// wipe the slot; the first real row is selected instead.</summary>
    public void Rebuild()
    {
        _allRows = _builders[Math.Clamp(_selectedTypeIndex, 0, _builders.Length - 1)]();
        Rows.Clear();
        foreach (var row in _allRows)
            Rows.Add(row);
        ApplyFilter();
    }

    /// <summary>Filters the cached rows into <see cref="Rows"/> incrementally:
    /// only the rows that appeared / disappeared are added / removed, so the
    /// list control recycles the surviving rows instead of rebuilding them.</summary>
    private void ApplyFilter()
    {
        var search = _search ?? "";

        // drop the rows that no longer match (reverse order keeps indices valid)
        for (var i = Rows.Count - 1; i >= 0; --i)
            if (!IsVisible(Rows[i], search))
                Rows.RemoveAt(i);

        // re-insert the rows that (re)appeared at their natural position
        var existing = new HashSet<PickerRow>(Rows);
        var insertAt = 0;
        foreach (var row in _allRows)
        {
            if (!IsVisible(row, search))
                continue;
            if (insertAt < Rows.Count && ReferenceEquals(Rows[insertAt], row))
            {
                insertAt++;
                continue;
            }
            if (!existing.Contains(row))
            {
                Rows.Insert(insertAt, row);
                existing.Add(row);
            }
            insertAt++;
        }

        // same preselection rule as the original rebuild: first real row
        SelectedRow = Rows.FirstOrDefault(r => r.Value != null) ?? Rows.FirstOrDefault();
        Raise(nameof(ConfirmEnabled));
    }

    private static bool IsVisible(PickerRow row, string search)
        => row.SearchText == null || Matches(row.SearchText, search);

    public void Confirm()
    {
        if (SelectedRow != null)
            _confirmed = true;
    }

    /// <summary>Case-insensitive regex like the WinForms clients; an invalid
    /// pattern falls back to a plain case-insensitive substring match.</summary>
    public static bool Matches(string input, string search)
    {
        if (string.IsNullOrEmpty(search))
            return true;
        Regex regex;
        try
        {
            regex = new Regex(search, RegexOptions.IgnoreCase);
        }
        catch (ArgumentException)
        {
            return input.Contains(search, StringComparison.OrdinalIgnoreCase);
        }
        return regex.IsMatch(input);
    }

    /// <summary>Picker for the item contexts of the WinForms ItemSelectWindow.
    /// The first row is the "(Empty)" entry that clears the slot.</summary>
    public static SearchPickerViewModel ForItemTypes(IReadOnlyList<(ItemType Type, string Label)> types)
    {
        return new SearchPickerViewModel("Select item", types
            .Select(t => (t.Label, (Func<IReadOnlyList<PickerRow>>)(() => BuildItemRows(t.Type))))
            .ToArray());
    }

    /// <summary>Picker for the profile handle of the WinForms HandleSelectWindow:
    /// occupations plus accolades (titles) filtered by the profile sex.</summary>
    public static SearchPickerViewModel ForHandle(byte sex)
    {
        return new SearchPickerViewModel("Select profile title",
            new (string, Func<IReadOnlyList<PickerRow>>)[]
            {
                ("Occupations", () => BuildJobRows()),
                ("Accolades", () => BuildTitleRows(sex)),
            });
    }

    private static IReadOnlyList<PickerRow> BuildItemRows(ItemType type)
    {
        // UX-09: the pseudo row says what it does — one stray click no longer
        // silently clears the slot. It stays visible through any search.
        var rows = new List<PickerRow> { new("(Empty — clears slot)", null) };
        // the full table is cached once; the incremental filter reuses rows
        foreach (var item in ItemDataList.GetList(type, null))
            rows.Add(new PickerRow(item.Name, item, item.Name));
        return rows;
    }

    private static IReadOnlyList<PickerRow> BuildJobRows()
    {
        var rows = new List<PickerRow>();
        foreach (var job in ProfileJobList.List)
        {
            // UX-23: the engine pseudo-entry (index 700–799 = “keep current”)
            // must not look like one of the 59 real occupations. Filtering
            // matches the engine name, exactly like the original client.
            rows.Add(job.Index >= 700 && job.Index < 800
                ? new PickerRow("(Keep current vocation)", job, job.Name)
                : new PickerRow(job.Name, job, job.Name));
        }
        return rows;
    }

    private static IReadOnlyList<PickerRow> BuildTitleRows(byte sex)
    {
        var rows = new List<PickerRow>();
        foreach (var title in TitleDataList.List)
        {
            var name = sex == 0 ? title.MaleTitleName : title.LadyTitleName;
            if (!string.IsNullOrEmpty(name))
                rows.Add(new PickerRow(name, title, name));
        }
        return rows;
    }
}
