import { lazy, Suspense } from 'react'
import { Navigate, Route, Routes, useLocation } from 'react-router-dom'

import { feature } from '@/shared/config'
import { useLang } from '@/shared/i18n'
import { ErrorBoundary } from '@/shared/ui'

import { RequireAuth, RequireOnboarded, RequireTerms } from './guards'
import { AppShell } from './layout/AppShell'

const LoginPage = lazy(() => import('@/features/auth').then((m) => ({ default: m.LoginPage })))
const WelcomePage = lazy(() => import('@/features/onboarding').then((m) => ({ default: m.WelcomePage })))
const LegalPage = lazy(() => import('@/features/legal').then((m) => ({ default: m.LegalPage })))
const DashboardPage = lazy(() => import('@/features/dashboard').then((m) => ({ default: m.DashboardPage })))
const CardsPage = lazy(() => import('@/features/cards').then((m) => ({ default: m.CardsPage })))
const StudyPage = lazy(() => import('@/features/study').then((m) => ({ default: m.StudyPage })))
const StudyLibraryPage = lazy(() => import('@/features/study').then((m) => ({ default: m.StudyLibraryPage })))
const JoinPage = lazy(() => import('@/features/study').then((m) => ({ default: m.JoinPage })))
const MaterialsPage = lazy(() => import('@/features/materials').then((m) => ({ default: m.MaterialsPage })))
const AnatomyPage = lazy(() => import('@/features/anatomy').then((m) => ({ default: m.AnatomyPage })))
const TopicsPage = lazy(() => import('@/features/topics').then((m) => ({ default: m.TopicsPage })))
const ExamPage = lazy(() => import('@/features/exam').then((m) => ({ default: m.ExamPage })))
const StatsPage = lazy(() => import('@/features/stats').then((m) => ({ default: m.StatsPage })))
const SettingsPage = lazy(() => import('@/features/account').then((m) => ({ default: m.SettingsPage })))

export function App() {
  const { lang } = useLang()
  const { pathname } = useLocation()
  const assistant = feature('assistant')
  return (
    <ErrorBoundary lang={lang} resetKey={pathname} noHome>
    <Suspense fallback={<div className="auth-wait" aria-busy="true" />}>
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/forgot-password" element={<LoginPage view="forgot" />} />
        <Route path="/reset-password" element={<LoginPage view="reset" />} />
        <Route path="/verify-email" element={<LoginPage view="verify" />} />
        <Route path="/auth/google" element={<LoginPage view="google" />} />
        <Route path="/terms" element={<LegalPage doc="terms" />} />
        <Route path="/privacy" element={<LegalPage doc="privacy" />} />
        <Route path="/welcome" element={<RequireAuth><RequireTerms><WelcomePage /></RequireTerms></RequireAuth>} />
        <Route element={<RequireAuth><RequireTerms><RequireOnboarded><AppShell /></RequireOnboarded></RequireTerms></RequireAuth>}>
          <Route index element={<DashboardPage />} />
          <Route path="study" element={<StudyLibraryPage />} />
          <Route path="study/session" element={<StudyPage />} />
          <Route path="join/:code" element={<JoinPage />} />
          <Route path="cards" element={<CardsPage />} />
          <Route path="topics" element={<TopicsPage />} />
          {assistant && <Route path="materials" element={<MaterialsPage />} />}
          {assistant && <Route path="anatomy" element={<AnatomyPage />} />}
          {assistant && <Route path="exam" element={<ExamPage />} />}
          <Route path="stats" element={<StatsPage />} />
          <Route path="settings" element={<SettingsPage />} />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Route>
      </Routes>
    </Suspense>
    </ErrorBoundary>
  )
}
