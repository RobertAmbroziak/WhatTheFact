import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { RoomSnapshot } from '../api/types'
import { MediaFrame } from '../components/MediaFrame'
import { AnswerGrid } from '../components/AnswerGrid'
import { Scoreboard } from '../components/Scoreboard'
import { rankPlayers } from '../game/utils'
import { TimerBar } from '../components/TimerBar'
import { useCountdown } from '../game/useCountdown'
import type { GameConnection } from '../game/useGameConnection'
import { AdminControls, AdminLobby } from './Admin'
import { Avatar } from '../components/Neon'
import { PlayerStatsCard } from '../components/PlayerStatsCard'
import { ProfileSheet } from './Profile'

interface Props {
  snapshot: RoomSnapshot
  game: GameConnection
  onLeave: () => void
  onForget: () => Promise<void>
}

export function PlayerGame({ snapshot, game, onLeave, onForget }: Props) {
  const { t } = useTranslation()
  const me = snapshot.players.find((p) => p.id === snapshot.viewer.playerId)
  const isAdmin = snapshot.viewer.isAdmin
  const [profileOpen, setProfileOpen] = useState(false)

  return (
    <div className={`player-game player-game--${snapshot.phase.toLowerCase()}`}>
      <header className="player-game__header">
        {/* Tap the name circle: own profile (name, stats, history, forget me). */}
        <button type="button" className="profile-chip" onClick={() => setProfileOpen(true)} aria-label={t('profile.title')}>
          {me && <Avatar player={me} players={snapshot.players} />}
          <span className="player-game__name">
            {isAdmin && <span className="crown">♛ </span>}
            {me?.name}
            {isAdmin && <span className="player-game__role"> · {t('game.admin').toLowerCase()}</span>}
          </span>
        </button>
        <span className="neon-pill neon-pill--yellow neon-pill--small">{t('game.points', { count: me?.score ?? 0 })}</span>
      </header>

      {snapshot.phase === 'Lobby' && (
        <div className="player-lobby">
          <p className="big">{t('game.lobbyWelcome', { name: me?.name })}</p>
          {isAdmin ? <AdminLobby snapshot={snapshot} game={game} /> : <p className="muted">{t('game.waitingForStart')}</p>}
          <ul className="player-chips player-chips--small">
            {snapshot.players.map((p) => (
              <li key={p.id} className={`player-chip ${p.isConnected ? '' : 'player-chip--offline'}`}>
                <Avatar player={p} players={snapshot.players} />
                <span>
                  {p.isAdmin && <span className="crown">♛ </span>}
                  {p.name}
                </span>
              </li>
            ))}
          </ul>
          <button type="button" className="link" onClick={onLeave}>
            {t('game.leave')}
          </button>
        </div>
      )}

      {snapshot.phase === 'Question' && <PlayerQuestion key={snapshot.question?.index} snapshot={snapshot} game={game} />}
      {snapshot.phase === 'Reveal' && <PlayerReveal snapshot={snapshot} />}
      {snapshot.phase === 'Finished' && <PlayerFinished snapshot={snapshot} />}

      {isAdmin && snapshot.phase !== 'Lobby' && <AdminControls snapshot={snapshot} game={game} />}
      {profileOpen && <ProfileSheet game={game} onClose={() => setProfileOpen(false)} onForget={onForget} />}
    </div>
  )
}

function PlayerQuestion({ snapshot, game }: { snapshot: RoomSnapshot; game: GameConnection }) {
  const { t } = useTranslation()
  const question = snapshot.question!
  const remaining = useCountdown(question, game.clockOffset)
  // Optimistic selection so the tap feels instant; the server snapshot confirms it.
  // The component is keyed by question index, so this resets for every question.
  const [pending, setPending] = useState<string | null>(null)
  const selected = snapshot.viewer.answerId ?? pending

  if (snapshot.viewer.isSpectator) {
    return (
      <div className="player__center">
        <TimerBar remainingMs={remaining} totalSeconds={question.timeLimitSeconds} />
        <p className="big">{t('game.spectator')}</p>
      </div>
    )
  }

  const choose = async (answerId: string) => {
    if (selected) return
    setPending(answerId)
    if (!(await game.tryInvoke('SubmitAnswer', question.index, answerId))) setPending(null)
  }

  return (
    <div className="player-question">
      <TimerBar remainingMs={remaining} totalSeconds={question.timeLimitSeconds} />
      <p className="player-question__label">
        {t('game.question', {
          index: question.index + 1,
          total: question.total,
        })}
      </p>
      {question.text ? (
        <h2 className="player-question__text">{question.text}</h2>
      ) : (
        <p className="player-question__hint">{t('game.lookAtScreen')}</p>
      )}
      {question.imageUrl && <MediaFrame src={question.imageUrl} credit={question.imageCredit} className="media-frame--phone" />}
      {/* The grid stays the same size after answering; only the tiles change state. */}
      <AnswerGrid
        answers={question.answers}
        size="phone"
        selectedId={selected}
        disabled={selected != null || remaining <= 0}
        onSelect={(id) => void choose(id)}
      />
      {selected && (
        <p className="player-question__sent">
          <strong>✓ {t('game.answerSent')}</strong> {t('game.waitingForOthers')}
        </p>
      )}
    </div>
  )
}

function PlayerReveal({ snapshot }: { snapshot: RoomSnapshot }) {
  const { t } = useTranslation()
  const me = snapshot.players.find((p) => p.id === snapshot.viewer.playerId)
  const question = snapshot.question!
  const rank = rankPlayers(snapshot.players).find((r) => r.player.id === me?.id)?.rank
  const correctAnswer = question.answers.find((a) => a.id === question.correctAnswerId)

  const showRanking = snapshot.settings.showRanking
  if (snapshot.viewer.isSpectator) {
    return showRanking ? (
      <Scoreboard players={snapshot.players} meId={me?.id} showLastAnswer />
    ) : (
      <p className="player-reveal__hidden">🤫 {t('game.rankingHidden')}</p>
    )
  }

  const outcome = snapshot.viewer.answerId == null ? 'none' : me?.lastAnswerCorrect ? 'ok' : 'bad'
  return (
    <div className={`player-reveal player-reveal--${outcome}`}>
      <div className="player-reveal__icon">{outcome === 'ok' ? '✓' : outcome === 'bad' ? '✗' : '⌛'}</div>
      <div className="player-reveal__title">
        {outcome === 'ok' ? t('game.correct') : outcome === 'bad' ? t('game.wrong') : t('game.noAnswer')}
      </div>
      <p className="player-reveal__plus">
        {outcome === 'ok' ? t('game.plusPoint') : t('game.pointsZero')}
        {showRanking && rank && <> · {t('game.place', { rank })}</>}
      </p>
      {outcome !== 'ok' && correctAnswer?.text && (
        <p className="player-reveal__correct">
          {t('game.correctAnswer')}: <strong>{correctAnswer.text}</strong>
        </p>
      )}
      {showRanking ? (
        <MiniRanking snapshot={snapshot} />
      ) : (
        <>
          <p className="player-reveal__total">
            {t('game.yourTotal', {
              points: t('game.points', { count: me?.score ?? 0 }),
            })}
          </p>
          <p className="player-reveal__hidden">🤫 {t('game.rankingHidden')}</p>
        </>
      )}
    </div>
  )
}

/** Top three plus my own row, so everyone sees where they stand. */
function MiniRanking({ snapshot }: { snapshot: RoomSnapshot }) {
  const ranked = rankPlayers(snapshot.players)
  const meId = snapshot.viewer.playerId
  const rows = ranked.filter((r, i) => i < 3 || r.player.id === meId)
  return (
    <ol className="mini-ranking">
      {rows.map(({ player, rank }) => (
        <li key={player.id} className={player.id === meId ? 'me' : ''}>
          <span>
            {rank}. {player.name}
          </span>
          <b>{player.score}</b>
        </li>
      ))}
    </ol>
  )
}

function PlayerFinished({ snapshot }: { snapshot: RoomSnapshot }) {
  const { t } = useTranslation()
  const ranked = rankPlayers(snapshot.players)
  const mine = ranked.find((r) => r.player.id === snapshot.viewer.playerId)
  return (
    <div className="player-finished">
      <h2 className="player-finished__title">{t('game.finished')}</h2>
      {mine && <p className="player-finished__place">{t('game.yourPlace', { rank: mine.rank, total: ranked.length })}</p>}
      <Scoreboard players={snapshot.players} meId={snapshot.viewer.playerId} />
      {/* The server saves the game before phones see this screen; scores edited later refetch. */}
      <PlayerStatsCard refreshKey={snapshot.players.map((p) => p.score).join(',')} />
    </div>
  )
}
