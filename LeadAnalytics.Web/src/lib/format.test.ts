import { describe, expect, it, vi } from 'vitest'
import { formatDate, formatNumber, formatShortDate, timeAgo } from './format'

describe('format helpers', () => {
  it('formats dates and nulls', () => {
    expect(formatDate('2026-11-30T15:52:00')).toBe('Nov 30, 2026 · 15:52')
    expect(formatDate(null)).toBe('—')
    expect(formatShortDate('2026-11-30')).toBe('Nov 30, 2026')
    expect(formatShortDate(undefined)).toBe('—')
  })

  it('formats relative time', () => {
    vi.useFakeTimers()
    vi.setSystemTime(new Date('2026-11-30T12:00:00Z'))

    expect(timeAgo('2026-11-30T10:00:00Z')).toBe('2 hours ago')
    expect(timeAgo(null)).toBe('Never')
  })

  it('formats numbers', () => {
    expect(formatNumber(1234567)).toBe('1,234,567')
    expect(formatNumber(0)).toBe('0')
  })
})
