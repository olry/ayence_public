import type { ItemType } from './library'

export type Grade = 1 | 2 | 3 | 4

export interface Summary {
  dueCount: number
  newCount: number
  reviewedToday: number
  streakDays: number
  totalItems: number
  solidItems: number
  totalReviews: number
  longestStreakDays: number
  overdueCount: number
  learningItems: number
  almostItems: number
}

export interface CourseOverview {
  courseId: string
  itemCount: number
  seenCount: number
  dueCount: number
  mastery: number
}

export interface Streak {
  days: number
  best: number
  keptToday: boolean
  dueLeftToday: number
  reserves: number
  maxReserves: number
  reserveRefillOn: string
  weeklyTarget: number
  keptThisWeek: number
  restDaysLeft: number
  lastCovered: string | null
  pausedFrom: string | null
  pausedUntil: string | null
  paused: boolean
}

export interface StreakPatch {
  weeklyTarget?: number
  pausedFrom?: string
  pausedUntil?: string
  clearPause?: boolean
}

export interface LearningSettings {
  requestedRetention: number
  dailyTargetMinutes: number
  newPerDay: number
}

export interface QueueEntry {
  itemId: string
  courseId: string
  topicId: string
  type: ItemType
  stem: string
  isNew: boolean
  due: string | null
  recall: number | null
}

export interface Intervals {
  again: number
  hard: number
  good: number
  easy: number
}

export interface ReviewResult {
  itemId: string
  stability: number
  difficulty: number
  due: string
  intervalDays: number
  reps: number
  lapses: number
}

export interface TopicMastery {
  topicId: string
  mastery: number
  itemCount: number
  dueCount: number
  seenCount: number
  lastReviewedAt: string | null
}

export interface ExamStarted {
  id: string
  courseId: string
  itemIds: string[]
  startedAt: string
}

export interface ExamResult {
  id: string
  courseId: string
  questions: number
  score: number
  startedAt: string
  finishedAt: string | null
}

export interface ExamAnswer {
  itemId: string
  correct: boolean
}

export interface DayForecast {
  day: string
  due: number
}

export interface DayHistory {
  day: string
  reviews: number
  correct: number
  marked: number
  seconds: number
}
