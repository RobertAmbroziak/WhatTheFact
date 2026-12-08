import { useEffect } from 'react'

type Direction = 'up' | 'down' | 'left' | 'right'

const KEYS: Record<string, Direction> = {
  ArrowUp: 'up',
  ArrowDown: 'down',
  ArrowLeft: 'left',
  ArrowRight: 'right',
}

const FOCUSABLE =
  'button:not([disabled]), a[href], input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])'

/**
 * TV remotes only have arrows and OK. This moves focus to the nearest focusable element
 * in the pressed direction, so nobody has to tab through the page. Inside an open dialog
 * focus stays in the dialog.
 */
export function useSpatialNavigation() {
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      const dir = KEYS[e.key]
      if (!dir || e.defaultPrevented || e.altKey || e.ctrlKey || e.metaKey || e.shiftKey) return

      const active = document.activeElement instanceof HTMLElement ? document.activeElement : null
      // Leave keys that the focused control needs for itself.
      if (active?.tagName === 'SELECT' || active?.tagName === 'TEXTAREA') return
      if (active instanceof HTMLInputElement) {
        if (active.type === 'number' || active.type === 'range') return
        if ((dir === 'left' || dir === 'right') && active.type !== 'checkbox') return
      }

      const scope = document.querySelector<HTMLElement>('[aria-modal="true"]') ?? document.body
      const candidates = [...scope.querySelectorAll<HTMLElement>(FOCUSABLE)].filter(isVisible)
      if (candidates.length === 0) return

      e.preventDefault()
      if (!active || active === document.body || !candidates.includes(active)) {
        candidates[0].focus()
        return
      }
      const next = nearest(active, candidates, dir)
      next?.focus()
      next?.scrollIntoView({ block: 'nearest', inline: 'nearest' })
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [])
}

function isVisible(el: HTMLElement) {
  const r = el.getBoundingClientRect()
  return r.width > 0 && r.height > 0 && getComputedStyle(el).visibility !== 'hidden'
}

function nearest(from: HTMLElement, candidates: HTMLElement[], dir: Direction) {
  const a = from.getBoundingClientRect()
  const ax = a.left + a.width / 2
  const ay = a.top + a.height / 2
  let best: HTMLElement | null = null
  let bestScore = Infinity
  for (const el of candidates) {
    if (el === from) continue
    const b = el.getBoundingClientRect()
    const bx = b.left + b.width / 2
    const by = b.top + b.height / 2
    const dx = bx - ax
    const dy = by - ay
    // Must lie in the pressed direction; edges allow side-by-side elements of different sizes.
    const ahead =
      dir === 'right' ? b.left >= a.right - 1 || dx > a.width / 2
      : dir === 'left' ? b.right <= a.left + 1 || -dx > a.width / 2
      : dir === 'down' ? b.top >= a.bottom - 1 || dy > a.height / 2
      : b.bottom <= a.top + 1 || -dy > a.height / 2
    if (!ahead) continue
    const main = dir === 'left' || dir === 'right' ? Math.abs(dx) : Math.abs(dy)
    const cross = dir === 'left' || dir === 'right' ? Math.abs(dy) : Math.abs(dx)
    const score = main + cross * 2
    if (score < bestScore) {
      bestScore = score
      best = el
    }
  }
  return best
}

/** Fullscreen helps a TV a lot, but the browser only allows it from a user gesture. */
export function toggleFullscreen() {
  if (document.fullscreenElement) void document.exitFullscreen()
  else void document.documentElement.requestFullscreen?.().catch(() => {})
}
