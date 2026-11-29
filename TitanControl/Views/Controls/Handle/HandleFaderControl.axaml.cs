using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using System;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Channels;
using System.Windows.Input;
using TitanControl.Logging;
using TitanControl.Models.Control.Handle.Data;
using TitanControl.Views.Controls.Layout.Grid;

namespace TitanControl.Views.Controls.Handle
{
    [PseudoClasses(":button-pressed")]
    public class HandleFaderControl : HandleBaseControl
    {
        public static readonly StyledProperty<double> CellHeightProperty =
            AvaloniaProperty.Register<HandleFaderControl, double>(nameof(CellHeightProperty), 0d);

        public static readonly StyledProperty<double> CellYSpanProperty =
            AvaloniaProperty.Register<HandleFaderControl, double>(nameof(CellYSpan), 0d);

        public static readonly StyledProperty<double> ValueProperty =
            AvaloniaProperty.Register<HandleFaderControl, double>(nameof(Value), 0d);

        public static readonly StyledProperty<double> SensitivityProperty =
            AvaloniaProperty.Register<HandleFaderControl, double>(nameof(Sensitivity), 1d);

        public static readonly StyledProperty<bool> ButtonEnabledProperty =
            AvaloniaProperty.Register<HandleFaderControl, bool>(nameof(ButtonEnabled), false);

        public static readonly StyledProperty<FaderInteraction> ModeProperty =
            AvaloniaProperty.Register<HandleFaderControl, FaderInteraction>(nameof(Mode));

        public static readonly StyledProperty<FaderCurve> CurveProperty =
            AvaloniaProperty.Register<HandleFaderControl, FaderCurve>(nameof(Curve));

        public static readonly StyledProperty<ICommand?> ButtonPressCommandProperty =
            AvaloniaProperty.Register<HandleButtonControl, ICommand?>(
                nameof(ButtonPressCommand));

        public static readonly StyledProperty<ICommand?> ButtonReleaseCommandProperty =
            AvaloniaProperty.Register<HandleButtonControl, ICommand?>(
                nameof(ButtonReleaseCommand));

        public static readonly StyledProperty<ICommand?> FaderMovedCommandProperty =
            AvaloniaProperty.Register<HandleFaderControl, ICommand?>(nameof(FaderMovedCommand));


        private readonly Transitions _releaseTransitions =
        [
            new DoubleTransition
            {
                Property = Visual.OpacityProperty,
                Duration = TimeSpan.FromMilliseconds(200),
                Easing = new CubicEaseOut()
            }
        ];

        private Border? _pressedOverlay;
        private Border? _info;
        private Border? _fader;
        private Rectangle? _progress;
        private Rectangle? _pill;

        private bool _pointerDown = false;
        private bool _buttonDown = false;
        private double _last = 0;


        public double Min
        {
            get;
            set;
        } = 0;

        public double Max
        {
            get;
            set;
        } = 1.0;
       

        public FaderInteraction Mode
        {
            get => GetValue(ModeProperty);
            set => SetValue(ModeProperty, value);
        }

        public FaderCurve Curve
        {
            get => GetValue(CurveProperty);
            set => SetValue(CurveProperty, value);
        }

        public ICommand? ButtonPressCommand
        {
            get => GetValue(ButtonPressCommandProperty);
            set => SetValue(ButtonPressCommandProperty, value);
        }

        public ICommand? ButtonReleaseCommand
        {
            get => GetValue(ButtonReleaseCommandProperty);
            set => SetValue(ButtonReleaseCommandProperty, value);
        }
        public ICommand? FaderMovedCommand
        {
            get => GetValue(FaderMovedCommandProperty);
            set => SetValue(FaderMovedCommandProperty, value);
        }

        public double Value
        {
            get => GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        public double Sensitivity
        {
            get => GetValue(SensitivityProperty);
            set => SetValue(SensitivityProperty, value);
        }


        public bool ButtonEnabled
        {
            get => GetValue(ButtonEnabledProperty);
            set => SetValue(ButtonEnabledProperty, value);
        }

        public double CellHeight
        {
            get => GetValue(CellHeightProperty);
            set => SetValue(CellHeightProperty, value);
        }

        public double CellYSpan 
        { 
            get => GetValue(CellYSpanProperty); 
            set => SetValue(CellYSpanProperty, value); 
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);

            _pressedOverlay = e.NameScope.Find<Border>("PART_PressedOverlay");
            _info = e.NameScope.Find<Border>("PART_Info");
            _fader = e.NameScope.Find<Border>("PART_Fader");
            _progress = e.NameScope.Find<Rectangle>("PART_FaderProgress");
            _pill = e.NameScope.Find<Rectangle>("PART_FaderPill");

            UpdateFader(new Point());
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == ButtonEnabledProperty)
            {
                Classes.Set("button", (bool)change.NewValue!);
                return;
            }

            if (change.Property == CellHeightProperty 
                || change.Property == CellYSpanProperty)
                UpdateHeight();
        }

        private void UpdateHeight()
        {
            if (_info is null)
                return;

            double infoHeight = CellHeight - 1;
            _info.Height = CellYSpan > 2 ? infoHeight : Bounds.Height / 3;

            UpdateVisual();
        }

        private void HandleButtonEnabled()
        {
            if (_info is null || _pressedOverlay is null)
                return;
        }


        private void HandleButtonPressed(PointerPressedEventArgs e)
        {
            e.Pointer.Capture(this);

            _buttonDown = true;

            if (_pressedOverlay is not null)
            {
                // Press is instant.
                _pressedOverlay.Transitions = null;
                _pressedOverlay.Opacity = 1;
            }

            PseudoClasses.Set(":button-pressed", true);

            ButtonPressCommand?.Execute(null);

            e.Handled = true;
        }
        private void HandleButtonRelease(Avalonia.Input.PointerReleasedEventArgs e)
        {
            PseudoClasses.Set(":button-pressed", false);

            _buttonDown = false;

            if (_pressedOverlay is not null)
            {
                // Release fades smoothly away.
                _pressedOverlay.Transitions = _releaseTransitions;
                _pressedOverlay.Opacity = 0;
            }

            ButtonReleaseCommand?.Execute(null);

            e.Pointer.Capture(null);

            e.Handled = true;
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);

            if (!IsInteractable)
                return;

            if (ButtonEnabled && 
                _info!.Bounds.ContainsExclusive(e.GetCurrentPoint(this).Position))
            {
                HandleButtonPressed(e);
                return;
            } 

            _pointerDown = true;

            e.Pointer.Capture(this);

            UpdateFader(e.GetPosition(_fader));

            e.Handled = true;
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);

            if (!_pointerDown)
                return;

            UpdateFader(e.GetPosition(_fader));

            e.Handled = true;
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);

            if (_buttonDown)
            {
                HandleButtonRelease(e);
                return;
            }

            if (!_pointerDown)
                return;

            _pointerDown = false;
            _last = 0;

            e.Pointer.Capture(null);
            e.Handled = true;
        }

        protected override void OnSizeChanged(SizeChangedEventArgs e)
        {
            base.OnSizeChanged(e);

            UpdateHeight();
            UpdateVisual();
        }

        private void UpdateFader(Point cursor)
        {
            Value = Mode switch
            {
                FaderInteraction.Relative => CalculateRelativeValue(cursor),
                FaderInteraction.Absolute => CalculateAbsouluteValue(cursor),
                _ => 0
            };

            
            UpdateVisual();

            FaderMovedCommand?.Execute(null);
        }

        private double CalculateAbsouluteValue(Point cursor)
        {
            double value = 
                ((_fader!.Bounds.Height - cursor.Y) / _fader.Bounds.Height) * 100d;

            return Math.Max(Math.Min(value, Max), Min);
        }

        private double CalculateRelativeValue(Point cursor)
        {
            if (_last == 0)
            {
                _last = cursor.Y;
                return Value;
            }

            double diff = ((_last - cursor.Y) / _fader!.Bounds.Height) * (100d * Sensitivity);
            _last = cursor.Y;

            return Math.Max(Math.Min(Value + diff, Max), Min);
        }

        private void UpdateVisual()
        {
            if (_progress is null || _fader is null)
                return;

            double valueHeight = _fader!.Bounds.Height * (Value / 100d);
            double pillHeight = (_fader!.Bounds.Height - _pill!.Bounds.Height) * (Value / 100d);

            _progress.Height = valueHeight;
            Canvas.SetBottom(_progress, 0);
            Canvas.SetBottom(_pill, pillHeight);
        }
    }
}