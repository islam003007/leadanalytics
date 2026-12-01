import { fireEvent, render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import type { LeadListItem } from '../../api/types'
import { formatDate } from '../../lib/format'
import { LeadsTable } from './LeadsTable'

const lead: LeadListItem = {
  id: 'lead-1',
  bitrixId: 101,
  name: 'Acme Lead',
  phone: '+201000000001',
  email: 'acme@example.com',
  sourceId: 'WEB',
  sourceName: 'Website',
  statusId: 'NEW',
  statusName: 'New',
  assignedToId: 1,
  assignedToName: 'Alice',
  createdAtUtc: '2026-11-30T10:00:00Z',
}

function renderTable(overrides: Partial<Parameters<typeof LeadsTable>[0]> = {}) {
  const props = {
    items: [lead],
    isLoading: false,
    sortBy: 'createdAt',
    sortDir: 'desc' as const,
    onSort: vi.fn(),
    onSelect: vi.fn(),
    ...overrides,
  }

  render(<LeadsTable {...props} />)
  return props
}

describe('LeadsTable', () => {
  it('renders all required columns and values', () => {
    renderTable()

    const table = screen.getByRole('table')
    expect(within(table).getByRole('columnheader', { name: /Lead/ })).toBeInTheDocument()
    expect(within(table).getByRole('columnheader', { name: 'Contact' })).toBeInTheDocument()
    expect(within(table).getByRole('columnheader', { name: /Source/ })).toBeInTheDocument()
    expect(within(table).getByRole('columnheader', { name: /Status/ })).toBeInTheDocument()
    expect(within(table).getByRole('columnheader', { name: /Assigned to/ })).toBeInTheDocument()
    expect(within(table).getByRole('columnheader', { name: /Created/ })).toBeInTheDocument()

    expect(within(table).getByText('Acme Lead')).toBeInTheDocument()
    expect(within(table).getByText('+201000000001')).toBeInTheDocument()
    expect(within(table).getByText('Website')).toBeInTheDocument()
    expect(within(table).getByText('New')).toBeInTheDocument()
    expect(within(table).getByText('Alice')).toBeInTheDocument()
    expect(within(table).getByText(formatDate(lead.createdAtUtc))).toBeInTheDocument()
  })

  it('shows the empty state', () => {
    renderTable({ items: [] })

    expect(screen.getByText('No leads found')).toBeInTheDocument()
    expect(screen.queryByRole('table')).not.toBeInTheDocument()
  })

  it('emits sort fields and toggles through the parent', async () => {
    const user = userEvent.setup()
    const props = renderTable()
    const table = screen.getByRole('table')

    await user.click(within(table).getByRole('button', { name: /Lead/ }))
    expect(props.onSort).toHaveBeenCalledWith('name')

    await user.click(within(table).getByRole('button', { name: /Source/ }))
    expect(props.onSort).toHaveBeenLastCalledWith('source')

    await user.click(within(table).getByRole('button', { name: /Assigned to/ }))
    expect(props.onSort).toHaveBeenLastCalledWith('assignedTo')

    await user.click(within(table).getByRole('button', { name: /Created/ }))
    expect(props.onSort).toHaveBeenLastCalledWith('createdAt')
  })

  it('opens a row by click or Enter without following contact links', async () => {
    const user = userEvent.setup()
    const props = renderTable()
    const table = screen.getByRole('table')
    const row = within(table).getByText('Acme Lead').closest('tr')!

    await user.click(row)
    expect(props.onSelect).toHaveBeenCalledWith('lead-1')

    fireEvent.keyDown(row, { key: ' ' })
    expect(props.onSelect).toHaveBeenCalledTimes(2)

    props.onSelect.mockClear()
    const phone = within(table).getByText('+201000000001')
    phone.addEventListener('click', (event) => event.preventDefault(), { once: true })
    await user.click(phone)
    expect(props.onSelect).not.toHaveBeenCalled()
  })

  it('renders the loading skeleton without the empty state', () => {
    renderTable({ items: [], isLoading: true })

    expect(screen.queryByText('No leads found')).not.toBeInTheDocument()
    expect(document.querySelectorAll('.animate-pulse').length).toBeGreaterThan(0)
  })
})
