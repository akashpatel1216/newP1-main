import type { GameState, LeaderboardEntry, ReplayData, SolutionResponse } from '../types'

const API_BASE = '/api/Game'

/** Reads the stored Bearer token and returns it as an Authorization header if present. */
function getAuthHeaders(): Record<string, string> {
  const token = localStorage.getItem('nlg_token')
  return token ? { Authorization: `Bearer ${token}` } : {}
}

async function request<T>(path: string, options?: RequestInit): Promise<T> {
  const res = await fetch(`${API_BASE}${path}`, {
    headers: {
      'Content-Type': 'application/json',
      ...getAuthHeaders(),
      ...options?.headers,
    },
    ...options,
  })
  if (res.status === 401) {
    // Session expired or invalid – clear local auth and redirect to login
    localStorage.removeItem('nlg_token')
    localStorage.removeItem('nlg_username')
    window.location.href = '/login'
    throw new Error('Session expired. Please log in again.')
  }
  if (!res.ok) {
    const err = await res.json().catch(() => ({}))
    throw new Error(
      (err as Record<string, string>).error ||
      (err as Record<string, string>).errorMessage ||
      res.statusText
    )
  }
  return res.json() as Promise<T>
}

export interface NewGameResponse {
  gameId: string
  gameState: GameState
}

/** Create a new game with number 1 randomly placed. */
export function createNewGame(
  playerUsername: string,
  level: number = 1,
  level1Board?: number[][],
  level2Board?: number[][],
  timeLimitSeconds?: number | null
): Promise<NewGameResponse> {
  return request<NewGameResponse>('/new', {
    method: 'POST',
    body: JSON.stringify({
      playerUsername,
      level,
      level1Board: level1Board ?? undefined,
      level2Board: level2Board ?? undefined,
      timeLimitSeconds: timeLimitSeconds ?? undefined,
    }),
  })
}

export function getGameState(gameId: string): Promise<GameState> {
  return request<GameState>(`/${gameId}`)
}

export interface ProgressResponse {
  level1Completed: boolean
  level2Completed: boolean
  level3Completed: boolean
  totalScore: number
}

export function getProgress(username: string): Promise<ProgressResponse> {
  return request<ProgressResponse>(`/progress/${encodeURIComponent(username)}`)
}

export function getCompletedGame(username: string, level: number): Promise<GameState> {
  return request<GameState>(`/completed/${encodeURIComponent(username)}/${level}`)
}

export function getCompletedReplay(username: string, level: number): Promise<ReplayData> {
  return request<ReplayData>(`/completed/${encodeURIComponent(username)}/${level}/replay`)
}

export function getLeaderboard(limit: number = 10): Promise<LeaderboardEntry[]> {
  return request<LeaderboardEntry[]>(`/leaderboard?limit=${limit}`)
}

export interface PlaceNumberResponse {
  success: boolean
  isValid: boolean
  gameState?: GameState
  errorMessage?: string
}

/** Place the next number at (row, col). Returns the response body even on 400. */
export async function placeNumber(gameId: string, row: number, col: number): Promise<PlaceNumberResponse> {
  const res = await fetch(`${API_BASE}/place`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', ...getAuthHeaders() },
    body: JSON.stringify({ gameId, row, col }),
  })
  if (res.status === 401) {
    localStorage.removeItem('nlg_token')
    localStorage.removeItem('nlg_username')
    window.location.href = '/login'
    throw new Error('Session expired.')
  }
  return res.json() as Promise<PlaceNumberResponse>
}

/** US5: Undo last `count` moves */
export function undo(gameId: string, count: number = 1): Promise<{ gameState: GameState }> {
  return request<{ gameState: GameState }>('/undo', {
    method: 'POST',
    body: JSON.stringify({ gameId, count }),
  })
}

/** US4: Clear board */
export function clearBoard(gameId: string, keepOneInPlace: boolean = true): Promise<{ gameState: GameState }> {
  return request<{ gameState: GameState }>('/clear', {
    method: 'POST',
    body: JSON.stringify({ gameId, keepOneInPlace }),
  })
}

/** US8: Expand to Level 2 */
export function expandToLevel2(gameId: string): Promise<{ gameState: GameState }> {
  return request<{ gameState: GameState }>('/expand-level2', {
    method: 'POST',
    body: JSON.stringify({ gameId }),
  })
}

/** US9: Expand to Level 3 */
export function expandToLevel3(gameId: string): Promise<{ gameState: GameState }> {
  return request<{ gameState: GameState }>('/expand-level3', {
    method: 'POST',
    body: JSON.stringify({ gameId }),
  })
}

/**
 * US13: Request a solution for the current game.
 * If the current board has no path, the backend solves from a clean state (requiredClear=true).
 */
export function getSolution(gameId: string): Promise<SolutionResponse> {
  return request<SolutionResponse>(`/solution/${gameId}`)
}
