export interface MaterialFile {
  id: string
  courseId: string
  uploadedBy: string
  fileName: string
  contentType: string
  bytes: number
  sha256: string
  status: 'uploaded' | 'extracting' | 'extracted' | 'failed' | string
  pageCount: number
  error: string | null
  uploadedAt: string
  extractedAt: string | null
}

export const UPLOAD_ACCEPT = '.pdf,.docx,.pptx,.txt,.md,.markdown'
export const UPLOAD_MAX_BYTES = 64 * 1024 * 1024
