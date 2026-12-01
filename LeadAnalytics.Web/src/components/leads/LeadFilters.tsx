import { Search, SlidersHorizontal, X } from 'lucide-react'
import type { LeadFilterOptions } from '../../api/types'
import { cn } from '../../lib/cn'
import { Select } from '../ui/Select'

export function LeadFilters({
  search,
  statusId,
  sourceId,
  assignedToId,
  options,
  onSearch,
  onStatus,
  onSource,
  onAssignee,
  onClear,
}: {
  search: string
  statusId: string
  sourceId: string
  assignedToId: string
  options?: LeadFilterOptions
  onSearch: (value: string) => void
  onStatus: (value: string) => void
  onSource: (value: string) => void
  onAssignee: (value: string) => void
  onClear: () => void
}) {
  const hasFilters = Boolean(search || statusId || sourceId || assignedToId)
  const statuses = options?.statuses.filter((option) => option.id !== 'unknown') ?? []
  const sources = options?.sources.filter((option) => option.id !== 'unknown') ?? []
  const assignees = options?.assignees ?? []
  const unassignedCount = assignees.find((option) => option.id === 'unassigned')?.count

  return (
    <div className="flex flex-col gap-3 rounded-2xl border border-slate-200/80 bg-white p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)] lg:flex-row lg:items-center">
      <div className="relative min-w-0 flex-1">
        <Search className="pointer-events-none absolute left-3.5 top-1/2 size-4 -translate-y-1/2 text-slate-400" />
        <input
          value={search}
          onChange={(event) => onSearch(event.target.value)}
          placeholder="Search by name, phone, or email"
          className="h-10 w-full rounded-xl border border-slate-200 bg-slate-50/60 pl-10 pr-3.5 text-sm text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-brand-400 focus:bg-white focus:ring-4 focus:ring-brand-500/10"
          aria-label="Search leads"
        />
      </div>

      <div className="flex flex-wrap items-center gap-2">
        <div className="hidden items-center gap-1.5 text-xs font-semibold uppercase tracking-[0.12em] text-slate-400 xl:flex">
          <SlidersHorizontal className="size-3.5" />
          Filters
        </div>

        <Select value={statusId} onChange={(event) => onStatus(event.target.value)} aria-label="Filter by status">
          <option value="">All statuses</option>
          {statuses.map((option) => (
            <option key={option.id} value={option.id}>
              {option.name} ({option.count})
            </option>
          ))}
        </Select>

        <Select value={sourceId} onChange={(event) => onSource(event.target.value)} aria-label="Filter by source">
          <option value="">All sources</option>
          {sources.map((option) => (
            <option key={option.id} value={option.id}>
              {option.name} ({option.count})
            </option>
          ))}
        </Select>

        <Select
          value={assignedToId}
          onChange={(event) => onAssignee(event.target.value)}
          aria-label="Filter by sales representative"
        >
          <option value="">All representatives</option>
          <option value="unassigned">
            {unassignedCount ? `Unassigned (${unassignedCount})` : 'Unassigned'}
          </option>
          {assignees
            .filter((option) => option.id !== 'unassigned')
            .map((option) => (
              <option key={option.id} value={option.id}>
                {option.name} ({option.count})
              </option>
            ))}
        </Select>

        <button
          type="button"
          onClick={onClear}
          disabled={!hasFilters}
          className={cn(
            'inline-flex h-10 items-center gap-1.5 rounded-xl px-3 text-sm font-semibold transition',
            hasFilters
              ? 'text-slate-500 hover:bg-slate-100 hover:text-slate-900'
              : 'cursor-not-allowed text-slate-300',
          )}
        >
          <X className="size-3.5" />
          Clear
        </button>
      </div>
    </div>
  )
}
