using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Models.Control;

namespace TitanControl.ViewModels.Page.Options.Property.Attribute
{
    [AttributeUsage(AttributeTargets.Property)]
    public class PropertyAttribute : System.Attribute
    {
        public string Name { get; }
        public string? Description { get; set; }
        public PropertyEditorType Editor { get; set; } = PropertyEditorType.Auto;
        public ControlId[] ControlTypes { get; set; } = [];

        public Type? CustomEditor { get; set; }
        public string? OptionsProperty { get; set; }
        public string? EnabledProperty { get; set; }
        public string? VisibleProperty { get; set; }
        public int Order { get; set; }

        public PropertyAttribute(string name)
        {
            Name = name;
        }
    }
}
