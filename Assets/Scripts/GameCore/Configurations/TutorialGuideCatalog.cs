using System;
using System.Collections.Generic;
using UnityEngine;

namespace BioAdaptStation.Content
{
    public enum TutorialTopic { Movement, Exchange, Squid, Family, Spore, Adaptation, Influx, Mission }

    [Serializable]
    public sealed class LevelTutorialGuide
    {
        [SerializeField] int level;
        [SerializeField] TutorialTopic[] topics;
        public int Level => level;
        public IReadOnlyList<TutorialTopic> Topics => Array.AsReadOnly(topics);
        public LevelTutorialGuide(int number, params TutorialTopic[] pages) { level = number; topics = (TutorialTopic[])pages.Clone(); }
    }

    [CreateAssetMenu(menuName = "Bio Adapt Station/Tutorial Guides")]
    public sealed class TutorialGuideCatalog : ScriptableObject
    {
        [SerializeField] LevelTutorialGuide[] guides = Array.Empty<LevelTutorialGuide>();
        public IReadOnlyList<TutorialTopic> GetTopics(int level)
        {
            foreach (var guide in guides) if (guide.Level == level) return guide.Topics;
            return Array.Empty<TutorialTopic>();
        }
        public void Configure(LevelTutorialGuide[] entries) { guides = (LevelTutorialGuide[])entries.Clone(); }
    }
}
