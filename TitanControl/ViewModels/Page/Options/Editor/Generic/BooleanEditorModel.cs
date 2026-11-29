using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.ViewModels.Page.Options.Editor.Generic
{
    public class BooleanEditorModel : ValueEditorModel<bool>
    {
        public override string Name { get; } = string.Empty;
        public override string? Description { get; }

        protected BooleanEditorModel(
            PropertyEditorContext context,
            string name,
            string propertyName,
            Func<bool> setter,
            Action<bool> getter,
            string? description = null) :
            base(context, propertyName, setter, getter)
        {
            Name = name;
            Description = description;
        }
    }
}
