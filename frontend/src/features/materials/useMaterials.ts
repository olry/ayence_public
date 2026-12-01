import { useQueryClient } from '@tanstack/react-query'
import { useMemo, useState } from 'react'

import { ApiError, invalidateContent, libraryApi, useConnections, useCourses, useCourseTopics, useExtractFile, useFiles, useRemoveFile, useUploadFile } from '@/shared/api'
import { errorText } from '@/shared/lib/format'
import { UPLOAD_ACCEPT, UPLOAD_MAX_BYTES } from '@/shared/types'

const ACCEPTED = UPLOAD_ACCEPT.split(',')

export interface ImportOutcome {
  ok: boolean
  items: number
  topics: number
  rejected: { index: number; id: string | null; errors: string[] }[]
}

export function useMaterials(courseId: string | null) {
  const qc = useQueryClient()
  const courses = useCourses()
  const list = useMemo(() => courses.data ?? [], [courses.data])
  const course = list.find((c) => c.id === courseId) ?? list[0]
  const files = useFiles(course?.id)
  const topics = useCourseTopics(course?.id)
  const connections = useConnections()
  const upload = useUploadFile()
  const remove = useRemoveFile()
  const extract = useExtractFile()
  const [uploadError, setUploadError] = useState<'tooLarge' | 'wrongType' | 'failed' | null>(null)

  async function pickAll(picked: File[]) {
    if (!course) return
    setUploadError(null)
    let problem: 'tooLarge' | 'wrongType' | 'failed' | null = null
    for (const file of picked) {
      const ext = file.name.slice(file.name.lastIndexOf('.')).toLowerCase()
      if (!ACCEPTED.includes(ext)) { problem ??= 'wrongType'; continue }
      if (file.size > UPLOAD_MAX_BYTES) { problem ??= 'tooLarge'; continue }
      try { await upload.mutateAsync({ courseId: course.id, file }) } catch { problem ??= 'failed' }
    }
    setUploadError(problem)
  }

  async function importJson(text: string): Promise<ImportOutcome | 'notJson'> {
    if (!course) return 'notJson'
    let parsed: unknown
    try { parsed = JSON.parse(text) } catch { return 'notJson' }
    const obj = Array.isArray(parsed) ? { items: parsed } : (parsed as { topics?: unknown; items?: unknown })
    const items = Array.isArray(obj.items) ? obj.items : null
    const newTopics = Array.isArray(obj.topics) ? (obj.topics as { id: string; name: string; blurb?: string; order?: number }[]) : []
    if (!items) return 'notJson'
    try {
      const r = await libraryApi.addBatch(course.id, newTopics, items)
      await invalidateContent(qc)
      return { ok: true, items: r.created, topics: newTopics.length, rejected: [] }
    } catch (err) {
      return { ok: false, items: 0, topics: 0, rejected: rejectionsOf(err) }
    }
  }

  return {
    courses: list,
    course,
    files: files.data ?? [],
    filesLoaded: files.isSuccess,
    topics: topics.data ?? [],
    connection: (connections.data ?? []).find((c) => c.active) ?? null,
    pickAll,
    uploading: upload.isPending,
    uploadError,
    remove: (id: string) => (course ? remove.mutateAsync({ id, courseId: course.id }) : Promise.resolve()),
    retry: (id: string) => (course ? extract.mutateAsync({ id, courseId: course.id }) : Promise.resolve()),
    importJson,
  }
}

function rejectionsOf(err: unknown): ImportOutcome['rejected'] {
  if (err instanceof ApiError && Array.isArray(err.details?.rejected)) return err.details.rejected as ImportOutcome['rejected']
  const message = errorText(err, '')
  return message ? [{ index: -1, id: null, errors: [message] }] : []
}
