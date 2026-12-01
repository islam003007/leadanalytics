import { cn } from '../../lib/cn'

const tones: Record<string, string> = {
  NEW: 'bg-sun-400/15 text-amber-700 ring-sun-400/30',
  IN_PROCESS: 'bg-sky-400/15 text-sky-700 ring-sky-400/30',
  PROCESSED: 'bg-brand-500/15 text-brand-700 ring-brand-500/30',
  CONVERTED: 'bg-mint-400/15 text-emerald-700 ring-mint-400/30',
  JUNK: 'bg-slate-100 text-slate-600 ring-slate-200',
}

export function StatusBadge({
  statusId,
  name,
  className,
}: {
  statusId: string | null
  name: string | null
  className?: string
}) {
  const tone = (statusId && tones[statusId]) || 'bg-slate-100 text-slate-600 ring-slate-200'

  return (
    <span
      className={cn(
        'inline-flex items-center gap-1.5 rounded-full px-2.5 py-1 text-xs font-semibold ring-1 ring-inset',
        tone,
        className,
      )}
    >
      <span className="size-1.5 rounded-full bg-current opacity-70" />
      {name ?? statusId ?? 'Unknown'}
    </span>
  )
}
