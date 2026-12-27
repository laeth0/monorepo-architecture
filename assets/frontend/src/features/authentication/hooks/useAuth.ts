import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect } from 'react'

import {
  restoreSession,
  sessionRevisionKey,
  signIn,
  signOut,
} from '../api/auth-session'
import type { LoginRequest } from '../schemas/login.schema'

export const sessionQueryKey = ['auth', 'current-user'] as const

export function useAuth() {
  const queryClient = useQueryClient()
  const session = useQuery({
    queryKey: sessionQueryKey,
    queryFn: restoreSession,
    retry: false,
    staleTime: 30_000,
    refetchOnMount: (query) => query.state.data != null,
    refetchOnWindowFocus: (query) => query.state.data != null,
    refetchOnReconnect: (query) => query.state.data != null,
    networkMode: 'always',
  })

  useEffect(() => {
    function handleSessionChange(event: StorageEvent) {
      if (event.key === sessionRevisionKey || event.key === null) {
        void queryClient.resetQueries({ queryKey: sessionQueryKey })
      }
    }

    window.addEventListener('storage', handleSessionChange)
    return () => window.removeEventListener('storage', handleSessionChange)
  }, [queryClient])

  async function refreshCurrentUser() {
    await queryClient.cancelQueries({ queryKey: sessionQueryKey })
    return session.refetch()
  }

  return {
    session,
    async signIn(request: LoginRequest) {
      // Keep the password out of the query and mutation caches.
      await signIn(request)
      await refreshCurrentUser()
    },
    async signOut() {
      await signOut()
      await refreshCurrentUser()
    },
  }
}
