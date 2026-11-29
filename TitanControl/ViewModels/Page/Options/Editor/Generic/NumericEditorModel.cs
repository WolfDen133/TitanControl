using Microsoft.Win32.SafeHandles;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.ViewModels.Page.Options.Editor.Generic
{
    public class NumericEditorModel
        : ValueEditorModel<double>
    {
        public override string Name { get; }
        public override string? Description { get; }

        public virtual double Minimum { get; }
        public virtual double Maximum { get; }
        public virtual double Increment { get; }
        public virtual string? Unit { get; }

        protected NumericEditorModel(
            PropertyEditorContext context,
            string name,
            string propertyName,
            Func<double> getter,
            Action<double> setter,
            double minimum = 0,
            double maximum = 100,
            double increment = 1,
            string? unit = null,
            string? description = null)
            : base(context, propertyName, getter, setter)
        {
            Name = name;
            Description = description;
            Minimum = minimum;
            Maximum = maximum;
            Increment = increment;
            Unit = unit;
        }
    }
}
