import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { renderWithProviders } from '../test/render'
import { MobileHeader } from './MobileHeader'

const auth = vi.hoisted(() => ({
  current: {
    user: { username: 'admin' } as { username: string } | null,
    isLoading: false,
    login: vi.fn(),
    logout: vi.fn(),
  },
}))

vi.mock('../auth/useAuth', () => ({
  useAuth: () => auth.current,
}))

describe('MobileHeader', () => {
  beforeEach(() => {
    auth.current.logout.mockReset()
  })

  it('provides dashboard/leads navigation and sign out', async () => {
    const user = userEvent.setup()
    renderWithProviders(<MobileHeader />, { route: '/leads' })

    expect(screen.getByTitle('Dashboard')).toHaveAttribute('href', '/')
    expect(screen.getByTitle('Leads')).toHaveAttribute('href', '/leads')

    await user.click(screen.getByTitle('Sign out'))
    expect(auth.current.logout).toHaveBeenCalledOnce()
  })
})
