import type { CatalogCategory, CurrentUser, GameHistoryItem, PlayerStats } from './types'

/** Empty in local development (Vite proxies /api and /hubs), absolute in production. */
export const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/+$/, '')

export const apiUrl = (path: string) => `${API_BASE_URL}${path}`

async function request<T>(method: string, url: string, body?: unknown): Promise<T> {
  const response = await fetch(apiUrl(url), {
    method,
    credentials: 'include',
    headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
    body: body === undefined ? undefined : JSON.stringify(body),
  })
  if (!response.ok) throw new Error(`HTTP ${response.status}`)
  return response.status === 204 ? (undefined as T) : ((await response.json()) as T)
}

/** Returns the user remembered by this browser (httpOnly cookie), creating a guest on first visit. */
export const ensureGuest = () => request<CurrentUser>('POST', '/api/auth/guest', {})
export const renameMe = (displayName: string) => request<CurrentUser>('PUT', '/api/auth/me', { displayName })
export const forgetDevice = () => request<void>('POST', '/api/auth/logout')
export const getMyGames = (take = 20) => request<GameHistoryItem[]>('GET', `/api/me/games?take=${take}`)
/** Categories with tags and question counts per level. Category names come in `lang` (the room language), Polish when there is no translation. */
export const getCatalog = (lang?: string) =>
  request<CatalogCategory[]>('GET', `/api/catalog${lang ? `?lang=${encodeURIComponent(lang)}` : ''}`)
export const getMyStats = () => request<PlayerStats>('GET', '/api/me/stats')
