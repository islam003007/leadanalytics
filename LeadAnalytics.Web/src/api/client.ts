import type {
  AuthUser,
  DashboardPeriod,
  DashboardResponse,
  LeadDetails,
  LeadFilterOptions,
  LeadsQuery,
  LeadsResponse,
  ProblemDetails,
  SyncLeadsResponse,
  SyncStatus,
} from './types'

const API_BASE = import.meta.env.VITE_API_BASE_URL ?? '/api/v1'

export class ApiError extends Error {
  status: number
  problem: ProblemDetails | null

  constructor(status: number, problem: ProblemDetails | null) {
    super(problem?.detail ?? problem?.title ?? `Request failed with status ${status}`)
    this.name = 'ApiError'
    this.status = status
    this.problem = problem
  }
}

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  const response = await fetch(`${API_BASE}${path}`, {
    credentials: 'include',
    ...init,
    headers: {
      ...(init.body ? { 'Content-Type': 'application/json' } : {}),
      ...init.headers,
    },
  })

  // `me` is the session probe: a 401 there simply means "not signed in".
  // Dispatching the global unauthorized event would clear the auth query
  // while the login page is still resolving the session.
  if (response.status === 401 && path !== '/auth/me') {
    window.dispatchEvent(new Event('auth:unauthorized'))
  }

  if (!response.ok) {
    const problem = (await response.json().catch(() => null)) as ProblemDetails | null
    throw new ApiError(response.status, problem)
  }

  if (response.status === 204) return undefined as T
  return (await response.json()) as T
}

function queryString(params: object) {
  const search = new URLSearchParams()

  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== '') {
      search.set(key, String(value))
    }
  }

  const value = search.toString()
  return value ? `?${value}` : ''
}

export const api = {
  async me(): Promise<AuthUser | null> {
    try {
      return await request<AuthUser>('/auth/me')
    } catch (error) {
      if (error instanceof ApiError && error.status === 401) return null
      throw error
    }
  },

  login(username: string, password: string) {
    return request<AuthUser>('/auth/login', {
      method: 'POST',
      body: JSON.stringify({ username, password }),
    })
  },

  logout() {
    return request<void>('/auth/logout', { method: 'POST' })
  },

  dashboard(period: DashboardPeriod, from?: string, to?: string) {
    return request<DashboardResponse>(
      `/dashboard${queryString({ period, from, to })}`,
    )
  },

  leads(query: LeadsQuery) {
    return request<LeadsResponse>(`/leads${queryString(query)}`)
  },

  lead(id: string) {
    return request<LeadDetails>(`/leads/${id}`)
  },

  filterOptions() {
    return request<LeadFilterOptions>('/leads/filter-options')
  },

  syncStatus() {
    return request<SyncStatus>('/integrations/bitrix24/status')
  },

  syncNow() {
    return request<SyncLeadsResponse>('/integrations/bitrix24/sync-now', {
      method: 'POST',
    })
  },
}
