using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TitanControl.ViewModels.Page.Options.Category;
using TitanControl.ViewModels.Page.Options.Property.Attribute;
using TitanControl.ViewModels.Page.Options.Property.Control;

namespace TitanControl.ViewModels.Page.Options.Property
{
    public sealed class PropertyEditorContext
    {
        public BaseCategoryModel Category { get; }
        public PropertyInfo Property { get; }
        public PropertyAttribute Attribute { get; }
        public ControlPropertyModel Editing =>
            Category.Editing;

        public PropertyEditorContext(
            BaseCategoryModel category,
            PropertyInfo property,
            PropertyAttribute attribute)
        {
            Category = category;
            Property = property;
            Attribute = attribute;
        }

        public object? Value
        {
            get => Property.GetValue(Category);
            set => Property.SetValue(Category, value);
        }

        public T GetValue<T>()
        {
            return (T)Value!;
        }

        public void SetValue<T>(T value)
        {
            Value = value;
        }

        public object? GetProperty(string? name)
        {
            if (string.IsNullOrEmpty(name))
                return null;

            var property = Category.GetType().GetProperty(name)
                ?? throw new InvalidOperationException($"Category property '{name}' was not found");

            return property.GetValue(Category);
        }

    }
}
