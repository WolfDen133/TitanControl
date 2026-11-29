using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.ViewModels.Page.Options.Editor.Generic
{
    public abstract class TextEditorModel
        : ValueEditorModel<string?>
    {
        public virtual string? Watermark => null;

        protected TextEditorModel(
            PropertyEditorContext context,
            string propertyName,
            Func<string?> getter,
            Action<string?> setter)
            : base(context, propertyName, getter, setter)
        {
        }
    }
}
