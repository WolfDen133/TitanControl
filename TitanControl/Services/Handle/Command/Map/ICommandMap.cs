using System.Threading.Tasks;
using TitanControl.Services.Handle.Command.Action;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.WebAPI.Data;
using ApiHandle = TitanControl.WebAPI.Data.Model.Handle;

namespace TitanControl.Services.Handle.Command.Map
{
    public interface ICommandMap
    {
        Task Initialize();

        Task ExecuteAsync(
            HandleKeyProfile profile,
            ApiHandle? handle,
            ICommandAction action);
    }
}
