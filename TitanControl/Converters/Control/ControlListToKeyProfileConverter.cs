using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia.Data;
using Avalonia.Data.Converters;
using TitanControl.ViewModels.Workspace.Controls.Handle;

namespace TitanControl.Converters.Control
{
    public class ControlListToKeyProfileConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not IEnumerable<IHandleControl> controls)
                return BindingOperations.DoNothing;

            if (!controls.Any())
                return new Avalonia.Data.BindingNotification("None");

            if (controls.Count() == 1)
                return new Avalonia.Data.BindingNotification(controls.First().ControlId.ToString());

            return new Avalonia.Data.BindingNotification("Multiple");
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return new Avalonia.Data.BindingNotification(value);
        }
    }
}
