using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Events;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.Services.Dialog;
using TitanControl.ViewModels.Page.Options.Category;
using TitanControl.ViewModels.Page.Options.Property;
using TitanControl.ViewModels.Page.Options.Property.Control;
using TitanControl.ViewModels.Workspace;
using TitanControl.ViewModels.Workspace.Controls;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.WebAPI.Data;

namespace TitanControl.ViewModels.Page.Options
{
    public partial class OptionsModel : BasePageModel, IDialog
    {
        private const string LoggingCategory = "Options ViewModel";
        public override PageId Id => PageId.Options;

        private readonly PropertyEditorFactory _factory = new();

        private WorkspaceViewModel _workspace;
        private HandleControlModel? _selectedControl;
        private BaseCategoryModel? _selectedCategory;
        private ControlPropertyModel? _editing;
        

        public OptionsModel(WorkspaceViewModel workspace)
        {
            _workspace = workspace;
        }

        public BaseCategoryModel? SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                if (SetProperty(ref _selectedCategory, value))
                    OnPropertyChanged(nameof(SelectedCategory));
            }
        }

        public HandleControlModel? SelectedControl
        {
            get => _selectedControl;
            set
            {
                if (SetProperty(ref _selectedControl, value))
                    OnPropertyChanged(nameof(SelectedControl));
            }
        }

        public IReadOnlyList<HandleControlModel> SelectedControls { get; private set; } = [];

        public ObservableCollection<BaseCategoryModel> Categories { get; set; } = [];

        public event EventHandler<DialogClosedEventArgs>? DialogClosed;

        public override async Task OnOpenAsync()
        {
            ConstructProperties(_workspace.SelectedControls.OfType<HandleControlModel>());

            await base.OnOpenAsync();
        }

        public override async Task OnCloseAsync()
        {
            await base.OnCloseAsync();
            SelectedControl = null;

            Clear();
        }

        public void ConstructProperties(HandleControlModel control) => ConstructProperties(new[] { control });

        public void ConstructProperties(IEnumerable<HandleControlModel> controls)
        {
            var previousCategory = SelectedCategory?.GetType(); 

            Clear();

            SelectedControls = controls.Distinct().ToArray();
            OnPropertyChanged(nameof(SelectedControls));
            SelectedControl = SelectedControls.FirstOrDefault();
            if (SelectedControl is null)
                return;

            _editing = SelectedControls.Any(c => c is HandleFaderModel)
                ? new FaderPropertyModel(SelectedControls)
                : new ButtonPropertyModel(SelectedControls);

            Categories.Add(new HandleCategoryModel(_editing));
            Categories.Add(new AppearanceCategoryModel(_editing));
            Categories.Add(new InteractionCategoryModel(_editing));
            Categories.Add(new WorkspaceCategoryModel(_editing));

            foreach (var category in Categories)
                category.BuildEditors(_factory);

            SelectedCategory = Categories.FirstOrDefault(
                c => c.GetType() == previousCategory)
                ?? Categories.FirstOrDefault();
        }

        public void Clear()
        {
            SelectedCategory = null;

            foreach (var category in Categories)
                category.Dispose();

            Categories.Clear();

            _editing?.Dispose();
            _editing = null;
            SelectedControls = [];
            OnPropertyChanged(nameof(SelectedControls));
            SelectedControl = null;
        }

        [RelayCommand]
        public async Task ShowCategory(OptionCategories category)
        {
            SelectedCategory = Categories.FirstOrDefault(c => c.Category == category);
        }
        

        public override ValueTask DisposeAsync()
        {
            Clear();

            return ValueTask.CompletedTask;
        }

        public void OnAccept()
        {
            throw new NotImplementedException();
        }

        public void OnCancel()
        {
            throw new NotImplementedException();
        }
    }
}
