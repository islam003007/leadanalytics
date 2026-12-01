import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  AlertTriangle,
  BarChart3,
  CheckCircle2,
  Clock3,
  LayoutDashboard,
  LogOut,
  RefreshCw,
  Users,
} from 'lucide-react'
import { NavLink } from 'react-router-dom'
import { api } from '../api/client'
import { useAuth } from '../auth/useAuth'
import { cn } from '../lib/cn'
import { timeAgo } from '../lib/format'

const navigation = [
  { to: '/', label: 'Dashboard', icon: LayoutDashboard, end: true },
  { to: '/leads', label: 'Leads', icon: Users, end: false },
]

export function Sidebar() {
  const { user, logout } = useAuth()

  return (
    <aside className="sticky top-0 hidden h-screen flex-col border-r border-white/5 bg-ink-950 px-4 py-5 text-slate-300 lg:flex">
      <div className="flex items-center gap-3 px-2">
        <div className="grid size-10 place-items-center rounded-xl bg-white/10 ring-1 ring-white/10">
          <BarChart3 className="size-5 text-brand-400" />
        </div>
        <div>
          <p className="text-sm font-bold tracking-tight text-white">Lead Analytics</p>
          <p className="text-[11px] font-medium uppercase tracking-[0.18em] text-slate-500">
            Keen · Bitrix24
          </p>
        </div>
      </div>

      <nav className="mt-8 flex flex-col gap-1">
        {navigation.map((item) => {
          const Icon = item.icon
          return (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.end}
              className={({ isActive }) =>
                cn(
                  'flex items-center gap-3 rounded-xl px-3 py-2.5 text-sm font-medium transition',
                  isActive
                    ? 'bg-white/10 text-white shadow-sm ring-1 ring-white/10'
                    : 'text-slate-400 hover:bg-white/5 hover:text-slate-100',
                )
              }
            >
              <Icon className="size-[18px]" />
              {item.label}
            </NavLink>
          )
        })}
      </nav>

      <div className="mt-auto flex flex-col gap-3">
        <SyncStatusCard />

        <div className="flex items-center justify-between rounded-xl border border-white/5 bg-white/[0.03] px-3 py-2.5">
          <div className="min-w-0">
            <p className="truncate text-xs font-semibold text-slate-200">{user?.username}</p>
            <p className="text-[10px] uppercase tracking-wider text-slate-500">Administrator</p>
          </div>
          <button
            type="button"
            onClick={() => void logout()}
            className="grid size-8 place-items-center rounded-lg text-slate-500 transition hover:bg-white/5 hover:text-white"
            title="Sign out"
          >
            <LogOut className="size-4" />
          </button>
        </div>
      </div>
    </aside>
  )
}

function SyncStatusCard() {
  const queryClient = useQueryClient()
  const { data, isLoading, isError } = useQuery({
    queryKey: ['sync-status'],
    queryFn: api.syncStatus,
    refetchInterval: 30_000,
    retry: false,
  })
  const syncMutation = useMutation({
    mutationFn: api.syncNow,
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['sync-status'] })
      void queryClient.invalidateQueries({ queryKey: ['dashboard'] })
      void queryClient.invalidateQueries({ queryKey: ['leads'] })
      void queryClient.invalidateQueries({ queryKey: ['lead-filter-options'] })
    },
  })

  const hasError = isError || Boolean(data?.lastError) || syncMutation.isError
  const lastSync = data?.lastSuccessfulSyncAtUtc
  const isSyncing = syncMutation.isPending

  return (
    <div className="rounded-xl border border-white/5 bg-white/[0.03] p-3">
      <div className="flex items-center justify-between">
        <p className="text-[10px] font-semibold uppercase tracking-[0.16em] text-slate-500">
          Bitrix24 sync
        </p>
        <button
          type="button"
          onClick={() => syncMutation.mutate()}
          disabled={isSyncing}
          className="text-slate-500 transition hover:text-white disabled:cursor-wait disabled:opacity-60"
          title={isSyncing ? 'Syncing…' : 'Sync now'}
        >
          <RefreshCw className={cn('size-3.5', isSyncing && 'animate-spin')} />
        </button>
      </div>

      {isLoading ? (
        <div className="mt-3 space-y-2">
          <div className="h-2 w-2/3 animate-pulse rounded bg-white/10" />
          <div className="h-2 w-1/2 animate-pulse rounded bg-white/10" />
        </div>
      ) : (
        <>
          <div className="mt-3 flex items-center gap-2">
            {hasError ? (
              <AlertTriangle className="size-4 text-sun-400" />
            ) : (
              <CheckCircle2 className="size-4 text-mint-400" />
            )}
            <p className={cn('text-xs font-semibold', hasError ? 'text-sun-400' : 'text-mint-400')}>
              {hasError ? 'Sync attention' : 'Synced'}
            </p>
          </div>
          <div className="mt-2 flex items-center gap-1.5 text-[11px] text-slate-500">
            <Clock3 className="size-3" />
            {lastSync ? timeAgo(lastSync) : 'Waiting for first sync'}
          </div>
          {data ? (
            <p className="mt-1 text-[11px] text-slate-500">
              {data.totalLeads} leads stored
            </p>
          ) : null}
          {data?.lastError ? (
            <p className="mt-2 line-clamp-2 text-[10px] leading-4 text-sun-400/80">
              {data.lastError}
            </p>
          ) : null}
          {syncMutation.isError ? (
            <p className="mt-2 line-clamp-2 text-[10px] leading-4 text-coral-400">
              {syncMutation.error instanceof Error
                ? syncMutation.error.message
                : 'Sync failed. Try again.'}
            </p>
          ) : null}
        </>
      )}
    </div>
  )
}
