using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using TitanControl.ViewModels.Page.Options.Category;

namespace TitanControl.Converters.Page
{
    public class OptionCategoryToIconConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not OptionCategories category)
                return BindingOperations.DoNothing;

            return category switch
            {
                OptionCategories.Handle => "/Assets/Icons/bolt.svg",
                OptionCategories.Appearance => "/Assets/Icons/palette.svg",
                OptionCategories.Interaction => "/Assets/Icons/mouse.svg",
                OptionCategories.Workspace => "/Assets/Icons/group.svg",
                _ => "/Assets/Icons/question-circle.svg"
            };
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return new Avalonia.Data.BindingNotification(value);
        }
    }
}
