using System;

using UnityEngine;

namespace Party.AppCore
{
    /// <summary>
    /// キャラクターの3Dモデルを、プレイヤーカラー(<see cref="PlayerColorPalette"/>)で色分けする。
    /// キャラクターのモデルを使う場合は、このコンポーネントを必ず付ける。元アセットのプレハブを直接シーンに置かず、
    /// このコンポーネントを最初から付けたPrefab Variant(<c>PlayerCharacterBase</c> のVariantなど)をシーンに置くことで、付け忘れを防ぐ。
    /// 色は、<see cref="MaterialPropertyBlock"/> でマテリアルの色プロパティ(<c>_Color</c> と <c>_BaseColor</c> の両方)に書き込む
    /// (マテリアルを複製せず、シェーダーの種類にも依存しない)。書き込みはマテリアルの色を「乗算」する形になるため、
    /// 元の色が濃い部位は狙った色にならない。色を変える部位は <c>_tintTargets</c> で選ぶ。
    /// プレイヤー番号は、Inspectorで設定するか、コードから <see cref="Apply"/> で変える(<see cref="PlayerAvatar"/> はこの番号を使う)。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerColorApplier : MonoBehaviour
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        [Serializable]
        private struct TintTarget
        {
            [SerializeField] private Renderer _renderer;
            [SerializeField, Tooltip("ONにすると、下の Material Index のマテリアルだけを塗る。OFFなら、このRendererのすべてのマテリアルを塗る。")]
            private bool _singleMaterialOnly;
            [SerializeField] private int _materialIndex;

            public Renderer Renderer => _renderer;
            public bool SingleMaterialOnly => _singleMaterialOnly;
            public int MaterialIndex => _materialIndex;
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private static readonly int ColorPropertyId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorPropertyId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private PlayerColorPalette _palette;
        [SerializeField, Tooltip("このモデルが対応するプレイヤー番号(0始まり: 0=P1, 3=P4)。")]
        private int _playerIndex;
        [SerializeField, Tooltip("色を変える部位。目や骨など、元の色のままにしたい部位は入れない。")]
        private TintTarget[] _tintTargets;

        private MaterialPropertyBlock _propertyBlock;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary>このモデルが対応するプレイヤー番号(0始まり)。</summary>
        public int PlayerIndex => _playerIndex;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            Apply(_playerIndex);
        }

        /// <summary>
        /// プレイヤー番号を設定し、その番号のプレイヤーカラーで色分けする。
        /// </summary>
        public void Apply(int playerIndex)
        {
            _playerIndex = playerIndex;

            if (_palette == null)
            {
                Debug.LogWarning($"[PlayerColorApplier] '{name}': PlayerColorPalette が未設定です。", this);
                return;
            }

            if (_tintTargets == null) return;

            _propertyBlock ??= new MaterialPropertyBlock();
            Color color = _palette.GetColor(playerIndex);

            foreach (TintTarget target in _tintTargets)
            {
                if (target.Renderer == null) continue;

                int materialIndex = target.SingleMaterialOnly ? target.MaterialIndex : -1;
                ApplyToRenderer(target.Renderer, materialIndex, color);
            }
        }

        /// <summary>エディタ上で、再生せずに色を確認するための操作(右上の︙メニューから実行)。</summary>
        [ContextMenu("色を反映する(プレビュー)")]
        private void PreviewColor()
        {
            Apply(_playerIndex);
        }

        /// <summary>
        /// 色を書き込む先のマテリアルのシェーダーが、色のプロパティ(<c>_Color</c> か <c>_BaseColor</c>)を持っているかを確認する。
        /// 持っていないと、書き込んでも見た目に反映されない(誰も読まない値になる)ため、原因を特定できるよう警告を出す。
        /// </summary>
        private void WarnIfShaderIgnoresColor(Renderer targetRenderer, int materialIndex)
        {
            Material[] materials = targetRenderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materialIndex >= 0 && i != materialIndex) continue;

                Material material = materials[i];
                if (material == null) continue;

                if (!material.HasProperty(ColorPropertyId) && !material.HasProperty(BaseColorPropertyId))
                {
                    Debug.LogWarning(
                        $"[PlayerColorApplier] '{targetRenderer.name}' のマテリアル '{material.name}' (シェーダー: {material.shader.name}) は、" +
                        "色のプロパティ(_Color / _BaseColor)を持たないため、色を変えられません。", this);
                }
            }
        }

        private void ApplyToRenderer(Renderer targetRenderer, int materialIndex, Color color)
        {
            WarnIfShaderIgnoresColor(targetRenderer, materialIndex);

            if (materialIndex < 0)
            {
                targetRenderer.GetPropertyBlock(_propertyBlock);
            }
            else
            {
                targetRenderer.GetPropertyBlock(_propertyBlock, materialIndex);
            }

            _propertyBlock.SetColor(ColorPropertyId, color);
            _propertyBlock.SetColor(BaseColorPropertyId, color);

            if (materialIndex < 0)
            {
                targetRenderer.SetPropertyBlock(_propertyBlock);
            }
            else
            {
                targetRenderer.SetPropertyBlock(_propertyBlock, materialIndex);
            }
        }
    }
}
