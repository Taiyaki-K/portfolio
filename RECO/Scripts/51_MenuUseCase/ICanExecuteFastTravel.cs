namespace RECO.MenuUseCase
{
    /// <summary>
    /// FastTravelが可能かどうかを判定するDIP用インターフェース
    /// 実装は60_GameState層に置かれます。
    /// </summary>
    public interface ICanExecuteFastTravel
    {
        bool CanFastTravel();
    }
}
