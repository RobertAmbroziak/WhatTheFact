import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { getMyStats } from '../api/http'
import type { PlayerStats } from '../api/types'

interface Props {
  /** Changing this refetches (e.g. the id of a game that just finished). */
  refreshKey?: string | number
  /** Render nothing until the user has played a game. */
  hideWhenEmpty?: boolean
}

/** The current user's totals: games, wins, points and average placement. */
export function PlayerStatsCard({ refreshKey, hideWhenEmpty }: Props) {
  const { t } = useTranslation()
  const [stats, setStats] = useState<PlayerStats | null>(null)

  useEffect(() => {
    let alive = true
    getMyStats()
      .then((s) => alive && setStats(s))
      .catch(() => alive && setStats(null))
    return () => {
      alive = false
    }
  }, [refreshKey])

  if (!stats || (hideWhenEmpty && stats.gamesPlayed === 0)) return null
  const items = [
    { label: t('stats.games'), value: stats.gamesPlayed, c: 'cyan' },
    { label: t('stats.wins'), value: stats.wins, c: 'yellow' },
    { label: t('stats.points'), value: stats.totalScore, c: 'pink' },
    { label: t('stats.placement'), value: stats.placementPercent == null ? '–' : `${stats.placementPercent}%`, c: 'green' },
  ]
  return (
    <section className="stats-card" aria-label={t('stats.title')}>
      <h3 className="neon-label">{t('stats.title')}</h3>
      <div className="stats-card__grid">
        {items.map((it) => (
          <div key={it.label} className={`stats-card__item stats-card__item--${it.c}`}>
            <b>{it.value}</b>
            <span>{it.label}</span>
          </div>
        ))}
      </div>
      <p className="stats-card__hint">{t('stats.placementHint')}</p>
    </section>
  )
}
