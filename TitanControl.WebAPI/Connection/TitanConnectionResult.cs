using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.Connection
{
    public sealed record TitanConnectionResult(
        TitanConnectionStatus Status,
        DateTimeOffset CheckedAt,
        TimeSpan Duration,
        string? Message = null,
        int? HttpStatusCode = null)
    {
        public bool IsConnected =>
            Status == TitanConnectionStatus.Connected;
    }
}
