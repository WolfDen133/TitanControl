using System.Threading.Tasks;
using TitanControl.Services.Command.Action;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.WebAPI.Data;
using ApiHandle = TitanControl.WebAPI.Data.Model.Handle;

namespace TitanControl.Services.Command.Map
{
    public interface ICommandMap<TProfile> : ICommandMap
    {
        Task ExecuteAsync(
            TProfile profile,
            ApiHandle? handle,
            ICommandAction action);

        Task ICommandMap.ExecuteAsync()
        {
            return default!;
        }
    }

    public interface ICommandMap
    {
        Task Initialize();

        Task ExecuteAsync();
    }
}
