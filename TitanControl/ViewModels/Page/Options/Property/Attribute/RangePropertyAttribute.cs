using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.ViewModels.Page.Options.Property.Attribute
{
    public sealed class RangePropertyAttribute(string name) : NumericPropertyAttribute(name)
    {
        public bool IncrementSnap { get; set; } = false;
    }
}
