import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'

import '@/shared/styles/index.css'

import { App } from '@/app/App'
import { Providers } from '@/app/providers'
import { bootTheme } from '@/shared/theme'

bootTheme()

const container = document.getElementById('root')
if (!container) throw new Error('Root container #root is missing from index.html')

createRoot(container).render(
  <StrictMode>
    <Providers>
      <App />
    </Providers>
  </StrictMode>,
)
