using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.Models.Control.Handle.Properties.Data;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.WebAPI.Data;

namespace TitanControl.Models.Control.Handle
{
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
    [JsonDerivedType(typeof(ButtonModel), "button")]
    [JsonDerivedType(typeof(FaderModel), "fader")]
    public interface IHandleModel : IControlModel
    {
        
        HandleAssignment? Handle { get; set; }
        IHandleProperties Properties { get; }
    }
}
