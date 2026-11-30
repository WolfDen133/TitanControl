using Avalonia.Media;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.ViewModels.Page.Options.Property.Editor
{
    public class ColorEditorModel(PropertyEditorContext context)
        : PropertyEditorModel(context)
    {
        public Color Value
        {
            get => Context.GetValue<Color>();
            set => Context.SetValue(value);
        }
    }
}
