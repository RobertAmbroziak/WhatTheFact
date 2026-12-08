import type { HubConnection } from '@microsoft/signalr'
import { useCallback, useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate, useParams } from 'react-router-dom'
import { Logo } from '../components/Neon'
import { StatusBar } from '../components/StatusBar'
import { getDeviceId } from '../game/device'
import { useGameConnection } from '../game/useGameConnection'
import { useRoomLanguage } from '../game/useRoomLanguage'
import { useUser } from '../game/UserContext'
import { normalizeCode } from '../game/utils'
import { PlayerGame } from './PlayerGame'

const JOINED_KEY = 'wtf:joined'

/** Phone entry point: /join/CODE (from the QR code). Asks for a name once, then plays. */
export function JoinPage() {
  const { t } = useTranslation()
  const params = useParams()
  const code = normalizeCode(params.code ?? '')
  const navigate = useNavigate()
  const { user, rename, forget } = useUser()
  const defaultName = user.isGuest && user.displayName === 'Gość' ? '' : user.displayName
  const [name, setName] = useState(defaultName)
  const [codeInput, setCodeInput] = useState(code)
  // Survive a reload of the phone browser: rejoin the same room automatically.
  const [joined, setJoined] = useState(() => sessionStorage.getItem(JOINED_KEY) === code && defaultName !== '')
  const [busy, setBusy] = useState(false)
  const [formError, setFormError] = useState<string | null>(null)

  const attach = useCallback(
    (connection: HubConnection) => connection.invoke('JoinRoom', code, user.displayName, getDeviceId()),
    [code, user.displayName],
  )
  const game = useGameConnection(joined && code ? attach : null)
  useRoomLanguage(game.snapshot?.settings.language)

  const leave = useCallback(async () => {
    await game.invoke('LeaveRoom')
    sessionStorage.removeItem(JOINED_KEY)
    navigate('/')
  }, [game, navigate])

  /** "Forget me": leave the room, drop the session cookie (a fresh guest replaces it), go home. */
  const forgetMe = useCallback(async () => {
    await game.invoke('LeaveRoom')
    sessionStorage.removeItem(JOINED_KEY)
    await forget()
    navigate('/')
  }, [game, forget, navigate])

  if (!code) {
    return (
      <main className="join">
        <Logo size="md" />
        <form
          className="card"
          onSubmit={(e) => {
            e.preventDefault()
            if (codeInput.length === 5) navigate(`/join/${codeInput}`)
          }}
        >
          <label className="field">
            <span>{t('home.codeLabel')}</span>
            <input
              className="code-field"
              value={codeInput}
              onChange={(e) => setCodeInput(normalizeCode(e.target.value))}
              autoCapitalize="characters"
              autoComplete="off"
              autoFocus
              placeholder="ABC12"
            />
          </label>
          <p className="join__hint">{t('join.scanHint')}</p>
          <button type="submit" className="btn btn--primary btn--big" disabled={codeInput.length !== 5}>
            {t('home.join')}
          </button>
        </form>
      </main>
    )
  }

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setBusy(true)
    setFormError(null)
    try {
      await rename(name)
      sessionStorage.setItem(JOINED_KEY, code)
      // Already connected after a refused join (e.g. unbanned since): just try again.
      if (joined) await game.reattach()
      else setJoined(true)
    } catch {
      setFormError('errors.invalidName')
    } finally {
      setBusy(false)
    }
  }

  if (game.kicked) {
    return (
      <main className="join">
        <div className="card">
          <p className="big">{t('game.banned')}</p>
          <button type="button" className="btn btn--primary" onClick={() => { sessionStorage.removeItem(JOINED_KEY); navigate('/') }}>
            OK
          </button>
        </div>
      </main>
    )
  }

  if (!joined || (!game.snapshot && game.error)) {
    return (
      <main className="join">
        <Logo size="md" />
        <form className="card" onSubmit={submit}>
          <h1 className="join__title">{t('join.title', { code })}</h1>
          <label className="field">
            <span>{t('join.nameLabel')}</span>
            <input value={name} onChange={(e) => setName(e.target.value)} maxLength={24} autoFocus autoComplete="nickname" />
          </label>
          {(formError || game.error) && <p className="error">{t(formError ?? game.error!)}</p>}
          <button type="submit" className="btn btn--primary btn--big" disabled={busy || name.trim() === ''}>
            {busy ? t('join.joining') : t('join.submit')}
          </button>
        </form>
      </main>
    )
  }

  return (
    <main className="player">
      <StatusBar status={game.status} error={game.error} onDismiss={() => game.setError(null)} />
      {game.snapshot ? (
        <PlayerGame snapshot={game.snapshot} game={game} onLeave={() => void leave()} onForget={forgetMe} />
      ) : (
        <div className="player__center muted">{t('join.joining')}</div>
      )}
    </main>
  )
}
