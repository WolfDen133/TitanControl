using Avalonia.Controls.Converters;
using CommunityToolkit.Mvvm.Input;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows.Input;
using TitanControl.Logging;
using TitanControl.Models.Control.Handle;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.Services.Command.Action;
using TitanControl.Services.Command.Map;
using TitanControl.Services.Session;

namespace TitanControl.ViewModels.Workspace.Controls.Handle
{
    public partial class HandleButtonModel : HandleControlModel<ButtonModel>
    {
        public new ButtonProperties Properties => Model.ButtonProperties;
        public new ICommandMap<HandleKeyProfile>? CommandMap 
            => base.CommandMap as ICommandMap<HandleKeyProfile>;

        public HandleButtonModel(ButtonModel model) : base(model)
        { }

        public override IHandleControl Copy()
        {
            var copy = new HandleButtonModel(Model.Copy());

            if (HandleInformation is not null)
                copy.HandleInformation = HandleInformation;

            return copy;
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

        public override async Task ExecuteAsync(ICommandAction action)
        {
            if (CommandMap is null)
                return;

            await CommandMap.ExecuteAsync(
                Properties.KeyProfile,
                HandleInformation,
                action);
        }
    }
}
