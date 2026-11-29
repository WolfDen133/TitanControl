using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Models.Control.Handle.Properties;

namespace TitanControl.Models.Control.Handle.Attribute
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class PropertyEditorAttribute : System.Attribute
    {
        public PropertyCategory Category { get; }

        public PropertyTarget Targets { get; }

        public int Order { get; set; }

        public PropertyEditorAttribute(
            PropertyCategory category,
            PropertyTarget targets = PropertyTarget.All)
        {
            Category = category;
            Targets = targets;
        }
    }
}
