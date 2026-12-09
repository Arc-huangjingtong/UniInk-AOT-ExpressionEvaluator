using System;
using System.Collections.Generic;
using Arc.UniInk;
using Ink = Arc.UniInk.UniInk;

namespace Arc.UniInk.Sample.Sokoban.Core
{
    /// <summary> What one duel turn produced : up to three moves from a single expression </summary>
    public readonly struct DuelTurn
    {
        public const int MaxMoves = 3;

        private DuelTurn(bool ok, IReadOnlyList<Direction> moves, string error)
        {
            Ok    = ok;
            Moves = moves;
            Error = error;
        }

        public bool Ok { get; }

        public IReadOnlyList<Direction> Moves { get; }

        public Direction Direction => Moves.Count > 0 ? Moves[0] : Direction.Up;

        public string Error { get; }

        public static DuelTurn MovesOf(IReadOnlyList<Direction> moves) => new(true, moves, null);

        public static DuelTurn Fail(string error) => new(false, Array.Empty<Direction>(), error);
    }

    /// <summary>
    /// The language a duel player sees : its own position as `px` / `py` , the board through functions , and a
    /// direction code as the answer . Exactly one move per turn — a policy that queues several moves is rejected .
    /// </summary>
    /// <remarks>
    /// Variables   px , py , turn , moves , mine , theirs
    /// Functions   WALL( x , y ) , BOX( x , y ) , MY_GOAL( x , y ) , THEIR_GOAL( x , y )
    ///             FREE( x , y ) , CAN_MOVE( d ) , PUSH( d ) , BOX_AT( d ) , MY_GOAL_AT( d )
    /// </remarks>
    public sealed class DuelProtocol
    {
        private readonly DuelGame game;
        private readonly Side side;
        private readonly List<Direction> queue = new();

        public DuelProtocol(DuelGame game, Side side)
        {
            this.game = game;
            this.side = side;
        }

        public Ink CreateInk()
        {
            var ink = new Ink();

            var (px, py) = game.Player(side);

            ink.RegisterVariable("px"    , px);
            ink.RegisterVariable("py"    , py);
            ink.RegisterVariable("turn"  , InkValue.Int(game.Moves));
            ink.RegisterVariable("moves" , InkValue.Int(game.Moves));
            ink.RegisterVariable("mine"  , InkValue.Int(game.Score(side)));
            ink.RegisterVariable("theirs", InkValue.Int(game.Score(Other)));

            ink.RegisterVariable("U", Action(Direction.Up));
            ink.RegisterVariable("R", Action(Direction.Right));
            ink.RegisterVariable("D", Action(Direction.Down));
            ink.RegisterVariable("L", Action(Direction.Left));

            ink.RegisterVariable("up"   , InkValue.Int((int)Direction.Up));
            ink.RegisterVariable("right", InkValue.Int((int)Direction.Right));
            ink.RegisterVariable("down" , InkValue.Int((int)Direction.Down));
            ink.RegisterVariable("left" , InkValue.Int((int)Direction.Left));

            ink.RegisterFunction("WALL"      , (args => Bool(game.IsWall(args.Int(0), args.Int(1)))));
            ink.RegisterFunction("BOX"       , (args => Bool(game.HasBox(args.Int(0), args.Int(1)))));
            ink.RegisterFunction("MY_GOAL"   , (args => Bool(IsMyGoal(args.Int(0), args.Int(1)))));
            ink.RegisterFunction("THEIR_GOAL", (args => Bool(IsTheirGoal(args.Int(0), args.Int(1)))));
            ink.RegisterFunction("FREE"      , (args => Bool(IsFree(args.Int(0), args.Int(1)))));
            ink.RegisterFunction("CAN_MOVE"  , (args => Bool(game.CanMove(side, DirectionOf(args)))));
            ink.RegisterFunction("PUSH"      , (args => Bool(PushOk(DirectionOf(args)))));
            ink.RegisterFunction("BOX_AT"    , (args => Bool(BoxAt(DirectionOf(args)))));
            ink.RegisterFunction("MY_GOAL_AT", (args => Bool(MyGoalAt(DirectionOf(args)))));

            return ink;
        }

        /// <summary> Evaluate one turn : the expression may queue up to three moves </summary>
        public DuelTurn Evaluate(string policy)
        {
            queue.Clear();

            if (string.IsNullOrWhiteSpace(policy)) return DuelTurn.Fail("the policy is empty");

            var ink = CreateInk();

            try
            {
                var value = ink.Evaluate(policy);

                if (value.IsNull) return DuelTurn.Fail("the policy returned nothing");

                if (queue.Count > DuelTurn.MaxMoves)
                {
                    return DuelTurn.Fail($"the policy queued {queue.Count} moves , at most {DuelTurn.MaxMoves} per turn");
                }

                if (queue.Count > 0) return DuelTurn.MovesOf(queue.ToArray());

                var raw = value.GetResult_Int();

                if (raw is < 0 or > 3) return DuelTurn.Fail($"the policy returned {raw} , expected a direction 0..3");

                return DuelTurn.MovesOf(new[] { (Direction)raw });
            }
            catch (InkSyntaxException exception)
            {
                return DuelTurn.Fail(exception.Message);
            }
        }

        /// <summary> A letter queues one move , three letters are the three steps of the turn </summary>
        private InkVariable Action(Direction direction) => new()
        {
            OnRead = _ =>
            {
                queue.Add(direction);

                return InkValue.Int((int)direction);
            }
        };

        private Side Other => side == Side.Red ? Side.Blue : Side.Red;

        private bool IsMyGoal(int x, int y) => game[x, y] == (side == Side.Red ? Square.RedGoal : Square.BlueGoal);

        private bool IsTheirGoal(int x, int y) => game[x, y] == (side == Side.Red ? Square.BlueGoal : Square.RedGoal);

        private bool IsFree(int x, int y)
        {
            if (game.IsWall(x, y) || game.HasBox(x, y)) return false;

            var (ox, oy) = game.Opponent(side);

            return x != ox || y != oy;
        }

        private bool PushOk(Direction direction)
        {
            var (px, py) = game.Player(side);
            var (nx, ny) = DuelGame.Step(px, py, direction);

            if (!game.HasBox(nx, ny)) return false;

            var (bx, by) = DuelGame.Step(nx, ny, direction);
            var (ox, oy) = game.Opponent(side);

            return !game.IsWall(bx, by) && !game.HasBox(bx, by) && (bx != ox || by != oy);
        }

        private bool BoxAt(Direction direction)
        {
            var (px, py) = game.Player(side);
            var (nx, ny) = DuelGame.Step(px, py, direction);

            return game.HasBox(nx, ny);
        }

        private bool MyGoalAt(Direction direction)
        {
            var (px, py) = game.Player(side);
            var (nx, ny) = DuelGame.Step(px, py, direction);

            return IsMyGoal(nx, ny);
        }

        private static Direction DirectionOf(InkArgs args) => args.Int(0) switch
        {
            0 => Direction.Up
          , 1 => Direction.Right
          , 2 => Direction.Down
          , _ => Direction.Left
        };

        private static InkValue Bool(bool value) => InkValue.Bool(value);
    }
}
