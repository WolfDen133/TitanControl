using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Models.Control;
using TitanControl.Models.Control.Handle.Properties.Data;
using TitanControl.ViewModel;
using TitanControl.ViewModels.Page.Options.Property.Attribute;
using TitanControl.ViewModels.Page.Options.Property.Control;
using TitanControl.ViewModels.Page.Options.Property.Editor.Handle;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.WebAPI.Data.Model;

namespace TitanControl.ViewModels.Page.Options.Category
{
    public class HandleCategoryModel : BaseCategoryModel
    {
        public override OptionCategories Category => OptionCategories.Handle;
        public override string Name => "Handle Assignment";
        public override string Description => "Configure the handle assignment of this control.";

        public HandleCategoryModel(ControlPropertyModel editing) : base(editing)
        { }

        [Property(
            "Assigned Handle",
            Description = "The currently assigned handle to this control.",
            CustomEditor = typeof(HandleEditorModel),
            Order = 0)]
        public Handle? Handle 
        { 
            get => Editing.HandleInformation; 
            set => Editing.HandleInformation = value; 
        }

        [Property(
            "Button Key Profile",
            Description = "The function that the button triggers the handle with.",
            EnabledProperty = nameof(KeyProfileEnabled),
            Order = 10)]
        public HandleKeyProfile HandleKeyProfile
        {
            get => Editing.KeyProfile;
            set => Editing.KeyProfile = value;
        }

        [Property(
            "Fader role",
            Description = "The function that the fader triggers the handle with.",
            ControlTypes = [ControlId.Fader],
            Order = 10)]
        public FaderRole FaderRole
        {
            get => ((FaderPropertyModel)Editing).Role;
            set => ((FaderPropertyModel)Editing).Role = value;
        }

        public bool KeyProfileEnabled => Editing.Controls.Any(c => c is HandleButtonModel ||
            c.Properties is TitanControl.Models.Control.Handle.Properties.FaderProperties fader && fader.ButtonEnabled);

        public ObservableCollection<FaderRole> Roles { get; } = [with(Enum.GetValues<FaderRole>())];
        public ObservableCollection<HandleKeyProfile> Profiles { get; } = [with(Enum.GetValues<HandleKeyProfile>())];
    }
}
