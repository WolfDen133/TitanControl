using System.Text.Json.Serialization;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.Services.Session;
using TitanControl.ViewModels.Workspace.Controls.Handle;

namespace TitanControl.Models.Control.Handle
{
    public class ButtonModel : HandleModel
    {
        [JsonIgnore]
        public override ControlId ControlId => ControlId.Button;

        [JsonIgnore]
        public ButtonProperties ButtonProperties { get; } = new();

        public override IHandleProperties Properties => (IHandleProperties)ButtonProperties;

        public override HandleButtonModel ToInstance()
        {
            return new HandleButtonModel(this);
        }

        public override ButtonModel Copy()
        {
            return CopyTo(new ButtonModel());
        }
    }
}
