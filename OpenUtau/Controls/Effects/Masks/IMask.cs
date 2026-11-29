using System;
using Avalonia;
using Avalonia.Media;

namespace OpenUtau.Controls.Effects.Masks {
    /// <summary>
    /// マスクのインターフェース。任意のジオメトリでクリッピング領域を定義する。
    /// </summary>
    public interface IMask {
        /// <summary>
        /// 指定サイズ内でのクリッピングジオメトリを取得
        /// </summary>
        Geometry GetClipGeometry(Size size);

        /// <summary>
        /// 不透明度マスク用のブラシを取得（アルファマスク用）
        /// </summary>
        Brush? GetOpacityBrush(Size size) => null;

        /// <summary>
        /// マスクが空（効果なし）かどうか
        /// </summary>
        bool IsEmpty { get; }

        /// <summary>
        /// 変更通知イベント
        /// </summary>
        event EventHandler? Changed;
    }

    /// <summary>
    /// マスク合成モード
    /// </summary>
    public enum MaskCombineMode {
        /// <summary>通常の上書き（後勝ち）</summary>
        Replace,
        /// <summary>和集合（OR）</summary>
        Union,
        /// <summary>積集合（AND）</summary>
        Intersect,
        /// <summary>排他的論理和（XOR）</summary>
        Xor,
        /// <summary>差集合（前 - 後）</summary>
        Exclude,
        /// <summary>逆差集合（後 - 前）</summary>
        InverseExclude,
    }
}