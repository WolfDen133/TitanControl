using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.ViewModels.Page.Options.Property.Control;

namespace TitanControl.ViewModels.Page.Options.Property.Editor.Appearance
{
    public sealed class LegendEditorModel : PropertyEditorModel
    {
        private ControlPropertyModel Editing =>
            Context.GetValue<ControlPropertyModel>();

        private string _legend;

        public LegendEditorModel(PropertyEditorContext context) : base(context)
        {
            _legend = Editing.Control.Legend;
        }

        public bool ShowLegend
        {
            get => Editing.ShowLegend;
            set => Editing.ShowLegend = value;
        }

        public AppearanceType Source
        {
            get => Editing.LegendOverride == null ? AppearanceType.Inherit : AppearanceType.Custom;
            set => Editing.LegendOverride = (value == AppearanceType.Custom ? _legend : null);
        }

        public string LegendOverride
        {
            get => _legend;
            set
            {
                if (value == null || 
                    value == _legend)
                    return;

                _legend = value;
                Editing.LegendOverride = _legend;
            }
        }

        public bool CanSelectSource =>
            ShowLegend;

        public bool CanChooseValue =>
            ShowLegend && LegendOverride != null;

        public AppearanceType[] Sources { get; } =
            Enum.GetValues<AppearanceType>();
    }
}

