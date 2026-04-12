using MessagePipe;
using RECO.Core;
using RECO.Input;
using VContainer;
using VContainer.Unity;

namespace RECO.ProjectApp
{
    public class ProjectLifetimeScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            // ==========================================
            // Input基盤
            // ==========================================
            builder.Register<GameInput>(Lifetime.Singleton);
            builder.Register<GameInputModel>(Lifetime.Singleton)
                .As<IInputModeController>()
                .As<IInputModeProvider>();

            // ==========================================
            // MessagePipe
            // ==========================================
            var options = builder.RegisterMessagePipe();

            builder.RegisterMessageBroker<InteractInputEvent>(options);
            builder.RegisterMessageBroker<AdvanceInputEvent>(options);
            builder.RegisterMessageBroker<ToggleMenuInputEvent>(options);
            builder.RegisterMessageBroker<PlayerWarpEvent>(options);
        }
    }
}