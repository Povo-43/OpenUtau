using System;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace OpenUtau.Controls.Effects.Masks {
    /// <summary>
    /// 画像のアルファチャンネルをマスクとして使用
    /// </summary>
    public class ImageMask : MaskBase {
        private IImage? _image;
        private string? _source;
        private Stretch _stretch = Stretch.Uniform;
        private RelativeRect _bounds = RelativeRect.Fill;
        private double _threshold = 0.01; // アルファ閾値（0-1）
        private bool _invert = false;
        private bool _useLuminance = false; // true=輝度ベース, false=アルファベース

        public IImage? Image {
            get => _image;
            set => SetField(ref _image, value);
        }

        public string? Source {
            get => _source;
            set {
                if (SetField(ref _source, value)) {
                    LoadImage(value);
                }
            }
        }

        public Stretch Stretch {
            get => _stretch;
            set => SetField(ref _stretch, value);
        }

        public RelativeRect Bounds {
            get => _bounds;
            set => SetField(ref _bounds, value);
        }

        public double Threshold {
            get => _threshold;
            set => SetField(ref _threshold, Math.Clamp(value, 0, 1));
        }

        public bool Invert {
            get => _invert;
            set => SetField(ref _invert, value);
        }

        public bool UseLuminance {
            get => _useLuminance;
            set => SetField(ref _useLuminance, value);
        }

        public override bool IsEmpty => _image == null && string.IsNullOrEmpty(_source);

        private void LoadImage(string? path) {
            if (string.IsNullOrEmpty(path)) {
                _image = null;
                return;
            }
            try {
                _image = new Bitmap(path);
                RaisePropertyChanged(nameof(Image));
            } catch {
                _image = null;
            }
        }

        public override Geometry GetClipGeometry(Size size) {
            // 画像マスクはジオメトリクリップ不可 → OpacityBrushで対応
            return new RectangleGeometry(new Rect(size));
        }

        public override Brush GetOpacityBrush(Size size) {
            if (_image == null) return null;

            var bounds = _bounds.ToAbsolute(size);
            var imgSize = _image.Size;
            if (imgSize.Width <= 0 || imgSize.Height <= 0) return null;

            // ストレッチ計算
            double scaleX, scaleY;
            switch (_stretch) {
                case Stretch.Uniform:
                    double scale = Math.Min(bounds.Width / imgSize.Width, bounds.Height / imgSize.Height);
                    scaleX = scaleY = scale;
                    break;
                case Stretch.UniformToFill:
                    scale = Math.Max(bounds.Width / imgSize.Width, bounds.Height / imgSize.Height);
                    scaleX = scaleY = scale;
                    break;
                case Stretch.Fill:
                    scaleX = bounds.Width / imgSize.Width;
                    scaleY = bounds.Height / imgSize.Height;
                    break;
                case Stretch.None:
                default:
                    scaleX = scaleY = 1;
                    break;
            }

            double drawWidth = imgSize.Width * scaleX;
            double drawHeight = imgSize.Height * scaleY;
            double tx = bounds.X + (bounds.Width - drawWidth) / 2;
            double ty = bounds.Y + (bounds.Height - drawHeight) / 2;

            var transform = new TransformGroup();
            transform.Children.Add(new TranslateTransform(tx, ty));
            transform.Children.Add(new ScaleTransform(scaleX, scaleY));

            // カスタムピクセルシェーダーで閾値処理を行う場合はImageBrushにエフェクトを適用
            // ここでは基本的なImageBrushを返す（閾値処理はシェーダー側で）
            var brush = new ImageBrush(_image) {
                Stretch = _stretch,
                AlignmentX = AlignmentX.Center,
                AlignmentY = AlignmentY.Center,
                SourceRect = new RelativeRect(0, 0, 1, 1, RelativeUnit.Relative),
                DestinationRect = new RelativeRect(
                    tx / size.Width, ty / size.Height,
                    drawWidth / size.Width, drawHeight / size.Height,
                    RelativeUnit.Relative
                ),
                Transform = transform
            };

            return brush;
        }
    }

    /// <summary>
    /// 書き込み可能ビットマップから動的マスクを生成
    /// </summary>
    public class DynamicImageMask : ImageMask {
        private WriteableBitmap? _writeableBitmap;
        private Action<WriteableBitmap>? _updateAction;

        public WriteableBitmap? WriteableBitmap {
            get => _writeableBitmap;
            set {
                if (SetField(ref _writeableBitmap, value)) {
                    Image = value;
                }
            }
        }

        public Action<WriteableBitmap>? UpdateAction {
            get => _updateAction;
            set => SetField(ref _updateAction, value);
        }

        public void Update() {
            if (_writeableBitmap != null && _updateAction != null) {
                using (var fb = _writeableBitmap.Lock()) {
                    _updateAction(_writeableBitmap);
                }
                RaiseChanged();
            }
        }
    }
}