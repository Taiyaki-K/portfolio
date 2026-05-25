using RECO.Core;

namespace RECO.Menu
{
    /// <summary>
    /// 「どこへ行きたいか」のお願い
    /// </summary>
    public readonly struct FastTravelRequest
    {
        public readonly LocationType Target;

        public FastTravelRequest(LocationType t) => Target = t;
    }

    /// <summary>
    /// 「その結果どうなったか」の返事
    /// </summary>
    public readonly struct FastTravelResponse
    {
        public readonly bool IsSuccess;
        public readonly string ErrorMessage;

        public FastTravelResponse(bool isSuccess, string error = "")
        {
            IsSuccess = isSuccess;
            ErrorMessage = error;
        }
    }
}
