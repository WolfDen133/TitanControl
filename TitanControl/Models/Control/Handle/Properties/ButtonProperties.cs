using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.Models.Control.Handle.Properties
{
    public class ButtonProperties : HandleProperties
    {
        public override ControlId Type => ControlId.Button;

        public bool ShowActive
        {
            get => Get<bool>("showActive", true);
            set => Set("showActive", value, nameof(ShowActive));
        }

        public bool ShowFeedback
        {
            get => Get<bool>("showFeedback", true);
            set => Set("showFeedback", value, nameof(ShowFeedback));
        }
    }
}
