/**
 * Re-exports all domain types.
 * Game types live in game.ts; auth types live in auth.ts.
 * Import from this file for convenience, or from the specific sub-file for clarity.
 */
export type {
  GameState,
  Move,
  GameLog,
  LeaderboardEntry,
  ReplayData,
  SolutionResponse
} from './game'
export type { RegisterRequest, LoginRequest, AuthResponse, AuthState } from './auth'
