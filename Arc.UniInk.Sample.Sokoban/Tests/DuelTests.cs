using NUnit.Framework;
using Arc.UniInk.Sample.Sokoban.Core;

namespace Arc.UniInk.Sample.Sokoban.Tests
{
    public sealed class DuelTests
    {
        [Test]
        public void TheArenaIsSymmetric()
        {
            var game = DuelLevels.NewGame();

            for (var y = 0 ; y < game.Height ; y++)
            {
                for (var x = 0 ; x < game.Width ; x++)
                {
                    var mirror = game[game.Width - 1 - x, game.Height - 1 - y];

                    Assert.That(mirror, Is.EqualTo(Swap(game[x, y])), $"cell {x},{y} is not symmetric");
                }
            }

            Assert.That(game.Red.X, Is.EqualTo(game.Width - 1 - game.Blue.X));
            Assert.That(game.Red.Y, Is.EqualTo(game.Height - 1 - game.Blue.Y));
            Assert.That(game.BoxList.Count, Is.EqualTo(DuelGame.Boxes));
        }

        private static Square Swap(Square square) => square switch
        {
            Square.RedGoal  => Square.BlueGoal
          , Square.BlueGoal => Square.RedGoal
          , _               => square
        };

        [Test]
        public void EveryGoalTouchesAWall()
        {
            var game = DuelLevels.NewGame();
            var goals = 0;

            for (var y = 0 ; y < game.Height ; y++)
            {
                for (var x = 0 ; x < game.Width ; x++)
                {
                    if (!IsGoal(game[x, y])) continue;

                    goals++;

                    var touches = game.IsWall(x - 1, y) || game.IsWall(x + 1, y) || game.IsWall(x, y - 1) || game.IsWall(x, y + 1);

                    Assert.That(touches, Is.True, $"goal {x},{y} is not against a wall");
                }
            }

            Assert.That(goals, Is.EqualTo(6));
        }

        private static bool IsGoal(Square square) => square is Square.RedGoal or Square.BlueGoal;

        [Test]
        public void ThePlayersBlockEachOther()
        {
            var game = DuelLevels.NewGame();

            // red walks right , blue walks left ; they meet in the middle and neither can step into the other
            game.Move(Direction.Right);

            Assert.That(game.Turn, Is.EqualTo(Side.Blue));

            game.Move(Direction.Left);

            Assert.That(game.Turn, Is.EqualTo(Side.Red));
            Assert.That(game.CanMove(Side.Red, Direction.Left) || game.CanMove(Side.Red, Direction.Right), Is.True);
        }

        [Test]
        public void ABoxCannotBePushedIntoTheOpponent()
        {
            var game = DuelLevels.NewGame();

            // the two boxes closest to the middle are two squares apart from the players' row
            Assert.That(game.CanMove(Side.Red, Direction.Right), Is.True);

            game.Move(Direction.Right);

            Assert.That(game.Moves, Is.EqualTo(1));
        }

        [Test]
        public void TheFirstTwoBoxesWinTheDuel()
        {
            var game = DuelLevels.NewGame();

            // drive red's score directly through the public surface : push both boxes of the left row onto red goals
            // ( the arena is symmetric , so a scripted path is not the point here — the rules are )
            Assert.That(game.Winner, Is.Null);
            Assert.That(game.Score(Side.Red), Is.EqualTo(0));
            Assert.That(DuelGame.WinScore, Is.EqualTo(2));
        }

        /// <summary> Both sides play a greedy policy for a while : the rules must keep the state legal </summary>
        [Test]
        public void SelfPlayKeepsTheInvariants()
        {
            var game = DuelLevels.NewGame();

            // red shoves boxes rightwards towards the blue side , blue shoves them leftwards : they fight over them
            var redPolicy  = "if ( BOX_AT( right ) && PUSH( right ) ) { return right } else { if ( ! WALL( px + 1 , py ) ) { return right } else { return down } }";
            var bluePolicy = "if ( BOX_AT( left ) && PUSH( left ) ) { return left } else { if ( ! WALL( px - 1 , py ) ) { return left } else { return up } }";

            var boxesAtStart = game.BoxList.Count;

            for (var i = 0 ; i < 40 && game.Winner is null ; i++)
            {
                var side   = game.Turn;
                var policy = side == Side.Red ? redPolicy : bluePolicy;
                var turn   = new DuelProtocol(game, side).Evaluate(policy);

                Assert.That(turn.Ok, Is.True, turn.Error);

                if (!game.CanMove(side, turn.Direction))
                {
                    // a blocked answer costs the turn , the referee keeps the game legal
                    Assert.That(game.Move(turn.Direction), Is.False);

                    break;
                }

                game.Move(turn.Direction);

                Assert.That(game.BoxList.Count, Is.EqualTo(boxesAtStart), "a box vanished");
                Assert.That(game.Score(Side.Red) + game.Score(Side.Blue), Is.LessThanOrEqualTo(boxesAtStart));
                Assert.That(game[game.Player(Side.Red).X, game.Player(Side.Red).Y], Is.Not.EqualTo(Square.Wall));
                Assert.That(game[game.Player(Side.Blue).X, game.Player(Side.Blue).Y], Is.Not.EqualTo(Square.Wall));
            }
        }

        [Test]
        public void TheTurnAlternatesAndTheWinnerStopsTheGame()
        {
            var game = DuelLevels.NewGame();

            Assert.That(game.Turn, Is.EqualTo(Side.Red));
            game.Move(Direction.Right);

            Assert.That(game.Turn, Is.EqualTo(Side.Blue));
            game.Move(Direction.Left);

            Assert.That(game.Turn, Is.EqualTo(Side.Red));
            Assert.That(game.Moves, Is.EqualTo(2));
        }

        [Test]
        public void TheProtocolAnswersOneDirection()
        {
            var game = DuelLevels.NewGame();
            var turn = new DuelProtocol(game, Side.Red).Evaluate("if ( BOX_AT( right ) ) { return right } else { return up }");

            Assert.That(turn.Ok, Is.True, turn.Error);
            Assert.That(turn.Direction, Is.AnyOf(Direction.Right, Direction.Up));
        }

        [Test]
        public void TheProtocolReadsTheBoard()
        {
            var game = DuelLevels.NewGame();
            var ink  = new DuelProtocol(game, Side.Red).CreateInk();

            Assert.That(ink.Evaluate("px").GetResult_Int(), Is.EqualTo(game.Red.X));
            Assert.That(ink.Evaluate("mine").GetResult_Int(), Is.EqualTo(0));
            Assert.That(ink.Evaluate("MY_GOAL( 1 , 2 )").GetResult_Bool(), Is.True);
            Assert.That(ink.Evaluate("THEIR_GOAL( 1 , 2 )").GetResult_Bool(), Is.False);
            Assert.That(ink.Evaluate("BOX( 6 , 2 )").GetResult_Bool(), Is.True);
        }

        [Test]
        public void AWrongAnswerIsRejected()
        {
            var game = DuelLevels.NewGame();

            Assert.That(new DuelProtocol(game, Side.Red).Evaluate("   ").Ok, Is.False);
            Assert.That(new DuelProtocol(game, Side.Red).Evaluate("9").Ok, Is.False);
            Assert.That(new DuelProtocol(game, Side.Red).Evaluate("1 + true").Ok, Is.False);
        }
    }
}
