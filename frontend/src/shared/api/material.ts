import type { MaterialFile } from '@/shared/types'

import { request } from './client'

const base = '/api/material/v1'

export const materialApi = {
  files: (courseId: string) => request<MaterialFile[]>(`${base}/courses/${courseId}/files`),
  upload: async (courseId: string, file: File): Promise<MaterialFile> => {
    const body = new FormData()
    body.append('file', file, file.name)
    return request<MaterialFile>(`${base}/courses/${courseId}/files`, { method: 'POST', form: body })
  },
  remove: (id: string) => request<void>(`${base}/files/${id}`, { method: 'DELETE' }),
  extract: (id: string) => request<MaterialFile>(`${base}/files/${id}/extract`, { method: 'POST', body: {} }),
}
