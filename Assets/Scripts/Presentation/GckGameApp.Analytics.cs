using System.Collections.Generic;
using System.Linq;
using MemoryShop.Data;
using MemoryShop.Services;
using UnityEngine;

namespace MemoryShop.Presentation
{
    /// <summary>
    /// Firebase Analytics events for Dear Threads (names are what you see in the Firebase console):
    ///   game_open, level_start, level_complete, level_quit, hint_use, undo_use, redo_use, show_granny, fill_use,
    ///   tutorial_step, tutorial_complete, tutorial_skip, chapter_unlock, feature_unlock,
    ///   earn_virtual_currency, spend_virtual_currency.
    /// Firebase also records first_open, session_start, user_engagement and screen_view by itself.
    /// </summary>
    public sealed partial class GckGameApp
    {
        int analyticsLevel = -1;                       // order started and not yet finished or left
        HashSet<int> chaptersOpenAtStart = new HashSet<int>();
        bool lastHintPaid;
        readonly HashSet<int> tutorialEndLogged = new HashSet<int>();

        void StartAnalytics()
        {
#if MEMORYSHOP_FIREBASE
            gameObject.AddComponent<FirebaseAnalyticsBridge>().Initialize(analytics);
#endif
            save.CoinsSpent += (item, amount) => analytics.Log("spend_virtual_currency", ("virtual_currency_name", "coins"), ("item_name", item), ("value", amount));
            save.CoinsEarned += (source, amount) => analytics.Log("earn_virtual_currency", ("virtual_currency_name", "coins"), ("source", source), ("value", amount));
            var d = save.Data;
            analytics.SetUserProperty("levels_done", d.completed.Count.ToString());
            analytics.Log("game_open", ("levels_done", d.completed.Count), ("coins", d.coins), ("login_streak", d.loginStreak), ("returning_player", d.totalClears > 0));
        }

        HashSet<int> OpenChapters()
        {
            var open = new HashSet<int>();
            var chapters = DemoLevels.Chapters;
            for (int c = 0; c < chapters.Length; c++)
                if (chapters[c].Any(id => DemoLevels.Unlocked(id, save.Data.completed))) open.Add(c);
            return open;
        }

        /// <summary>The parameters every level event carries, plus the extra ones given.</summary>
        (string, object)[] LevelParams(params (string, object)[] extra)
        {
            var list = new List<(string, object)>
            {
                ("level_number", level.id),
                ("level_name", "L" + level.id.ToString("00") + " " + level.name),
                ("chapter", DemoLevels.ChapterOf(level.id) + 1),
                ("difficulty", level.difficulty),
                ("bonus", level.optional),
            };
            list.AddRange(extra);
            return list.ToArray();
        }

        void AnalyticsLevelStart()
        {
            analyticsLevel = level.id;
            tutorialEndLogged.Remove(level.id); // a replayed lesson is counted again
            chaptersOpenAtStart = OpenChapters();
            analytics.Log("level_start", LevelParams(("replay", save.Data.completed.Contains(level.id))));
        }

        void AnalyticsLevelComplete()
        {
            if (level == null || board == null) return;
            var s = board;
            analytics.Log("level_complete", LevelParams(
                ("seconds", Mathf.RoundToInt(lastSeconds)),
                ("strokes", lastPlacements),
                ("undos", s.Undos),
                ("hints", s.HintsUsed),
                ("checks", s.Checks),
                ("perfect", s.HintsUsed == 0 && s.Undos == 0),
                ("first_clear", firstReward),
                ("new_record", newRecord)));
            foreach (int c in OpenChapters().Where(c => !chaptersOpenAtStart.Contains(c)))
                analytics.Log("chapter_unlock", ("chapter", c + 1), ("chapter_name", c < DemoLevels.ChapterNames.Length ? DemoLevels.ChapterNames[c] : "Chapter " + (c + 1)), ("after_level", level.id));
            analytics.SetUserProperty("levels_done", save.Data.completed.Count.ToString());
            analyticsLevel = -1;
        }

        /// <summary>The player leaves an unfinished order (menu, restart, another order). The game has no "lose" state,
        /// so this is the "fail/quit" event of the funnel.</summary>
        void AnalyticsLevelLeft(string reason)
        {
            if (analyticsLevel < 0 || level == null || board == null || won || level.id != analyticsLevel) { analyticsLevel = -1; return; }
            var r = board.Validate();
            analytics.Log("level_quit", LevelParams(
                ("reason", reason),
                ("seconds", Mathf.RoundToInt(board.Elapsed)),
                ("strokes", board.State.pieces.Count),
                ("progress_pct", r.total > 0 ? r.filled * 100 / r.total : 0),
                ("undos", board.Undos),
                ("hints", board.HintsUsed)));
            analyticsLevel = -1;
        }

        /// <summary>Puzzle-table actions forwarded by PuzzleView through IPuzzleHost.Track. Strokes ("paint") are
        /// counted in level_complete instead of being sent one by one.</summary>
        void AnalyticsGameplay(string eventName, string action, int value)
        {
            if (level == null || board == null) return;
            switch (eventName)
            {
                case "hint_used": analytics.Log("hint_use", LevelParams(("hint_number", board.HintsUsed), ("paid", lastHintPaid))); break;
                case "undo": analytics.Log("undo_use", LevelParams(("undo_number", value))); break;
                case "redo": analytics.Log("redo_use", LevelParams()); break;
                case "check": analytics.Log("show_granny", LevelParams(("check_number", board.Checks))); break;
                case "fill": analytics.Log("fill_use", LevelParams()); break;
                case "tutorial_step":
                    analytics.Log("tutorial_step", ("lesson", level.id), ("step", value), ("step_title", action)); break;
                case "tutorial_complete":
                case "tutorial_skip":
                    if (tutorialEndLogged.Add(level.id)) analytics.Log(eventName, ("lesson", level.id), ("step", value));
                    break;
            }
        }
    }
}
