import { BarChart3, LayoutDashboard, LogOut, Users } from 'lucide-react'
import { NavLink } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { cn } from '../lib/cn'

const navigation = [
  { to: '/', label: 'Dashboard', icon: LayoutDashboard, end: true },
  { to: '/leads', label: 'Leads', icon: Users, end: false },
]

export function MobileHeader() {
  const { logout } = useAuth()

  return (
    <header className="sticky top-0 z-30 border-b border-slate-200/80 bg-white/90 backdrop-blur lg:hidden">
      <div className="flex h-14 items-center justify-between px-4">
        <div className="flex items-center gap-2">
          <div className="grid size-8 place-items-center rounded-lg bg-ink-950">
            <BarChart3 className="size-4 text-brand-400" />
          </div>
          <span className="text-sm font-bold tracking-tight text-ink-950">Lead Analytics</span>
        </div>

        <div className="flex items-center gap-1">
          {navigation.map((item) => {
            const Icon = item.icon
            return (
              <NavLink
                key={item.to}
                to={item.to}
                end={item.end}
                className={({ isActive }) =>
                  cn(
                    'grid size-9 place-items-center rounded-lg transition',
                    isActive
                      ? 'bg-brand-50 text-brand-600'
                      : 'text-slate-500 hover:bg-slate-100',
                  )
                }
                title={item.label}
              >
                <Icon className="size-[18px]" />
              </NavLink>
            )
          })}
          <button
            type="button"
            onClick={() => void logout()}
            className="grid size-9 place-items-center rounded-lg text-slate-500 transition hover:bg-slate-100"
            title="Sign out"
          >
            <LogOut className="size-[18px]" />
          </button>
        </div>
      </div>
    </header>
  )
}
