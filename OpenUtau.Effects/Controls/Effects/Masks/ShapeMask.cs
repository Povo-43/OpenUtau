using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Media;

namespace OpenUtau.Effects.Masks {
    /// <summary>
    /// 基本図形マスク（矩形・角丸矩形・楕円・円）
    /// </summary>
    public enum ShapeType {
        Rectangle,
        RoundedRectangle,
        Ellipse,
        Circle,
    }

    public class ShapeMask : GeometryMaskBase {
        private ShapeType _shape = ShapeType.Rectangle;
        private RelativeRect _bounds = RelativeRect.Fill;
        private CornerRadius _cornerRadius = new CornerRadius(0);
        private bool _uniformRadius = true;
        private double _radiusX = 0;
        private double _radiusY = 0;

        /// <summary>図形の種類</summary>
        public ShapeType Shape {
            get => _shape;
            set => SetField(ref _shape, value);
        }

        /// <summary>相対的な境界（0-1の範囲で指定、Fillで全体）</summary>
        public RelativeRect Bounds {
            get => _bounds;
            set => SetField(ref _bounds, value);
        }

        /// <summary>角丸半径（RoundedRectangle用）</summary>
        public CornerRadius CornerRadius {
            get => _cornerRadius;
            set => SetField(ref _cornerRadius, value);
        }

        /// <summary>均一な半径を使うか（Circle/Ellipse用）</summary>
        public bool UniformRadius {
            get => _uniformRadius;
            set => SetField(ref _uniformRadius, value);
        }

        /// <summary>X方向半径（Ellipse用、UniformRadius=false時）</summary>
        public double RadiusX {
            get => _radiusX;
            set => SetField(ref _radiusX, value);
        }

        /// <summary>Y方向半径（Ellipse用、UniformRadius=false時）</summary>
        public double RadiusY {
            get => _radiusY;
            set => SetField(ref _radiusY, value);
        }

        public override bool IsEmpty => false;

        protected override Geometry CreateGeometry(Size size) {
            var rect = _bounds.ToAbsolute(size);
            switch (_shape) {
                case ShapeType.Rectangle:
                    return new RectangleGeometry(rect);
                case ShapeType.RoundedRectangle:
                    return new RectangleGeometry(rect, _cornerRadius);
                case ShapeType.Circle:
                    double r = _uniformRadius
                        ? Math.Min(rect.Width, rect.Height) / 2
                        : Math.Min(_radiusX * size.Width, _radiusY * size.Height);
                    return new EllipseGeometry(new Rect(rect.Center.X - r, rect.Center.Y - r, r * 2, r * 2));
                case ShapeType.Ellipse:
                    double rx = _uniformRadius
                        ? rect.Width / 2
                        : _radiusX * size.Width;
                    double ry = _uniformRadius
                        ? rect.Height / 2
                        : _radiusY * size.Height;
                    return new EllipseGeometry(new Rect(rect.Center.X - rx, rect.Center.Y - ry, rx * 2, ry * 2));
                default:
                    return new RectangleGeometry(rect);
            }
        }
    }

    /// <summary>
    /// ポリゴンマスク（正多角形・星形等）
    /// </summary>
    public class PolygonMask : GeometryMaskBase {
        private int _sides = 6;
        private double _rotation = 0;
        private double _innerRadiusRatio = 0; // 0=正多角形, >0=星形
        private RelativeRect _bounds = RelativeRect.Fill;

        public int Sides {
            get => _sides;
            set => SetField(ref _sides, Math.Max(3, value));
        }

        public double Rotation {
            get => _rotation;
            set => SetField(ref _rotation, value);
        }

        public double InnerRadiusRatio {
            get => _innerRadiusRatio;
            set => SetField(ref _innerRadiusRatio, Math.Clamp(value, 0, 1));
        }

        public RelativeRect Bounds {
            get => _bounds;
            set => SetField(ref _bounds, value);
        }

        public override bool IsEmpty => _sides < 3;

        protected override Geometry CreateGeometry(Size size) {
            var rect = _bounds.ToAbsolute(size);
            var center = rect.Center;
            double outerRadius = Math.Min(rect.Width, rect.Height) / 2;
            double innerRadius = outerRadius * _innerRadiusRatio;

            var points = new PointCollection();
            double angleStep = Math.PI * 2 / _sides;
            double startAngle = _rotation - Math.PI / 2;

            for (int i = 0; i < _sides; i++) {
                double angle = startAngle + i * angleStep;
                double r = (i % 2 == 0 && _innerRadiusRatio > 0) ? innerRadius : outerRadius;
                points.Add(new Point(
                    center.X + r * Math.Cos(angle),
                    center.Y + r * Math.Sin(angle)
                ));
            }

            var stream = new StreamGeometry();
            using (var ctx = stream.Open()) {
                ctx.BeginFigure(points[0], true);
                ctx.PolyLineTo(points.Skip(1), true, true);
            }
            return stream;
        }
    }
}