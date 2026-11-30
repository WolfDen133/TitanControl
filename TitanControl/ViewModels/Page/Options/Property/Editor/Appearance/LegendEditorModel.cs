using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.ViewModels.Page.Options.Property.Control;

namespace TitanControl.ViewModels.Page.Options.Property.Editor.Appearance
{
    public sealed class LegendEditorModel(PropertyEditorContext context)
        : PropertyEditorModel(context)
    {
        private ControlPropertyModel Editing =>
            Context.GetValue<ControlPropertyModel>();

        public bool ShowLegend
        {
            get => Editing.ShowLegend;
            set => Editing.ShowLegend = value;
        }

        public AppearanceType Source
        {
            get => LegendOverride == null ? AppearanceType.Inherit : AppearanceType.Custom;
            set => LegendOverride = (value == AppearanceType.Custom ? string.Empty : null);
        }

        public string? LegendOverride
        {
            get => Editing.LegendOverride;
            set => Editing.LegendOverride = value;
        }

        public bool CanSelectSource =>
            ShowLegend;

        public bool CanChooseValue =>
            ShowLegend && LegendOverride != null;

        public AppearanceType[] Sources { get; } =
            Enum.GetValues<AppearanceType>();
    }
}

