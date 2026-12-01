import {
  Bar,
  BarChart,
  CartesianGrid,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts'
import type { BreakdownItem } from '../../api/types'

export function StatusBarChart({ data }: { data: BreakdownItem[] }) {
  const height = Math.max(220, data.length * 46)

  return (
    <div style={{ height }} className="w-full">
      <ResponsiveContainer width="100%" height="100%">
        <BarChart
          data={data}
          layout="vertical"
          margin={{ top: 4, right: 18, left: 4, bottom: 0 }}
          barCategoryGap={14}
        >
          <CartesianGrid horizontal={false} stroke="#eef2f7" strokeDasharray="4 4" />
          <XAxis
            type="number"
            tickLine={false}
            axisLine={false}
            tick={{ fontSize: 11, fill: '#94a3b8' }}
            allowDecimals={false}
          />
          <YAxis
            type="category"
            dataKey="name"
            width={112}
            tickLine={false}
            axisLine={false}
            tick={{ fontSize: 11, fill: '#64748b' }}
          />
          <Tooltip
            contentStyle={{
              borderRadius: 12,
              border: '1px solid #e2e8f0',
              boxShadow: '0 8px 24px rgba(15, 23, 42, 0.08)',
              fontSize: 12,
            }}
            formatter={(value) => [`${value} leads`, 'Leads']}
            cursor={{ fill: '#f8fafc' }}
          />
          <Bar dataKey="count" isAnimationActive={false} fill="#6366f1" radius={[0, 8, 8, 0]} barSize={18} />
        </BarChart>
      </ResponsiveContainer>
    </div>
  )
}
