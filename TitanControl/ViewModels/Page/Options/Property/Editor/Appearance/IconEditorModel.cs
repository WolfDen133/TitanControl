using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Threading.Tasks;
using TitanControl.ViewModels.Page.Options.Property.Control;

namespace TitanControl.ViewModels.Page.Options.Property.Editor.Appearance
{
    public sealed partial class IconEditorModel : PropertyEditorModel
    {
        private ControlPropertyModel Editing =>
            Context.GetValue<ControlPropertyModel>();

        private string _icon;

        public IconEditorModel(PropertyEditorContext context) : base(context)
        {
            _icon = Editing.Control.Icon ?? string.Empty;
        }

        public bool ShowIcon
        {
            get => Editing.ShowIcon;
            set => Editing.ShowIcon = value;
        }

        public AppearanceType Source
        {
            get => Editing.IconOverride != null ? AppearanceType.Custom : AppearanceType.Inherit;
            set => Editing.IconOverride = value == AppearanceType.Custom ? string.Empty : null;
        }

        public string? Path
        {
            get => _icon;
            set
            {
                if (value == null)
                    return;
                _icon = value;
                Editing.IconOverride = _icon;
            }
        }

        public bool CanSelectSource =>
            Editing.ShowIcon;

        public bool CanChangeValue =>
            Editing.CanSelectIcon;

        public AppearanceType[] Sources { get; } =
            Enum.GetValues<AppearanceType>();

        [RelayCommand]
        public async Task OpenFilePicker()
        {
            var path = await App.DialogService.ShowOpenFileAsync(new FilePickerOpenOptions
            {
                Title = "Select a new icon",
                FileTypeFilter = [FilePickerFileTypes.ImageAll],
                AllowMultiple = false,
                SuggestedFileName = Path
            });

            if (path == null)
                return;

            Path = path;
        }
    }
}

