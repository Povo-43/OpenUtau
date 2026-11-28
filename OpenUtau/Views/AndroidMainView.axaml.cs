using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using OpenUtau.Core;

namespace OpenUtau.App.Views;

public partial class AndroidMainView : UserControl {
    public AndroidMainView() {
        InitializeComponent();
        UpdateUndoRedoState();
    }

    private void InitializeComponent() {
        AvaloniaXamlLoader.Load(this);
    }

    private void OnUndoClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {
        DocManager.Inst?.Undo();
        UpdateUndoRedoState();
    }

    private void OnRedoClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {
        DocManager.Inst?.Redo();
        UpdateUndoRedoState();
    }

    private void UpdateUndoRedoState() {
        var undoButton = this.Find<Button>("UndoButton");
        var redoButton = this.Find<Button>("RedoButton");
        if (undoButton is null || redoButton is null) return;
        if (DocManager.Inst == null) {
            undoButton.IsEnabled = false;
            redoButton.IsEnabled = false;
            return;
        }
        undoButton.IsEnabled = DocManager.Inst.GetUndoState(out _);
        redoButton.IsEnabled = DocManager.Inst.GetRedoState(out _);
    }
}
