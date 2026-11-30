using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.ViewModels.Page.Options.Property.Editor
{
    public class BooleanEditorModel(PropertyEditorContext context)
        : PropertyEditorModel(context)
    {
        public bool Value
        {
            get => Context.GetValue<bool>();
            set => Context.SetValue(value);
        }
    }
}
