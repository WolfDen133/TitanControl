using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.ViewModels.Page.Options.Property.Attribute;
using TitanControl.ViewModel;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.WebAPI.Data.Model;
using TitanControl.ViewModels.Page.Options.Property.Control;
using TitanControl.Models.Control.Handle.Properties;

namespace TitanControl.ViewModels.Page.Options.Category
{
    public class WorkspaceCategoryModel(ControlPropertyModel propertyModel) : BaseCategoryModel(propertyModel)
    {
        public HandleProperties Properties => Editing.Properties;
        public override OptionCategories Category => OptionCategories.Workspace;
        public override string Name => "Workspace Options";
        public override string Description => "Configure the workspace location & options for this control.";

        [Property(
            "Workspace Lock",
            Description = "Lock the movement and position within the workspace.",
            Order = 0)]
        public bool IsLocked
        {
            get => Editing.Properties.WorkspaceLocked;
            set => Editing.Properties.WorkspaceLocked = value;
        }

        public Rectangle Location
        {
            get => Editing.Control.Location;
            set => Editing.Control.Location = value;
        }
    }
}
