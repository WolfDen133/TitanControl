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
    public sealed class HaloEditorModel(PropertyEditorContext context)
        : PropertyEditorModel(context)
    {
        private ControlPropertyModel Editing =>
            Context.GetValue<ControlPropertyModel>();

        public bool ShowHalo
        {
            get => Editing.ShowHalo;
            set => Editing.ShowHalo = value;
        }

        public AppearanceType Source
        {
            get => Editing.HaloOverride != null ? AppearanceType.Custom : AppearanceType.Inherit;
            set => Editing.HaloOverride = value == AppearanceType.Custom ? string.Empty : null;
        }

        public Color CustomColor
        {
            get => Color.TryParse(Editing.HaloOverride, out var color) ? color : Colors.DarkSlateGray;
            set => Editing.HaloOverride = value.ToString();
        }

        public bool CanSelectSource =>
            Editing.ShowHalo;

        public bool CanChangeValue =>
            Editing.CanChooseHalo;

        public AppearanceType[] Sources { get; } =
            Enum.GetValues<AppearanceType>();
    }
}

