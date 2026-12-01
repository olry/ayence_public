import { Component, type ErrorInfo, type ReactNode } from 'react'

import type { Lang } from '@/shared/i18n'

const COPY: Record<Lang, { title: string; body: string; retry: string; home: string }> = {
  en: { title: 'This screen hit a problem.', body: 'Nothing was lost. Try again, or go back to Today.', retry: 'Try again', home: 'Back to Today' },
  fr: { title: 'Cet écran a rencontré un problème.', body: 'Rien n’est perdu. Réessayez, ou revenez à Aujourd’hui.', retry: 'Réessayer', home: 'Retour à Aujourd’hui' },
}

interface Props {
  lang: Lang
  resetKey?: string
  noHome?: boolean
  children: ReactNode
}

interface State { error: Error | null }

export class ErrorBoundary extends Component<Props, State> {
  state: State = { error: null }

  static getDerivedStateFromError(error: Error): State {
    return { error }
  }

  componentDidCatch(error: Error, info: ErrorInfo) {
    console.error('screen error', error, info.componentStack)
  }

  componentDidUpdate(prev: Props) {
    if (this.state.error && prev.resetKey !== this.props.resetKey) this.setState({ error: null })
  }

  render() {
    if (!this.state.error) return this.props.children
    const t = COPY[this.props.lang]
    return (
      <div className="screen-error" role="alert">
        <h1>{t.title}</h1>
        <p>{t.body}</p>
        <p className="screen-error__actions">
          <button type="button" className="btn primary" onClick={() => this.setState({ error: null })}>{t.retry}</button>
          {!this.props.noHome && <a className="btn text" href="/">{t.home}</a>}
        </p>
      </div>
    )
  }
}
