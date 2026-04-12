using VContainer;
using VContainer.Unity;

using RECO.Core;
using RECO.Input;

namespace RECO.MainGameApp
{
    public static class MainGameInputInstaller
    {
        public static void InstallMainGameInput(this IContainerBuilder builder)
        {
            // MainGame特有の入力監視ロジックだけを動かす（ProjectのGameInputを自動で利用）
            builder.RegisterEntryPoint<FieldInputLogic>(Lifetime.Singleton)
                .As<IMovementInput>();

            builder.RegisterEntryPoint<MessageInputLogic>(Lifetime.Singleton);
            builder.RegisterEntryPoint<GlobalInputLogic>(Lifetime.Singleton);
        }
    }
}
