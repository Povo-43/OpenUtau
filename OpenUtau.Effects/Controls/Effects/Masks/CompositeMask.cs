using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia;
using Avalonia.Media;

namespace OpenUtau.Effects.Masks {
    /// <summary>
    /// 複数のマスクを合成するマスク
    /// </summary>
    public class CompositeMask : MaskBase {
        private readonly ObservableCollection<IMask> _masks = new();
        private MaskCombineMode _mode = MaskCombineMode.Union;
        private double _opacity = 1;

        public ObservableCollection<IMask> Masks => _masks;

        public MaskCombineMode Mode {
            get => _mode;
            set => SetField(ref _mode, value);
        }

        public double Opacity {
            get => _opacity;
            set => SetField(ref _opacity, Math.Clamp(value, 0, 1));
        }

        public CompositeMask() {
            _masks.CollectionChanged += OnCollectionChanged;
        }

        private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) {
            if (e.OldItems != null) {
                foreach (IMask mask in e.OldItems) {
                    mask.Changed -= OnChildChanged;
                }
            }
            if (e.NewItems != null) {
                foreach (IMask mask in e.NewItems) {
                    mask.Changed += OnChildChanged;
                }
            }
            RaiseChanged();
        }

        private void OnChildChanged(object? sender, EventArgs e) => RaiseChanged();

        public override bool IsEmpty => _masks.Count == 0;

        public override Geometry GetClipGeometry(Size size) {
            if (_masks.Count == 0) return new RectangleGeometry(new Rect(size));

            Geometry result = _masks[0].GetClipGeometry(size);
            for (int i = 1; i < _masks.Count; i++) {
                var next = _masks[i].GetClipGeometry(size);
                result = new CombinedGeometry(_mode switch {
                    MaskCombineMode.Union => CombineMode.Union,
                    MaskCombineMode.Intersect => CombineMode.Intersect,
                    MaskCombineMode.Xor => CombineMode.Xor,
                    MaskCombineMode.Exclude => CombineMode.Exclude,
                    _ => CombineMode.Union,
                }, result, next);
            }
            return result;
        }

        public override Brush GetOpacityBrush(Size size) {
            if (_masks.Count == 0) return null;
            if (_masks.Count == 1) {
                var brush = _masks[0].GetOpacityBrush(size);
                if (_opacity < 1 && brush != null) {
                    // 不透明度調整のためDrawingBrushでラップ
                    return new DrawingBrush(new GeometryDrawing(brush, null, new RectangleGeometry(new Rect(size)))) {
                        Opacity = _opacity,
                        Stretch = Stretch.None
                    };
                }
                return brush;
            }

            // 複数マスクの合成
            var group = new DrawingGroup {
                BlendMode = _mode switch {
                    MaskCombineMode.Union => BlendMode.Plus,      // 近似
                    MaskCombineMode.Intersect => BlendMode.Multiply,
                    MaskCombineMode.Xor => BlendMode.Xor,
                    MaskCombineMode.Exclude => BlendMode.Difference,
                    _ => BlendMode.Normal,
                },
                Opacity = _opacity
            };

            foreach (var mask in _masks) {
                var brush = mask.GetOpacityBrush(size);
                if (brush != null) {
                    group.Children.Add(new GeometryDrawing(brush, null, new RectangleGeometry(new Rect(size))));
                }
            }
            return new DrawingBrush(group) { Stretch = Stretch.None };
        }
    }

    /// <summary>
    /// マスクの反転
    /// </summary>
    public class InvertMask : MaskBase {
        private IMask? _source;

        public IMask? Source {
            get => _source;
            set {
                if (_source != null) _source.Changed -= OnSourceChanged;
                if (SetField(ref _source, value) && _source != null) {
                    _source.Changed += OnSourceChanged;
                }
            }
        }

        private void OnSourceChanged(object? sender, EventArgs e) => RaiseChanged();

        public override bool IsEmpty => _source == null || _source.IsEmpty;

        public override Geometry GetClipGeometry(Size size) {
            if (_source == null) return new RectangleGeometry(new Rect(size));

            var full = new RectangleGeometry(new Rect(size));
            var sourceGeo = _source.GetClipGeometry(size);
            return new CombinedGeometry(CombineMode.Exclude, full, sourceGeo);
        }

        public override Brush GetOpacityBrush(Size size) {
            if (_source == null) return Brushes.White;

            var brush = _source.GetOpacityBrush(size);
            if (brush == null) return Brushes.White;

            // 反転はシェーダーまたはDrawingBrushで実現
            var group = new DrawingGroup();
            group.Children.Add(new GeometryDrawing(Brushes.White, null, new RectangleGeometry(new Rect(size))));
            group.Children.Add(new GeometryDrawing(brush, null, new RectangleGeometry(new Rect(size))) {
                BlendMode = BlendMode.Difference
            });
            return new DrawingBrush(group) { Stretch = Stretch.None };
        }
    }

    /// <summary>
    /// マスクのぼかし（フィザー）
    /// </summary>
    public class FeatheredMask : MaskBase {
        private IMask? _source;
        private double _radius = 5;

        public IMask? Source {
            get => _source;
            set {
                if (_source != null) _source.Changed -= OnSourceChanged;
                if (SetField(ref _source, value) && _source != null) {
                    _source.Changed += OnSourceChanged;
                }
            }
        }

        public double Radius {
            get => _radius;
            set => SetField(ref _radius, Math.Max(0, value));
        }

        private void OnSourceChanged(object? sender, EventArgs e) => RaiseChanged();

        public override bool IsEmpty => _source == null || _source.IsEmpty;

        public override Geometry GetClipGeometry(Size size) {
            return _source?.GetClipGeometry(size) ?? new RectangleGeometry(new Rect(size));
        }

        public override Brush GetOpacityBrush(Size size) {
            if (_source == null) return null;
            var brush = _source.GetOpacityBrush(size);
            if (brush == null || _radius <= 0) return brush;

            // ぼかしはBlurEffectで実現（描画時）
            return brush;
        }

        /// <summary>
        /// 描画時のエフェクトとしてブラー半径を返す
        /// </summary>
        public double GetBlurRadius() => _radius;
    }
}