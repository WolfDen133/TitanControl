using Avalonia.Media;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.ViewModels.Page.Options.Property.Control;


namespace TitanControl.ViewModels.Page.Options.Property.Editor.Appearance
{
    public sealed class HaloEditorModel : PropertyEditorModel
    {
        private ControlPropertyModel Editing =>
            Context.GetValue<ControlPropertyModel>();

        private Color _halo;

        public HaloEditorModel(PropertyEditorContext context) : base(context)
        {
            _halo = Color.Parse(context.Editing.Control.Halo ?? "#00555555");
        }

        public bool ShowHalo
        {
            get => Editing.ShowHalo;
            set => Editing.ShowHalo = value;
        }

        public AppearanceType Source
        {
            get => Editing.HaloOverride != null ? AppearanceType.Custom : AppearanceType.Inherit;
            set => Editing.HaloOverride = value == AppearanceType.Custom ? _halo.ToString() : null;
        }

        public Color CustomColor
        {
            get => _halo;
            set
            {
                _halo = value;
                Editing.HaloOverride = _halo.ToString();
            }
        }

        public bool CanSelectSource =>
            Editing.ShowHalo;

        public bool CanChangeValue =>
            Editing.CanChooseHalo;

        public AppearanceType[] Sources { get; } =
            Enum.GetValues<AppearanceType>();
    }
}

