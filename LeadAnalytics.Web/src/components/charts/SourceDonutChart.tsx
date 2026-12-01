import { Cell, Pie, PieChart, ResponsiveContainer, Tooltip } from 'recharts'
import type { BreakdownItem } from '../../api/types'
import { formatNumber } from '../../lib/format'

const colors = ['#6366f1', '#10b981', '#f59e0b', '#f43f5e', '#0ea5e9', '#8b5cf6', '#14b8a6', '#f97316']

export function SourceDonutChart({ data }: { data: BreakdownItem[] }) {
  const total = data.reduce((sum, item) => sum + item.count, 0)

  return (
    <div className="flex flex-col gap-5 sm:flex-row sm:items-center">
      <div className="relative mx-auto h-[210px] w-full max-w-[230px] shrink-0">
        <ResponsiveContainer width="100%" height="100%">
          <PieChart>
            <Pie
              isAnimationActive={false}
              data={data}
              dataKey="count"
              nameKey="name"
              innerRadius={62}
              outerRadius={88}
              paddingAngle={3}
              stroke="none"
            >
              {data.map((entry, index) => (
                <Cell key={entry.id ?? entry.name} fill={colors[index % colors.length]} />
              ))}
            </Pie>
            <Tooltip
              contentStyle={{
                borderRadius: 12,
                border: '1px solid #e2e8f0',
                boxShadow: '0 8px 24px rgba(15, 23, 42, 0.08)',
                fontSize: 12,
              }}
              formatter={(value) => [`${value} leads`, 'Leads']}
            />
          </PieChart>
        </ResponsiveContainer>
        <div className="pointer-events-none absolute inset-0 flex flex-col items-center justify-center">
          <span className="text-2xl font-bold tracking-tight text-slate-900">
            {formatNumber(total)}
          </span>
          <span className="text-[10px] font-semibold uppercase tracking-[0.14em] text-slate-400">
            Leads
          </span>
        </div>
      </div>

      <div className="min-w-0 flex-1 space-y-2.5">
        {data.map((item, index) => {
          const percent = total > 0 ? Math.round((item.count / total) * 100) : 0
          return (
            <div key={item.id ?? item.name} className="flex items-center gap-2.5">
              <span
                className="size-2.5 shrink-0 rounded-full"
                style={{ backgroundColor: colors[index % colors.length] }}
              />
              <span className="min-w-0 flex-1 truncate text-xs font-medium text-slate-600">
                {item.name}
              </span>
              <span className="text-xs font-semibold text-slate-900">{item.count}</span>
              <span className="w-8 text-right text-[11px] text-slate-400">{percent}%</span>
            </div>
          )
        })}
      </div>
    </div>
  )
}
