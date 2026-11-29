using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Media;
using Avalonia.Markup.Xaml;

namespace OpenUtau.Effects.Masks {
    /// <summary>
    /// パスデータ（SVG Path Data / StreamGeometry）からマスクを生成
    /// </summary>
    public class PathMask : GeometryMaskBase {
        private Geometry? _geometry;
        private string? _pathData;
        private Stretch _stretch = Stretch.Uniform;
        private RelativeRect _bounds = RelativeRect.Fill;
        private double _strokeThickness = 0;
        private Brush? _strokeBrush;
        private bool _isStroked = false;

        /// <summary>Geometry オブジェクト直接指定</summary>
        public Geometry? Geometry {
            get => _geometry;
            set => SetField(ref _geometry, value);
        }

        /// <summary>SVG Path Data 文字列（"M 10 10 L 100 100..."）</summary>
        public string? PathData {
            get => _pathData;
            set {
                if (SetField(ref _pathData, value)) {
                    _geometry = ParsePathData(value);
                }
            }
        }

        /// <summary>境界内へのストレッチモード</summary>
        public Stretch Stretch {
            get => _stretch;
            set => SetField(ref _stretch, value);
        }

        /// <summary>描画領域（相対座標）</summary>
        public RelativeRect Bounds {
            get => _bounds;
            set => SetField(ref _bounds, value);
        }

        /// <summary>ストローク幅（0=塗りつぶし）</summary>
        public double StrokeThickness {
            get => _strokeThickness;
            set => SetField(ref _strokeThickness, value);
        }

        /// <summary>ストロークブラシ</summary>
        public Brush? StrokeBrush {
            get => _strokeBrush;
            set => SetField(ref _strokeBrush, value);
        }

        /// <summary>ストロークモードかどうか</summary>
        public bool IsStroked {
            get => _isStroked;
            set => SetField(ref _isStroked, value);
        }

        public override bool IsEmpty => _geometry == null && string.IsNullOrEmpty(_pathData);

        private static Geometry? ParsePathData(string? data) {
            if (string.IsNullOrWhiteSpace(data)) return null;
            try {
                var converter = new GeometryConverter();
                return converter.ConvertFromString(data) as Geometry;
            } catch {
                return null;
            }
        }

        protected override Geometry CreateGeometry(Size size) {
            var geometry = _geometry;
            if (geometry == null) return new RectangleGeometry(new Rect(size));

            var bounds = _bounds.ToAbsolute(size);
            var geoBounds = geometry.Bounds;

            if (geoBounds.IsEmpty || geoBounds.Width <= 0 || geoBounds.Height <= 0) {
                return new RectangleGeometry(bounds);
            }

            // ストレッチ変換
            var transform = new TransformGroup();
            double scaleX, scaleY;

            switch (_stretch) {
                case Stretch.Uniform:
                    double scale = Math.Min(bounds.Width / geoBounds.Width, bounds.Height / geoBounds.Height);
                    scaleX = scaleY = scale;
                    break;
                case Stretch.UniformToFill:
                    scale = Math.Max(bounds.Width / geoBounds.Width, bounds.Height / geoBounds.Height);
                    scaleX = scaleY = scale;
                    break;
                case Stretch.Fill:
                    scaleX = bounds.Width / geoBounds.Width;
                    scaleY = bounds.Height / geoBounds.Height;
                    break;
                case Stretch.None:
                default:
                    scaleX = scaleY = 1;
                    break;
            }

            // 中心合わせ
            double tx = bounds.X + (bounds.Width - geoBounds.Width * scaleX) / 2 - geoBounds.X * scaleX;
            double ty = bounds.Y + (bounds.Height - geoBounds.Height * scaleY) / 2 - geoBounds.Y * scaleY;

            transform.Children.Add(new ScaleTransform(scaleX, scaleY));
            transform.Children.Add(new TranslateTransform(tx, ty));

            var transformed = geometry.Clone();
            transformed.Transform = transform;

            if (_isStroked && _strokeThickness > 0) {
                var pen = new Pen(_strokeBrush ?? Brushes.White, _strokeThickness);
                return transformed.GetWidenedGeometry(pen);
            }

            return transformed;
        }
    }

    /// <summary>
    /// 複数のパスを合成するマスク
    /// </summary>
    public class MultiPathMask : GeometryMaskBase {
        private readonly PathGeometryCollection _paths = new();
        private CombineMode _combineMode = CombineMode.Union;

        public PathGeometryCollection Paths => _paths;
        public CombineMode CombineMode {
            get => _combineMode;
            set => SetField(ref _combineMode, value);
        }

        public override bool IsEmpty => _paths.Count == 0;

        protected override Geometry CreateGeometry(Size size) {
            if (_paths.Count == 0) return new RectangleGeometry(new Rect(size));

            Geometry result = _paths[0];
            for (int i = 1; i < _paths.Count; i++) {
                result = new CombinedGeometry(_combineMode, result, _paths[i]);
            }
            return result;
        }
    }
}