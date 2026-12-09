using System;

using TMPro;
using UnityEngine;

namespace Party.AppCore
{
    /// <summary>
    /// FinalResultの表彰台(<see cref="PodiumStep"/> / <see cref="PodiumSlot"/>)の見た目に使う素材と色。
    /// 表彰台はコードで組み立てるため、使う画像やフォントはここ(<see cref="FinalResultPanel"/> のInspector)から渡す。
    /// 画像・色・Prefabは、Resultの順位ボード(<see cref="RankBoard"/>)と同じものを使うと、見た目がそろう。
    /// </summary>
    [Serializable]
    public sealed class PodiumStyle
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField] private TMP_FontAsset _font;
        [SerializeField, Tooltip("プレイヤーごとの色。名前の丸と、キャラクターの色分けに使う。")]
        private PlayerColorPalette _palette;
        [SerializeField, Tooltip("立たせるキャラクター。Resultの順位ボードと同じ PlayerAvatar のPrefabを入れる。")]
        private PlayerAvatar _avatarPrefab;
        [SerializeField, Tooltip("プレイヤー名の丸の画像。色はプレイヤーカラーで塗る。")]
        private Sprite _chipSprite;
        [SerializeField, Tooltip("優勝者の頭の上に乗せる王冠の画像。")]
        private Sprite _crownSprite;
        [SerializeField, Tooltip("勝利数の星の画像。")]
        private Sprite _starSprite;
        [SerializeField, Tooltip("文字と、段の縁取りの色。")]
        private Color _inkColor = new Color32(0x22, 0x20, 0x3A, 0xFF);
        [SerializeField] private Color _crownColor = new Color32(0xF7, 0xB5, 0x00, 0xFF);
        [SerializeField] private Color _starOnColor = new Color32(0xFF, 0xC8, 0x3D, 0xFF);
        [SerializeField] private Color _starOffColor = new Color32(0xE6, 0xDC, 0xC4, 0xFF);

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public TMP_FontAsset Font => _font;
        public PlayerColorPalette Palette => _palette;
        public PlayerAvatar AvatarPrefab => _avatarPrefab;
        public Sprite ChipSprite => _chipSprite;
        public Sprite CrownSprite => _crownSprite;
        public Sprite StarSprite => _starSprite;
        public Color InkColor => _inkColor;
        public Color CrownColor => _crownColor;
        public Color StarOnColor => _starOnColor;
        public Color StarOffColor => _starOffColor;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>必須の素材が揃っているかを確かめる。足りなければ、何が無いかをエラーで報告する。</summary>
        public bool Validate(UnityEngine.Object context)
        {
            bool isValid = true;

            if (_font == null) isValid = ReportMissing("_font", context);
            if (_palette == null) isValid = ReportMissing("_palette", context);
            if (_avatarPrefab == null) isValid = ReportMissing("_avatarPrefab", context);
            if (_chipSprite == null) isValid = ReportMissing("_chipSprite", context);
            if (_crownSprite == null) isValid = ReportMissing("_crownSprite", context);
            if (_starSprite == null) isValid = ReportMissing("_starSprite", context);

            return isValid;
        }

        private static bool ReportMissing(string fieldName, UnityEngine.Object context)
        {
            Debug.LogError($"[PodiumStyle] {fieldName} が未設定です(FinalResultPanel の Style)。", context);
            return false;
        }
    }
}
