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
            _commandMap.Clear();

            _commandMap.Add((HandleType.None, HandleKeyProfile.None), new()
            {
                [CommandEvent.ButtonDown] = _ => Task.CompletedTask,
                [CommandEvent.ButtonUp] = _ => Task.CompletedTask,
            });

            HandleType[] playbackTypes =
            [
                HandleType.Cue,
                HandleType.CueList,
                HandleType.Chase
            ];

            foreach (var handleType in playbackTypes)
            {
                // Flash
                _commandMap.Add((handleType, HandleKeyProfile.Flash), new()
                {
                    [CommandEvent.ButtonDown] =
                        handle => OnFlashChangedAsync(handle, true),

                    [CommandEvent.ButtonUp] =
                        handle => OnFlashChangedAsync(handle, false),
                });

                // Timed flash
                _commandMap.Add((handleType, HandleKeyProfile.TimedFlash), new()
                {
                    [CommandEvent.ButtonDown] =
                        handle => OnTimedFlashChangedAsync(handle, true),

                    [CommandEvent.ButtonUp] =
                        handle => OnTimedFlashChangedAsync(handle, false),
                });

                // Latch
                _commandMap.Add((handleType, HandleKeyProfile.Latch), new()
                {
                    [CommandEvent.ButtonDown] =
                        handle => _session!.Playbacks.ToggleLatch(handle),
                });

                // Kill
                _commandMap.Add((handleType, HandleKeyProfile.Kill), new()
                {
                    [CommandEvent.ButtonDown] =
                        handle => _session!.Playbacks.Kill(handle),
                });

                // Release
                _commandMap.Add((handleType, HandleKeyProfile.Release), new()
                {
                    [CommandEvent.ButtonDown] =
                        handle => _session!.Playbacks.Release(handle),
                });
            }

            // Cue list and chase transport controls
            foreach (var handleType in new[]
            {
        HandleType.CueList,
        HandleType.Chase
    })
            {
                _commandMap.Add((handleType, HandleKeyProfile.Go), new()
                {
                    [CommandEvent.ButtonDown] =
                        handle => _session!.CueLists.Play(handle),
                });

                _commandMap.Add((handleType, HandleKeyProfile.Stop), new()
                {
                    [CommandEvent.ButtonDown] =
                        handle => _session!.CueLists.Pause(handle),
                });

                _commandMap.Add((handleType, HandleKeyProfile.GoBack), new()
                {
                    [CommandEvent.ButtonDown] =
                        handle => _session!.CueLists.GoBack(handle),
                });
            }

            // Master flash
            foreach (var handleType in new[]
            {
                HandleType.Master,
                HandleType.Rate
            })
            {
                _commandMap.Add((handleType, HandleKeyProfile.Flash), new()
                {
                    [CommandEvent.ButtonDown] =
                        handle => _session!.Masters.Flash(handle),

                    [CommandEvent.ButtonUp] =
                        handle => _session!.Masters.ClearFlash(handle),
                });
            }

            // BPM master tap tempo
            _commandMap.Add((HandleType.Rate, HandleKeyProfile.TapTempo), new()
            {
                [CommandEvent.ButtonDown] =
                    handle => _session!.Masters.TapTempo(handle),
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
