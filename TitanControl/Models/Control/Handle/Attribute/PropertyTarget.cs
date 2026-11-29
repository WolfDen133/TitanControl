using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.Models.Control.Handle.Properties
{
    public enum PropertyTarget
    {
        None    = 0,
        Button  = 1 << 0,
        Fader   = 1 << 1,
        All = Button | Fader
    }
}
