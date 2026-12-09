# A duel between two agents — the full match

Two subagents , Red and Blue , play the symmetric arena . Each turn one of them writes **one** UniInk expression ,
and the expression may carry **up to three steps** (the letters are variables : `RRD` is three moves) . The referee
evaluates it , plays the steps and hands the turn over .

```
###########
#         #
#r    $   #
#rR       #
#r   $   b#
#       Bb#
#   $    b#
#         #
###########
```

## Result

**Red wins 2 — 1** in thirteen turns . Red scored first by dragging the middle box along row 4 , Blue equalised by
walking its box along row 6 to (9,6) , and the last free box on row 2 decided it : Red reached the pushing square
(7,2) one turn ahead of Blue's block and walked the box onto (1,2) .

## The thirteen turns

| # | Side | Expression | Steps |
|---|---|---|---|
| 1 | Red | `RRR` | 3 |
| 2 | Blue | `LLL` | 3 |
| 3 | Red | `RDL` | 3 |
| 4 | Blue | `LLD` | 3 |
| 5 | Red | `LLL` | 3 |
| 6 | Blue | `RRR` | 3 |
| 7 | Red | `URR` | 3 |
| 8 | Blue | `RRU` | 3 |
| 9 | Red | `RRR` | 3 |
| 10 | Blue | `UUU` | 3 |
| 11 | Red | `ULL` | 3 |
| 12 | Blue | `LLL` | 3 |
| 13 | Red | `LLL` | 3 |

## The rules the referee enforces

- one expression per turn ; it may queue at most three steps , a blocked step ends the turn
- the players block each other and a box can be pinned between two bodies
- first side to park two boxes on its own goals wins ; the referee stops at eighty moves

## Replaying it

```bash
dotnet run --project Arc.UniInk.Sample.Sokoban/App -c Release -- --duel-reset /tmp/duel.json
dotnet run --project Arc.UniInk.Sample.Sokoban/App -c Release -- --duel-step  /tmp/duel.json "RRR"
dotnet run --project Arc.UniInk.Sample.Sokoban/App -c Release -- --duel-show  /tmp/duel.json
```

The video `docs/duel.mp4` is rendered from exactly these thirteen turns .
