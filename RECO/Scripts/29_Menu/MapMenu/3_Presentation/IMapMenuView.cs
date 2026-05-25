using R3;
using RECO.Core;

namespace RECO.Menu
{
    public interface IMapMenuView
    {
        // ユーザーがワープを要求したことを伝えるストリーム
        Observable<LocationType> OnRequestFastTravel { get; }

        // Presenterから「エラーを出して」と命令される口
        void ShowToast(string message);
    }
}