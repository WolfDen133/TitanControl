using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.ViewModels.Page.Options.Property.Editor
{
    public class TextEditorModel(PropertyEditorContext context)
        : PropertyEditorModel(context)
    {

        public string? Value
        {
            get => Context.GetValue<string?>();
            set => Context.SetValue(value);
        }
    }
}
