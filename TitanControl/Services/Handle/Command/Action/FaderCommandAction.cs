using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.Services.Handle.Command.Action
{
    public class FaderCommandAction : ICommandAction
    {
        public CommandEvent Event
        {
            get;
            init;
        }

        public double Data
        {
            get;
            set;
        }

        object? ICommandAction.Data 
        { 
            get => Data;
            set
            {
                if (value is not double result)
                    throw new InvalidOperationException($"Invalid data type specifed, expected {typeof(double)}");

                Data = result;
            }
        }
    }
}
