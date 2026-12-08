using System.Text.Json.Serialization;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.Services.Session;
using TitanControl.ViewModels.Workspace.Controls.Handle;

namespace TitanControl.Models.Control.Handle
{
    public class FaderModel : HandleModel
    {
        [JsonIgnore]
        public override ControlId ControlId => ControlId.Fader;

        [JsonIgnore]
        public FaderProperties FaderProperties { get; } = new();

        public override IHandleProperties Properties => (IHandleProperties)FaderProperties;

        public override HandleFaderModel ToInstance()
        {
            return new HandleFaderModel(this);
        }

        public override FaderModel Copy()
        {
            return CopyTo(new FaderModel());
        }
    }
}
