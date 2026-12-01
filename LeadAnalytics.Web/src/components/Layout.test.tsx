import { screen, within } from '@testing-library/react'
import { Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { api } from '../api/client'
import { renderWithProviders } from '../test/render'
import { Layout } from './Layout'

const auth = vi.hoisted(() => ({
  current: {
    user: { username: 'admin' } as { username: string } | null,
    isLoading: false,
    login: vi.fn(),
    logout: vi.fn(),
  },
}))

vi.mock('../api/client', () => ({
  api: { syncStatus: vi.fn() },
}))
vi.mock('../auth/useAuth', () => ({
  useAuth: () => auth.current,
}))

const syncStatusMock = vi.mocked(api.syncStatus)

describe('Layout', () => {
  beforeEach(() => {
    syncStatusMock.mockResolvedValue({
      enabled: true,
      configured: true,
      webhookConfigured: true,
      lastSuccessfulSyncAtUtc: new Date().toISOString(),
      lastFullSyncAtUtc: new Date().toISOString(),
      lastAttemptAtUtc: new Date().toISOString(),
      lastError: null,
      lastFetchedCount: 10,
      totalLeads: 10,
      generatedAtUtc: new Date().toISOString(),
    })
  })

  it('renders navigation chrome around the active page', async () => {
    renderWithProviders(
      <Routes>
        <Route element={<Layout />}>
          <Route index element={<p>dashboard content</p>} />
        </Route>
      </Routes>,
    )

    expect(screen.getByText('dashboard content')).toBeInTheDocument()
    expect(screen.getAllByText('Lead Analytics').length).toBeGreaterThan(0)
    expect(
      within(screen.getByRole('complementary')).getByRole('link', { name: 'Dashboard' }),
    ).toBeInTheDocument()
    expect(await screen.findByText('Synced')).toBeInTheDocument()
  })
})
