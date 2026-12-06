using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using TitanControl.Logging;
using TitanControl.Models.Control.Handle.Properties.Data;
using TitanControl.Services.Command.Action;
using TitanControl.Services.Session;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.Views.Controls.Toolbar.Button;
using TitanControl.WebAPI;
using TitanControl.WebAPI.Data;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.Queue.Continuous;
using ApiHandle = TitanControl.WebAPI.Data.Model.Handle;

namespace TitanControl.Services.Command.Map
{
    public class FaderCommandMap : ICommandMap<FaderRole>
    {
        private const string LoggingCategory = "FaderCommandMap";

        private ISessionService _service;
        private Titan? _session => _service.CurrentSession?.Api;

        private readonly Dictionary<(HandleType, FaderRole), Dictionary<CommandEvent, Func<HandleReference, double, Task>>> _commandMap = new();

        public FaderCommandMap(ISessionService service)
        {
            _service = service;
        }

        public async Task Initialize()
        {
            RegisterMaps();
        }

        public void RegisterMaps()
        {
            _commandMap.Add((HandleType.Cue, FaderRole.Playback), new()
            {
                [CommandEvent.FaderMove] = SetPlaybackLevelAsync,
            });
        }

        public Task ExecuteAsync(FaderRole profile, ApiHandle? handle, ICommandAction action)
        {
            if (_session is null)
                return Task.CompletedTask;

            if (!_commandMap.TryGetValue((handle?.Type ?? HandleType.None, profile), out var command))
            {
                Log.Warning($"No command found for the { profile } profile and { handle?.Type ?? HandleType.None } handle.", LoggingCategory);

                return Task.CompletedTask;
            }

            if (!command.TryGetValue(action.Event, out Func<HandleReference, double, Task>? value))
            {
                Log.Warning($"No event specifed in the command for the {profile} profile and {handle?.Type ?? HandleType.None} handle.", LoggingCategory);

                return Task.CompletedTask;
            }

            if (action.Data is not double data)
            {
                Log.Warning($"The data specifed for {profile}:{handle?.Type ?? HandleType.None} is invalid, expected {typeof(double)}.", LoggingCategory);

                return Task.CompletedTask;
            }

            return value(HandleReference.FromTitanId(handle?.TitanId ?? -1), data);
        }

        private async Task SetPlaybackLevelAsync(HandleReference handle, double level)
        {
            try
            {
                var result = await _session?.Playbacks.Play(
                    handle,
                    Math.Clamp(level, 0.0, 1.0))!;

                if (result == ContinuousUpdateResult.Superseded)
                    return;

                // Latest command was successfully sent.
            }
            catch (OperationCanceledException)
            {
                // Operation cancelled.
            }
            catch (Exception ex)
            {
                Log.Error(ex.Message);
            }
        }
    }
}
