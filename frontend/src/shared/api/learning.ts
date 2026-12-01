import type { CourseOverview, DayForecast, DayHistory, ExamAnswer, ExamResult, ExamStarted, Grade, Intervals, LearningSettings, QueueEntry, ReviewResult, Streak, StreakPatch, Summary, TopicMastery } from '@/shared/types'

import { request } from './client'

const base = '/api/learning/v1'

export const learningApi = {
  summary: (course?: string) => request<Summary>(`${base}/summary`, { query: { course } }),
  queue: (course?: string, limit?: number, overdue?: boolean, topic?: string, withNew?: boolean, state?: string) =>
    request<QueueEntry[]>(`${base}/queue`, { query: { course, limit, overdue: overdue || undefined, topic, withNew: withNew === false ? false : undefined, state } }),
  streak: () => request<Streak>(`${base}/streak`),
  saveStreak: (p: StreakPatch) => request<Streak>(`${base}/streak`, { method: 'PUT', body: p }),
  overview: () => request<CourseOverview[]>(`${base}/overview`),
  settings: () => request<LearningSettings>(`${base}/settings`),
  saveSettings: (s: LearningSettings) => request<LearningSettings>(`${base}/settings`, { method: 'PUT', body: s }),
  exportCsv: () => request<Blob>(`${base}/export`, { blob: true }),
  forecast: (days = 14, course?: string) => request<DayForecast[]>(`${base}/forecast`, { query: { days, course } }),
  intervals: (itemId: string) => request<Intervals>(`${base}/items/${itemId}/intervals`),
  review: (itemId: string, grade: Grade, correct?: boolean, elapsedMs?: number) =>
    request<ReviewResult>(`${base}/reviews`, { method: 'POST', body: { itemId, grade, correct, elapsedMs } }),
  mastery: (course?: string) => request<TopicMastery[]>(`${base}/mastery`, { query: { course } }),
  startExam: (courseId: string, questions: number) => request<ExamStarted>(`${base}/exams`, { method: 'POST', body: { courseId, questions } }),
  submitExam: (id: string, answers: ExamAnswer[]) => request<ExamResult>(`${base}/exams/${id}/submit`, { method: 'POST', body: { answers } }),
  exams: (course?: string) => request<ExamResult[]>(`${base}/exams`, { query: { course } }),
  history: (days = 14, course?: string) => request<DayHistory[]>(`${base}/history`, { query: { days, course } }),
}
