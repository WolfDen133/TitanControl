using CommunityToolkit.Mvvm.ComponentModel;
using ExCSS;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json;
using TitanControl.ViewModels.Workspace.Controls.Handle;

namespace TitanControl.Models.Control.Handle.Properties
{
    public abstract class HandleProperties : IHandleProperties, INotifyPropertyChanged
    {
        private readonly Dictionary<string, object?> _values = new();
        public event PropertyChangedEventHandler? PropertyChanged;

        public abstract ControlId Type { get; }

        public string? HaloOverride
        {
            set => Set("haloOverride", value, nameof(HaloOverride));
            get => Get<string?>("haloOverride", null);
        }

        public string? LegendOverride
        {
            set => Set("legendOverride", value, nameof(LegendOverride));
            get => Get<string?>("legendOverride", null);
        }

        public string? IconOverride
        {
            set => Set("iconOverride", value, nameof(IconOverride));
            get => Get<string?>("iconOverride", null);
        }

        public HandleKeyProfile KeyProfile
        {
            set => Set("keyProfile", value, nameof(KeyProfile));
            get => Get<HandleKeyProfile>("keyProfile", HandleKeyProfile.TimedFlash);
        }

        public bool ShowLegend
        {
            set => Set("showLegend", value, nameof(ShowLegend));
            get => Get<bool>("showLegend", true);
        }

        public bool ShowHalo
        {
            set => Set("showHalo", value, nameof(ShowHalo));
            get => Get<bool>("showHalo", true);
        }

        public bool ShowIcon
        {
            set => Set("showIcon", value, nameof(ShowIcon));
            get => Get<bool>("showIcon", true);
        }

        public bool ShowStatus
        {
            set => Set("showStatus", value, nameof(ShowStatus));
            get => Get<bool>("showStatus", true);
        }

        public bool InteractionLocked
        {
            set => Set("interactionLocked", value, nameof(InteractionLocked));
            get => Get<bool>("interactionLocked", false);
        }

        public bool WorkspaceLocked
        {
            set => Set("workspaceLocked", value, nameof(WorkspaceLocked));
            get => Get<bool>("workspaceLocked", false);
        }

        public void CopyTo(HandleProperties destination)
        {
            foreach (var (key, value) in _values)
            {
                destination._values[key] = value switch
                {
                    null => null,
                    string => value,
                    ValueType => value,

                    _ => JsonSerializer.Deserialize(
                        JsonSerializer.Serialize(value, value.GetType()),
                        value.GetType())
                };
            }
        }

        public void Set<T>(string key, T value, string? propertyName = null)
        {
            if (_values.TryGetValue(key, out object? existing) &&
                Equals(existing, value))
                return;

            _values[key] = value;

            OnPropertyChanged(propertyName ?? key);
        }

        public T Get<T>(string key, T defaultValue = default!)
        {
            return (_values.TryGetValue(key, out object? value) && value is T typed)
                ? typed
                : defaultValue;
        }

        public object? this[string key]
        {
            get => _values.TryGetValue(key, out var value) ? value : null;
            set => _values[key] = value;
        }

        public void OnPropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this,
                new PropertyChangedEventArgs(name));
        }
    }
}
