using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using CommunityToolkit.Mvvm.Input;
using Humanizer.Localisation;
using System.Threading.Tasks;
using TitanControl.Logging;
using Tmds.DBus.Protocol;

namespace TitanControl.Views;

public partial class TextDialogWindow : ModalDialogWindow
{
    public static readonly StyledProperty<string?> ValueProperty =
        AvaloniaProperty.Register<TextDialogWindow, string?>(nameof(Value));

    public TextDialogWindow() : base()
    {
        InitializeComponent();
    }

    public string? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public async Task<string?> ShowText(string title, string message)
    {
        IsModal = true;
        Text = message;
        Title = "TitanControl - " + title;
        Heading = title;

        var result = await ShowDialog<bool>(ParentWindow);

        Log.Debug($"{result}");

        return result ? Value : null;
    }
}