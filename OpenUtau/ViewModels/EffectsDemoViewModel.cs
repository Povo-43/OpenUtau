using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Media;
using OpenUtau.Controls.Effects.Masks;
using OpenUtau.Controls.Effects.Effects;
using OpenUtau.Controls.Effects.Pipeline;

namespace OpenUtau.ViewModels {
    public class EffectsDemoViewModel : INotifyPropertyChanged {
        private double _blurRadius = 8;
        private double _glowIntensity = 0.8;
        private double _warpAmplitude = 15;
        private double _hueShift = 30;
        private double _saturation = 1.5;
        private double _lightness = 0.1;
        private double _rippleAmplitude = 10;
        private double _rippleFrequency = 8;
        private double _perspectiveX = 0.1;
        private double _perspectiveY = 0.1;
        private bool _isAnimating = false;
        private double _animationTime = 0;

        public double BlurRadius {
            get => _blurRadius;
            set => SetField(ref _blurRadius, value);
        }

        public double GlowIntensity {
            get => _glowIntensity;
            set => SetField(ref _glowIntensity, value);
        }

        public double WarpAmplitude {
            get => _warpAmplitude;
            set => SetField(ref _warpAmplitude, value);
        }

        public double HueShift {
            get => _hueShift;
            set => SetField(ref _hueShift, value);
        }

        public double Saturation {
            get => _saturation;
            set => SetField(ref _saturation, value);
        }

        public double Lightness {
            get => _lightness;
            set => SetField(ref _lightness, value);
        }

        public double RippleAmplitude {
            get => _rippleAmplitude;
            set => SetField(ref _rippleAmplitude, value);
        }

        public double RippleFrequency {
            get => _rippleFrequency;
            set => SetField(ref _rippleFrequency, value);
        }

        public double PerspectiveX {
            get => _perspectiveX;
            set => SetField(ref _perspectiveX, value);
        }

        public double PerspectiveY {
            get => _perspectiveY;
            set => SetField(ref _perspectiveY, value);
        }

        public bool IsAnimating {
            get => _isAnimating;
            set {
                if (SetField(ref _isAnimating, value)) {
                    if (value) StartAnimation();
                }
            }
        }

        private void StartAnimation() {
            // アニメーションループ（実装は後で）
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null) {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null) {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }
}