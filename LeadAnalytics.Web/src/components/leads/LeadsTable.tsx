import { ArrowDown, ArrowUp, ArrowUpDown, Mail, Phone } from 'lucide-react'
import type { LeadListItem } from '../../api/types'
import { formatDate } from '../../lib/format'
import { cn } from '../../lib/cn'
import { Card } from '../ui/Card'
import { EmptyState } from '../ui/EmptyState'
import { Skeleton } from '../ui/Skeleton'
import { StatusBadge } from '../ui/StatusBadge'

type SortField = 'name' | 'status' | 'source' | 'assignedTo' | 'createdAt'

export function LeadsTable({
  items,
  isLoading,
  sortBy,
  sortDir,
  onSort,
  onSelect,
}: {
  items: LeadListItem[]
  isLoading: boolean
  sortBy: string
  sortDir: 'asc' | 'desc'
  onSort: (field: SortField) => void
  onSelect: (id: string) => void
}) {
  if (isLoading) return <LeadsTableSkeleton />

  if (items.length === 0) {
    return (
      <Card>
        <EmptyState
          title="No leads found"
          description="Try adjusting the search or filters. Leads will appear here as soon as they are synced from Bitrix24."
        />
      </Card>
    )
  }

  return (
    <>
      <Card className="hidden overflow-hidden md:block">
        <div className="overflow-x-auto">
          <table className="w-full min-w-[860px] border-collapse text-left">
            <thead>
              <tr className="border-b border-slate-200/80 bg-slate-50/70">
                <SortableHeader label="Lead" field="name" sortBy={sortBy} sortDir={sortDir} onSort={onSort} />
                <th className="px-4 py-3 text-xs font-semibold uppercase tracking-[0.1em] text-slate-400">
                  Contact
                </th>
                <SortableHeader label="Source" field="source" sortBy={sortBy} sortDir={sortDir} onSort={onSort} />
                <SortableHeader label="Status" field="status" sortBy={sortBy} sortDir={sortDir} onSort={onSort} />
                <SortableHeader
                  label="Assigned to"
                  field="assignedTo"
                  sortBy={sortBy}
                  sortDir={sortDir}
                  onSort={onSort}
                />
                <SortableHeader
                  label="Created"
                  field="createdAt"
                  sortBy={sortBy}
                  sortDir={sortDir}
                  onSort={onSort}
                />
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {items.map((lead) => (
                <tr
                  key={lead.id}
                  onClick={() => onSelect(lead.id)}
                  onKeyDown={(event) => {
                    if (event.key === 'Enter' || event.key === ' ') onSelect(lead.id)
                  }}
                  tabIndex={0}
                  className="cursor-pointer outline-none transition hover:bg-slate-50/80 focus:bg-brand-50/50"
                >
                  <td className="px-4 py-3.5">
                    <p className="text-sm font-semibold text-slate-900">{lead.name}</p>
                    <p className="mt-0.5 text-xs text-slate-400">Bitrix #{lead.bitrixId}</p>
                  </td>
                  <td className="px-4 py-3.5">
                    <div className="space-y-1 text-xs text-slate-500">
                      {lead.phone ? (
                        <a
                          href={`tel:${lead.phone}`}
                          onClick={(event) => event.stopPropagation()}
                          className="flex items-center gap-1.5 hover:text-brand-600"
                        >
                          <Phone className="size-3" /> {lead.phone}
                        </a>
                      ) : (
                        <span className="text-slate-300">No phone</span>
                      )}
                      {lead.email ? (
                        <a
                          href={`mailto:${lead.email}`}
                          onClick={(event) => event.stopPropagation()}
                          className="flex items-center gap-1.5 hover:text-brand-600"
                        >
                          <Mail className="size-3" /> {lead.email}
                        </a>
                      ) : null}
                    </div>
                  </td>
                  <td className="px-4 py-3.5 text-sm text-slate-600">
                    {lead.sourceName ?? lead.sourceId ?? '—'}
                  </td>
                  <td className="px-4 py-3.5">
                    <StatusBadge statusId={lead.statusId} name={lead.statusName} />
                  </td>
                  <td className="px-4 py-3.5">
                    <span className={cn('text-sm', lead.assignedToName ? 'text-slate-700' : 'text-slate-400')}>
                      {lead.assignedToName ?? 'Unassigned'}
                    </span>
                  </td>
                  <td className="px-4 py-3.5 text-sm text-slate-500">{formatDate(lead.createdAtUtc)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </Card>

      <div className="space-y-3 md:hidden">
        {items.map((lead) => (
          <button
            key={lead.id}
            type="button"
            onClick={() => onSelect(lead.id)}
            className="w-full rounded-2xl border border-slate-200/80 bg-white p-4 text-left shadow-sm transition hover:border-slate-300"
          >
            <div className="flex items-start justify-between gap-3">
              <div>
                <p className="text-sm font-semibold text-slate-900">{lead.name}</p>
                <p className="mt-0.5 text-xs text-slate-400">
                  {lead.phone ?? lead.email ?? `Bitrix #${lead.bitrixId}`}
                </p>
              </div>
              <StatusBadge statusId={lead.statusId} name={lead.statusName} />
            </div>
            <div className="mt-3 grid grid-cols-2 gap-2 text-xs text-slate-500">
              <span>Source: {lead.sourceName ?? lead.sourceId ?? '—'}</span>
              <span>Rep: {lead.assignedToName ?? 'Unassigned'}</span>
              <span className="col-span-2">Created: {formatDate(lead.createdAtUtc)}</span>
            </div>
          </button>
        ))}
      </div>
    </>
  )
}

function SortableHeader({
  label,
  field,
  sortBy,
  sortDir,
  onSort,
}: {
  label: string
  field: SortField
  sortBy: string
  sortDir: 'asc' | 'desc'
  onSort: (field: SortField) => void
}) {
  const active = sortBy === field
  const Icon = active ? (sortDir === 'asc' ? ArrowUp : ArrowDown) : ArrowUpDown

  return (
    <th className="px-4 py-3 text-left">
      <button
        type="button"
        onClick={() => onSort(field)}
        className={cn(
          'inline-flex items-center gap-1.5 text-xs font-semibold uppercase tracking-[0.1em] transition',
          active ? 'text-slate-700' : 'text-slate-400 hover:text-slate-700',
        )}
      >
        {label}
        <Icon className="size-3" />
      </button>
    </th>
  )
}

function LeadsTableSkeleton() {
  return (
    <Card className="overflow-hidden">
      <div className="space-y-3 p-4">
        {Array.from({ length: 6 }).map((_, index) => (
          <div key={index} className="grid grid-cols-6 gap-4">
            <Skeleton className="h-5" />
            <Skeleton className="h-5" />
            <Skeleton className="h-5" />
            <Skeleton className="h-5" />
            <Skeleton className="h-5" />
            <Skeleton className="h-5" />
          </div>
        ))}
      </div>
    </Card>
  )
}
