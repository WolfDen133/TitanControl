using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Models.Control;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.WebAPI.Data;

namespace TitanControl.ViewModels.Page.Options.Property.Control
{
    public sealed class ButtonPropertyModel : ControlPropertyModel
    {
        public ButtonPropertyModel(HandleControlModel editing) : base(editing) { }
        public ButtonPropertyModel(IEnumerable<HandleControlModel> editing) : base(editing) { }
    }
}
