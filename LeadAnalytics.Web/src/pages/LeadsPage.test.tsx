import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useLocation } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { api } from '../api/client'
import type { LeadDetails, LeadFilterOptions, LeadListItem, LeadsResponse } from '../api/types'
import { renderWithProviders } from '../test/render'
import { LeadsPage } from './LeadsPage'

vi.mock('../api/client', () => ({
  api: {
    leads: vi.fn(),
    filterOptions: vi.fn(),
    lead: vi.fn(),
  },
}))

const leadsMock = vi.mocked(api.leads)
const optionsMock = vi.mocked(api.filterOptions)
const leadDetailsMock = vi.mocked(api.lead)

const lead: LeadListItem = {
  id: 'lead-1',
  bitrixId: 101,
  name: 'Demo 01',
  phone: '+201000000001',
  email: 'demo@example.com',
  sourceId: 'WEB',
  sourceName: 'Website',
  statusId: 'NEW',
  statusName: 'New',
  assignedToId: 1,
  assignedToName: 'Alice',
  createdAtUtc: '2026-11-30T10:00:00Z',
}

const details: LeadDetails = {
  ...lead,
  firstName: 'Demo',
  lastName: 'One',
  updatedAtUtc: '2026-11-30T11:00:00Z',
  syncedAtUtc: '2026-11-30T12:00:00Z',
  bitrixUrl: 'https://portal.example/crm/lead/details/101/',
}

const response: LeadsResponse = {
  items: [lead],
  page: 1,
  pageSize: 25,
  totalCount: 1,
  totalPages: 1,
}

const options: LeadFilterOptions = {
  statuses: [{ id: 'NEW', name: 'New', count: 1 }],
  sources: [{ id: 'WEB', name: 'Website', count: 1 }],
  assignees: [
    { id: 'unassigned', name: 'Unassigned', count: 1 },
    { id: '1', name: 'Alice', count: 1 },
  ],
}

function LocationProbe() {
  const location = useLocation()
  return <p data-testid="location">{`${location.pathname}${location.search}`}</p>
}

function renderPage(route = '/leads') {
  renderWithProviders(
    <>
      <LeadsPage />
      <LocationProbe />
    </>,
    { route },
  )
}

describe('LeadsPage', () => {
  beforeEach(() => {
    leadsMock.mockReset()
    optionsMock.mockReset()
    leadDetailsMock.mockReset()
    leadsMock.mockResolvedValue(response)
    optionsMock.mockResolvedValue(options)
  })

  it('maps the unassigned URL state to the API query', async () => {
    leadsMock.mockResolvedValue({ ...response, items: [], totalCount: 0, totalPages: 0 })

    renderPage('/leads?unassigned=true')

    await waitFor(() =>
      expect(leadsMock).toHaveBeenCalledWith(
        expect.objectContaining({
          unassigned: true,
          assignedToId: undefined,
          page: 1,
          pageSize: 25,
        }),
      ),
    )
    expect(screen.getByLabelText('Filter by sales representative')).toHaveValue('unassigned')
    expect(await screen.findByText('No leads found')).toBeInTheDocument()
  })

  it('updates the URL and API query when a status filter changes', async () => {
    const user = userEvent.setup()
    renderPage()

    await screen.findByRole('table')
    await user.selectOptions(screen.getByLabelText('Filter by status'), 'NEW')

    await waitFor(() =>
      expect(leadsMock).toHaveBeenLastCalledWith(
        expect.objectContaining({ statusId: 'NEW', page: 1 }),
      ),
    )
    expect(screen.getByTestId('location')).toHaveTextContent('statusId=NEW')
  })

  it('debounces search input into the API query', async () => {
    const user = userEvent.setup()
    renderPage()

    await screen.findByRole('table')
    await user.type(screen.getByLabelText('Search leads'), 'Demo 01')

    await waitFor(
      () =>
        expect(leadsMock).toHaveBeenLastCalledWith(
          expect.objectContaining({ search: 'Demo 01', page: 1 }),
        ),
      { timeout: 2000 },
    )
  })

  it('clears filters', async () => {
    const user = userEvent.setup()
    renderPage('/leads?statusId=NEW&sourceId=WEB')

    await waitFor(() => expect(leadsMock).toHaveBeenCalled())
    await user.click(screen.getByRole('button', { name: 'Clear' }))

    await waitFor(() =>
      expect(leadsMock).toHaveBeenLastCalledWith(
        expect.objectContaining({ statusId: undefined, sourceId: undefined, page: 1 }),
      ),
    )
  })

  it('navigates to the next page and shows the range', async () => {
    const user = userEvent.setup()
    leadsMock.mockResolvedValue({
      items: [],
      page: 2,
      pageSize: 10,
      totalCount: 25,
      totalPages: 3,
    })
    renderPage('/leads?page=2&pageSize=10')

    expect(await screen.findByText('Page 2 of 3')).toBeInTheDocument()
    expect(screen.getByText('Showing 11–20 of 25')).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Next' }))

    await waitFor(() =>
      expect(leadsMock).toHaveBeenLastCalledWith(expect.objectContaining({ page: 3 })),
    )
    expect(screen.getByTestId('location')).toHaveTextContent('page=3')
  })

  it('refreshes the leads and filter options from the header button', async () => {
    const user = userEvent.setup()
    renderPage()

    await screen.findByRole('table')
    expect(leadsMock).toHaveBeenCalledTimes(1)

    await user.click(screen.getByRole('button', { name: 'Refresh' }))

    await waitFor(() => expect(leadsMock).toHaveBeenCalledTimes(2))
    expect(optionsMock).toHaveBeenCalledTimes(2)
  })

  it('shows an error state when leads cannot load', async () => {
    leadsMock.mockRejectedValueOnce(new Error('leads unavailable'))
    renderPage()

    expect(await screen.findByText('Could not load leads')).toBeInTheDocument()
    expect(screen.getByText('leads unavailable')).toBeInTheDocument()
  })

  it('opens the details drawer from a table row', async () => {
    const user = userEvent.setup()
    leadDetailsMock.mockResolvedValue(details)
    renderPage()

    const table = await screen.findByRole('table')
    await user.click(within(table).getByText('Demo 01'))

    await waitFor(() => expect(leadDetailsMock).toHaveBeenCalledWith('lead-1'))
    expect(await screen.findByRole('dialog', { name: 'Lead details' })).toBeInTheDocument()
  })
})
