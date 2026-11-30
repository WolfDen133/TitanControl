using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.WebAPI.Data;

namespace TitanControl.Models.Control.Handle.Properties.Data
{
    public class HandleAssignment
    {
        public HandleType Type { get; set; }
        public int TitanId { get; set; }
    }
}
