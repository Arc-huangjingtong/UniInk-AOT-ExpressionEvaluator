namespace Arc.UniInk.Sample.Sokoban.Core
{
    /// <summary> The symmetric arena : 180 degree rotation , three boxes in the middle , goals against each wall </summary>
    public static class DuelLevels
    {
        /// <summary>
        /// `#` wall , ` ` floor , `r` red goal , `b` blue goal , `R` / `B` the players , `$` a box .
        /// Rotating the board 180 degrees swaps red and blue , so neither side starts closer to a box .
        /// </summary>
        public static readonly string[] Arena =
        {
            "###########"
          , "#         #"
          , "#r    $   #"
          , "#rR       #"
          , "#r   $   b#"
          , "#       Bb#"
          , "#   $    b#"
          , "#         #"
          , "###########"
        };

        public static DuelGame NewGame() => new(Arena);
    }
}
