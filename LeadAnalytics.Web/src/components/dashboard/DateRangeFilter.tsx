import { CalendarDays } from 'lucide-react'
import { useState } from 'react'
import type { DashboardPeriod } from '../../api/types'
import { cn } from '../../lib/cn'

const presets: Array<{ value: DashboardPeriod; label: string }> = [
  { value: 'Today', label: 'Today' },
  { value: 'Last7Days', label: 'Last 7 days' },
  { value: 'Last30Days', label: 'Last 30 days' },
  { value: 'ThisMonth', label: 'This month' },
  { value: 'LastMonth', label: 'Last month' },
]

export function DateRangeFilter({
  period,
  from,
  to,
  onChange,
}: {
  period: DashboardPeriod
  from?: string
  to?: string
  onChange: (period: DashboardPeriod, from?: string, to?: string) => void
}) {
  const [showCustom, setShowCustom] = useState(period === 'Custom')
  const [customFrom, setCustomFrom] = useState(from ?? '')
  const [customTo, setCustomTo] = useState(to ?? '')

  const customInvalid =
    !customFrom || !customTo || customFrom > customTo

  return (
    <div className="flex flex-col items-stretch gap-2 sm:items-end">
      <div className="flex flex-wrap items-center gap-1.5 rounded-xl border border-slate-200/80 bg-white p-1.5 shadow-sm">
        {presets.map((preset) => (
          <button
            key={preset.value}
            type="button"
            onClick={() => {
              setShowCustom(false)
              onChange(preset.value)
            }}
            className={cn(
              'rounded-lg px-3 py-1.5 text-xs font-semibold transition',
              period === preset.value
                ? 'bg-ink-950 text-white shadow-sm'
                : 'text-slate-500 hover:bg-slate-100 hover:text-slate-900',
            )}
          >
            {preset.label}
          </button>
        ))}
        <button
          type="button"
          onClick={() => setShowCustom((value) => !value)}
          className={cn(
            'inline-flex items-center gap-1.5 rounded-lg px-3 py-1.5 text-xs font-semibold transition',
            period === 'Custom'
              ? 'bg-ink-950 text-white shadow-sm'
              : 'text-slate-500 hover:bg-slate-100 hover:text-slate-900',
          )}
        >
          <CalendarDays className="size-3.5" />
          Custom
        </button>
      </div>

      {showCustom ? (
        <div className="flex flex-wrap items-center gap-2 rounded-xl border border-slate-200/80 bg-white p-2.5 shadow-sm">
          <input
            type="date"
            value={customFrom}
            max={customTo || undefined}
            onChange={(event) => setCustomFrom(event.target.value)}
            className="h-8 rounded-lg border border-slate-200 px-2 text-xs text-slate-700 outline-none focus:border-brand-400"
            aria-label="Custom range start"
          />
          <span className="text-xs text-slate-400">to</span>
          <input
            type="date"
            value={customTo}
            min={customFrom || undefined}
            onChange={(event) => setCustomTo(event.target.value)}
            className="h-8 rounded-lg border border-slate-200 px-2 text-xs text-slate-700 outline-none focus:border-brand-400"
            aria-label="Custom range end"
          />
          <button
            type="button"
            disabled={customInvalid}
            onClick={() => onChange('Custom', customFrom, customTo)}
            className="h-8 rounded-lg bg-brand-600 px-3 text-xs font-semibold text-white transition hover:bg-brand-700 disabled:cursor-not-allowed disabled:opacity-40"
          >
            Apply
          </button>
        </div>
      ) : null}
    </div>
  )
}
