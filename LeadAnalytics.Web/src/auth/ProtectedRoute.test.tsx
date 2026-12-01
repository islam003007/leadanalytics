import { screen } from '@testing-library/react'
import { Route, Routes, useLocation } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { renderWithProviders } from '../test/render'
import { ProtectedRoute } from './ProtectedRoute'

const auth = vi.hoisted(() => ({
  current: {
    user: null as { username: string } | null,
    isLoading: false,
    login: vi.fn(),
    logout: vi.fn(),
  },
}))

vi.mock('./useAuth', () => ({
  useAuth: () => auth.current,
}))

function PrivatePage() {
  return <p>private dashboard</p>
}

function LoginPage() {
  const location = useLocation()
  const state = location.state as { from?: { pathname?: string } } | null
  return <p>login page from:{state?.from?.pathname ?? 'none'}</p>
}

function renderRoutes(route = '/') {
  renderWithProviders(
    <Routes>
      <Route element={<ProtectedRoute />}>
        <Route path="/" element={<PrivatePage />} />
      </Route>
      <Route path="/login" element={<LoginPage />} />
    </Routes>,
    { route },
  )
}

describe('ProtectedRoute', () => {
  beforeEach(() => {
    auth.current = {
      user: null,
      isLoading: false,
      login: vi.fn(),
      logout: vi.fn(),
    }
  })

  it('shows a session loader while auth is resolving', () => {
    auth.current.isLoading = true
    renderRoutes()

    expect(screen.getByText('Checking your session')).toBeInTheDocument()
    expect(screen.queryByText('private dashboard')).not.toBeInTheDocument()
  })

  it('redirects signed-out users to login with the original location', () => {
    renderRoutes()

    expect(screen.getByText('login page from:/')).toBeInTheDocument()
  })

  it('renders the protected route for authenticated users', () => {
    auth.current.user = { username: 'admin' }
    renderRoutes()

    expect(screen.getByText('private dashboard')).toBeInTheDocument()
    expect(screen.queryByText(/login page/)).not.toBeInTheDocument()
  })
})
