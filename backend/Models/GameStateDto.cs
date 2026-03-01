namespace backendAPI.Models
{
    /// <summary>
    /// Response DTOs for the Game API.
    /// Request DTOs live in RequestModels.cs; session/history types in GameSessionModels.cs.
    /// </summary>

    public class GameStateDto
    {
        public string PlayerUsername { get; set; } = string.Empty;
        public int Level { get; set; }
        public int[][] Board { get; set; } = Array.Empty<int[]>();
        public int CurrentNumber { get; set; }
        /// <summary>Next number to place (US3: displayed to player, not auto-placed).</summary>
        public int NextNumberToPlace { get; set; }
        public string StartTime { get; set; } = string.Empty;
        public int Score { get; set; }
        public int? LastRow { get; set; }
        public int? LastCol { get; set; }
        public bool IsValid { get; set; } = true;
        public bool HasWon { get; set; }
        public int? TimeLimitSeconds { get; set; }
        public int ElapsedSeconds { get; set; }
        public int TimeRemainingSeconds { get; set; }
        public bool IsOvertime { get; set; }
    }

    public class PlaceNumberResponse
    {
        public bool Success { get; set; }
        public bool IsValid { get; set; }
        public GameStateDto? GameState { get; set; }
        public string? ErrorMessage { get; set; }
    }

    /// <summary>
    /// US13: Result of a solve attempt.
    /// SolutionFound=false means no valid path exists even from a clean board.
    /// RequiredClear=true means the current board had no solution; SolutionBoard is a fresh solution
    /// computed after clearing all player moves.
    /// </summary>
    public class SolutionResponse
    {
        public bool SolutionFound { get; set; }
        /// <summary>True when the current board state has no solution; the board was reset to find this path.</summary>
        public bool RequiredClear { get; set; }
        /// <summary>The fully completed board showing all number placements.</summary>
        public int[][]? SolutionBoard { get; set; }
    }
}
