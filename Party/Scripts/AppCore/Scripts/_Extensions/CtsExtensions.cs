using System.Threading;
using System;

using R3;

public static class CtsExtensions
{
    /// <summary>
    /// CtsをAddToしたとき、CancelとDisposeを自動で行う拡張メソッド
    /// </summary>
    public static CancellationTokenSource AddToWithCancel(this CancellationTokenSource cts, ref DisposableBag bag)
    {
        if (cts == null) return null;

        Disposable.Create(() =>
        {
            try
            {
                if (!cts.IsCancellationRequested) cts.Cancel();
            }
            catch (ObjectDisposedException) { }
            finally
            {
                cts.Dispose();
            }
        }).AddTo(ref bag);

        return cts;
    }

    /// <summary>
    /// AddTo を書いたら「赤線（エラー）」にするためのメソッド
    /// </summary>
    [Obsolete("【危険】CTSにAddToを使うとCancelされません！代わりに .AddToWithCancel() を使ってください。", true)]
    public static void AddTo(this CancellationTokenSource cts, ref DisposableBag bag)
    {
        // この中身は実行されません（コンパイル時点で弾かれるため）
        throw new NotSupportedException();
    }

    /// <summary>
    /// 自身のTokenと、引数のTokenを結合した「新しいCTS」を作成して返す。
    /// ※戻り値は必ず using して Dispose すること！
    /// </summary>
    public static CancellationTokenSource CreateLinked(this CancellationTokenSource cts, CancellationToken other)
    {
        // 呼び出し元が null なら例外を出す
        if (cts == null) throw new ArgumentNullException(nameof(cts));

        return CancellationTokenSource.CreateLinkedTokenSource(cts.Token, other);
    }

    /// <summary>
    /// 自身のTokenと、引数のTokenを結合した「新しいCTS」を作成して返す。
    /// ※戻り値は必ず using して Dispose すること！
    /// (CancellationToken 版)
    /// </summary>
    public static CancellationTokenSource CreateLinked(this CancellationToken token, CancellationToken other)
    {
        // 構造体なので null チェックは不要
        return CancellationTokenSource.CreateLinkedTokenSource(token, other);
    }
}
