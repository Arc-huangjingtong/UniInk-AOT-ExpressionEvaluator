using System;
using System.Collections.Generic;
using System.Text;

namespace Arc.UniInk.Sample.Sokoban.Core
{
    /// <summary> What a square of the duel board is </summary>
    public enum Square
    {
        Floor,
        Wall,
        RedGoal,
        BlueGoal
    }

    /// <summary> Which side owns a turn </summary>
    public enum Side
    {
        Red,
        Blue
    }

    /// <summary>
    /// Two players , one board , three boxes . Red pushes towards the goals on the left wall , Blue towards the
    /// goals on the right wall , and the players block each other . The first side to park two boxes on its own
    /// goals wins .
    /// </summary>
    public sealed class DuelGame
    {
        public const int Boxes = 3;
        public const int WinScore = 2;
        public const int MaxTurns = 80;

        private readonly Square[,] board;
        private readonly List<(int X, int Y)> boxes = new();

        private (int X, int Y) red;
        private (int X, int Y) blue;

        public DuelGame(string[] rows)
        {
            Height = rows.Length;
            Width  = rows[0].Length;
            board  = new Square[Width, Height];

            for (var y = 0 ; y < Height ; y++)
            {
                if (rows[y].Length != Width) throw new ArgumentException($"row {y} is not {Width} wide");

                for (var x = 0 ; x < Width ; x++)
                {
                    switch (rows[y][x])
                    {
                        case '#' : board[x, y] = Square.Wall; break;
                        case 'r' : board[x, y] = Square.RedGoal; break;
                        case 'b' : board[x, y] = Square.BlueGoal; break;
                        case 'R' : red = (x, y); board[x, y] = Square.Floor; break;
                        case 'B' : blue = (x, y); board[x, y] = Square.Floor; break;
                        case '$' : boxes.Add((x, y)); board[x, y] = Square.Floor; break;
                        case ' ' : board[x, y] = Square.Floor; break;
                        default  : throw new ArgumentException($"unknown square '{rows[y][x]}'");
                    }
                }
            }

            if (boxes.Count != Boxes) throw new ArgumentException($"the duel needs exactly {Boxes} boxes");
        }

        public int Width { get; }

        public int Height { get; }

        public IReadOnlyList<(int X, int Y)> BoxList => boxes;

        public (int X, int Y) Red => red;

        public (int X, int Y) Blue => blue;

        public Side Turn { get; private set; } = Side.Red;

        public int Moves { get; private set; }

        public Square this[int x, int y] => x < 0 || y < 0 || x >= Width || y >= Height ? Square.Wall : board[x, y];

        public bool IsWall(int x, int y) => this[x, y] == Square.Wall;

        public bool HasBox(int x, int y)
        {
            foreach (var box in boxes)
            {
                if (box.X == x && box.Y == y) return true;
            }

            return false;
        }

        public (int X, int Y) Player(Side side) => side == Side.Red ? red : blue;

        public (int X, int Y) Opponent(Side side) => side == Side.Red ? blue : red;

        public int Score(Side side)
        {
            var goal = side == Side.Red ? Square.RedGoal : Square.BlueGoal;
            var score = 0;

            foreach (var box in boxes)
            {
                if (board[box.X, box.Y] == goal) score++;
            }

            return score;
        }

        public Side? Winner
        {
            get
            {
                if (Score(Side.Red) >= WinScore) return Side.Red;
                if (Score(Side.Blue) >= WinScore) return Side.Blue;

                if (Moves < MaxTurns) return null;

                return Score(Side.Red) > Score(Side.Blue) ? Side.Red
                     : Score(Side.Blue) > Score(Side.Red) ? Side.Blue
                     : (Side?)null;
            }
        }

        public static (int X, int Y) Step(int x, int y, Direction direction) => Game.Step(x, y, direction);

        /// <summary> Is the move legal for that side ( a box may be pushed ) </summary>
        public bool CanMove(Side side, Direction direction)
        {
            var (px, py) = Player(side);
            var (nx, ny) = Step(px, py, direction);

            if (IsWall(nx, ny)) return false;

            var (ox, oy) = Opponent(side);

            if (nx == ox && ny == oy) return false;
            if (!HasBox(nx, ny)) return true;

            var (bx, by) = Step(nx, ny, direction);

            if (IsWall(bx, by) || HasBox(bx, by)) return false;
            if (bx == ox && by == oy) return false;

            return true;
        }

        /// <summary> End the turn : the other side plays next </summary>
        public bool EndTurn()
        {
            if (Winner is not null) return false;

            Moves++;
            Turn = Turn == Side.Red ? Side.Blue : Side.Red;

            return true;
        }

        /// <summary> A step for a side , with no turn order : the live mode runs both sides at once </summary>
        public bool PlayFree(Side side, Direction direction)
        {
            if (Winner is not null) return false;
            if (!CanMove(side, direction)) return false;

            var (px, py) = Player(side);
            var (nx, ny) = Step(px, py, direction);

            if (HasBox(nx, ny))
            {
                var (bx, by) = Step(nx, ny, direction);
                var index   = boxes.FindIndex(box => box.X == nx && box.Y == ny);

                boxes[index] = (bx, by);
            }

            if (side == Side.Red) red = (nx, ny);
            else                  blue = (nx, ny);

            Moves++;

            return true;
        }

        /// <summary> A rejected or blocked answer burns the turn without moving a piece </summary>
        public bool Pass() => EndTurn();

        /// <summary> One step for a given side , the turn does not change : a turn may hold several steps </summary>
        public bool Play(Side side, Direction direction)
        {
            if (Winner is not null) return false;
            if (side != Turn) return false;
            if (!CanMove(side, direction)) return false;

            var (px, py) = Player(side);
            var (nx, ny) = Step(px, py, direction);

            if (HasBox(nx, ny))
            {
                var (bx, by) = Step(nx, ny, direction);
                var index   = boxes.FindIndex(box => box.X == nx && box.Y == ny);

                boxes[index] = (bx, by);
            }

            if (side == Side.Red) red = (nx, ny);
            else                  blue = (nx, ny);

            return true;
        }

        /// <summary> One move for the side that owns the turn , then the turn ends </summary>
        public bool Move(Direction direction)
        {
            var side = Turn;

            if (!Play(side, direction)) return false;

            EndTurn();

            return true;
        }

        /// <summary> `r` / `b` goal , `$` box , `R` / `B` player , `*` box on a red goal , `+` box on a blue goal </summary>
        public string Render()
        {
            var builder = new StringBuilder((Width + 1) * Height);

            for (var y = 0 ; y < Height ; y++)
            {
                for (var x = 0 ; x < Width ; x++)
                {
                    var square = board[x, y];

                    if (red.X == x && red.Y == y)   { builder.Append('R'); continue; }
                    if (blue.X == x && blue.Y == y) { builder.Append('B'); continue; }

                    if (HasBox(x, y))
                    {
                        builder.Append(square == Square.RedGoal ? '*' : square == Square.BlueGoal ? '+' : '$');

                        continue;
                    }

                    builder.Append(square switch
                    {
                        Square.Wall     => '#'
                      , Square.RedGoal  => 'r'
                      , Square.BlueGoal => 'b'
                      , _               => ' '
                    });
                }

                builder.Append('\n');
            }

            return builder.ToString();
        }
    }
}
