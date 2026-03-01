using backendAPI.Models;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace backendAPI
{
    public class GameLogService
    {
        private readonly string _logsDirectory = "logs";
        private readonly GameSettings _gameSettings;

        public GameLogService(IOptions<GameSettings> gameSettings)
        {
            _gameSettings = gameSettings?.Value ?? new GameSettings();
            if (!Directory.Exists(_logsDirectory))
            {
                Directory.CreateDirectory(_logsDirectory);
            }
        }

        /// <summary>Returns which levels the player has completed and total score (from logs).</summary>
        public ProgressDto GetProgress(string username)
        {
            var completed = new HashSet<int>();
            int totalScore = 0;
            foreach (var log in ReadAllLogs())
            {
                if (!string.Equals(log.PlayerUsername?.Trim(), username?.Trim(), StringComparison.OrdinalIgnoreCase))
                    continue;

                if (log.Level >= 1 && log.Level <= 3)
                    completed.Add(log.Level);

                totalScore += log.Score ?? 0;
            }

            return new ProgressDto
            {
                Level1Completed = completed.Contains(1),
                Level2Completed = completed.Contains(2),
                Level3Completed = completed.Contains(3),
                TotalScore = totalScore
            };
        }

        /// <summary>Returns the most recent completed game state for viewing.</summary>
        public GameStateDto? GetCompletedGame(string username, int level)
        {
            GameLogDto? best = null;
            DateTime? bestTime = null;

            foreach (var log in ReadAllLogs())
            {
                if (log.Level != level) continue;
                if (!string.Equals(log.PlayerUsername?.Trim(), username?.Trim(), StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!DateTime.TryParse(log.CompletedAt, out var dt)) continue;
                if (bestTime == null || dt > bestTime)
                {
                    best = log;
                    bestTime = dt;
                }
            }

            if (best == null) return null;

            (int row, int col) pos25 = (-1, -1);
            var board = best.Board;
            for (int r = 0; r < board.Length; r++)
            {
                for (int c = 0; c < board[r].Length; c++)
                {
                    if (board[r][c] == 25) { pos25 = (r, c); break; }
                }
                if (pos25.row >= 0) break;
            }

            var timeLimit = _gameSettings.TimeLimits.GetTimeLimitForLevel(best.Level);
            var elapsed = best.Duration;
            var timeRemaining = timeLimit.HasValue ? Math.Max(0, timeLimit.Value - elapsed) : 0;
            var isOvertime = timeLimit.HasValue && elapsed > timeLimit.Value;

            return new GameStateDto
            {
                PlayerUsername = best.PlayerUsername ?? string.Empty,
                Level = best.Level,
                Board = best.Board ?? Array.Empty<int[]>(),
                CurrentNumber = 25,
                NextNumberToPlace = 25,
                StartTime = best.CompletedAt,
                Score = best.Score ?? 0,
                LastRow = pos25.row >= 0 ? pos25.row : null,
                LastCol = pos25.col >= 0 ? pos25.col : null,
                IsValid = true,
                HasWon = true,
                TimeLimitSeconds = timeLimit,
                ElapsedSeconds = elapsed,
                TimeRemainingSeconds = timeRemaining,
                IsOvertime = isOvertime
            };
        }

        /// <summary>Returns top players ranked by accumulated score across all completed games.</summary>
        public List<LeaderboardEntryDto> GetLeaderboard(int limit = 10)
        {
            if (limit <= 0) limit = 10;

            var byUser = new Dictionary<string, (string DisplayName, int TotalScore, int GamesCompleted)>(
                StringComparer.OrdinalIgnoreCase);

            foreach (var log in ReadAllLogs())
            {
                if (string.IsNullOrWhiteSpace(log.PlayerUsername))
                    continue;

                var key = log.PlayerUsername.Trim();
                var score = log.Score ?? 0;

                if (!byUser.TryGetValue(key, out var current))
                    byUser[key] = (key, score, 1);
                else
                    byUser[key] = (current.DisplayName, current.TotalScore + score, current.GamesCompleted + 1);
            }

            var ranked = byUser
                .Select(kvp => new LeaderboardEntryDto
                {
                    Username = kvp.Value.DisplayName,
                    TotalScore = kvp.Value.TotalScore,
                    GamesCompleted = kvp.Value.GamesCompleted
                })
                .OrderByDescending(x => x.TotalScore)
                .ThenByDescending(x => x.GamesCompleted)
                .ThenBy(x => x.Username, StringComparer.OrdinalIgnoreCase)
                .Take(limit)
                .ToList();

            for (int i = 0; i < ranked.Count; i++)
                ranked[i].Rank = i + 1;

            return ranked;
        }

        /// <summary>Returns replay boards for the player's most recent completed game at the requested level.</summary>
        public ReplayDto? GetCompletedReplay(string username, int level)
        {
            GameLogDto? best = null;
            DateTime? bestTime = null;

            foreach (var log in ReadAllLogs())
            {
                if (log.Level != level) continue;
                if (!string.Equals(log.PlayerUsername?.Trim(), username?.Trim(), StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!DateTime.TryParse(log.CompletedAt, out var dt)) continue;
                if (bestTime == null || dt > bestTime)
                {
                    best = log;
                    bestTime = dt;
                }
            }

            if (best == null) return null;

            var replayBoards = best.ReplayBoards;
            if (replayBoards == null || replayBoards.Length == 0)
            {
                replayBoards = best.Board is { Length: > 0 }
                    ? new[] { best.Board }
                    : Array.Empty<int[][]>();
            }

            return new ReplayDto
            {
                PlayerUsername = best.PlayerUsername ?? string.Empty,
                Level = best.Level,
                CompletedAt = best.CompletedAt,
                Score = best.Score,
                Duration = best.Duration,
                ReplayBoards = replayBoards
            };
        }

        public void LogGameCompletion(GameSession session, int duration, int finalScore)
        {
            var board = session.GameLogic.GetBoard();
            int rows = session.GameLogic.GetBoardRows();
            int cols = session.GameLogic.GetBoardCols();
            var boardArray = new int[rows][];
            for (int i = 0; i < rows; i++)
            {
                boardArray[i] = new int[cols];
                for (int j = 0; j < cols; j++)
                {
                    boardArray[i][j] = board[i, j];
                }
            }

            var log = new GameLogDto
            {
                PlayerUsername = session.PlayerUsername,
                CompletedAt = DateTime.UtcNow.ToString("O"),
                Duration = duration,
                Level = session.Level,
                Score = finalScore,
                Board = boardArray,
                ReplayBoards = session.ReplayBoards.Count > 0
                    ? session.ReplayBoards.Select(CloneBoard).ToArray()
                    : new[] { boardArray }
            };

            var fileName = $"game_log_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{session.GameId}.json";
            var filePath = Path.Combine(_logsDirectory, fileName);

            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };

            var json = JsonSerializer.Serialize(log, options);
            File.WriteAllText(filePath, json);
        }

        private IEnumerable<GameLogDto> ReadAllLogs()
        {
            var files = Directory.GetFiles(_logsDirectory, "game_log_*.json");
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            foreach (var file in files)
            {
                GameLogDto? log = null;
                try
                {
                    var json = File.ReadAllText(file);
                    log = JsonSerializer.Deserialize<GameLogDto>(json, options);
                }
                catch
                {
                    // skip invalid files
                }

                if (log != null)
                    yield return log;
            }
        }

        private static int[][] CloneBoard(int[][] board)
        {
            var rows = board.Length;
            var clone = new int[rows][];
            for (int r = 0; r < rows; r++)
            {
                var cols = board[r].Length;
                clone[r] = new int[cols];
                Array.Copy(board[r], clone[r], cols);
            }
            return clone;
        }
    }
}
