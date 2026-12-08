import type { PlayerDto } from '../api/types'
import { rankPlayers } from '../game/utils'
import { Avatar } from './Neon'

export function Podium({ players }: { players: PlayerDto[] }) {
  const top = rankPlayers(players).slice(0, 3)
  // Visual order: 2nd, 1st, 3rd. The position decides the block, the rank (ties!) the label.
  const order = [
    top[1] && { ...top[1], place: 2 },
    top[0] && { ...top[0], place: 1 },
    top[2] && { ...top[2], place: 3 },
  ].filter(Boolean) as ((typeof top)[number] & { place: number })[]
  return (
    <div className="podium">
      {order.map(({ player, rank, place }) => (
        <div key={player.id} className={`podium__step podium__step--${place}`}>
          {place === 1 && <div className="podium__crown">♛</div>}
          <Avatar player={player} players={players} />
          <div className="podium__name">{player.name}</div>
          <div className="podium__block">
            <span className="podium__rank">{rank}</span>
            <span className="podium__score">{player.score}</span>
          </div>
        </div>
      ))}
    </div>
  )
}
