import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { api } from '../api/client'
import { renderWithProviders } from '../test/render'
import { Sidebar } from './Sidebar'

const auth = vi.hoisted(() => ({
  current: {
    user: { username: 'admin' } as { username: string } | null,
    isLoading: false,
    login: vi.fn(),
    logout: vi.fn(),
  },
}))

vi.mock('../api/client', () => ({
  api: { syncStatus: vi.fn(), syncNow: vi.fn() },
}))
vi.mock('../auth/useAuth', () => ({
  useAuth: () => auth.current,
}))

const syncStatusMock = vi.mocked(api.syncStatus)
const syncNowMock = vi.mocked(api.syncNow)

const syncStatus = {
  enabled: true,
  configured: true,
  webhookConfigured: true,
  lastSuccessfulSyncAtUtc: new Date(Date.now() - 60_000).toISOString(),
  lastFullSyncAtUtc: new Date(Date.now() - 60_000).toISOString(),
  lastAttemptAtUtc: new Date().toISOString(),
  lastError: null,
  lastFetchedCount: 10,
  totalLeads: 10,
  generatedAtUtc: new Date().toISOString(),
}

describe('Sidebar', () => {
  beforeEach(() => {
    auth.current.logout.mockReset()
    syncStatusMock.mockReset()
    syncNowMock.mockReset()
  })

  it('shows navigation, admin identity, and sync status', async () => {
    syncStatusMock.mockResolvedValue(syncStatus)
    renderWithProviders(<Sidebar />)

    expect(screen.getByRole('link', { name: 'Dashboard' })).toHaveAttribute('href', '/')
    expect(screen.getByRole('link', { name: 'Leads' })).toHaveAttribute('href', '/leads')
    expect(screen.getByText('admin')).toBeInTheDocument()
    expect(await screen.findByText('Synced')).toBeInTheDocument()
    expect(screen.getByText('10 leads stored')).toBeInTheDocument()
    expect(screen.getByText('1 minute ago')).toBeInTheDocument()
  })

  it('shows sync errors and the stored count', async () => {
    syncStatusMock.mockResolvedValue({ ...syncStatus, lastError: 'Bitrix timeout' })
    renderWithProviders(<Sidebar />)

    expect(await screen.findByText('Sync attention')).toBeInTheDocument()
    expect(screen.getByText('Bitrix timeout')).toBeInTheDocument()
    expect(screen.getByText('10 leads stored')).toBeInTheDocument()
  })

  it('shows a loading skeleton while sync status resolves', () => {
    syncStatusMock.mockReturnValue(new Promise(() => {}))
    renderWithProviders(<Sidebar />)

    expect(document.querySelectorAll('.animate-pulse').length).toBeGreaterThan(0)
    expect(screen.queryByText('Synced')).not.toBeInTheDocument()
  })

  it('signs out from the sidebar', async () => {
    const user = userEvent.setup()
    syncStatusMock.mockResolvedValue(syncStatus)
    renderWithProviders(<Sidebar />)

    await user.click(screen.getByTitle('Sign out'))

    await waitFor(() => expect(auth.current.logout).toHaveBeenCalledOnce())
  })

  it('triggers a real sync from the status card', async () => {
    const user = userEvent.setup()
    syncStatusMock.mockResolvedValue(syncStatus)
    syncNowMock.mockResolvedValue({
      fetched: 1,
      applied: 1,
      markedDeleted: 0,
      fullSync: false,
      completedAtUtc: new Date().toISOString(),
      watermarkUtc: new Date().toISOString(),
    })
    renderWithProviders(<Sidebar />)

    await screen.findByText('Synced')
    await user.click(screen.getByTitle('Sync now'))

    await waitFor(() => expect(syncNowMock).toHaveBeenCalledOnce())
    await waitFor(() => expect(syncStatusMock).toHaveBeenCalledTimes(2))
  })

  it('shows a sync failure message', async () => {
    const user = userEvent.setup()
    syncStatusMock.mockResolvedValue(syncStatus)
    syncNowMock.mockRejectedValue(new Error('A sync is already running.'))
    renderWithProviders(<Sidebar />)

    await screen.findByText('Synced')
    await user.click(screen.getByTitle('Sync now'))

    expect(await screen.findByText('A sync is already running.')).toBeInTheDocument()
  })
})
