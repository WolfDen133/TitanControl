using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.Services.Handle.Command.Action
{
    public class ButtonCommandAction : ICommandAction
    {
        public CommandEvent Event
        {
            get;
            init;
        }

        public object? Data
        {
            get => null;
            set => _ = value;
        }
    }
}
