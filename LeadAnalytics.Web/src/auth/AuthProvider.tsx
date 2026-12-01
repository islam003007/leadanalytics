import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useMemo, type ReactNode } from 'react'
import { api } from '../api/client'
import { AuthContext } from './auth-context'

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()

  const { data, isLoading } = useQuery({
    queryKey: ['auth', 'me'],
    queryFn: api.me,
    retry: false,
    staleTime: 5 * 60 * 1000,
  })

  const clearSession = useCallback(() => {
    // Keep the auth query in a resolved signed-out state; removing it entirely
    // leaves the route guard pending and can stall the logout redirect.
    queryClient.setQueryData(['auth', 'me'], null)
    queryClient.removeQueries({
      predicate: (query) => query.queryKey[0] !== 'auth',
    })
  }, [queryClient])

  useEffect(() => {
    const handleUnauthorized = () => {
      clearSession()
    }

    window.addEventListener('auth:unauthorized', handleUnauthorized)
    return () => window.removeEventListener('auth:unauthorized', handleUnauthorized)
  }, [clearSession])

  const login = useCallback(
    async (username: string, password: string) => {
      const authenticated = await api.login(username, password)
      queryClient.setQueryData(['auth', 'me'], authenticated)
      // Page queries mount after navigation and fetch on their own. Refetching
      // `me` here would race the login cookie and can leave the guard loading.
    },
    [queryClient],
  )

  const logout = useCallback(async () => {
    try {
      await api.logout()
    } finally {
      clearSession()
    }
  }, [clearSession])

  const user = data ?? null

  const value = useMemo(
    () => ({ user, isLoading, login, logout }),
    [user, isLoading, login, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
