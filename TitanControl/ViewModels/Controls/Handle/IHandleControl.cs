using Avalonia.Controls;
using System.Drawing;
using System.Threading.Tasks;
using TitanControl.Models.Control;
using TitanControl.Models.Control.Handle;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.Services.Handle.Command.Action;
using TitanControl.Services.Handle.Command.Map;
using TitanControl.Services.Session;
using TitanControl.WebAPI.Data;
using TitanControl.WebAPI.Data.Model;
using HandleInformation = TitanControl.WebAPI.Data.Model.Handle;

namespace TitanControl.ViewModels.Workspace.Controls.Handle
{
    public interface IHandleControl : IWorkspaceControl
    {
        
        IHandleModel Model { get; }
        int? TitanId { get; }
        HandleType HandleType { get; }
        string? UserNumber { get; }
        string? Legend { get; }
        string? Halo { get; }
        string? Icon { get; }
        HandleProperties Properties { get; }
        HandleKeyProfile KeyProfile { get; set; }
        ICommandMap? CommandMap { get; set; }
        HandleInformation? HandleInformation { get; set; }

        Task ExecuteAsync(ICommandAction action);
    }

    public interface IHandleControl<TModel> : IHandleControl
        where TModel : IHandleModel
    {
        new TModel Model { get; }
    }
}
