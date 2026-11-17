using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Models.Control.Handle.Data;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.ViewModel;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.Views.Controls.Handle;
using TitanControl.WebAPI.Data.Model;

namespace TitanControl.ViewModels.Page.Options.Category
{
    public partial class InteractionCategoryModel : BaseViewModel, IOptionCategory
    {
        public OptionCategories Category => OptionCategories.Interaction;
        public string Name => "Interaction Settings";
        public string Description => "Configure how this control responds to user interactions.";

        public ObservableCollection<object> InteractionModes => [.. Enum.GetValues<FaderInteraction>()];
        public ObservableCollection<object> FaderCurves => [.. Enum.GetValues<FaderCurve>() ];
        
        [ObservableProperty]
        private bool isSelected = false;

        private HandleFaderModel _control = null!;

        public async Task OnOpen(IHandleControl selectedControl)
        {
            if (selectedControl is not HandleFaderModel fader)
                return;

            _control = fader;
        }

        public HandleFaderModel Control
        {
            get => _control;
        }
    }
}
