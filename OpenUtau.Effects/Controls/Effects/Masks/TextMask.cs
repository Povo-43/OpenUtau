using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace OpenUtau.Effects.Masks {
    /// <summary>
    /// テキストをマスクとして使用（フォントグリフの形でクリッピング）
    /// </summary>
    public class TextMask : GeometryMaskBase {
        private string _text = "";
        private FontFamily _fontFamily = FontFamily.Default;
        private double _fontSize = 48;
        private FontStyle _fontStyle = FontStyle.Normal;
        private FontWeight _fontWeight = FontWeight.Normal;
        private FontStretch _fontStretch = FontStretch.Normal;
        private TextAlignment _alignment = TextAlignment.Center;
        private RelativeRect _bounds = RelativeRect.Fill;
        private double _maxWidth = double.PositiveInfinity;
        private double _maxHeight = double.PositiveInfinity;
        private double _characterSpacing = 0;
        private double _lineHeight = 0;

        public string Text {
            get => _text;
            set => SetField(ref _text, value ?? "");
        }

        public FontFamily FontFamily {
            get => _fontFamily;
            set => SetField(ref _fontFamily, value ?? FontFamily.Default);
        }

        public double FontSize {
            get => _fontSize;
            set => SetField(ref _fontSize, Math.Max(1, value));
        }

        public FontStyle FontStyle {
            get => _fontStyle;
            set => SetField(ref _fontStyle, value);
        }

        public FontWeight FontWeight {
            get => _fontWeight;
            set => SetField(ref _fontWeight, value);
        }

        public FontStretch FontStretch {
            get => _fontStretch;
            set => SetField(ref _fontStretch, value);
        }

        public TextAlignment Alignment {
            get => _alignment;
            set => SetField(ref _alignment, value);
        }

        public RelativeRect Bounds {
            get => _bounds;
            set => SetField(ref _bounds, value);
        }

        public double MaxWidth {
            get => _maxWidth;
            set => SetField(ref _maxWidth, Math.Max(0, value));
        }

        public double MaxHeight {
            get => _maxHeight;
            set => SetField(ref _maxHeight, Math.Max(0, value));
        }

        public double CharacterSpacing {
            get => _characterSpacing;
            set => SetField(ref _characterSpacing, value);
        }

        public double LineHeight {
            get => _lineHeight;
            set => SetField(ref _lineHeight, Math.Max(0, value));
        }

        public override bool IsEmpty => string.IsNullOrEmpty(_text);

        protected override Geometry CreateGeometry(Size size) {
            if (string.IsNullOrEmpty(_text)) return new RectangleGeometry(new Rect(size));

            var bounds = _bounds.ToAbsolute(size);
            var typeface = new Typeface(_fontFamily, _fontSize, _fontStyle, _fontWeight, _fontStretch);
            var formattedText = new FormattedText(
                _text,
                typeface,
                _alignment,
                TextWrapping.Wrap,
                double.IsPositiveInfinity(_maxWidth) ? bounds.Width : Math.Min(bounds.Width, _maxWidth),
                double.IsPositiveInfinity(_lineHeight) ? _fontSize * 1.2 : _lineHeight
            ) {
                Constraint = new Size(
                    double.IsPositiveInfinity(_maxWidth) ? bounds.Width : Math.Min(bounds.Width, _maxWidth),
                    double.IsPositiveInfinity(_maxHeight) ? bounds.Height : Math.Min(bounds.Height, _maxHeight)
                ),
                CharacterSpacing = _characterSpacing
            };

            // テキストのジオメトリを取得
            var geometry = formattedText.BuildGeometry(new Point(0, 0));

            // 中心合わせ
            var geoBounds = geometry.Bounds;
            double tx = bounds.X + (bounds.Width - geoBounds.Width) / 2 - geoBounds.X;
            double ty = bounds.Y + (bounds.Height - geoBounds.Height) / 2 - geoBounds.Y;

            var transform = new TranslateTransform(tx, ty);
            var transformed = geometry.Clone();
            transformed.Transform = transform;

            return transformed;
        }
    }

    /// <summary>
    /// アウトラインテキストマスク（ストロークのみ）
    /// </summary>
    public class OutlinedTextMask : TextMask {
        private double _strokeThickness = 2;
        private Brush? _strokeBrush;

        public double StrokeThickness {
            get => _strokeThickness;
            set => SetField(ref _strokeThickness, Math.Max(0, value));
        }

        public Brush? StrokeBrush {
            get => _strokeBrush;
            set => SetField(ref _strokeBrush, value);
        }

        protected override Geometry CreateGeometry(Size size) {
            var baseGeometry = base.CreateGeometry(size);
            if (_strokeThickness <= 0) return baseGeometry;

            var pen = new Pen(_strokeBrush ?? Brushes.White, _strokeThickness);
            return baseGeometry.GetWidenedGeometry(pen);
        }
    }
}