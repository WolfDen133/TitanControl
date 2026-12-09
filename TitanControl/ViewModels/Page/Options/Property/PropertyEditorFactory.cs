using Avalonia.Media;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Logging;
using TitanControl.ViewModels.Page.Options.Category;
using TitanControl.ViewModels.Page.Options.Property.Editor;
using TitanControl.ViewModels.Page.Options.Property.Attribute;

namespace TitanControl.ViewModels.Page.Options.Property
{
    public class PropertyEditorFactory
    {
        public IReadOnlyList<PropertyEditorModel> CreateEditors(BaseCategoryModel category)
        {
            var editors = new List<PropertyEditorModel>();

            var properties = category.GetType()
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Select(property => new
                {
                    Property = property,
                    Attribute = property.GetCustomAttribute<PropertyAttribute>()
                })
                .Where(item =>
                    item.Attribute is not null &&
                    item.Property.GetIndexParameters().Length == 0)
                .OrderBy(item => item.Attribute!.Order);

            try
            {
                foreach (var item in properties)
                {
                    var attribute = item.Attribute!;

                    if (attribute.ControlTypes.Length > 0 &&
                        !category.Editing.Controls.Any(c => attribute.ControlTypes.Contains(c.ControlId)))
                        continue;

                    var context = new PropertyEditorContext(category, item.Property, attribute);

                    editors.Add(CreateEditor(context));
                }

                return editors;
            } catch (Exception e)
            {
                Log.Error(e, $"Could not generate editors for category '{category}'", "PropertyEditorFactory");

                foreach (var editor in editors)
                {
                    editor.Dispose();
                }

                throw;
            }
        }

        private PropertyEditorModel CreateEditor(PropertyEditorContext context)
        {
            if (context.Attribute.CustomEditor is { } custom)
            {
                if (!typeof(PropertyEditorModel).IsAssignableFrom(custom) ||
                    custom.IsAbstract)
                {
                    throw new InvalidOperationException(
                        $"Invalid custom editor: {custom.Name}");
                }

                return (PropertyEditorModel)
                    Activator.CreateInstance(custom, context)!;
            }

            if (context.Property.GetMethod?.IsPublic != true ||
                context.Property.SetMethod?.IsPublic != true)
            {
                throw new InvalidOperationException(
                    $"{context.Property.Name} must be readable and writable.");
            }

            var type = context.Attribute.Editor;

            if (type == PropertyEditorType.Auto)
                type = IdentifyEditor(context.Property.PropertyType);

            return type switch
            {
                PropertyEditorType.Bool      => new BooleanEditorModel(context),
                PropertyEditorType.Numeric   => new NumericEditorModel(context),
                PropertyEditorType.Range     => new RangeEditorModel(context),
                PropertyEditorType.Text      => new TextEditorModel(context),
                PropertyEditorType.Color     => new ColorEditorModel(context),
                PropertyEditorType.Selection => new SelectionEditorModel(context),
                PropertyEditorType.Enum      => new EnumEditorModel(context),

                _ => throw new NotSupportedException(
                    $"Unsupported editor: {type}")
            };
        }

        private static PropertyEditorType IdentifyEditor(Type type)
        {
            if (type == typeof(bool))
                return PropertyEditorType.Bool;

            if (type == typeof(double))
                return PropertyEditorType.Numeric;

            if (type == typeof(string))
                return PropertyEditorType.Text;

            if (type == typeof(Color))
                return PropertyEditorType.Color;

            if (type.IsEnum)
                return PropertyEditorType.Enum;

            throw new NotSupportedException(
                $"Unsupported property type: {type.Name}");
        }
    }
}
