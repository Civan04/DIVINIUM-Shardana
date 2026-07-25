using System;
using System.Collections.Generic;
using UnityEngine;

namespace DiviniumShardana.Combat
{
    [CreateAssetMenu(menuName = "DIVINIUM/Combat/Character Catalog", fileName = "CharacterCatalog")]
    public sealed class CharacterCatalog : ScriptableObject
    {
        [SerializeField] private List<CharacterDefinition> characters = new List<CharacterDefinition>();

        public IReadOnlyList<CharacterDefinition> Characters => characters;

        public CharacterDefinition Find(string characterId)
        {
            if (string.IsNullOrWhiteSpace(characterId))
            {
                return null;
            }

            for (int i = 0; i < characters.Count; i++)
            {
                CharacterDefinition character = characters[i];
                if (character != null &&
                    string.Equals(character.CharacterId, characterId, StringComparison.OrdinalIgnoreCase))
                {
                    return character;
                }
            }
            return null;
        }

        public void Configure(IReadOnlyList<CharacterDefinition> configuredCharacters)
        {
            characters = configuredCharacters != null
                ? new List<CharacterDefinition>(configuredCharacters)
                : new List<CharacterDefinition>();
        }

        public bool IsValid(out string error)
        {
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < characters.Count; i++)
            {
                CharacterDefinition character = characters[i];
                if (character == null || string.IsNullOrWhiteSpace(character.CharacterId))
                {
                    error = "Character catalog contains an empty definition.";
                    return false;
                }
                if (!ids.Add(character.CharacterId))
                {
                    error = "Duplicate character ID: " + character.CharacterId;
                    return false;
                }
            }

            error = string.Empty;
            return true;
        }
    }
}
