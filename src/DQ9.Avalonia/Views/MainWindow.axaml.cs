using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using DQ9_Cheat.DataManager;
using DQ9.Avalonia.ViewModels;

namespace DQ9.Avalonia.Views;

public partial class MainWindow : Window
{
    private const string ChoiceSave = "save";
    private const string ChoiceDiscard = "discard";
    private const string ChoiceCancel = "cancel";

    private readonly MainViewModel _viewModel;
    private bool _closeConfirmed;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainViewModel(PickOpenFileAsync, PickSaveFileAsync, ConfirmDiscardEditsAsync);
        _viewModel.ExitRequested += () => Close();
        // Keep the hosted shell in sync with the window data context: the
        // smoke harness replaces DataContext after construction.
        DataContextChanged += (_, _) => Root.DataContext = DataContext;
        // The hosted MainView must get its own (local) DataContext, like the
        // browser head does with MainView directly. A window-level
        // DataContext set in the constructor is only inherited silently and
        // never raises DataContextChanged on the shell, so the compiled
        // bindings of MainView.axaml (open button, menu commands, block
        // radios, status bar) stay at their default values: the open button
        // renders :disabled and every menu command is grayed out.
        Root.DataContext = _viewModel;
        DataContext = _viewModel;
    }

    private async Task<string?> PickOpenFileAsync()
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Open DQ9 save file",
                AllowMultiple = false,
                FileTypeFilter = [new FilePickerFileType("All files") { Patterns = ["*"] }]
            });
            return files.Count > 0 ? files[0].Path.LocalPath : null;
        }
        catch (Exception ex)
        {
            // Minimal sessions (no xdg-desktop-portal, no GTK fallback)
            // must not turn the Open button into a dead end: fall back to a
            // simple path-entry dialog.
            return await PickPathManuallyAsync(isSave: false, ex);
        }
    }

    private async Task<string?> PickSaveFileAsync()
    {
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Save DQ9 save file",
                DefaultExtension = "sav"
            });
            return file?.Path.LocalPath;
        }
        catch (Exception ex)
        {
            return await PickPathManuallyAsync(isSave: true, ex);
        }
    }

    /// <summary>Plan B when the platform picker cannot open at all: the
    /// user types the path by hand, so the editor stays usable.</summary>
    private async Task<string?> PickPathManuallyAsync(bool isSave, Exception failure)
    {
        var verb = isSave ? "save" : "open";
        return await PathEntryDialog.ShowAsync(this,
            $"Enter a file path to {verb}",
            "The system file picker could not be opened ("
            + failure.GetType().Name + ": " + failure.Message
            + "). Enter the full path of the save file instead.",
            isSave ? "Save" : "Open",
            "full path, e.g. /home/user/dq9.sav");
    }

    /// <summary>UX-04: the VM raises this before replacing an open save; the
    /// window decides through the Save / Discard / Cancel dialog.</summary>
    private async Task<bool> ConfirmDiscardEditsAsync()
    {
        var result = await ShowUnsavedChangesDialog();
        if (result == ChoiceSave)
        {
            _viewModel.Save();
            return true;
        }
        return result == ChoiceDiscard;
    }

    /// <summary>UX-04: closing (and Ctrl+Q) with unsaved edits asks first —
    /// Cancel aborts the close, Save writes and continues.</summary>
    protected override async void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (_closeConfirmed || !SaveDataManager.Instance.UndoRedoMgr.EditFlag)
            return;
        e.Cancel = true;
        var result = await ShowUnsavedChangesDialog();
        if (result is null or ChoiceCancel)
            return;
        if (result == ChoiceSave)
            _viewModel.Save();
        _closeConfirmed = true;
        Close();
    }

    /// <summary>Returns the dialog choice; null when Cancel / closed.</summary>
    private async Task<string?> ShowUnsavedChangesDialog()
    {
        var result = await TaskDialog.ShowAsync(this,
            "Unsaved changes",
            "The open save has edits that are not written to disk. Save them before continuing?",
            new TaskDialog.Choice("Save", ChoiceSave, isDefault: true),
            new TaskDialog.Choice("Discard", ChoiceDiscard, danger: true),
            new TaskDialog.Choice("Cancel", ChoiceCancel, isCancel: true));
        return result as string;
    }
}
