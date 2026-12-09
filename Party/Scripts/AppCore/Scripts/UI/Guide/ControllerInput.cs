namespace Party.AppCore
{
    /// <summary>
    /// コントローラーの入力の種類。ボタンの位置は、プレイヤーが持ったときに見える向き(上・右・下・左)で表す。
    /// 操作説明のUI(<see cref="ControllerGuide"/>)で、どの入力を光らせるかの指定に使う。
    /// <see cref="PlayerAgent.IsPressed"/> / <see cref="PlayerAgent.WasPressedThisFrame"/> で、読むボタンを選ぶのにも使う(ボタンのみ。<see cref="Stick"/> は指定できない)。
    /// </summary>
    public enum ControllerInput
    {
        /// <summary>スティック。</summary>
        Stick,

        /// <summary>上のボタン。</summary>
        ButtonUp,

        /// <summary>右のボタン。</summary>
        ButtonRight,

        /// <summary>下のボタン。</summary>
        ButtonDown,

        /// <summary>左のボタン。</summary>
        ButtonLeft,
    }
}
