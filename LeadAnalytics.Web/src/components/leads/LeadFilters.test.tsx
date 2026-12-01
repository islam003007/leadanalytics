import { fireEvent, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import type { LeadFilterOptions } from '../../api/types'
import { LeadFilters } from './LeadFilters'

const options: LeadFilterOptions = {
  statuses: [
    { id: 'NEW', name: 'New', count: 3 },
    { id: 'unknown', name: 'Unknown', count: 1 },
  ],
  sources: [
    { id: 'WEB', name: 'Website', count: 2 },
    { id: 'unknown', name: 'Unknown', count: 1 },
  ],
  assignees: [
    { id: 'unassigned', name: 'Unassigned', count: 1 },
    { id: '1', name: 'Alice', count: 2 },
  ],
}

function setup(overrides: Partial<Parameters<typeof LeadFilters>[0]> = {}) {
  const props = {
    search: '',
    statusId: '',
    sourceId: '',
    assignedToId: '',
    options,
    onSearch: vi.fn(),
    onStatus: vi.fn(),
    onSource: vi.fn(),
    onAssignee: vi.fn(),
    onClear: vi.fn(),
    ...overrides,
  }

  render(<LeadFilters {...props} />)
  return props
}

describe('LeadFilters', () => {
  it('always offers the unassigned option and includes counts', () => {
    setup()

    expect(screen.getByRole('option', { name: 'Unassigned (1)' })).toBeInTheDocument()
    expect(screen.getByRole('option', { name: 'Website (2)' })).toBeInTheDocument()
    expect(screen.getByRole('option', { name: 'New (3)' })).toBeInTheDocument()
    expect(screen.queryByRole('option', { name: /Unknown/ })).not.toBeInTheDocument()
  })

  it('offers unassigned even when the API has no unassigned count', () => {
    setup({ options: { statuses: [], sources: [], assignees: [] } })

    expect(screen.getByRole('option', { name: 'Unassigned' })).toBeInTheDocument()
  })

  it('emits search, status, source, and assignee changes', async () => {
    const user = userEvent.setup()
    const props = setup()

    fireEvent.change(screen.getByLabelText('Search leads'), { target: { value: 'acme' } })
    expect(props.onSearch).toHaveBeenLastCalledWith('acme')

    await user.selectOptions(screen.getByLabelText('Filter by status'), 'NEW')
    expect(props.onStatus).toHaveBeenCalledWith('NEW')

    await user.selectOptions(screen.getByLabelText('Filter by source'), 'WEB')
    expect(props.onSource).toHaveBeenCalledWith('WEB')

    await user.selectOptions(screen.getByLabelText('Filter by sales representative'), 'unassigned')
    expect(props.onAssignee).toHaveBeenCalledWith('unassigned')
  })

  it('disables clear when no filter is active and enables it otherwise', async () => {
    const user = userEvent.setup()
    const props = setup()

    expect(screen.getByRole('button', { name: 'Clear' })).toBeDisabled()

    await user.click(screen.getByRole('button', { name: 'Clear' }))
    expect(props.onClear).not.toHaveBeenCalled()

    render(
      <LeadFilters
        {...props}
        search="acme"
        onSearch={vi.fn()}
      />,
    )

    const clearButtons = screen.getAllByRole('button', { name: 'Clear' })
    expect(clearButtons[1]).toBeEnabled()
    await user.click(clearButtons[1])
    expect(props.onClear).toHaveBeenCalledOnce()
  })
})
