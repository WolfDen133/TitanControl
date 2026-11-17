using System;
using System.Drawing;
using System.Text.Json.Serialization;
using TitanControl.Models.Control.Handle;
using TitanControl.Models.Control.Workspace;
using TitanControl.Services.Session;
using TitanControl.WebAPI.Data;

namespace TitanControl.Models.Control
{
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
    [JsonDerivedType(typeof(GroupControlModel), "group")]
    [JsonDerivedType(typeof(ButtonModel), "button")]
    [JsonDerivedType(typeof(FaderModel), "fader")]
    public interface IControlModel : ISaveModel
    {
        Guid Id { get; init; }

        ControlId ControlId { get; }
        Rectangle Location { get; set; }

        T ToInstance<T>();
    }
}
