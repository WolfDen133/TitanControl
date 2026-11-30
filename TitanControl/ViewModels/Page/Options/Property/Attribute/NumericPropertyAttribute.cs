using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.ViewModels.Page.Options.Property.Attribute
{
    public class NumericPropertyAttribute(string name) : PropertyAttribute(name)
    {
        public double Minimum { get; set; }
        public double Maximum { get; set; }
        public double Increment { get; set; }
        public string? Unit { get; set; }
    }
}
