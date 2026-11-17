using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.ViewModels.Workspace.Controls.Handle;

namespace TitanControl.ViewModels.Page.Options.Category
{
    public interface IOptionCategory
    {
        OptionCategories Category { get; }
        string Name { get; }
        string Description { get; }
        bool IsSelected { get; set; }
        Task OnOpen(IHandleControl selectedControl);
    }
}
