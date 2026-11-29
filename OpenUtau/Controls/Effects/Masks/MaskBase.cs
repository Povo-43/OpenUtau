using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Media;

namespace OpenUtau.Controls.Effects.Masks {
    /// <summary>
    /// マスクの基底クラス。INotifyPropertyChanged と Changed イベントを実装。
    /// </summary>
    public abstract class MaskBase : IMask, INotifyPropertyChanged {
        public event EventHandler? Changed;
        public event PropertyChangedEventHandler? PropertyChanged;

        public abstract Geometry GetClipGeometry(Size size);
        public virtual Brush? GetOpacityBrush(Size size) => null;
        public abstract bool IsEmpty { get; }

        protected void RaiseChanged() {
            Changed?.Invoke(this, EventArgs.Empty);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsEmpty)));
        }

        protected void RaisePropertyChanged([CallerMemberName] string? propertyName = null) {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            RaiseChanged();
        }

        protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null) {
            if (Equals(field, value)) return false;
            field = value;
            RaisePropertyChanged(propertyName);
            return true;
        }
    }

    /// <summary>
    /// 単一ジオメトリマスクの基底
    /// </summary>
    public abstract class GeometryMaskBase : MaskBase {
        private Geometry? _cachedGeometry;
        private Size _cachedSize;

        public sealed override Geometry GetClipGeometry(Size size) {
            if (_cachedGeometry != null && _cachedSize == size) return _cachedGeometry;
            _cachedSize = size;
            _cachedGeometry = CreateGeometry(size);
            return _cachedGeometry;
        }

        protected abstract Geometry CreateGeometry(Size size);

        protected void InvalidateGeometry() {
            _cachedGeometry = null;
            RaiseChanged();
        }
    }
}