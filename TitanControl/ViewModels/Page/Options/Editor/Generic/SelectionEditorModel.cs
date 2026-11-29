using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.ViewModels.Page.Options.Editor.Generic
{
    public abstract class SelectionEditorModel<T> 
        : ValueEditorModel<T>, ISelectionEditor
    {
        public abstract IReadOnlyList<T> AvailableOptions
        { get; }

        public IEnumerable Options => AvailableOptions;

        public object? SelectedOption
        {
            get => Value;
            set
            {
                if (value is T selected)
                    Value = (T)value;
            }
        }

        protected SelectionEditorModel(
            PropertyEditorContext context,
            string propertyName,
            Func<T> getter,
            Action<T> setter)
            : base(context, propertyName, getter, setter)
        {
        }

        protected override void OnPropertiesChanged(
            string? propertyName)
        {
            base.OnPropertiesChanged(propertyName);

            OnPropertyChanged(nameof(SelectedOption));
        }
    }
}
