namespace backendAPI.Models
{
    /// <summary>
    /// In-memory session state for an active game, grouped with its move history type.
    /// Extracted from GameStateService to keep tightly coupled session objects together.
    /// </summary>
    public class GameSession
    {
        public string GameId { get; set; } = string.Empty;
        public string PlayerUsername { get; set; } = string.Empty;
        public int Level { get; set; }
        public GameLogic GameLogic { get; set; } = new();
        public DateTime StartTime { get; set; }
        public int? TimeLimitSeconds { get; set; }
        /// <summary>Accumulated score from previous levels; current level score is in GameLogic.</summary>
        public int BaseScore { get; set; } = 0;
        public Stack<MoveHistory> MoveHistory { get; set; } = new();
        /// <summary>Row where the first number (1) was placed in Level 1 / Level 3. Level 2: row of number 25 in inner grid.</summary>
        public int FirstNumberRow { get; set; } = -1;
        /// <summary>Col where the first number (1) was placed in Level 1 / Level 3. Level 2: col of number 25 in inner grid.</summary>
        public int FirstNumberCol { get; set; } = -1;
        /// <summary>Board snapshots for replay (initial board + each successful move).</summary>
        public List<int[][]> ReplayBoards { get; set; } = new();
    }

    /// <summary>Snapshot of board state saved before each move to support unlimited undo (US5).</summary>
    public class MoveHistory
    {
        public int[,] Board { get; set; } = new int[0, 0];
        public int CurrentNumber { get; set; }
        public int Score { get; set; }
        public int LastRow { get; set; }
        public int LastCol { get; set; }
        public int Level { get; set; }
    }
}
