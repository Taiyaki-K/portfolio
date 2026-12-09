namespace Party.AppCore
{
    /// <summary>
    /// PlayerAgentのコントローラー接続状態を表す。
    /// 未割り当ての場合に加え、割り当て済みのコントローラーが途中で切断された場合も <see cref="Disconnected"/> になる。
    /// </summary>
    public enum PlayerConnectionState
    {
        Disconnected,
        Connected,
    }
}
