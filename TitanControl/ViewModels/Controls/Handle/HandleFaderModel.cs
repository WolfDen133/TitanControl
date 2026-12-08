using CommunityToolkit.Mvvm.Input;
using System;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using TitanControl.Logging;
using TitanControl.Models.Control.Handle;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.Models.Control.Handle.Properties.Data;
using TitanControl.Services.Command.Action;
using TitanControl.Services.Command.Map;
using TitanControl.Services.Session;

namespace TitanControl.ViewModels.Workspace.Controls.Handle
{
    public partial class HandleFaderModel : HandleControlModel<FaderModel>
    {
        private double _value = 0.0d;

        public double Value
        {
            get => _value;
            set
            {
                _value = value;
                OnPropertyChanged(nameof(Value));
            }
        }

        public new FaderProperties Properties => Model.FaderProperties;

        public new ICommandMap<FaderRole>? CommandMap
            => base.CommandMap as ICommandMap<FaderRole>;

        public HandleFaderModel(FaderModel model) : base(model)
        { }

        public override IHandleControl Copy()
        {
            var copy = new HandleFaderModel(Model.Copy())
            {
                Value = Value
            };

            if (HandleInformation is not null)
                copy.HandleInformation = HandleInformation;

            return copy;
        }

        [RelayCommand]
        public async Task Move()
        {
            await ExecuteAsync(new FaderCommandAction
            {
                Event = CommandEvent.FaderMove,
                Data = Value
            });
        }

        [RelayCommand]
        public async Task ButtonPress()
        {
            await ExecuteAsync(new FaderCommandAction
            {
                Event = CommandEvent.ButtonDown
            });
        }

        [RelayCommand]
        public async Task ButtonRelease()
        {
            await ExecuteAsync(new FaderCommandAction
            {
                Event = CommandEvent.ButtonUp
            });
        }

        public override async Task ExecuteAsync(ICommandAction action)
        {
            if (CommandMap is null)
                return;

            await CommandMap.ExecuteAsync(
                Properties.Role,
                HandleInformation,
                action);
        }
    }
}
