using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using OpenUtau.Effects.Masks;
using OEffects = OpenUtau.Effects.Effects;
using OpenUtau.Effects.Pipeline;

namespace OpenUtau.Effects {
    /// <summary>
    /// マスク・エフェクト適用コンテンツコントロール
    /// 任意のVisualにマスクとエフェクトを適用して描画
    /// </summary>
    public class MaskedContent : Control {
        #region Dependency Properties

        public static readonly StyledProperty<IMask?> MaskProperty =
            AvaloniaProperty.Register<MaskedContent, IMask?>(nameof(Mask));

        public static readonly StyledProperty<OEffects.IEffect?> EffectProperty =
            AvaloniaProperty.Register<MaskedContent, OEffects.IEffect?>(nameof(Effect));

        public static readonly StyledProperty<Control?> ContentProperty =
            AvaloniaProperty.Register<MaskedContent, Control?>(nameof(Content));

        public static readonly StyledProperty<bool> UseGpuRenderingProperty =
            AvaloniaProperty.Register<MaskedContent, bool>(nameof(UseGpuRendering), true);

        public static readonly StyledProperty<double> RenderScaleProperty =
            AvaloniaProperty.Register<MaskedContent, double>(nameof(RenderScale), 1.0);

        public static readonly StyledProperty<bool> CacheEnabledProperty =
            AvaloniaProperty.Register<MaskedContent, bool>(nameof(CacheEnabled), false);

        #endregion

        #region Properties

        public IMask? Mask {
            get => GetValue(MaskProperty);
            set => SetValue(MaskProperty, value);
        }

        public OEffects.IEffect? Effect {
            get => GetValue(EffectProperty);
            set => SetValue(EffectProperty, value);
        }

        public Control? Content {
            get => GetValue(ContentProperty);
            set => SetValue(ContentProperty, value);
        }

        public bool UseGpuRendering {
            get => GetValue(UseGpuRenderingProperty);
            set => SetValue(UseGpuRenderingProperty, value);
        }

        public double RenderScale {
            get => GetValue(RenderScaleProperty);
            set => SetValue(RenderScaleProperty, Math.Clamp(value, 0.1, 4.0));
        }

        public bool CacheEnabled {
            get => GetValue(CacheEnabledProperty);
            set => SetValue(CacheEnabledProperty, value);
        }

        #endregion

        #region Rendering

        public override void Render(DrawingContext context) {
            base.Render(context);

            if (Content == null) return;

            var bounds = Bounds;
            if (bounds.Width <= 0 || bounds.Height <= 0) return;

            // For now, render content directly without mask/effect processing
            // Full implementation requires platform-specific rendering
            Content.Render(context);
        }

        #endregion

        #region Lifecycle

        protected override Size MeasureOverride(Size availableSize) {
            if (Content != null) {
                Content.Measure(availableSize);
                return Content.DesiredSize;
            }
            return base.MeasureOverride(availableSize);
        }

        protected override Size ArrangeOverride(Size finalSize) {
            if (Content != null) {
                Content.Arrange(new Rect(finalSize));
            }
            return base.ArrangeOverride(finalSize);
        }

        #endregion
    }
}