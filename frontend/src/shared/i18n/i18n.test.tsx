import { act, render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'

import { defineCopy, LangProvider, useCopy, useLang } from './index'

const COPY = defineCopy({ en: { hello: 'Hello' }, fr: { hello: 'Bonjour' } })

function Greeting() {
  const t = useCopy(COPY)
  const { toggle } = useLang()
  return <button onClick={toggle}>{t.hello}</button>
}

describe('LangProvider', () => {
  it('serves one language to every consumer and toggles it', () => {
    render(
      <LangProvider defaultLang="en">
        <Greeting />
        <Greeting />
      </LangProvider>,
    )
    expect(screen.getAllByText('Hello')).toHaveLength(2)
    act(() => screen.getAllByRole('button')[0]!.click())
    expect(screen.getAllByText('Bonjour')).toHaveLength(2)
    expect(document.documentElement.lang).toBe('fr')
  })
})
