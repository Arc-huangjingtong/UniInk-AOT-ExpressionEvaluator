using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Arc.UniInk.Sample.Sokoban.Core;

namespace Arc.UniInk.Sample.Sokoban.App
{
    /// <summary> The referee : keeps a duel session on disk so each turn can arrive from a different process </summary>
    public static class DuelPlayer
    {
        private static readonly string[] Arrow = { "up", "right", "down", "left" };

        public static bool TryRun(string[] args)
        {
            switch (args.Length > 0 ? args[0] : string.Empty)
            {
                case "--duel-reset" :
                    Reset(args.Length > 1 ? args[1] : "duel.json");

                    return true;
                case "--duel-show" :
                    Show(args.Length > 1 ? args[1] : "duel.json");

                    return true;
                case "--duel-step" :
                    Step(args.Length > 1 ? args[1] : "duel.json", args.Skip(2));

                    return true;
                default :
                    return false;
            }
        }

        private sealed class Session
        {
            /// <summary> One string per turn : the steps that turn played , `-` for a burned turn </summary>
            public List<string> Turns { get; set; } = new();
        }

        private static Session Load(string path) =>
            File.Exists(path)
                ? System.Text.Json.JsonSerializer.Deserialize<Session>(File.ReadAllText(path)) ?? new Session()
                : throw new FileNotFoundException("no duel session , run --duel-reset first", path);

        private static void Save(string path, Session session) =>
            File.WriteAllText(path, System.Text.Json.JsonSerializer.Serialize(session));

        private static DuelGame Rebuild(Session session)
        {
            var game = DuelLevels.NewGame();

            foreach (var turn in session.Turns)
            {
                var side = game.Turn;

                foreach (var record in turn)
                {
                    if (record == '-') continue;

                    game.Play(side, (Direction)"URDL".IndexOf(record));
                }

                game.EndTurn();
            }

            return game;
        }

        private static void Reset(string path)
        {
            Save(path, new Session());

            Console.WriteLine(Rebuild(new Session()).Render());
        }

        private static void Show(string path)
        {
            var game = Rebuild(Load(path));

            Print(game);
        }

        /// <summary> One expression for the side that owns the turn , exactly one move </summary>
        private static void Step(string path, IEnumerable<string> expressions)
        {
            var session = Load(path);
            var game    = Rebuild(session);

            if (game.Winner is { } winner)
            {
                Console.WriteLine($"the duel is over : {winner} wins {game.Score(Side.Red)} - {game.Score(Side.Blue)}");

                return;
            }

            var side   = game.Turn;
            var policy = expressions.FirstOrDefault() ?? string.Empty;
            var result = new DuelProtocol(game, side).Evaluate(policy);

            Console.WriteLine($"{side,-4} turn {game.Moves + 1 :00} : {policy}");

            if (!result.Ok)
            {
                Console.WriteLine($"  rejected : {result.Error}");

                return;
            }

            var played = new System.Text.StringBuilder();

            foreach (var direction in result.Moves)
            {
                if (game.Play(side, direction)) played.Append("URDL"[(int)direction]);
                else                            break;
            }

            if (played.Length == 0) played.Append('-');

            session.Turns.Add(played.ToString());
            game.EndTurn();

            Console.WriteLine($"  played : {string.Join(" ", result.Moves.Select(d => Arrow[(int)d]))}  [{played}]");

            Save(path, session);
            Print(game);
        }

        private static void Print(DuelGame game)
        {
            Console.WriteLine(game.Render());
            Console.WriteLine($"  red R({game.Red.X},{game.Red.Y}) B({game.Blue.X},{game.Blue.Y}) · " +
                              $"red {game.Score(Side.Red)} / blue {game.Score(Side.Blue)} · move {game.Moves} · " +
                              $"next {(game.Turn == Side.Red ? "red" : "blue")}" +
                              (game.Winner is { } w ? $" · WINNER {w}" : string.Empty));
        }
    }
}
