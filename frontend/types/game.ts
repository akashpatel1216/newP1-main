/**
 * Game-domain type definitions aligned with backend GameStateDto and GameLogDto.
 * Grouped here so game state types stay together and separate from auth types.
 */

export interface GameState {
  playerUsername: string
  level: number
  board: number[][]
  currentNumber: number
  /** US3: Next number to place – displayed to player, not auto-placed */
  nextNumberToPlace: number
  startTime: string
  score: number
  lastRow: number | null
  lastCol: number | null
  isValid: boolean
  hasWon: boolean
  timeLimitSeconds: number | null
  elapsedSeconds: number
  timeRemainingSeconds: number
  isOvertime: boolean
}

export interface Move {
  row: number
  col: number
  number: number
  timestamp: string
}

export interface GameLog {
  playerUsername: string
  completedAt: string
  duration: number
  level: number
  score: number | null
  board: number[][]
}

export interface LeaderboardEntry {
  rank: number
  username: string
  totalScore: number
  gamesCompleted: number
}

export interface ReplayData {
  playerUsername: string
  level: number
  completedAt: string
  score: number | null
  duration: number
  replayBoards: number[][][]
}

/** US13: Solution returned by the /api/Game/solution endpoint */
export interface SolutionResponse {
  solutionFound: boolean
  /** True when the current board had no path; solutionBoard comes from a fresh reset */
  requiredClear: boolean
  solutionBoard?: number[][]
}
