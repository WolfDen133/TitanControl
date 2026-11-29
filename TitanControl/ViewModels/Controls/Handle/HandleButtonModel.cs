using Avalonia.Controls.Converters;
using CommunityToolkit.Mvvm.Input;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows.Input;
using TitanControl.Logging;
using TitanControl.Models.Control.Handle;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.Services.Command.Map;
using TitanControl.Services.Handle.Command.Action;
using TitanControl.Services.Session;

namespace TitanControl.ViewModels.Workspace.Controls.Handle
{
    public partial class HandleButtonModel : HandleControlModel<ButtonModel>
    {
        public new ButtonProperties Properties => Model.ButtonProperties;

        public HandleButtonModel(ButtonModel model) : base(model)
        { }

        public override IHandleControl Copy()
        {
            return new HandleButtonModel(Model)
            {
                HandleInformation = this.HandleInformation,
                CommandMap = CommandMap
            };
        }

        [RelayCommand]
        public async Task Press()
        {
            await ExecuteAsync(new ButtonCommandAction
            {
                Event = CommandEvent.ButtonDown,
            });
        }

        [RelayCommand]
        public async Task Release()
        {
            await ExecuteAsync(new ButtonCommandAction
            {
                Event = CommandEvent.ButtonUp,
            });
        }
    }
}
