namespace RECO.Character
{
    public interface ICharacterMovementSettings
    {
        float MoveSpeed { get; }
        UnityEngine.Vector2 DefaultDirection { get; }
    }
}
