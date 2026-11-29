using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Models.Control;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.Services.Handle;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.WebAPI.Data;

namespace TitanControl.ViewModels.Page.Options.Editor
{
    public sealed class PropertyEditorContext
    {
        public IHandleControl Control { get; }

        public HandleProperties Properties =>
            Control.Properties;

        public ControlId ControlId =>
            Control.ControlId;

        public HandleType HandleType { get; }
        public IHandleCapabilityProvider CapabilityProvider { get; }

        public IHandleCapabilityProvider Capabilities 
            => CapabilityProvider.GetCapabilities(HandleType);

        public PropertyEditorContext(
            IHandleControl control,
            HandleType handleType,
            IHandleCapabilityProvider capabilityProvider)
        {
            Control = control;
            HandleType = handleType;
            CapabilityProvider = capabilityProvider;
        }
    }
}
