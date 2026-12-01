import { useQuery } from '@tanstack/react-query'
import { Clock3, Database, ExternalLink, Mail, Phone, Tag, UserRound, X } from 'lucide-react'
import { useEffect, useRef, type ReactNode } from 'react'
import { api } from '../../api/client'
import { formatDate } from '../../lib/format'
import { Button } from '../ui/Button'
import { ErrorState } from '../ui/ErrorState'
import { Skeleton } from '../ui/Skeleton'
import { StatusBadge } from '../ui/StatusBadge'

export function LeadDetailsDrawer({
  leadId,
  onClose,
}: {
  leadId: string | null
  onClose: () => void
}) {
  const panelRef = useRef<HTMLElement>(null)
  const closeButtonRef = useRef<HTMLButtonElement>(null)

  const { data, isLoading, isError, refetch } = useQuery({
    queryKey: ['lead', leadId],
    queryFn: () => api.lead(leadId!),
    enabled: leadId !== null,
    retry: false,
  })

  useEffect(() => {
    if (!leadId) return

    const previousOverflow = document.body.style.overflow
    const previousFocus = document.activeElement as HTMLElement | null

    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        onClose()
        return
      }

      if (event.key !== 'Tab' || !panelRef.current) return

      const focusable = panelRef.current.querySelectorAll<HTMLElement>(
        'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])',
      )

      if (focusable.length === 0) return

      const first = focusable[0]
      const last = focusable[focusable.length - 1]

      if (event.shiftKey && document.activeElement === first) {
        event.preventDefault()
        last.focus()
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault()
        first.focus()
      }
    }

    document.body.style.overflow = 'hidden'
    window.addEventListener('keydown', handleKeyDown)
    closeButtonRef.current?.focus()

    return () => {
      document.body.style.overflow = previousOverflow
      window.removeEventListener('keydown', handleKeyDown)
      previousFocus?.focus()
    }
  }, [leadId, onClose])

  if (!leadId) return null

  return (
    <div
      className="fixed inset-0 z-50 flex justify-end bg-ink-950/40 backdrop-blur-[2px]"
      onClick={onClose}
      role="presentation"
    >
      <aside
        ref={panelRef}
        role="dialog"
        aria-modal="true"
        aria-label="Lead details"
        className="flex h-full w-full max-w-[460px] flex-col border-l border-slate-200 bg-white shadow-2xl"
        onClick={(event) => event.stopPropagation()}
      >
        <div className="flex items-start justify-between border-b border-slate-100 px-6 py-5">
          <div>
            <p className="text-[10px] font-semibold uppercase tracking-[0.16em] text-slate-400">
              Lead details
            </p>
            <h2 className="mt-1 text-xl font-bold tracking-tight text-slate-900">
              {data?.name ?? 'Loading…'}
            </h2>
            {data ? (
              <p className="mt-1 text-xs text-slate-400">Bitrix #{data.bitrixId}</p>
            ) : null}
          </div>
          <button
            ref={closeButtonRef}
            type="button"
            onClick={onClose}
            className="grid size-9 place-items-center rounded-xl text-slate-400 transition hover:bg-slate-100 hover:text-slate-700"
            aria-label="Close lead details"
          >
            <X className="size-4" />
          </button>
        </div>

        <div className="flex-1 overflow-y-auto px-6 py-5">
          {isLoading ? <DetailsSkeleton /> : null}
          {isError ? (
            <ErrorState
              title="Could not load this lead"
              message="The lead may have been removed or the API is unavailable."
              onRetry={() => void refetch()}
            />
          ) : null}
          {data ? (
            <div className="space-y-6">
              <div className="flex flex-wrap items-center gap-2">
                <StatusBadge statusId={data.statusId} name={data.statusName} />
                <span className="rounded-full bg-slate-100 px-2.5 py-1 text-xs font-semibold text-slate-600">
                  {data.sourceName ?? data.sourceId ?? 'Unknown source'}
                </span>
              </div>

              <section>
                <SectionTitle icon={<UserRound className="size-4" />} title="Contact" />
                <div className="mt-3 space-y-2">
                  {data.phone ? (
                    <a
                      href={`tel:${data.phone}`}
                      className="flex items-center gap-2 rounded-xl border border-slate-100 bg-slate-50/60 px-3 py-2.5 text-sm text-slate-700 transition hover:border-brand-200 hover:text-brand-700"
                    >
                      <Phone className="size-4 text-slate-400" />
                      {data.phone}
                    </a>
                  ) : null}
                  {data.email ? (
                    <a
                      href={`mailto:${data.email}`}
                      className="flex items-center gap-2 rounded-xl border border-slate-100 bg-slate-50/60 px-3 py-2.5 text-sm text-slate-700 transition hover:border-brand-200 hover:text-brand-700"
                    >
                      <Mail className="size-4 text-slate-400" />
                      {data.email}
                    </a>
                  ) : null}
                  {!data.phone && !data.email ? (
                    <p className="text-sm text-slate-400">No contact details available.</p>
                  ) : null}
                </div>
              </section>

              <section>
                <SectionTitle icon={<Tag className="size-4" />} title="Pipeline" />
                <dl className="mt-3 divide-y divide-slate-100 rounded-xl border border-slate-100">
                  <DetailRow label="Status" value={data.statusName ?? data.statusId ?? 'Unknown'} />
                  <DetailRow label="Source" value={data.sourceName ?? data.sourceId ?? 'Unknown'} />
                  <DetailRow label="Assigned to" value={data.assignedToName ?? 'Unassigned'} />
                </dl>
              </section>

              <section>
                <SectionTitle icon={<Clock3 className="size-4" />} title="Timeline" />
                <dl className="mt-3 divide-y divide-slate-100 rounded-xl border border-slate-100">
                  <DetailRow label="Created" value={formatDate(data.createdAtUtc)} />
                  <DetailRow label="Updated" value={formatDate(data.updatedAtUtc)} />
                  <DetailRow label="Last synced" value={formatDate(data.syncedAtUtc)} />
                </dl>
              </section>

              <section>
                <SectionTitle icon={<Database className="size-4" />} title="Bitrix24" />
                <div className="mt-3 rounded-xl border border-slate-100 bg-slate-50/60 px-3 py-3">
                  <p className="text-xs text-slate-500">Bitrix lead ID</p>
                  <p className="mt-0.5 text-sm font-semibold text-slate-900">{data.bitrixId}</p>
                  {data.bitrixUrl ? (
                    <a
                      href={data.bitrixUrl}
                      target="_blank"
                      rel="noreferrer"
                      className="mt-3 inline-flex items-center gap-1.5 text-xs font-semibold text-brand-600 hover:text-brand-700"
                    >
                      Open in Bitrix24 <ExternalLink className="size-3.5" />
                    </a>
                  ) : null}
                </div>
              </section>
            </div>
          ) : null}
        </div>

        <div className="border-t border-slate-100 px-6 py-4">
          <Button variant="secondary" className="w-full" onClick={onClose}>
            Close
          </Button>
        </div>
      </aside>
    </div>
  )
}

function SectionTitle({ icon, title }: { icon: ReactNode; title: string }) {
  return (
    <div className="flex items-center gap-2 text-xs font-semibold uppercase tracking-[0.12em] text-slate-400">
      {icon}
      {title}
    </div>
  )
}

function DetailRow({ label, value }: { label: string; value: string }) {
  return (
    <div className="flex items-start justify-between gap-4 px-3 py-2.5">
      <dt className="text-xs text-slate-400">{label}</dt>
      <dd className="text-right text-sm font-medium text-slate-700">{value}</dd>
    </div>
  )
}

function DetailsSkeleton() {
  return (
    <div className="space-y-5">
      <Skeleton className="h-6 w-32" />
      <Skeleton className="h-10 w-full" />
      <Skeleton className="h-10 w-full" />
      <Skeleton className="h-24 w-full" />
      <Skeleton className="h-28 w-full" />
    </div>
  )
}
