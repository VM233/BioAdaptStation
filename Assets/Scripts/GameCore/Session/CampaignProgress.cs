using System;
using BioAdaptStation.Domain;
using UnityEngine;

namespace BioAdaptStation.Runtime
{
    public sealed class CampaignProgress : MonoBehaviour
    {
        [SerializeField] string saveKey = "BioAdaptStation.Campaign.v1";
        [SerializeField] GameController game;
        bool activeRun;

        [Serializable] sealed class Exchange
        {
            public int fromRow;
            public int fromColumn;
            public int toRow;
            public int toColumn;
            public Exchange(SwapCommand command)
            {
                fromRow = command.From.Row; fromColumn = command.From.Column;
                toRow = command.To.Row; toColumn = command.To.Column;
            }
            public SwapCommand Command => new SwapCommand(new CellPosition(fromRow, fromColumn), new CellPosition(toRow, toColumn));
        }
        [Serializable] sealed class SaveData
        {
            public int version = 1;
            public int level;
            public int seed;
            public Exchange[] exchanges;
        }

        public bool CanResume => activeRun || ReadSave() != null;
        public void Configure(GameController controller, string storageKey = null)
        {
            game = controller;
            if (!string.IsNullOrWhiteSpace(storageKey)) saveKey = storageKey;
        }
        void OnEnable()
        {
            if (!Application.isPlaying) return;
            game.SnapshotChanged += OnSnapshot;
            game.TurnResolved += OnTurn;
        }
        void OnDisable()
        {
            if (game == null) return;
            if (Application.isPlaying) Save();
            game.SnapshotChanged -= OnSnapshot;
            game.TurnResolved -= OnTurn;
        }
        void OnApplicationPause(bool paused) { if (paused) Save(); }
        void OnApplicationQuit() { Save(); }
        void OnSnapshot(SessionSnapshot snapshot) { if (snapshot.Moves == 0) Save(); }
        void OnTurn(TurnResolution resolution) { Save(); }

        public void Clear()
        {
            activeRun = false; PlayerPrefs.DeleteKey(saveKey); PlayerPrefs.Save();
        }
        public void Begin()
        {
            activeRun = true; Save();
        }
        public bool Resume()
        {
            if (activeRun && game.Snapshot != null) return true;
            var data = ReadSave();
            if (data == null) return false;
            var commands = new SwapCommand[data.exchanges.Length];
            for (int i = 0; i < commands.Length; i++) commands[i] = data.exchanges[i].Command;
            try { game.RestoreLevel(data.level, data.seed, commands); }
            catch (ArgumentException) { Clear(); return false; }
            activeRun = true; return true;
        }
        public void Save()
        {
            if (!activeRun || game == null) return;
            var snapshot = game.CommittedSnapshot;
            if (snapshot == null) return;
            var commands = game.AcceptedSwaps;
            var exchanges = new Exchange[commands.Count];
            for (int i = 0; i < exchanges.Length; i++) exchanges[i] = new Exchange(commands[i]);
            var data = new SaveData { level = snapshot.LevelNumber, seed = game.SessionSeed, exchanges = exchanges };
            PlayerPrefs.SetString(saveKey, JsonUtility.ToJson(data)); PlayerPrefs.Save();
        }
        SaveData ReadSave()
        {
            if (!PlayerPrefs.HasKey(saveKey)) return null;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(saveKey));
                if (data == null || data.version != 1 || data.level < 1 || data.level > game.LevelCount || data.exchanges == null || data.exchanges.Length > 1000) return null;
                foreach (var exchange in data.exchanges) if (exchange == null) return null;
                return data;
            }
            catch (ArgumentException) { return null; }
        }
    }
}
