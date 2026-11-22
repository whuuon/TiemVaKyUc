using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using MemoryShop.Core;
using MemoryShop.Data;
using UnityEngine;
class DomainChecks
{
    static int checks;
    static void Check(bool b,string text){checks++;if(!b)throw new Exception(text);}
    static int Main()
    {
        var levels=BuiltinLevels.Create();var jsonOptions=new JsonSerializerOptions{IncludeFields=true,WriteIndented=true};
        Directory.CreateDirectory(".validation/levels");
        foreach(var l in levels)
        {
            Check(l.ValidateData().Count==0,$"level {l.number}: "+string.Join(";",l.ValidateData()));
            var result=PuzzleSolver.Solve(l,null,500000,5000);Check(result.status==SolveStatus.Solved,$"level {l.number}: {result.status}");
            var board=new BoardModel(l);foreach(var p in result.solution)Check(board.TryPlace(p,out _),"solution replay");Check(board.IsComplete,"complete");
            Check(board.Undo()&&!board.IsComplete,"undo complete");board.Reset();Check(board.PlacedCount==0,"reset");Check(board.Undo(),"undo reset");
            foreach(var patch in l.patches){Check(Geometry.Key(patch.cells)==Geometry.Key(Geometry.Transform(patch.cells,4,false)),"rotate4");Check(Geometry.Key(patch.cells)==Geometry.Key(Geometry.Transform(Geometry.Transform(patch.cells,0,true),0,true)),"flip2");}
            var fixedBoard=new BoardModel(l);fixedBoard.TryPlace(result.solution[0],out _);Check(PuzzleSolver.Solve(l,fixedBoard.Placements).status==SolveStatus.Solved,"hint respects placed patch");
            File.WriteAllText($".validation/levels/{l.number:00}.json",JsonSerializer.Serialize(l,jsonOptions));
            Console.WriteLine($"Level {l.number:00}: solved / {result.nodes} nodes / {result.milliseconds} ms");
        }
        var first=levels[0];var model=new BoardModel(first);var solution=PuzzleSolver.Solve(first).solution;
        Check(!model.TryPlace(new Placement{patchId="?"},out _),"unknown patch");Check(!model.TryPlace(new Placement{patchId="A",origin=new Vector2Int(-1,-1)},out _)&&!model.CanUndo,"outside history unchanged");
        Check(model.TryPlace(solution[0],out _),"first");var overlap=solution[1].Copy();overlap.origin=solution[0].origin;Check(!model.TryPlace(overlap,out _),"overlap rejected");
        Check(model.Remove(solution[0].patchId)&&model.Undo()&&model.IsPlaced(solution[0].patchId),"undo removal");
        var before=model.Snapshot();var invalid=solution[0].Copy();invalid.origin=new Vector2Int(-10,-10);Check(!model.TryPlace(invalid,out _)&&model.PlacedCount==before.Count,"invalid move preserves piece");
        var shape=new[]{new Vector2Int(0,0),new Vector2Int(0,1),new Vector2Int(0,2),new Vector2Int(1,0)};
        for(int r=0;r<4;r++)for(int f=0;f<2;f++){var current=Geometry.Transform(shape,r,f==1);var expected=Geometry.Transform(current,0,true);var actual=Geometry.Transform(shape,(4-r)%4,f==0);Check(Geometry.Key(actual)==Geometry.Key(expected),"screen horizontal flip composition");}
        foreach(var c in first.target)foreach(var d in new[]{Vector2Int.right,Vector2Int.up})if(first.target.Contains(c+d))first.seams.Add(new Seam(c,c+d));Check(PuzzleSolver.Solve(first).status==SolveStatus.Impossible,"barriers reject all pieces");
        Check(PuzzleSolver.Solve(levels[1],null,0,0).status==SolveStatus.BudgetExceeded,"budget distinct from impossible");
        Console.WriteLine($"PASS: {checks} assertions. Domain tests use minimal Unity value-type stubs, not Unity Play Mode.");return 0;
    }
}
