using UnityEditor;

namespace Party.AppCore
{
    /// <summary>
    /// UI用のスプライトを置くフォルダのPNGに、取り込み設定を自動で適用する(メンバーが手で設定し忘れないため)。
    /// 名前が <c>Tile.png</c> で終わる画像は、繰り返し貼る背景用のタイル(Wrap Mode = Repeat、ミップマップなし)。
    /// それ以外は、UIのImageで使うスプライト(Sprite 2D and UI)。
    /// 基盤のフォルダで名前が <c>Capsule.png</c> で終わる画像(文字の下地の <c>TextCapsule.png</c>)には、9分割のボーダーも付ける
    /// (両端の半円を、ゆがめずに横へ伸ばすため。ボーダーは .meta に入り、AIが直接書けないので、ここで付ける)。
    /// 適用のしかたはフォルダで違う。
    /// 基盤のフォルダ(<c>AppCore/Sprites/Title/</c>、<c>AppCore/Sprites/Guide/</c>、<c>AppCore/Sprites/Menu/</c>、<c>AppCore/Sprites/Result/</c>)は、
    /// 再取り込み(Reimport)のたびに上書きする。設定を変えたいときは、このスクリプトを直すこと。
    /// 各ミニゲームのフォルダ(<c>MiniGames/&lt;ゲーム名&gt;/Sprites/</c>)は、初めて取り込むとき(.metaがまだ無いとき)だけ適用する。
    /// 後から Inspector で変えた設定(スプライトシートの分割、9分割のボーダーなど)を、再取り込みで消さないため。
    /// </summary>
    public sealed class UiSpriteImporter : AssetPostprocessor
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string TitleSpriteFolder = "Assets/_Project/AppCore/Sprites/Title/";
        private const string GuideSpriteFolder = "Assets/_Project/AppCore/Sprites/Guide/";
        private const string MenuSpriteFolder = "Assets/_Project/AppCore/Sprites/Menu/";
        private const string ResultSpriteFolder = "Assets/_Project/AppCore/Sprites/Result/";
        private const string MiniGamesFolder = "Assets/_Project/MiniGames/";
        private const string MiniGameSpriteFolderName = "/Sprites/";
        private const string TileFileSuffix = "Tile.png";
        private const string CapsuleFileSuffix = "Capsule.png";
        private const float PixelsPerUnit = 100f;
        // カプセルの画像(generate-text-capsule.ps1 で作る、高さ64px)の、上下左右のボーダー。高さの半分にすると、両端が半円のまま伸びる。
        private const float CapsuleBorder = 32f;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void OnPreprocessTexture()
        {
            bool isSharedFolder = IsSharedSpritePath(assetPath);
            bool isMiniGameFolder = IsMiniGameSpritePath(assetPath);
            if (!isSharedFolder && !isMiniGameFolder) return;

            // ミニゲームのフォルダは、初回の取り込みだけ設定する(.metaが既にあれば、メンバーが決めた設定を尊重する)。
            if (isMiniGameFolder && !assetImporter.importSettingsMissing) return;

            TextureImporter importer = (TextureImporter)assetImporter;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = UnityEngine.FilterMode.Bilinear;

            if (assetPath.EndsWith(TileFileSuffix))
            {
                importer.textureType = TextureImporterType.Default;
                importer.wrapMode = UnityEngine.TextureWrapMode.Repeat;
            }
            else
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = PixelsPerUnit;
                importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;

                if (isSharedFolder && assetPath.EndsWith(CapsuleFileSuffix))
                {
                    importer.spriteBorder = new UnityEngine.Vector4(CapsuleBorder, CapsuleBorder, CapsuleBorder, CapsuleBorder);
                }
            }
        }

        private static bool IsSharedSpritePath(string path)
        {
            return path.StartsWith(TitleSpriteFolder)
                || path.StartsWith(GuideSpriteFolder)
                || path.StartsWith(MenuSpriteFolder)
                || path.StartsWith(ResultSpriteFolder);
        }

        private static bool IsMiniGameSpritePath(string path)
        {
            return path.StartsWith(MiniGamesFolder) && path.Contains(MiniGameSpriteFolderName);
        }
    }
}
