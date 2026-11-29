using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace OpenUtau.Views {
    public partial class EffectsDemoView : UserControl {
        public EffectsDemoView() {
            InitializeComponent();
        }

        private void InitializeComponent() {
            AvaloniaXamlLoader.Load(this);
        }
    }
}