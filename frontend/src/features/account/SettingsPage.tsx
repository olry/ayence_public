import { useSearchParams } from 'react-router-dom'

import { feature } from '@/shared/config'
import { useCopy } from '@/shared/i18n'
import { cx } from '@/shared/lib/cx'
import { useTheme } from '@/shared/theme'

import './account.css'
import { COPY } from './copy'
import { Activity } from './sections/Activity'
import { Connections } from './sections/Connections'
import { DataExport } from './sections/DataExport'
import { DeleteAccount } from './sections/DeleteAccount'
import { Devices } from './sections/Devices'
import { EmailChange } from './sections/EmailChange'
import { PasswordChange } from './sections/PasswordChange'
import { Profile } from './sections/Profile'
import { StreakSettings } from './sections/StreakSettings'
import { StudySettings } from './sections/StudySettings'
import { ThemePicker } from './sections/ThemePicker'

const ALL_TABS = ['account', 'appearance', 'study', 'connections', 'data'] as const
type Tab = (typeof ALL_TABS)[number]

export function SettingsPage() {
  const t = useCopy(COPY)
  const [params, setParams] = useSearchParams()
  const { themes } = useTheme()
  const TABS: readonly Tab[] = ALL_TABS.filter((k) => (k !== 'connections' || feature('assistant')) && (k !== 'appearance' || themes.length > 1))
  const tab: Tab = (TABS as readonly string[]).includes(params.get('tab') ?? '') ? (params.get('tab') as Tab) : 'account'

  return (
    <div className="settings page fit">
      <div className="page-heading">
        <span className="eyebrow">{t.eyebrow}</span>
        <h1>{t.title}</h1>
        <p>{t.line}</p>
      </div>
      <div className="settings-layout page-body">
        <nav className="settings-tabs" aria-label={t.title}>
          {TABS.map((k) => (
            <button key={k} type="button" className={cx(tab === k && 'active')} aria-current={tab === k ? 'page' : undefined} onClick={() => setParams(k === 'account' ? {} : { tab: k })}>
              {t.tabs[k]}
            </button>
          ))}
        </nav>
        <div className="settings-content scroll-y">
          {tab === 'account' && (
            <>
              <Profile />
              <EmailChange />
              <PasswordChange />
              <Devices />
              <Activity />
            </>
          )}
          {tab === 'appearance' && <ThemePicker />}
          {tab === 'study' && <><StudySettings /><StreakSettings /></>}
          {tab === 'connections' && <Connections />}
          {tab === 'data' && (
            <>
              <DataExport />
              <DeleteAccount />
            </>
          )}
        </div>
      </div>
    </div>
  )
}
