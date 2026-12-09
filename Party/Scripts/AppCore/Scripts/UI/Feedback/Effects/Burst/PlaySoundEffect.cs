using System;

using UnityEngine;

using DG.Tweening;
using KanKikuchi.AudioManager;

namespace Party.AppCore
{
    /// <summary>
    /// 効果音(SE)を1回鳴らす演出。他の演出と同じ Trigger に並べて登録すれば、動きと同時に鳴らせる。
    /// 再生は共通のSE管理(<see cref="SEManager"/>)に任せるので、同時再生数の上限と全体のSE音量がここにも効く。
    /// </summary>
    [Serializable]
    public sealed class PlaySoundEffect : IUiFeedbackEffect
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultVolume = 1f;
        private const float NeutralPitch = 1f;

        [SerializeField] private AudioClip _clip;
        [SerializeField, Range(0f, 1f)] private float _volume = DefaultVolume;
        [SerializeField, Range(0f, 0.5f), Tooltip("鳴らすたびに音の高さをこの範囲でランダムにずらす。同じ音が連続しても単調にならない。0でずらさない。")]
        private float _pitchVariation;
        [SerializeField, Tooltip("鳴らすまでの待ち時間(秒)。")]
        private float _delay;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public Tween Create(UiFeedbackTarget target)
        {
            if (_clip == null) return null;

            if (_delay <= 0f)
            {
                Play();
                return null;
            }

            return DOVirtual.DelayedCall(_delay, Play);
        }

        private void Play()
        {
            float pitch = NeutralPitch + UnityEngine.Random.Range(-_pitchVariation, _pitchVariation);
            SEManager.Instance.Play(_clip, _volume, pitch: pitch);
        }
    }
}
