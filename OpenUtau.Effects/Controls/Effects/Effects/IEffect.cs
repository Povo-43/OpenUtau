using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace OpenUtau.Effects.Effects {
    /// <summary>
    /// エフェクトのインターフェース
    /// </summary>
    public interface IEffect : INotifyPropertyChanged {
        /// <summary>エフェクト名</summary>
        string Name { get; }

        /// <summary>有効/無効</summary>
        bool IsEnabled { get; set; }

        /// <summary>ミックス量（0=元画像, 1=エフェクト適用）</summary>
        double Mix { get; set; }

        /// <summary>ブレンドモード</summary>
        BlendMode BlendMode { get; set; }

        /// <summary>
        /// CPUフォールバック用：WriteableBitmapに直接適用
        /// </summary>
        void Apply(WriteableBitmap bitmap, EffectContext context);

        /// <summary>
        /// GPUシェーダー用：シェーダーパラメータを取得
        /// </summary>
        EffectShaderParameters GetShaderParameters();

        /// <summary>
        /// エフェクトがサポートするシェーダータイプ
        /// </summary>
        EffectShaderType ShaderType { get; }

        /// <summary>
        /// 変更通知
        /// </summary>
        event EventHandler? Changed;
    }

    /// <summary>
    /// エフェクト描画時のコンテキスト
    /// </summary>
    public class EffectContext {
        public Size Size { get; set; }
        public double Time { get; set; }
        public double Frame { get; set; }
        public double Progress { get; set; } // 0-1
        public object? UserData { get; set; }
        public IServiceProvider? Services { get; set; }
    }

    /// <summary>
    /// シェーダーパラメータ
    /// </summary>
    public class EffectShaderParameters {
        public string ShaderName { get; set; } = "";
        public Dictionary<string, object> Uniforms { get; } = new();
        public Dictionary<string, IImage> Textures { get; } = new();
    }

    /// <summary>
    /// エフェクトシェーダータイプ
    /// </summary>
    public enum EffectShaderType {
        None,           // CPUのみ
        PixelShader,    // ピクセルシェーダー
        ComputeShader,  // コンピュートシェーダー
        Custom,         // カスタム
    }

    /// <summary>
    /// エフェクト基底クラス
    /// </summary>
    public abstract class EffectBase : IEffect {
        public abstract string Name { get; }

        private bool _isEnabled = true;
        private double _mix = 1;
        private BlendMode _blendMode = BlendMode.Normal;

        public bool IsEnabled {
            get => _isEnabled;
            set => SetField(ref _isEnabled, value);
        }

        public double Mix {
            get => _mix;
            set => SetField(ref _mix, Math.Clamp(value, 0, 1));
        }

        public BlendMode BlendMode {
            get => _blendMode;
            set => SetField(ref _blendMode, value);
        }

        public abstract void Apply(WriteableBitmap bitmap, EffectContext context);
        public abstract EffectShaderParameters GetShaderParameters();
        public abstract EffectShaderType ShaderType { get; }

        public event EventHandler? Changed;
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void RaiseChanged() {
            Changed?.Invoke(this, EventArgs.Empty);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsEnabled)));
        }

        protected void RaisePropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null) {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            RaiseChanged();
        }

        protected bool SetField<T>(ref T field, T value, [System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null) {
            if (Equals(field, value)) return false;
            field = value;
            RaisePropertyChanged(propertyName);
            return true;
        }
    }
}