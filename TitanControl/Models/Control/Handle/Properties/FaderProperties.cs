using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Models.Control.Handle.Properties.Data;

namespace TitanControl.Models.Control.Handle.Properties
{
    public class FaderProperties : HandleProperties
    {
        public override ControlId Type => ControlId.Fader;

        public FaderInteraction Interaction
        {
            get => Get("faderInteraction", FaderInteraction.Relative);
            set => Set("faderInteraction", value, nameof(Interaction));
        }

        public FaderRole Role
        {
            get => Get("faderRole", FaderRole.Playback);
            set => Set("faderRole", value, nameof(FaderRole));
        }
        
        public FaderCurve Curve
        {
            get => Get("faderCurve", new FaderCurve());
            set => Set("faderCurve", value, nameof(Curve));
        }

        public double Sensitivity
        {
            get => Get("faderSensitivity", 1.0);
            set => Set("faderSensitivity", value, nameof(Sensitivity));
        }

        public bool ButtonEnabled
        {
            get => Get("faderClickable", false);
            set => Set<bool>("faderClickable", value, nameof(ButtonEnabled));
        }

        public bool ShowLevel
        {
            get => Get("faderShowLevel", true);
            set => Set("faderShowLevel", value, nameof(ShowLevel));
        }

    }
}
