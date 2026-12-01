import { useState } from 'react'
import { Link } from 'react-router-dom'

import { identityApi } from '@/shared/api'
import { useAuth } from '@/shared/auth'
import { TERMS_VERSION } from '@/shared/config'
import { defineCopy, useCopy } from '@/shared/i18n'
import { dayLabel } from '@/shared/lib/format'
import { Button, FormMessage } from '@/shared/ui'

import './legal.css'

const COPY = defineCopy({
  en: {
    eyebrow: 'Terms updated', title: 'The Terms and Privacy Policy have changed.',
    lead: (d: string) => `The version of ${d} applies from now on. Read it, then continue; nothing else changes about your account.`,
    read: 'Read the Terms', privacy: 'Read the Privacy Policy', agree: 'I agree and continue', signOut: 'Sign out instead', generic: 'Could not save. Try again.',
    locale: 'en-GB',
  },
  fr: {
    eyebrow: 'Conditions mises à jour', title: 'Les Conditions et la Politique de confidentialité ont changé.',
    lead: (d: string) => `La version du ${d} s’applique désormais. Lisez-la, puis continuez ; rien d’autre ne change sur votre compte.`,
    read: 'Lire les Conditions', privacy: 'Lire la Politique de confidentialité', agree: 'J’accepte et je continue', signOut: 'Me déconnecter', generic: 'Impossible d’enregistrer. Réessayez.',
    locale: 'fr-FR',
  },
})

export function AcceptTermsPage() {
  const t = useCopy(COPY)
  const { updateUser, logout } = useAuth()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const date = dayLabel(TERMS_VERSION, t.locale, { day: 'numeric', month: 'long', year: 'numeric' })

  async function agree() {
    setBusy(true); setError(null)
    try { updateUser(await identityApi.acceptTerms(TERMS_VERSION)) }
    catch { setError(t.generic) }
    finally { setBusy(false) }
  }

  return (
    <div className="terms-gate">
      <div className="page-heading">
        <span className="eyebrow">{t.eyebrow}</span>
        <h1>{t.title}</h1>
        <p>{t.lead(date)}</p>
      </div>
      <p className="terms-gate__links">
        <Link to="/terms" target="_blank" rel="noreferrer">{t.read}</Link>
        <Link to="/privacy" target="_blank" rel="noreferrer">{t.privacy}</Link>
      </p>
      <div className="form-actions">
        <Button variant="primary" busy={busy} onClick={() => void agree()}>{t.agree}</Button>
        <Button variant="text" onClick={() => void logout()}>{t.signOut}</Button>
      </div>
      <FormMessage ok={false}>{error}</FormMessage>
    </div>
  )
}
