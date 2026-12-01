export type DashboardPeriod =
  | 'Today'
  | 'Last7Days'
  | 'Last30Days'
  | 'ThisMonth'
  | 'LastMonth'
  | 'Custom'

export type TrendGranularity = 'Hour' | 'Day' | 'Week' | 'Month'

export interface AuthUser {
  username: string
}

export interface ProblemDetails {
  title?: string
  detail?: string
  status?: number
}

export interface BreakdownItem {
  id: string | null
  name: string
  count: number
}

export interface TrendPoint {
  bucketStartUtc: string
  label: string
  count: number
}

export interface DashboardResponse {
  range: {
    from: string
    to: string
    period: DashboardPeriod
    timeZone: string
    granularity: TrendGranularity
  }
  totals: {
    totalLeads: number
    newLeads: number
    previousPeriodNewLeads: number
    changePercent: number
  }
  byStatus: BreakdownItem[]
  bySource: BreakdownItem[]
  byAssignee: BreakdownItem[]
  trend: TrendPoint[]
  generatedAtUtc: string
}

export interface LeadListItem {
  id: string
  bitrixId: number
  name: string
  phone: string | null
  email: string | null
  sourceId: string | null
  sourceName: string | null
  statusId: string | null
  statusName: string | null
  assignedToId: number | null
  assignedToName: string | null
  createdAtUtc: string
}

export interface LeadsResponse {
  items: LeadListItem[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export interface LeadDetails extends LeadListItem {
  firstName: string | null
  lastName: string | null
  updatedAtUtc: string
  syncedAtUtc: string
  bitrixUrl: string | null
}

export interface LeadFilterOption {
  id: string
  name: string
  count: number
}

export interface LeadFilterOptions {
  statuses: LeadFilterOption[]
  sources: LeadFilterOption[]
  assignees: LeadFilterOption[]
}

export interface SyncLeadsResponse {
  fetched: number
  applied: number
  markedDeleted: number
  fullSync: boolean
  completedAtUtc: string
  watermarkUtc: string | null
}

export interface SyncStatus {
  enabled: boolean
  configured: boolean
  webhookConfigured: boolean
  lastSuccessfulSyncAtUtc: string | null
  lastFullSyncAtUtc: string | null
  lastAttemptAtUtc: string | null
  lastError: string | null
  lastFetchedCount: number
  totalLeads: number
  generatedAtUtc: string
}

export interface LeadsQuery {
  search?: string
  statusId?: string
  sourceId?: string
  assignedToId?: number
  unassigned?: boolean
  sortBy: string
  sortDir: 'asc' | 'desc'
  page: number
  pageSize: number
}
