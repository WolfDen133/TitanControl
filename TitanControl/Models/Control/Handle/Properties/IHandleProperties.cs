using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace TitanControl.Models.Control.Handle.Properties
{
    [JsonDerivedType(typeof(FaderProperties))]
    [JsonDerivedType(typeof(ButtonProperties))]
    public interface IHandleProperties
    {
        [JsonIgnore]
        public ControlId Type { get; }

        public T Get<T>(string key, T defaultValue);
        public void Set<T>(string key, T value, string? propertyName);
    }
}
