import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, type RenderOptions } from '@testing-library/react'
import type { ReactElement, ReactNode } from 'react'
import { MemoryRouter } from 'react-router-dom'

import { LangProvider, type Lang } from '@/shared/i18n'
import { ThemeProvider } from '@/shared/theme'

interface Options extends Omit<RenderOptions, 'wrapper'> {
  lang?: Lang
  route?: string
}

export function renderWithProviders(ui: ReactElement, { lang = 'en', route = '/', ...options }: Options = {}) {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  function Wrapper({ children }: { children: ReactNode }) {
    return (
      <QueryClientProvider client={client}>
        <ThemeProvider>
          <LangProvider defaultLang={lang}>
            <MemoryRouter initialEntries={[route]}>{children}</MemoryRouter>
          </LangProvider>
        </ThemeProvider>
      </QueryClientProvider>
    )
  }
  return { client, ...render(ui, { wrapper: Wrapper, ...options }) }
}
