import type { CSSProperties } from 'react'
import type { PlayerDto } from '../api/types'
import { playerColor } from '../game/utils'

export function Logo({ size = 'md' }: { size?: 'sm' | 'md' | 'lg' }) {
  return (
    <div className={`logo logo--${size}`}>
      What<b>The</b>Fact<em>?!</em>
    </div>
  )
}

interface AvatarProps {
  player: Pick<PlayerDto, 'id' | 'name'>
  /** All players of the room, in join order: decides the colour. */
  players: Pick<PlayerDto, 'id'>[]
  dim?: boolean
}

export function Avatar({ player, players, dim }: AvatarProps) {
  const color = playerColor(players, player.id)
  return (
    <span
      className={`avatar ${dim ? 'avatar--dim' : ''}`}
      style={{ '--c': color } as CSSProperties}
      title={player.name}
      aria-hidden
    >
      {player.name.trim().charAt(0).toUpperCase() || '?'}
    </span>
  )
}
