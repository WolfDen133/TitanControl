using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using TitanControl.Logging;
using TitanControl.Services.Command.Action;
using TitanControl.Services.Session;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.Views.Controls.Toolbar.Button;
using TitanControl.WebAPI;
using TitanControl.WebAPI.Data;
using TitanControl.WebAPI.Data.Model;
using ApiHandle = TitanControl.WebAPI.Data.Model.Handle;

namespace TitanControl.Services.Command.Map
{
    public class ButtonCommandMap : ICommandMap<HandleKeyProfile>
    {
        private ISessionService _service;
        private Titan? _session => _service.CurrentSession?.Api;

        private readonly Dictionary<(HandleType, HandleKeyProfile), Dictionary<CommandEvent, Func<HandleReference, Task>>> _commandMap = new();

        public ButtonCommandMap(ISessionService service)
        {
            _service = service;
        }

        public async Task Initialize()
        {
            RegisterMaps();
        }

        public void RegisterMaps()
        {
            _commandMap.Add((HandleType.None, HandleKeyProfile.None), new()
            {
                [CommandEvent.ButtonDown] = async (handleReference) => Log.Debug("Button down"),
                [CommandEvent.ButtonUp] = async (handleReference) => Log.Debug("Button up"),
            });

            _commandMap.Add((HandleType.Cue, HandleKeyProfile.Flash), new()
            {
                [CommandEvent.ButtonDown] = async (handleReference) => await OnFlashChangedAsync(handleReference, true),
                [CommandEvent.ButtonUp] = async (handleReference) => await OnFlashChangedAsync(handleReference, false),
            });

            _commandMap.Add((HandleType.Cue, HandleKeyProfile.TimedFlash), new()
            {
                [CommandEvent.ButtonDown] = async (handleReference) => await OnTimedFlashChangedAsync(handleReference, true),
                [CommandEvent.ButtonUp] = async (handleReference) => await OnTimedFlashChangedAsync(handleReference, false),
            });

            _commandMap.Add((HandleType.Rate, HandleKeyProfile.TapTempo), new()
            {
                [CommandEvent.ButtonDown] = async (HandleReference) => await _session!.Masters.TapTempo(HandleReference)
            });
        }

        public Task ExecuteAsync(HandleKeyProfile profile, ApiHandle? handle, ICommandAction action)
        {
            if (_session is null)
                return Task.CompletedTask;

            if (!_commandMap.TryGetValue((handle?.Type ?? HandleType.None, profile), out var command))
            {
                Log.Warning($"No command found for the { profile } profile and { handle?.Type ?? HandleType.None } handle.", "ButtonCommandMap");

                return Task.CompletedTask;
            }

            if (!command.TryGetValue(action.Event, out Func<HandleReference, Task>? value))
            {
                Log.Warning($"No event specifed in the command for the {profile} profile and {handle?.Type ?? HandleType.None} handle.", "ButtonCommandMap");

                return Task.CompletedTask;
            }

            return value(HandleReference.FromTitanId(handle?.TitanId ?? -1));
        }

        private async Task OnFirePressedAsync(HandleReference handle)
        {
            try
            {
                await _session!.Playbacks.Fire(handle);
            }
            catch (Exception ex)
            {
                Log.Error(ex.Message);
            }
        }

        private async Task OnKillPressedAsync(HandleReference handle)
        {
            try
            {
                await _session!.Playbacks.Kill(handle);
            }
            catch (Exception ex)
            {
                Log.Error(ex.Message);
            }
        }

        private async Task OnLatchPressedAsync(HandleReference handle)
        {
            try
            {
                await _session!.Playbacks.ToggleLatch(handle);
            }
            catch (Exception ex)
            {
                Log.Error(ex.Message);
            }
        }

        private async Task OnFlashChangedAsync(HandleReference handle, bool pressed)
        {
            try
            {
                if (pressed)
                {
                    await _session!.Playbacks.FlashDown(handle);
                }
                else
                {
                    await _session!.Playbacks.FlashUp(handle);
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex.Message);
            }
        }

        private async Task OnTimedFlashChangedAsync(HandleReference handle, bool pressed)
        {
            try
            {
                if (pressed)
                {
                    await _session!.Playbacks.TimedFlashDown(handle);
                }
                else
                {
                    await _session!.Playbacks.TimedFlashUp(handle);
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex.Message);
            }
        }
    }
}
