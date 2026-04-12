using System.Collections.Generic;

using UnityEngine;

using RECO.Core;

namespace RECO.Character
{
    public class CharacterRegistry
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly Dictionary<CharacterType, ICharacterFacade> _characters = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public void Register(CharacterType characterType, ICharacterFacade facade)
        {
            if (characterType == CharacterType.None)
            {
                Debug.LogError("CharacterTypeがNoneです。");
                return;
            }

            // TryAddは「追加できたらtrue, キー被りならfalse」を返す
            if (!_characters.TryAdd(characterType, facade))
            {
                Debug.LogError($"CharacteType: {characterType} は既に登録されています。");
            }
        }

        public void Unregister(CharacterType characterType)
        {
            if (characterType == CharacterType.None)
            {
                Debug.LogError("CharacterTypeがNoneです。");
                return;
            }

            // Removeは「削除できたらtrue, なかったらfalse」を返す
            if (!_characters.Remove(characterType))
            {
                Debug.LogError($"CharacterType: {characterType} は登録されていないため解除できません。");
            }
        }

        public ICharacterFacade Get(CharacterType characterType)
        {
            if (characterType == CharacterType.None)
            {
                Debug.LogError("CharacterTypeがNoneです。");
                return null;
            }

            if (_characters.TryGetValue(characterType, out var facade))
            {
                return facade;
            }

            Debug.LogError($"CharacterType: {characterType} が見つかりません。");
            return null;
        }
    }
}
