using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using TitanControl.Helpers;
using TitanControl.Logging;
using TitanControl.ViewModels.Controls.Handle;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.Views.Controls.Layout.Grid;
using TitanControl.Views.State;
using TitanControl.WebAPI.Data;

namespace TitanControl.Views.Controls.Handle
{
    [PseudoClasses(":selected", ":moving")]
    public abstract class HandleBaseControl : ContentControl
    {
        private bool _hasImage;
        private bool _hasLegend;
        private bool _hasHalo;

        public static readonly StyledProperty<int?> UserNumberProperty =
            AvaloniaProperty.Register<HandleBaseControl, int?>(nameof(UserNumber));

        public static readonly StyledProperty<string?> LegendProperty =
            AvaloniaProperty.Register<HandleBaseControl, string?>(nameof(Legend), "HandleLegend");
        
        public static readonly StyledProperty<string?> IconProperty =
            AvaloniaProperty.Register<HandleBaseControl, string?>(nameof(Icon), null);

        public static readonly StyledProperty<Bitmap?> ImageProperty =
            AvaloniaProperty.Register<HandleBaseControl, Bitmap?>(nameof(Image));

        public static readonly StyledProperty<string> HaloProperty =
             AvaloniaProperty.Register<HandleBaseControl, string>(nameof(Halo));

        public static readonly StyledProperty<HandleKeyProfile> KeyProfileProperty =
            AvaloniaProperty.Register<HandleBaseControl, HandleKeyProfile>(nameof(KeyProfile));

        public static readonly StyledProperty<HandleType> HandleTypeProperty =
            AvaloniaProperty.Register<HandleBaseControl, HandleType>(nameof(HandleType), HandleType.None);

        public static readonly StyledProperty<ControlEditState> EditStateProperty =
            AvaloniaProperty.Register<HandleBaseControl, ControlEditState>(nameof(EditState), ControlEditState.None);

        public static readonly StyledProperty<bool> IsInteractableProperty =
            AvaloniaProperty.Register<HandleBaseControl, bool>(nameof(IsInteractable), true);

        public static readonly StyledProperty<bool?> IsEnabledOverrideProperty =
            AvaloniaProperty.Register<HandleBaseControl, bool?>(nameof(IsEnabledOverride));

        public static readonly DirectProperty<HandleBaseControl, bool> HasImageProperty =
            AvaloniaProperty.RegisterDirect<HandleBaseControl, bool>(nameof(HasImage), i => i.HasImage);
        public static readonly DirectProperty<HandleBaseControl, bool> HasLegendProperty =
          AvaloniaProperty.RegisterDirect<HandleBaseControl, bool>(nameof(HasLegend), i => i.HasLegend);
        public static readonly DirectProperty<HandleBaseControl, bool> HasHaloProperty =
          AvaloniaProperty.RegisterDirect<HandleBaseControl, bool>(nameof(HasHalo), i => i.HasHalo);


        public int? UserNumber
        {
            get => GetValue(UserNumberProperty);
            set => SetValue(UserNumberProperty, value);
        }

        public string? Legend
        {
            get => GetValue(LegendProperty);
            set => SetValue(LegendProperty, value);
        }

        public string? Icon
        {
            get => GetValue(IconProperty);
            set => SetValue(IconProperty, value);
        }

        public Bitmap? Image
        {
            get => GetValue(ImageProperty);
            set => SetValue(ImageProperty, value);
        }

        public string Halo
        {
            get => GetValue(HaloProperty);
            set => SetValue(HaloProperty, value);
        }

        public bool HasImage
        {
            get => _hasImage;
            set => SetAndRaise(HasImageProperty, ref _hasImage, value);
        }

        public bool HasHalo
        {
            get => _hasHalo;
            set => SetAndRaise(HasHaloProperty, ref _hasHalo, value);
        }
        
        public bool HasLegend
        {
            get => _hasLegend;
            set => SetAndRaise(HasLegendProperty, ref _hasLegend, value);
        }

        public HandleKeyProfile KeyProfile
        {
            get => GetValue(KeyProfileProperty);
            set => SetValue(KeyProfileProperty, value);
        }

        public HandleType HandleType
        {
            get => GetValue(HandleTypeProperty);
            set => SetValue(HandleTypeProperty, value);
        }

        public ControlEditState EditState
        {
            get => GetValue(EditStateProperty);
            set => SetValue(EditStateProperty, value);
        }

        public bool IsInteractable
        {
            get => GetValue(IsInteractableProperty);
            set => SetValue(IsInteractableProperty, value);
        }

        public bool? IsEnabledOverride
        {
            get => GetValue(IsEnabledOverrideProperty);
            set => SetValue(IsEnabledOverrideProperty, value);
        }

        static HandleBaseControl()
        {
   
        }

        private async Task LoadImage()
        {
            Image = await ImageHelper.LoadImageAsync(Icon!);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);


            if (change.Property == EditMode.IsEnabledProperty ||
                change.Property == IsEnabledOverrideProperty)
            {
                IsEnabled = IsEnabledOverride ?? !EditMode.GetIsEnabled(this);
                return;
            }

            if (change.Property == EditStateProperty)
            {
                PseudoClasses.Set(":selected", EditState == ControlEditState.Selected);
                PseudoClasses.Set(":moving", EditState == ControlEditState.Moving);
            }

            if (change.Property == IconProperty)
            {
                HasImage = change.NewValue != null;
                if (HasImage)
                    _ = LoadImage();
                else
                    Image = null;
            }

            if (change.Property == LegendProperty)
            {
                HasLegend = change.NewValue != null;
            }

            if (change.Property == HaloProperty)
                HasHalo = change.NewValue != null;
        }
    }
}
