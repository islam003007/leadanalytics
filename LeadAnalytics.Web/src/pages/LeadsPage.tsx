import { useQuery } from '@tanstack/react-query'
import { ChevronLeft, ChevronRight, RefreshCw } from 'lucide-react'
import { useCallback, useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { api } from '../api/client'
import type { LeadsQuery } from '../api/types'
import { LeadDetailsDrawer } from '../components/leads/LeadDetailsDrawer'
import { LeadFilters } from '../components/leads/LeadFilters'
import { LeadsTable } from '../components/leads/LeadsTable'
import { PageHeader } from '../components/PageHeader'
import { Button } from '../components/ui/Button'
import { Card } from '../components/ui/Card'
import { ErrorState } from '../components/ui/ErrorState'
import { Select } from '../components/ui/Select'
import { formatNumber } from '../lib/format'

const pageSizes = [10, 25, 50, 100]
const sortFields = ['createdAt', 'name', 'status', 'source', 'assignedTo'] as const

export function LeadsPage() {
  const [params, setParams] = useSearchParams()
  const [selectedLeadId, setSelectedLeadId] = useState<string | null>(null)

  const search = params.get('search') ?? ''
  const statusId = params.get('statusId') ?? ''
  const sourceId = params.get('sourceId') ?? ''
  const assignedToId = params.get('assignedToId') ?? ''
  const unassigned = params.get('unassigned') === 'true'
  const assignedToIdNumber =
    assignedToId && Number.isFinite(Number(assignedToId)) ? Number(assignedToId) : undefined
  const sortBy = sortFields.includes(params.get('sortBy') as (typeof sortFields)[number])
    ? params.get('sortBy')!
    : 'createdAt'
  const sortDir = params.get('sortDir') === 'asc' ? 'asc' : 'desc'
  const page = Math.max(1, Number(params.get('page') ?? 1) || 1)
  const pageSize = pageSizes.includes(Number(params.get('pageSize')))
    ? Number(params.get('pageSize'))
    : 25

  const [searchInput, setSearchInput] = useState(search)

  useEffect(() => {
    // Keep the controlled input aligned with browser back/forward URL changes.
    // oxlint-disable-next-line react/set-state-in-effect
    setSearchInput(search)
  }, [search])

  const update = useCallback(
    (patch: Record<string, string | number | boolean | null | undefined>) => {
      const next = new URLSearchParams(params)

      for (const [key, value] of Object.entries(patch)) {
        if (value === undefined || value === null || value === '') {
          next.delete(key)
        } else {
          next.set(key, String(value))
        }
      }

      setParams(next, { replace: true })
    },
    [params, setParams],
  )

  useEffect(() => {
    const trimmed = searchInput.trim()

    if (trimmed === search) return

    const timer = window.setTimeout(() => {
      update({ search: trimmed || null, page: 1 })
    }, 300)

    return () => window.clearTimeout(timer)
  }, [searchInput, search, update])

  const query: LeadsQuery = {
    search: search || undefined,
    statusId: statusId || undefined,
    sourceId: sourceId || undefined,
    assignedToId: unassigned ? undefined : assignedToIdNumber,
    unassigned: unassigned || undefined,
    sortBy,
    sortDir,
    page,
    pageSize,
  }

  const leadsQuery = useQuery({
    queryKey: ['leads', query],
    queryFn: () => api.leads(query),
    refetchInterval: 10_000,
  })

  const filtersQuery = useQuery({
    queryKey: ['lead-filter-options'],
    queryFn: api.filterOptions,
    retry: false,
    refetchInterval: 10_000,
  })

  const data = leadsQuery.data
  const totalCount = data?.totalCount ?? 0
  const totalPages = data?.totalPages ?? 0
  const start = totalCount === 0 ? 0 : (page - 1) * pageSize + 1
  const end = Math.min(page * pageSize, totalCount)

  function handleSort(field: (typeof sortFields)[number]) {
    update({
      sortBy: field,
      sortDir: sortBy === field && sortDir === 'asc' ? 'desc' : 'asc',
      page: 1,
    })
  }

  const closeDrawer = useCallback(() => setSelectedLeadId(null), [])

  function handleClear() {
    setSearchInput('')
    update({
      search: null,
      statusId: null,
      sourceId: null,
      assignedToId: null,
      unassigned: null,
      page: null,
    })
  }

  return (
    <div className="space-y-5">
      <PageHeader
        title="Leads"
        subtitle="Search and inspect every lead synced from Bitrix24."
        action={
          <div className="flex items-center gap-2">
            <span className="rounded-full border border-slate-200 bg-white px-3 py-1.5 text-xs font-semibold text-slate-500 shadow-sm">
              {formatNumber(totalCount)} {totalCount === 1 ? 'lead' : 'leads'}
            </span>
            <Button
              variant="secondary"
              size="sm"
              loading={leadsQuery.isFetching}
              icon={<RefreshCw className="size-4" />}
              onClick={() => {
                void Promise.all([leadsQuery.refetch(), filtersQuery.refetch()])
              }}
            >
              Refresh
            </Button>
          </div>
        }
      />

      <LeadFilters
        search={searchInput}
        statusId={statusId}
        sourceId={sourceId}
        assignedToId={unassigned ? 'unassigned' : assignedToId}
        options={filtersQuery.data}
        onSearch={setSearchInput}
        onStatus={(value) => update({ statusId: value, page: null })}
        onSource={(value) => update({ sourceId: value, page: null })}
        onAssignee={(value) => {
          if (value === 'unassigned') {
            update({ unassigned: true, assignedToId: null, page: null })
          } else {
            update({ unassigned: null, assignedToId: value || null, page: null })
          }
        }}
        onClear={handleClear}
      />

      {leadsQuery.isError ? (
        <Card>
          <ErrorState
            title="Could not load leads"
            message={leadsQuery.error instanceof Error ? leadsQuery.error.message : undefined}
            onRetry={() => void leadsQuery.refetch()}
          />
        </Card>
      ) : (
        <LeadsTable
          items={data?.items ?? []}
          isLoading={leadsQuery.isLoading}
          sortBy={sortBy}
          sortDir={sortDir}
          onSort={handleSort}
          onSelect={setSelectedLeadId}
        />
      )}

      {data && data.totalCount > 0 ? (
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <p className="text-xs text-slate-500">
            Showing {formatNumber(start)}–{formatNumber(end)} of {formatNumber(data.totalCount)}
          </p>

          <div className="flex flex-wrap items-center gap-2">
            <Select
              value={pageSize}
              onChange={(event) => update({ pageSize: Number(event.target.value), page: null })}
              aria-label="Rows per page"
              className="h-9 text-xs"
            >
              {pageSizes.map((size) => (
                <option key={size} value={size}>
                  {size} per page
                </option>
              ))}
            </Select>

            <Button
              variant="secondary"
              size="sm"
              icon={<ChevronLeft className="size-4" />}
              disabled={page <= 1}
              onClick={() => update({ page: page - 1 })}
            >
              Previous
            </Button>

            <span className="px-1 text-xs font-medium text-slate-500">
              Page {page} of {Math.max(1, totalPages)}
            </span>

            <Button
              variant="secondary"
              size="sm"
              disabled={page >= totalPages}
              onClick={() => update({ page: page + 1 })}
            >
              Next
              <ChevronRight className="size-4" />
            </Button>
          </div>
        </div>
      ) : null}

      <LeadDetailsDrawer leadId={selectedLeadId} onClose={closeDrawer} />
    </div>
  )
}
