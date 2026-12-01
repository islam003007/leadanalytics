import { afterEach, describe, expect, it, vi } from 'vitest'
import { api, ApiError } from './client'
import type { LeadsQuery } from './types'

const query: LeadsQuery = {
  search: 'acme',
  statusId: 'NEW',
  sourceId: '',
  unassigned: true,
  sortBy: 'createdAt',
  sortDir: 'desc',
  page: 1,
  pageSize: 25,
}

function jsonResponse(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

function fetchMock() {
  const mock = vi.fn()
  vi.stubGlobal('fetch', mock)
  return mock
}

describe('api client', () => {
  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it('builds the leads query string and sends credentials', async () => {
    const mock = fetchMock()
    mock.mockResolvedValue(
      jsonResponse({ items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 0 }),
    )

    await api.leads(query)

    expect(mock).toHaveBeenCalledOnce()
    const [url, init] = mock.mock.calls[0]
    const parsed = new URL(String(url), 'http://localhost')
    expect(parsed.pathname).toBe('/api/v1/leads')
    expect(parsed.searchParams.get('search')).toBe('acme')
    expect(parsed.searchParams.get('statusId')).toBe('NEW')
    expect(parsed.searchParams.get('unassigned')).toBe('true')
    expect(parsed.searchParams.has('sourceId')).toBe(false)
    expect(parsed.searchParams.get('page')).toBe('1')
    expect(init).toEqual(expect.objectContaining({ credentials: 'include' }))
  })

  it('treats a 401 from /auth/me as signed out without dispatching the global event', async () => {
    const mock = fetchMock()
    const listener = vi.fn()
    window.addEventListener('auth:unauthorized', listener)
    mock.mockResolvedValue(new Response(null, { status: 401 }))

    await expect(api.me()).resolves.toBeNull()
    expect(listener).not.toHaveBeenCalled()

    window.removeEventListener('auth:unauthorized', listener)
  })

  it('dispatches the unauthorized event for protected requests', async () => {
    const mock = fetchMock()
    const listener = vi.fn()
    window.addEventListener('auth:unauthorized', listener)
    mock.mockResolvedValue(
      jsonResponse({ title: 'Auth.Unauthorized', detail: 'Sign in required.' }, 401),
    )

    await expect(api.leads(query)).rejects.toBeInstanceOf(ApiError)
    expect(listener).toHaveBeenCalledOnce()

    window.removeEventListener('auth:unauthorized', listener)
  })

  it('returns undefined for 204 responses', async () => {
    const mock = fetchMock()
    mock.mockResolvedValue(new Response(null, { status: 204 }))

    await expect(api.logout()).resolves.toBeUndefined()
  })

  it('uses the problem detail for API errors', async () => {
    const mock = fetchMock()
    mock.mockResolvedValue(
      jsonResponse({ title: 'Leads.Invalid', detail: 'Bad page size.' }, 400),
    )

    await expect(api.leads(query)).rejects.toMatchObject({
      status: 400,
      message: 'Bad page size.',
    })
  })

  it('calls the remaining API endpoints', async () => {
    const mock = fetchMock()
    mock
      .mockResolvedValueOnce(jsonResponse({ id: 'lead-1' }))
      .mockResolvedValueOnce(jsonResponse({ statuses: [], sources: [], assignees: [] }))
      .mockResolvedValueOnce(jsonResponse({ totalLeads: 10 }))
      .mockResolvedValueOnce(jsonResponse({ fetched: 1, applied: 1 }))
      .mockResolvedValueOnce(jsonResponse({ username: 'admin' }))
      .mockResolvedValueOnce(jsonResponse({ username: 'admin' }))

    await api.lead('lead-1')
    await api.filterOptions()
    await api.syncStatus()
    await api.syncNow()
    await api.me()
    await api.login('admin', 'secret')

    const urls = mock.mock.calls.map(([url]) => String(url))
    expect(urls).toEqual([
      '/api/v1/leads/lead-1',
      '/api/v1/leads/filter-options',
      '/api/v1/integrations/bitrix24/status',
      '/api/v1/integrations/bitrix24/sync-now',
      '/api/v1/auth/me',
      '/api/v1/auth/login',
    ])

    const loginCall = mock.mock.calls[5]
    expect(loginCall[1]).toEqual(
      expect.objectContaining({
        method: 'POST',
        body: JSON.stringify({ username: 'admin', password: 'secret' }),
        credentials: 'include',
      }),
    )
  })

  it('sends the dashboard period and custom dates', async () => {
    const mock = fetchMock()
    mock.mockResolvedValue(
      jsonResponse({
        range: {
          from: '2026-11-01',
          to: '2026-11-30',
          period: 'Custom',
          timeZone: 'Africa/Cairo',
          granularity: 'Day',
        },
        totals: { totalLeads: 0, newLeads: 0, previousPeriodNewLeads: 0, changePercent: 0 },
        byStatus: [],
        bySource: [],
        byAssignee: [],
        trend: [],
        generatedAtUtc: '2026-11-30T12:00:00Z',
      }),
    )

    await api.dashboard('Custom', '2026-11-01', '2026-11-30')

    const [url] = mock.mock.calls[0]
    const parsed = new URL(String(url), 'http://localhost')
    expect(parsed.searchParams.get('period')).toBe('Custom')
    expect(parsed.searchParams.get('from')).toBe('2026-11-01')
    expect(parsed.searchParams.get('to')).toBe('2026-11-30')
  })
})
