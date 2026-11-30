using Microsoft.Win32.SafeHandles;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.ViewModels.Page.Options.Property.Attribute;

namespace TitanControl.ViewModels.Page.Options.Property.Editor
{
    public class RangeEditorModel(PropertyEditorContext context)
        : PropertyEditorModel(context)
    {

        public double Value
        {
            get => Context.GetValue<double>();
            set => Context.SetValue(value);
        }

        public double Minimum => ((NumericPropertyAttribute)Context.Attribute).Minimum;
        public double Maximum => ((NumericPropertyAttribute)Context.Attribute).Maximum;
        public double Increment => ((NumericPropertyAttribute)Context.Attribute).Increment;
        public string? Unit => ((NumericPropertyAttribute)Context.Attribute).Unit;

        public bool IncrementSnap
        {
            get => ((RangePropertyAttribute)Context.Attribute).IncrementSnap;
            set => ((RangePropertyAttribute)Context.Attribute).IncrementSnap = value;
        }
    }
}
