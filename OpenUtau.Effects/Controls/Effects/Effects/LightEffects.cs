using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace OpenUtau.Effects.Effects {
    /// <summary>
    /// グローエフェクト（発光・ぼかし合成）
    /// </summary>
    public class GlowEffect : EffectBase {
        public override string Name => "Glow";

        private double _radius = 10;
        private Color _color = Colors.White;
        private double _intensity = 1;
        private double _threshold = 0; // この輝度以上のみグロー
        private BlendMode _blendMode = BlendMode.Screen;

        public double Radius {
            get => _radius;
            set => SetField(ref _radius, Math.Max(0, value));
        }

        public Color Color {
            get => _color;
            set => SetField(ref _color, value);
        }

        public double Intensity {
            get => _intensity;
            set => SetField(ref _intensity, Math.Max(0, value));
        }

        public double Threshold {
            get => _threshold;
            set => SetField(ref _threshold, Math.Clamp(value, 0, 1));
        }

        public new BlendMode BlendMode {
            get => _blendMode;
            set => SetField(ref _blendMode, value);
        }

        public override void Apply(WriteableBitmap bitmap, EffectContext context) {
            // 1. 閾値以上のピクセルを抽出
            // 2. ブラー適用
            // 3. カラー乗算
            // 4. 元画像と合成

            using var fb = bitmap.Lock();
            int width = fb.Size.Width;
            int height = fb.Size.Height;
            int stride = fb.RowBytes / 4;

            var glowMap = new uint[width * height];
            unsafe {
                uint* src = (uint*)fb.Address.ToPointer();
                fixed (uint* dst = glowMap) {
                    // 閾値処理 + カラー乗算
                    for (int y = 0; y < height; y++) {
                        for (int x = 0; x < width; x++) {
                            uint p = src[y * stride + x];
                            byte r = (byte)(p >> 16);
                            byte g = (byte)(p >> 8);
                            byte b = (byte)p;
                            byte a = (byte)(p >> 24);

                            double lum = 0.2126 * r + 0.7152 * g + 0.0722 * b;
                            if (lum / 255.0 < _threshold) {
                                dst[y * width + x] = 0;
                            } else {
                                double factor = (lum / 255.0 - _threshold) / (1 - _threshold);
                                factor = Math.Pow(factor, 2) * _intensity;
                                dst[y * width + x] = (uint)(
                                    ((byte)(a * factor) << 24) |
                                    ((byte)Math.Clamp(r * factor * _color.R / 255.0, 0, 255) << 16) |
                                    ((byte)Math.Clamp(g * factor * _color.G / 255.0, 0, 255) << 8) |
                                    (byte)Math.Clamp(b * factor * _color.B / 255.0, 0, 255)
                                );
                            }
                        }
                    }
                }

                // ブラー適用（簡易ガウシアン）
                ApplyBlur(glowMap, width, height, _radius);

                // 合成
                uint* srcPtr = (uint*)fb.Address.ToPointer();
                for (int i = 0; i < width * height; i++) {
                    uint basePix = srcPtr[i];
                    uint glowPix = glowMap[i];

                    if (glowPix == 0) continue;

                    byte br = (byte)(basePix >> 16);
                    byte bg = (byte)(basePix >> 8);
                    byte bb = (byte)basePix;
                    byte ba = (byte)(basePix >> 24);

                    byte gr = (byte)(glowPix >> 16);
                    byte gg = (byte)(glowPix >> 8);
                    byte gb = (byte)glowPix;
                    byte ga = (byte)(glowPix >> 24);

                    // Screen blend
                    double invA = 1.0 - ga / 255.0;
                    byte rr = (byte)Math.Clamp(br * invA + gr, 0, 255);
                    byte rg = (byte)Math.Clamp(bg * invA + gg, 0, 255);
                    byte rb = (byte)Math.Clamp(bb * invA + gb, 0, 255);
                    byte ra = (byte)Math.Clamp(ba + ga, 0, 255);

                    srcPtr[i] = (uint)((ra << 24) | (rr << 16) | (rg << 8) | rb);
                }
            }
        }

        private void ApplyBlur(uint[] map, int width, int height, double radius) {
            if (radius <= 0) return;
            int k = (int)Math.Ceiling(radius);
            k = Math.Min(k, 15);

            var temp = new uint[width * height];
            double sigma = radius / 2.0;
            var kernel = new float[k * 2 + 1];
            double sum = 0;

            for (int i = -k; i <= k; i++) {
                double x = i / sigma;
                kernel[i + k] = (float)Math.Exp(-x * x / 2);
                sum += kernel[i + k];
            }
            for (int i = 0; i < kernel.Length; i++) kernel[i] /= (float)sum;

            // 水平
            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    float r = 0, g = 0, b = 0, a = 0;
                    for (int i = -k; i <= k; i++) {
                        int xi = Math.Clamp(x + i, 0, width - 1);
                        uint p = map[y * width + xi];
                        float w = kernel[i + k];
                        r += ((p >> 16) & 0xFF) * w;
                        g += ((p >> 8) & 0xFF) * w;
                        b += (p & 0xFF) * w;
                        a += ((p >> 24) & 0xFF) * w;
                    }
                    temp[y * width + x] = (uint)(
                        ((byte)Math.Clamp(a, 0, 255) << 24) |
                        ((byte)Math.Clamp(r, 0, 255) << 16) |
                        ((byte)Math.Clamp(g, 0, 255) << 8) |
                        (byte)Math.Clamp(b, 0, 255)
                    );
                }
            }

            // 垂直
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
                    map[y * width + x] = (uint)(
                        ((byte)Math.Clamp(a, 0, 255) << 24) |
                        ((byte)Math.Clamp(r, 0, 255) << 16) |
                        ((byte)Math.Clamp(g, 0, 255) << 8) |
                        (byte)Math.Clamp(b, 0, 255)
                    );
                }
            }
        }

        public override EffectShaderParameters GetShaderParameters() {
            return new EffectShaderParameters {
                ShaderName = "Glow",
                Uniforms = new Dictionary<string, object> {
                    ["radius"] = (float)_radius,
                    ["color"] = new float[] { _color.R / 255f, _color.G / 255f, _color.B / 255f, _color.A / 255f },
                    ["intensity"] = (float)_intensity,
                    ["threshold"] = (float)_threshold
                }
            };
        }

        public override EffectShaderType ShaderType => EffectShaderType.PixelShader;
    }

    /// <summary>
    /// ドロップシャドウ
    /// </summary>
    public class DropShadowEffect : EffectBase {
        public override string Name => "DropShadow";

        private double _offsetX = 4;
        private double _offsetY = 4;
        private double _radius = 5;
        private Color _color = Colors.Black;
        private double _opacity = 0.5;
        private bool _shadowOnly = false;

        public double OffsetX { get => _offsetX; set => SetField(ref _offsetX, value); }
        public double OffsetY { get => _offsetY; set => SetField(ref _offsetY, value); }
        public double Radius { get => _radius; set => SetField(ref _radius, Math.Max(0, value)); }
        public Color Color { get => _color; set => SetField(ref _color, value); }
        public double Opacity { get => _opacity; set => SetField(ref _opacity, Math.Clamp(value, 0, 1)); }
        public bool ShadowOnly { get => _shadowOnly; set => SetField(ref _shadowOnly, value); }

        public override void Apply(WriteableBitmap bitmap, EffectContext context) {
            using var fb = bitmap.Lock();
            int width = fb.Size.Width;
            int height = fb.Size.Height;
            int stride = fb.RowBytes / 4;

            var shadowMap = new uint[width * height];
            unsafe {
                uint* src = (uint*)fb.Address.ToPointer();
                fixed (uint* dst = shadowMap) {
                    // アルファマスクからシャドウ生成
                    for (int y = 0; y < height; y++) {
                        for (int x = 0; x < width; x++) {
                            uint p = src[y * stride + x];
                            byte a = (byte)(p >> 24);
                            if (a > 0) {
                                int sx = Math.Clamp(x + (int)_offsetX, 0, width - 1);
                                int sy = Math.Clamp(y + (int)_offsetY, 0, height - 1);
                                byte sa = (byte)(a * _opacity);
                                dst[sy * width + sx] = (uint)((sa << 24) |
                                    (_color.R << 16) | (_color.G << 8) | _color.B);
                            }
                        }
                    }
                }

                // ブラー
                ApplyBlur(shadowMap, width, height, _radius);

                // 合成
                uint* srcPtr = (uint*)fb.Address.ToPointer();
                for (int y = 0; y < height; y++) {
                    for (int x = 0; x < width; x++) {
                        uint basePix = _shadowOnly ? 0 : srcPtr[y * stride + x];
                        uint shadowPix = shadowMap[y * width + x];

                        if (shadowPix == 0) {
                            if (!_shadowOnly) continue;
                            srcPtr[y * stride + x] = 0;
                            continue;
                        }

                        byte br = (byte)(basePix >> 16);
                        byte bg = (byte)(basePix >> 8);
                        byte bb = (byte)basePix;
                        byte ba = (byte)(basePix >> 24);

                        byte sr = (byte)(shadowPix >> 16);
                        byte sg = (byte)(shadowPix >> 8);
                        byte sb = (byte)shadowPix;
                        byte sa = (byte)(shadowPix >> 24);

                        // Normal blend (shadow under)
                        double invA = 1.0 - sa / 255.0;
                        byte rr = (byte)Math.Clamp(sr + br * invA, 0, 255);
                        byte rg = (byte)Math.Clamp(sg + bg * invA, 0, 255);
                        byte rb = (byte)Math.Clamp(sb + bb * invA, 0, 255);
                        byte ra = (byte)Math.Clamp(sa + ba * invA, 0, 255);

                        srcPtr[y * stride + x] = (uint)((ra << 24) | (rr << 16) | (rg << 8) | rb);
                    }
                }
            }
        }

        private void ApplyBlur(uint[] map, int width, int height, double radius) {
            if (radius <= 0) return;
            int k = (int)Math.Ceiling(radius);
            k = Math.Min(k, 15);

            var temp = new uint[width * height];
            var kernel = new float[k * 2 + 1];
            double sum = 0;

            for (int i = -k; i <= k; i++) {
                kernel[i + k] = 1.0f / (k * 2 + 1); // Box blur for speed
                sum += kernel[i + k];
            }

            // 水平
            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    float r = 0, g = 0, b = 0, a = 0;
                    for (int i = -k; i <= k; i++) {
                        int xi = Math.Clamp(x + i, 0, width - 1);
                        uint p = map[y * width + xi];
                        float w = kernel[i + k];
                        r += ((p >> 16) & 0xFF) * w;
                        g += ((p >> 8) & 0xFF) * w;
                        b += (p & 0xFF) * w;
                        a += ((p >> 24) & 0xFF) * w;
                    }
                    temp[y * width + x] = (uint)(
                        ((byte)Math.Clamp(a, 0, 255) << 24) |
                        ((byte)Math.Clamp(r, 0, 255) << 16) |
                        ((byte)Math.Clamp(g, 0, 255) << 8) |
                        (byte)Math.Clamp(b, 0, 255)
                    );
                }
            }

            // 垂直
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
                    map[y * width + x] = (uint)(
                        ((byte)Math.Clamp(a, 0, 255) << 24) |
                        ((byte)Math.Clamp(r, 0, 255) << 16) |
                        ((byte)Math.Clamp(g, 0, 255) << 8) |
                        (byte)Math.Clamp(b, 0, 255)
                    );
                }
            }
        }

        public override EffectShaderParameters GetShaderParameters() {
            return new EffectShaderParameters {
                ShaderName = "DropShadow",
                Uniforms = new Dictionary<string, object> {
                    ["offset"] = new float[] { (float)_offsetX, (float)_offsetY },
                    ["radius"] = (float)_radius,
                    ["color"] = new float[] { _color.R / 255f, _color.G / 255f, _color.B / 255f, _color.A / 255f },
                    ["opacity"] = (float)_opacity,
                    ["shadowOnly"] = _shadowOnly ? 1 : 0
                }
            };
        }

        public override EffectShaderType ShaderType => EffectShaderType.PixelShader;
    }

    /// <summary>
    /// アウターグロー（外側発光）
    /// </summary>
    public class OuterGlowEffect : EffectBase {
        public override string Name => "OuterGlow";

        private double _radius = 8;
        private Color _color = Colors.White;
        private double _intensity = 0.8;
        private double _spread = 0;
        private double _choke = 0;

        public double Radius { get => _radius; set => SetField(ref _radius, Math.Max(0, value)); }
        public Color Color { get => _color; set => SetField(ref _color, value); }
        public double Intensity { get => _intensity; set => SetField(ref _intensity, Math.Max(0, value)); }
        public double Spread { get => _spread; set => SetField(ref _spread, Math.Clamp(value, 0, 1)); }
        public double Choke { get => _choke; set => SetField(ref _choke, Math.Clamp(value, 0, 1)); }

        public override void Apply(WriteableBitmap bitmap, EffectContext context) {
            // DropShadowと同様だが、色付き・拡散あり
            var shadow = new DropShadowEffect {
                OffsetX = 0,
                OffsetY = 0,
                Radius = _radius,
                Color = _color,
                Opacity = _intensity,
                ShadowOnly = true
            };
            shadow.Apply(bitmap, context);
        }

        public override EffectShaderParameters GetShaderParameters() {
            return new EffectShaderParameters {
                ShaderName = "OuterGlow",
                Uniforms = new Dictionary<string, object> {
                    ["radius"] = (float)_radius,
                    ["color"] = new float[] { _color.R / 255f, _color.G / 255f, _color.B / 255f, _color.A / 255f },
                    ["intensity"] = (float)_intensity,
                    ["spread"] = (float)_spread,
                    ["choke"] = (float)_choke
                }
            };
        }

        public override EffectShaderType ShaderType => EffectShaderType.PixelShader;
    }

    /// <summary>
    /// インナーグロー（内側発光）
    /// </summary>
    public class InnerGlowEffect : EffectBase {
        public override string Name => "InnerGlow";

        private double _radius = 8;
        private Color _color = Colors.White;
        private double _intensity = 0.5;
        private double _choke = 0;

        public double Radius { get => _radius; set => SetField(ref _radius, Math.Max(0, value)); }
        public Color Color { get => _color; set => SetField(ref _color, value); }
        public double Intensity { get => _intensity; set => SetField(ref _intensity, Math.Max(0, value)); }
        public double Choke { get => _choke; set => SetField(ref _choke, Math.Clamp(value, 0, 1)); }

        public override void Apply(WriteableBitmap bitmap, EffectContext context) {
            // 内側マスクを作ってグロー適用
            using var fb = bitmap.Lock();
            int width = fb.Size.Width;
            int height = fb.Size.Height;
            int stride = fb.RowBytes / 4;

            var glowMap = new uint[width * height];
            unsafe {
                uint* src = (uint*)fb.Address.ToPointer();
                fixed (uint* dst = glowMap) {
                    // 内側エッジ検出
                    for (int y = 1; y < height - 1; y++) {
                        for (int x = 1; x < width - 1; x++) {
                            uint p = src[y * stride + x];
                            byte a = (byte)(p >> 24);
                            if (a == 0) continue;

                            // 近傍に透明ピクセルがあるかチェック（エッジ判定）
                            bool isEdge = false;
                            for (int dy = -1; dy <= 1 && !isEdge; dy++) {
                                for (int dx = -1; dx <= 1; dx++) {
                                    if (dx == 0 && dy == 0) continue;
                                    uint np = src[(y + dy) * stride + (x + dx)];
                                    if (((np >> 24) & 0xFF) == 0) { isEdge = true; break; }
                                }
                            }
                            if (isEdge) {
                                dst[y * width + x] = (uint)((a << 24) |
                                    (_color.R << 16) | (_color.G << 8) | _color.B);
                            }
                        }
                    }
                }

                // ブラーで内側に拡散
                ApplyBlur(glowMap, width, height, _radius);

                // 合成
                uint* srcPtr = (uint*)fb.Address.ToPointer();
                for (int i = 0; i < width * height; i++) {
                    uint basePix = srcPtr[i];
                    uint glowPix = glowMap[i];
                    if (glowPix == 0) continue;

                    byte br = (byte)(basePix >> 16);
                    byte bg = (byte)(basePix >> 8);
                    byte bb = (byte)basePix;
                    byte ba = (byte)(basePix >> 24);

                    byte gr = (byte)(glowPix >> 16);
                    byte gg = (byte)(glowPix >> 8);
                    byte gb = (byte)glowPix;
                    byte ga = (byte)(glowPix >> 24);

                    // Screen blend (inner)
                    double invA = 1.0 - ga / 255.0;
                    byte rr = (byte)Math.Clamp(br + gr * invA, 0, 255);
                    byte rg = (byte)Math.Clamp(bg + gg * invA, 0, 255);
                    byte rb = (byte)Math.Clamp(bb + gb * invA, 0, 255);

                    srcPtr[i] = (uint)((ba << 24) | (rr << 16) | (rg << 8) | rb);
                }
            }
        }

        private void ApplyBlur(uint[] map, int width, int height, double radius) {
            if (radius <= 0) return;
            int k = (int)Math.Ceiling(radius);
            k = Math.Min(k, 15);

            var temp = new uint[width * height];
            var kernel = new float[k * 2 + 1];
            for (int i = -k; i <= k; i++) kernel[i + k] = 1.0f / (k * 2 + 1);

            // 水平
            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    float r = 0, g = 0, b = 0, a = 0;
                    for (int i = -k; i <= k; i++) {
                        int xi = Math.Clamp(x + i, 0, width - 1);
                        uint p = map[y * width + xi];
                        float w = kernel[i + k];
                        r += ((p >> 16) & 0xFF) * w;
                        g += ((p >> 8) & 0xFF) * w;
                        b += (p & 0xFF) * w;
                        a += ((p >> 24) & 0xFF) * w;
                    }
                    temp[y * width + x] = (uint)(
                        ((byte)Math.Clamp(a, 0, 255) << 24) |
                        ((byte)Math.Clamp(r, 0, 255) << 16) |
                        ((byte)Math.Clamp(g, 0, 255) << 8) |
                        (byte)Math.Clamp(b, 0, 255)
                    );
                }
            }

            // 垂直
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
                    map[y * width + x] = (uint)(
                        ((byte)Math.Clamp(a, 0, 255) << 24) |
                        ((byte)Math.Clamp(r, 0, 255) << 16) |
                        ((byte)Math.Clamp(g, 0, 255) << 8) |
                        (byte)Math.Clamp(b, 0, 255)
                    );
                }
            }
        }

        public override EffectShaderParameters GetShaderParameters() {
            return new EffectShaderParameters {
                ShaderName = "InnerGlow",
                Uniforms = new Dictionary<string, object> {
                    ["radius"] = (float)_radius,
                    ["color"] = new float[] { _color.R / 255f, _color.G / 255f, _color.B / 255f, _color.A / 255f },
                    ["intensity"] = (float)_intensity,
                    ["choke"] = (float)_choke
                }
            };
        }

        public override EffectShaderType ShaderType => EffectShaderType.PixelShader;
    }

    /// <summary>
    /// ベベル・エンボス（立体感）
    /// </summary>
    public class BevelEmbossEffect : EffectBase {
        public override string Name => "BevelEmboss";

        private BevelStyle _style = BevelStyle.OuterBevel;
        private BevelTechnique _technique = BevelTechnique.Smooth;
        private double _depth = 100;    // %
        private double _direction = 120; // 度
        private double _size = 5;
        private double _soften = 0;
        private Color _highlightColor = Colors.White;
        private Color _shadowColor = Colors.Black;
        private double _highlightOpacity = 0.75;
        private double _shadowOpacity = 0.75;

        public BevelStyle Style { get => _style; set => SetField(ref _style, value); }
        public BevelTechnique Technique { get => _technique; set => SetField(ref _technique, value); }
        public double Depth { get => _depth; set => SetField(ref _depth, Math.Clamp(value, 0, 500)); }
        public double Direction { get => _direction; set => SetField(ref _direction, value); }
        public double Size { get => _size; set => SetField(ref _size, Math.Max(0, value)); }
        public double Soften { get => _soften; set => SetField(ref _soften, Math.Max(0, value)); }
        public Color HighlightColor { get => _highlightColor; set => SetField(ref _highlightColor, value); }
        public Color ShadowColor { get => _shadowColor; set => SetField(ref _shadowColor, value); }
        public double HighlightOpacity { get => _highlightOpacity; set => SetField(ref _highlightOpacity, Math.Clamp(value, 0, 1)); }
        public double ShadowOpacity { get => _shadowOpacity; set => SetField(ref _shadowOpacity, Math.Clamp(value, 0, 1)); }

        public override void Apply(WriteableBitmap bitmap, EffectContext context) {
            // ハイライトシャドウ + シャドウシャドウを生成して合成
            double rad = _direction * Math.PI / 180;
            double hx = Math.Cos(rad);
            double hy = Math.Sin(rad);

            var highlight = new DropShadowEffect {
                OffsetX = (int)(-hx * _size),
                OffsetY = (int)(-hy * _size),
                Radius = _soften,
                Color = _highlightColor,
                Opacity = _highlightOpacity * _depth / 100,
                ShadowOnly = true
            };

            var shadow = new DropShadowEffect {
                OffsetX = (int)(hx * _size),
                OffsetY = (int)(hy * _size),
                Radius = _soften,
                Color = _shadowColor,
                Opacity = _shadowOpacity * _depth / 100,
                ShadowOnly = true
            };

            // 元画像をコピーしてシャドウ適用
            using var fb = bitmap.Lock();
            // 簡易実装：各エフェクトを順次適用
            highlight.Apply(bitmap, context);
            shadow.Apply(bitmap, context);
        }

        public override EffectShaderParameters GetShaderParameters() {
            double rad = _direction * Math.PI / 180;
            return new EffectShaderParameters {
                ShaderName = "BevelEmboss",
                Uniforms = new Dictionary<string, object> {
                    ["style"] = (int)_style,
                    ["technique"] = (int)_technique,
                    ["depth"] = (float)(_depth / 100),
                    ["direction"] = new float[] { (float)Math.Cos(rad), (float)Math.Sin(rad) },
                    ["size"] = (float)_size,
                    ["soften"] = (float)_soften,
                    ["highlightColor"] = new float[] { _highlightColor.R / 255f, _highlightColor.G / 255f, _highlightColor.B / 255f, _highlightColor.A / 255f },
                    ["shadowColor"] = new float[] { _shadowColor.R / 255f, _shadowColor.G / 255f, _shadowColor.B / 255f, _shadowColor.A / 255f },
                    ["highlightOpacity"] = (float)_highlightOpacity,
                    ["shadowOpacity"] = (float)_shadowOpacity
                }
            };
        }

        public override EffectShaderType ShaderType => EffectShaderType.PixelShader;
    }

    public enum BevelStyle { OuterBevel, InnerBevel, Emboss, PillowEmboss, StrokeEmboss }
    public enum BevelTechnique { Smooth, ChiselHard, ChiselSoft }
}