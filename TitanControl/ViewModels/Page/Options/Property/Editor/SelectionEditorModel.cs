using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.ViewModels.Page.Options.Property.Editor
{
    public class SelectionEditorModel(PropertyEditorContext context)
        : PropertyEditorModel(context)
    {
        public IEnumerable Options
        {
            get
            {
                if (Context.Attribute.OptionsProperty is { } name)
                {
                    return Context.GetProperty(name) as IEnumerable
                        ?? Array.Empty<object>();
                }

                if (Context.Property.PropertyType.IsEnum)
                {
                    return Enum.GetValues(
                        Context.Property.PropertyType);
                }

                return Array.Empty<object>();
            }
        }

        public object? Value
        {
            get => Context.Value;
            set
            {
                if (value is not null &&
                    Options.Cast<object>().Contains(value))
                {
                    Context.Value = value;
                }
            }
        }
    }
}
