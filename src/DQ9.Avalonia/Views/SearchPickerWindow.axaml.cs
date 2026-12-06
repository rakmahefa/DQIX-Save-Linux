using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using DQ9.Avalonia.ViewModels;

namespace DQ9.Avalonia.Views;

/// <summary>
/// Modal searchable list (WinForms ItemSelectWindow / HandleSelectWindow
/// replacement). All behaviour lives in <see cref="SearchPickerViewModel"/>;
/// this shell only forwards OK / cancel / double-click and exposes the
/// asynchronous <see cref="ShowPickerAsync"/> entry point.
/// <para>UX-09: OK is the default button (Enter confirms), Cancel reacts to
/// Escape, and the search box takes focus when the dialog opens. UX-10: the
/// dialog is resizable with minimum sizes so no list row is clipped.</para>
/// <para>PERF: the window attaches a 200 ms dispatcher debounce to the
/// view-model so a burst of keystrokes filters the cached rows once instead
/// of once per key.</para>
/// </summary>
public partial class SearchPickerWindow : Window
{
    public SearchPickerWindow()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => OnPickerAttached();
        Closed += (_, _) => OnPickerDetached();
    }

    /// <summary>Runs the picker modally and returns the picked engine object,
    /// or null when the user cancels (or picks the empty row for items).</summary>
    public static async Task<object?> ShowPickerAsync(Window owner, SearchPickerViewModel viewModel)
    {
        var window = new SearchPickerWindow { DataContext = viewModel };
        await window.ShowDialog(owner);
        return viewModel.Result;
    }

    /// <summary>UX-09: keyboard users land in the search box, not nowhere.</summary>
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        SearchBox.Focus();
    }

    private void OnPickerAttached()
        => (DataContext as SearchPickerViewModel)?.AttachScheduler(new DispatcherDebouncer());

    private void OnPickerDetached()
        // closing detaches the debounce so no timer outlives the dialog
        => (DataContext as SearchPickerViewModel)?.AttachScheduler(null);

    private void OnOk(object? sender, RoutedEventArgs e) => CloseOk();

    private void OnCancel(object? sender, RoutedEventArgs e) => Close();

    private void OnRowDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (List.SelectedItem is not null)
            CloseOk();
    }

    private void CloseOk()
    {
        (DataContext as SearchPickerViewModel)?.Confirm();
        Close();
    }

    /// <summary>Defers the filtering pass by 200 ms; re-armed on every
    /// keystroke so a typing burst collapses into one pass (changelog target:
    /// debounce 150–250 ms).</summary>
    private sealed class DispatcherDebouncer : IDebounceScheduler, IDisposable
    {
        private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(200) };
        private Action? _pending;

        public DispatcherDebouncer() => _timer.Tick += OnTick;

        private void OnTick(object? sender, EventArgs e)
        {
            _timer.Stop();
            var action = _pending;
            _pending = null;
            action?.Invoke();
        }

        public void Schedule(Action action)
        {
            _pending = action;
            _timer.Stop();
            _timer.Start();
        }

        public void Cancel()
        {
            _timer.Stop();
            _pending = null;
        }

        public void Dispose()
        {
            _timer.Stop();
            _pending = null;
        }
    }
}
