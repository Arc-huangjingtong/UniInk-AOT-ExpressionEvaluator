using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Arc.UniInk.Sample.Sokoban.Core;

namespace Arc.UniInk.Sample.Sokoban.App
{
    /// <summary>
    /// Real time duel : no turns . Both sides have an input box , both may submit at any moment , and every step
    /// takes <see cref="StepMs"/> to land — so a side that writes faster moves faster .
    /// </summary>
    public sealed class DuelLiveWindow : Window
    {
        public const int StepMs = 500;

        private const double Tile = 50;
        private const double Gap  = 3;

        private static readonly IBrush RedBrush   = new SolidColorBrush(Color.Parse("#E0525C"));
        private static readonly IBrush BlueBrush  = new SolidColorBrush(Color.Parse("#4C8DFF"));
        private static readonly IBrush RedGoalBg  = new SolidColorBrush(Color.Parse("#3A1F26"));
        private static readonly IBrush BlueGoalBg = new SolidColorBrush(Color.Parse("#1D2B44"));

        private readonly Canvas board = new();

        private readonly TextBox  redInput  = new() { FontFamily = Skin.Mono, FontSize = 13, Watermark = "RDD", MinHeight = 34 };
        private readonly TextBox  blueInput = new() { FontFamily = Skin.Mono, FontSize = 13, Watermark = "LLU", MinHeight = 34 };
        private readonly TextBlock redQueue = new() { FontFamily = Skin.Mono, FontSize = 12, Foreground = RedBrush, MinHeight = 18 };
        private readonly TextBlock blueQueue = new() { FontFamily = Skin.Mono, FontSize = 12, Foreground = BlueBrush, MinHeight = 18 };
        private readonly Border redBar   = new() { Height = 6, CornerRadius = new CornerRadius(2), Background = RedBrush, HorizontalAlignment = HorizontalAlignment.Left };
        private readonly Border blueBar  = new() { Height = 6, CornerRadius = new CornerRadius(2), Background = BlueBrush, HorizontalAlignment = HorizontalAlignment.Left };
        private readonly Border redBarBack  = new() { Height = 6, CornerRadius = new CornerRadius(2), Background = new SolidColorBrush(Color.Parse("#2A1B22")) };
        private readonly Border blueBarBack = new() { Height = 6, CornerRadius = new CornerRadius(2), Background = new SolidColorBrush(Color.Parse("#1A2436")) };
        private readonly TextBlock scoreRed  = new() { FontSize = 24, FontWeight = FontWeight.Bold, Foreground = RedBrush, HorizontalAlignment = HorizontalAlignment.Center };
        private readonly TextBlock scoreBlue = new() { FontSize = 24, FontWeight = FontWeight.Bold, Foreground = BlueBrush, HorizontalAlignment = HorizontalAlignment.Center };
        private readonly TextBlock banner    = new() { FontSize = 13, Foreground = Skin.MutedBrush, HorizontalAlignment = HorizontalAlignment.Center };

        private readonly Queue<Direction> redSteps  = new();
        private readonly Queue<Direction> blueSteps = new();

        private DuelGame game;
        private double clock;
        private double redReady;
        private double blueReady;
        private bool over;

        public DuelLiveWindow()
        {
            Title          = "UniInk Duel — live";
            Width          = 1180;
            Height         = 800;
            Background     = Skin.BackdropBrush;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            Styles.AddRange(Skin.Build());

            Content = Build();
            DemoReset();
        }

        private Control Build()
        {
            var root = new Grid
            {
                RowDefinitions = new RowDefinitions("Auto,*"),
                RowSpacing     = 12,
                Margin         = new Thickness(20, 16, 20, 16)
            };

            var header = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*,Auto,*"),
                Children =
                {
                    new StackPanel
                    {
                        Children =
                        {
                            new TextBlock { Text = "RED", FontSize = 10.5, FontWeight = FontWeight.SemiBold, Foreground = RedBrush, HorizontalAlignment = HorizontalAlignment.Center },
                            scoreRed
                        }
                    },
                    banner,
                    new StackPanel
                    {
                        Children =
                        {
                            new TextBlock { Text = "BLUE", FontSize = 10.5, FontWeight = FontWeight.SemiBold, Foreground = BlueBrush, HorizontalAlignment = HorizontalAlignment.Center },
                            scoreBlue
                        }
                    }
                }
            };

            Grid.SetColumn(header.Children[0], 0);
            Grid.SetColumn(banner, 1);
            Grid.SetColumn(header.Children[2], 2);

            var arena = new Border
            {
                Background      = Skin.SurfaceBrush,
                BorderBrush     = Skin.LineBrush,
                BorderThickness = new Thickness(1),
                CornerRadius    = new CornerRadius(16),
                BoxShadow       = Skin.CardShadow,
                Padding         = new Thickness(16),
                Child           = new Border
                {
                    Background      = Skin.BoardBrush,
                    CornerRadius    = new CornerRadius(12),
                    Padding         = new Thickness(8),
                    Child           = new Viewbox
                    {
                        Stretch             = Stretch.Uniform,
                        MaxWidth            = 520,
                        MaxHeight           = 430,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment   = VerticalAlignment.Center,
                        Child               = board
                    }
                }
            };

            var body = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("280,*,280"),
                ColumnSpacing     = 16
            };
            var left  = BuildSide(true);
            var right = BuildSide(false);

            Grid.SetColumn(left, 0);
            Grid.SetColumn(arena, 1);
            Grid.SetColumn(right, 2);

            body.Children.Add(left);
            body.Children.Add(arena);
            body.Children.Add(right);

            Grid.SetRow(header, 0);
            Grid.SetRow(body, 1);
            root.Children.Add(header);
            root.Children.Add(body);

            return root;
        }

        private Control BuildSide(bool red)
        {
            var input = red ? redInput : blueInput;
            var queue = red ? redQueue : blueQueue;
            var bar   = red ? redBar : blueBar;
            var back  = red ? redBarBack : blueBarBack;

            input.KeyDown += (_, args) =>
            {
                if (args.Key != Avalonia.Input.Key.Enter) return;

                DemoSubmit(red);
                args.Handled = true;
            };

            back.Child = bar;

            return new Border
            {
                Background      = Skin.SurfaceBrush,
                BorderBrush     = Skin.LineBrush,
                BorderThickness = new Thickness(1),
                CornerRadius    = new CornerRadius(14),
                Padding         = new Thickness(16),
                Child           = new StackPanel
                {
                    Spacing  = 10,
                    Children =
                    {
                        new TextBlock
                        {
                            Text       = red ? "RED WRITES" : "BLUE WRITES",
                            FontSize   = 10.5,
                            FontWeight = FontWeight.SemiBold,
                            Foreground = red ? RedBrush : BlueBrush
                        },
                        input,
                        new TextBlock { Text = "queued", FontSize = 10, Foreground = Skin.MutedBrush },
                        queue,
                        back,
                        new TextBlock
                        {
                            Text         = "Enter submits · one step per 0.5 s · submit again while the steps land.",
                            FontSize     = 11,
                            Foreground   = Skin.MutedBrush,
                            TextWrapping = TextWrapping.Wrap
                        }
                    }
                }
            };
        }

        public void DemoReset()
        {
            game = DuelLevels.NewGame();
            redSteps.Clear();
            blueSteps.Clear();
            clock = redReady = blueReady = 0;
            over  = false;

            board.Width  = game.Width * (Tile + Gap) + Gap;
            board.Height = game.Height * (Tile + Gap) + Gap;

            banner.Text = "live · no turns · no cooldown · one step every 0.5 s";

            Render();
        }

        /// <summary> How many steps are still waiting to land for a side </summary>
        public int DemoQueued(bool red) => (red ? redSteps : blueSteps).Count;

        /// <summary> True once the duel has a winner </summary>
        public bool DemoOver => over;

        public void DemoType(bool red, string text) => (red ? redInput : blueInput).Text = text;

        /// <summary> Submit what is in the box : the steps queue , they do not land yet </summary>
        public void DemoSubmit(bool red)
        {
            var side   = red ? Side.Red : Side.Blue;

            var policy = (red ? redInput : blueInput).Text ?? string.Empty;
            var queue  = red ? redSteps : blueSteps;
            var turn   = new DuelProtocol(game, side).Evaluate(policy);

            if (!turn.Ok)
            {
                banner.Text = $"{side} rejected : {turn.Error}";

                return;
            }

            foreach (var direction in turn.Moves) queue.Enqueue(direction);

            Render();
        }

        /// <summary> Advance the virtual clock ; a side whose step is due takes it </summary>
        public void DemoAdvance(int ms)
        {
            clock += ms;

            if (!over)
            {
                Step(Side.Red, redSteps, ref redReady);

                if (!over) Step(Side.Blue, blueSteps, ref blueReady);
            }

            Progress();
        }

        private void Step(Side side, Queue<Direction> queue, ref double ready)
        {
            if (queue.Count == 0 || clock < ready) return;

            if (game.PlayFree(side, queue.Peek()))
            {
                queue.Dequeue();
                ready = clock + StepMs;
                Render();
            }
            else
            {
                queue.Clear();
                ready = clock + StepMs;
                banner.Text = $"{side} blocked — the queue was dropped";
            }

            if (game.Winner is { } winner)
            {
                over        = true;
                banner.Text = $"{winner} wins {game.Score(Side.Red)} — {game.Score(Side.Blue)}";
            }
        }

        private void Progress()
        {
            var redPct  = redSteps.Count == 0 ? 0 : Math.Clamp(1 - (redReady - clock) / StepMs, 0, 1);
            var bluePct = blueSteps.Count == 0 ? 0 : Math.Clamp(1 - (blueReady - clock) / StepMs, 0, 1);

            redBar.Width  = 248 * redPct;
            blueBar.Width = 248 * bluePct;

            redQueue.Text  = redSteps.Count == 0 ? "—" : string.Join(" ", redSteps);
            blueQueue.Text = blueSteps.Count == 0 ? "—" : string.Join(" ", blueSteps);
        }

        private void Render()
        {
            scoreRed.Text  = game.Score(Side.Red).ToString();
            scoreBlue.Text = game.Score(Side.Blue).ToString();

            board.Children.Clear();

            for (var y = 0 ; y < game.Height ; y++)
            {
                for (var x = 0 ; x < game.Width ; x++)
                {
                    var cell = Cell(x, y);

                    Canvas.SetLeft(cell, Gap + x * (Tile + Gap));
                    Canvas.SetTop(cell, Gap + y * (Tile + Gap));
                    board.Children.Add(cell);
                }
            }

            Progress();
        }

        private Control Cell(int x, int y)
        {
            var square = game[x, y];

            var tile = new Border
            {
                Width        = Tile,
                Height       = Tile,
                CornerRadius = new CornerRadius(8),
                Background   = square switch
                {
                    Square.Wall     => Skin.WallBrush
                  , Square.RedGoal  => RedGoalBg
                  , Square.BlueGoal => BlueGoalBg
                  , _               => Skin.FloorBrush
                }
            };

            if (square is Square.RedGoal or Square.BlueGoal)
            {
                tile.Child = new Border
                {
                    Width             = game.HasBox(x, y) ? 32 : 18,
                    Height            = game.HasBox(x, y) ? 32 : 18,
                    CornerRadius      = new CornerRadius(game.HasBox(x, y) ? 7 : 9),
                    Background        = game.HasBox(x, y) ? square == Square.RedGoal ? RedBrush : BlueBrush : null,
                    BorderBrush       = square == Square.RedGoal ? RedBrush : BlueBrush,
                    BorderThickness   = new Thickness(game.HasBox(x, y) ? 0 : 2),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment   = VerticalAlignment.Center
                };
            }
            else if (game.HasBox(x, y))
            {
                tile.Child = new Border
                {
                    Width             = 32,
                    Height            = 32,
                    CornerRadius      = new CornerRadius(7),
                    Background        = Skin.BoxBrush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment   = VerticalAlignment.Center
                };
            }

            if (game.Red.X == x && game.Red.Y == y) tile.Child = Piece(RedBrush);
            if (game.Blue.X == x && game.Blue.Y == y) tile.Child = Piece(BlueBrush);

            return tile;
        }

        private static Control Piece(IBrush brush) => new Border
        {
            Width               = 28,
            Height              = 28,
            CornerRadius        = new CornerRadius(14),
            Background          = brush,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment   = VerticalAlignment.Center
        };
    }
}
