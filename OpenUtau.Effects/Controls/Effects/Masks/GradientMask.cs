using System;
using System.Collections.Generic;
using System.ComponentModel;
using Avalonia;
using Avalonia.Media;

namespace OpenUtau.Effects.Masks {
    /// <summary>
    /// グラデーションマスク（リニア・ラジアル・コニカル・スイープ）
    /// </summary>
    public enum GradientType {
        Linear,
        Radial,
        Conic,
        Sweep,
    }

    public class GradientMask : MaskBase {
        private GradientType _type = GradientType.Linear;
        private readonly GradientStopCollection _stops = new();
        private RelativePoint _startPoint = new RelativePoint(0, 0, RelativeUnit.Relative);
        private RelativePoint _endPoint = new RelativePoint(1, 1, RelativeUnit.Relative);
        private RelativePoint _center = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
        private double _radiusX = 0.5;
        private double _radiusY = 0.5;
        private double _angle = 0;
        private GradientSpreadMethod _spreadMethod = GradientSpreadMethod.Pad;
        private RelativeRect _bounds = RelativeRect.Fill;

        public GradientType Type {
            get => _type;
            set => SetField(ref _type, value);
        }

        public GradientStopCollection Stops => _stops;

        public RelativePoint StartPoint {
            get => _startPoint;
            set => SetField(ref _startPoint, value);
        }

        public RelativePoint EndPoint {
            get => _endPoint;
            set => SetField(ref _endPoint, value);
        }

        public RelativePoint Center {
            get => _center;
            set => SetField(ref _center, value);
        }

        public double RadiusX {
            get => _radiusX;
            set => SetField(ref _radiusX, Math.Max(0, value));
        }

        public double RadiusY {
            get => _radiusY;
            set => SetField(ref _radiusY, Math.Max(0, value));
        }

        public double Angle {
            get => _angle;
            set => SetField(ref _angle, value);
        }

        public GradientSpreadMethod SpreadMethod {
            get => _spreadMethod;
            set => SetField(ref _spreadMethod, value);
        }

        public RelativeRect Bounds {
            get => _bounds;
            set => SetField(ref _bounds, value);
        }

        public override bool IsEmpty => _stops.Count == 0;

        public override Geometry GetClipGeometry(Size size) {
            return new RectangleGeometry(new Rect(size));
        }

        public override Brush GetOpacityBrush(Size size) {
            if (_stops.Count == 0) return null;

            var bounds = _bounds.ToAbsolute(size);
            Brush brush = _type switch {
                GradientType.Linear => new LinearGradientBrush(_stops) {
                    StartPoint = _startPoint,
                    EndPoint = _endPoint,
                    SpreadMethod = _spreadMethod,
                },
                GradientType.Radial => new RadialGradientBrush(_stops) {
                    Center = _center,
                    RadiusX = _radiusX,
                    RadiusY = _radiusY,
                    SpreadMethod = _spreadMethod,
                },
                GradientType.Conic => new ConicGradientBrush(_stops) {
                    Center = _center,
                    Angle = _angle,
                    SpreadMethod = _spreadMethod,
                },
                GradientType.Sweep => new SweepGradientBrush(_stops) {
                    Center = _center,
                    SpreadMethod = _spreadMethod,
                },
                _ => new LinearGradientBrush(_stops)
            };

            // DestinationRect で境界を制限
            if (brush is GradientBrush gb) {
                gb.DestinationRect = new RelativeRect(
                    bounds.X / size.Width, bounds.Y / size.Height,
                    bounds.Width / size.Width, bounds.Height / size.Height,
                    RelativeUnit.Relative
                );
            }

            return brush;
        }

        /// <summary>
        /// プリセット：アルファフェード（不透明→透明）
        /// </summary>
        public static GradientMask CreateAlphaFade(double startAlpha = 1, double endAlpha = 0, GradientType type = GradientType.Linear) {
            var mask = new GradientMask { Type = type };
            mask.Stops.Add(new GradientStop(Color.FromArgb((byte)(startAlpha * 255), 255, 255, 255), 0));
            mask.Stops.Add(new GradientStop(Color.FromArgb((byte)(endAlpha * 255), 255, 255, 255), 1));
            return mask;
        }

        /// <summary>
        /// プリセット：ビネット（中心不透明、周辺透明）
        /// </summary>
        public static GradientMask CreateVignette(double innerRadius = 0.5, double outerRadius = 1) {
            var mask = new GradientMask { Type = GradientType.Radial };
            mask.Stops.Add(new GradientStop(Colors.White, 0));
            mask.Stops.Add(new GradientStop(Colors.White, innerRadius));
            mask.Stops.Add(new GradientStop(Colors.Transparent, outerRadius));
            return mask;
        }
    }

    /// <summary>
    /// 複数のグラデーションを合成するマスク
    /// </summary>
    public class MultiGradientMask : MaskBase {
        private readonly List<GradientMask> _gradients = new();
        private BlendMode _blendMode = BlendMode.Normal;

        public IReadOnlyList<GradientMask> Gradients => _gradients;
        public BlendMode BlendMode {
            get => _blendMode;
            set => SetField(ref _blendMode, value);
        }

        public void Add(GradientMask gradient) {
            _gradients.Add(gradient);
            gradient.Changed += OnChildChanged;
            RaiseChanged();
        }

        public void Remove(GradientMask gradient) {
            _gradients.Remove(gradient);
            gradient.Changed -= OnChildChanged;
            RaiseChanged();
        }

        private void OnChildChanged(object? sender, EventArgs e) => RaiseChanged();

        public override bool IsEmpty => _gradients.Count == 0;

        public override Geometry GetClipGeometry(Size size) => new RectangleGeometry(new Rect(size));

        public override Brush GetOpacityBrush(Size size) {
            if (_gradients.Count == 0) return null;
            if (_gradients.Count == 1) return _gradients[0].GetOpacityBrush(size);

            // 複数グラデーションの合成は DrawingGroup で行う
            var group = new DrawingGroup { BlendMode = _blendMode };
            foreach (var g in _gradients) {
                var brush = g.GetOpacityBrush(size);
                if (brush != null) {
                    group.Children.Add(new GeometryDrawing(brush, null, new RectangleGeometry(new Rect(size))));
                }
            }
            return new DrawingBrush(group) { Stretch = Stretch.None };
        }
    }
}