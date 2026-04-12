using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine;

namespace RECO.Character
{
    /// <summary>
    /// 演出側からキャラクターを操作するための共通インターフェース
    /// </summary>
    public interface ICharacterFacade
    {
        void Walk(Vector2 direction);
        void Stop();
        void Warp(Vector2 position, Vector2 direction);
        void SetDirection(Vector2 direction);
        UniTask PlayActingAsync(string stateName, CancellationToken ct = default);
        void PlayActingFireAndForget(string stateName);
    }
}