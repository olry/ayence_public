import { useQueryClient } from '@tanstack/react-query'

import { invalidateContent, libraryApi, useCourses, useCreateCourse } from '@/shared/api'
import { useAuth } from '@/shared/auth'
import { useLang } from '@/shared/i18n'
import { domainCourse } from '@/shared/lib/domains'

export function useFirstCourse() {
  const { lang } = useLang()
  const { user } = useAuth()
  const qc = useQueryClient()
  const course = useCourses().data?.[0]
  const createCourse = useCreateCourse()

  async function ensure() {
    return course ?? (await createCourse.mutateAsync({ name: domainCourse(user?.domain, lang) || user?.field || 'Course', subject: user?.domain ?? 'other', language: lang }))
  }

  async function importAnki(file: File) {
    const r = await libraryApi.importAnki((await ensure()).id, file)
    await invalidateContent(qc)
    return r
  }

  return { course, creating: createCourse.isPending, ensure, importAnki }
}
