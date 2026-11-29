using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using OEffects = OpenUtau.Effects.Effects;

namespace OpenUtau.Effects.Pipeline {
    /// <summary>
    /// エフェクトパイプライン（複数エフェクトの連結実行）
    /// </summary>
    public class EffectPipeline : OEffects.IEffect, INotifyPropertyChanged {
        private readonly ObservableCollection<OEffects.IEffect> _effects = new();
        private bool _isEnabled = true;
        private double _mix = 1;
        private BlendMode _blendMode = BlendMode.Normal;

        public string Name => "EffectPipeline";
        public ObservableCollection<OEffects.IEffect> Effects => _effects;

        public bool IsEnabled {
            get => _isEnabled;
            set {
                if (_isEnabled != value) { _isEnabled = value; RaisePropertyChanged(); RaiseChanged(); }
            }
        }

        public double Mix {
            get => _mix;
            set {
                double v = Math.Clamp(value, 0, 1);
                if (_mix != v) { _mix = v; RaisePropertyChanged(); RaiseChanged(); }
            }
        }

        public BlendMode BlendMode {
            get => _blendMode;
            set {
                if (_blendMode != value) { _blendMode = value; RaisePropertyChanged(); RaiseChanged(); }
            }
        }

        public EffectPipeline() {
            _effects.CollectionChanged += OnCollectionChanged;
        }

        private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) {
            if (e.OldItems != null) {
                foreach (OEffects.IEffect eff in e.OldItems) eff.Changed -= OnChildChanged;
            }
            if (e.NewItems != null) {
                foreach (OEffects.IEffect eff in e.NewItems) eff.Changed += OnChildChanged;
            }
            RaiseChanged();
        }

        private void OnChildChanged(object? sender, EventArgs e) => RaiseChanged();

        public void Add(OEffects.IEffect effect) => _effects.Add(effect);
        public void Remove(OEffects.IEffect effect) => _effects.Remove(effect);
        public void Clear() => _effects.Clear();

        public void Apply(WriteableBitmap bitmap, EffectContext context) {
            if (!_isEnabled || _effects.Count == 0) return;

            // Mix < 1 の場合は元画像を保持して後でブレンド
            WriteableBitmap? original = null;
            if (_mix < 1) {
                original = new WriteableBitmap(bitmap.PixelSize, bitmap.Dpi, bitmap.Format, bitmap.AlphaFormat);
                using var srcFb = bitmap.Lock();
                using var dstFb = original.Lock();
                Buffer.MemoryCopy(srcFb.Address.ToPointer(), dstFb.Address.ToPointer(), dstFb.RowBytes * bitmap.PixelSize.Height, srcFb.RowBytes * bitmap.PixelSize.Height);
            }

            foreach (var effect in _effects) {
                if (effect.IsEnabled) {
                    effect.Apply(bitmap, context);
                }
            }

            if (_mix < 1 && original != null) {
                BlendWithOriginal(bitmap, original, _mix, _blendMode);
            }
        }

        private void BlendWithOriginal(WriteableBitmap current, WriteableBitmap original, double mix, BlendMode mode) {
            using var curFb = current.Lock();
            using var origFb = original.Lock();
            int width = current.PixelSize.Width;
            int height = current.PixelSize.Height;
            int curStride = curFb.RowBytes / 4;
            int origStride = origFb.RowBytes / 4;

            unsafe {
                uint* cur = (uint*)curFb.Address.ToPointer();
                uint* orig = (uint*)origFb.Address.ToPointer();
                for (int y = 0; y < height; y++) {
                    for (int x = 0; x < width; x++) {
                        uint c = cur[y * curStride + x];
                        uint o = orig[y * origStride + x];
                        cur[y * curStride + x] = BlendPixels(c, o, mix, mode);
                    }
                }
            }
        }

        private static uint BlendPixels(uint current, uint original, double mix, BlendMode mode) {
            byte cr = (byte)(current >> 16), cg = (byte)(current >> 8), cb = (byte)current, ca = (byte)(current >> 24);
            byte or = (byte)(original >> 16), og = (byte)(original >> 8), ob = (byte)original, oa = (byte)(original >> 24);

            double r, g, b, a;
            switch (mode) {
                case BlendMode.Normal:
                default:
                    r = cr * mix + or * (1 - mix);
                    g = cg * mix + og * (1 - mix);
                    b = cb * mix + ob * (1 - mix);
                    a = ca * mix + oa * (1 - mix);
                    break;
                case BlendMode.Multiply:
                    r = (cr / 255.0 * or / 255.0) * 255 * mix + or * (1 - mix);
                    g = (cg / 255.0 * og / 255.0) * 255 * mix + og * (1 - mix);
                    b = (cb / 255.0 * ob / 255.0) * 255 * mix + ob * (1 - mix);
                    a = ca * mix + oa * (1 - mix);
                    break;
                case BlendMode.Screen:
                    r = (1 - (1 - cr / 255.0) * (1 - or / 255.0)) * 255 * mix + or * (1 - mix);
                    g = (1 - (1 - cg / 255.0) * (1 - og / 255.0)) * 255 * mix + og * (1 - mix);
                    b = (1 - (1 - cb / 255.0) * (1 - ob / 255.0)) * 255 * mix + ob * (1 - mix);
                    a = ca * mix + oa * (1 - mix);
                    break;
                case BlendMode.Overlay:
                    r = (or < 128 ? 2 * cr * or / 255.0 : 255 - 2 * (255 - cr) * (255 - or) / 255.0) * mix + or * (1 - mix);
                    g = (og < 128 ? 2 * cg * og / 255.0 : 255 - 2 * (255 - cg) * (255 - og) / 255.0) * mix + og * (1 - mix);
                    b = (ob < 128 ? 2 * cb * ob / 255.0 : 255 - 2 * (255 - cb) * (255 - ob) / 255.0) * mix + ob * (1 - mix);
                    a = ca * mix + oa * (1 - mix);
                    break;
            }
            return (uint)(((byte)Math.Clamp(a, 0, 255) << 24) | ((byte)Math.Clamp(r, 0, 255) << 16) | ((byte)Math.Clamp(g, 0, 255) << 8) | (byte)Math.Clamp(b, 0, 255));
        }

        public EffectShaderParameters GetShaderParameters() {
            // パイプライン全体を1つのシェーダーにまとめるのは複雑なので、
            // 各エフェクトのシェーダーを順次適用する想定
            var parameters = new EffectShaderParameters {
                ShaderName = "Pipeline",
                Uniforms = new Dictionary<string, object> {
                    ["effectCount"] = _effects.Count,
                    ["mix"] = (float)_mix,
                    ["blendMode"] = (int)_blendMode
                }
            };
            // 子エフェクトのパラメータも含める（配列化）
            var childParams = new List<EffectShaderParameters>();
            foreach (var eff in _effects) {
                childParams.Add(eff.GetShaderParameters());
            }
            parameters.Uniforms["children"] = childParams;
            return parameters;
        }

        public EffectShaderType ShaderType => EffectShaderType.Custom;

        public event EventHandler? Changed;
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void RaisePropertyChanged([CallerMemberName] string? propertyName = null) {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// エフェクト実行コンテキスト
    /// </summary>
    public class EffectContext {
        public Size Size { get; set; }
        public double Time { get; set; }
        public double Frame { get; set; }
        public double Progress { get; set; }
        public object? UserData { get; set; }
        public IServiceProvider? Services { get; set; }
        public WriteableBitmap? BackBuffer { get; set; }
        public WriteableBitmap? FrontBuffer { get; set; }

        public EffectContext Clone() => new() {
            Size = Size, Time = Time, Frame = Frame, Progress = Progress,
            UserData = UserData, Services = Services,
            BackBuffer = BackBuffer, FrontBuffer = FrontBuffer
        };
    }

    /// <summary>
    /// アニメーション対応エフェクトパラメータ
    /// </summary>
    public class AnimatedValue<T> {
        private T _value;
        private T? _targetValue;
        private double _duration;
        private double _elapsed;
        private Func<double, double> _easing;
        private bool _isAnimating;

        public T Value {
            get => _value;
            set { _value = value; _isAnimating = false; }
        }

        public T TargetValue { get => _targetValue ?? _value; set => _targetValue = value; }
        public double Duration { get => _duration; set => _duration = value; }
        public Func<double, double> Easing { get => _easing ?? (t => t); set => _easing = value; }
        public bool IsAnimating => _isAnimating;

        public void StartAnimation(T from, T to, double duration, Func<double, double>? easing = null) {
            _value = from;
            _targetValue = to;
            _duration = duration;
            _elapsed = 0;
            _easing = easing ?? (t => t);
            _isAnimating = true;
        }

        public void Update(double deltaTime) {
            if (!_isAnimating || _targetValue == null) return;
            _elapsed += deltaTime;
            double t = Math.Clamp(_elapsed / _duration, 0, 1);
            double eased = _easing(t);
            _value = Lerp(_value, _targetValue.Value, eased);
            if (t >= 1) _isAnimating = false;
        }

        private static T Lerp(T a, T b, double t) {
            if (a is double da && b is double db) return (T)(object)(da + (db - da) * t);
            if (a is float fa && b is float fb) return (T)(object)(fa + (fb - fa) * (float)t);
            if (a is Point pa && b is Point pb) return (T)(object)new Point(pa.X + (pb.X - pa.X) * t, pa.Y + (pb.Y - pa.Y) * t);
            if (a is Color ca && b is Color cb) return (T)(object)Color.FromArgb(
                (byte)(ca.A + (cb.A - ca.A) * t),
                (byte)(ca.R + (cb.R - ca.R) * t),
                (byte)(ca.G + (cb.G - ca.G) * t),
                (byte)(ca.B + (cb.B - ca.B) * t)
            );
            return t >= 1 ? b : a;
        }
    }
}