"""Regenerates Assets/Scripts/Data/DemoLevels.cs from the demo's levels.js.
The C# file was produced from Memory-Repair-Shop-source/memory-repair-shop/levels.js (MRS_SOURCE_LEVELS)
plus the three mechanic intros (11 walls, 21 Delta, 31 Ohm) and unlock rules from app.js.
Usage: python3 port_demo_levels.py path/to/levels.js  (prints the parsed level summary to check the source)."""
import json, sys
s = open(sys.argv[1], encoding="utf-8").read()
a = s.index("window.MRS_SOURCE_LEVELS = ") + len("window.MRS_SOURCE_LEVELS = ")
b = s.index(";\nwindow.MRS_PROGRESSION")
for l in json.loads(s[a:b]):
    print(l["id"], l["width"], "x", l["height"], len(l["board"]), "cells,", len(l["solution"]), "pieces")
