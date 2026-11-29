using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.ViewModel;

namespace TitanControl.ViewModels.Page.Options.Editor
{
    using CommunityToolkit.Mvvm.ComponentModel;
    using System.ComponentModel;
    using TitanControl.Models.Control.Handle.Properties;
    using TitanControl.ViewModels.Workspace.Controls.Handle;

    public abstract class PropertyEditorModel
        : ObservableObject, IDisposable
    {
        protected PropertyEditorContext Context { get; }

        protected HandleProperties Properties =>
            Context.Properties;

        protected IHandleControl Control =>
            Context.Control;

        public abstract string Name { get; }

        public virtual string? Description => null;

        public virtual bool IsVisible => true;

        public virtual bool IsEnabled => true;

        protected PropertyEditorModel(
            PropertyEditorContext context)
        {
            Context = context;

            Properties.PropertyChanged +=
                OnSourcePropertyChanged;
        }

        public virtual bool IsApplicable()
        {
            return true;
        }

        private void OnSourcePropertyChanged(
            object? sender,
            PropertyChangedEventArgs e)
        {
            OnPropertiesChanged(e.PropertyName);
        }

        protected virtual void OnPropertiesChanged(
            string? propertyName)
        {
            OnPropertyChanged(nameof(IsVisible));
            OnPropertyChanged(nameof(IsEnabled));
        }

        public virtual void Dispose()
        {
            Properties.PropertyChanged -=
                OnSourcePropertyChanged;
        }
    }
}
