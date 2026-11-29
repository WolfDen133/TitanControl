using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.ViewModels.Page.Options.Editor.Generic;

namespace TitanControl.ViewModels.Page.Options.Editor.Appearance
{
    public sealed class ShowStatusEditorModel : BooleanEditorModel
    {
        public override string Name => "Show Feedback";
        public override string? Description => "Display the active state of the handle.";

        public ShowStatusEditorModel(
            PropertyEditorContext context)
            : base(
                  context,
                  nameof(HandleProperties.ShowStatus),
                  () => context.Properties.ShowStatus,
                  value => context.Properties.ShowStatus = value)
        {
        }
    }
}
