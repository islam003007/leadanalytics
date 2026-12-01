import { fireEvent, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { DateRangeFilter } from './DateRangeFilter'

describe('DateRangeFilter', () => {
  it('emits every preset', async () => {
    const user = userEvent.setup()
    const onChange = vi.fn()

    render(<DateRangeFilter period="Last30Days" onChange={onChange} />)

    for (const label of ['Today', 'Last 7 days', 'Last 30 days', 'This month', 'Last month']) {
      await user.click(screen.getByRole('button', { name: label }))
    }

    expect(onChange.mock.calls.map(([period]) => period)).toEqual([
      'Today',
      'Last7Days',
      'Last30Days',
      'ThisMonth',
      'LastMonth',
    ])
  })

  it('applies a valid custom range', async () => {
    const user = userEvent.setup()
    const onChange = vi.fn()

    render(<DateRangeFilter period="Last30Days" onChange={onChange} />)
    await user.click(screen.getByRole('button', { name: 'Custom' }))

    fireEvent.change(screen.getByLabelText('Custom range start'), {
      target: { value: '2026-11-01' },
    })
    fireEvent.change(screen.getByLabelText('Custom range end'), {
      target: { value: '2026-11-30' },
    })

    const apply = screen.getByRole('button', { name: 'Apply' })
    expect(apply).toBeEnabled()
    await user.click(apply)

    expect(onChange).toHaveBeenCalledWith('Custom', '2026-11-01', '2026-11-30')
  })

  it('blocks incomplete or reversed custom ranges', () => {
    const onChange = vi.fn()

    render(<DateRangeFilter period="Custom" from="2026-11-30" to="2026-11-30" onChange={onChange} />)

    expect(screen.getByLabelText('Custom range start')).toHaveValue('2026-11-30')
    expect(screen.getByLabelText('Custom range end')).toHaveValue('2026-11-30')

    fireEvent.change(screen.getByLabelText('Custom range end'), {
      target: { value: '2026-11-01' },
    })

    expect(screen.getByRole('button', { name: 'Apply' })).toBeDisabled()
    expect(onChange).not.toHaveBeenCalled()
  })

  it('toggles the custom editor', async () => {
    const user = userEvent.setup()

    render(<DateRangeFilter period="Today" onChange={vi.fn()} />)

    expect(screen.queryByLabelText('Custom range start')).not.toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Custom' }))
    expect(screen.getByLabelText('Custom range start')).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Custom' }))
    expect(screen.queryByLabelText('Custom range start')).not.toBeInTheDocument()
  })
})
