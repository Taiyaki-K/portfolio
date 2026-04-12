namespace RECO.GameState
{
    public enum GameStateType
    {
        None,        // 初期値、無効
        Exploration, // 探索（通常）
        Dialogue,    // 会話
        Menu,        // メニュー画面
        Cutscene,    // カットシーン（操作不能、またはスキップのみ）
    }
}
