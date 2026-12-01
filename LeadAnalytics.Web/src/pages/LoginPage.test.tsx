import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { renderWithProviders } from '../test/render'
import { LoginPage } from './LoginPage'

const auth = vi.hoisted(() => ({
  current: {
    user: null as { username: string } | null,
    isLoading: false,
    login: vi.fn(),
    logout: vi.fn(),
  },
}))

vi.mock('../auth/useAuth', () => ({
  useAuth: () => auth.current,
}))

describe('LoginPage', () => {
  beforeEach(() => {
    auth.current = {
      user: null,
      isLoading: false,
      login: vi.fn(),
      logout: vi.fn(),
    }
  })

  it('submits trimmed credentials', async () => {
    const user = userEvent.setup()
    auth.current.login.mockResolvedValue(undefined)

    renderWithProviders(<LoginPage />, { route: '/login' })
    await user.type(screen.getByLabelText('Username'), '  admin  ')
    await user.type(screen.getByLabelText('Password'), 'secret')
    await user.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(auth.current.login).toHaveBeenCalledWith('admin', 'secret')
  })

  it('shows the login error returned by the API', async () => {
    const user = userEvent.setup()
    auth.current.login.mockRejectedValue(new Error('Invalid username or password.'))

    renderWithProviders(<LoginPage />, { route: '/login' })
    await user.type(screen.getByLabelText('Username'), 'admin')
    await user.type(screen.getByLabelText('Password'), 'wrong')
    await user.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(await screen.findByText('Invalid username or password.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Sign in' })).toBeEnabled()
  })

  it('toggles password visibility', async () => {
    const user = userEvent.setup()

    renderWithProviders(<LoginPage />, { route: '/login' })
    const password = screen.getByLabelText('Password')
    expect(password).toHaveAttribute('type', 'password')

    await user.click(screen.getByLabelText('Show password'))
    expect(password).toHaveAttribute('type', 'text')

    await user.click(screen.getByLabelText('Hide password'))
    expect(password).toHaveAttribute('type', 'password')
  })

  it('redirects an already-authenticated admin to the dashboard', () => {
    auth.current.user = { username: 'admin' }

    renderWithProviders(<LoginPage />, { route: '/login' })

    expect(screen.queryByLabelText('Username')).not.toBeInTheDocument()
  })
})
