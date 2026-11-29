using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace OpenUtau.Effects.Effects {
    /// <summary>
    /// ブラーエフェクト基底
    /// </summary>
    public abstract class BlurEffectBase : EffectBase {
        private double _radius = 5;
        private BlurType _type = BlurType.Gaussian;
        private int _iterations = 1;

        public double Radius {
            get => _radius;
            set => SetField(ref _radius, Math.Max(0, value));
        }

        public BlurType Type {
            get => _type;
            set => SetField(ref _type, value);
        }

        public int Iterations {
            get => _iterations;
            set => SetField(ref _iterations, Math.Clamp(value, 1, 5));
        }

        public override void Apply(WriteableBitmap bitmap, EffectContext context) {
            // 簡易実装：ボックスブラーで近似
            // 本格的な実装では separable Gaussian / compute shader を使用
            for (int iter = 0; iter < _iterations; iter++) {
                ApplySinglePass(bitmap, context);
            }
        }

        protected abstract void ApplySinglePass(WriteableBitmap bitmap, EffectContext context);

        public override EffectShaderParameters GetShaderParameters() {
            return new EffectShaderParameters {
                ShaderName = "Blur",
                Uniforms = new Dictionary<string, object> {
                    ["radius"] = (float)_radius,
                    ["type"] = (int)_type,
                    ["iterations"] = _iterations
                }
            };
        }

        public override EffectShaderType ShaderType => EffectShaderType.PixelShader;
    }

    public enum BlurType {
        Gaussian,
        Box,
        Motion,
        Zoom,
        Bilateral,
    }

    /// <summary>
    /// ガウシアンブラー
    /// </summary>
    public class GaussianBlurEffect : BlurEffectBase {
        public override string Name => "GaussianBlur";

        protected override void ApplySinglePass(WriteableBitmap bitmap, EffectContext context) {
            using var fb = bitmap.Lock();
            int width = fb.Size.Width;
            int height = fb.Size.Height;
            int stride = fb.RowBytes / 4;

            // カーネル生成
            int k = (int)Math.Ceiling(_radius * 3);
            k = Math.Min(k, 31);
            var kernel = new float[k * 2 + 1];
            double sigma = _radius / 3.0;
            double sum = 0;

            for (int i = -k; i <= k; i++) {
                double x = i / sigma;
                kernel[i + k] = (float)Math.Exp(-x * x / 2);
                sum += kernel[i + k];
            }
            for (int i = 0; i < kernel.Length; i++) kernel[i] /= (float)sum;

            // 水平パス
            var temp = new uint[width * height];
            unsafe {
                uint* src = (uint*)fb.Address.ToPointer();
                fixed (uint* dst = temp) {
                    for (int y = 0; y < height; y++) {
                        for (int x = 0; x < width; x++) {
                            float r = 0, g = 0, b = 0, a = 0;
                            for (int i = -k; i <= k; i++) {
                                int xi = Math.Clamp(x + i, 0, width - 1);
                                uint p = src[y * stride + xi];
                                float w = kernel[i + k];
                                r += ((p >> 16) & 0xFF) * w;
                                g += ((p >> 8) & 0xFF) * w;
                                b += (p & 0xFF) * w;
                                a += ((p >> 24) & 0xFF) * w;
                            }
                            dst[y * width + x] = (uint)(
                                ((byte)Math.Clamp(a, 0, 255) << 24) |
                                ((byte)Math.Clamp(r, 0, 255) << 16) |
                                ((byte)Math.Clamp(g, 0, 255) << 8) |
                                (byte)Math.Clamp(b, 0, 255)
                            );
                        }
                    }
                }

                // 垂直パス
                uint* dstPtr = (uint*)fb.Address.ToPointer();
                for (int y = 0; y < height; y++) {
                    for (int x = 0; x < width; x++) {
                        float r = 0, g = 0, b = 0, a = 0;
                        for (int i = -k; i <= k; i++) {
                            int yi = Math.Clamp(y + i, 0, height - 1);
                            uint p = temp[yi * width + x];
                            float w = kernel[i + k];
                            r += ((p >> 16) & 0xFF) * w;
                            g += ((p >> 8) & 0xFF) * w;
                            b += (p & 0xFF) * w;
                            a += ((p >> 24) & 0xFF) * w;
                        }
                        dstPtr[y * stride + x] = (uint)(
                            ((byte)Math.Clamp(a, 0, 255) << 24) |
                            ((byte)Math.Clamp(r, 0, 255) << 16) |
                            ((byte)Math.Clamp(g, 0, 255) << 8) |
                            (byte)Math.Clamp(b, 0, 255)
                        );
                    }
                }
            }
        }
    }

    /// <summary>
    /// モーションブラー
    /// </summary>
    public class MotionBlurEffect : BlurEffectBase {
        public override string Name => "MotionBlur";

        private double _angle = 0;
        private double _distance = 20;

        public double Angle {
            get => _angle;
            set => SetField(ref _angle, value);
        }

        public double Distance {
            get => _distance;
            set => SetField(ref _distance, Math.Max(0, value));
        }

        protected override void ApplySinglePass(WriteableBitmap bitmap, EffectContext context) {
            // 簡易実装：指定方向にサンプリング
            using var fb = bitmap.Lock();
            int width = fb.Size.Width;
            int height = fb.Size.Height;
            int stride = fb.RowBytes / 4;

            double rad = _angle * Math.PI / 180;
            double dx = Math.Cos(rad);
            double dy = Math.Sin(rad);
            int steps = (int)Math.Max(1, _distance / 2);

            var temp = new uint[width * height];
            unsafe {
                uint* src = (uint*)fb.Address.ToPointer();
                fixed (uint* dst = temp) {
                    for (int y = 0; y < height; y++) {
                        for (int x = 0; x < width; x++) {
                            float r = 0, g = 0, b = 0, a = 0;
                            for (int i = 0; i <= steps; i++) {
                                double t = i / (double)steps;
                                int xi = Math.Clamp((int)(x - dx * _distance * t), 0, width - 1);
                                int yi = Math.Clamp((int)(y - dy * _distance * t), 0, height - 1);
                                uint p = src[yi * stride + xi];
                                r += (p >> 16) & 0xFF;
                                g += (p >> 8) & 0xFF;
                                b += p & 0xFF;
                                a += (p >> 24) & 0xFF;
                            }
                            int count = steps + 1;
                            dst[y * width + x] = (uint)(
                                ((byte)(a / count) << 24) |
                                ((byte)(r / count) << 16) |
                                ((byte)(g / count) << 8) |
                                (byte)(b / count)
                            );
                        }
                    }
                }

                // 書き戻し
                uint* dstPtr = (uint*)fb.Address.ToPointer();
                for (int i = 0; i < width * height; i++) {
                    dstPtr[i] = temp[i];
                }
            }
        }

        public override EffectShaderParameters GetShaderParameters() {
            double rad = _angle * Math.PI / 180;
            return new EffectShaderParameters {
                ShaderName = "MotionBlur",
                Uniforms = new Dictionary<string, object> {
                    ["direction"] = new float[] { (float)Math.Cos(rad), (float)Math.Sin(rad) },
                    ["distance"] = (float)_distance,
                    ["steps"] = (int)(_distance / 2)
                }
            };
        }
    }

    /// <summary>
    /// メッシュワープ（グリッドベースの変形）
    /// </summary>
    public class MeshWarpEffect : EffectBase {
        public override string Name => "MeshWarp";

        private int _gridSize = 8;
        private double _amplitude = 20;
        private double _frequency = 1;
        private double _phase = 0;
        private WarpMode _mode = WarpMode.Sine;

        public int GridSize {
            get => _gridSize;
            set => SetField(ref _gridSize, Math.Clamp(value, 2, 32));
        }

        public double Amplitude {
            get => _amplitude;
            set => SetField(ref _amplitude, Math.Max(0, value));
        }

        public double Frequency {
            get => _frequency;
            set => SetField(ref _frequency, Math.Max(0, value));
        }

        public double Phase {
            get => _phase;
            set => SetField(ref _phase, value);
        }

        public WarpMode Mode {
            get => _mode;
            set => SetField(ref _mode, value);
        }

        public override void Apply(WriteableBitmap bitmap, EffectContext context) {
            using var fb = bitmap.Lock();
            int width = fb.Size.Width;
            int height = fb.Size.Height;
            int stride = fb.RowBytes / 4;

            var temp = new uint[width * height];
            unsafe {
                uint* src = (uint*)fb.Address.ToPointer();
                fixed (uint* dst = temp) {
                    for (int y = 0; y < height; y++) {
                        for (int x = 0; x < width; x++) {
                            double ux = x / (double)width;
                            double uy = y / (double)height;

                            double ox = 0, oy = 0;
                            switch (_mode) {
                                case WarpMode.Sine:
                                    ox = Math.Sin(ux * _frequency * Math.PI * 2 + _phase) * _amplitude;
                                    oy = Math.Sin(uy * _frequency * Math.PI * 2 + _phase) * _amplitude;
                                    break;
                                case WarpMode.Ripple:
                                    double cx = ux - 0.5, cy = uy - 0.5;
                                    double dist = Math.Sqrt(cx * cx + cy * cy);
                                    double wave = Math.Sin(dist * _frequency * Math.PI * 4 - _phase) * _amplitude;
                                    ox = cx * wave / Math.Max(0.001, dist);
                                    oy = cy * wave / Math.Max(0.001, dist);
                                    break;
                                case WarpMode.Twist:
                                    double angle = Math.Atan2(cy, cx) + dist * _frequency * Math.PI * 2 + _phase;
                                    double radius = dist;
                                    ox = radius * Math.Cos(angle) - cx;
                                    oy = radius * Math.Sin(angle) - cy;
                                    break;
                            }

                            int sx = Math.Clamp((int)(x + ox), 0, width - 1);
                            int sy = Math.Clamp((int)(y + oy), 0, height - 1);
                            dst[y * width + x] = src[sy * stride + sx];
                        }
                    }
                }

                uint* dstPtr = (uint*)fb.Address.ToPointer();
                for (int i = 0; i < width * height; i++) {
                    dstPtr[i] = temp[i];
                }
            }
        }

        public override EffectShaderParameters GetShaderParameters() {
            return new EffectShaderParameters {
                ShaderName = "MeshWarp",
                Uniforms = new Dictionary<string, object> {
                    ["gridSize"] = _gridSize,
                    ["amplitude"] = (float)_amplitude,
                    ["frequency"] = (float)_frequency,
                    ["phase"] = (float)_phase,
                    ["mode"] = (int)_mode
                }
            };
        }

        public override EffectShaderType ShaderType => EffectShaderType.PixelShader;
    }

    public enum WarpMode {
        Sine,
        Ripple,
        Twist,
        Bulge,
        Pinch,
    }

    /// <summary>
    /// 透視変形
    /// </summary>
    public class PerspectiveTransformEffect : EffectBase {
        public override string Name => "PerspectiveTransform";

        private Point _topLeft = new Point(0, 0);
        private Point _topRight = new Point(1, 0);
        private Point _bottomRight = new Point(1, 1);
        private Point _bottomLeft = new Point(0, 1);

        public Point TopLeft { get => _topLeft; set => SetField(ref _topLeft, value); }
        public Point TopRight { get => _topRight; set => SetField(ref _topRight, value); }
        public Point BottomRight { get => _bottomRight; set => SetField(ref _bottomRight, value); }
        public Point BottomLeft { get => _bottomLeft; set => SetField(ref _bottomLeft, value); }

        public override void Apply(WriteableBitmap bitmap, EffectContext context) {
            // 透視変換行列を計算して適用（簡易版：バイリニア補間）
            using var fb = bitmap.Lock();
            int width = fb.Size.Width;
            int height = fb.Size.Height;
            int stride = fb.RowBytes / 4;

            var temp = new uint[width * height];
            unsafe {
                uint* src = (uint*)fb.Address.ToPointer();
                fixed (uint* dst = temp) {
                    // 簡易実装：4点から変換マトリックスを作成しピクセルごとに適用
                    // 本格実装では射影変換行列を計算
                    for (int y = 0; y < height; y++) {
                        for (int x = 0; x < width; x++) {
                            double ux = x / (double)width;
                            double uy = y / (double)height;

                            // バイリニア補間でソース座標計算
                            double sx = ux * (1 - uy) + uy * ux; // 簡易
                            double sy = uy;

                            int sxi = Math.Clamp((int)(sx * width), 0, width - 1);
                            int syi = Math.Clamp((int)(sy * height), 0, height - 1);
                            dst[y * width + x] = src[syi * stride + sxi];
                        }
                    }
                }

                uint* dstPtr = (uint*)fb.Address.ToPointer();
                for (int i = 0; i < width * height; i++) {
                    dstPtr[i] = temp[i];
                }
            }
        }

        public override EffectShaderParameters GetShaderParameters() {
            return new EffectShaderParameters {
                ShaderName = "Perspective",
                Uniforms = new Dictionary<string, object> {
                    ["tl"] = new float[] { (float)_topLeft.X, (float)_topLeft.Y },
                    ["tr"] = new float[] { (float)_topRight.X, (float)_topRight.Y },
                    ["br"] = new float[] { (float)_bottomRight.X, (float)_bottomRight.Y },
                    ["bl"] = new float[] { (float)_bottomLeft.X, (float)_bottomLeft.Y }
                }
            };
        }

        public override EffectShaderType ShaderType => EffectShaderType.PixelShader;
    }

    /// <summary>
    /// リップル（波紋）エフェクト
    /// </summary>
    public class RippleEffect : EffectBase {
        public override string Name => "Ripple";

        private Point _center = new Point(0.5, 0.5);
        private double _amplitude = 10;
        private double _frequency = 10;
        private double _phase = 0;
        private double _radius = 1;

        public Point Center { get => _center; set => SetField(ref _center, value); }
        public double Amplitude { get => _amplitude; set => SetField(ref _amplitude, Math.Max(0, value)); }
        public double Frequency { get => _frequency; set => SetField(ref _frequency, Math.Max(0, value)); }
        public double Phase { get => _phase; set => SetField(ref _phase, value); }
        public double Radius { get => _radius; set => SetField(ref _radius, Math.Max(0, value)); }

        public override void Apply(WriteableBitmap bitmap, EffectContext context) {
            using var fb = bitmap.Lock();
            int width = fb.Size.Width;
            int height = fb.Size.Height;
            int stride = fb.RowBytes / 4;

            var temp = new uint[width * height];
            unsafe {
                uint* src = (uint*)fb.Address.ToPointer();
                fixed (uint* dst = temp) {
                    double cx = _center.X * width;
                    double cy = _center.Y * height;
                    double maxR = _radius * Math.Min(width, height) / 2;

                    for (int y = 0; y < height; y++) {
                        for (int x = 0; x < width; x++) {
                            double dx = x - cx;
                            double dy = y - cy;
                            double dist = Math.Sqrt(dx * dx + dy * dy);

                            double factor = 1;
                            if (dist < maxR && maxR > 0) {
                                double wave = Math.Sin(dist * _frequency * Math.PI / maxR - _phase);
                                factor = 1 + wave * _amplitude / maxR;
                            }

                            int sx = Math.Clamp((int)(cx + dx * factor), 0, width - 1);
                            int sy = Math.Clamp((int)(cy + dy * factor), 0, height - 1);
                            dst[y * width + x] = src[syi * stride + sx];
                        }
                    }
                }

                uint* dstPtr = (uint*)fb.Address.ToPointer();
                for (int i = 0; i < width * height; i++) dstPtr[i] = temp[i];
            }
        }

        public override EffectShaderParameters GetShaderParameters() {
            return new EffectShaderParameters {
                ShaderName = "Ripple",
                Uniforms = new Dictionary<string, object> {
                    ["center"] = new float[] { (float)_center.X, (float)_center.Y },
                    ["amplitude"] = (float)_amplitude,
                    ["frequency"] = (float)_frequency,
                    ["phase"] = (float)_phase,
                    ["radius"] = (float)_radius
                }
            };
        }

        public override EffectShaderType ShaderType => EffectShaderType.PixelShader;
    }
}