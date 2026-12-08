import type { HubConnection } from '@microsoft/signalr'
import { QRCodeSVG } from 'qrcode.react'
import { useCallback, useEffect, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate, useParams } from 'react-router-dom'
import type { RoomSnapshot } from '../api/types'
import { MediaFrame } from '../components/MediaFrame'
import { AnswerGrid } from '../components/AnswerGrid'
import { Avatar, Logo } from '../components/Neon'
import { Podium } from '../components/Podium'
import { Scoreboard } from '../components/Scoreboard'
import { StatusBar } from '../components/StatusBar'
import { TimerRing } from '../components/TimerBar'
import { useCountdown } from '../game/useCountdown'
import { useGameConnection } from '../game/useGameConnection'
import { useRoomLanguage } from '../game/useRoomLanguage'
import { toggleFullscreen } from '../game/useSpatialNavigation'

/** The shared game screen (TV, laptop, tablet). Shows the QR code, questions and results; never answers. */
export function HostPage() {
  const { t, i18n } = useTranslation()
  const { code } = useParams()
  const navigate = useNavigate()

  const attach = useCallback(
    async (connection: HubConnection) => {
      if (code) {
        await connection.invoke('WatchRoom', code)
      } else {
        // The room starts in the TV's language; the admin can switch it.
        const created = await connection.invoke<string>('CreateRoom', i18n.resolvedLanguage ?? 'pl')
        navigate(`/host/${created}`, { replace: true })
      }
    },
    [code, navigate, i18n],
  )
  const game = useGameConnection(attach)
  const { snapshot } = game
  useRoomLanguage(snapshot?.settings.language)

  // The game is driven from the admin's phone, so on the TV the remote's OK only toggles
  // fullscreen (unless a button such as "New room" has the focus).
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      const onButton = document.activeElement instanceof HTMLButtonElement
      if ((e.key === 'Enter' && !onButton) || e.key === 'f' || e.key === 'F') toggleFullscreen()
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [])

  const newRoom = async () => {
    const created = await game.invoke<string>('CreateRoom', i18n.resolvedLanguage ?? 'pl')
    if (created) navigate(`/host/${created}`, { replace: true })
  }

  return (
    <main className={`host host--${snapshot?.phase.toLowerCase() ?? 'loading'}`}>
      <StatusBar status={game.status} error={game.error} onDismiss={() => game.setError(null)} />
      <button type="button" className="fullscreen-btn" title={t('host.fullscreen')} onClick={toggleFullscreen}>
        ⛶
      </button>
      {!snapshot || (code && snapshot.code !== code) ? (
        <div className="host__center">
          <Logo size="lg" />
          <p className="host__status">{game.error ? t(game.error) : t('host.creating')}</p>
          {game.error === 'errors.roomNotFound' && (
            <button type="button" className="btn btn--primary btn--big btn--tv" autoFocus onClick={() => void newRoom()}>
              {t('host.newRoom')}
            </button>
          )}
        </div>
      ) : (
        <HostScreen snapshot={snapshot} clockOffset={game.clockOffset} />
      )}
    </main>
  )
}

function HostScreen({ snapshot, clockOffset }: { snapshot: RoomSnapshot; clockOffset: number }) {
  return (
    <>
      {snapshot.phase === 'Lobby' && <HostLobby snapshot={snapshot} />}
      {(snapshot.phase === 'Question' || snapshot.phase === 'Reveal') && (
        <HostQuestion snapshot={snapshot} clockOffset={clockOffset} />
      )}
      {snapshot.phase === 'Finished' && <HostFinished snapshot={snapshot} />}
    </>
  )
}

function HostTopBar({ snapshot, children }: { snapshot: RoomSnapshot; children?: ReactNode }) {
  return (
    <header className="host-top">
      <Logo size="sm" />
      <span className="neon-pill neon-pill--cyan">{snapshot.code}</span>
      {children}
    </header>
  )
}

function HostLobby({ snapshot }: { snapshot: RoomSnapshot }) {
  const { t } = useTranslation()
  const origin = window.location.origin
  const joinUrl = `${origin}/join/${snapshot.code}`
  const isLocalhost = ['localhost', '127.0.0.1', '[::1]'].includes(window.location.hostname)
  const players = snapshot.players
  const hasAdmin = players.some((p) => p.isAdmin)

  return (
    <div className="host-lobby">
      <section className="host-lobby__join">
        <Logo size="md" />
        <div className="qr">
          <QRCodeSVG value={joinUrl} size={320} marginSize={2} />
        </div>
        <p className="host-lobby__scan">{t('host.scanToJoin')}</p>
        <p className="host-lobby__url">
          {t('host.orOpen')} <strong>{origin.replace(/^https?:\/\//, '')}</strong> {t('host.andEnter')}
        </p>
        <div className="room-code">{snapshot.code}</div>
        {isLocalhost && <p className="warning">{t('host.localhostWarning', { host: window.location.host })}</p>}
      </section>
      <section className="host-lobby__players">
        <h2 className="neon-label">{t('host.players', { count: players.length })}</h2>
        {players.length === 0 ? (
          <p className="host-lobby__empty">{t('host.noPlayers')}</p>
        ) : (
          <ul className="player-chips">
            {players.map((p) => (
              <li key={p.id} className={`player-chip ${p.isConnected ? '' : 'player-chip--offline'}`}>
                <Avatar player={p} players={players} />
                <span>
                  {p.isAdmin && <span className="crown">♛ </span>}
                  {p.name}
                </span>
              </li>
            ))}
          </ul>
        )}
        <div className="host-lobby__info">
          {snapshot.selectionTitle && <p className="selection">{t('host.selection', { title: snapshot.selectionTitle })}</p>}
          <p>{hasAdmin ? t('host.waitingForAdmin') : t('host.firstIsAdmin')}</p>
        </div>
      </section>
    </div>
  )
}

function HostQuestion({ snapshot, clockOffset }: { snapshot: RoomSnapshot; clockOffset: number }) {
  const { t } = useTranslation()
  const question = snapshot.question!
  const remaining = useCountdown(question, clockOffset)
  const reveal = snapshot.phase === 'Reveal'
  const active = snapshot.players.filter((p) => !p.isSpectator)
  const missing = active.filter((p) => !p.hasAnswered).length

  return (
    <div className={`host-question host-question--${question.type} ${reveal ? 'host-question--reveal' : ''}`}>
      <HostTopBar snapshot={snapshot}>
        {!reveal && (
          <span className="neon-pill neon-pill--pink">
            {t('host.answeredShort', {
              answered: snapshot.answeredCount,
              total: snapshot.activePlayerCount,
            })}
          </span>
        )}
      </HostTopBar>

      <div className="host-question__main">
        <div className="host-question__content">
          <div className="host-question__label">
            {t('game.question', {
              index: question.index + 1,
              total: question.total,
            })}
            {' · '}
            {t('host.level', { level: question.level })}
          </div>
          <div className="host-question__body">
            <h1 className={`question-text ${textLengthClass(question.text)}`}>{question.text}</h1>
            {question.imageUrl && <MediaFrame src={question.imageUrl} credit={question.imageCredit} className="media-frame--tv" />}
          </div>
          {/* Kept (invisible) during the reveal so nothing above the answers moves. */}
          <div className="host-question__avatars" style={reveal ? { visibility: 'hidden' } : undefined}>
            {active.map((p) => (
              <Avatar key={p.id} player={p} players={snapshot.players} dim={!p.hasAnswered} />
            ))}
            <span>{missing > 0 ? t('host.waitingFor', { count: missing }) : t('host.allAnswered')}</span>
          </div>
        </div>
        {/* Fixed-width column: the timer, then the ranking — the question area never changes width. */}
        <aside className="host-question__side">
          {reveal && !snapshot.settings.showRanking ? (
            <div className="ranking-hidden">
              <span aria-hidden>🤫</span>
              {t('host.rankingHidden')}
            </div>
          ) : reveal ? (
            <>
              <h2 className="neon-label">{t('host.scores')}</h2>
              <Scoreboard players={snapshot.players} limit={question.type === 'ImageAnswers' ? 3 : 6} showLastAnswer avatars />
            </>
          ) : (
            <TimerRing remainingMs={remaining} totalSeconds={question.timeLimitSeconds} />
          )}
        </aside>
      </div>

      <AnswerGrid answers={question.answers} size="tv" correctId={question.correctAnswerId} counts={question.answerCounts} />
    </div>
  )
}

function HostFinished({ snapshot }: { snapshot: RoomSnapshot }) {
  const { t } = useTranslation()
  return (
    <div className="host-finished">
      <HostTopBar snapshot={snapshot} />
      <h1 className="host-finished__title">{t('game.finished')}</h1>
      <Podium players={snapshot.players} />
      <div className="host-finished__ranking">
        <Scoreboard players={snapshot.players.length > 3 ? snapshot.players : []} avatars />
      </div>
    </div>
  )
}

/** Long questions (most of the pool is 60–170 characters) get a smaller font so they fit the TV screen. */
function textLengthClass(text: string | null) {
  const length = text?.length ?? 0
  return length > 100 ? 'question-text--xlong' : length > 55 ? 'question-text--long' : ''
}
