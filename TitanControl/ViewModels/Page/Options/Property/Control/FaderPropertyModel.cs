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
    public sealed class FaderPropertyModel : ControlPropertyModel
    {
        public FaderPropertyModel(HandleControlModel editing) : base(editing) { }
        public FaderPropertyModel(IEnumerable<HandleControlModel> editing) : base(editing) { }

        private IEnumerable<HandleControlModel> Faders => Controls.Where(c => c is HandleFaderModel);
        private IEnumerable<FaderProperties> FaderSettings => Faders.Select(c => (FaderProperties)c.Properties);
        private FaderProperties FirstFader => FaderSettings.First();
        public HandleKeyProfile ButtonKeyProfile
        {
            get => FirstFader.KeyProfile;
            set { foreach (var properties in FaderSettings) properties.KeyProfile = value; }
        }

        public double Sensitivity
        {
            get => FirstFader.Sensitivity;
            set { foreach (var properties in FaderSettings) properties.Sensitivity = Math.Clamp(value, 0.25, 2.5); }
        }

        public FaderInteraction Interaction
        {
            get => FirstFader.Interaction;
            set { foreach (var properties in FaderSettings) properties.Interaction = value; }
        }


        public FaderRole Role
        {
            get => FirstFader.Role;
            set
            {
                foreach (var fader in Faders)
                    if (RolesFor(fader.HandleType).Contains(value))
                        ((FaderProperties)fader.Properties).Role = value;
            }
        }

        public FaderCurve Curve
        {
            get => FirstFader.Curve;
            set { foreach (var properties in FaderSettings) properties.Curve = value; }
        }

        public bool ButtonEnabled
        {
            get => FirstFader.ButtonEnabled;
            set { foreach (var properties in FaderSettings) properties.ButtonEnabled = value; }
        }

        public IReadOnlyList<FaderRole> AvailableFaderRoles =>
            Faders.SelectMany(fader => RolesFor(fader.HandleType)).Distinct().ToArray();

        private static IReadOnlyList<FaderRole> RolesFor(HandleType type) =>
            type switch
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
