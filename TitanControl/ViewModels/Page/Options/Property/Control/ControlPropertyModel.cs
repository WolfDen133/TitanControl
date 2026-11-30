using Avalonia.Controls.Converters;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Models.Control;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.ViewModel;
using TitanControl.ViewModels.Workspace.Controls;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.WebAPI.Data;
using TitanControl.WebAPI.Data.Model;

namespace TitanControl.ViewModels.Page.Options.Property.Control
{
    public abstract class ControlPropertyModel : BaseViewModel
    {
        public HandleControlModel Control { get; }
        public HandleProperties Properties => Control.Properties;
        public ControlId ControlId => Control.ControlId;
        public HandleType HandleType => Control.HandleType;

        protected ControlPropertyModel(HandleControlModel control)
        {
            Control = control;
            Properties.PropertyChanged += OnPropertiesChanged;
        }

        public bool ShowHalo
        {
            get => Properties.ShowHalo;
            set => Properties.ShowHalo = value;
        }

        public string? HaloOverride
        {
            get => Properties.HaloOverride;
            set => Properties.HaloOverride = value;
        }

        public bool ShowLegend
        {
            get => Properties.ShowLegend;
            set => Properties.ShowLegend = value;
        }

        public string? LegendOverride
        {
            get => Properties.LegendOverride;
            set => Properties.LegendOverride = value;
        }

        public string? IconOverride
        {
            get => Properties.IconOverride;
            set => Properties.IconOverride = value;
        }

        public bool ShowIcon
        {
            get => Properties.ShowIcon;
            set => Properties.ShowIcon = value;
        }

        public bool ShowStatus
        {
            get => Properties.ShowStatus;
            set => Properties.ShowStatus = value;
        }

        public bool InteractionLocked
        {
            get => Properties.InteractionLocked;
            set => Properties.InteractionLocked = value;
        }

        public bool WorkspaceLocked
        {
            get => Properties.WorkspaceLocked;
            set => Properties.WorkspaceLocked = value;
        }

        public Handle? HandleInformation
        {
            get => Control.HandleInformation;
            set => Control.HandleInformation = value;
        }

        public HandleKeyProfile KeyProfile
        {
            get => Control.KeyProfile;
            set => Control.KeyProfile = value;
        }

        public bool CanInputLegend => ShowLegend && LegendOverride != null;
        public bool CanChooseHalo => ShowHalo && HaloOverride != null;
        public bool CanSelectIcon => ShowIcon && IconOverride != null;


        private void OnPropertiesChanged(
            object? sender,
            PropertyChangedEventArgs e)
        {
            OnPropertyChanged(e.PropertyName);

            if (e.PropertyName is nameof(ShowHalo) or nameof(HaloOverride))
                OnPropertyChanged(nameof(CanChooseHalo));

            if (e.PropertyName is nameof(ShowLegend) or nameof(LegendOverride))
                OnPropertyChanged(nameof(CanInputLegend));

            if (e.PropertyName is nameof(ShowIcon) or nameof(IconOverride))
                OnPropertyChanged(nameof(CanSelectIcon));
        }

        public void Dispose()
        {
            Properties.PropertyChanged -= OnPropertiesChanged;
        }
    }
}
