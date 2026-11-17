using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Models.Control.Handle.Data;
using TitanControl.ViewModel;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.WebAPI.Data.Model;

namespace TitanControl.ViewModels.Page.Options.Category
{
    public partial class WorkspaceCategoryModel : BaseViewModel, IOptionCategory
    {
        public OptionCategories Category => OptionCategories.Workspace;
        public string Name => "Workspace Options";
        public string Description => "Configure the workspace location & options for this control.";

        [ObservableProperty]
        private bool isSelected = false;

        private IHandleControl _control = null!;

        public async Task OnOpen(IHandleControl selectedControl)
        {
            _control = selectedControl;
        }

        public bool IsLocked
        {
            get => _control.Model.Properties.Get("isLocked", false);
            set => _control.Model.Properties.Set("isLocked", value, nameof(IsLocked));
        }

        public Rectangle Location
        {
            get => _control.Location;
            set => _control.Location = value;
        }
    }
}
