import { useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import { useMemo } from 'react'

import type { CoursePatch, ExamAnswer, ItemPatch, LearningSettings, StreakPatch } from '@/shared/types'

import { identityApi } from './identity'
import { keys } from './keys'
import { learningApi } from './learning'
import { libraryApi } from './library'
import { materialApi } from './material'

export function invalidateContent(qc: QueryClient) {
  return Promise.all([qc.invalidateQueries({ queryKey: keys.library.all }), qc.invalidateQueries({ queryKey: keys.learning.all })])
}

export function useCourses() {
  return useQuery({ queryKey: keys.library.courses(), queryFn: libraryApi.courses })
}

function useTopics() {
  return useQuery({ queryKey: keys.library.topics(), queryFn: libraryApi.topics })
}

export function useItem(itemId: string | undefined) {
  return useQuery({ queryKey: keys.library.item(itemId ?? ''), queryFn: () => libraryApi.item(itemId!), enabled: !!itemId })
}

export function useLibraryState() {
  const topics = useTopics()
  const list = useMemo(() => topics.data ?? [], [topics.data])
  const topicName = useMemo(() => new Map(list.map((t) => [t.id, t.name])), [list])
  return { live: list.length > 0, topics: list, topicName, isLoading: topics.isLoading, error: topics.error }
}

export function useCourseItems(courseId: string | undefined) {
  return useQuery({ queryKey: keys.library.items(courseId ?? ''), queryFn: () => libraryApi.courseItems(courseId!), enabled: !!courseId })
}

export interface NewCard { front: string; back: string; extra?: string }

export function useAddCards() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: async ({ courseId, topic, cards, source }: { courseId: string; topic: { slug: string; name: string; isNew: boolean }; cards: NewCard[]; source: string }) => {
      const drafts = cards.map((c) => ({ id: `card-${crypto.randomUUID()}`, type: 'card', topic: topic.slug, source, verify: false, front: c.front, back: c.back, extra: c.extra || undefined }))
      return libraryApi.addBatch(courseId, topic.isNew ? [{ id: topic.slug, name: topic.name }] : [], drafts)
    },
    onSuccess: () => { void invalidateContent(qc) },
  })
}

export function useUpdateItem() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ itemId, patch }: { itemId: string; patch: ItemPatch }) => libraryApi.updateItem(itemId, patch),
    onSuccess: () => { void invalidateContent(qc) },
  })
}

export function useDeleteItem() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (itemId: string) => libraryApi.deleteItem(itemId),
    onSuccess: () => { void invalidateContent(qc) },
  })
}

export function useCourseTopics(courseId: string | undefined) {
  return useQuery({ queryKey: [...keys.library.topics(), courseId ?? ''] as const, queryFn: () => libraryApi.courseTopics(courseId!), enabled: !!courseId })
}

export function useUpdateCourse() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ courseId, patch }: { courseId: string; patch: CoursePatch }) => libraryApi.updateCourse(courseId, patch),
    onSuccess: () => qc.invalidateQueries({ queryKey: keys.library.all }),
  })
}

export function useInvites(courseId: string | undefined) {
  return useQuery({ queryKey: keys.library.invites(courseId ?? ''), queryFn: () => libraryApi.invites(courseId!), enabled: !!courseId })
}

export function useMembers(courseId: string | undefined) {
  return useQuery({ queryKey: keys.library.members(courseId ?? ''), queryFn: () => libraryApi.members(courseId!), enabled: !!courseId })
}

export function useCreateInvite() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ courseId, expiresInDays }: { courseId: string; expiresInDays?: number }) => libraryApi.createInvite(courseId, expiresInDays),
    onSuccess: (_r, { courseId }) => qc.invalidateQueries({ queryKey: keys.library.invites(courseId) }),
  })
}

export function useRevokeInvite() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ courseId, code }: { courseId: string; code: string }) => libraryApi.revokeInvite(courseId, code),
    onSuccess: (_r, { courseId }) => qc.invalidateQueries({ queryKey: keys.library.invites(courseId) }),
  })
}

export function useRemoveMember() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ courseId, userId }: { courseId: string; userId: string }) => libraryApi.removeMember(courseId, userId),
    onSuccess: () => { void invalidateContent(qc) },
  })
}

export function useCreateCourse() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ name, subject, language }: { name: string; subject: string; language: string }) => libraryApi.createCourse(name, subject, language),
    onSuccess: () => qc.invalidateQueries({ queryKey: keys.library.all }),
  })
}

export function useSummary(enabled = true, course?: string) {
  return useQuery({ queryKey: keys.learning.summary(course), queryFn: () => learningApi.summary(course), enabled })
}

export function useQueue(enabled = true, limit?: number, course?: string, overdue?: boolean, topic?: string) {
  return useQuery({ queryKey: keys.learning.queue(course, limit, overdue, topic), queryFn: () => learningApi.queue(course, limit, overdue, topic), enabled })
}

export function useLearningSettings(enabled = true) {
  return useQuery({ queryKey: keys.learning.settings(), queryFn: learningApi.settings, enabled })
}

export function useSaveLearningSettings() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (s: LearningSettings) => learningApi.saveSettings(s),
    onSuccess: () => qc.invalidateQueries({ queryKey: keys.learning.all }),
  })
}

export function useStreak(enabled = true) {
  return useQuery({ queryKey: keys.learning.streak(), queryFn: learningApi.streak, enabled })
}

export function useSaveStreak() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (p: StreakPatch) => learningApi.saveStreak(p),
    onSuccess: () => qc.invalidateQueries({ queryKey: keys.learning.all }),
  })
}

export function useForecast(days: number, enabled = true, course?: string) {
  return useQuery({ queryKey: keys.learning.forecast(days, course), queryFn: () => learningApi.forecast(days, course), enabled })
}

export function useMastery(enabled = true, course?: string) {
  return useQuery({ queryKey: keys.learning.mastery(course), queryFn: () => learningApi.mastery(course), enabled })
}

export function useCourseOverview(enabled = true) {
  return useQuery({ queryKey: keys.learning.overview(), queryFn: learningApi.overview, enabled })
}

export function useHistory(days: number, enabled = true, course?: string) {
  return useQuery({ queryKey: keys.learning.history(days, course), queryFn: () => learningApi.history(days, course), enabled })
}

export function useExams(enabled = true, course?: string) {
  return useQuery({ queryKey: keys.learning.exams(course), queryFn: () => learningApi.exams(course), enabled })
}

export function useIntervals(itemId: string) {
  return useQuery({ queryKey: keys.learning.intervals(itemId), queryFn: () => learningApi.intervals(itemId) })
}

export function useSubmitExam() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ id, answers }: { id: string; answers: ExamAnswer[] }) => learningApi.submitExam(id, answers),
    onSuccess: () => qc.invalidateQueries({ queryKey: keys.learning.all }),
  })
}

export function useFiles(courseId: string | undefined) {
  return useQuery({ queryKey: keys.material.files(courseId ?? ''), queryFn: () => materialApi.files(courseId!), enabled: !!courseId })
}

export function useUploadFile() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ courseId, file }: { courseId: string; file: File }) => materialApi.upload(courseId, file),
    onSuccess: (_f, { courseId }) => qc.invalidateQueries({ queryKey: keys.material.files(courseId) }),
  })
}

export function useRemoveFile() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ id }: { id: string; courseId: string }) => materialApi.remove(id),
    onSuccess: (_r, { courseId }) => { void qc.invalidateQueries({ queryKey: keys.material.files(courseId) }); void qc.invalidateQueries({ queryKey: keys.library.all }) },
  })
}

export function useExtractFile() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ id }: { id: string; courseId: string }) => materialApi.extract(id),
    onSuccess: (_r, { courseId }) => qc.invalidateQueries({ queryKey: keys.material.files(courseId) }),
  })
}

export function useAuthConfig() {
  return useQuery({ queryKey: keys.identity.config(), queryFn: identityApi.config, staleTime: Infinity, retry: false })
}

export function useSessions() {
  return useQuery({ queryKey: keys.identity.sessions(), queryFn: identityApi.sessions })
}

export function useAuthEvents(limit: number) {
  return useQuery({ queryKey: keys.identity.events(limit), queryFn: () => identityApi.events(limit) })
}

export function useConnections(enabled = true) {
  return useQuery({ queryKey: keys.identity.connections(), queryFn: identityApi.connections, enabled })
}

export function useCreateConnection() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (name: string) => identityApi.createConnection(name),
    onSuccess: () => qc.invalidateQueries({ queryKey: keys.identity.connections() }),
  })
}

export function useRevokeConnection() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => identityApi.revokeConnection(id),
    onSuccess: () => qc.invalidateQueries({ queryKey: keys.identity.connections() }),
  })
}

export function useRevokeSession() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (id: number | 'others') => (id === 'others' ? identityApi.revokeOthers().then(() => undefined) : identityApi.revokeSession(id)),
    onSuccess: () => qc.invalidateQueries({ queryKey: keys.identity.all }),
  })
}
