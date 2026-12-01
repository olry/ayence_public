import type { Course, CourseInvite, CourseMember, CoursePatch, ImportResult, ItemPatch, StudyItem, Topic } from '@/shared/types'

import { request } from './client'

const base = '/api/library/v1'

export const libraryApi = {
  courses: () => request<Course[]>(`${base}/courses`),
  createCourse: (name: string, subject: string, language: string) =>
    request<Course>(`${base}/courses`, { method: 'POST', body: { name, subject, language } }),
  updateCourse: (courseId: string, patch: CoursePatch) => request<Course>(`${base}/courses/${courseId}`, { method: 'PATCH', body: patch }),
  invites: (courseId: string) => request<CourseInvite[]>(`${base}/courses/${courseId}/invites`),
  createInvite: (courseId: string, expiresInDays?: number) => request<CourseInvite>(`${base}/courses/${courseId}/invites`, { method: 'POST', body: { expiresInDays } }),
  revokeInvite: (courseId: string, code: string) => request<void>(`${base}/courses/${courseId}/invites/${code}`, { method: 'DELETE' }),
  join: (code: string) => request<Course>(`${base}/join/${encodeURIComponent(code)}`, { method: 'POST', body: {} }),
  members: (courseId: string) => request<CourseMember[]>(`${base}/courses/${courseId}/members`),
  removeMember: (courseId: string, userId: string) => request<void>(`${base}/courses/${courseId}/members/${userId}`, { method: 'DELETE' }),
  topics: () => request<Topic[]>(`${base}/topics`),
  courseTopics: (courseId: string) => request<Topic[]>(`${base}/courses/${courseId}/topics`),
  addItems: (courseId: string, items: unknown[]) => request<{ created: number; ids: string[] }>(`${base}/courses/${courseId}/items`, { method: 'POST', body: items }),
  addBatch: (courseId: string, topics: { id: string; name: string; blurb?: string; order?: number }[], items: unknown[]) => request<{ created: number; ids: string[] }>(`${base}/courses/${courseId}/items/batch`, { method: 'POST', body: { topics, items } }),
  upsertTopics: (courseId: string, topics: { id: string; name: string; blurb?: string; order?: number }[]) => request<Topic[]>(`${base}/courses/${courseId}/topics`, { method: 'PUT', body: topics }),
  courseItems: (courseId: string) => request<StudyItem[]>(`${base}/courses/${courseId}/items`),
  item: (itemId: string) => request<StudyItem>(`${base}/items/${itemId}`),
  updateItem: (itemId: string, patch: ItemPatch) => request<StudyItem>(`${base}/items/${itemId}`, { method: 'PATCH', body: patch }),
  deleteItem: (itemId: string) => request<void>(`${base}/items/${itemId}`, { method: 'DELETE' }),
  importAnki: (courseId: string, file: File) => {
    const form = new FormData()
    form.append('file', file, file.name)
    return request<ImportResult>(`${base}/courses/${courseId}/import/anki`, { method: 'POST', form })
  },
  exportAnki: (courseId: string) => request<Blob>(`${base}/courses/${courseId}/export/anki`, { blob: true }),
}
