using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Events;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.ViewModels.Page.Options.Category;
using CommunityToolkit.Mvvm.Input;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using TitanControl.ViewModels.Workspace;
using TitanControl.ViewModels.Workspace.Controls;
using TitanControl.Services.Dialog;

namespace TitanControl.ViewModels.Page.Options
{
    public partial class OptionsModel : BasePageModel, IDialog
    {
        private const string LoggingCategory = "Options ViewModel";

        public override PageId Id => PageId.Options;

        private ObservableCollection<IWorkspaceControl> _selectedControls = new();

        private WorkspaceViewModel _workspace;

        private IHandleControl? _selectedControl;
        private IOptionCategory _selectedCategory = null!;
        private OptionCategories _category;

        public OptionsModel(WorkspaceViewModel workspace)
        {
            _workspace = workspace;
        }

        public IOptionCategory SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                if (SetProperty(ref _selectedCategory, value))
                    OnPropertyChanged(nameof(SelectedCategory));
            }
        }

        public ObservableCollection<IWorkspaceControl> SelectedControls
        {
            get => _selectedControls;
            set
            {
                if (SetProperty(ref _selectedControls, value))
                    OnPropertyChanged(nameof(SelectedControls));
            }
        }

        public IHandleControl? SelectedControl
        {
            get => _selectedControl;
            set
            {
                if (SetProperty(ref _selectedControl, value))
                    OnPropertyChanged(nameof(SelectedControl));
            }
        }

        public OptionCategories Category
        {
            get => _category;
            set
            {
                if (SetProperty(ref _category, value))
                    OnPropertyChanged(nameof(Category));
            }
        }

        public ObservableCollection<IOptionCategory> Categories { get; set; }

        public event EventHandler<DialogClosedEventArgs>? DialogClosed;

        public override Task InitializeAsync()
        {
            Categories = 
            [
                new HandleCategoryModel(),
                new AppearanceCategoryModel(),
                new InteractionCategoryModel(),
                new WorkspaceCategoryModel()
            ];

            ShowCategory(OptionCategories.Handle);

            return base.InitializeAsync();
        }

        public override async Task OnOpenAsync()
        {
            SelectedControl = (IHandleControl)_workspace.SelectedControls.FirstOrDefault()!;
            SelectedControls = _workspace.SelectedControls;

            OnPropertyChanged(nameof(Category));

            await base.OnOpenAsync();
        }

        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);

            if (e.PropertyName != nameof(Category))
                return;

            var category = Categories.FirstOrDefault(c => c.Category == Category) ?? throw new InvalidOperationException($"No category found for {Category}");

            foreach (var cat in Categories)
                cat.IsSelected = cat == category;

            category.OnOpen(SelectedControl!);
           
            SelectedCategory = category;
        }


        [RelayCommand]
        public void ShowCategory(OptionCategories category)
        {
            Category = category;
        }

        public override ValueTask DisposeAsync()
        {
            _selectedControls.Clear();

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
