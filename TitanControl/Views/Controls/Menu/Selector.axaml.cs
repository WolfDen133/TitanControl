using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using TitanControl.Logging;
using TitanControl.Views.Controls.Components;

namespace TitanControl.Views.Controls.Menu
{
    public partial class Selector : TemplatedControl
    {
        public static readonly StyledProperty<ObservableCollection<object>?> ValuesProperty =
        AvaloniaProperty.Register<Selector, ObservableCollection<object>?>(nameof(Values));

        public static readonly StyledProperty<object?> SelectedValueProperty =
            AvaloniaProperty.Register<Selector, object?>(
                nameof(SelectedValue),
                defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

        public static readonly StyledProperty<double> ItemSpacingProperty =
            AvaloniaProperty.Register<Selector, double>(nameof(ItemSpacing), 8);

        public static readonly StyledProperty<double> LineThicknessProperty =
            AvaloniaProperty.Register<Selector, double>(nameof(LineThickness), 1);

        public ObservableCollection<object>? Values
        {
            get => GetValue(ValuesProperty);
            set => SetValue(ValuesProperty, value);
        }

        public object? SelectedValue
        {
            get => GetValue(SelectedValueProperty);
            set => SetValue(SelectedValueProperty, value);
        }

        public double ItemSpacing
        {
            get => GetValue(ItemSpacingProperty);
            set => SetValue(ItemSpacingProperty, value);
        }

        public double LineThickness
        {
            get => GetValue(LineThicknessProperty);
            set => SetValue(LineThicknessProperty, value);
        }

        private Panel? _selectorPanel;
        private Border? _selectorIndicator;
        private ItemsControl? _itemsControl;
        private SelectorDividers? _selectorDeviders;
        private Transitions? _indicatorTransitions;
        private Transitions? _indicatorTranslateTransitions;

        private List<double> _linePositions = new();

        static Selector()
        {
            SelectedValueProperty.Changed.AddClassHandler<Selector>(
                (selector, _) => selector.UpdateSelection());
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);

            _selectorPanel = e.NameScope.Find<Panel>("PART_SelectorPanel");
            _selectorIndicator = e.NameScope.Find<Border>("PART_SelectorIndicator");
            _itemsControl = e.NameScope.Find<ItemsControl>("PART_ItemsControl");
            _selectorDeviders = e.NameScope.Find<SelectorDividers>("PART_Dividers");

            _indicatorTransitions = _selectorIndicator?.Transitions;

            if (_selectorIndicator?.RenderTransform is TranslateTransform transform)
                _indicatorTranslateTransitions = transform.Transitions;

            UpdateLines();

            SelectedValue ??= Values?.FirstOrDefault();

            UpdateSelection();
        }

        protected override void OnSizeChanged(SizeChangedEventArgs e)
        {
            base.OnSizeChanged(e);

            UpdateLines();
            UpdateSelection();
        }

        private void UpdateSelection(bool withTransitions = true)
        {
            if (_selectorPanel == null ||
                _selectorIndicator == null ||
                _itemsControl == null ||
                Values == null)
                return;

            int index = Values.ToList()
                .FindIndex(x => Equals(x, SelectedValue));

            if (index < 0)
            {
                _selectorIndicator.IsVisible = false;
                return;
            }

            // Get the actual item container, not nested ContentPresenters.
            var selected = _itemsControl.ContainerFromIndex(index);

            Log.Debug($"{selected?.GetType()}");

            if (selected == null || selected.Bounds.Width <= 0)
                return;

            var position = selected.TranslatePoint(
                new Point(0, 0),
                _selectorPanel);

            if (position == null)
                return;

            _selectorIndicator.IsVisible = true;

            var transform = _selectorIndicator.RenderTransform
                as TranslateTransform;

            if (!withTransitions)
            {
                _selectorIndicator.Transitions = null;

                if (transform != null)
                    transform.Transitions = null;
            }

            _selectorIndicator.Width = selected.Bounds.Width;
            _selectorIndicator.Height = selected.Bounds.Height;

            if (transform != null)
            {
                transform.X = position.Value.X;
                transform.Y = position.Value.Y;
            }

            if (!withTransitions)
            {
                _selectorIndicator.Transitions = _indicatorTransitions;

                if (transform != null)
                    transform.Transitions = _indicatorTranslateTransitions;
            }
        }

        private void UpdateLines()
        {
            if (_selectorDeviders == null || _itemsControl == null)
                return;

            _selectorDeviders.Positions.Clear();

            for (int i = 0; i < _itemsControl.ItemCount - 1; i++)
            {
                var current = _itemsControl.ContainerFromIndex(i);
                var next = _itemsControl.ContainerFromIndex(i + 1);

                if (current == null || next == null)
                    continue;

                var currentPosition = current.TranslatePoint(
                    new Point(0, 0),
                    _selectorDeviders);

                var nextPosition = next.TranslatePoint(
                    new Point(0, 0),
                    _selectorDeviders);

                if (currentPosition == null || nextPosition == null)
                    continue;

                double currentRight =
                    currentPosition.Value.X + current.Bounds.Width;

                double nextLeft = nextPosition.Value.X;

                double dividerX = (currentRight + nextLeft) / 2;

                _selectorDeviders.Positions.Add(dividerX);
            }

            _selectorDeviders.InvalidateVisual();
        }

        [RelayCommand]
        public void Select(object? value)
        {
            SelectedValue = value;
        }
    }
}