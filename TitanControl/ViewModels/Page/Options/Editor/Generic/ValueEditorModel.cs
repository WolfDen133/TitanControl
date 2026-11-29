using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.ViewModels.Page.Options.Property;

namespace TitanControl.ViewModels.Page.Options.Editor.Generic
{
    public abstract class ValueEditorModel<T> 
        : PropertyEditorModel
    {
        private readonly Func<T> _getter;
        private readonly Action<T> _setter;
        private readonly string _propertyName;

        public T Value
        {
            get => _getter();
            set
            {
                if (EqualityComparer<T>.Default.Equals(Value, value))
                    return;

                _setter(value);
            }
        }

        protected ValueEditorModel(
            PropertyEditorContext context,
            string propertyName,
            Func<T> getter,
            Action<T> setter) : base(context)
        {
            _propertyName = propertyName;
            _getter = getter;
            _setter = setter;
        }

        protected override void OnPropertiesChanged(string? propertyName)
        {
            base.OnPropertiesChanged(propertyName);

            if (string.IsNullOrEmpty(propertyName) ||
                propertyName == _propertyName)
                OnPropertyChanged(nameof(Value));
        }
    }
}
