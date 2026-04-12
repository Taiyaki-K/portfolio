// MainTextではなくTextWindowにアタッチする

using UnityEngine;

using Febucci.TextAnimatorCore;
using Febucci.TextAnimatorForUnity;
using R3;
using TMPro;

using RECO.Core;

namespace RECO.Dialogue
{
    public class DialogueView : MonoBehaviour, IDialogueView
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField] private TextMeshProUGUI _charaNameText;
        [SerializeField] private TypewriterComponent _typewriter;

        private Subject<Unit> _onTypewriterComplete;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public Observable<Unit> OnTypewriterComplete => _onTypewriterComplete;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            _onTypewriterComplete = new Subject<Unit>()
                .AddTo(this);
        }

        private void Start()
        {
            // TextAnimatorのイベント(onTextShowed)が発火したら、Subjectに流す
            _typewriter.onTextShowed.AsObservable()
                .Subscribe(_ => _onTypewriterComplete.OnNext(Unit.Default))
                .AddTo(this);
        }

        public void ShowCharaName(string charaName)
        {
            _charaNameText.text = charaName;
        }

        public void ShowMessage(string message)
        {
            _typewriter.ShowText(message);
        }

        public void Skip()
        {
            _typewriter.SkipTypewriter();
        }

        public void SetVisible(bool isVisible)
        {
            gameObject.SetActive(isVisible);
        }
    }
}
