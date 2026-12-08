import type { PlayerDto } from '../api/types'

export function normalizeCode(value: string) {
  return value.toUpperCase().replace(/[^A-Z0-9]/g, '').slice(0, 5)
}

/** Spectators excluded; equal scores share a place (1, 2, 2, 4). */
export function rankPlayers(players: PlayerDto[]) {
  const sorted = players.filter((p) => !p.isSpectator).sort((a, b) => (b.score ?? 0) - (a.score ?? 0) || a.name.localeCompare(b.name))
  return sorted.map((player) => ({ player, rank: sorted.findIndex((p) => p.score === player.score) + 1 }))
}

/** The neon colours, in the same order as the answer tiles. */
export const NEON = ['#ff2bd6', '#29f3ff', '#ffd23f', '#6bff6b', '#b26bff', '#ff8a3d']

/** Colour by join order (the server keeps players in that order), so nobody shares a colour until the 7th player. */
export function playerColor(players: Pick<PlayerDto, 'id'>[], id: string) {
  const i = players.findIndex((p) => p.id === id)
  return NEON[Math.max(0, i) % NEON.length]
}
