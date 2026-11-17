using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.Views.Controls.Components
{
    public class SelectorDividers : Control
    {
        public static readonly StyledProperty<IBrush?> DividerBrushProperty =
            AvaloniaProperty.Register<SelectorDividers, IBrush?>(
                nameof(DividerBrush));

        public static readonly StyledProperty<double> ThicknessProperty =
           AvaloniaProperty.Register<SelectorDividers, double>(
               nameof(DividerBrush), 1);

        public static readonly StyledProperty<double> PaddingProperty =
      AvaloniaProperty.Register<SelectorDividers, double>(
          nameof(DividerBrush), 8);

        public IBrush? DividerBrush
        {
            get => GetValue(DividerBrushProperty);
            set => SetValue(DividerBrushProperty, value);
        }

        public double Thickness
        {
            get => GetValue(ThicknessProperty);
            set => SetValue(ThicknessProperty, value);
        }

        public double Padding
        {
            get => GetValue(PaddingProperty);
            set => SetValue(PaddingProperty, value);
        }

        public System.Collections.Generic.List<double> Positions { get; } = new();

        public override void Render(DrawingContext context)
        {
            base.Render(context);

            if (DividerBrush == null)
                return;

            var pen = new Pen(DividerBrush, Thickness);

            foreach (double x in Positions)
            {
                context.DrawLine(
                    pen,
                    new Point(x, Padding),
                    new Point(x, Bounds.Height - Padding));
            }
        }
    }
}
