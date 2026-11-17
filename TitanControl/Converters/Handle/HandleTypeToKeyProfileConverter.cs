using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using TitanControl.Models.Control;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.WebAPI.Data;

namespace TitanControl.Converters.Handle
{
    internal class HandleTypeToKeyProfileConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not HandleType type)
                return BindingOperations.DoNothing;


            return Enum.GetValues(typeof(HandleKeyProfile));
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return new Avalonia.Data.BindingNotification(value);
        }
    }
}
