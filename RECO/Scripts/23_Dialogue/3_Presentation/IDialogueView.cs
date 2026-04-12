using UnityEngine;

using R3;

using RECO.Core;

namespace RECO.Dialogue
{
    public interface IDialogueView
    {
        Observable<Unit> OnTypewriterComplete { get;}

        void ShowCharaName(string charaName);

        void ShowMessage(string message);

        void Skip();

        void SetVisible(bool isVisible);
    }
}
