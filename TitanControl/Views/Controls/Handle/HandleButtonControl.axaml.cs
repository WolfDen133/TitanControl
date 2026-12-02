using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using System;
using System.Windows.Input;
using TitanControl.Logging;

namespace TitanControl.Views.Controls.Handle
{
    [PseudoClasses(":pressed")]
    public class HandleButtonControl : HandleBaseControl
    {
        private readonly Transitions _releaseOpacityTransitions =
        [
            new DoubleTransition
            {
                Property = OpacityProperty,
                Duration = TimeSpan.FromMilliseconds(200),
                Easing = new CubicEaseOut()
            },
        ];

        private readonly Transitions _releaseBorderTransitions =
        [
            new BrushTransition
            {
                Property = BorderBrushProperty,
                Duration = TimeSpan.FromMilliseconds(200),
                Easing = new CubicEaseOut()
            },
            new BrushTransition
            {
                Property = BackgroundProperty,
                Duration = TimeSpan.FromMilliseconds(200),
                Easing = new CubicEaseOut()
            }
        ];

        private Border? _pressedOverlay;
        private Border? _info;


        public static readonly StyledProperty<ICommand?> PressCommandProperty =
            AvaloniaProperty.Register<HandleButtonControl, ICommand?>(
                nameof(PressCommand));

        public static readonly StyledProperty<ICommand?> ReleaseCommandProperty =
            AvaloniaProperty.Register<HandleButtonControl, ICommand?>(
                nameof(ReleaseCommand));

        public ICommand? PressCommand
        {
            get => GetValue(PressCommandProperty);
            set => SetValue(PressCommandProperty, value);
        }

        public ICommand? ReleaseCommand
        {
            get => GetValue(ReleaseCommandProperty);
            set => SetValue(ReleaseCommandProperty, value);
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);

            _pressedOverlay =
                e.NameScope.Find<Border>("PART_PressedOverlay");

            _info =
                e.NameScope.Find<Border>("PART_Info");
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);

            if (!IsInteractable)
                return;

            e.Pointer.Capture(this);

            _pressedOverlay?.Transitions = null;
            _info?.Transitions = null;

            PseudoClasses.Set(":pressed", true);

            PressCommand?.Execute(null);

            e.Handled = true;
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);

            _pressedOverlay?.Transitions = _releaseOpacityTransitions;
            _info?.Transitions = _releaseBorderTransitions;

            PseudoClasses.Set(":pressed", false);

            ReleaseCommand?.Execute(null);
            
            e.Pointer.Capture(null);

            e.Handled = true;
        }
    }
}