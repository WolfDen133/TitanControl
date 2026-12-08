using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using ShimSkiaSharp.Editing;
using System;
using System.Collections.Generic;
using TitanControl.Events.Workspace;
using TitanControl.Logging;
using TitanControl.ViewModels.Workspace;
using TitanControl.Views.Controls.Layout.Grid;
using TitanControl.Views.Controls.Toolbar;
using TitanControl.Views.State;

namespace TitanControl.Views
{
    public partial class WorkspaceView : UserControl
    {
        private const string LoggingCategory = "WorkspaceView";

        public static readonly RoutedEvent<WorkspaceActionEventArgs> ActionChangedEvent =
            RoutedEvent.Register<WorkspaceView, WorkspaceActionEventArgs>(
                nameof(ActionChanged), 
                RoutingStrategies.Tunnel);

        public WorkspaceViewModel Model
        {
            get
            {
                if (DataContext is not WorkspaceViewModel m)
                    throw new InvalidOperationException($"Could not find valid data context for {nameof(WorkspaceView)}.");

                return m;
            }
        }

        public event EventHandler<WorkspaceActionEventArgs> ActionChanged
        {
            add => AddHandler(ActionChangedEvent, value, RoutingStrategies.Tunnel);
            remove => RemoveHandler(ActionChangedEvent, value);
        }

        public WorkspaceView()
        {
            InitializeComponent();
        }

        private WorkspaceViewModel? _subscribed;
        private bool _executing;

        protected override void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);
            if (Design.IsDesignMode || _subscribed != null) return;
            _subscribed = Model;
            Model.PropertyChanged += Model_PropertyChanged;
            PART_ControlGrid.ControlsSelected += ControlsSelected;
            PART_ControlGrid.SelectionCompleted += PlacementCompleted;
            Configure();
        }

        protected override void OnUnloaded(RoutedEventArgs e)
        {
            if (_subscribed != null) _subscribed.PropertyChanged -= Model_PropertyChanged;
            _subscribed = null;
            PART_ControlGrid.ControlsSelected -= ControlsSelected;
            PART_ControlGrid.SelectionCompleted -= PlacementCompleted;
            base.OnUnloaded(e);
        }

        private void Model_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(Model.Action)) return;
            RaiseEvent(new WorkspaceActionEventArgs(ActionChangedEvent, Model.Action));
            if (!_executing) Configure();
        }

        private void Configure()
        {
            var action = Model.Action;
            bool selected = Model.SelectedControls.Count > 0;
            PART_ControlGrid.SetInteraction(action, selected);
            if (selected && action is WorkspaceAction.Assign or WorkspaceAction.Options or WorkspaceAction.Remove)
                Execute(null);
        }

        private void ControlsSelected(object? sender, RoutedEventArgs e) => Configure();

        private void PlacementCompleted(object? sender, RoutedEventArgs e)
        {
            if (PART_ControlGrid.IsPlacement && PART_ControlGrid.PlacementValid)
                Execute(PART_ControlGrid.SelectedArea);
        }

        private void Execute(Rect? area)
        {
            if (_executing || Model.Action == WorkspaceAction.None) return;
            _executing = true;
            try { Model.ExecuteAction(area); }
            finally
            {
                _executing = false;
                PART_ControlGrid.SetInteraction(Model.Action, Model.SelectedControls.Count > 0);
            }
        }
    }
}
