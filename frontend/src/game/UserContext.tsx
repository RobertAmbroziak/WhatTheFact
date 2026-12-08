import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react'
import { ensureGuest, forgetDevice, renameMe } from '../api/http'
import type { CurrentUser } from '../api/types'

interface UserContextValue {
  user: CurrentUser
  rename: (name: string) => Promise<CurrentUser>
  forget: () => Promise<void>
}

const UserContext = createContext<UserContextValue | null>(null)

/** Makes sure this browser has a (guest) account before anything talks to the hub. */
export function UserProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<CurrentUser | null>(null)
  const [failed, setFailed] = useState(false)

  useEffect(() => {
    let cancelled = false
    const load = async () => {
      for (let attempt = 0; !cancelled; attempt++) {
        try {
          const me = await ensureGuest()
          if (!cancelled) setUser(me)
          return
        } catch {
          if (attempt >= 2) setFailed(true)
          await new Promise((r) => setTimeout(r, 2000))
        }
      }
    }
    void load()
    return () => {
      cancelled = true
    }
  }, [])

  const rename = useCallback(async (name: string) => {
    const updated = await renameMe(name)
    setUser(updated)
    return updated
  }, [])

  const forget = useCallback(async () => {
    await forgetDevice()
    setUser(await ensureGuest())
  }, [])

  if (!user) return <div className="splash">{failed ? '⚠️ API offline…' : 'WhatTheFact'}</div>
  return <UserContext.Provider value={{ user, rename, forget }}>{children}</UserContext.Provider>
}

export function useUser() {
  const value = useContext(UserContext)
  if (!value) throw new Error('useUser outside UserProvider')
  return value
}
