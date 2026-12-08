import type { MouseEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'
import { Logo } from '../components/Neon'
import { PhoneIcon, TvIcon } from '../components/NeonIcons'

// Phones have a touch screen; TVs (remote) and computers don't.
const isTouch = typeof window !== 'undefined' && window.matchMedia('(pointer: coarse)').matches

/** First screen: nothing but the two roles. Language follows the device; the profile lives in the game. */
export function HomePage() {
  const { t } = useTranslation()
  const navigate = useNavigate()

  const host = (e: MouseEvent) => {
    // detail 0 = activated by a key (TV remote OK), not a mouse: go fullscreen as well.
    if (e.detail === 0) void document.documentElement.requestFullscreen?.().catch(() => {})
    navigate('/host')
  }

  return (
    <main className={`home ${isTouch ? 'home--touch' : 'home--tv'}`}>
      <Logo size="lg" />
      <div className="role-switch">
        {/* Focused on load, so on a TV one press of OK is enough. */}
        <button type="button" className="role-card role-card--host" autoFocus={!isTouch} onClick={host}>
          <span className="role-card__icon">
            <TvIcon />
          </span>
          <span className="role-card__title">{t('home.host')}</span>
          {!isTouch && (
            <span className="role-card__ok">
              <kbd>OK</kbd>
            </span>
          )}
        </button>
        <button type="button" className="role-card role-card--player" onClick={() => navigate('/join')}>
          <span className="role-card__icon">
            <PhoneIcon />
          </span>
          <span className="role-card__title">{t('home.player')}</span>
        </button>
      </div>
    </main>
  )
}
