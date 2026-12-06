using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.VisualTree;

namespace DQ9.Avalonia.Views;

/// <summary>
/// Page-cache building block: hosts one business screen view and materializes
/// it from <see cref="ViewTemplate"/> the first time it becomes visible, then
/// keeps the built control alive for the whole session.
/// </summary>
/// <remarks>
/// The control is used as the explicit <c>Content</c> of a <see cref="TabItem"/>.
/// Avalonia's TabControl re-parents — instead of rebuilding — a Control content
/// whenever its tab is re-selected, so a once-built screen is never
/// re-instantiated: revisiting a tab costs a layout pass, not a full
/// XAML + bindings + layout rebuild (99 ms native, 1-2 s WebAssembly per
/// revisit, as measured in the changelog investigation).
/// </remarks>
public sealed class LazyView : Decorator
{
    public static readonly StyledProperty<object?> PageProperty =
        AvaloniaProperty.Register<LazyView, object?>(nameof(Page));

    public static readonly StyledProperty<IDataTemplate?> ViewTemplateProperty =
        AvaloniaProperty.Register<LazyView, IDataTemplate?>(nameof(ViewTemplate));

    /// <summary>The screen view-model the template is instantiated with.</summary>
    public object? Page
    {
        get => GetValue(PageProperty);
        set => SetValue(PageProperty, value);
    }

    /// <summary>Template that builds the hosted screen view once.</summary>
    public IDataTemplate? ViewTemplate
    {
        get => GetValue(ViewTemplateProperty);
        set => SetValue(ViewTemplateProperty, value);
    }

    /// <summary>True once the screen view has been materialized and cached.</summary>
    public bool IsMaterialized => Child != null;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        // An unselected tab's content lives only in the logical tree; the
        // visual attach happens exactly when the tab becomes visible.
        Materialize();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        // The Page / ViewTemplate bindings may resolve after the first visual
        // attach; build as soon as both inputs are available. Guarded by the
        // visual root so unselected tabs stay unmaterialized.
        if ((change.Property == PageProperty || change.Property == ViewTemplateProperty)
            && VisualRoot != null)
        {
            Materialize();
        }
    }

    private void Materialize()
    {
        if (Child != null)
            return; // page cache hit: the view stays alive and is reused
        if (Page is not { } page || ViewTemplate is not { } template || !template.Match(page))
            return;
        if (template.Build(page) is not { } view)
            return;
        view.DataContext = page;
        Child = view;
    }
}
