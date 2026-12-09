export type GamePhase = 'Lobby' | 'Question' | 'Reveal' | 'Finished'
export type ViewerRole = 'Host' | 'Player'

export interface CurrentUser {
  id: string
  displayName: string
  isGuest: boolean
}

export interface GameSettings {
  questionCount: number
  /** Empty = every category. */
  categoryIds: string[]
  /** Narrow their categories: a category with selected tags plays only those tags. */
  tagIds: string[]
  /** 1–5, levelMin ≤ levelMax. */
  levelMin: number
  levelMax: number
  timeLimitSeconds: number
  showQuestionOnPlayers: boolean
  /** Ranking after every question; off = everyone sees only their own points until the results. */
  showRanking: boolean
  /** Seconds to show the answer before advancing automatically. */
  autoAdvanceDelaySeconds: number
  /** Room UI language ('pl' | 'en'), set by the admin. */
  language: string
}

export interface PlayerDto {
  id: string
  name: string
  /** Null for other players (and on the TV) while the ranking is hidden during the game. */
  score: number | null
  isAdmin: boolean
  isConnected: boolean
  isSpectator: boolean
  hasAnswered: boolean
  lastAnswerCorrect: boolean | null
  /** Whether this player earned the point on the latest revealed question; admin only. */
  lastQuestionPoint: boolean | null
}

export interface AnswerDto {
  id: string
  text: string | null
  imageUrl: string | null
}

/** Text: text → text · ImageAnswers: text → pictures · ImageQuestion: text + picture → text. */
export type QuestionType = 'Text' | 'ImageAnswers' | 'ImageQuestion'

export interface PlayerStats {
  gamesPlayed: number
  wins: number
  totalScore: number
  placementPoints: number
  /** Ranking points won ÷ possible, in %; null until a game with 2+ players. */
  placementPercent: number | null
}

export interface QuestionDto {
  index: number
  total: number
  text: string | null
  imageUrl: string | null
  answers: AnswerDto[]
  endsAtUtc: string | null
  remainingMs: number
  timeLimitSeconds: number
  correctAnswerId: string | null
  answerCounts: Record<string, number> | null
  type: QuestionType
  /** 1–5. */
  level: number
  /** "Author · License" of the question picture, to show with it. */
  imageCredit: string | null
}

export interface ViewerDto {
  role: ViewerRole
  playerId: string | null
  isAdmin: boolean
  isSpectator: boolean
  answerId: string | null
}

export interface RoomSnapshot {
  code: string
  phase: GamePhase
  serverTimeUtc: string
  settings: GameSettings
  selectionTitle: string | null
  players: PlayerDto[]
  question: QuestionDto | null
  viewer: ViewerDto
  answeredCount: number
  activePlayerCount: number
  lastRevealedQuestionIndex: number | null
  /** Banned players; only the admin's snapshot lists them. */
  banned: { id: string; name: string }[]
  isPaused: boolean
}

export interface CatalogTag {
  id: string
  name: string
  /** Questions per level: index 0 = level 1 … index 4 = level 5. */
  levelCounts: number[]
}

/** A category with its tags, for the admin's game settings. */
export interface CatalogCategory {
  id: string
  name: string
  /** What belongs to the category. */
  description: string | null
  levelCounts: number[]
  tags: CatalogTag[]
}

export interface GameHistoryItem {
  gameId: string
  title: string
  finishedAtUtc: string
  playerCount: number
  rank: number
  score: number
  questionsPlayed: number
  isWinner: boolean
}
