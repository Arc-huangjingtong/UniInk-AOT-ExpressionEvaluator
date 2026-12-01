# A live session ( not a replay )

Level 3 of the sample ( `Two boxes` , 9 x 5 ) played **turn by turn , live** through the new stateful modes :

```bash
dotnet run --project Arc.UniInk.Sample.Sokoban/App -c Release -- --reset 2 /tmp/session.json
dotnet run --project Arc.UniInk.Sample.Sokoban/App -c Release -- --show  /tmp/session.json
dotnet run --project Arc.UniInk.Sample.Sokoban/App -c Release -- --step  /tmp/session.json "if ( BOX_AT( left ) ) { return left } else { return down }"
```

`--step` rebuilds the game from the moves stored in the session file , evaluates **one** expression , applies the
direction it returns , writes the move back and prints the board . So every turn below is a decision taken after
looking at the board printed by the turn before it — no route was written in advance .

The expressions use `px` / `py` / `BOX_AT` / `WALL` , and one of them was **wrong** on its first try ( it tested
`GOAL_AT( right )` instead of `GOAL( px + 2 , py )` ) — the game executed the wrong move faithfully , the board
below shows it , and the next expression corrected the plan . That is what control through a string looks like .

```
level 2 : Two boxes ( 9 x 5 )
#########
#..  $  #
#   $   #
#   @   #
#########

── turn 1 ─────────────────────────────────────────────
expr : if ( px < 6 && ! BOX_AT( right ) ) { return right } else { return up }
moves : right  ( direction code )
#########
#..  $  #
#   $   #
#    @  #
#########

[ px 5 py 3 · steps 1 · pushes 0 · boxes 0/2 ]
── turn 2 ─────────────────────────────────────────────
expr : if ( px < 6 && ! BOX_AT( right ) ) { return right } else { return up }
moves : right  ( direction code )
#########
#..  $  #
#   $   #
#     @ #
#########

[ px 6 py 3 · steps 2 · pushes 0 · boxes 0/2 ]
── turn 3 ─────────────────────────────────────────────
expr : if ( py > 1 && ! BOX_AT( up ) ) { return up } else { return left }
moves : up  ( direction code )
#########
#..  $  #
#   $ @ #
#       #
#########

[ px 6 py 2 · steps 3 · pushes 0 · boxes 0/2 ]
── turn 4 ─────────────────────────────────────────────
expr : if ( py > 1 && ! BOX_AT( up ) ) { return up } else { return left }
moves : up  ( direction code )
#########
#..  $@ #
#   $   #
#       #
#########

[ px 6 py 1 · steps 4 · pushes 0 · boxes 0/2 ]
── turn 5 ─────────────────────────────────────────────
expr : if ( BOX_AT( left ) && ! WALL( px - 2 , py ) ) { return left } else { return down }
moves : left  ( direction code )
#########
#.. $@  #
#   $   #
#       #
#########

[ px 5 py 1 · steps 5 · pushes 1 · boxes 0/2 ]
── turn 6 ─────────────────────────────────────────────
expr : if ( BOX_AT( left ) && ! WALL( px - 2 , py ) ) { return left } else { return down }
moves : left  ( direction code )
#########
#..$@   #
#   $   #
#       #
#########

[ px 4 py 1 · steps 6 · pushes 2 · boxes 0/2 ]
── turn 7 ─────────────────────────────────────────────
expr : if ( BOX_AT( left ) && ! WALL( px - 2 , py ) ) { return left } else { return down }
moves : left  ( direction code )
#########
#.*@    #
#   $   #
#       #
#########

[ px 3 py 1 · steps 7 · pushes 3 · boxes 1/2 ]
── turn 8 ─────────────────────────────────────────────
expr : if ( BOX_AT( left ) && ! WALL( px - 2 , py ) ) { return left } else { return down }
moves : left  ( direction code )
#########
#*+     #
#   $   #
#       #
#########

[ px 2 py 1 · steps 8 · pushes 4 · boxes 1/2 ]
── turn 9 ─────────────────────────────────────────────
expr : if ( py < 3 && ! BOX_AT( down ) ) { return down } else { return right }
moves : down  ( direction code )
#########
#*.     #
# @ $   #
#       #
#########

[ px 2 py 2 · steps 9 · pushes 4 · boxes 1/2 ]
── turn 10 ─────────────────────────────────────────────
expr : if ( py < 3 && ! BOX_AT( down ) ) { return down } else { return right }
moves : down  ( direction code )
#########
#*.     #
#   $   #
# @     #
#########

[ px 2 py 3 · steps 10 · pushes 4 · boxes 1/2 ]
── turn 11 ─────────────────────────────────────────────
expr : if ( px < 4 && ! BOX_AT( right ) ) { return right } else { return up }
moves : right  ( direction code )
#########
#*.     #
#   $   #
#  @    #
#########

[ px 3 py 3 · steps 11 · pushes 4 · boxes 1/2 ]
── turn 12 ─────────────────────────────────────────────
expr : if ( px < 4 && ! BOX_AT( right ) ) { return right } else { return up }
moves : right  ( direction code )
#########
#*.     #
#   $   #
#   @   #
#########

[ px 4 py 3 · steps 12 · pushes 4 · boxes 1/2 ]
── turn 13 ─────────────────────────────────────────────
expr : if ( BOX_AT( up ) && ! WALL( px , py - 2 ) ) { return up } else { return right }
moves : up  ( direction code )
#########
#*. $   #
#   @   #
#       #
#########

[ px 4 py 2 · steps 13 · pushes 5 · boxes 1/2 ]
── turn 14 ─────────────────────────────────────────────
expr : if ( px < 5 && ! BOX_AT( right ) ) { return right } else { return up }
moves : right  ( direction code )
#########
#*. $   #
#    @  #
#       #
#########

[ px 5 py 2 · steps 14 · pushes 5 · boxes 1/2 ]
── turn 15 ─────────────────────────────────────────────
expr : if ( px < 5 && ! BOX_AT( right ) ) { return right } else { return up }
moves : up  ( direction code )
#########
#*. $@  #
#       #
#       #
#########

[ px 5 py 1 · steps 15 · pushes 5 · boxes 1/2 ]
── turn 16 ─────────────────────────────────────────────
expr : if ( BOX_AT( left ) && ! WALL( px - 2 , py ) ) { return left } else { return down }
moves : left  ( direction code )
#########
#*.$@   #
#       #
#       #
#########

[ px 4 py 1 · steps 16 · pushes 6 · boxes 1/2 ]
── turn 17 ─────────────────────────────────────────────
expr : if ( BOX_AT( left ) && ! WALL( px - 2 , py ) ) { return left } else { return down }
moves : left  ( direction code )
#########
#**@    #
#       #
#       #
#########

[ px 3 py 1 · steps 17 · pushes 7 · boxes 2/2 ]
solved in 17 steps with 7 pushes
```

17 turns , 17 decisions , 2 boxes home .
