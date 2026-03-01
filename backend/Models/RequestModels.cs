namespace backendAPI.Models
{
    /// <summary>All inbound request DTOs for the Game API, grouped by concern.</summary>

    public class NewGameRequest
    {
        public string PlayerUsername { get; set; } = string.Empty;
        public int Level { get; set; } = 1;
        /// <summary>Optional. When Level=2, use this 5x5 board as inner grid (from completed Level 1).</summary>
        public int[][]? Level1Board { get; set; }
        /// <summary>Optional. When Level=3, use this 7x7 board – outer ring kept, inner cleared except 1.</summary>
        public int[][]? Level2Board { get; set; }
        /// <summary>Optional time limit override in seconds (0 = use config, null = no limit).</summary>
        public int? TimeLimitSeconds { get; set; }
    }

    public class PlaceNumberRequest
    {
        public string GameId { get; set; } = string.Empty;
        public int Row { get; set; }
        public int Col { get; set; }
    }

    public class UndoRequest
    {
        public string GameId { get; set; } = string.Empty;
        /// <summary>Number of moves to undo (default 1). US5: undo as many as wanted.</summary>
        public int Count { get; set; } = 1;
    }

    public class ClearBoardRequest
    {
        public string GameId { get; set; } = string.Empty;
        /// <summary>True = keep 1 in same cell; False = randomly re-allocate 1. US4.</summary>
        public bool KeepOneInPlace { get; set; } = true;
    }

    public class ExpandLevel2Request
    {
        public string GameId { get; set; } = string.Empty;
    }

    public class ExpandLevel3Request
    {
        public string GameId { get; set; } = string.Empty;
    }
}
