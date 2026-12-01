import { AlertTriangle, RotateCcw } from 'lucide-react'
import { Button } from './Button'

export function ErrorState({
  title = 'Could not load this data',
  message,
  onRetry,
}: {
  title?: string
  message?: string
  onRetry?: () => void
}) {
  return (
    <div className="flex flex-col items-center justify-center px-6 py-14 text-center">
      <div className="mb-4 grid size-12 place-items-center rounded-2xl bg-coral-500/10 text-coral-500">
        <AlertTriangle className="size-6" />
      </div>
      <h3 className="text-sm font-semibold text-slate-900">{title}</h3>
      <p className="mt-1 max-w-sm text-sm leading-6 text-slate-500">
        {message ?? 'Please try again in a moment.'}
      </p>
      {onRetry ? (
        <Button
          variant="secondary"
          size="sm"
          className="mt-5"
          icon={<RotateCcw className="size-4" />}
          onClick={onRetry}
        >
          Try again
        </Button>
      ) : null}
    </div>
  )
}
