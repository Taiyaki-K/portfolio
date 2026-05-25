using UnityEngine;
using UnityEditor;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RECO.DevTools.Editor
{
    public class TilemapToMergedSpriteTool : EditorWindow
    {
        // ==========================================
        // 設定項目 (Fields)
        // ==========================================
        public Tilemap sourceTilemap;
        public string savePath = "Assets/_Project/Art/Sprites/GeneratedSprites"; // 画像の保存先
        public bool deleteOriginalTiles = false; // 元のタイルを消すかどうかのフラグ

        [MenuItem("RECO Tools/RECO/Tilemap to Merged Sprite")]
        public static void ShowWindow()
        {
            GetWindow<TilemapToMergedSpriteTool>("Merge Tiles");
        }

        // ==========================================
        // UI描画 (OnGUI)
        // ==========================================
        private void OnGUI()
        {
            GUILayout.Label("タイルを結合して1枚のSpriteにする", EditorStyles.boldLabel);
            GUILayout.Space(5);

            // タイルマップと保存パスの設定
            sourceTilemap = (Tilemap)EditorGUILayout.ObjectField("対象のTilemap", sourceTilemap, typeof(Tilemap), true);
            savePath = EditorGUILayout.TextField("保存先フォルダ", savePath);

            GUILayout.Space(10);

            // 削除オプションのトグルスイッチ
            deleteOriginalTiles = EditorGUILayout.Toggle("元のタイルを削除する", deleteOriginalTiles);

            GUILayout.Space(10);
            EditorGUILayout.HelpBox("注意: 元のSpriteの「Read/Write」設定が有効である必要があります。", MessageType.Info);

            // 実行ボタン
            if (GUILayout.Button("変換実行 (Convert Islands)", GUILayout.Height(40)))
            {
                if (sourceTilemap == null)
                {
                    EditorUtility.DisplayDialog("エラー", "Tilemapを選択してください。", "OK");
                    return;
                }
                MergeIslands();
            }
        }

        // ==========================================
        // メイン処理 (Logic)
        // ==========================================
        private void MergeIslands()
        {
            // 1. 保存先フォルダの確認と作成
            if (!Directory.Exists(savePath))
            {
                Directory.CreateDirectory(savePath);
            }

            // 2. タイルマップの範囲を最適化
            sourceTilemap.CompressBounds();
            var bounds = sourceTilemap.cellBounds;
            var visited = new HashSet<Vector3Int>();
            var islands = new List<List<Vector3Int>>();

            // Undoの準備
            if (deleteOriginalTiles)
            {
                Undo.RegisterCompleteObjectUndo(sourceTilemap, "Delete Original Tiles");
            }

            // 3. 連結成分（くっついているタイルのグループ＝島）を見つける
            foreach (var pos in bounds.allPositionsWithin)
            {
                if (!sourceTilemap.HasTile(pos)) continue;
                if (visited.Contains(pos)) continue;

                var island = new List<Vector3Int>();
                FloodFill(pos, visited, island);
                islands.Add(island);
            }

            // 4. 島ごとに画像合成とオブジェクト作成を行う
            int count = 0;

            // 生成されるオブジェクトをまとめる親オブジェクトを作成
            GameObject parentObj = new GameObject(sourceTilemap.name + "_Merged");
            parentObj.transform.position = sourceTilemap.transform.position;
            Undo.RegisterCreatedObjectUndo(parentObj, "Create Parent Object");

            foreach (var island in islands)
            {
                CreateMergedObject(island, parentObj, count++);
            }

            AssetDatabase.Refresh();
            Debug.Log($"完了: {count}個のオブジェクトを作成しました。");
        }

        // 再帰的に隣接タイルを探す（塗りつぶしアルゴリズム）
        private void FloodFill(Vector3Int pos, HashSet<Vector3Int> visited, List<Vector3Int> island)
        {
            if (!sourceTilemap.HasTile(pos)) return;
            if (visited.Contains(pos)) return;

            visited.Add(pos);
            island.Add(pos);

            // 上下左右をチェック
            FloodFill(pos + Vector3Int.up, visited, island);
            FloodFill(pos + Vector3Int.down, visited, island);
            FloodFill(pos + Vector3Int.left, visited, island);
            FloodFill(pos + Vector3Int.right, visited, island);
        }

        // 1つの島（家具など）を処理する
        private void CreateMergedObject(List<Vector3Int> island, GameObject parent, int index)
        {
            // ---------------------------------------------------------
            // ステップ1: サイズとキャンバスの計算
            // ---------------------------------------------------------
            int minX = island.Min(p => p.x);
            int maxX = island.Max(p => p.x);
            int minY = island.Min(p => p.y);
            int maxY = island.Max(p => p.y);

            int widthTiles = maxX - minX + 1;
            int heightTiles = maxY - minY + 1;

            // 基準となるスプライト情報を取得（PPUやサイズなど）
            Sprite firstSprite = sourceTilemap.GetSprite(island[0]);
            if (firstSprite == null) return;

            int ppu = (int)firstSprite.pixelsPerUnit;
            int tileWidth = (int)firstSprite.rect.width;
            int tileHeight = (int)firstSprite.rect.height;

            // 新しいテクスチャを作成（透明色で初期化）
            int texWidth = widthTiles * tileWidth;
            int texHeight = heightTiles * tileHeight;
            Texture2D newTex = new Texture2D(texWidth, texHeight, TextureFormat.RGBA32, false);

            Color[] clearColors = new Color[texWidth * texHeight];
            for (int i = 0; i < clearColors.Length; i++) clearColors[i] = Color.clear;
            newTex.SetPixels(clearColors);

            // ---------------------------------------------------------
            // ステップ2: ピクセルのコピー（画像の合成）
            // ---------------------------------------------------------
            foreach (var pos in island)
            {
                Sprite sprite = sourceTilemap.GetSprite(pos);
                if (sprite == null) continue;

                try
                {
                    // 元画像のピクセルを取得
                    Color[] pixels = sprite.texture.GetPixels(
                        (int)sprite.rect.x,
                        (int)sprite.rect.y,
                        (int)sprite.rect.width,
                        (int)sprite.rect.height
                    );

                    // 貼り付け位置を計算
                    int xOffset = (pos.x - minX) * tileWidth;
                    int yOffset = (pos.y - minY) * tileHeight;

                    // 新しいテクスチャに貼り付け
                    newTex.SetPixels(xOffset, yOffset, tileWidth, tileHeight, pixels);
                }
                catch (UnityException e)
                {
                    Debug.LogError($"Sprite '{sprite.name}' のRead/Write設定を有効にしてください: {e.Message}");
                    return;
                }
            }
            newTex.Apply();

            // ---------------------------------------------------------
            // ステップ3: 画像ファイルとして保存とインポート設定
            // ---------------------------------------------------------
            byte[] bytes = newTex.EncodeToPNG();
            string fileName = $"Merged_{index}_{System.DateTime.Now.Ticks}.png";
            string filePath = Path.Combine(savePath, fileName);
            File.WriteAllBytes(filePath, bytes);

            AssetDatabase.Refresh(); // Unityに認識させる

            // インポート設定（ドット絵用に調整 + Single + Compression None）
            string assetPath = Path.Combine(savePath, fileName);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;

                // 【変更点】Sprite ModeをSingleに設定
                importer.spriteImportMode = SpriteImportMode.Single;

                // 【変更点】圧縮をNone（非圧縮）に設定
                importer.textureCompression = TextureImporterCompression.Uncompressed;

                importer.spritePixelsPerUnit = ppu;
                importer.filterMode = FilterMode.Point; // ドット絵用フィルタ

                importer.SaveAndReimport();
            }

            // ---------------------------------------------------------
            // ステップ4: GameObjectの生成
            // ---------------------------------------------------------
            Sprite loadedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);

            GameObject go = new GameObject($"MergedObj_{index}");
            go.transform.SetParent(parent.transform);
            Undo.RegisterCreatedObjectUndo(go, "Create Merged Object");

            // 位置合わせ（中心座標の補正）
            Vector3 centerPos = sourceTilemap.GetCellCenterWorld(new Vector3Int(minX, minY, 0));
            centerPos += new Vector3((widthTiles - 1) * 0.5f, (heightTiles - 1) * 0.5f, 0);
            go.transform.position = centerPos;

            // SpriteRendererの設定
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = loadedSprite;
            sr.sortingOrder = sourceTilemap.GetComponent<TilemapRenderer>().sortingOrder;

            // ---------------------------------------------------------
            // ステップ5: 元のタイルの削除（オプション）
            // ---------------------------------------------------------
            if (deleteOriginalTiles)
            {
                foreach (var pos in island)
                {
                    sourceTilemap.SetTile(pos, null);
                }
            }
        }
    }
}