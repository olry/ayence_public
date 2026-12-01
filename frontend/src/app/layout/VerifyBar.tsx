import { useState } from 'react'

import { identityApi } from '@/shared/api'
import { useAuth } from '@/shared/auth'
import { useCopy, useLang } from '@/shared/i18n'
import { Button } from '@/shared/ui'

import { COPY } from './copy'

export function VerifyBar() {
  const { user } = useAuth()
  const { lang } = useLang()
  const t = useCopy(COPY)
  const [sent, setSent] = useState(false)
  if (!user || user.emailConfirmed) return null
  return (
    <div className="verify-bar" role="status">
      {t.verify}
      {sent ? t.sent : <Button variant="text" onClick={() => identityApi.resendVerification(lang).then(() => setSent(true))}>{t.resend}</Button>}
    </div>
  )
}
