using Avalonia;
using System;
using System.Drawing;
using System.Text.Json.Serialization;
using TitanControl.Disk.Converter;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.Models.Control.Handle.Properties.Data;
using TitanControl.Services.Session;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.WebAPI.Data;

namespace TitanControl.Models.Control.Handle
{
    public abstract class HandleModel : IHandleModel
    {
        [JsonIgnore]
        public virtual ControlId ControlId { get; init; } = ControlId.None;

        [JsonPropertyName("id")]
        public Guid Id { get; init; } = Guid.NewGuid();

        [JsonPropertyName("location")]
        [JsonConverter(typeof(RectangleArrayJsonConverter))]
        public Rectangle Location { get; set; }

        [JsonPropertyName("handle")]
        public HandleAssignment? Handle { get; set; }

        [JsonPropertyName("properties")]
        public abstract IHandleProperties Properties { get; }

        public abstract ISaveable ToInstance();

        IHandleProperties IHandleModel.Properties => (IHandleProperties)Properties;

        public abstract HandleModel Copy();

        protected T CopyTo<T>(T destination)
            where T : HandleModel
        {
            destination.Location = Location;

            destination.Handle = Handle is null
                ? null
                : new()
                {
                    TitanId = Handle.TitanId,
                    Type = Handle.Type
                };

            ((HandleProperties)Properties)
                .CopyTo((HandleProperties)destination.Properties);

            return destination;
        }

        public T ToInstance<T>()
        {
            return (T)ToInstance();
        }
    }
}
