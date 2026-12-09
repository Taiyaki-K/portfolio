using UnityEngine;
using UnityEngine.UI;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// <see cref="UiFeedback"/> の演出対象。演出が触るTransformと、その初期状態(スケール・回転・色)を保持する。
    /// 演出クラスは、初期状態を基準にして演出を組み立てる(途中でKillされても <see cref="ResetToBase"/> で元に戻せる)。
    /// </summary>
    public sealed class UiFeedbackTarget
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly Transform _transform;
        private readonly RectTransform _rectTransform;
        private readonly Graphic _graphic;
        private readonly Vector3 _baseScale;
        private readonly Quaternion _baseRotation;
        private readonly Color _baseColor;
        private Vector3 _basePosition;
        private bool _isPositionTracked;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary>演出をかけるTransform。</summary>
        public Transform Transform => _transform;

        /// <summary>対象に付いている<see cref="Graphic"/>(Image / TextMeshProUGUI等)。無ければnull。</summary>
        public Graphic Graphic => _graphic;

        /// <summary>初期状態のローカルスケール。</summary>
        public Vector3 BaseScale => _baseScale;

        /// <summary>初期状態のローカル回転。</summary>
        public Quaternion BaseRotation => _baseRotation;

        /// <summary>初期状態の色。<see cref="Graphic"/> が無い場合は白。</summary>
        public Color BaseColor => _baseColor;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>
        /// 対象のTransformを受け取り、その時点のスケール・回転・色を初期状態として記録する。
        /// </summary>
        public UiFeedbackTarget(Transform transform)
        {
            _transform = transform;
            _rectTransform = transform as RectTransform;
            _graphic = transform.GetComponent<Graphic>();
            _baseScale = transform.localScale;
            _baseRotation = transform.localRotation;
            _baseColor = _graphic != null ? _graphic.color : Color.white;
        }

        /// <summary>
        /// 位置を動かす演出が、初期位置を記録するために呼ぶ。最初に呼ばれた時点の位置を初期位置として記録し、返す(2回目以降は記録済みの値を返す)。
        /// 記録後は <see cref="ResetToBase"/> が位置も初期位置へ戻す。位置を動かす演出が1つも無い対象では位置に触れないので、
        /// レイアウトグループ配下のUIでも、位置を動かす演出さえ使わなければ、レイアウトと競合しない。
        /// </summary>
        public Vector3 TrackPosition()
        {
            if (!_isPositionTracked)
            {
                _basePosition = GetPosition();
                _isPositionTracked = true;
            }

            return _basePosition;
        }

        /// <summary>位置を設定する。RectTransformならアンカー基準の位置(anchoredPosition3D)、それ以外はローカル位置。</summary>
        public void SetPosition(Vector3 position)
        {
            if (_rectTransform != null)
            {
                _rectTransform.anchoredPosition3D = position;
            }
            else
            {
                _transform.localPosition = position;
            }
        }

        /// <summary>位置を <paramref name="position"/> へ動かすTweenを作る(<see cref="SetPosition"/> と同じ座標系)。</summary>
        public Tween MoveTo(Vector3 position, float duration)
        {
            return _rectTransform != null
                ? _rectTransform.DOAnchorPos3D(position, duration)
                : _transform.DOLocalMove(position, duration);
        }

        /// <summary>スケール・回転・色(位置を動かす演出を使っていれば位置も)を、記録した初期状態へ戻す。対象が既に破棄されている場合(シーン終了時など)は何もしない。</summary>
        public void ResetToBase()
        {
            if (_transform == null) return;

            _transform.localScale = _baseScale;
            _transform.localRotation = _baseRotation;

            if (_isPositionTracked)
            {
                SetPosition(_basePosition);
            }

            if (_graphic != null)
            {
                _graphic.color = _baseColor;
            }
        }

        private Vector3 GetPosition()
        {
            return _rectTransform != null ? _rectTransform.anchoredPosition3D : _transform.localPosition;
        }
    }
}
