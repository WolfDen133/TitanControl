using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.ViewModels.Page.Options.Editor.Generic
{
    public interface ISelectionEditor
    {
        IEnumerable Options { get; }
        object? SelectedOption { get; set; }

    }
}
