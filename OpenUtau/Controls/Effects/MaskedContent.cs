using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Platform;
using Avalonia.Visuals.Media.Imaging;
using OpenUtau.Controls.Effects.Masks;
using OpenUtau.Controls.Effects.Effects;
using OpenUtau.Controls.Effects.Pipeline;

namespace OpenUtau.Controls.Effects {
    /// <summary>
    /// マスク・エフェクト適用コンテンツコントロール
    /// 任意のVisualにマスクとエフェクトを適用して描画
    /// </summary>
    public class MaskedContent : Control {
        #region Dependency Properties

        public static readonly StyledProperty<IMask?> MaskProperty =
            AvaloniaProperty.Register<MaskedContent, IMask?>(nameof(Mask));

        public static readonly StyledProperty<IEffect?> EffectProperty =
            AvaloniaProperty.Register<MaskedContent, IEffect?>(nameof(Effect));

        public static readonly StyledProperty<Control?> ContentProperty =
            AvaloniaProperty.Register<MaskedContent, Control?>(nameof(Content));

        public static readonly StyledProperty<bool> UseGpuRenderingProperty =
            AvaloniaProperty.Register<MaskedContent, bool>(nameof(UseGpuRendering), true);

        public static readonly StyledProperty<double> RenderScaleProperty =
            AvaloniaProperty.Register<MaskedContent, double>(nameof(RenderScale), 1.0);

        public static readonly StyledProperty<bool> CacheEnabledProperty =
            AvaloniaProperty.Register<MaskedContent, bool>(nameof(CacheEnabled), false);

        public static readonly StyledProperty<TimeSpan> AnimationFrameRateProperty =
            AvaloniaProperty.Register<MaskedContent, TimeSpan>(nameof(AnimationFrameRate), TimeSpan.FromMilliseconds(16));

        #endregion

        #region Properties

        public IMask? Mask {
            get => GetValue(MaskProperty);
            set => SetValue(MaskProperty, value);
        }

        public IEffect? Effect {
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

        public TimeSpan AnimationFrameRate {
            get => GetValue(AnimationFrameRateProperty);
            set => SetValue(AnimationFrameRateProperty, value);
        }

        #endregion

        #region Fields

        private WriteableBitmap? _cachedBitmap;
        private WriteableBitmap? _contentBitmap;
        private Size _lastRenderSize;
        private double _lastRenderScale;
        private IMask? _lastMask;
        private IEffect? _lastEffect;
        private long _lastContentHash;
        private readonly EffectContext _effectContext = new();
        private ulong _animationToken;
        private bool _isRendering;

        #endregion

        #region Constructor

        public MaskedContent() {
            ClipToBounds = true;
            _animationToken = CompositionTarget.Rendering += OnRendering;
        }

        #endregion

        #region Rendering

        private void OnRendering(object? sender, EventArgs e) {
            if (!IsEffectivelyVisible || Content == null) return;

            var args = (RenderingEventArgs)e;
            _effectContext.Time += args.RenderingTime.TotalSeconds;
            _effectContext.Frame++;

            // アニメーション更新
            UpdateAnimations(args.RenderingTime);

            InvalidateVisual();
        }

        private void UpdateAnimations(TimeSpan deltaTime) {
            if (Mask is IAnimatableMask animMask) animMask.Update(deltaTime);
            if (Effect is IAnimatableEffect animEffect) animEffect.Update(deltaTime);
        }

        public override void Render(DrawingContext context) {
            base.Render(context);

            if (Content == null) return;

            var bounds = Bounds;
            if (bounds.Width <= 0 || bounds.Height <= 0) return;

            var renderSize = new Size(bounds.Width * RenderScale, bounds.Height * RenderScale);
            var contentHash = GetContentHash();

            // キャッシュチェック
            bool needsRerender = _cachedBitmap == null
                || _lastRenderSize != renderSize
                || _lastRenderScale != RenderScale
                || _lastMask != Mask
                || _lastEffect != Effect
                || _lastContentHash != contentHash
                || !CacheEnabled;

            if (needsRerender) {
                RenderToBitmap(renderSize, contentHash);
            }

            if (_cachedBitmap != null) {
                context.DrawImage(_cachedBitmap, new Rect(bounds.Size), new Rect(renderSize));
            }
        }

        private void RenderToBitmap(Size renderSize, long contentHash) {
            try {
                _isRendering = true;

                // 1. コンテンツをビットマップにレンダリング
                _contentBitmap = RenderContentToBitmap(renderSize);
                if (_contentBitmap == null) return;

                // 2. マスク適用
                if (Mask != null && !Mask.IsEmpty) {
                    ApplyMask(_contentBitmap, renderSize);
                }

                // 3. エフェクト適用
                if (Effect != null && Effect.IsEnabled) {
                    _effectContext.Size = renderSize;
                    Effect.Apply(_contentBitmap, _effectContext);
                }

                // 4. キャッシュ更新
                _cachedBitmap = _contentBitmap;
                _lastRenderSize = renderSize;
                _lastRenderScale = RenderScale;
                _lastMask = Mask;
                _lastEffect = Effect;
                _lastContentHash = contentHash;
            } finally {
                _isRendering = false;
            }
        }

        private WriteableBitmap? RenderContentToBitmap(Size size) {
            if (Content == null) return null;

            var pixelSize = new PixelSize((int)Math.Ceiling(size.Width), (int)Math.Ceiling(size.Height));
            var bitmap = new WriteableBitmap(pixelSize, new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);

            // ContentをVisualTreeに一時追加してレンダリング
            // 注: 実際には Content をテンプレート化して RenderTargetBitmap で描画
            // ここでは簡易的に Content の DesiredSize で測定配置して描画

            Content.Measure(size);
            Content.Arrange(new Rect(size));

            using (var fb = bitmap.Lock()) {
                // Content の描画は RenderTargetBitmap 経由で行うのが正攻法
                // ここではプレースホルダー
                var rtd = new RenderTargetBitmap(pixelSize);
                rtd.Render(Content);

                // ピクセルコピー
                using var srcFb = rtd.Lock();
                Buffer.MemoryCopy(srcFb.Address.ToPointer(), fb.Address.ToPointer(),
                    fb.RowBytes * pixelSize.Height, srcFb.RowBytes * pixelSize.Height);
            }

            return bitmap;
        }

        private long GetContentHash() {
            if (Content == null) return 0;
            unchecked {
                long hash = 17;
                hash = hash * 31 + Content.GetHashCode();
                hash = hash * 31 + Content.Bounds.GetHashCode();
                return hash;
            }
        }

        private void ApplyMask(WriteableBitmap bitmap, Size size) {
            if (Mask == null) return;

            using var fb = bitmap.Lock();
            int width = fb.Size.Width;
            int height = fb.Size.Height;
            int stride = fb.RowBytes / 4;

            // ジオメトリマスク適用
            var clipGeo = Mask.GetClipGeometry(size);
            var clipBounds = clipGeo.Bounds;

            // OpacityMask ブラシ適用
            var opacityBrush = Mask.GetOpacityBrush(size);
            if (opacityBrush != null) {
                // ブラシからマスクテクスチャ生成して適用
                ApplyOpacityBrush(bitmap, opacityBrush, size);
            } else {
                // ジオメトリでクリッピング（CPU側）
                ApplyGeometryClip(bitmap, clipGeo, size);
            }
        }

        private void ApplyGeometryClip(WriteableBitmap bitmap, Geometry geometry, Size size) {
            // 簡易実装：ジオメトリのバウンディングボックス外を透明化
            // 本格実装ではパス内判定が必要
            using var fb = bitmap.Lock();
            int width = fb.Size.Width;
            int height = fb.Size.Height;
            int stride = fb.RowBytes / 4;
            var bounds = geometry.Bounds;

            unsafe {
                uint* ptr = (uint*)fb.Address.ToPointer();
                for (int y = 0; y < height; y++) {
                    for (int x = 0; x < width; x++) {
                        double ux = x / (double)width;
                        double uy = y / (double)height;
                        // 簡易：バウンディングボックス判定
                        if (ux < bounds.X / size.Width || ux > bounds.Right / size.Width ||
                            uy < bounds.Y / size.Height || uy > bounds.Bottom / size.Height) {
                            ptr[y * stride + x] = 0;
                        }
                    }
                }
            }
        }

        private void ApplyOpacityBrush(WriteableBitmap bitmap, Brush brush, Size size) {
            // ブラシを一時ビットマップに描画してアルファマスクとして適用
            var pixelSize = new PixelSize((int)Math.Ceiling(size.Width), (int)Math.Ceiling(size.Height));
            var maskBmp = new WriteableBitmap(pixelSize, new Vector(96, 96), PixelFormat.A8, AlphaFormat.Unpremul);

            using (var fb = maskBmp.Lock()) {
                // DrawingContext でブラシ描画
                // 簡易実装
            }

            // マスク適用
            using var srcFb = bitmap.Lock();
            using var maskFb = maskBmp.Lock();
            int width = srcFb.Size.Width;
            int height = srcFb.Size.Height;
            int srcStride = srcFb.RowBytes / 4;
            int maskStride = maskFb.RowBytes;

            unsafe {
                uint* src = (uint*)srcFb.Address.ToPointer();
                byte* mask = (byte*)maskFb.Address.ToPointer();
                for (int y = 0; y < height; y++) {
                    for (int x = 0; x < width; x++) {
                        byte alpha = mask[y * maskStride + x];
                        uint pixel = src[y * srcStride + x];
                        src[y * srcStride + x] = (uint)((alpha << 24) | (pixel & 0xFFFFFF));
                    }
                }
            }
        }

        #endregion

        #region Lifecycle

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e) {
            base.OnDetachedFromVisualTree(e);
            CompositionTarget.Rendering -= _animationToken;
            _cachedBitmap?.Dispose();
            _contentBitmap?.Dispose();
            _cachedBitmap = _contentBitmap = null;
        }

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

    /// <summary>
    /// アニメーション対応マスクインターフェース
    /// </summary>
    public interface IAnimatableMask {
        void Update(TimeSpan deltaTime);
    }

    /// <summary>
    /// アニメーション対応エフェクトインターフェース
    /// </summary>
    public interface IAnimatableEffect {
        void Update(TimeSpan deltaTime);
    }

    // 拡張: アニメーション対応マスク基底
    public abstract class AnimatingMaskBase : MaskBase, IAnimatableMask {
        public abstract void Update(TimeSpan deltaTime);
    }

    // 拡張: アニメーション対応エフェクト基底
    public abstract class AnimatingEffectBase : EffectBase, IAnimatableEffect {
        public abstract void Update(TimeSpan deltaTime);
    }
}