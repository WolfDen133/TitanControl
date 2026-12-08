using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using Humanizer;
using ShimSkiaSharp.Editing;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.Tracing;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TitanControl.Events.Workspace;
using TitanControl.Logging;
using TitanControl.Models.Control;
using TitanControl.Models.Control.Handle;
using TitanControl.Models.Workspace;
using TitanControl.Services.Command;
using TitanControl.Services.Session;
using TitanControl.Services.Workspace;
using TitanControl.ViewModel;
using TitanControl.ViewModels.Controls.Toolbar;
using TitanControl.ViewModels.Page;
using TitanControl.ViewModels.Workspace.Controls;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.Views.Controls.Toolbar.Button;
using TitanControl.Views.State;
using TitanControl.WebAPI;
using TitanControl.WebAPI.Data;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.State.Events;
using TitanControl.WebAPI.State.Snapshots;

namespace TitanControl.ViewModels.Workspace
{
    public class WorkspaceViewModel : BaseViewModel, IAsyncDisposable
    {
        private const string LoggingCategory = "Workspace ViewModel";

        private readonly IWorkspaceService _workspaceService;
        private readonly ISessionService _sessionService;
        private readonly ICommandService _commandService;

        private readonly ToolbarModel _toolbar;

        private Titan? _titan;
        private IDisposable? _handleSubscription;

        public bool ActionAvailable = false;
        public bool Latch = false;
        private bool _waitingForHandles = false;

        private WorkspaceAction _action = WorkspaceAction.None;
        private ControlId _addingControlType;

        public bool IsSelecting => Action != WorkspaceAction.None;

        public WorkspaceAction Action 
        { 
            get => _action;
            set
            {
                SetProperty(ref _action, value);
                OnPropertyChanged(nameof(IsSelecting));    
            }
        }

        public ObservableCollection<IWorkspaceControl> SelectedControls { get; set; } = [];

        public ObservableCollection<IWorkspaceControl> Controls { get; } = [];

        public WorkspaceModel CurrentWorkspace => _workspaceService.CurrentWorkspace;

        public event EventHandler<PageRequestedEventArgs>? RequestPage;

        public WorkspaceViewModel(
            IWorkspaceService workspaceService, 
            ISessionService sessionService, 
            ICommandService commandService,
            ToolbarModel toolbarModel)
        {
            _workspaceService = workspaceService;
            _sessionService = sessionService;
            _commandService = commandService;
            _toolbar = toolbarModel;
        }

        public override Task InitializeAsync()
        {
            LoadControls();

            SelectedControls.CollectionChanged += SelectedControls_CollectionChanged;

            Log.Information($"Loaded {Controls.Count} controls into workspace", LoggingCategory);

            _sessionService.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(_sessionService.CurrentSession) &&
                    _sessionService.CurrentSession is TitanSession session)
                {
                    session.PropertyChanged += (s, e) =>
                    {
                        if (e.PropertyName == nameof(session.State) && 
                            session.IsConnected)
                        {
                            Attach(session.Api!);

                            var worker = new Thread(RefreshFromCache);
                        }

                    };
                }
            };

            return Task.CompletedTask;
        }

        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);

            if (e.PropertyName != nameof(Action))
                return;

            if (SelectedControls.Any() && Action == WorkspaceAction.None)
            {
                _toolbar.ShowAvailable();
                ActionAvailable = true;
                return;
            }

            _toolbar.ShowAvailable(false);
            ActionAvailable = false;
        }

        private void SelectedControls_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            if (SelectedControls.Any() && Action == WorkspaceAction.None)
            {
                _toolbar.ShowAvailable();
                ActionAvailable = true;
                return;
            }

            _toolbar.ShowAvailable(false);
            ActionAvailable = false;
        }

        private void OnHandleChanged(
            object? sender,
            StateChangedEventArgs<HandleSnapshot> e)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (_titan is null ||
                    !ReferenceEquals(
                        sender, _titan.State))
                {
                    return;
                }

                var current = _titan.State.GetHandle(
                    e.TitanId,
                    e.Endpoint);

                if (current is null)
                    return;

                UpdateHandle(current);
            });
        }

        public void LoadControls()
        {
            foreach (var model in CurrentWorkspace.Controls)
                AddControl(model.ToInstance<IWorkspaceControl>());
        }

        private void AddControl(IWorkspaceControl control)
        {
            if (control is IHandleControl handleModel)
            {
                handleModel.CommandMap = _commandService.Get(handleModel.ControlId);
            }

            Controls.Add(control);
        }

        private void RemoveControl(IWorkspaceControl control)
        {
            Controls.Remove(control);
        }

        public void ClearControls()
        {
            Controls.Clear();
        }

        public void ClearSelection()
        {
            foreach (var control in SelectedControls)
            {
                if (control.EditState.HasFlag(ViewModels.Controls.Handle.ControlEditState.Selected))
                    control.EditState &= ~ViewModels.Controls.Handle.ControlEditState.Selected;
            }    

            SelectedControls.Clear();
        }

        public void RefreshFromCache()
        {
            Log.Debug($"{_titan?.State.CachedHandleCount} handles monitored.");

            if (_titan?.State.CachedHandleCount < 1)
                return;
            
            var handles = _titan?.State.GetHandles();

            foreach (var handle in handles!)
            {
                Log.Debug($"Handle information: {handle.TitanId}, {handle.Legend}");
            }

            Thread.Sleep(2000);
        }

        public void UpdateHandle(HandleSnapshot handle)
        {
            // TODO
        }


        public void ToolButtonClicked(ButtonId id, ButtonAction action)
        {
            if (id == ButtonId.Latch)
            {
                Latch = action == ButtonAction.ToggleDown ? true : false;
                return;
            }

            var workspaceAction = id switch
            {
                ButtonId.AddButton => WorkspaceAction.Add,
                ButtonId.AddFader => WorkspaceAction.Add,
                ButtonId.Remove => WorkspaceAction.Remove,
                ButtonId.Assign => WorkspaceAction.Assign,
                ButtonId.Copy => WorkspaceAction.Copy,
                ButtonId.Move => WorkspaceAction.Move,
                ButtonId.Options => WorkspaceAction.Options,
                _ => WorkspaceAction.None
            };

            if (!_toolbar.ContextButtons.Any(b => b.Id == id))
                return;

            _addingControlType = id switch
            {
                ButtonId.AddButton => ControlId.Button,
                ButtonId.AddFader => ControlId.Fader,
                _ => ControlId.None
            };

            if (action == ButtonAction.ToggleDown)
                Action = workspaceAction;
            else
            {
                HandleActionCancel(workspaceAction, false);
                Action = WorkspaceAction.None;

                var openPage = workspaceAction switch
                {
                    WorkspaceAction.Assign => PageId.HandleBrowser,
                    WorkspaceAction.Options => PageId.Options,
                    _ => PageId.None
                };

                if (openPage != PageId.None)
                {
                    RequestPage?.Invoke(this, new()
                    {
                        Page = openPage,
                        Opening = false
                    });
                }
            }

            Log.Debug($"Workspace action {Action} selected.", LoggingCategory);
        }

        public void HandleActionCancel(WorkspaceAction action, bool release = true, bool overrideRelease = false)
        {
            if (!overrideRelease ? !Latch && release : release)
            {
                _toolbar.ReleaseToggleSoft(ActionToButton(action));
                Action = WorkspaceAction.None;
            }
        }

        public void HandleActionCompleted(bool clear = true)
        {
            if (clear)
                ClearSelection();

            var old = Action;
            Action = WorkspaceAction.None;

            if (Latch)
            {
                Action = old;
                Log.Debug($"Action {old} completed, action latched.", LoggingCategory);
                return;
            }

            if (old != WorkspaceAction.None)
                _toolbar.ReleaseToggleSoft(ActionToButton(old));

            Log.Debug($"Action {old} completed, action released.", LoggingCategory);
        }

        public void ExecuteAction(Rect? args = null)
        {
            if (Action == WorkspaceAction.None)
                return;

            switch (Action)
            {
                case WorkspaceAction.Add:
                    Add((Rect)args!);
                    HandleActionCompleted();
                    break;

                case WorkspaceAction.Copy:
                    Copy((Rect)args!);
                    HandleActionCompleted();
                    break;

                case WorkspaceAction.Move:
                    Move((Rect)args!);
                    HandleActionCompleted();
                    break;

                case WorkspaceAction.Assign:
                    Assign();
                    break;

                case WorkspaceAction.Options:
                    Options();
                    break;

                case WorkspaceAction.Remove:
                    Remove();
                    HandleActionCompleted();
                    break;
            } 
        }

        private void Add(Rect at)
        {
            HandleModel controlModel = _addingControlType switch
            {
                ControlId.Fader => new FaderModel(),
                ControlId.Button => new ButtonModel(),
                _ => throw new ArgumentOutOfRangeException(nameof(_addingControlType), $"No control type defined for {_addingControlType}")
            };

            controlModel.Location = 
                new Rectangle(
                    (int)at.X, 
                    (int)at.Y, 
                    (int)at.Width, 
                    (int)at.Height);

            CurrentWorkspace.Controls.Add(controlModel);

            AddControl(controlModel.ToInstance<IHandleControl>());

            Log.Information($"Added new control of type {_addingControlType} to workspace {CurrentWorkspace.Name}", LoggingCategory);
        }

        private void Remove()
        {
            foreach (var control in SelectedControls)
            {
                if (control is not IHandleControl handleControl)
                    return;

                handleControl.EditState &= ~ViewModels.Controls.Handle.ControlEditState.Selected;

                CurrentWorkspace.Controls.Remove((HandleModel)handleControl.Model);
                RemoveControl(handleControl);
            }

            Log.Information($"Removed selected controls from workspace {CurrentWorkspace.Name}", LoggingCategory);
        }

        private void Assign()
        {
            // Action null check
            if (Action == WorkspaceAction.None
                || SelectedControls.Count == 0)
                return;

            RequestPage?.Invoke(this, new()
            {
                Page = PageId.HandleBrowser 
            });

            _waitingForHandles = true;
        }

        private void Options()
        {
            if (Action == WorkspaceAction.None
                || SelectedControls.Count == 0)
                return;

            RequestPage?.Invoke(this, new()
            { 
                Page = PageId.Options 
            });
        
        }

        public void ConfirmAssign(List<Handle> handles)
        {
            if (!_waitingForHandles)
                return;

            _waitingForHandles = false;

            var handle = handles.FirstOrDefault()
                ?? throw new InvalidOperationException("No handle was selected");

            bool hasIcon = !string.IsNullOrEmpty(handle.Icon);

            foreach (var selectedControl in SelectedControls)
            {
                if (selectedControl is not IHandleControl model)
                    continue;

                var properties = model.Properties;

                model.HandleInformation = handle;

                if (properties.IconOverride is null)
                    properties.ShowIcon &= hasIcon;

                if (properties.LegendOverride is null)
                    properties.ShowLegend &= !hasIcon;

                // Preserve ShowHalo and HaloOverride.
            }

            Log.Information(
                $"Set {SelectedControls.Count} controls handle to {handle.Legend}",
                LoggingCategory);
        }

        private void Copy(Rect to)
        {
            if (SelectedControls.Count == 0) return;
            var x = SelectedControls.Min(c => c.Location.X);
            var y = SelectedControls.Min(c => c.Location.Y);
            foreach (var source in SelectedControls.ToArray())
            {
                if (source.Copy() is not IHandleControl copy) continue;
                var loc = source.Location;
                copy.Location = new Rectangle((int)to.X + loc.X - x, (int)to.Y + loc.Y - y, loc.Width, loc.Height);
                copy.EditState &= ~(ViewModels.Controls.Handle.ControlEditState.Selected | ViewModels.Controls.Handle.ControlEditState.OthersMoving);
                CurrentWorkspace.Controls.Add((HandleModel)copy.Model);
                AddControl(copy);
            }
        }

        private void Move(Rect to)
        {
            if (SelectedControls.Count == 0) return;
            var x = SelectedControls.Min(c => c.Location.X);
            var y = SelectedControls.Min(c => c.Location.Y);
            foreach (var control in SelectedControls)
            {
                var loc = control.Location;
                control.Location = new Rectangle((int)to.X + loc.X - x, (int)to.Y + loc.Y - y, loc.Width, loc.Height);
            }
        }

        public ValueTask DisposeAsync()
        {
            Controls.Clear();

            return ValueTask.CompletedTask;
        }

        public void Attach(Titan titan)
        {
            Detach();

            _titan = titan;

            titan.State.HandleChanged += OnHandleChanged;

            _handleSubscription =
                titan.Polling.WatchHandles();

            RefreshFromCache();
        }

        public void Detach()
        {
            if (_titan is not null)
            {
                _titan.State.HandleChanged -=
                    OnHandleChanged;
            }

            _handleSubscription?.Dispose();

            _handleSubscription = null;
            _titan = null;
        }

        public ButtonId ActionToButton(WorkspaceAction action)
        {
            return action switch
            {
                WorkspaceAction.Add => _addingControlType switch
                {
                    ControlId.Button => ButtonId.AddButton,
                    ControlId.Fader => ButtonId.AddFader,
                    ControlId.ColorPicker => ButtonId.AddColorPicker,
                    _ => ButtonId.None,
                },
                WorkspaceAction.Copy => ButtonId.Copy,
                WorkspaceAction.Move => ButtonId.Move,
                WorkspaceAction.Assign => ButtonId.Assign,
                WorkspaceAction.Options => ButtonId.Options,
                WorkspaceAction.Remove => ButtonId.Remove,
                _ => ButtonId.None
            };
        }
    }
}
