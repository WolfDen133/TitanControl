using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Markup.Xaml;
using CommunityToolkit.Mvvm.Input;

namespace TitanControl.Views.Controls;

[PseudoClasses(":selected")]
public partial class TabButton : UserControl, ISelectable
{
    public static readonly StyledProperty<string?> IconProperty =
       AvaloniaProperty.Register<TabButton, string?>(nameof(Icon), null);

    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<TabButton, string?>(nameof(Text), "Button");

    public static readonly StyledProperty<bool> TextVisibleProperty =
        AvaloniaProperty.Register<TabButton, bool>(nameof(TextVisible), true);

    public static readonly StyledProperty<object?> CommandParameterProperty =
        AvaloniaProperty.Register<TabButton, object?>(nameof(CommandParameter), null);

    public static readonly StyledProperty<IRelayCommand?> CommandProperty =
      AvaloniaProperty.Register<TabButton, IRelayCommand?>(nameof(Command), null);

    public static readonly StyledProperty<string?> RightContentProperty =
        AvaloniaProperty.Register<TabButton, string?>(nameof(RightContent), null);

    public static readonly StyledProperty<bool> IsSelectedProperty =
        AvaloniaProperty.Register<TabButton, bool>(nameof(IsSelected), false);

    public string? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public bool TextVisible
    {
        get => GetValue(TextVisibleProperty);
        set => SetValue(TextVisibleProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    public IRelayCommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public string? RightContent
    {
        get => GetValue(RightContentProperty);
        set => SetValue(RightContentProperty, value);
    }

    public bool IsSelected
    {
        get => GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    public TabButton()
    {
        InitializeComponent();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsSelectedProperty)
            PseudoClasses.Set(":selected", IsSelected);
    }
}