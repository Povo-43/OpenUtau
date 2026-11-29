using System;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.PixelColorUtils;

namespace OpenUtau.Controls.Effects.Effects {
    /// <summary>
    /// カラーマトリクスエフェクト（3x3または4x4行列で色変換）
    /// </summary>
    public class ColorMatrixEffect : EffectBase {
        public override string Name => "ColorMatrix";

        private Matrix _matrix = Matrix.Identity;
        private Vector _offset = new Vector(0, 0);

        public Matrix Matrix {
            get => _matrix;
            set => SetField(ref _matrix, value);
        }

        public Vector Offset {
            get => _offset;
            set => SetField(ref _offset, value);
        }

        /// <summary>
        /// 4x5行列（RGBA + オフセット）で設定
        /// </summary>
        public void SetMatrix(double[] m) {
            if (m.Length >= 20) {
                _matrix = new Matrix(m[0], m[1], m[5], m[6], m[10], m[11]);
                _offset = new Vector(m[15], m[16]); // 簡易版
                RaiseChanged();
            }
        }

        /// <summary>
        /// 色相回転行列を作成（度数法）
        /// </summary>
        public static ColorMatrixEffect CreateHueRotation(double degrees) {
            double rad = degrees * Math.PI / 180;
            double cos = Math.Cos(rad);
            double sin = Math.Sin(rad);

            // BT.709 luminance coefficients
            double lumR = 0.2126, lumG = 0.7152, lumB = 0.0722;

            var m = new double[20];
            m[0] = lumR + cos * (1 - lumR) + sin * (-lumR);
            m[1] = lumG + cos * (-lumG) + sin * (-lumG);
            m[2] = lumB + cos * (-lumB) + sin * (1 - lumB);
            m[3] = 0; m[4] = 0;

            m[5] = lumR + cos * (-lumR) + sin * (0.143);
            m[6] = lumG + cos * (1 - lumG) + sin * (0.140);
            m[7] = lumB + cos * (-lumB) + sin * (-0.283);
            m[8] = 0; m[9] = 0;

            m[10] = lumR + cos * (-lumR) + sin * (-(1 - lumR));
            m[11] = lumG + cos * (-lumG) + sin * (lumG);
            m[12] = lumB + cos * (1 - lumB) + sin * (lumB);
            m[13] = 0; m[14] = 0;

            m[15] = m[16] = m[17] = m[18] = 0;
            m[19] = 1;

            var effect = new ColorMatrixEffect();
            effect.SetMatrix(m);
            return effect;
        }

        /// <summary>
        /// 彩度調整行列
        /// </summary>
        public static ColorMatrixEffect CreateSaturation(double saturation) {
            double lumR = 0.2126, lumG = 0.7152, lumB = 0.0722;
            var m = new double[20];
            m[0] = lumR + saturation * (1 - lumR);
            m[1] = lumG - saturation * lumG;
            m[2] = lumB - saturation * lumB;
            m[3] = 0; m[4] = 0;

            m[5] = lumR - saturation * lumR;
            m[6] = lumG + saturation * (1 - lumG);
            m[7] = lumB - saturation * lumB;
            m[8] = 0; m[9] = 0;

            m[10] = lumR - saturation * lumR;
            m[11] = lumG - saturation * lumG;
            m[12] = lumB + saturation * (1 - lumB);
            m[13] = 0; m[14] = 0;

            m[15] = m[16] = m[17] = m[18] = 0;
            m[19] = 1;

            var effect = new ColorMatrixEffect();
            effect.SetMatrix(m);
            return effect;
        }

        /// <summary>
        /// 明度/コントラスト調整
        /// </summary>
        public static ColorMatrixEffect CreateBrightnessContrast(double brightness, double contrast) {
            var m = new double[20];
            m[0] = m[6] = m[12] = contrast;
            m[1] = m[2] = m[5] = m[7] = m[10] = m[11] = 0;
            m[15] = m[16] = m[17] = brightness;
            m[19] = 1;

            var effect = new ColorMatrixEffect();
            effect.SetMatrix(m);
            return effect;
        }

        public override void Apply(WriteableBitmap bitmap, EffectContext context) {
            using var fb = bitmap.Lock();
            var pixels = fb.Address;
            int width = fb.Size.Width;
            int height = fb.Size.Height;
            int stride = fb.RowBytes / 4;

            unsafe {
                uint* ptr = (uint*)pixels.ToPointer();
                for (int y = 0; y < height; y++) {
                    for (int x = 0; x < width; x++) {
                        uint pixel = ptr[y * stride + x];
                        byte r = (byte)(pixel >> 16);
                        byte g = (byte)(pixel >> 8);
                        byte b = (byte)pixel;
                        byte a = (byte)(pixel >> 24);

                        float rf = r / 255f;
                        float gf = g / 255f;
                        float bf = b / 255f;

                        float nr = (float)(rf * _matrix.M11 + gf * _matrix.M12 + bf * _matrix.M21 + _offset.X);
                        float ng = (float)(rf * _matrix.M21 + gf * _matrix.M22 + bf * _matrix.M21 + _offset.Y);
                        float nb = (float)(rf * _matrix.M21 + gf * _matrix.M21 + bf * _matrix.M22);

                        nr = Math.Clamp(nr, 0, 1);
                        ng = Math.Clamp(ng, 0, 1);
                        nb = Math.Clamp(nb, 0, 1);

                        ptr[y * stride + x] = (uint)(
                            (a << 24) |
                            ((byte)(nr * 255) << 16) |
                            ((byte)(ng * 255) << 8) |
                            (byte)(nb * 255)
                        );
                    }
                }
            }
        }

        public override EffectShaderParameters GetShaderParameters() {
            return new EffectShaderParameters {
                ShaderName = "ColorMatrix",
                Uniforms = new Dictionary<string, object> {
                    ["matrix"] = new float[] {
                        (float)_matrix.M11, (float)_matrix.M12, 0, 0,
                        (float)_matrix.M21, (float)_matrix.M22, 0, 0,
                        0, 0, 1, 0,
                        (float)_offset.X, (float)_offset.Y, 0, 0
                    }
                }
            };
        }

        public override EffectShaderType ShaderType => EffectShaderType.PixelShader;
    }

    /// <summary>
    /// HSL（色相・彩度・明度）調整
    /// </summary>
    public class HueSaturationLightnessEffect : EffectBase {
        public override string Name => "HueSaturationLightness";

        private double _hue = 0;        // -180 to 180
        private double _saturation = 1; // 0 to 2+
        private double _lightness = 0;  // -1 to 1
        private bool _colorize = false;

        public double Hue {
            get => _hue;
            set => SetField(ref _hue, Math.Clamp(value, -180, 180));
        }

        public double Saturation {
            get => _saturation;
            set => SetField(ref _saturation, Math.Max(0, value));
        }

        public double Lightness {
            get => _lightness;
            set => SetField(ref _lightness, Math.Clamp(value, -1, 1));
        }

        public bool Colorize {
            get => _colorize;
            set => SetField(ref _colorize, value);
        }

        public override void Apply(WriteableBitmap bitmap, EffectContext context) {
            using var fb = bitmap.Lock();
            int width = fb.Size.Width;
            int height = fb.Size.Height;
            int stride = fb.RowBytes / 4;

            double hueRad = _hue * Math.PI / 180;
            double cosH = Math.Cos(hueRad);
            double sinH = Math.Sin(hueRad);

            unsafe {
                uint* ptr = (uint*)fb.Address.ToPointer();
                for (int y = 0; y < height; y++) {
                    for (int x = 0; x < width; x++) {
                        uint pixel = ptr[y * stride + x];
                        byte r = (byte)(pixel >> 16);
                        byte g = (byte)(pixel >> 8);
                        byte b = (byte)pixel;
                        byte a = (byte)(pixel >> 24);

                        if (_colorize) {
                            // グレースケール化してから色相適用
                            double gray = 0.2126 * r + 0.7152 * g + 0.0722 * b;
                            r = g = b = (byte)gray;
                        }

                        // RGB to HSL
                        double rf = r / 255.0, gf = g / 255.0, bf = b / 255.0;
                        double max = Math.Max(rf, Math.Max(gf, bf));
                        double min = Math.Min(rf, Math.Min(gf, bf));
                        double l = (max + min) / 2;
                        double s = 0, h = 0;

                        if (max != min) {
                            double d = max - min;
                            s = l > 0.5 ? d / (2 - max - min) : d / (max + min);
                            if (max == rf) h = (gf - bf) / d + (gf < bf ? 6 : 0);
                            else if (max == gf) h = (bf - rf) / d + 2;
                            else h = (rf - gf) / d + 4;
                            h *= 60;
                        }

                        // Apply adjustments
                        h = (h + _hue) % 360;
                        if (h < 0) h += 360;
                        s = Math.Clamp(s * _saturation, 0, 1);
                        l = Math.Clamp(l + _lightness, 0, 1);

                        // HSL to RGB
                        double c = (1 - Math.Abs(2 * l - 1)) * s;
                        double x = c * (1 - Math.Abs((h / 60) % 2 - 1));
                        double m = l - c / 2;
                        double nr, ng, nb;

                        if (h < 60) { nr = c; ng = x; nb = 0; }
                        else if (h < 120) { nr = x; ng = c; nb = 0; }
                        else if (h < 180) { nr = 0; ng = c; nb = x; }
                        else if (h < 240) { nr = 0; ng = x; nb = c; }
                        else if (h < 300) { nr = x; ng = 0; nb = c; }
                        else { nr = c; ng = 0; nb = x; }

                        nr = Math.Clamp((nr + m) * 255, 0, 255);
                        ng = Math.Clamp((ng + m) * 255, 0, 255);
                        nb = Math.Clamp((nb + m) * 255, 0, 255);

                        ptr[y * stride + x] = (uint)(
                            (a << 24) |
                            ((byte)nr << 16) |
                            ((byte)ng << 8) |
                            (byte)nb
                        );
                    }
                }
            }
        }

        public override EffectShaderParameters GetShaderParameters() {
            return new EffectShaderParameters {
                ShaderName = "HSL",
                Uniforms = new Dictionary<string, object> {
                    ["hue"] = (float)(_hue / 180.0 * Math.PI),
                    ["saturation"] = (float)_saturation,
                    ["lightness"] = (float)_lightness,
                    ["colorize"] = _colorize ? 1 : 0
                }
            };
        }

        public override EffectShaderType ShaderType => EffectShaderType.PixelShader;
    }

    /// <summary>
    /// グラデーションマップ（グレースケール値をグラデーションにマッピング）
    /// </summary>
    public class GradientMapEffect : EffectBase {
        public override string Name => "GradientMap";

        private readonly GradientStopCollection _stops = new();
        private BlendMode _blendMode = BlendMode.Normal;

        public GradientStopCollection Stops => _stops;

        public new BlendMode BlendMode {
            get => _blendMode;
            set => SetField(ref _blendMode, value);
        }

        public override void Apply(WriteableBitmap bitmap, EffectContext context) {
            if (_stops.Count < 2) return;

            using var fb = bitmap.Lock();
            int width = fb.Size.Width;
            int height = fb.Size.Height;
            int stride = fb.RowBytes / 4;

            // グラデーションを256段階のルックアップテーブルに焼き込み
            var lut = new uint[256];
            for (int i = 0; i < 256; i++) {
                double t = i / 255.0;
                Color c = InterpolateGradient(t);
                lut[i] = (uint)((c.A << 24) | (c.R << 16) | (c.G << 8) | c.B);
            }

            unsafe {
                uint* ptr = (uint*)fb.Address.ToPointer();
                for (int y = 0; y < height; y++) {
                    for (int x = 0; x < width; x++) {
                        uint pixel = ptr[y * stride + x];
                        byte r = (byte)(pixel >> 16);
                        byte g = (byte)(pixel >> 8);
                        byte b = (byte)pixel;
                        byte a = (byte)(pixel >> 24);

                        // 輝度計算
                        int lum = (int)(0.2126 * r + 0.7152 * g + 0.0722 * b);
                        uint mapped = lut[lum];

                        // 元のアルファを保持
                        ptr[y * stride + x] = (a << 24) | (mapped & 0xFFFFFF);
                    }
                }
            }
        }

        private Color InterpolateGradient(double t) {
            if (_stops.Count == 0) return Colors.White;
            if (_stops.Count == 1) return _stops[0].Color;

            // オフセット順にソート
            var sorted = _stops.OrderBy(s => s.Offset).ToArray();
            for (int i = 0; i < sorted.Length - 1; i++) {
                if (t >= sorted[i].Offset && t <= sorted[i + 1].Offset) {
                    double localT = (t - sorted[i].Offset) / (sorted[i + 1].Offset - sorted[i].Offset);
                    return LerpColor(sorted[i].Color, sorted[i + 1].Color, localT);
                }
            }
            return t <= sorted[0].Offset ? sorted[0].Color : sorted[^1].Color;
        }

        private static Color LerpColor(Color a, Color b, double t) {
            return Color.FromArgb(
                (byte)Math.Round(a.A + (b.A - a.A) * t),
                (byte)Math.Round(a.R + (b.R - a.R) * t),
                (byte)Math.Round(a.G + (b.G - a.G) * t),
                (byte)Math.Round(a.B + (b.B - a.B) * t)
            );
        }

        public override EffectShaderParameters GetShaderParameters() {
            var stops = _stops.OrderBy(s => s.Offset).ToArray();
            float[] offsets = new float[stops.Length];
            float[] colors = new float[stops.Length * 4];
            for (int i = 0; i < stops.Length; i++) {
                offsets[i] = (float)stops[i].Offset;
                var c = stops[i].Color;
                colors[i * 4] = c.R / 255f;
                colors[i * 4 + 1] = c.G / 255f;
                colors[i * 4 + 2] = c.B / 255f;
                colors[i * 4 + 3] = c.A / 255f;
            }
            return new EffectShaderParameters {
                ShaderName = "GradientMap",
                Uniforms = new Dictionary<string, object> {
                    ["stopCount"] = stops.Length,
                    ["offsets"] = offsets,
                    ["colors"] = colors
                }
            };
        }

        public override EffectShaderType ShaderType => EffectShaderType.PixelShader;

        /// <summary>
        /// プリセット：カラフル
        /// </summary>
        public static GradientMapEffect CreateRainbow() {
            var e = new GradientMapEffect();
            e.Stops.Add(new GradientStop(Colors.Red, 0));
            e.Stops.Add(new GradientStop(Colors.Yellow, 0.2));
            e.Stops.Add(new GradientStop(Colors.Lime, 0.4));
            e.Stops.Add(new GradientStop(Colors.Cyan, 0.6));
            e.Stops.Add(new GradientStop(Colors.Blue, 0.8));
            e.Stops.Add(new GradientStop(Colors.Magenta, 1));
            return e;
        }

        /// <summary>
        /// プリセット：セピア
        /// </summary>
        public static GradientMapEffect CreateSepia() {
            var e = new GradientMapEffect();
            e.Stops.Add(new GradientStop(Color.FromRgb(0, 0, 0), 0));
            e.Stops.Add(new GradientStop(Color.FromRgb(112, 66, 20), 0.5));
            e.Stops.Add(new GradientStop(Color.FromRgb(255, 237, 196), 1));
            return e;
        }
    }

    /// <summary>
    /// ポスタライズ（階調削減）
    /// </summary>
    public class PosterizeEffect : EffectBase {
        public override string Name => "Posterize";

        private int _levels = 4; // 2-256

        public int Levels {
            get => _levels;
            set => SetField(ref _levels, Math.Clamp(value, 2, 256));
        }

        public override void Apply(WriteableBitmap bitmap, EffectContext context) {
            using var fb = bitmap.Lock();
            int width = fb.Size.Width;
            int height = fb.Size.Height;
            int stride = fb.RowBytes / 4;
            double step = 255.0 / (_levels - 1);

            unsafe {
                uint* ptr = (uint*)fb.Address.ToPointer();
                for (int y = 0; y < height; y++) {
                    for (int x = 0; x < width; x++) {
                        uint pixel = ptr[y * stride + x];
                        byte r = (byte)(pixel >> 16);
                        byte g = (byte)(pixel >> 8);
                        byte b = (byte)pixel;
                        byte a = (byte)(pixel >> 24);

                        r = (byte)(Math.Round(r / step) * step);
                        g = (byte)(Math.Round(g / step) * step);
                        b = (byte)(Math.Round(b / step) * step);

                        ptr[y * stride + x] = (uint)((a << 24) | (r << 16) | (g << 8) | b);
                    }
                }
            }
        }

        public override EffectShaderParameters GetShaderParameters() {
            return new EffectShaderParameters {
                ShaderName = "Posterize",
                Uniforms = new Dictionary<string, object> {
                    ["levels"] = _levels
                }
            };
        }

        public override EffectShaderType ShaderType => EffectShaderType.PixelShader;
    }

    /// <summary>
    /// しきい値（二値化）
    /// </summary>
    public class ThresholdEffect : EffectBase {
        public override string Name => "Threshold";

        private double _threshold = 0.5;
        private Color _highColor = Colors.White;
        private Color _lowColor = Colors.Black;
        private bool _useLuminance = true;

        public double Threshold {
            get => _threshold;
            set => SetField(ref _threshold, Math.Clamp(value, 0, 1));
        }

        public Color HighColor {
            get => _highColor;
            set => SetField(ref _highColor, value);
        }

        public Color LowColor {
            get => _lowColor;
            set => SetField(ref _lowColor, value);
        }

        public bool UseLuminance {
            get => _useLuminance;
            set => SetField(ref _useLuminance, value);
        }

        public override void Apply(WriteableBitmap bitmap, EffectContext context) {
            using var fb = bitmap.Lock();
            int width = fb.Size.Width;
            int height = fb.Size.Height;
            int stride = fb.RowBytes / 4;

            uint high = (uint)((_highColor.A << 24) | (_highColor.R << 16) | (_highColor.G << 8) | _highColor.B);
            uint low = (uint)((_lowColor.A << 24) | (_lowColor.R << 16) | (_lowColor.G << 8) | _lowColor.B);

            unsafe {
                uint* ptr = (uint*)fb.Address.ToPointer();
                for (int y = 0; y < height; y++) {
                    for (int x = 0; x < width; x++) {
                        uint pixel = ptr[y * stride + x];
                        byte r = (byte)(pixel >> 16);
                        byte g = (byte)(pixel >> 8);
                        byte b = (byte)pixel;
                        byte a = (byte)(pixel >> 24);

                        double v = _useLuminance
                            ? (0.2126 * r + 0.7152 * g + 0.0722 * b) / 255.0
                            : Math.Max(r, Math.Max(g, b)) / 255.0;

                        ptr[y * stride + x] = v >= _threshold ? high : low;
                    }
                }
            }
        }

        public override EffectShaderParameters GetShaderParameters() {
            return new EffectShaderParameters {
                ShaderName = "Threshold",
                Uniforms = new Dictionary<string, object> {
                    ["threshold"] = (float)_threshold,
                    ["highColor"] = new float[] { _highColor.R / 255f, _highColor.G / 255f, _highColor.B / 255f, _highColor.A / 255f },
                    ["lowColor"] = new float[] { _lowColor.R / 255f, _lowColor.G / 255f, _lowColor.B / 255f, _lowColor.A / 255f },
                    ["useLuminance"] = _useLuminance ? 1 : 0
                }
            };
        }

        public override EffectShaderType ShaderType => EffectShaderType.PixelShader;
    }
}