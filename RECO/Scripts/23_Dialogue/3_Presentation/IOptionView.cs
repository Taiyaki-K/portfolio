using System;

using RECO.Core;

namespace RECO.Dialogue
{
    public interface IOptionView
    {
        void ShowOptions(Yarn.Unity.DialogueOption[] options, Action<int> onSelect);
        void Clear();
    }
}
