using System;
using System.IO;
using MemoryShop.Data;
using MemoryShop.Core;
using MemoryShop.Services;
using UnityEngine;
public static class FlowChecks
{
    static int checks;
    static void Check(bool valid,string why){checks++;if(!valid)throw new Exception(why);}
    public static int Main()
    {
        string dir=Path.Combine(".validation","flow-"+Guid.NewGuid().ToString("N"));
        var save=new SaveService(dir);var levels=BuiltinLevels.Create();
        Check(save.IsUnlocked(1)&&!save.IsUnlocked(2),"new player unlocks only first order");
        int wallet=save.Data.coins;
        foreach(var level in levels)
        {
            Check(save.IsUnlocked(level.number),"next order unlock");
            var board=new BoardModel(level);var solved=PuzzleSolver.Solve(level,null,500000,5000);
            Check(solved.status==SolveStatus.Solved,"order has solution");
            foreach(var p in solved.solution)Check(board.TryPlace(p,out _),"commit legal patch");
            Check(board.IsComplete,"all patches cover frame");
            Check(save.CompleteWithReward(level.number,50,out var first)&&first,"claim first reward");wallet+=50;
            Check(save.Data.coins==wallet,"wallet credits exactly 50");
            Check(save.CompleteWithReward(level.number,50,out first)&&!first&&save.Data.coins==wallet,"replay does not farm reward");
            save=new SaveService(dir);Check(save.Data.completed.Contains(level.number)&&save.Data.coins==wallet,"reload preserves memory, unlock and wallet");
        }
        Check(save.PurchaseThread(80)&&save.Data.coins==wallet-80&&save.Data.ownsThread,"purchase saves ownership and deduction together");
        Check(!save.PurchaseThread(80)&&save.Data.coins==wallet-80,"duplicate purchase rejected");
        save=new SaveService(dir);Check(save.Data.ownsThread&&save.Data.coins==wallet-80,"ownership survives restart");
        var poor=new SaveService(Path.Combine(dir,"poor"));poor.Data.coins=20;Check(!poor.PurchaseThread(80)&&poor.Data.coins==20&&!poor.Data.ownsThread,"insufficient funds immutable");
        string blocked=Path.Combine(dir,"blocked");Directory.CreateDirectory(Path.Combine(blocked,"memory-shop-v1.json"));var failed=new SaveService(blocked);int initial=failed.Data.coins;
        Check(!failed.CompleteWithReward(1,50,out _)&&failed.Data.coins==initial&&!failed.Data.completed.Contains(1),"failed write rolls back reward and unlock");
        Check(!failed.PurchaseThread(80)&&failed.Data.coins==initial&&!failed.Data.ownsThread,"failed purchase write rolls back wallet and item");
        var model=new BoardModel(levels[0]);Check(!model.TryPlace(null,out _)&&!model.CanUndo,"null input rejected without mutation");
        var p0=PuzzleSolver.Solve(levels[0]).solution[0];model.TryPlace(p0,out _);Check(!model.TryPlace(p0,out var reason)&&reason.Length>0,"same-position move explains no change");
        model.Undo();Check(model.PlacedCount==0&&!model.CanUndo,"no-op did not consume undo step");
        File.WriteAllText(Path.Combine(dir,"memory-shop-v1.json"),"{bad json");Check(new SaveService(dir).IsUnlocked(1),"corrupt primary falls back safely");
        Console.WriteLine($"PASS: {checks} core-loop assertions; all {levels.Count} orders completed, rewarded, replayed and reloaded.");
        return 0;
    }
}
