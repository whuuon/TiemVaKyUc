using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MemoryShop.Services
{
    [Serializable] public sealed class ProgressData
    {
        public int version = 1;
        public List<int> completed = new List<int>();
        public float soundVolume = .65f;
        public bool reducedMotion;
        public bool analyticsConsent;
        public bool tutorialSeen;
        public int coins = 250;
        public bool ownsThread;
    }
    public sealed class SaveService
    {
        public ProgressData Data { get; private set; }
        public string LastError { get; private set; }
        private readonly string path;
        public SaveService(string directory = null)
        {
            path = Path.Combine(directory ?? Application.persistentDataPath, "memory-shop-v1.json");
            Data = Read(path) ?? Read(path + ".bak") ?? new ProgressData();
            Data.completed = Data.completed?.Where(n => n > 0).Distinct().ToList() ?? new List<int>();
            Data.soundVolume = Mathf.Clamp01(Data.soundVolume);
        }
        private ProgressData Read(string file)
        {
            try { if (!File.Exists(file)) return null; var data = JsonUtility.FromJson<ProgressData>(File.ReadAllText(file)); return data != null && data.version == 1 ? data : null; }
            catch (Exception e) { Debug.LogWarning("Không đọc được tiến trình: " + e.Message); return null; }
        }
        public bool IsUnlocked(int number) => number == 1 || Data.completed.Contains(number - 1);
        public bool Complete(int number) { if (!Data.completed.Contains(number)) Data.completed.Add(number); return Save(); }
        public bool Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path + ".tmp", JsonUtility.ToJson(Data, true));
                if (File.Exists(path)) File.Replace(path + ".tmp", path, path + ".bak");
                else File.Move(path + ".tmp", path);
                LastError = null; return true;
            }
            catch (Exception e) { LastError = e.Message; Debug.LogWarning("Không lưu được tiến trình: " + e.Message); return false; }
        }
    }
}
