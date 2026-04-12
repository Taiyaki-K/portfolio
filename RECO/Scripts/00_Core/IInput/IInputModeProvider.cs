using R3;

namespace RECO.Core
{
    public interface IInputModeProvider
    {
        ReadOnlyReactiveProperty<InputModeType> CurrentMode { get; }
    }
}
