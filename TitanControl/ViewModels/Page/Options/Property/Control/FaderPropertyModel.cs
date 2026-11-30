using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Models.Control;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.Models.Control.Handle.Properties.Data;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.WebAPI.Data;

namespace TitanControl.ViewModels.Page.Options.Property.Control
{
    public sealed class FaderPropertyModel(HandleControlModel editing) : ControlPropertyModel(editing)
    {
        public HandleKeyProfile ButtonKeyProfile
        {
            get => Properties.KeyProfile;
            set => Properties.KeyProfile = value;
        }

        public double Sensitivity
        {
            get => ((FaderProperties)Properties).Sensitivity;
            set => ((FaderProperties)Properties).Sensitivity =
                Math.Clamp(value, 0.25, 2.5);
        }

        public FaderInteraction Interaction
        {
            get => ((FaderProperties)Properties).Interaction;
            set => ((FaderProperties)Properties).Interaction = value;
        }


        public FaderRole Role
        {
            get => ((FaderProperties)Properties).Role;
            set
            {
                if (AvailableFaderRoles.Contains(value))
                    ((FaderProperties)Properties).Role = value;
            }
        }

        public FaderCurve Curve
        {
            get => ((FaderProperties)Properties).Curve;
            set => ((FaderProperties)Properties).Curve = value;
        }

        public bool ButtonEnabled
        {
            get => ((FaderProperties)Properties).ButtonEnabled;
            set => ((FaderProperties)Properties).ButtonEnabled = value;
        }

        public IReadOnlyList<FaderRole> AvailableFaderRoles =>
            HandleType switch
            {
                HandleType.Cue =>
                [
                    FaderRole.Crossfader,
                    FaderRole.Speed,
                    FaderRole.Size
                ],

                _ => []
            };
    }
}
