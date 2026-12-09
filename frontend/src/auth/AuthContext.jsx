/* eslint-disable react/prop-types */
import { useCallback, useEffect, useRef, useState } from 'react'
import { authApi, clearSession, getSession, replaceSession } from '../services/api'
import { AuthContext } from './context'

export function AuthProvider({ children }) {
  const [session, setSession] = useState(null)
  const [isRestoring, setIsRestoring] = useState(true)
  const validationId = useRef(0)

  const refresh = useCallback(async () => {
    const requestId = ++validationId.current
    const candidate = getSession()
    if (!candidate) {
      setSession(null)
      setIsRestoring(false)
      return
    }

    setIsRestoring(true)
    try {
      const identity = await authApi.me()
      const latest = getSession()
      if (validationId.current !== requestId || latest?.accessToken !== candidate.accessToken) return
      if (identity.id?.toLowerCase() !== candidate.user?.id?.toLowerCase()) {
        clearSession()
        return
      }

      const reconciled = {
        ...candidate,
        user: { ...candidate.user, ...identity },
      }
      replaceSession(reconciled)
      setSession(reconciled)
    } catch {
      if (validationId.current === requestId) clearSession()
    } finally {
      if (validationId.current === requestId) setIsRestoring(false)
    }
  }, [])

  useEffect(() => {
    void refresh()
    const handleSession = () => { void refresh() }
    const handleStorage = () => { void refresh() }
    window.addEventListener('fnbook:session', handleSession)
    window.addEventListener('storage', handleStorage)
    return () => {
      window.removeEventListener('fnbook:session', handleSession)
      window.removeEventListener('storage', handleStorage)
    }
  }, [refresh])

  return <AuthContext.Provider value={{ session, user: session?.user ?? null, isRestoring, logout: clearSession }}>
    {children}
  </AuthContext.Provider>
}
