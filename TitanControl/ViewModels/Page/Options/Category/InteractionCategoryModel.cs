using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Models.Control;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.Models.Control.Handle.Properties.Data;
using TitanControl.ViewModel;
using TitanControl.ViewModels.Page.Options.Property;
using TitanControl.ViewModels.Page.Options.Property.Attribute;
using TitanControl.ViewModels.Page.Options.Property.Control;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.Views.Controls.Handle;
using TitanControl.WebAPI.Data.Model;

namespace TitanControl.ViewModels.Page.Options.Category
{
    public class InteractionCategoryModel : BaseCategoryModel
    {
        public override OptionCategories Category => OptionCategories.Interaction;
        public override string Name => "Interaction Settings";
        public override string Description => "Configure how this control responds to user interactions.";

        public ObservableCollection<object> InteractionModes => [.. Enum.GetValues<FaderInteraction>()];
        public ObservableCollection<object> FaderCurves => [.. Enum.GetValues<FaderCurve>() ];
        public ObservableCollection<object> FaderRoles => [.. Enum.GetValues<FaderRole>() ];

        public InteractionCategoryModel (ControlPropertyModel editing) : base(editing)
        { }


        [Property(
            "Lock Interaction",
            Description = "Prevent user interaction with this control.",
            Order = 0)]
        public bool IsLocked
        {
            get => Editing.InteractionLocked;
            set => Editing.InteractionLocked = value;
        }

        [Property(
            "Enable Fader Button",
            Description = "Enable the legend display as button for this fader.",
            ControlTypes = [ControlId.Fader],
            EnabledProperty = nameof(Enabled),
            Order = 10)]
        public bool ButtonEnabled
        {
            get => ((FaderPropertyModel)Editing).ButtonEnabled;
            set => ((FaderPropertyModel)Editing).ButtonEnabled = value;
        }

        [Property(
            "Fader Interaction", 
            Description = "Select between tap point (absolute), or movement based (relative) interaction.",
            ControlTypes = [ControlId.Fader],
            OptionsProperty = nameof(AvailableFaderInteractions),
            EnabledProperty = nameof(Enabled),
            Order = 20)]
        public FaderInteraction Interaction
        {
            get => ((FaderPropertyModel)Editing).Interaction;
            set => ((FaderPropertyModel)Editing).Interaction = value;
        }

        [RangeProperty(
            "Fader Sensitivity",
            Description = "The sensitivity that the fader operates in relative mode.",
            ControlTypes = [ControlId.Fader],
            Editor = PropertyEditorType.Range,
            VisibleProperty = nameof(SensitivityEnabled),
            EnabledProperty = nameof(Enabled),
            Minimum = 0.25,
            Maximum = 2.5,
            Increment = 0.05,
            IncrementSnap = true,
            Unit = "%",
            Order = 30)]
        public double Sensitivity
        {
            get => ((FaderPropertyModel)Editing).Sensitivity;
            set => ((FaderPropertyModel)Editing).Sensitivity = value; 
        }

        [Property(
            "Fader Curve",
            Description = "The output curve the fader will follow.",
            ControlTypes = [ ControlId.Fader ],
            EnabledProperty = nameof(Enabled),
            Order = 40)]
        public FaderCurve Curve
        {
            get => ((FaderPropertyModel)Editing).Curve;
            set => ((FaderPropertyModel)Editing).Curve = value;
        }

        public IReadOnlyCollection<FaderInteraction> AvailableFaderInteractions 
        { get; } = [.. Enum.GetValues<FaderInteraction>()];

        public bool SensitivityEnabled => 
            Editing.Controls.Any(c => c.Properties is FaderProperties fader &&
                fader.Interaction == FaderInteraction.Relative);

        public IReadOnlyList<FaderRole> AvailableFaderRoles =>
            Editing is FaderPropertyModel fader
                ? fader.AvailableFaderRoles
                : [];

        public bool HasFaderRoles =>
            AvailableFaderRoles.Count > 0;

        public bool Enabled => Editing.Controls.Any(c => c is HandleFaderModel && !c.Properties.InteractionLocked);
    }
}
