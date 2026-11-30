using Avalonia.Controls.Converters;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Logging;
using TitanControl.Services.Dialog;
using TitanControl.ViewModel;
using TitanControl.ViewModels.Page.Options.Property.Control;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.ViewModels.Page.Options.Property.Attribute;
using TitanControl.WebAPI.Data.Model;
using TitanControl.ViewModels.Page.Options.Property.Editor.Appearance;

namespace TitanControl.ViewModels.Page.Options.Category
{
    public partial class AppearanceCategoryModel : BaseCategoryModel
    {
        public override OptionCategories Category => OptionCategories.Appearance;
        public override string Name => "Appearance Options";
        public override string Description => "Configure the controls visual & reactive appearance.";

        public ObservableCollection<object?> AvailableTypes { get; } = [.. Enum.GetValues<AppearanceType>()];

        private IHandleControl _control = null!;

        public AppearanceCategoryModel(ControlPropertyModel editing) : base(editing)
        { }

        protected override void OnEditingChanged(object? sender, PropertyChangedEventArgs e)
        {
            base.OnPropertyChanged();

            if (e.PropertyName is nameof(ShowStatus))
                OnPropertyChanged(nameof(ShowStatus));
        }

        [Property(
            "Display Legend",
            CustomEditor = typeof(LegendEditorModel),
            Order = 10)]
        public ControlPropertyModel Legend => Editing;

        [Property(
            "Display Halo",
            CustomEditor = typeof(HaloEditorModel),
            Order = 20)]
        public ControlPropertyModel Halo => Editing;


        [Property(
            "Display Icon",
            CustomEditor = typeof(IconEditorModel),
            Order = 30)]
        public ControlPropertyModel Icon => Editing;

        [Property(
            "Show Status",
            Description = "Display the desk feedback for this handle.",
            Order = 40)]
        public bool ShowStatus
        {
            get => Editing.ShowStatus;
            set
            {
                if (value == ShowStatus)
                    return;

                Editing.ShowStatus = value;
                OnPropertyChanged(nameof(ShowStatus));
            }
        }
    }
}
