using Avalonia.Controls.Converters;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Logging;
using TitanControl.Models.Control.Handle.Data;
using TitanControl.Services.Dialog;
using TitanControl.ViewModel;
using TitanControl.ViewModels.Page.Options.Property;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.WebAPI.Data.Model;

namespace TitanControl.ViewModels.Page.Options.Category
{
    public partial class AppearanceCategoryModel : BaseViewModel, IOptionCategory
    {
        public OptionCategories Category => OptionCategories.Appearance;
        public string Name => "Appearance Options";
        public string Description => "Configure the controls visual & reactive appearance.";

        private Color _halo;
        private string _legend = string.Empty;
        private string _icon = string.Empty;

        private AppearanceType _haloType;
        private AppearanceType _legendType;
        private AppearanceType _iconType;


        public ObservableCollection<object?> AvailableTypes { get; } = [.. Enum.GetValues<AppearanceTypes>()];


        [ObservableProperty]
        private bool isSelected = false;

        private IHandleControl _control = null!;

        public async Task OnOpen(IHandleControl selectedControl)
        {
            _control = selectedControl;
            
            _halo = Color.Parse(_control.Halo);
            _legend = _control.Legend;
            _icon = _control.Icon ?? string.Empty;

            _haloType = HaloOverride == null ? AppearanceTypes.Inherit : AppearanceTypes.Custom;
            _legendType = LegendOverride == null ? AppearanceTypes.Inherit : AppearanceTypes.Custom;
            _iconType = IconOverride == null ? AppearanceTypes.Inherit : AppearanceTypes.Custom;

            OnPropertyChanged(nameof(HaloColor));
            OnPropertyChanged(nameof(LegendString));
            OnPropertyChanged(nameof(IconString));
            OnPropertyChanged(nameof(HaloType));
            OnPropertyChanged(nameof(LegendType));
            OnPropertyChanged(nameof(IconType));
        } 

        public Color HaloColor
        {
            get => _halo;
            set
            {
                _halo = value;
                HaloOverride = _halo.ToString();

                OnPropertyChanged(nameof(HaloColor));
            }
        }

        public string LegendString
        {
            get => _legend;
            set
            {
                LegendOverride = _legend = value;
                OnPropertyChanged(nameof(LegendString));
            }
        }

        public string? IconString
        {
            get => _icon;
            set
            {
                IconOverride = value;
                _icon = value ?? string.Empty;

                OnPropertyChanged(nameof(IconString));
            }
        }

        public string Placeholder => _control.HandleInformation?.Legend ?? _control.HandleType.ToString();

        public AppearanceTypes HaloType
        {
            get => _haloType;
            set
            {
                if (SetProperty(ref _haloType, value, nameof(HaloType)))
                    HaloOverride = value == AppearanceTypes.Custom ? HaloColor.ToString() : null;
            }
        }

        public AppearanceTypes LegendType
        {
            get => _legendType;
            set
            {
                if (SetProperty(ref _legendType, value, nameof(LegendType)))
                    LegendOverride = value == AppearanceTypes.Custom ? LegendString : null;
            }
        }

        public AppearanceTypes IconType
        {
            get => _iconType;
            set
            {
                if (SetProperty(ref _iconType, value, nameof(IconType)))
                    IconOverride = value == AppearanceTypes.Custom ? IconString : null;
            }
        }

        private string? HaloOverride
        {
            get => _control.Properties.HaloOverride;
            set => _control.Properties.HaloOverride = value;
        }

        private string? LegendOverride
        {
            get => _control.Properties.LegendOverride;
            set => _control.Properties.LegendOverride = value;
        }

        private string? IconOverride
        {
            get => _control.Properties.IconOverride;
            set => _control.Properties.IconOverride = value;
        }

        public bool ShowLegend
        {
            get => _control.Properties.ShowLegend;
            set => _control.Properties.ShowLegend = value;
        }

        public bool ShowIcon
        {
            get => _control.Properties.ShowIcon;
            set => _control.Properties.ShowIcon = value;
        }

        public bool ShowHalo
        {
            get => _control.Properties.ShowHalo;
            set => _control.Properties.ShowHalo = value;
        }

        public bool ShowLevel
        {
            get;
            set;
        }

        [RelayCommand]
        public async Task OpenPicker()
        {
            var path = await App.DialogService.ShowOpenFileAsync(new FilePickerOpenOptions
            {
                Title = "Select a new icon",
                FileTypeFilter = [ FilePickerFileTypes.ImageAll ],
                AllowMultiple = false,
                SuggestedFileName = IconOverride
            });

            if (path == null)
                return;

            IconString = path;
        }
    }
}
