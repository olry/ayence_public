export type ItemType = 'card' | 'cloze' | 'mcq' | 'case' | 'recall'

export interface Course {
  id: string
  name: string
  subject: string
  curriculum: string
  units: string
  examStyle: string
  language: string
  visibility: 'Private' | 'Link' | 'Public'
  role: 'Owner' | 'Member'
  topicCount: number
  itemCount: number
  createdAt: string
  code: string
  examOn: string | null
}

export interface CourseInvite {
  code: string
  createdAt: string
  expiresAt: string | null
  uses: number
}

export interface CourseMember {
  userId: string
  name: string | null
  role: 'Owner' | 'Member'
  joinedAt: string
}

export interface CoursePatch {
  name?: string
  code?: string
  examOn?: string
}

export interface Topic {
  id: string
  courseId: string
  slug: string
  name: string
  blurb: string
  order: number
  itemCount: number
}

interface Option {
  text: string
  correct: boolean
  rationale: string
}

interface CaseStep {
  prompt: string
  options?: string[]
  answer: string
  rationale?: string
}

interface ItemPayload {
  front?: string
  back?: string
  extra?: string
  text?: string
  stem?: string
  selectAll?: boolean
  options?: Option[]
  teaching?: string
  scenario?: string
  vitals?: Record<string, string | number>
  steps?: CaseStep[]
  prompt?: string
  keyPoints?: string[]
}

export interface ItemPatch {
  topic?: string
  source?: string
  front?: string
  back?: string
  extra?: string
  text?: string
}

export interface ImportResult {
  topics: number
  notes: number
  items: number
  rejected: { index: number; id: string | null; errors: string[] }[]
}

export interface StudyItem {
  id: string
  courseId: string
  topicId: string
  topic: string
  key: string
  type: ItemType
  tags: string[]
  source: string
  verify: boolean
  originItemId: string | null
  originCourseId: string | null
  version: number
  payload: ItemPayload
}
