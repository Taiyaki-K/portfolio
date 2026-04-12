using UnityEngine;

namespace RECO.Services
{
    /// <summary>
    /// 時間操作機能を提供するだけのサービスクラス
    /// </summary>
    public class TimeScaleService : System.IDisposable
    {
        public void SetTimeScale(float scale)
        {
            Time.timeScale = scale;
        }

        void System.IDisposable.Dispose()
        {
            // 安全のため、破棄されるときは時間を戻す
            Time.timeScale = 1f;
        }
    }
}