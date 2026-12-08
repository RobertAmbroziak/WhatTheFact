import { useEffect, useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { getMyGames } from '../api/http'
import type { GameHistoryItem } from '../api/types'
import { PlayerStatsCard } from '../components/PlayerStatsCard'
import { Sheet } from '../components/Sheet'
import type { GameConnection } from '../game/useGameConnection'
import { useUser } from '../game/UserContext'

interface Props {
  game: GameConnection
  onClose: () => void
  /** Leaves the room and forgets this device (new guest account). */
  onForget: () => Promise<void>
}

/** The player's own panel (tap on the name circle): name, stats, game history, forget me. */
export function ProfileSheet({ game, onClose, onForget }: Props) {
  const { t, i18n } = useTranslation()
  const { user, rename } = useUser()
  const [name, setName] = useState(user.displayName)
  const [saving, setSaving] = useState(false)
  const [saved, setSaved] = useState(false)
  const [nameError, setNameError] = useState(false)
  const [games, setGames] = useState<GameHistoryItem[] | null>(null)

  useEffect(() => {
    getMyGames(20)
      .then(setGames)
      .catch(() => setGames([]))
  }, [])

  const save = async (e: FormEvent) => {
    e.preventDefault()
    setSaving(true)
    setNameError(false)
    try {
      const updated = await rename(name)
      // The account is renamed over HTTP; the room shows the new name too.
      await game.invoke('ChangeName', updated.displayName)
      setSaved(true)
    } catch {
      setNameError(true)
    } finally {
      setSaving(false)
    }
  }

  const forget = async () => {
    if (window.confirm(t('profile.forgetConfirm'))) await onForget()
  }

  const dateFormat = new Intl.DateTimeFormat(i18n.resolvedLanguage, { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' })

  return (
    <Sheet title={t('profile.title')} onClose={onClose}>
      <form className="profile__name" onSubmit={save}>
        <label className="field">
          <span>{t('join.nameLabel')}</span>
          <input
            value={name}
            maxLength={24}
            autoComplete="nickname"
            onChange={(e) => {
              setName(e.target.value)
              setSaved(false)
            }}
          />
        </label>
        <button type="submit" className="btn btn--primary" disabled={saving || name.trim() === '' || name.trim() === user.displayName}>
          {saved ? '✓' : t('admin.save')}
        </button>
      </form>
      {nameError && <p className="error">{t('errors.invalidName')}</p>}

      <PlayerStatsCard />

      <h4 className="profile__heading">{t('profile.history')}</h4>
      {games === null ? (
        <p className="muted">…</p>
      ) : games.length === 0 ? (
        <p className="muted">{t('profile.noGames')}</p>
      ) : (
        <ul className="history">
          {games.map((g) => (
            <li key={g.gameId} className={g.isWinner ? 'history__row history__row--win' : 'history__row'}>
              <span className="history__place">{g.isWinner ? '🏆' : `${g.rank}.`}</span>
              <span className="history__main">
                <b>{g.title || '—'}</b>
                <small>
                  {dateFormat.format(new Date(g.finishedAtUtc))} · {t('profile.placeOf', { rank: g.rank, total: g.playerCount })}
                </small>
              </span>
              <span className="history__score">{t('game.points', { count: g.score })}</span>
            </li>
          ))}
        </ul>
      )}

      <button type="button" className="btn btn--danger profile__forget" onClick={() => void forget()}>
        {t('profile.forget')}
      </button>
      <p className="profile__hint">{t('profile.forgetHint')}</p>
    </Sheet>
  )
}
