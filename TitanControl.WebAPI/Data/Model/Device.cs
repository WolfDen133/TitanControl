using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using TitanControl.WebAPI.Data.Conversion;

namespace TitanControl.WebAPI.Data.Model
{
    public class Device : IEquatable<Device>
    {
        public string? Id { get; set; }

        public int? Serial { get; set; }

        public string? ComputerName { get; set; }

        public string? ConnectedTo { get; set; }

        public string? Legend { get; set; }

        public Version? SoftwareVersion { get; set; }

        public string? Notes { get; set; }

        public bool Equals(Device? other)
        {
            if (other is null)
                return false;

            return
                other.Id == Id &&
                other.Serial == Serial;
        }

    }
}
