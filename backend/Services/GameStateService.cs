using backendAPI.Models;
using Microsoft.Extensions.Options;
using System.Collections.Concurrent;

namespace backendAPI
{
    /// <summary>
    /// In-memory game session manager.
    /// Session and history types are defined in Models/GameSessionModels.cs.
    /// </summary>
    public class GameStateService
    {
        private readonly ConcurrentDictionary<string, GameSession> _sessions = new();
        private readonly Random _random = new();
        private readonly GameSettings _gameSettings;

        public GameStateService(IOptions<GameSettings> gameSettings)
        {
            _gameSettings = gameSettings.Value;
        }

        public string CreateNewGame(NewGameRequest request)
        {
            string playerUsername = request.PlayerUsername;
            int level = request.Level;
            int[][]? level1Board = request.Level1Board;
            int[][]? level2Board = request.Level2Board;

            if (level < 1 || level > 3)
                level = 1;
            var gameId = Guid.NewGuid().ToString();

            int? timeLimit = null;
            if (request.TimeLimitSeconds.HasValue && request.TimeLimitSeconds.Value > 0)
                timeLimit = request.TimeLimitSeconds.Value;
            else
                timeLimit = _gameSettings.TimeLimits.GetTimeLimitForLevel(level);

            var session = new GameSession
            {
                GameId = gameId,
                PlayerUsername = playerUsername,
                Level = level,
                StartTime = DateTime.UtcNow,
                TimeLimitSeconds = timeLimit,
                BaseScore = 0
            };

            if (level == 1)
            {
                session.GameLogic.InitializeNewGame();
                var row = _random.Next(0, 5);
                var col = _random.Next(0, 5);
                session.GameLogic.PlaceFirstNumber(row, col);
                session.FirstNumberRow = row;
                session.FirstNumberCol = col;
            }
            else if (level == 2)
            {
                var inner5x5 = TryParseLevel1Board(level1Board);
                if (inner5x5 != null)
                    session.GameLogic.InitializeLevel2FromInnerBoard(inner5x5);
                else
                    session.GameLogic.InitializeLevel2Game(_random);
                var board = session.GameLogic.GetBoard();
                for (int r = 1; r <= 5; r++)
                {
                    for (int c = 1; c <= 5; c++)
                    {
                        if (board[r, c] == 25)
                        {
                            session.FirstNumberRow = r;
                            session.FirstNumberCol = c;
                            break;
                        }
                    }
                    if (session.FirstNumberRow >= 0) break;
                }
            }
            else if (level == 3)
            {
                var board7x7 = TryParseLevel2Board(level2Board);
                if (board7x7 != null)
                    session.GameLogic.InitializeLevel3FromLevel2Board(board7x7);
                else
                    session.GameLogic.InitializeLevel3Game(_random);
                var board = session.GameLogic.GetBoard();
                for (int r = 1; r <= 5; r++)
                {
                    for (int c = 1; c <= 5; c++)
                    {
                        if (board[r, c] == 1)
                        {
                            session.FirstNumberRow = r;
                            session.FirstNumberCol = c;
                            break;
                        }
                    }
                    if (session.FirstNumberRow >= 0) break;
                }
            }

            session.ReplayBoards.Add(ConvertToJaggedArray(
                session.GameLogic.GetBoard(),
                session.GameLogic.GetBoardRows(),
                session.GameLogic.GetBoardCols()
            ));
            _sessions[gameId] = session;
            return gameId;
        }

        /// <summary>Expand current game to Level 2 after Level 1 is won.</summary>
        public bool ExpandToLevel2(string gameId)
        {
            var session = GetSession(gameId);
            if (session == null || session.Level != 1 || !session.GameLogic.HasWon())
                return false;
            if (!session.GameLogic.ExpandToLevel2())
                return false;
            session.Level = 2;
            session.BaseScore = 0;
            session.StartTime = DateTime.UtcNow;
            session.TimeLimitSeconds = _gameSettings.TimeLimits.GetTimeLimitForLevel(2);
            session.MoveHistory.Clear();
            session.ReplayBoards.Clear();
            session.ReplayBoards.Add(ConvertToJaggedArray(
                session.GameLogic.GetBoard(),
                session.GameLogic.GetBoardRows(),
                session.GameLogic.GetBoardCols()
            ));
            return true;
        }

        /// <summary>Expand current game to Level 3 after Level 2 is won.</summary>
        public bool ExpandToLevel3(string gameId)
        {
            var session = GetSession(gameId);
            if (session == null || session.Level != 2 || !session.GameLogic.HasWon())
                return false;
            if (!session.GameLogic.ExpandToLevel3())
                return false;
            session.Level = 3;
            session.BaseScore = 0;
            session.StartTime = DateTime.UtcNow;
            session.TimeLimitSeconds = _gameSettings.TimeLimits.GetTimeLimitForLevel(3);
            session.MoveHistory.Clear();
            session.ReplayBoards.Clear();
            session.ReplayBoards.Add(ConvertToJaggedArray(
                session.GameLogic.GetBoard(),
                session.GameLogic.GetBoardRows(),
                session.GameLogic.GetBoardCols()
            ));
            return true;
        }

        private static int[,]? TryParseLevel1Board(int[][]? arr)
        {
            if (arr == null || arr.Length != 5) return null;
            for (int i = 0; i < 5; i++)
                if (arr[i] == null || arr[i].Length != 5) return null;
            var board = new int[5, 5];
            var seen = new HashSet<int>();
            for (int r = 0; r < 5; r++)
                for (int c = 0; c < 5; c++)
                {
                    int v = arr[r][c];
                    if (v < 1 || v > 25 || !seen.Add(v)) return null;
                    board[r, c] = v;
                }
            return seen.Count == 25 ? board : null;
        }

        private static int[,]? TryParseLevel2Board(int[][]? arr)
        {
            if (arr == null || arr.Length != 7) return null;
            for (int i = 0; i < 7; i++)
                if (arr[i] == null || arr[i].Length != 7) return null;
            var board = new int[7, 7];
            var outerSeen = new HashSet<int>();
            bool hasOne = false;
            for (int r = 0; r < 7; r++)
                for (int c = 0; c < 7; c++)
                {
                    int v = arr[r][c];
                    bool isOuter = r == 0 || r == 6 || c == 0 || c == 6;
                    if (isOuter)
                    {
                        if (v < 2 || v > 25 || !outerSeen.Add(v)) return null;
                    }
                    else
                    {
                        if (v == 1) hasOne = true;
                    }
                    board[r, c] = v;
                }
            return outerSeen.Count == 24 && hasOne ? board : null;
        }

        public GameSession? GetSession(string gameId)
        {
            return _sessions.TryGetValue(gameId, out var session) ? session : null;
        }

        public GameStateDto GetGameState(string gameId)
        {
            var session = GetSession(gameId);
            if (session == null)
                throw new KeyNotFoundException("Game not found");

            var board = session.GameLogic.GetBoard();
            int rows = session.GameLogic.GetBoardRows();
            int cols = session.GameLogic.GetBoardCols();
            var boardArray = ConvertToJaggedArray(board, rows, cols);

            var elapsed = (int)(DateTime.UtcNow - session.StartTime).TotalSeconds;
            int timeRemaining = 0;
            bool isOvertime = false;
            if (session.TimeLimitSeconds.HasValue)
            {
                timeRemaining = session.TimeLimitSeconds.Value - elapsed;
                isOvertime = timeRemaining < 0;
            }

            int currentLevelScore = session.GameLogic.GetScore();
            int totalScore = session.BaseScore + currentLevelScore;

            return new GameStateDto
            {
                PlayerUsername = session.PlayerUsername,
                Level = session.GameLogic.GetLevel(),
                Board = boardArray,
                CurrentNumber = session.GameLogic.GetCurrentNumber(),
                NextNumberToPlace = session.GameLogic.GetCurrentNumber(),
                StartTime = session.StartTime.ToString("O"),
                Score = totalScore,
                LastRow = session.GameLogic.GetLastRow() >= 0 ? session.GameLogic.GetLastRow() : null,
                LastCol = session.GameLogic.GetLastCol() >= 0 ? session.GameLogic.GetLastCol() : null,
                HasWon = session.GameLogic.HasWon(),
                TimeLimitSeconds = session.TimeLimitSeconds,
                ElapsedSeconds = elapsed,
                TimeRemainingSeconds = Math.Max(0, timeRemaining),
                IsOvertime = isOvertime
            };
        }

        public int CalculateFinalScore(string gameId)
        {
            var session = GetSession(gameId);
            if (session == null) return 0;

            int currentLevelScore = session.GameLogic.GetScore();
            int totalBaseScore = session.BaseScore + currentLevelScore;

            if (!session.TimeLimitSeconds.HasValue)
                return totalBaseScore;

            var elapsed = (int)(DateTime.UtcNow - session.StartTime).TotalSeconds;
            int timeDiff = session.TimeLimitSeconds.Value - elapsed;
            return totalBaseScore + timeDiff;
        }

        public PlaceNumberResponse PlaceNumber(string gameId, int row, int col)
        {
            var session = GetSession(gameId);
            if (session == null)
                return new PlaceNumberResponse { Success = false, ErrorMessage = "Game not found" };

            int rows = session.GameLogic.GetBoardRows();
            int cols = session.GameLogic.GetBoardCols();
            var currentBoard = session.GameLogic.GetBoard();
            var boardCopy = new int[rows, cols];
            Array.Copy(currentBoard, boardCopy, rows * cols);

            var history = new MoveHistory
            {
                Board = boardCopy,
                CurrentNumber = session.GameLogic.GetCurrentNumber(),
                Score = session.GameLogic.GetScore(),
                LastRow = session.GameLogic.GetLastRow(),
                LastCol = session.GameLogic.GetLastCol(),
                Level = session.GameLogic.GetLevel()
            };

            bool success = session.GameLogic.PlaceNumber(row, col);

            if (!success)
                return new PlaceNumberResponse
                {
                    Success = false,
                    IsValid = false,
                    GameState = GetGameState(gameId),
                    ErrorMessage = "Invalid placement"
                };

            session.MoveHistory.Push(history);
            session.ReplayBoards.Add(ConvertToJaggedArray(
                session.GameLogic.GetBoard(),
                session.GameLogic.GetBoardRows(),
                session.GameLogic.GetBoardCols()
            ));
            return new PlaceNumberResponse { Success = true, IsValid = true, GameState = GetGameState(gameId) };
        }

        /// <summary>Undo the last count moves (default 1). Returns true if at least one move was undone.</summary>
        public bool Undo(string gameId, int count = 1)
        {
            var session = GetSession(gameId);
            if (session == null || count <= 0) return false;
            int undone = 0;
            while (session.MoveHistory.Count > 0 && undone < count)
            {
                var history = session.MoveHistory.Pop();
                session.GameLogic.LoadGame(
                    history.Board,
                    history.CurrentNumber,
                    history.Score,
                    history.LastRow,
                    history.LastCol,
                    history.Level
                );
                session.Level = history.Level;
                undone++;
            }
            if (undone > 0)
            {
                int undoneCount = undone;
                while (undoneCount-- > 0 && session.ReplayBoards.Count > 1)
                    session.ReplayBoards.RemoveAt(session.ReplayBoards.Count - 1);
                session.GameLogic.ApplyUndoPenalty(undone);
            }
            return undone > 0;
        }

        /// <summary>Clear board. Level 1: optional keep 1. Level 2/3: clear played cells only.</summary>
        public bool ClearBoard(string gameId, bool keepOneInPlace = true)
        {
            var session = GetSession(gameId);
            if (session == null) return false;

            session.GameLogic.ClearBoard(keepOneInPlace, keepOneInPlace ? null : _random);

            if (session.GameLogic.GetLevel() == 1 && !keepOneInPlace)
            {
                session.FirstNumberRow = session.GameLogic.GetLastRow();
                session.FirstNumberCol = session.GameLogic.GetLastCol();
            }

            session.MoveHistory.Clear();
            session.ReplayBoards.Clear();
            session.ReplayBoards.Add(ConvertToJaggedArray(
                session.GameLogic.GetBoard(),
                session.GameLogic.GetBoardRows(),
                session.GameLogic.GetBoardCols()
            ));
            return true;
        }

        /// <summary>
        /// US13: Compute a solution for the current game.
        /// First attempts to solve from the current board state (unfinished cells only).
        /// If that fails, solves from the initial board position (RequiredClear = true).
        /// </summary>
        public SolutionResponse GetSolution(string gameId)
        {
            var session = GetSession(gameId);
            if (session == null) return new SolutionResponse { SolutionFound = false };

            int rows = session.GameLogic.GetBoardRows();
            int cols = session.GameLogic.GetBoardCols();

            // Try solving from current state
            var solutionBoard = session.GameLogic.SolveFromCurrent();
            if (solutionBoard != null)
                return new SolutionResponse
                {
                    SolutionFound = true,
                    RequiredClear = false,
                    SolutionBoard = ConvertToJaggedArray(solutionBoard, rows, cols)
                };

            // No solution from current state – solve from beginning
            var cleanSolution = session.GameLogic.SolveFromBeginning(
                session.FirstNumberRow, session.FirstNumberCol);
            if (cleanSolution != null)
                return new SolutionResponse
                {
                    SolutionFound = true,
                    RequiredClear = true,
                    SolutionBoard = ConvertToJaggedArray(cleanSolution, rows, cols)
                };

            return new SolutionResponse { SolutionFound = false };
        }

        private static int[][] ConvertToJaggedArray(int[,] board, int rows, int cols)
        {
            var result = new int[rows][];
            for (int i = 0; i < rows; i++)
            {
                result[i] = new int[cols];
                for (int j = 0; j < cols; j++)
                    result[i][j] = board[i, j];
            }
            return result;
        }
    }
}
