using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.Dispatching
{
    public enum CommandLane
    {
        Live,
        Continuous,
        Background,
        Stateful
    }
}
