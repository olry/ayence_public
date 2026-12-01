import { useQueryClient } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'

import { ApiError, invalidateContent, libraryApi } from '@/shared/api'
import { defineCopy, useCopy } from '@/shared/i18n'
import { Button, Notice } from '@/shared/ui'

import './study.css'

const COPY = defineCopy({
  en: {
    joining: 'Joining the course',
    invalid: 'This invite link is not valid any more. Ask whoever shared it for a new one.',
    failed: 'Could not join the course just now. Open the link again in a moment.',
    courses: 'Your courses',
  },
  fr: {
    joining: 'Inscription au cours',
    invalid: 'Ce lien d’invitation n’est plus valable. Demandez-en un nouveau à la personne qui l’a partagé.',
    failed: 'Impossible de rejoindre le cours pour le moment. Rouvrez le lien dans un instant.',
    courses: 'Vos cours',
  },
})

export function JoinPage() {
  const t = useCopy(COPY)
  const { code = '' } = useParams()
  const navigate = useNavigate()
  const qc = useQueryClient()
  const [error, setError] = useState<string | null>(null)
  const sent = useRef<string | null>(null)

  useEffect(() => {
    if (sent.current === code) return
    sent.current = code
    libraryApi.join(code)
      .then(async () => {
        await invalidateContent(qc)
        navigate('/study', { replace: true })
      })
      .catch((err: unknown) => setError(err instanceof ApiError && err.status === 404 ? t.invalid : t.failed))
  }, [code, navigate, qc, t])

  if (error) {
    return (
      <div className="join">
        <Notice tone="bad">{error}</Notice>
        <div className="form-actions"><Button to="/study">{t.courses}</Button></div>
      </div>
    )
  }
  return <div className="join"><Notice>{t.joining}…</Notice></div>
}
