using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Passkey_Protector.UI
{
    /// <summary>
    /// Bindable wrapper around a scanned Revit element shown in the DataGrid.
    /// </summary>
    public class ElementItem : INotifyPropertyChanged
    {
        private bool _isSelected = true;

        public long   ElementId   { get; set; }
        public string Name        { get; set; } = string.Empty;
        public string Category    { get; set; } = string.Empty;
        public string Level       { get; set; } = string.Empty;
        public string ViewName    { get; set; } = string.Empty;
        public bool   IsProtected { get; set; }
        public bool   IsPinned    { get; set; }
        public string ProtectedBy { get; set; } = "—";
        public string ProtectedOn { get; set; } = "—";
        public string PinHash     { get; set; } = string.Empty;
        public string PinSalt     { get; set; } = string.Empty;
        public string BimId       { get; set; } = "—";

        public string StatusLabel => IsProtected ? "🛡 Protected" : IsPinned ? "📌 Pinned" : "○ Unprotected";

        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
