using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.ViewModels.Page.Options.Property.Control;
using HandleInformation = TitanControl.WebAPI.Data.Model.Handle;

namespace TitanControl.ViewModels.Page.Options.Property.Editor.Handle
{
    public class HandleEditorModel(PropertyEditorContext context)
        : PropertyEditorModel(context)
    {

        public HandleInformation? Handle
        {
            get => Context.Editing.HandleInformation;
            set => Context.Editing.HandleInformation = value;
        }
    }
}
