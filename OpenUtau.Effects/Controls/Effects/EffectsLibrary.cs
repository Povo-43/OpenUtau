using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using OpenUtau.Effects.Masks;
using OEffects = OpenUtau.Effects.Effects;
using OpenUtau.Effects.Pipeline;

namespace OpenUtau.Effects {
    /// <summary>
    /// エフェクト・マスクのプリセットライブラリとヘルパー
    /// </summary>
    public static class EffectsLibrary {
        #region Mask Presets

        public static ShapeMask Vignette(double radius = 0.5) {
            return new ShapeMask {
                Shape = ShapeType.Ellipse,
                UniformRadius = true,
                Bounds = RelativeRect.Fill
            };
        }

        public static ShapeMask RoundedRect(double radius = 10) {
            return new ShapeMask {
                Shape = ShapeType.RoundedRectangle,
                CornerRadius = new CornerRadius(radius),
                Bounds = RelativeRect.Fill
            };
        }

        public static ShapeMask Circle() {
            return new ShapeMask {
                Shape = ShapeType.Circle,
                UniformRadius = true,
                Bounds = RelativeRect.Fill
            };
        }

        public static GradientMask LinearFade(double startAlpha = 1, double endAlpha = 0, double angle = 90) {
            var mask = new GradientMask {
                Type = GradientType.Linear,
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = angle switch {
                    0 => new RelativePoint(1, 0, RelativeUnit.Relative),
                    90 => new RelativePoint(0, 1, RelativeUnit.Relative),
                    180 => new RelativePoint(0, 1, RelativeUnit.Relative),
                    270 => new RelativePoint(1, 0, RelativeUnit.Relative),
                    _ => new RelativePoint(0, 1, RelativeUnit.Relative)
                }
            };
            mask.Stops.Add(new GradientStop(Color.FromArgb((byte)(startAlpha * 255), 255, 255, 255), 0));
            mask.Stops.Add(new GradientStop(Color.FromArgb((byte)(endAlpha * 255), 255, 255, 255), 1));
            return mask;
        }

        public static GradientMask RadialVignette(double inner = 0.4, double outer = 1) {
            var mask = new GradientMask { Type = GradientType.Radial, Center = new RelativePoint(0.5, 0.5, RelativeUnit.Relative) };
            mask.Stops.Add(new GradientStop(Colors.White, 0));
            mask.Stops.Add(new GradientStop(Colors.White, inner));
            mask.Stops.Add(new GradientStop(Colors.Transparent, outer));
            return mask;
        }

        public static TextMask Text(string text, double fontSize = 48, FontFamily? font = null) {
            return new TextMask {
                Text = text,
                FontSize = fontSize,
                FontFamily = font ?? FontFamily.Default,
                Alignment = TextAlignment.Center,
                Bounds = RelativeRect.Fill
            };
        }

        public static CompositeMask Intersect(params IMask[] masks) {
            return new CompositeMask {
                Mode = MaskCombineMode.Intersect,
                Masks = new System.Collections.ObjectModel.ObservableCollection<IMask>(masks)
            };
        }

        public static CompositeMask Union(params IMask[] masks) {
            return new CompositeMask {
                Mode = MaskCombineMode.Union,
                Masks = new System.Collections.ObjectModel.ObservableCollection<IMask>(masks)
            };
        }

        public static FeatheredMask Feather(IMask source, double radius = 5) {
            return new FeatheredMask { Source = source, Radius = radius };
        }

        public static InvertMask Invert(IMask source) {
            return new InvertMask { Source = source };
        }

        #endregion

        #region Effect Presets

        public static ColorMatrixEffect HueRotate(double degrees) => ColorMatrixEffect.CreateHueRotation(degrees);
        public static ColorMatrixEffect Saturation(double amount) => ColorMatrixEffect.CreateSaturation(amount);
        public static ColorMatrixEffect BrightnessContrast(double brightness, double contrast) => ColorMatrixEffect.CreateBrightnessContrast(brightness, contrast);

        public static HueSaturationLightnessEffect HSL(double hue = 0, double saturation = 1, double lightness = 0, bool colorize = false) {
            return new HueSaturationLightnessEffect { Hue = hue, Saturation = saturation, Lightness = lightness, Colorize = colorize };
        }

        public static GradientMapEffect GradientMap(params (double offset, Color color)[] stops) {
            var e = new GradientMapEffect();
            foreach (var (offset, color) in stops) e.Stops.Add(new GradientStop(color, offset));
            return e;
        }

        public static GradientMapEffect Rainbow() => GradientMapEffect.CreateRainbow();
        public static GradientMapEffect Sepia() => GradientMapEffect.CreateSepia();
        public static GradientMapEffect Thermal() {
            var e = new GradientMapEffect();
            e.Stops.Add(new GradientStop(Colors.Black, 0));
            e.Stops.Add(new GradientStop(Colors.DarkBlue, 0.2));
            e.Stops.Add(new GradientStop(Colors.Blue, 0.4));
            e.Stops.Add(new GradientStop(Colors.Red, 0.6));
            e.Stops.Add(new GradientStop(Colors.Yellow, 0.8));
            e.Stops.Add(new GradientStop(Colors.White, 1));
            return e;
        }

        public static PosterizeEffect Posterize(int levels = 4) => new PosterizeEffect { Levels = levels };
        public static ThresholdEffect Threshold(double threshold = 0.5, Color? high = null, Color? low = null) {
            return new ThresholdEffect {
                Threshold = threshold,
                HighColor = high ?? Colors.White,
                LowColor = low ?? Colors.Black
            };
        }

        public static GaussianBlurEffect Blur(double radius = 5, int iterations = 1) => new GaussianBlurEffect { Radius = radius, Iterations = iterations };
        public static MotionBlurEffect MotionBlur(double angle = 0, double distance = 20) => new MotionBlurEffect { Angle = angle, Distance = distance };
        public static MeshWarpEffect MeshWarp(double amplitude = 20, double frequency = 1, WarpMode mode = WarpMode.Sine) {
            return new MeshWarpEffect { Amplitude = amplitude, Frequency = frequency, Mode = mode };
        }
        public static RippleEffect Ripple(double amplitude = 10, double frequency = 10, Point? center = null) {
            return new RippleEffect { Amplitude = amplitude, Frequency = frequency, Center = center ?? new Point(0.5, 0.5) };
        }
        public static PerspectiveTransformEffect Perspective(Point tl, Point tr, Point br, Point bl) {
            return new PerspectiveTransformEffect { TopLeft = tl, TopRight = tr, BottomRight = br, BottomLeft = bl };
        }

        public static GlowEffect Glow(double radius = 10, Color? color = null, double intensity = 1, double threshold = 0) {
            return new GlowEffect { Radius = radius, Color = color ?? Colors.White, Intensity = intensity, Threshold = threshold };
        }
        public static OEffects.DropShadowEffect DropShadow(double offsetX = 4, double offsetY = 4, double radius = 5, Color? color = null, double opacity = 0.5) {
            return new OEffects.DropShadowEffect { OffsetX = offsetX, OffsetY = offsetY, Radius = radius, Color = color ?? Colors.Black, Opacity = opacity };
        }
        public static OuterGlowEffect OuterGlow(double radius = 8, Color? color = null, double intensity = 0.8) {
            return new OuterGlowEffect { Radius = radius, Color = color ?? Colors.White, Intensity = intensity };
        }
        public static InnerGlowEffect InnerGlow(double radius = 8, Color? color = null, double intensity = 0.5) {
            return new InnerGlowEffect { Radius = radius, Color = color ?? Colors.White, Intensity = intensity };
        }
        public static BevelEmbossEffect Bevel(double depth = 100, double direction = 120, double size = 5) {
            return new BevelEmbossEffect { Depth = depth, Direction = direction, Size = size };
        }

        #endregion

        #region Pipeline Builders

        public static EffectPipeline Pipeline(params OEffects.IEffect[] effects) {
            var p = new EffectPipeline();
            foreach (var e in effects) p.Add(e);
            return p;
        }

        public static EffectPipeline ColorGrade(double hue = 0, double saturation = 1, double contrast = 1, double brightness = 0) {
            return Pipeline(
                HSL(hue, saturation, 0),
                BrightnessContrast(brightness, contrast)
            );
        }

        public static EffectPipeline Dreamy(double blurRadius = 8, double glowIntensity = 0.5) {
            return Pipeline(
                Blur(blurRadius),
                Glow(blurRadius * 1.5, Colors.White, glowIntensity, 0.3)
            );
        }

        public static EffectPipeline Neon(Color color, double glowRadius = 15) {
            return Pipeline(
                HSL(0, 2, 0.2, true),
                Glow(glowRadius, color, 1.5, 0),
                OuterGlow(glowRadius * 1.2, color, 0.8)
            );
        }

        public static EffectPipeline Vintage() {
            return Pipeline(
                Sepia(),
                Blur(2),
                Vignette(0.95),
                Posterize(16)
            );
        }

        public static EffectPipeline Glitch(double intensity = 10) {
            return Pipeline(
                MeshWarp(intensity, 3, WarpMode.Sine),
                ColorMatrixEffect.CreateHueRotation(15),
                Threshold(0.5, Colors.Cyan, Colors.Red)
            );
        }

        #endregion

        #region Animation Helpers

        public static void AnimateMask(IMask mask, string propertyName, object from, object to, double durationMs, Func<double, double>? easing = null) {
            // 実装はプロパティシステム依存
        }

        public static void AnimateEffect(OEffects.IEffect effect, string propertyName, object from, object to, double durationMs, Func<double, double>? easing = null) {
            // 実装はプロパティシステム依存
        }

        #endregion
    }
}