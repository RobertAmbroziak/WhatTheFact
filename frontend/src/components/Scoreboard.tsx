import { useTranslation } from 'react-i18next'
import type { PlayerDto } from '../api/types'
import { rankPlayers } from '../game/utils'
import { Avatar } from './Neon'

interface Props {
  players: PlayerDto[]
  meId?: string | null
  limit?: number
  showLastAnswer?: boolean
  avatars?: boolean
}

export function Scoreboard({ players, meId, limit, showLastAnswer, avatars }: Props) {
  const { t } = useTranslation()
  const ranked = rankPlayers(players).slice(0, limit)
  return (
    <ol className="scoreboard">
      {ranked.map(({ player, rank }) => (
        <li key={player.id} className={`scoreboard__row ${player.id === meId ? 'scoreboard__row--me' : ''}`}>
          <span className="scoreboard__rank">{rank}.</span>
          {avatars && <Avatar player={player} players={players} />}
          <span className="scoreboard__name">
            {player.isAdmin && <span className="crown">♛ </span>}
            {player.name}
            {!player.isConnected && <span className="tag">{t('game.offline')}</span>}
          </span>
          {showLastAnswer && player.lastAnswerCorrect !== null && (
            <span className={`scoreboard__last ${player.lastAnswerCorrect ? 'ok' : 'bad'}`}>
              {player.lastAnswerCorrect ? '✓' : '✗'}
            </span>
          )}
          <span className="scoreboard__score">{player.score}</span>
        </li>
      ))}
    </ol>
  )
}
