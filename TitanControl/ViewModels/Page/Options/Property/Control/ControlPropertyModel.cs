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
        public IReadOnlyList<HandleControlModel> Controls { get; }
        public HandleControlModel Control => Controls[0];
        public HandleProperties Properties => Control.Properties;
        public ControlId ControlId => Control.ControlId;
        public HandleType HandleType => Control.HandleType;

        protected ControlPropertyModel(HandleControlModel control) : this(new[] { control })
        { }

        protected ControlPropertyModel(IEnumerable<HandleControlModel> controls)
        {
            Controls = controls.Distinct().ToArray();
            if (Controls.Count == 0)
                throw new ArgumentException("No controls selected.", nameof(controls));

            foreach (var control in Controls)
            {
                control.Properties.PropertyChanged += OnPropertiesChanged;
                control.PropertyChanged += OnControlChanged;
            }
        }

        public bool ShowHalo
        {
            get => Properties.ShowHalo;
            set { foreach (var control in Controls) control.Properties.ShowHalo = value; }
        }

        public string? HaloOverride
        {
            get => Properties.HaloOverride;
            set { foreach (var control in Controls) control.Properties.HaloOverride = value; }
        }

        public bool ShowLegend
        {
            get => Properties.ShowLegend;
            set { foreach (var control in Controls) control.Properties.ShowLegend = value; }
        }

        public string? LegendOverride
        {
            get => Properties.LegendOverride;
            set { foreach (var control in Controls) control.Properties.LegendOverride = value; }
        }

        public string? IconOverride
        {
            get => Properties.IconOverride;
            set { foreach (var control in Controls) control.Properties.IconOverride = value; }
        }

        public bool ShowIcon
        {
            get => Properties.ShowIcon;
            set { foreach (var control in Controls) control.Properties.ShowIcon = value; }
        }

        public bool ShowStatus
        {
            get => Properties.ShowStatus;
            set { foreach (var control in Controls) control.Properties.ShowStatus = value; }
        }

        public bool InteractionLocked
        {
            get => Properties.InteractionLocked;
            set { foreach (var control in Controls) control.Properties.InteractionLocked = value; }
        }

        public bool WorkspaceLocked
        {
            get => Properties.WorkspaceLocked;
            set { foreach (var control in Controls) control.Properties.WorkspaceLocked = value; }
        }

        public Handle? HandleInformation
        {
            get => Control.HandleInformation;
            set { foreach (var control in Controls) control.HandleInformation = value; }
        }

        public HandleKeyProfile KeyProfile
        {
            get => Control.KeyProfile;
            set { foreach (var control in Controls) control.KeyProfile = value; }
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

        private void OnControlChanged(object? sender, PropertyChangedEventArgs e)
        {
            OnPropertyChanged(e.PropertyName);
        }

        public void Dispose()
        {
            foreach (var control in Controls)
            {
                control.Properties.PropertyChanged -= OnPropertiesChanged;
                control.PropertyChanged -= OnControlChanged;
            }
        }
    }
}
