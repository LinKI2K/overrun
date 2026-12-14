using System;
using System.IO;
using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 局外存档数据。只存跨局有意义的进度，不存对局内临时状态。
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int schemaVersion = SaveService.CurrentVersion;

        public int runs;
        public int totalKills;
        public int totalSeconds;

        public int bestWave;
        public int bestKills;
        public float bestSeconds;

        public string bestRating = CardRarity.C.ToString();
        public string lastPlayedUtc = "";

        public static SaveData CreateDefault()
        {
            return new SaveData();
        }
    }

    /// <summary>
    /// 存档读写：JSON + schemaVersion，读失败给默认值，写入先落临时文件再替换，避免写坏主档。
    /// </summary>
    public static class SaveService
    {
        public const int CurrentVersion = 1;

        const string FileName = "overrun_save.json";
        const string TempSuffix = ".tmp";
        const string BackupSuffix = ".bak";

        public static string FilePath
        {
            get { return Path.Combine(Application.persistentDataPath, FileName); }
        }

        public static SaveData Load()
        {
            try
            {
                if (!File.Exists(FilePath))
                    return SaveData.CreateDefault();

                var json = File.ReadAllText(FilePath);
                var data = JsonUtility.FromJson<SaveData>(json);
                if (data == null)
                    throw new InvalidOperationException("empty json");

                if (data.schemaVersion > CurrentVersion)
                    throw new InvalidOperationException("future schema " + data.schemaVersion);

                return Migrate(data);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Overrun] 存档读取失败：" + e.Message);
                return SaveData.CreateDefault();
            }
        }

        public static void RecordRun(int wave, float seconds, int kills, string rating)
        {
            var data = Load();

            data.runs++;
            data.totalKills += Mathf.Max(0, kills);
            data.totalSeconds += Mathf.Max(0, Mathf.FloorToInt(seconds));

            data.bestWave = Mathf.Max(data.bestWave, Mathf.Max(1, wave));
            data.bestSeconds = Mathf.Max(data.bestSeconds, Mathf.Max(0f, seconds));
            data.bestKills = Mathf.Max(data.bestKills, Mathf.Max(0, kills));
            data.bestRating = HigherRating(rating, data.bestRating);
            data.lastPlayedUtc = DateTime.UtcNow.ToString("o");
            data.schemaVersion = CurrentVersion;

            Save(data);
        }

        public static void Save(SaveData data)
        {
            if (data == null) return;

            try
            {
                var json = JsonUtility.ToJson(data, true);
                var tempPath = FilePath + TempSuffix;
                var backupPath = FilePath + BackupSuffix;

                File.WriteAllText(tempPath, json);

                if (File.Exists(FilePath))
                    File.Replace(tempPath, FilePath, backupPath, true);
                else
                    File.Move(tempPath, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Overrun] 存档写入失败：" + e.Message);
            }
        }

        static SaveData Migrate(SaveData data)
        {
            if (data == null)
                data = SaveData.CreateDefault();

            if (data.schemaVersion < 1)
                data.schemaVersion = CurrentVersion;

            if (string.IsNullOrEmpty(data.bestRating))
                data.bestRating = CardRarity.C.ToString();

            return data;
        }

        static string HigherRating(string current, string previous)
        {
            CardRarity currentRarity;
            CardRarity previousRarity;

            if (!Enum.TryParse(current, out currentRarity))
                return previous;

            if (!Enum.TryParse(previous, out previousRarity))
                return currentRarity.ToString();

            return currentRarity >= previousRarity ? current : previous;
        }
    }
}
