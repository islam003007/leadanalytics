import { Loader2 } from 'lucide-react'
import { Suspense } from 'react'
import { Outlet } from 'react-router-dom'
import { MobileHeader } from './MobileHeader'
import { Sidebar } from './Sidebar'

export function Layout() {
  return (
    <div className="min-h-screen bg-slate-50 lg:grid lg:grid-cols-[264px_1fr]">
      <Sidebar />
      <div className="flex min-h-screen flex-col">
        <MobileHeader />
        <main className="flex-1 px-4 py-6 sm:px-6 lg:px-8 lg:py-8">
          <div className="mx-auto w-full max-w-[1500px]">
            <Suspense
              fallback={
                <div className="flex min-h-[50vh] items-center justify-center">
                  <Loader2 className="size-6 animate-spin text-brand-500" />
                </div>
              }
            >
              <Outlet />
            </Suspense>
          </div>
        </main>
      </div>
    </div>
  )
}
