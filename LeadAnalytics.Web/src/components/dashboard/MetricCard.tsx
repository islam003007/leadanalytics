import { ArrowDownRight, ArrowUpRight, Minus } from 'lucide-react'
import type { ReactNode } from 'react'
import { cn } from '../../lib/cn'
import { Card } from '../ui/Card'

const tones = {
  brand: 'bg-brand-50 text-brand-600',
  mint: 'bg-mint-500/10 text-mint-600',
  sun: 'bg-sun-400/15 text-amber-600',
  coral: 'bg-coral-500/10 text-coral-500',
  sky: 'bg-sky-400/10 text-sky-600',
}

export function MetricCard({
  label,
  value,
  hint,
  icon,
  tone = 'brand',
  delta,
}: {
  label: string
  value: string
  hint: string
  icon: ReactNode
  tone?: keyof typeof tones
  delta?: number
}) {
  return (
    <Card className="p-5">
      <div className="flex items-start justify-between gap-3">
        <div>
          <p className="text-xs font-semibold uppercase tracking-[0.12em] text-slate-400">
            {label}
          </p>
          <p className="mt-2 text-[28px] font-bold leading-none tracking-tight text-slate-900">
            {value}
          </p>
        </div>
        <div className={cn('grid size-10 place-items-center rounded-xl', tones[tone])}>
          {icon}
        </div>
      </div>

      <div className="mt-4 flex items-center gap-2">
        {delta !== undefined ? <Delta value={delta} /> : null}
        <p className="truncate text-xs text-slate-500">{hint}</p>
      </div>
    </Card>
  )
}

function Delta({ value }: { value: number }) {
  const positive = value > 0
  const negative = value < 0
  const Icon = positive ? ArrowUpRight : negative ? ArrowDownRight : Minus

  return (
    <span
      className={cn(
        'inline-flex shrink-0 items-center gap-0.5 rounded-md px-1.5 py-0.5 text-[11px] font-bold',
        positive && 'bg-mint-500/10 text-emerald-700',
        negative && 'bg-coral-500/10 text-coral-500',
        !positive && !negative && 'bg-slate-100 text-slate-500',
      )}
    >
      <Icon className="size-3" />
      {value > 0 ? '+' : ''}
      {value.toFixed(1)}%
    </span>
  )
}
