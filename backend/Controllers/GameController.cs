using backendAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backendAPI.Controllers
{
    /// <summary>
    /// REST API for game session management.
    /// All endpoints require a valid JWT Bearer token (US14).
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class GameController : ControllerBase
    {
        private readonly GameStateService _gameStateService;
        private readonly GameLogService _gameLogService;

        public GameController(GameStateService gameStateService, GameLogService gameLogService)
        {
            _gameStateService = gameStateService;
            _gameLogService = gameLogService;
        }

        [HttpPost("new")]
        public IActionResult CreateNewGame([FromBody] NewGameRequest request)
        {
            var gameId = _gameStateService.CreateNewGame(request);
            var gameState = _gameStateService.GetGameState(gameId);
            return Ok(new { GameId = gameId, GameState = gameState });
        }

        [HttpGet("progress/{username}")]
        public IActionResult GetProgress(string username)
        {
            var progress = _gameLogService.GetProgress(username);
            return Ok(progress);
        }

        [HttpGet("completed/{username}/{level:int}")]
        public IActionResult GetCompletedGame(string username, int level)
        {
            if (level < 1 || level > 3)
                return BadRequest(new { Error = "Level must be 1, 2, or 3" });
            var gameState = _gameLogService.GetCompletedGame(username, level);
            if (gameState == null)
                return NotFound(new { Error = "No completed game found" });
            return Ok(gameState);
        }

        [HttpGet("completed/{username}/{level:int}/replay")]
        public IActionResult GetCompletedReplay(string username, int level)
        {
            if (level < 1 || level > 3)
                return BadRequest(new { Error = "Level must be 1, 2, or 3" });
            var replay = _gameLogService.GetCompletedReplay(username, level);
            if (replay == null)
                return NotFound(new { Error = "No replay found" });
            return Ok(replay);
        }

        [HttpGet("leaderboard")]
        public IActionResult GetLeaderboard([FromQuery] int limit = 10)
        {
            var leaderboard = _gameLogService.GetLeaderboard(limit);
            return Ok(leaderboard);
        }

        [HttpGet("{gameId}")]
        public IActionResult GetGameState(string gameId)
        {
            try
            {
                var gameState = _gameStateService.GetGameState(gameId);
                return Ok(gameState);
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { Error = "Game not found" });
            }
        }

        [HttpPost("place")]
        public IActionResult PlaceNumber([FromBody] PlaceNumberRequest request)
        {
            var response = _gameStateService.PlaceNumber(request.GameId, request.Row, request.Col);

            if (!response.Success)
                return BadRequest(response);

            if (response.GameState?.HasWon == true)
            {
                var finalScore = _gameStateService.CalculateFinalScore(request.GameId);
                response.GameState.Score = finalScore;

                var session = _gameStateService.GetSession(request.GameId);
                if (session != null)
                {
                    var duration = (int)(DateTime.UtcNow - session.StartTime).TotalSeconds;
                    _gameLogService.LogGameCompletion(session, duration, finalScore);
                }
            }

            return Ok(response);
        }

        [HttpPost("undo")]
        public IActionResult Undo([FromBody] UndoRequest request)
        {
            var count = request.Count <= 0 ? 1 : request.Count;
            var success = _gameStateService.Undo(request.GameId, count);
            if (!success)
                return BadRequest(new { Error = "Cannot undo" });
            var gameState = _gameStateService.GetGameState(request.GameId);
            return Ok(new { GameState = gameState });
        }

        [HttpPost("clear")]
        public IActionResult ClearBoard([FromBody] ClearBoardRequest request)
        {
            var success = _gameStateService.ClearBoard(request.GameId, request.KeepOneInPlace);
            if (!success)
                return BadRequest(new { Error = "Cannot clear board" });
            var gameState = _gameStateService.GetGameState(request.GameId);
            return Ok(new { GameState = gameState });
        }

        /// <summary>Expand to Level 2 after Level 1 is won. US8.</summary>
        [HttpPost("expand-level2")]
        public IActionResult ExpandToLevel2([FromBody] ExpandLevel2Request request)
        {
            var success = _gameStateService.ExpandToLevel2(request.GameId);
            if (!success)
                return BadRequest(new { Error = "Cannot expand to Level 2 (Level 1 must be completed first)" });
            var gameState = _gameStateService.GetGameState(request.GameId);
            return Ok(new { GameState = gameState });
        }

        /// <summary>Expand to Level 3 after Level 2 is won. US9.</summary>
        [HttpPost("expand-level3")]
        public IActionResult ExpandToLevel3([FromBody] ExpandLevel3Request request)
        {
            var success = _gameStateService.ExpandToLevel3(request.GameId);
            if (!success)
                return BadRequest(new { Error = "Cannot expand to Level 3 (Level 2 must be completed first)" });
            var gameState = _gameStateService.GetGameState(request.GameId);
            return Ok(new { GameState = gameState });
        }

        /// <summary>
        /// US13: Get a solution for the current game state.
        /// Tries to solve from current position first; if impossible, solves from a clean board.
        /// </summary>
        [HttpGet("solution/{gameId}")]
        public IActionResult GetSolution(string gameId)
        {
            var solution = _gameStateService.GetSolution(gameId);
            if (!solution.SolutionFound)
                return Ok(new { SolutionFound = false, Message = "No solution could be computed for this board." });
            return Ok(solution);
        }
    }
}
