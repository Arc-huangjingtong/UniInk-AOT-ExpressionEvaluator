using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Arc.UniInk.Sample.Sokoban.Core;

namespace Arc.UniInk.Sample.Sokoban.App
{
    /// <summary> The duel board : two agents , one arena , one turn at a time </summary>
    public sealed class DuelWindow : Window
    {
        private const double Tile = 52;
        private const double Gap  = 3;

        private static readonly IBrush RedGoals  = new SolidColorBrush(Color.Parse("#3A1F26"));
        private static readonly IBrush BlueGoals = new SolidColorBrush(Color.Parse("#1D2B44"));
        private static readonly IBrush RedPiece  = new SolidColorBrush(Color.Parse("#E0525C"));
        private static readonly IBrush BluePiece = new SolidColorBrush(Color.Parse("#4C8DFF"));

        private readonly Canvas    board    = new();
        private readonly TextBlock scoreRed = new() { FontSize = 26, FontWeight = FontWeight.Bold, Foreground = RedPiece, HorizontalAlignment = HorizontalAlignment.Center };
        private readonly TextBlock scoreBlue = new() { FontSize = 26, FontWeight = FontWeight.Bold, Foreground = BluePiece, HorizontalAlignment = HorizontalAlignment.Center };
        private readonly TextBlock turnText = new() { FontSize = 11.5, Foreground = Skin.MutedBrush, HorizontalAlignment = HorizontalAlignment.Center };
        private readonly TextBlock whoWrites = new() { Text = "EXPRESSION", FontSize = 10.5, FontWeight = FontWeight.SemiBold, Foreground = Skin.MutedBrush, Margin = new Thickness(0, 0, 0, 8) };
        private readonly TextBlock expression = new() { FontFamily = Skin.Mono, FontSize = 13, Foreground = Skin.InkBrush, TextWrapping = TextWrapping.Wrap, MinHeight = 66 };
        private readonly TextBlock status   = new() { FontSize = 12.5, FontWeight = FontWeight.Medium };
        private readonly TextBlock detail   = new() { FontSize = 11.5, Foreground = Skin.MutedBrush, TextWrapping = TextWrapping.Wrap };

        private DuelGame game;

        public DuelWindow()
        {
            Title          = "UniInk Duel";
            Width          = 1080;
            Height         = 720;
            Background     = Skin.BackdropBrush;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            Styles.AddRange(Skin.Build());

            Content = Build();
            DemoReset();
        }

        private Control Build()
        {
            var red = new StackPanel
            {
                Spacing  = 0,
                Children =
                {
                    new TextBlock { Text = "RED", FontSize = 10.5, FontWeight = FontWeight.SemiBold, Foreground = RedPiece, HorizontalAlignment = HorizontalAlignment.Center },
                    scoreRed
                }
            };

            var blue = new StackPanel
            {
                Spacing  = 0,
                Children =
                {
                    new TextBlock { Text = "BLUE", FontSize = 10.5, FontWeight = FontWeight.SemiBold, Foreground = BluePiece, HorizontalAlignment = HorizontalAlignment.Center },
                    scoreBlue
                }
            };

            var header = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
                ColumnSpacing     = 24,
                Children          = { red, turnText, blue }
            };

            Grid.SetColumn(red, 0);
            Grid.SetColumn(turnText, 1);
            Grid.SetColumn(blue, 2);

            var boardCard = new Border
            {
                Background      = Skin.SurfaceBrush,
                BorderBrush     = Skin.LineBrush,
                BorderThickness = new Thickness(1),
                CornerRadius    = new CornerRadius(16),
                BoxShadow       = Skin.CardShadow,
                Padding         = new Thickness(18),
                Child           = new Border
                {
                    Background      = Skin.BoardBrush,
                    CornerRadius    = new CornerRadius(12),
                    Padding         = new Thickness(10),
                    Child           = new Viewbox
                    {
                        Stretch             = Stretch.Uniform,
                        MaxWidth            = 560,
                        MaxHeight           = 500,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment   = VerticalAlignment.Center,
                        Child               = board
                    }
                }
            };

            var side = new Border
            {
                Background      = Skin.SurfaceBrush,
                BorderBrush     = Skin.LineBrush,
                BorderThickness = new Thickness(1),
                CornerRadius    = new CornerRadius(16),
                BoxShadow       = Skin.SoftShadow,
                Padding         = new Thickness(20),
                Child           = new StackPanel
                {
                    Spacing  = 14,
                    Children =
                    {
                        whoWrites,
                        new Border
                        {
                            Background      = new SolidColorBrush(Color.Parse("#12161D")),
                            BorderBrush     = Skin.LineBrush,
                            BorderThickness = new Thickness(1),
                            CornerRadius    = new CornerRadius(10),
                            Padding         = new Thickness(12, 10),
                            Child           = expression
                        },
                        new Border
                        {
                            Background      = Skin.SurfaceAltBrush,
                            CornerRadius    = new CornerRadius(10),
                            Padding         = new Thickness(12, 10),
                            Child           = new StackPanel { Spacing = 3, Children = { status, detail } }
                        },
                        new TextBlock
                        {
                            Text         = "Each turn one expression , one direction . An illegal answer burns the turn . " +
                                           "First side to two boxes on its own goals wins .",
                            FontSize     = 11.5,
                            Foreground   = Skin.MutedBrush,
                            TextWrapping = TextWrapping.Wrap
                        }
                    }
                }
            };

            var body = new Grid { ColumnDefinitions = new ColumnDefinitions("*,380"), ColumnSpacing = 18 };
            Grid.SetColumn(boardCard, 0);
            Grid.SetColumn(side, 1);
            body.Children.Add(boardCard);
            body.Children.Add(side);

            var root = new Grid
            {
                RowDefinitions = new RowDefinitions("Auto,*,Auto"),
                RowSpacing     = 16,
                Margin         = new Thickness(22, 18, 22, 18)
            };

            Grid.SetRow(header, 0);
            Grid.SetRow(body, 1);
            root.Children.Add(header);
            root.Children.Add(body);

            return root;
        }

        public void DemoReset()
        {
            game = DuelLevels.NewGame();

            board.Width  = game.Width * (Tile + Gap) + Gap;
            board.Height = game.Height * (Tile + Gap) + Gap;

            DemoClear("waiting for the first turn");
            Render();
        }

        public void DemoClear(string text)
        {
            expression.Text = string.Empty;
            status.Text     = text;
            detail.Text     = string.Empty;
            status.Foreground = Skin.MutedBrush;
        }

        public void DemoSetExpression(string text) => expression.Text = text;

        /// <summary> Colour the panel by the side that is writing </summary>
        public void DemoWriting(Side side)
        {
            whoWrites.Text       = side == Side.Red ? "RED IS WRITING" : "BLUE IS WRITING";
            whoWrites.Foreground = side == Side.Red ? RedPiece : BluePiece;
        }

        public void DemoThink(int phase)
        {
            var side = game.Turn == Side.Red ? "RED" : "BLUE";
            var dots = new string('。', phase + 1);

            status.Text       = $"{side} 【{dots}】 thinking";
            status.Foreground = game.Turn == Side.Red ? RedPiece : BluePiece;
            detail.Text       = $"move {game.Moves + 1} · red {game.Score(Side.Red)} — {game.Score(Side.Blue)} blue";
        }

        public string DemoTurn => game.Turn == Side.Red ? "Red" : "Blue";

        /// <summary> Play a whole turn : the steps of one expression , then the turn ends </summary>
        public bool DemoPlayTurn(string steps)
        {
            var side  = game.Turn;
            var played = 0;

            foreach (var step in steps)
            {
                if (step == '-') break;

                if (!game.Play(side, (Direction)"URDL".IndexOf(step))) break;

                played++;
            }

            game.EndTurn();
            Render();

            status.Text       = played == 0
                                    ? $"{side} is blocked — turn burned"
                                    : $"{side} played {played} step{(played == 1 ? string.Empty : "s")} · {steps}";
            status.Foreground = side == Side.Red ? RedPiece : BluePiece;
            detail.Text       = $"red {game.Score(Side.Red)} — {game.Score(Side.Blue)} blue · move {game.Moves}";

            return played > 0;
        }

        public void DemoBanner(string text, bool winner)
        {
            status.Text       = text;
            status.Foreground = winner ? Skin.SuccessBrush : Skin.MutedBrush;
        }

        private void Render()
        {
            board.Children.Clear();

            scoreRed.Text  = game.Score(Side.Red).ToString();
            scoreBlue.Text = game.Score(Side.Blue).ToString();
            turnText.Text  = $"move {game.Moves} of {DuelGame.MaxTurns} · {(game.Winner is { } w ? $"{w} leads" : "in play")}";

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
                  , Square.RedGoal  => RedGoals
                  , Square.BlueGoal => BlueGoals
                  , _               => Skin.FloorBrush
                }
            };

            if (square is Square.RedGoal or Square.BlueGoal)
            {
                var ring = new Border
                {
                    Width             = 20,
                    Height            = 20,
                    CornerRadius      = new CornerRadius(10),
                    BorderThickness   = new Thickness(2),
                    BorderBrush       = square == Square.RedGoal ? RedPiece : BluePiece,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment   = VerticalAlignment.Center
                };

                if (game.HasBox(x, y))
                {
                    ring.Width           = 34;
                    ring.Height          = 34;
                    ring.CornerRadius    = new CornerRadius(7);
                    ring.BorderThickness = new Thickness(0);
                    ring.Background      = square == Square.RedGoal ? RedPiece : BluePiece;
                }

                tile.Child = ring;
            }
            else if (game.HasBox(x, y))
            {
                tile.Child = new Border
                {
                    Width             = 34,
                    Height            = 34,
                    CornerRadius      = new CornerRadius(7),
                    Background        = Skin.BoxBrush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment   = VerticalAlignment.Center,
                    Child             = new Border
                    {
                        Height            = 6,
                        Margin            = new Thickness(5, 4, 5, 0),
                        VerticalAlignment = VerticalAlignment.Top,
                        CornerRadius      = new CornerRadius(3),
                        Background        = Skin.BoxTopBrush
                    }
                };
            }

            if (game.Red.X == x && game.Red.Y == y) tile.Child = Piece(RedPiece);
            if (game.Blue.X == x && game.Blue.Y == y) tile.Child = Piece(BluePiece);

            return tile;
        }

        private static Control Piece(IBrush brush) => new Border
        {
            Width               = 30,
            Height              = 30,
            CornerRadius        = new CornerRadius(15),
            Background          = brush,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment   = VerticalAlignment.Center
        };
    }
}
