using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Models.Control.Handle.



using TitanControl.Models.Control.Handle.Attribute;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.ViewModels.Page.Options.Property;

namespace TitanControl.ViewModels.Page.Options.Editor.Appearance
{
    [PropertyEditor(PropertyCategory.Appearance, PropertyTarget.All)]
    public sealed class HaloEditorModel : PropertyEditorModel
    {
        private HandleProperties _properties;

        public override string Name => "Halo";

        public HaloEditorModel(HandleProperties properties)
        {
            _properties = properties;
        }

        public AppearanceType[] Sources { get; } 
            = Enum.GetValues<AppearanceType>();

        public bool ShowHalo
        {
            get => _properties.ShowHalo;
            set
            {
                if (ShowHalo == value)
                    return;

                _properties.ShowHalo = value;

                OnPropertyChanged();
                OnPropertyChanged(nameof(CanSelectSource));
                OnPropertyChanged(nameof(CanSelectColor));
            }
        }

        public AppearanceType Source
        {
            get => _properties.HaloOverride == null
                ? AppearanceType.Inherit
                : AppearanceType.Custom;
            set
            {
                if (Source == value)
                    return;

                _properties.HaloOverride = HaloString;

                OnPropertyChanged();
                OnPropertyChanged(nameof(CanSelectColor));
            }
        }

        public string? HaloString
        {
            get => _properties.HaloOverride ?? "#fff";
            set
            {
                if (HaloString == value)
                    return;

                _properties.HaloOverride = value;

                OnPropertyChanged();
            }
        }

        public bool CanSelectSource => ShowHalo;
        public bool CanSelectColor =>
            ShowHalo && Source == AppearanceType.Custom;
    }
}

