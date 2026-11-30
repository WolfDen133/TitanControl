using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using AGrid = Avalonia.Controls.Grid;


namespace TitanControl.Views.Controls.Layout;

public class Field : ContentControl
{
    private AGrid? _mainGrid;
    private ContentPresenter? _contentPresenter;

    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<Field, string?>(nameof(Text), null);
    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<Field, string?>(nameof(Description), null);

    public static readonly StyledProperty<bool> RequiredProperty =
        AvaloniaProperty.Register<Field, bool>(nameof(Required), false);

    public static readonly StyledProperty<object?> BeforeContentProperty =
        AvaloniaProperty.Register<Field, object?>(nameof(BeforeContent), null);

    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<Field, Orientation>(nameof(Orientation), Orientation.Vertical);

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public object? BeforeContent
    {
        get => GetValue(BeforeContentProperty);
        set => SetValue(BeforeContentProperty, value);
    }

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public bool Required
    {
        get => GetValue(RequiredProperty);
        set => SetValue(RequiredProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _mainGrid = e.NameScope.Get<AGrid>("PART_MainGrid");

        _contentPresenter = e.NameScope.Get<ContentPresenter>(
            "PART_ContentPresenter");

        UpdateOrientation();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == OrientationProperty)
            UpdateOrientation();
    }

    private void UpdateOrientation()
    {
        if (_mainGrid is null || _contentPresenter is null)
            return;

        bool vertical = Orientation == Orientation.Vertical;

        _mainGrid.RowDefinitions = vertical
            ? new RowDefinitions("Auto,*")
            : new RowDefinitions("*");

        _mainGrid.ColumnDefinitions = vertical
            ? new ColumnDefinitions("*")
            : new ColumnDefinitions("*,Auto");

        AGrid.SetRow(_contentPresenter, vertical ? 1 : 0);
        AGrid.SetColumn(_contentPresenter, vertical ? 0 : 1);

        _mainGrid.RowSpacing = vertical ? 8 : 0;
        _mainGrid.ColumnSpacing = vertical ? 0 : 12;

        _contentPresenter.HorizontalAlignment = vertical
            ? HorizontalAlignment.Stretch
            : HorizontalAlignment.Right;

        _contentPresenter.VerticalAlignment = vertical
            ? VerticalAlignment.Stretch
            : VerticalAlignment.Center;
    }

}