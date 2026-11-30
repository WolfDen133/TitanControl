using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.ViewModel;

namespace TitanControl.ViewModels.Page.Options.Property
{
    public class PropertyEditorModel : ObservableObject, IDisposable
    {
        protected PropertyEditorContext Context { get; }

        public string Name => Context.Attribute.Name;
        public string? Description => Context.Attribute.Description;
        public bool IsEnabled => Context.Attribute.EnabledProperty is null ||
            Context.GetProperty(Context.Attribute.EnabledProperty) is true;

        public bool IsVisible => Context.Attribute.VisibleProperty is null ||
            Context.GetProperty(Context.Attribute.VisibleProperty) is true;

        protected PropertyEditorModel(PropertyEditorContext context)
        {
            Context = context;

            Context.Category.PropertyChanged += OnCategoryChanged;
        }

        private void OnCategoryChanged(object? sender, PropertyChangedEventArgs e)
        {
            Refresh();
        }

        protected virtual void Refresh()
        {
            OnPropertyChanged(string.Empty);
        }

        public void Dispose()
        {
            Context.Category.PropertyChanged -= OnCategoryChanged;
        }
    }
}
