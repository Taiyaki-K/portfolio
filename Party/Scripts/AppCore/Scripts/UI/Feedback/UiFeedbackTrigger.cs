namespace Party.AppCore
{
    /// <summary>
    /// <see cref="UiFeedback"/> が演出を再生するきっかけ。
    /// 常時ゆらゆら動かすアイドル演出は、きっかけを持たず、演出が無い間ずっと自動で再生される。
    /// </summary>
    public enum UiFeedbackTrigger
    {
        /// <summary>表示された瞬間(オブジェクトが有効になった瞬間)。登場演出向け。</summary>
        Appear,

        /// <summary>選択された瞬間(マウスが乗った、メニューのカーソルが合った)。</summary>
        Select,

        /// <summary>選択が外れた瞬間。</summary>
        Deselect,

        /// <summary>決定された瞬間(クリック、決定ボタン)。</summary>
        Submit,
    }
}
