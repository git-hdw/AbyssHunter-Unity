using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace AbyssHunter.Save
{
    // Local progress only: never contains email, password or authentication tickets.
    public sealed class AccountProgress
    {
        [Serializable] public sealed class Entry { public string levelId; public bool completed; public float bestSeconds; }
        [Serializable] private sealed class Data
        {
            public int version = 3;
            public List<Entry> levels = new();
            public int bankedShards, vitalityRank, rekindleRank;
        }
        public const int MaximumVitalityRank = 3;
        public const int VitalityPerRank = 10;
        public const int MaximumRekindleRank = 2;
        public int BankedShards => data.bankedShards;
        public int VitalityRank => data.vitalityRank;
        public int VitalityCost => Cost(data.vitalityRank);
        public int RekindleRank => data.rekindleRank;
        public int RekindleCost => Cost(data.rekindleRank);
        private static int Cost(int rank) => 2 * (rank + 1);
        private Data data = new();
        private readonly string path;
        public string Notice { get; private set; }
        public AccountProgress(string directory, string titleId, string playerId)
        {
            if (string.IsNullOrWhiteSpace(titleId) || string.IsNullOrWhiteSpace(playerId)) throw new ArgumentException("Missing account identity");
            using var hash = SHA256.Create();
            string key = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(titleId + ":" + playerId))).Replace("-", "");
            path = Path.Combine(directory, key + ".json");
            Load();
        }
        public bool Completed(string id) => data.levels.Exists(e => e.levelId == id && e.completed);
        public float BestSeconds(string id) => data.levels.Find(e => e.levelId == id && e.completed)?.bestSeconds ?? 0;
        private static Data Read(string file)
        {
            string json = File.ReadAllText(file);
            if (!json.TrimStart().StartsWith("{") || !json.Contains("\"version\"") || !json.Contains("\"levels\"")) throw new InvalidDataException();
            var value = JsonUtility.FromJson<Data>(json);
            if (value == null || value.levels == null) throw new InvalidDataException();
            if (value.version > 3) throw new NotSupportedException();
            if (value.version == 1)
            {
                value.version = 2;
                value.bankedShards = 0;
                value.vitalityRank = 0;
            }
            if (value.version == 2)
            {
                value.rekindleRank = 0;
                value.version = 3;
            }
            if (value.version != 3 || value.bankedShards < 0 || value.vitalityRank < 0 || value.vitalityRank > MaximumVitalityRank ||
                value.rekindleRank < 0 || value.rekindleRank > MaximumRekindleRank)
                throw new InvalidDataException();
            var ids = new HashSet<string>();
            foreach (var e in value.levels)
                if (e == null || string.IsNullOrWhiteSpace(e.levelId) || !ids.Add(e.levelId) || float.IsNaN(e.bestSeconds) || float.IsInfinity(e.bestSeconds) || e.bestSeconds < 0) throw new InvalidDataException();
            return value;
        }
        private void Load()
        {
            if (!File.Exists(path)) return;
            try { data = Read(path); }
            catch (NotSupportedException) { Notice = "此档案需要更新版本的游戏。"; }
            catch (Exception)
            {
                try
                {
                    File.Copy(path, path + ".damaged-" + Guid.NewGuid().ToString("N"));
                    if (File.Exists(path + ".bak")) { data = Read(path + ".bak"); Notice = "档案损坏，已读取备份；原文件已保留。"; }
                    else Notice = "档案损坏，已恢复默认档案；原文件已保留。";
                }
                catch (Exception) { Notice = "档案无法读取，暂用默认档案；原文件保留，请检查磁盘权限。"; }
            }
        }
        public bool RecordCompletion(string levelId, float seconds, int carriedShards = 0)
        {
            if (string.IsNullOrWhiteSpace(levelId) || seconds < 0 || float.IsNaN(seconds) || float.IsInfinity(seconds) || carriedShards < 0) return false;
            return Save(next =>
            {
                var entry = next.levels.Find(e => e.levelId == levelId);
                if (entry == null) { entry = new Entry { levelId = levelId }; next.levels.Add(entry); }
                if (!entry.completed || seconds < entry.bestSeconds) entry.bestSeconds = seconds;
                entry.completed = true;
                next.bankedShards = checked(next.bankedShards + carriedShards);
                return true;
            }, $"已撤离，带回 {carriedShards} 枚碎片。");
        }
        public bool TrainVitality(int expectedRank)
        {
            return Save(next => BuyRank(next, ref next.vitalityRank, expectedRank, MaximumVitalityRank),
                $"体魄训练完成，生命上限提高 {VitalityPerRank} 点。");
        }
        public bool TrainRekindle(int expectedRank)
        {
            return Save(next => BuyRank(next, ref next.rekindleRank, expectedRank, MaximumRekindleRank),
                expectedRank == 0 ? "已习得回烬，迎击前按 F 可收回灯火。" : "回烬已精通，精准格挡也会缩短护焰冷却。");
        }
        private bool BuyRank(Data next, ref int rank, int expectedRank, int maximum)
        {
            if (rank != expectedRank) { Notice = "训练等级已经改变，请查看最新费用。"; return false; }
            if (rank >= maximum) { Notice = "已达到最高等级。"; return false; }
            int cost = Cost(rank);
            if (next.bankedShards < cost) { Notice = "营地碎片不足。"; return false; }
            next.bankedShards -= cost;
            rank++;
            return true;
        }
        private bool Save(Func<Data, bool> change, string message)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using var writer = File.Open(path + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
                var next = new Data();
                bool damaged = false;
                if (File.Exists(path))
                {
                    try { next = Read(path); }
                    catch (Exception e) when (e is InvalidDataException || e is ArgumentException)
                    {
                        damaged = true;
                        if (File.Exists(path + ".bak")) next = Read(path + ".bak");
                        else next = JsonUtility.FromJson<Data>(JsonUtility.ToJson(data));
                    }
                }
                if (!change(next)) { data = next; return false; }
                File.WriteAllText(path + ".tmp", JsonUtility.ToJson(next, true));
                if (File.Exists(path))
                {
                    string backup = damaged ? path + ".damaged-" + Guid.NewGuid().ToString("N") : path + ".bak";
                    File.Replace(path + ".tmp", path, backup);
                }
                else File.Move(path + ".tmp", path);
                data = next; Notice = message; return true;
            }
            catch (NotSupportedException) { Notice = "此档案需要更新版本的游戏。"; return false; }
            catch (Exception) { Notice = "档案保存失败，请检查磁盘空间、权限或其他游戏窗口。"; return false; }
        }
    }
}
