import type { ReactNode } from 'react'

/**
 * Neon-tube line icons: a coloured glowing stroke (the card's --c) with a thin white-hot core,
 * like a real neon sign. Pure SVG, so it stays sharp on a 4K TV.
 */
function NeonIcon({ children, className }: { children: ReactNode; className?: string }) {
  return (
    <svg className={`neon-icon ${className ?? ''}`} viewBox="0 0 64 64" fill="none" aria-hidden>
      <g className="neon-icon__glow">{children}</g>
      <g className="neon-icon__core">{children}</g>
    </svg>
  )
}

/** TV: wide screen on a small stand, a play sign on the screen. */
export function TvIcon() {
  return (
    <NeonIcon className="neon-icon--tv">
      <rect x="6" y="12" width="52" height="33" rx="5" />
      <path d="M27 22.5v12l10-6z" />
      <path d="M24 53h16M32 45v8" />
    </NeonIcon>
  )
}

/** Phone: tall rounded body, speaker slot and a tap dot. */
export function PhoneIcon() {
  return (
    <NeonIcon className="neon-icon--phone">
      <rect x="19" y="5" width="26" height="54" rx="6" />
      <path d="M28.5 11h7" />
      <circle cx="32" cy="51" r="2" />
    </NeonIcon>
  )
}
