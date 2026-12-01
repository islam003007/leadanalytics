import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { LeadsTrendChart } from './LeadsTrendChart'
import { RepBarChart } from './RepBarChart'
import { SourceDonutChart } from './SourceDonutChart'
import { StatusBarChart } from './StatusBarChart'

const breakdown = [
  { id: 'WEB', name: 'Website', count: 7 },
  { id: 'CALL', name: 'Call', count: 3 },
]

const trend = [
  { bucketStartUtc: '2026-11-29T00:00:00Z', label: 'Nov 29', count: 2 },
  { bucketStartUtc: '2026-11-30T00:00:00Z', label: 'Nov 30', count: 8 },
]

describe('dashboard charts', () => {
  it('renders the source donut total, legend, and percentages', () => {
    const { container } = render(<SourceDonutChart data={breakdown} />)

    expect(container.querySelector('.recharts-responsive-container')).toBeInTheDocument()
    expect(screen.getByText('10')).toBeInTheDocument()
    expect(screen.getByText('Website')).toBeInTheDocument()
    expect(screen.getByText('Call')).toBeInTheDocument()
    expect(screen.getByText('70%')).toBeInTheDocument()
    expect(screen.getByText('30%')).toBeInTheDocument()
  })

  it('renders the trend, status, and representative chart containers', () => {
    const { container: trendContainer } = render(<LeadsTrendChart data={trend} />)
    expect(trendContainer.querySelector('.recharts-responsive-container')).toBeInTheDocument()

    const { container: statusContainer } = render(<StatusBarChart data={breakdown} />)
    expect(statusContainer.querySelector('.recharts-responsive-container')).toBeInTheDocument()

    const { container: repContainer } = render(<RepBarChart data={breakdown} />)
    expect(repContainer.querySelector('.recharts-responsive-container')).toBeInTheDocument()
  })

  it('renders charts with empty data without crashing', () => {
    render(<LeadsTrendChart data={[]} />)
    render(<StatusBarChart data={[]} />)
    render(<RepBarChart data={[]} />)
    render(<SourceDonutChart data={[]} />)

    expect(screen.getByText('0')).toBeInTheDocument()
  })
})
