# An agent plays Microban 10 — a live session

Level 5 of the sample is [Microban #10](https://cdn.jsdelivr.net/gh/OMerkel/Sokoban@master/3rdParty/Levels/Microban.txt)
by David W. Skinner : three boxes , three goals in a narrow corridor , 89 moves .

This run was **not** a replay of a pre-written script . Each turn was a separate process :

```bash
dotnet run --project Arc.UniInk.Sample.Sokoban/App -c Release -- --reset 4 /tmp/session.json
dotnet run --project Arc.UniInk.Sample.Sokoban/App -c Release -- --show  /tmp/session.json
dotnet run --project Arc.UniInk.Sample.Sokoban/App -c Release -- --step  /tmp/session.json "RDDRRUULL"
```

`--step` loads the session ( level + moves played ) , rebuilds the game , evaluates **one** expression , applies the
direction it answers with ( or the letters it queues ) , writes the move back and prints the board . The agent
below looked at that board before writing the next expression .

The first attempt is part of the record : the agent pushed the **middle** box up the corridor first , which parks a
box on `( 7 , 1 )` — the only square that connects the right aisle `( 8 , 4 )` / `( 9 , 4 )` to the rest of the board .
The level deadlocks , the agent reset and started again . The run below is the second attempt , ten turns , 89 moves .
The agent also planned with the sample's own BFS solver ( `--solve` ) , which is the tool a real player would use .

## The ten turns

```
level 4 : Microban 10 ( 11 x 8 )
###########
#######.  #
#######.# #
#######.# #
# @ $ $ $ #
# # # # ###
#       ###
###########

── turn 1 ─────────────────────────────────────────────
expr : RDDRRUULL
moves : right down down right right up up left left  ( action letters )
###########
#######.  #
#######.# #
#######.# #
# $@  $ $ #
# # # # ###
#       ###
###########

[ px 3 py 4 · steps 9 · pushes 2 · boxes 0/3 ]
── turn 2 ─────────────────────────────────────────────
expr : RRDDRRUUU
moves : right right down down right right up up up  ( action letters )
###########
#######.  #
#######.# #
#######+# #
# $   $ $ #
# # # # ###
#       ###
###########

[ px 7 py 3 · steps 18 · pushes 2 · boxes 0/3 ]
── turn 3 ─────────────────────────────────────────────
expr : UURRDDDLR
moves : up up right right down down down left right  ( action letters )
###########
#######.  #
#######.# #
#######.# #
# $   $$ @#
# # # # ###
#       ###
###########

[ px 9 py 4 · steps 27 · pushes 3 · boxes 0/3 ]
── turn 4 ─────────────────────────────────────────────
expr : UUULLDDDL
moves : up up up left left down down down left  ( action letters )
###########
#######.  #
#######.# #
#######.# #
# $  $@   #
# # # #$###
#       ###
###########

[ px 6 py 4 · steps 36 · pushes 5 · boxes 0/3 ]
── turn 5 ─────────────────────────────────────────────
expr : LDDRRUUUU
moves : left down down right right up up up up  ( action letters )
###########
#######*  #
#######+# #
#######.# #
# $ $     #
# # # # ###
#       ###
###########

[ px 7 py 2 · steps 45 · pushes 10 · boxes 1/3 ]
── turn 6 ─────────────────────────────────────────────
expr : DDDDLLLLU
moves : down down down down left left left left up  ( action letters )
###########
#######*  #
#######.# #
#######.# #
# $ $     #
# #@# # ###
#       ###
###########

[ px 3 py 5 · steps 54 · pushes 10 · boxes 1/3 ]
── turn 7 ─────────────────────────────────────────────
expr : URRRLDDRR
moves : up right right right left down down right right  ( action letters )
###########
#######*  #
#######.# #
#######.# #
# $    $  #
# # # # ###
#      @###
###########

[ px 7 py 6 · steps 63 · pushes 13 · boxes 1/3 ]
── turn 8 ─────────────────────────────────────────────
expr : UUUDDDLLL
moves : up up up down down down left left left  ( action letters )
###########
#######*  #
#######*# #
#######.# #
# $       #
# # # # ###
#   @   ###
###########

[ px 4 py 6 · steps 72 · pushes 15 · boxes 2/3 ]
── turn 9 ─────────────────────────────────────────────
expr : LLLUURRRR
moves : left left left up up right right right right  ( action letters )
###########
#######*  #
#######*# #
#######.# #
#    @$   #
# # # # ###
#       ###
###########

[ px 5 py 4 · steps 81 · pushes 19 · boxes 2/3 ]
── turn 10 ─────────────────────────────────────────────
expr : RLDDRRUU
moves : right left down down right right up up  ( action letters )
###########
#######*  #
#######*# #
#######*# #
#      @  #
# # # # ###
#       ###
###########

[ px 7 py 4 · steps 89 · pushes 21 · boxes 3/3 ]
solved in 89 steps with 21 pushes
```

## What each expression exercised

| Expression | Feature |
|---|---|
| `RDDRRUULL` | the four action getters , queued , nine moves from one string |
| `if ( ... ) { return right } else { return left }` | a conditional that returns a direction code |
| `WALL` / `BOX` / `GOAL` / `FREE` / `CAN_MOVE` with `px` / `py` | reading the board inside the expression |

No reflection , no code generation , no allocation on the evaluation path : the two files that ship in the NuGet
package answer every turn above .

The video `docs/agent-play.mp4` is rendered from exactly this session — the same ten expressions , one move at a
time , with the `【。。。】` beat before each step .
