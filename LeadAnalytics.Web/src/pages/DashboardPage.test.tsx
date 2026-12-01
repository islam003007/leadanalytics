import { fireEvent, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { api } from '../api/client'
import type { DashboardResponse } from '../api/types'
import { renderWithProviders } from '../test/render'
import { DashboardPage } from './DashboardPage'

vi.mock('../api/client', () => ({
  api: { dashboard: vi.fn() },
}))

vi.mock('../components/charts/LeadsTrendChart', () => ({
  LeadsTrendChart: () => <div>trend chart</div>,
}))
vi.mock('../components/charts/RepBarChart', () => ({
  RepBarChart: () => <div>representative chart</div>,
}))
vi.mock('../components/charts/SourceDonutChart', () => ({
  SourceDonutChart: () => <div>source chart</div>,
}))
vi.mock('../components/charts/StatusBarChart', () => ({
  StatusBarChart: () => <div>status chart</div>,
}))

const dashboardMock = vi.mocked(api.dashboard)

const data: DashboardResponse = {
  range: {
    from: '2026-11-01',
    to: '2026-11-30',
    period: 'Last30Days',
    timeZone: 'Africa/Cairo',
    granularity: 'Day',
  },
  totals: {
    totalLeads: 10,
    newLeads: 4,
    previousPeriodNewLeads: 2,
    changePercent: 100,
  },
  byStatus: [{ id: 'NEW', name: 'New', count: 2 }],
  bySource: [{ id: 'WEB', name: 'Website', count: 3 }],
  byAssignee: [{ id: '1', name: 'Alice', count: 4 }],
  trend: [{ bucketStartUtc: '2026-11-30T00:00:00Z', label: 'Nov 30', count: 4 }],
  generatedAtUtc: '2026-11-30T12:00:00Z',
}

describe('DashboardPage', () => {
  beforeEach(() => {
    dashboardMock.mockReset()
  })

  it('renders loading, metrics, and all chart sections', async () => {
    dashboardMock.mockResolvedValue(data)
    renderWithProviders(<DashboardPage />, { route: '/?period=Last30Days' })

    expect(document.querySelectorAll('.animate-pulse').length).toBeGreaterThan(0)

    expect(await screen.findByText('Total leads')).toBeInTheDocument()
    expect(screen.getByText('New leads')).toBeInTheDocument()
    expect(screen.getByText('Top source')).toBeInTheDocument()
    expect(screen.getByText('Top representative')).toBeInTheDocument()
    expect(screen.getByText('Website')).toBeInTheDocument()
    expect(screen.getByText('Alice')).toBeInTheDocument()
    expect(screen.getByText('trend chart')).toBeInTheDocument()
    expect(screen.getByText('source chart')).toBeInTheDocument()
    expect(screen.getByText('status chart')).toBeInTheDocument()
    expect(screen.getByText('representative chart')).toBeInTheDocument()
    expect(screen.getByText(/vs 2 in the previous period/)).toBeInTheDocument()
    expect(dashboardMock).toHaveBeenCalledWith('Last30Days', undefined, undefined)
  })

  it('shows an error and retries the dashboard request', async () => {
    const user = userEvent.setup()
    dashboardMock.mockRejectedValueOnce(new Error('dashboard unavailable')).mockResolvedValueOnce(data)
    renderWithProviders(<DashboardPage />, { route: '/?period=Last30Days' })

    expect(await screen.findByText('Could not load the dashboard')).toBeInTheDocument()
    expect(screen.getByText('dashboard unavailable')).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Try again' }))

    expect(await screen.findByText('Total leads')).toBeInTheDocument()
    expect(dashboardMock).toHaveBeenCalledTimes(2)
  })

  it('blocks a custom range without dates', () => {
    renderWithProviders(<DashboardPage />, { route: '/?period=Custom' })

    expect(screen.getByText('Choose a custom range')).toBeInTheDocument()
    expect(dashboardMock).not.toHaveBeenCalled()
  })

  it('shows empty states when the period has no leads', async () => {
    dashboardMock.mockResolvedValue({
      ...data,
      totals: { totalLeads: 10, newLeads: 0, previousPeriodNewLeads: 0, changePercent: 0 },
      byStatus: [],
      bySource: [],
      byAssignee: [],
      trend: [],
    })
    renderWithProviders(<DashboardPage />, { route: '/?period=Last30Days' })

    expect(await screen.findByText('No leads in this period')).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'No source data' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'No status data' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'No representative data' })).toBeInTheDocument()
    expect(screen.getByText('No prior period data')).toBeInTheDocument()
  })

  it('refetches when the period changes or refresh is clicked', async () => {
    const user = userEvent.setup()
    dashboardMock.mockResolvedValue(data)
    renderWithProviders(<DashboardPage />, { route: '/?period=Last30Days' })

    await screen.findByText('Total leads')
    await user.click(screen.getByRole('button', { name: 'Today' }))

    await waitFor(() =>
      expect(dashboardMock).toHaveBeenLastCalledWith('Today', undefined, undefined),
    )

    await user.click(screen.getByRole('button', { name: 'Refresh' }))
    await waitFor(() => expect(dashboardMock).toHaveBeenCalledTimes(3))
  })

  it('passes custom dates through to the API', async () => {
    const user = userEvent.setup()
    dashboardMock.mockResolvedValue(data)
    renderWithProviders(<DashboardPage />, { route: '/?period=Last30Days' })

    await screen.findByText('Total leads')
    await user.click(screen.getByRole('button', { name: 'Custom' }))
    fireEvent.change(screen.getByLabelText('Custom range start'), {
      target: { value: '2026-11-01' },
    })
    fireEvent.change(screen.getByLabelText('Custom range end'), {
      target: { value: '2026-11-30' },
    })
    await user.click(screen.getByRole('button', { name: 'Apply' }))

    await waitFor(() =>
      expect(dashboardMock).toHaveBeenLastCalledWith('Custom', '2026-11-01', '2026-11-30'),
    )
  })
})
