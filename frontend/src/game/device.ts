const KEY = 'wtf:device'

/**
 * A random id this browser keeps in local storage. "Forget me" clears the session cookie but
 * not this, so a banned player cannot get back in just by forgetting the account.
 * Uses getRandomValues: crypto.randomUUID needs https, and phones on the LAN use plain http.
 */
export function getDeviceId() {
  try {
    let id = localStorage.getItem(KEY)
    if (!id) {
      const bytes = crypto.getRandomValues(new Uint8Array(16))
      id = Array.from(bytes, (b) => b.toString(16).padStart(2, '0')).join('')
      localStorage.setItem(KEY, id)
    }
    return id
  } catch {
    return null // storage blocked: bans then rely on the account only
  }
}
