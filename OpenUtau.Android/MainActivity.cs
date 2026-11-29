using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Runtime;
using Android.Views;
using Avalonia.Android;
using OpenUtau.Android.Audio;
using OpenUtau.Core;
using Serilog;

namespace OpenUtau.Android;

[Register("com.stakira.openutau.MainActivity")]
[Activity(
    Label = "OpenUtau",
    Theme = "@style/MyTheme",
    MainLauncher = true,
    Exported = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode | ConfigChanges.FontScale)]
[IntentFilter(new[] { Intent.ActionMain }, Categories = new[] { Intent.CategoryLauncher })]
public class MainActivity : AvaloniaMainActivity {
    protected override void OnCreate(Bundle? savedInstanceState) {
        base.OnCreate(savedInstanceState);
        // Android オーディオ出力 (AudioTrack) を再生エンジンに差し替え
        PlaybackManager.Inst.AudioOutput = new AndroidAudioOutput();

        // ステータスバーの高さをアプリ側に通知し、コンテンツを下に押し出す
        // パディングに使ってもらう（メニューバーとステータスバーの重なり防止）。
        // GetDimensionPixelSize は物理ピクセルを返すので、Avalonia の DIP に換算する。
        var resId = Resources.GetIdentifier("status_bar_height", "dimen", "android");
        if (resId > 0) {
            var pixels = Resources.GetDimensionPixelSize(resId);
            var density = Resources.DisplayMetrics.Density;
            global::OpenUtau.App.App.StatusBarHeight = pixels / density;
            Log.Information("Android status bar height: {Height:F0} DIP ({Pixels}px @ {Density:F1}x).",
                global::OpenUtau.App.App.StatusBarHeight, pixels, density);
        }
    }

    public override void OnBackPressed() {
        // 戻るボタンは、まず最前面の擬似ウィンドウを閉じる。
        if (global::OpenUtau.App.Views.DialogHost.CloseTopOverlay()) {
            return;
        }
        base.OnBackPressed();
    }

    // 物理キーボード（Bluetoothキーボード等）のイベントを Avalonia のビュー系に
    // ディスパッチする。オーバーライドしないと Android システムがキーを奪い、
    // ピアノロール等のショートカット（矢印キー、Space、Enter など）が効かなくなる。
    public override bool OnKeyDown(global::Android.Views.Keycode keyCode, global::Android.Views.KeyEvent? e) {
        var handled = base.OnKeyDown(keyCode, e);
        Log.Information("MainActivity.OnKeyDown: key={KeyCode} handled={Handled}.", keyCode, handled);
        return handled;
    }

    public override bool OnKeyUp(global::Android.Views.Keycode keyCode, global::Android.Views.KeyEvent? e) {
        var handled = base.OnKeyUp(keyCode, e);
        Log.Information("MainActivity.OnKeyUp: key={KeyCode} handled={Handled}.", keyCode, handled);
        return handled;
    }

    protected override void OnPause() {
        base.OnPause();
        // バックグラウンドに回る際に再生を一時停止し、システムから「応答なし」判定を
        // 避ける。OnResume で再開する。
        try {
            OpenUtau.Core.PlaybackManager.Inst?.AudioOutput?.Pause();
        } catch {
            // 再生中でない等、何もしない
        }
        Log.Information("MainActivity.OnPause.");
    }

    protected override void OnResume() {
        base.OnResume();
        Log.Information("MainActivity.OnResume.");
    }

    protected override void OnStop() {
        base.OnStop();
        // バックグラウンドに回った時点でオートセーブする。Android では
        // フォアグラウンド維持が保証されないため、30秒タイマーだけでは
        // 保存チャンスを逃しやすい。UIスレッドに投げて実行する。
        try {
            Avalonia.Threading.Dispatcher.UIThread.Post(() => {
                try {
                    OpenUtau.Core.DocManager.Inst?.AutoSave();
                } catch (Exception ex) {
                    Log.Error(ex, "Autosave on background failed.");
                }
            });
        } catch (Exception ex) {
            Log.Error(ex, "Failed to schedule autosave on background.");
        }
        Log.Information("MainActivity.OnStop.");
    }

    protected override void OnRestart() {
        base.OnRestart();
        Log.Information("MainActivity.OnRestart.");
    }

    protected override void OnDestroy() {
        // 戻るボタン等で閉じたらプロセスごと終了する。Android はプロセスをキャッシュして
        // 再オープン時に使い回すが、その場合 Avalonia の App インスタンスやビューが前回の
        // (破棄済みアクティビティに紐づく)もののまま再利用され、起動シーケンスが再実行されず
        // ローディング画面のまま固まる。毎回クリーンなプロセスで起動する方が安定する。
        // (向き変更などは ConfigurationChanges で処理されるため OnDestroy は呼ばれない)
        if (IsFinishing) {
            Log.Information("Activity finishing; exiting the process for a clean next launch.");
            Log.CloseAndFlush();
            Java.Lang.JavaSystem.Exit(0);
        }
        base.OnDestroy();
    }
}
