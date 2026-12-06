using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using TitanControl.Views.Windows;
using TitanControl.WebAPI;

namespace TitanControl.Diagnostics;

public static class DiagnosticsShortcut
{
    // Install once, on the UI thread. F10 is scoped to the owner and diagnostics windows.
    public static void Install(Window owner, Func<Titan?> getApi)
    {
        DiagnosticsWindow? window = null;
        static bool IsF10(KeyEventArgs e) => e.Key == Key.F10 && e.KeyModifiers == KeyModifiers.None;
        static void SuppressDown(object? sender, KeyEventArgs e) { if (IsF10(e)) e.Handled = true; }
        owner.AddHandler(InputElement.KeyDownEvent, SuppressDown, RoutingStrategies.Tunnel, true);
        owner.AddHandler(InputElement.KeyUpEvent, (_, e) =>
        {
            if (!IsF10(e)) return;
            e.Handled = true;
            if (window is not null) { window.Activate(); return; }
            var next = new DiagnosticsWindow(getApi);
            window = next;
            next.AddHandler(InputElement.KeyDownEvent, SuppressDown, RoutingStrategies.Tunnel, true);
            next.AddHandler(InputElement.KeyUpEvent, (_, args) =>
            {
                if (!IsF10(args)) return;
                args.Handled = true;
                next.Close();
            }, RoutingStrategies.Tunnel, true);
            next.Closed += (_, _) => window = null;
            next.Show(owner);
        }, RoutingStrategies.Tunnel, true);
        owner.Closed += (_, _) => window?.Close();
    }
}
