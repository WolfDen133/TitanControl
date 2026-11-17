using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Models.Control.Handle.Data;
using TitanControl.ViewModel;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.WebAPI.Data.Model;

namespace TitanControl.ViewModels.Page.Options.Category
{
    public partial class HandleCategoryModel : BaseViewModel, IOptionCategory
    {
        public OptionCategories Category => OptionCategories.Handle;
        public string Name => "Handle Assignment";
        public string Description => "Configure the handle assignment of this control.";

        [ObservableProperty]
        private bool isSelected = false;

        [ObservableProperty]
        private IHandleControl control = null!;

        public ObservableCollection<FaderRole> Roles => [with(Enum.GetValues<FaderRole>())];
        public ObservableCollection<HandleKeyProfile> Profiles => [with(Enum.GetValues<HandleKeyProfile>())];

        public async Task OnOpen(IHandleControl selectedControl)
        {
            Control = selectedControl;
            OnPropertyChanged(nameof(Handle));
            OnPropertyChanged(nameof(HandleKeyProfile));
            OnPropertyChanged(nameof(FaderRole));
        }

        public Handle Handle 
        { 
            get => Control.HandleInformation ?? throw new InvalidOperationException("Handle information is not available."); 
            set => Control.HandleInformation = value; 
        }

        public HandleKeyProfile HandleKeyProfile
        {
            get => Control.KeyProfile;
            set => Control.KeyProfile = value;
        }

        public FaderRole FaderRole
        {
            get => Control.Model.Properties.Get("faderRole", FaderRole.Playback);
            set => Control.Model.Properties.Set("faderRole", value, "Role");
        }
    }
}
