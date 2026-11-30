using CommunityToolkit.Mvvm.ComponentModel;
using ExCSS;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Logging;
using TitanControl.Models.Control;
using TitanControl.Models.Control.Handle.Properties;
using TitanControl.ViewModel;
using TitanControl.ViewModels.Page.Options.Property;
using TitanControl.ViewModels.Page.Options.Property.Control;
using TitanControl.ViewModels.Workspace.Controls.Handle;
using TitanControl.WebAPI.Data;

namespace TitanControl.ViewModels.Page.Options.Category
{
    public abstract class BaseCategoryModel : BaseViewModel, IDisposable
    {
        private bool _isSelected = false;

        public abstract OptionCategories Category { get; }

        public abstract string Name { get; }
        public virtual string? Description { get; set; }

        public bool IsSelected 
        {
            get => _isSelected; 
            set => SetProperty(ref _isSelected, value);
        }

        public ControlPropertyModel Editing { get; set; }

        public ObservableCollection<PropertyEditorModel> Editors
        { get; } = [];

        protected BaseCategoryModel(ControlPropertyModel editing)
        {
            Editing = editing;

            Editing.PropertyChanged += OnEditingChanged;
        }

        protected virtual void OnEditingChanged(object? sender, PropertyChangedEventArgs args)
        {
            OnPropertyChanged(args.PropertyName);
        }

        public void BuildEditors(PropertyEditorFactory factory)
        {
            ClearEditors();

            foreach (var editor in factory.CreateEditors(this))
            {
                Editors.Add(editor);
                Log.Debug($"{editor.GetType()} : {editor.Name}");
            }
        }

        public void ClearEditors()
        {
            foreach (var editor in Editors)
                editor.Dispose();
                

            Editors.Clear();
        }

        public void Dispose()
        {
            ClearEditors();

            Editing?.PropertyChanged -= OnEditingChanged;
        }
    }
}
