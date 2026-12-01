import { format, formatDistanceToNowStrict, parseISO } from 'date-fns'

export function formatDate(value: string | null | undefined) {
  if (!value) return '—'
  return format(parseISO(value), 'MMM d, yyyy · HH:mm')
}

export function formatShortDate(value: string | null | undefined) {
  if (!value) return '—'
  return format(parseISO(value), 'MMM d, yyyy')
}

export function timeAgo(value: string | null | undefined) {
  if (!value) return 'Never'
  return `${formatDistanceToNowStrict(parseISO(value))} ago`
}

export function formatNumber(value: number) {
  return new Intl.NumberFormat('en-US').format(value)
}
