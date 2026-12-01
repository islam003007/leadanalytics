import { act, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { api } from '../api/client'
import { createTestQueryClient, renderWithProviders } from '../test/render'
import { AuthProvider } from './AuthProvider'
import { useAuth } from './useAuth'

vi.mock('../api/client', () => ({
  api: {
    me: vi.fn(),
    login: vi.fn(),
    logout: vi.fn(),
  },
}))

const meMock = vi.mocked(api.me)
const loginMock = vi.mocked(api.login)
const logoutMock = vi.mocked(api.logout)

function AuthProbe() {
  const { user, isLoading, login, logout } = useAuth()

  return (
    <div>
      <p data-testid="auth-state">{isLoading ? 'loading' : (user?.username ?? 'guest')}</p>
      <button type="button" onClick={() => void login('admin', 'secret')}>
        login
      </button>
      <button
        type="button"
        onClick={() => {
          void logout().catch(() => {})
        }}
      >
        logout
      </button>
    </div>
  )
}

function renderAuth() {
  return renderWithProviders(
    <AuthProvider>
      <AuthProbe />
    </AuthProvider>,
  )
}

describe('AuthProvider', () => {
  beforeEach(() => {
    meMock.mockReset()
    loginMock.mockReset()
    logoutMock.mockReset()
  })

  it('resolves the current session', async () => {
    meMock.mockResolvedValue({ username: 'admin' })
    renderAuth()

    expect(screen.getByTestId('auth-state')).toHaveTextContent('loading')
    await waitFor(() => expect(screen.getByTestId('auth-state')).toHaveTextContent('admin'))
  })

  it('sets the user after login and clears other queries on logout', async () => {
    const user = userEvent.setup()
    meMock.mockResolvedValue(null)
    loginMock.mockResolvedValue({ username: 'admin' })
    logoutMock.mockResolvedValue(undefined)
    const { queryClient } = renderAuth()

    await waitFor(() => expect(screen.getByTestId('auth-state')).toHaveTextContent('guest'))

    await user.click(screen.getByRole('button', { name: 'login' }))
    await waitFor(() => expect(screen.getByTestId('auth-state')).toHaveTextContent('admin'))
    expect(loginMock).toHaveBeenCalledWith('admin', 'secret')

    queryClient.setQueryData(['leads', { page: 1 }], { items: [] })
    await user.click(screen.getByRole('button', { name: 'logout' }))

    await waitFor(() => expect(screen.getByTestId('auth-state')).toHaveTextContent('guest'))
    expect(queryClient.getQueryData(['auth', 'me'])).toBeNull()
    expect(queryClient.getQueryData(['leads', { page: 1 }])).toBeUndefined()
  })

  it('clears the session when a protected request reports unauthorized', async () => {
    meMock.mockResolvedValue({ username: 'admin' })
    renderAuth()

    await waitFor(() => expect(screen.getByTestId('auth-state')).toHaveTextContent('admin'))

    act(() => {
      window.dispatchEvent(new Event('auth:unauthorized'))
    })

    await waitFor(() => expect(screen.getByTestId('auth-state')).toHaveTextContent('guest'))
  })

  it('still clears local session state when logout fails', async () => {
    const user = userEvent.setup()
    meMock.mockResolvedValue({ username: 'admin' })
    logoutMock.mockRejectedValue(new Error('network down'))
    renderAuth()

    await waitFor(() => expect(screen.getByTestId('auth-state')).toHaveTextContent('admin'))

    await user.click(screen.getByRole('button', { name: 'logout' }))

    await waitFor(() => expect(screen.getByTestId('auth-state')).toHaveTextContent('guest'))
  })

  it('starts a fresh cache when rendered with a new client', () => {
    meMock.mockReturnValue(new Promise(() => {}))
    const queryClient = createTestQueryClient()

    renderWithProviders(
      <AuthProvider>
        <AuthProbe />
      </AuthProvider>,
      { queryClient },
    )

    expect(screen.getByTestId('auth-state')).toHaveTextContent('loading')
    expect(queryClient.getQueryState(['auth', 'me'])?.status).toBe('pending')
  })
})
