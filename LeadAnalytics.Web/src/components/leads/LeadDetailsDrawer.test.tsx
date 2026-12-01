import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { api } from '../../api/client'
import type { LeadDetails } from '../../api/types'
import { renderWithProviders } from '../../test/render'
import { LeadDetailsDrawer } from './LeadDetailsDrawer'

vi.mock('../../api/client', () => ({
  api: { lead: vi.fn() },
}))

const leadMock = vi.mocked(api.lead)

const lead: LeadDetails = {
  id: 'lead-1',
  bitrixId: 101,
  name: 'Acme Lead',
  firstName: 'Acme',
  lastName: 'Lead',
  phone: '+201000000001',
  email: 'acme@example.com',
  sourceId: 'WEB',
  sourceName: 'Website',
  statusId: 'NEW',
  statusName: 'New',
  assignedToId: 1,
  assignedToName: 'Alice',
  createdAtUtc: '2026-11-30T10:00:00Z',
  updatedAtUtc: '2026-11-30T11:00:00Z',
  syncedAtUtc: '2026-11-30T12:00:00Z',
  bitrixUrl: 'https://portal.example/crm/lead/details/101/',
}

describe('LeadDetailsDrawer', () => {
  beforeEach(() => {
    leadMock.mockReset()
  })

  it('loads and renders the full lead, including the Bitrix link', async () => {
    leadMock.mockResolvedValue(lead)
    renderWithProviders(<LeadDetailsDrawer leadId="lead-1" onClose={vi.fn()} />)

    expect(screen.getByText('Loading…')).toBeInTheDocument()
    expect(await screen.findByText('Acme Lead')).toBeInTheDocument()
    expect(screen.getByText('Bitrix #101')).toBeInTheDocument()
    expect(screen.getByText('+201000000001')).toBeInTheDocument()
    expect(screen.getByText('acme@example.com')).toBeInTheDocument()
    expect(screen.getByText('Alice')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Open in Bitrix24/ })).toHaveAttribute(
      'href',
      lead.bitrixUrl,
    )

    await waitFor(() =>
      expect(screen.getByLabelText('Close lead details')).toHaveFocus(),
    )
  })

  it('closes with Escape and traps keyboard focus', async () => {
    const user = userEvent.setup()
    const onClose = vi.fn()
    leadMock.mockResolvedValue(lead)
    renderWithProviders(<LeadDetailsDrawer leadId="lead-1" onClose={onClose} />)

    await screen.findByText('Acme Lead')
    const closeButton = screen.getByLabelText('Close lead details')
    await waitFor(() => expect(closeButton).toHaveFocus())

    await user.tab({ shift: true })
    expect(screen.getByRole('button', { name: 'Close', exact: true })).toHaveFocus()

    await user.keyboard('{Escape}')
    expect(onClose).toHaveBeenCalledOnce()
  })

  it('restores focus to the previously focused element on unmount', async () => {
    leadMock.mockResolvedValue(lead)
    const trigger = document.createElement('button')
    trigger.textContent = 'Open details'
    document.body.append(trigger)
    trigger.focus()

    const { unmount } = renderWithProviders(
      <LeadDetailsDrawer leadId="lead-1" onClose={vi.fn()} />,
    )

    await waitFor(() =>
      expect(screen.getByLabelText('Close lead details')).toHaveFocus(),
    )

    unmount()
    expect(trigger).toHaveFocus()
    trigger.remove()
  })

  it('shows an error and retries the request', async () => {
    const user = userEvent.setup()
    leadMock.mockRejectedValueOnce(new Error('boom')).mockResolvedValueOnce(lead)
    renderWithProviders(<LeadDetailsDrawer leadId="lead-1" onClose={vi.fn()} />)

    expect(await screen.findByText('Could not load this lead')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Try again' }))

    expect(await screen.findByText('Acme Lead')).toBeInTheDocument()
    expect(leadMock).toHaveBeenCalledTimes(2)
  })

  it('does not render or request when closed', () => {
    renderWithProviders(<LeadDetailsDrawer leadId={null} onClose={vi.fn()} />)

    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    expect(leadMock).not.toHaveBeenCalled()
  })
})
