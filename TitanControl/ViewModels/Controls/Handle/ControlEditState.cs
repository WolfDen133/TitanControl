using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.ViewModels.Controls.Handle
{
    [Flags]
    public enum ControlEditState
    {
        None = 0,
        Selected = 1 << 0,
        Moving = 1 << 1,
        OthersMoving = 1 << 2
    }
}
