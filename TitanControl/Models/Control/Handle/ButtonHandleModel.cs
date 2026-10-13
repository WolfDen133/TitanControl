using System.Text.Json.Serialization;
using TitanControl.Services.Session;
using TitanControl.ViewModels.Workspace.Controls.Handle;

namespace TitanControl.Models.Control.Handle
{
    public class ButtonHandleModel : HandleModel
    {
        [JsonIgnore]
        public override ControlId ControlId => ControlId.Button;

        public override HandleButtonModel ToInstance()
        {
            return new HandleButtonModel(this);
        }
    }
}
