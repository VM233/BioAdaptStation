using BioAdaptStation.Domain;
using UnityEngine;

namespace BioAdaptStation.Content
{
    [CreateAssetMenu(menuName = "Bio Adapt Station/Level")]
    public sealed class LevelAsset : ScriptableObject
    {
        [SerializeField] int number = 1;
        [SerializeField] string title;
        [SerializeField, TextArea] string intro;
        [SerializeField] string[] mask;
        [SerializeField] string[] board;
        [SerializeField] bool influx;
        [SerializeField, Min(0)] int moveLimit;
        public int Number => number;
        public string Title => title;
        public string Intro => intro;
        public int MoveLimit => moveLimit;
        public LevelDefinition CreateDefinition() => new LevelDefinition(number, title, intro, mask, board, influx, moveLimit);
        public void Configure(int levelNumber, string levelTitle, string levelIntro, string[] activeRows, string[] pieceRows, bool hasInflux, int actionLimit = 0)
        {
            new LevelDefinition(levelNumber, levelTitle, levelIntro, activeRows, pieceRows, hasInflux, actionLimit);
            number = levelNumber; title = levelTitle; intro = levelIntro;
            mask = (string[])activeRows.Clone(); board = (string[])pieceRows.Clone(); influx = hasInflux; moveLimit = actionLimit;
        }
    }
}
