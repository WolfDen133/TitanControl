using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.State.Caching
{
    internal readonly record struct RefreshStamp(
        long Generation,
        long Sequence);
}
