using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using TitanControl.Logging;
using TitanControl.Models;
using TitanControl.Models.Control;
using TitanControl.Models.Control.Handle;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.Services.Command.Action;
using TitanControl.Services.Command.Map;
using TitanControl.Services.Session;
using TitanControl.ViewModels.Controls.Handle;
using TitanControl.Views.Controls.Toolbar.Button;
using TitanControl.WebAPI.Data;
using HandleInformation = TitanControl.WebAPI.Data.Model.Handle;

namespace TitanControl.ViewModels.Workspace.Controls.Handle
{
    public abstract class HandleControlModel
    : ObservableObject, IHandleControl, ISaveable
    {
        private ControlEditState _editState;

        private HandleInformation? _handleInformation;

        protected HandleControlModel(
            HandleModel model)
        {
            Model = model;
            Properties.PropertyChanged += Properties_PropertyChanged;
        }

        private void Properties_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            OnPropertyChanged(e.PropertyName switch
            {
                nameof(Properties.HaloOverride) or nameof(Properties.ShowHalo) => nameof(Halo),
                nameof(Properties.LegendOverride) or nameof(Properties.ShowLegend) => nameof(Legend),
                nameof(Properties.IconOverride) or nameof(Properties.ShowIcon) => nameof(Icon),
                _ => null
            });
        }

        public HandleModel Model { get; }

        IHandleModel IHandleControl.Model => Model;

        public ControlId ControlId => Model.ControlId;

        public HandleProperties Properties => (HandleProperties)Model.Properties;

        public ControlEditState EditState
        {
            get => _editState;
            set
            {
                SetProperty(ref _editState, value, nameof(EditState));
                OnPropertyChanged(nameof(IsSelected));
            }
        }

        public bool IsSelected
        {
            get => EditState.HasFlag(ControlEditState.Selected);
            set
            {
                if (value)
                    EditState |= ControlEditState.Selected;
                else
                    EditState &= ~ControlEditState.Selected;
            }
        }

        public Rectangle Location
        {
            get => Model.Location;
            set
            {
                if (Model.Location == value)
                    return;

                Model.Location = value;
                OnPropertyChanged();
            }
        }

        public HandleType HandleType
        {
            get => Model.Handle?.Type ?? HandleType.None;
        }

        public HandleKeyProfile KeyProfile
        {
            get => ((HandleProperties)Model.Properties).KeyProfile;
            set
            {
                if (((HandleProperties)Model.Properties).KeyProfile == value)
                    return;

                ((HandleProperties)Model.Properties).KeyProfile = value;
                OnPropertyChanged();
            }
        }

        public HandleInformation? HandleInformation
        {
            get => _handleInformation;
            set
            {
                if (_handleInformation == value)
                    return;

                _handleInformation = value;
                Model.Handle = new()
                {
                    TitanId = value!.TitanId,
                    Type = value.Type,
                };

                OnPropertyChanged();
                OnPropertyChanged(nameof(TitanId));
                OnPropertyChanged(nameof(Halo));
                OnPropertyChanged(nameof(Legend));
                OnPropertyChanged(nameof(HandleType));
                OnPropertyChanged(nameof(UserNumber));
                OnPropertyChanged(nameof(Icon));
            }
        }

        public int? TitanId => HandleInformation?.TitanId;
        public string? UserNumber => HandleInformation?.UserNumber;
        public string? Halo => 
            Properties.ShowHalo 
            ? Properties.HaloOverride 
                ?? HandleInformation?.Halo 
                ?? "#555555"
            : null;

        public string? Legend => 
            Properties.ShowLegend 
            ? Properties.LegendOverride 
                ?? HandleInformation?.Legend 
                ?? $"Handle {ControlId}"
            : null;

        public string? Icon => 
            Properties.ShowIcon 
            ? Properties.IconOverride ?? HandleInformation?.Icon
            : null;

        public ICommandMap? CommandMap { get; set; }

        public ISaveModel ToModel() => Model;

        public abstract Task ExecuteAsync(ICommandAction action);

        public abstract IWorkspaceControl Copy();
    }

    public abstract class HandleControlModel<TModel>
        : HandleControlModel, IHandleControl<TModel>
        where TModel : HandleModel
    {
        protected HandleControlModel(
            TModel model)
            : base(model)
        { }

        public new TModel Model => (TModel)base.Model;

        TModel IHandleControl<TModel>.Model => Model;

        public override async Task ExecuteAsync(ICommandAction action)
        {
            if (CommandMap is null)
                return;

            await CommandMap.ExecuteAsync(
                KeyProfile,
                HandleInformation,  
                action);
        }
    }
}
