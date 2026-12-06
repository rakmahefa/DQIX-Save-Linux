using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using DQ9.Avalonia.ViewModels.Screens;

namespace DQ9.Avalonia.Views.Screens;

public partial class SearchScreen : UserControl
{
    public SearchScreen() => InitializeComponent();

    /// <summary>PERF: the search database (393,216 entries + a 4.7 MB buffer)
    /// is built lazily — once, in a background task — the first time this tab
    /// becomes visible, instead of on every file-open refresh.</summary>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (DataContext is SearchScreenViewModel vm)
            vm.EnsureServiceAsync();
    }

    private void OnGenerate(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SearchScreenViewModel vm)
            vm.GenerateCacheAsync();
    }

    private void OnCancel(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SearchScreenViewModel vm)
            vm.CancelGeneration();
    }

    private void OnReload(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SearchScreenViewModel vm)
            vm.LoadOrPrepareService();
    }

    private void OnSearch(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SearchScreenViewModel vm)
            vm.Search();
    }
}
