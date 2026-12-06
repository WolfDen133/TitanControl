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
            _commandMap.Clear();

            foreach (var handleType in new[]
            {
                HandleType.Cue,
                HandleType.CueList,
                HandleType.Chase
            })
            {
                _commandMap.Add((handleType, FaderRole.Playback), new()
                {
                    [CommandEvent.FaderMove] = SetPlaybackLevelAsync,
                });
            }

            
            _commandMap.Add((HandleType.Rate, FaderRole.Speed), new()
            {
                [CommandEvent.FaderMove] = SetMasterLevelAsync,
            });

            _commandMap.Add((HandleType.Master, FaderRole.Size), new()
            {
                [CommandEvent.FaderMove] = SetMasterLevelAsync,
            });


            _commandMap.Add((HandleType.Group, FaderRole.Size), new()
            {
                [CommandEvent.FaderMove] = SetGroupLevelAsync,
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

        private async Task SetPlaybackLevelAsync(
            HandleReference handle,
            double level)
        {
            await _session!.Playbacks.Play(
                handle,
                Math.Clamp(level, 0d, 1d));
        }

        private async Task SetMasterLevelAsync(
            HandleReference handle,
            double level)
        {
            await _session!.Masters.Level(
                handle,
                (float)Math.Clamp(level, 0d, 1d));
        }

        private Task SetGroupLevelAsync(
            HandleReference handle,
            double level)
        {
            _session!.Groups.Level(
                handle,
                (float)Math.Clamp(level, 0d, 1d));

            return Task.CompletedTask;
        }
    }
}
