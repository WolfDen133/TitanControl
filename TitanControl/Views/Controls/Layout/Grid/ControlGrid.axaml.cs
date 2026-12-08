using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using TitanControl.Converters;
using TitanControl.Events.Workspace;
using TitanControl.Helper;
using TitanControl.Logging;
using TitanControl.ViewModels.Controls.Handle;
using TitanControl.ViewModels.Workspace;
using TitanControl.ViewModels.Workspace.Controls;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.Views.State;

namespace TitanControl.Views.Controls.Layout.Grid;

[PseudoClasses(":selecting")]
public partial class ControlGrid : UserControl
{
    private GridLayout? _gridLayout;
    private enum Interaction { Select, Add, Move, Copy }
    private Interaction _mode;
    private Avalonia.Input.IPointer? _pointer;
    private Point _start;
    private Rect _destination;
    private Rect _source;
    private bool _valid;
    public bool IsPlacement => _mode != Interaction.Select;
    public bool PlacementValid => _valid;

    public static readonly StyledProperty<string?> TopLeftTextProperty =
    AvaloniaProperty.Register<ControlGrid, string?>(
        nameof(TopLeftText), null);

    public static readonly StyledProperty<int> RowsProperty =
        AvaloniaProperty.Register<ControlGrid, int>(
            nameof(Rows),
            defaultValue: 12);

    public static readonly StyledProperty<int> ColumnsProperty =
        AvaloniaProperty.Register<ControlGrid, int>(
            nameof(Columns),
            defaultValue: 12);

    public static readonly StyledProperty<bool> DisplayLinesProperty =
        AvaloniaProperty.Register<ControlGrid, bool>(
            nameof(DisplayLines),
            defaultValue: true);

    public static readonly StyledProperty<IEnumerable<IWorkspaceControl>> ControlsProperty =
        AvaloniaProperty.Register<ControlGrid, IEnumerable<IWorkspaceControl>>(
            nameof(Controls),
            defaultValue: Array.Empty<IWorkspaceControl>());

    public static readonly StyledProperty<bool> SelectOverProperty =
        AvaloniaProperty.Register<ControlGrid, bool>(
            nameof(SelectOver),
            defaultValue: false);

    public static readonly StyledProperty<bool> SnapSelectionProperty =
        AvaloniaProperty.Register<ControlGrid, bool>(
            nameof(SnapSelection),
            defaultValue: false);

    public static readonly StyledProperty<WorkspaceAction> CurrentActionProperty =
         AvaloniaProperty.Register<ControlGrid, WorkspaceAction>(
             nameof(CurrentAction),
             defaultValue: WorkspaceAction.None);

    public static readonly StyledProperty<ObservableCollection<IWorkspaceControl>> SelectedControlsProperty =
        AvaloniaProperty.Register<ControlGrid, ObservableCollection<IWorkspaceControl>>(
            nameof(SelectedControls),
            defaultValue: new ObservableCollection<IWorkspaceControl>());

    public static readonly StyledProperty<double> CellHeightProperty =
        AvaloniaProperty.Register<ControlGrid, double>(nameof(CellHeight), 0d);


    public static readonly RoutedEvent<RoutedEventArgs> ControlsSelectedEvent = 
        RoutedEvent.Register<ControlGrid, RoutedEventArgs>(
            nameof(ControlsSelected), RoutingStrategies.Bubble);

    public static readonly RoutedEvent<RoutedEventArgs> SelectionCompletedEvent =
        RoutedEvent.Register<ControlGrid, RoutedEventArgs>(
            nameof(SelectionCompleted), RoutingStrategies.Bubble);


    public string? TopLeftText
    {
        get => GetValue(TopLeftTextProperty);
        set => SetValue(TopLeftTextProperty, value);
    }

    public int Rows
    {
        get => GetValue(RowsProperty);
        set => SetValue(RowsProperty, value);
    }

    public int Columns
    {
        get => GetValue(ColumnsProperty);
        set => SetValue(ColumnsProperty, value);
    }

    public IEnumerable<IWorkspaceControl> Controls
    {
        get => GetValue(ControlsProperty);
        set => SetValue(ControlsProperty, value);
    }

    public ObservableCollection<IWorkspaceControl> SelectedControls
    {
        get => GetValue(SelectedControlsProperty);
        set => SetValue(SelectedControlsProperty, value);
    }

    public bool DisplayLines
    {
        get => GetValue(DisplayLinesProperty);
        set => SetValue(DisplayLinesProperty, value);
    }

    public bool SelectOver
    {
        get => GetValue(SelectOverProperty);
        set => SetValue(SelectOverProperty, value);
    }

    public bool SnapSelection
    {
        get => GetValue(SnapSelectionProperty);
        set => SetValue(SnapSelectionProperty, value);
    }

    public WorkspaceAction CurrentAction
    {
        get => GetValue(CurrentActionProperty);
        set => SetValue(CurrentActionProperty, value);
    }

    public double CellHeight
    {
        get => GetValue(CellHeightProperty);
        set => SetValue(CellHeightProperty, value);
    }

    public event EventHandler<RoutedEventArgs> ControlsSelected
    {
        add => AddHandler(ControlsSelectedEvent, value);
        remove => RemoveHandler(ControlsSelectedEvent, value);
    }

    public event EventHandler<RoutedEventArgs> SelectionCompleted
    {
        add => AddHandler(SelectionCompletedEvent, value);
        remove => RemoveHandler(SelectionCompletedEvent, value);
    }

    public Rect SelectedArea => _destination;

    public ControlGrid()
    {
        InitializeComponent();
        AddHandler(Avalonia.Input.InputElement.PointerPressedEvent, Pressed, RoutingStrategies.Tunnel);
        AddHandler(Avalonia.Input.InputElement.PointerMovedEvent, Moved, RoutingStrategies.Tunnel);
        AddHandler(Avalonia.Input.InputElement.PointerReleasedEvent, Released, RoutingStrategies.Tunnel);
        Loaded += (_, _) =>
        {
            _gridLayout = this.GetVisualDescendants().OfType<GridLayout>().First();
            _gridLayout.IsSelectionEnabled = false;
            CellHeight = _gridLayout.GetCellSize().Height;
        };
        Unloaded += (_, _) => { CancelGesture(); _gridLayout = null; };
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BoundsProperty && _gridLayout != null)
            CellHeight = _gridLayout.GetCellSize().Height;
        if (change.Property == EditMode.IsEnabledProperty && !EditMode.GetIsEnabled(this))
        {
            CancelGesture();
            ClearSelection();
        }
    }

    public void SetInteraction(WorkspaceAction action, bool selected)
    {
        CancelGesture();
        _mode = action switch
        {
            WorkspaceAction.Add => Interaction.Add,
            WorkspaceAction.Move when selected => Interaction.Move,
            WorkspaceAction.Copy when selected => Interaction.Copy,
            _ => Interaction.Select
        };
        PseudoClasses.Set(":selecting", IsPlacement);
        foreach (var c in Controls)
        {
            c.EditState &= ~ControlEditState.OthersMoving;
            if (IsPlacement && (_mode == Interaction.Add || !SelectedControls.Contains(c)))
                c.EditState |= ControlEditState.OthersMoving;
        }
        if (_mode is Interaction.Move or Interaction.Copy)
        {
            var items = SelectedControls.Select(c => Location(c)).ToArray();
            _source = new Rect(items.Min(r => r.X), items.Min(r => r.Y),
                items.Max(r => r.Right) - items.Min(r => r.X),
                items.Max(r => r.Bottom) - items.Min(r => r.Y));
        }
    }

    private static Rect Location(IWorkspaceControl c) => new(c.Location.X, c.Location.Y, c.Location.Width, c.Location.Height);
    private bool Enabled => _gridLayout != null && EditMode.GetIsEnabled(this) && Rows > 0 && Columns > 0 && _gridLayout.Bounds.Width > 0 && _gridLayout.Bounds.Height > 0;
    private double CW => _gridLayout!.Bounds.Width / Columns;
    private double CH => _gridLayout!.Bounds.Height / Rows;
    private Point Cell(Point p) => new(Math.Clamp(Math.Floor(p.X / CW), 0, Columns - 1), Math.Clamp(Math.Floor(p.Y / CH), 0, Rows - 1));
    private static Rect Area(Point a, Point b) => new(Math.Min(a.X,b.X), Math.Min(a.Y,b.Y), Math.Abs(a.X-b.X), Math.Abs(a.Y-b.Y));
    private Rect Pixels(Rect r) => new(r.X * CW, r.Y * CH, r.Width * CW, r.Height * CH);

    private void Pressed(object? sender, PointerPressedEventArgs e)
    {
        if (_gridLayout is null)
            return;

        if (!e.GetCurrentPoint(_gridLayout).Properties.IsLeftButtonPressed)
            return;

        // Handle double-click independently of edit mode.
        if (e.ClickCount == 2 &&
            ReferenceEquals(e.Source, _gridLayout))
        {
            e.Handled = true;

            CancelGesture();

            _gridLayout.RequestEditModeToggle();

            return;
        }

        // Selection and placement require edit mode.
        if (!Enabled || _pointer != null)
            return;

        _start = e.GetPosition(_gridLayout);
        _pointer = e.Pointer;

        e.Pointer.Capture(this);

        UpdateGesture(_start);

        e.Handled = true;
    }

    private void Moved(object? sender, Avalonia.Input.PointerEventArgs e)
    {
        if (!Enabled) return;
        if (_pointer == e.Pointer || (_pointer == null && _mode is Interaction.Move or Interaction.Copy))
            UpdateGesture(e.GetPosition(_gridLayout));
        if (_pointer == e.Pointer) e.Handled = true;
    }

    private void Released(object? sender, Avalonia.Input.PointerReleasedEventArgs e)
    {
        if (_pointer != e.Pointer) return;
        if (Enabled) UpdateGesture(e.GetPosition(_gridLayout));
        _pointer = null;
        e.Pointer.Capture(null);
        e.Handled = true;
        Selection.Opacity = 0;
        PreviewCanvas.Children.Clear();
        if (!Enabled) return;
        if (IsPlacement)
        {
            if (_valid) RaiseEvent(new RoutedEventArgs(SelectionCompletedEvent));
        }
        else if (SelectedControls.Count > 0)
            RaiseEvent(new RoutedEventArgs(ControlsSelectedEvent));
    }

    protected override void OnPointerCaptureLost(Avalonia.Input.PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (_pointer == e.Pointer) CancelGesture();
    }

    private void CancelGesture()
    {
        var pointer = _pointer;
        _pointer = null;
        if (pointer?.Captured == this) pointer.Capture(null);
        if (Selection != null) Selection.Opacity = 0;
        PreviewCanvas?.Children.Clear();
        _valid = false;
    }

    private void UpdateGesture(Point p)
    {
        if (_mode == Interaction.Select)
        {
            var area = Area(_start, p);
            foreach (var c in Controls)
            {
                var bounds = Pixels(Location(c));
                bool hit = area.Width < 1 && area.Height < 1 ? bounds.Contains(p) : bounds.Intersects(new Rect(area.X, area.Y, Math.Max(1,area.Width), Math.Max(1,area.Height)));
                if (hit && !SelectedControls.Contains(c)) SelectedControls.Add(c);
                if (!hit) SelectedControls.Remove(c);
                if (hit) c.EditState |= ControlEditState.Selected;
                else c.EditState &= ~ControlEditState.Selected;
            }
            Draw(area, true);
            return;
        }
        var cell = Cell(p);
        if (_mode == Interaction.Add)
        {
            var a = Area(Cell(_start), cell);
            _destination = new Rect(a.X,a.Y,a.Width+1,a.Height+1);
        }
        else _destination = new Rect(cell.X,cell.Y,_source.Width,_source.Height);
        var targets = _mode == Interaction.Add ? new[] { _destination } : SelectedControls.Select(c => Target(c)).ToArray();
        _valid = targets.All(r => r.X >= 0 && r.Y >= 0 && r.Right <= Columns && r.Bottom <= Rows &&
            !Controls.Any(c => !(_mode == Interaction.Move && SelectedControls.Contains(c)) && Overlaps(Location(c), r)));
        Draw(Pixels(_destination), _valid);
        PreviewCanvas.Children.Clear();
        if (_mode is Interaction.Move or Interaction.Copy)
        {
            foreach (var container in _gridLayout!.Children.OfType<ContentPresenter>())
            {
                if (container.Content is not IWorkspaceControl c || !SelectedControls.Contains(c)) continue;
                var r = Pixels(Target(c));
                var ghost = new Border { Width = r.Width, Height = r.Height, Opacity = .65,
                    Background = new VisualBrush { Visual = container }, IsHitTestVisible = false };
                Canvas.SetLeft(ghost,r.X); Canvas.SetTop(ghost,r.Y);
                PreviewCanvas.Children.Add(ghost);
            }
        }
    }

    private static bool Overlaps(Rect a, Rect b) => a.X < b.Right && a.Right > b.X && a.Y < b.Bottom && a.Bottom > b.Y;

    private Rect Target(IWorkspaceControl c) => new(c.Location.X + _destination.X - _source.X, c.Location.Y + _destination.Y - _source.Y, c.Location.Width, c.Location.Height);
    private void Draw(Rect r, bool valid)
    {
        Canvas.SetLeft(Selection,r.X); Canvas.SetTop(Selection,r.Y);
        Selection.Width = r.Width; Selection.Height = r.Height;
        Selection.BorderBrush = valid ? ResourceHelper.GetThemeBrush("SelectionFocusBrush") : Brushes.Red;
        Selection.Opacity = 1;
    }

    public void ClearSelection()
    {
        foreach (var c in Controls) c.EditState &= ~(ControlEditState.Selected | ControlEditState.OthersMoving);
        SelectedControls.Clear();
        PseudoClasses.Set(":selecting", false);
    }
}
