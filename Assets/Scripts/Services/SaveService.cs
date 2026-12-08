using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MemoryShop.Services
{
    [Serializable] public sealed class LevelStat
    {
        public int id;
        public float bestSeconds;
        public int bestPlacements;
        public int fewestHints = -1;
        public int clears;
    }

    [Serializable] public sealed class QuestState
    {
        public string id;
        public int progress;
        public bool claimed;
    }

    [Serializable] public sealed class ProgressData
    {
        public int version = 1;
        public List<int> completed = new List<int>();
        public float soundVolume = .65f;
        public float musicVolume = .4f;
        public float sfxVolume = 1f; // Effects channel (game sounds), under the master Sound slider
        public float uiVolume = 1f;  // Buttons channel (click, tick, back, page), under the master Sound slider
        public bool reducedMotion;
        public bool vibration = true;
        public bool analyticsConsent; // old opt-in flag (unused by GckGameApp)
        public bool analyticsOptOut;  // true = send no analytics (Firebase). Default: analytics on.
        public bool tutorialSeen;
        public bool welcomed;
        public int coins = 100; // new saves only (DemoLevels.StartingCoins); old saves keep their coins
        public bool ownsThread;
        public bool threadEquipped;
        public bool firstStitchClaimed;
        // Shop / cosmetics
        public List<string> ownedItems = new List<string>();
        public string palette = "classic";
        // Records and lifetime counters (achievements, profile)
        public List<LevelStat> stats = new List<LevelStat>();
        public List<string> achievementsClaimed = new List<string>();
        public int totalPlacements, paintedPieces, seamsUsed, checksUsed, hintsUsed, pureClears, cleanClears, totalClears;
        public float playSeconds, fastestClear;
        // Daily quests
        public string questDay = "";
        public List<QuestState> quests = new List<QuestState>();
        // Candy Quilt extras: login gifts, outfits worn ("tab:index")
        public int loginDay;
        public string loginClaimDay = "";
        public List<string> worn = new List<string>();
        // Awards v3 stats (new fields: old saves load them as 0 / "")
        public int coinsSpent, bestCoins, maxColoursInOrder, perfectClears, nightClears, loginStreak, bestLoginStreak;
        public string lastLoginDay = "";
        // Hints: free hints used per map chapter (index = chapter). Missing entries count as 0, so old saves load.
        public List<int> chapterHintsUsed = new List<int>();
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
            Data.musicVolume = Mathf.Clamp01(Data.musicVolume);
            Data.sfxVolume = Mathf.Clamp01(Data.sfxVolume);
            Data.uiVolume = Mathf.Clamp01(Data.uiVolume);
            Data.coins = Math.Max(0, Data.coins);
            Data.ownedItems = Data.ownedItems ?? new List<string>();
            Data.stats = Data.stats ?? new List<LevelStat>();
            Data.achievementsClaimed = Data.achievementsClaimed ?? new List<string>();
            Data.quests = Data.quests ?? new List<QuestState>();
            Data.worn = Data.worn ?? new List<string>();
            Data.chapterHintsUsed = Data.chapterHintsUsed ?? new List<int>();
            if (Data.loginClaimDay == null) Data.loginClaimDay = "";
            if (Data.lastLoginDay == null) Data.lastLoginDay = "";
            if (string.IsNullOrEmpty(Data.palette)) Data.palette = "classic";
            if (Data.questDay == null) Data.questDay = "";
        }
        private ProgressData Read(string file)
        {
            try { if (!File.Exists(file)) return null; var data = JsonUtility.FromJson<ProgressData>(File.ReadAllText(file)); return data != null && data.version == 1 ? data : null; }
            catch (Exception e) { Debug.LogWarning("Could not read progress: " + e.Message); return null; }
        }
        public bool IsUnlocked(int number) => number == 1 || Data.completed.Contains(number - 1);
        public bool Complete(int number) { if (!Data.completed.Contains(number)) Data.completed.Add(number); return Save(); }
        /// <summary>Coin flows for analytics (item or source, amount). Raised only after a successful save.</summary>
        public event Action<string, int> CoinsSpent, CoinsEarned;

        public bool CompleteWithReward(int number, int reward, out bool firstCompletion)
        {
            if (number < 1 || reward < 0) throw new ArgumentOutOfRangeException();
            firstCompletion = !Data.completed.Contains(number);
            if (!firstCompletion) return Save();
            if (reward > int.MaxValue - Data.coins) { LastError = "Coin total exceeds the storage limit."; firstCompletion = false; return false; }
            Data.completed.Add(number); Data.coins += reward;
            if (Save()) { if (reward > 0) CoinsEarned?.Invoke("level_clear", reward); return true; }
            Data.completed.Remove(number); Data.coins -= reward; return false;
        }
        public bool PurchaseThread(int price)
        {
            if (price < 0 || Data.ownsThread || Data.coins < price) return false;
            Data.coins -= price; Data.ownsThread = true; Data.coinsSpent += price;
            if (Save()) { CoinsSpent?.Invoke("thread", price); return true; }
            Data.coins += price; Data.ownsThread = false; Data.coinsSpent -= price; return false;
        }
        /// <summary>Buys a cosmetic item by id. Atomic: coins are restored when the save fails.</summary>
        public bool PurchaseItem(string id, int price)
        {
            if (price < 0 || string.IsNullOrEmpty(id) || Data.ownedItems.Contains(id) || Data.coins < price) return false;
            Data.coins -= price; Data.ownedItems.Add(id); Data.coinsSpent += price;
            if (Save()) { CoinsSpent?.Invoke(id, price); return true; }
            Data.coins += price; Data.ownedItems.Remove(id); Data.coinsSpent -= price; return false;
        }
        /// <summary>Adds coins as one saved transaction (quests, achievements).</summary>
        public bool Grant(int coins, Action mark, Action unmark)
        {
            if (coins < 0 || coins > int.MaxValue - Data.coins) return false;
            Data.coins += coins; mark?.Invoke();
            if (Save()) { if (coins > 0) CoinsEarned?.Invoke("reward", coins); return true; }
            Data.coins -= coins; unmark?.Invoke(); return false;
        }
        /// <summary>Free hints already used in this map chapter.</summary>
        public int FreeHintsUsed(int chapter) => chapter >= 0 && chapter < Data.chapterHintsUsed.Count ? Data.chapterHintsUsed[chapter] : 0;

        /// <summary>
        /// Pays for one hint as one saved transaction: a free hint while this chapter has some left, otherwise
        /// <paramref name="price"/> coins. Returns false (nothing changed) when coins are short or the save fails.
        /// </summary>
        public bool UseHint(int chapter, int freePerChapter, int price, out bool paidCoins)
        {
            paidCoins = false;
            if (chapter < 0 || price < 0) return false;
            if (FreeHintsUsed(chapter) < freePerChapter)
            {
                while (Data.chapterHintsUsed.Count <= chapter) Data.chapterHintsUsed.Add(0);
                Data.chapterHintsUsed[chapter]++;
                if (Save()) return true;
                Data.chapterHintsUsed[chapter]--; return false;
            }
            if (Data.coins < price) return false;
            Data.coins -= price; Data.coinsSpent += price;
            if (Save()) { paidCoins = true; CoinsSpent?.Invoke("hint", price); return true; }
            Data.coins += price; Data.coinsSpent -= price; return false;
        }

        public LevelStat Stat(int id) => Data.stats.FirstOrDefault(s => s.id == id);
        /// <summary>The default save file (the game's own one, under Application.persistentDataPath).</summary>
        public static string DefaultPath => Path.Combine(Application.persistentDataPath, "memory-shop-v1.json");

        /// <summary>Deletes the save file and its .bak / .tmp copies (runtime data only, never project files).</summary>
        public static bool DeleteSaveFiles(string file = null)
        {
            file = file ?? DefaultPath; bool ok = true;
            foreach (var p in new[] { file, file + ".bak", file + ".tmp" })
            {
                try { if (File.Exists(p)) File.Delete(p); }
                catch (Exception e) { ok = false; Debug.LogWarning("Could not delete " + p + ": " + e.Message); }
            }
            return ok;
        }

        /// <summary>Start over as a brand-new player: delete this save's files and begin from fresh data.</summary>
        public bool ResetAll()
        {
            bool ok = DeleteSaveFiles(path);
            Data = new ProgressData();
            LastError = ok ? null : "Some save files could not be deleted.";
            return ok;
        }

        public bool Save()
        {
            if (Data.coins > Data.bestCoins) Data.bestCoins = Data.coins; // "Big Saver": the most coins ever held at once
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path + ".tmp", JsonUtility.ToJson(Data, true));
                if (File.Exists(path)) File.Replace(path + ".tmp", path, path + ".bak");
                else File.Move(path + ".tmp", path);
                LastError = null; return true;
            }
            catch (Exception e) { LastError = e.Message; Debug.LogWarning("Could not save progress: " + e.Message); return false; }
        }
    }
}
