using System;
using System.Collections.Generic;
using BioAdaptStation.Domain;
using UnityEngine;

namespace BioAdaptStation.Content
{
    [CreateAssetMenu(menuName = "Bio Adapt Station/Level Catalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        [SerializeField] LevelAsset[] levels;
        [SerializeField, Min(1)] int squidInterval = 2;
        [SerializeField, Min(1)] int sporeInterval = 3;
        [SerializeField, Min(1)] int influxInterval = 4;
        [SerializeField, Min(1)] int previewRows = 5;
        [SerializeField, Min(0)] int childGraceSteps = 3;
        [SerializeField, Range(0, 1)] float factorChance = .18f;
        [SerializeField, Range(0, 1)] float squidChance = .10f;
        [SerializeField, Range(0, 1)] float familyChance = .10f;
        public int Count => levels == null ? 0 : levels.Length;
        public IReadOnlyList<LevelAsset> Levels => Array.AsReadOnly(levels ?? Array.Empty<LevelAsset>());
        public LevelAsset GetLevel(int number)
        {
            if (number < 1 || number > Count || levels[number - 1] == null) throw new ArgumentOutOfRangeException(nameof(number));
            return levels[number - 1];
        }
        public RuleSettings CreateRules() => new RuleSettings(squidInterval, sporeInterval, influxInterval, previewRows, childGraceSteps, factorChance, squidChance, familyChance);
        public void Configure(LevelAsset[] assets) { levels = (LevelAsset[])assets.Clone(); }
    }
}
