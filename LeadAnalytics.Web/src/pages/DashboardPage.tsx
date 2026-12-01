import { useQuery } from '@tanstack/react-query'
import { BarChart3, Globe2, RefreshCw, Trophy, UserPlus, Users } from 'lucide-react'
import { useSearchParams } from 'react-router-dom'
import { api } from '../api/client'
import type { DashboardPeriod } from '../api/types'
import { LeadsTrendChart } from '../components/charts/LeadsTrendChart'
import { RepBarChart } from '../components/charts/RepBarChart'
import { SourceDonutChart } from '../components/charts/SourceDonutChart'
import { StatusBarChart } from '../components/charts/StatusBarChart'
import { DateRangeFilter } from '../components/dashboard/DateRangeFilter'
import { MetricCard } from '../components/dashboard/MetricCard'
import { PageHeader } from '../components/PageHeader'
import { Card, CardHeader } from '../components/ui/Card'
import { EmptyState } from '../components/ui/EmptyState'
import { ErrorState } from '../components/ui/ErrorState'
import { Skeleton } from '../components/ui/Skeleton'
import { formatNumber, formatShortDate } from '../lib/format'

const periods: DashboardPeriod[] = [
  'Today',
  'Last7Days',
  'Last30Days',
  'ThisMonth',
  'LastMonth',
  'Custom',
]

export function DashboardPage() {
  const [params, setParams] = useSearchParams()
  const periodParam = params.get('period') as DashboardPeriod | null
  const period = periodParam && periods.includes(periodParam) ? periodParam : 'Last30Days'
  const from = params.get('from') ?? undefined
  const to = params.get('to') ?? undefined
  const customInvalid = period === 'Custom' && (!from || !to)

  const query = useQuery({
    queryKey: ['dashboard', period, from, to],
    queryFn: () => api.dashboard(period, from, to),
    enabled: !customInvalid,
  })

  function updateRange(nextPeriod: DashboardPeriod, nextFrom?: string, nextTo?: string) {
    const next = new URLSearchParams(params)
    next.set('period', nextPeriod)

    if (nextPeriod === 'Custom' && nextFrom && nextTo) {
      next.set('from', nextFrom)
      next.set('to', nextTo)
    } else {
      next.delete('from')
      next.delete('to')
    }

    setParams(next, { replace: true })
  }

  const data = query.data
  const topSource = data?.bySource[0]
  const topRep = data?.byAssignee[0]
  const hasPeriodData = Boolean(data && data.totals.newLeads > 0)
  const rangeLabel = data
    ? `${formatNumber(data.totals.newLeads)} leads · ${formatShortDate(data.range.from)} → ${formatShortDate(data.range.to)}`
    : 'Loading period'

  return (
    <div className="space-y-6">
      <PageHeader
        title="Dashboard"
        subtitle="Lead volume, sources, statuses, and representative performance from Bitrix24."
        action={
          <DateRangeFilter
            key={`${period}-${from ?? ''}-${to ?? ''}`}
            period={period}
            from={from}
            to={to}
            onChange={updateRange}
          />
        }
      />

      {customInvalid ? (
        <Card>
          <ErrorState
            title="Choose a custom range"
            message="Select both a start and end date to load this period."
          />
        </Card>
      ) : query.isLoading ? (
        <DashboardSkeleton />
      ) : query.isError ? (
        <Card>
          <ErrorState
            title="Could not load the dashboard"
            message={query.error instanceof Error ? query.error.message : undefined}
            onRetry={() => void query.refetch()}
          />
        </Card>
      ) : data ? (
        <>
          <section className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
            <MetricCard
              label="Total leads"
              value={formatNumber(data.totals.totalLeads)}
              hint="All stored leads, all time"
              icon={<Users className="size-5" />}
              tone="brand"
            />
            <MetricCard
              label="New leads"
              value={formatNumber(data.totals.newLeads)}
              hint={
                data.totals.previousPeriodNewLeads > 0
                  ? `vs ${formatNumber(data.totals.previousPeriodNewLeads)} in the previous period`
                  : 'No prior period data'
              }
              icon={<UserPlus className="size-5" />}
              tone="mint"
              delta={data.totals.changePercent}
            />
            <MetricCard
              label="Top source"
              value={topSource?.name ?? '—'}
              hint={topSource ? `${formatNumber(topSource.count)} leads in this period` : 'No source data'}
              icon={<Globe2 className="size-5" />}
              tone="sun"
            />
            <MetricCard
              label="Top representative"
              value={topRep?.name ?? '—'}
              hint={topRep ? `${formatNumber(topRep.count)} leads in this period` : 'No assignee data'}
              icon={<Trophy className="size-5" />}
              tone="sky"
            />
          </section>

          <Card className="p-5 lg:p-6">
            <CardHeader
              title="Leads over time"
              subtitle={rangeLabel}
              action={
                <span className="rounded-full bg-slate-100 px-2.5 py-1 text-[10px] font-bold uppercase tracking-[0.12em] text-slate-500">
                  {data.range.granularity}
                </span>
              }
            />
            <div className="mt-5">
              {hasPeriodData ? (
                <LeadsTrendChart data={data.trend} />
              ) : (
                <EmptyState
                  icon={<BarChart3 className="size-6" />}
                  title="No leads in this period"
                  description="The trend will populate when leads are created inside the selected date range."
                />
              )}
            </div>
          </Card>

          <section className="grid gap-4 xl:grid-cols-2">
            <Card className="p-5 lg:p-6">
              <CardHeader
                title="Leads by source"
                subtitle="Where the funnel is coming from"
              />
              <div className="mt-5">
                {hasPeriodData ? (
                  <SourceDonutChart data={data.bySource} />
                ) : (
                  <EmptyState
                    icon={<Globe2 className="size-6" />}
                    title="No source data"
                    description="Source distribution will appear with leads in this period."
                  />
                )}
              </div>
            </Card>

            <Card className="p-5 lg:p-6">
              <CardHeader
                title="Leads by status"
                subtitle="Current pipeline distribution"
              />
              <div className="mt-5">
                {hasPeriodData ? (
                  <StatusBarChart data={data.byStatus} />
                ) : (
                  <EmptyState
                    icon={<BarChart3 className="size-6" />}
                    title="No status data"
                    description="Status distribution will appear with leads in this period."
                  />
                )}
              </div>
            </Card>
          </section>

          <Card className="p-5 lg:p-6">
            <CardHeader
              title="Performance by representative"
              subtitle="Leads assigned to each sales representative in this period"
              action={
                <button
                  type="button"
                  onClick={() => void query.refetch()}
                  className="inline-flex items-center gap-1.5 rounded-lg px-2.5 py-1.5 text-xs font-semibold text-slate-500 transition hover:bg-slate-100 hover:text-slate-900"
                >
                  <RefreshCw className={query.isFetching ? 'size-3.5 animate-spin' : 'size-3.5'} />
                  Refresh
                </button>
              }
            />
            <div className="mt-5">
              {hasPeriodData ? (
                <RepBarChart data={data.byAssignee} />
              ) : (
                <EmptyState
                  icon={<Trophy className="size-6" />}
                  title="No representative data"
                  description="Assigned leads will appear here for the selected period."
                />
              )}
            </div>
          </Card>

          <p className="text-center text-[11px] text-slate-400">
            Time zone: {data.range.timeZone} · Generated {new Date(data.generatedAtUtc).toLocaleTimeString()}
          </p>
        </>
      ) : null}
    </div>
  )
}

function DashboardSkeleton() {
  return (
    <div className="space-y-4">
      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        {Array.from({ length: 4 }).map((_, index) => (
          <Card key={index} className="p-5">
            <Skeleton className="h-3 w-24" />
            <Skeleton className="mt-3 h-8 w-20" />
            <Skeleton className="mt-4 h-3 w-32" />
          </Card>
        ))}
      </div>
      <Card className="p-5 lg:p-6">
        <Skeleton className="h-4 w-40" />
        <Skeleton className="mt-3 h-48 w-full" />
      </Card>
      <div className="grid gap-4 xl:grid-cols-2">
        <Card className="p-5 lg:p-6">
          <Skeleton className="h-4 w-36" />
          <Skeleton className="mt-4 h-48 w-full" />
        </Card>
        <Card className="p-5 lg:p-6">
          <Skeleton className="h-4 w-32" />
          <Skeleton className="mt-4 h-48 w-full" />
        </Card>
      </div>
    </div>
  )
}
