import { HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr'
import { useCallback, useEffect, useRef, useState } from 'react'
import { errorKey } from '../i18n'
import type { RoomSnapshot } from '../api/types'
import { API_BASE_URL } from '../api/http'

export type ConnectionStatus = 'connecting' | 'connected' | 'reconnecting' | 'disconnected'

/** Called after every (re)connect to (re)attach this connection to a room. */
export type AttachFn = (connection: HubConnection) => Promise<unknown>

/**
 * One SignalR connection to the game hub. Keeps the latest room snapshot,
 * the server clock offset, and re-attaches to the room after reconnects.
 */
export function useGameConnection(attach: AttachFn | null) {
  const [snapshot, setSnapshot] = useState<RoomSnapshot | null>(null)
  const [status, setStatus] = useState<ConnectionStatus>('connecting')
  const [error, setError] = useState<string | null>(null)
  const [kicked, setKicked] = useState(false)
  const [clockOffset, setClockOffset] = useState(0)
  const connectionRef = useRef<HubConnection | null>(null)
  const kickedRef = useRef(false)
  const attachRef = useRef(attach)
  const runAttachRef = useRef<(() => Promise<void>) | null>(null)
  useEffect(() => {
    attachRef.current = attach
  }, [attach])

  const enabled = attach !== null

  useEffect(() => {
    if (!enabled) return
    let disposed = false
    const connection = new HubConnectionBuilder()
      .withUrl(`${API_BASE_URL}/hubs/game`, { withCredentials: true })
      .withAutomaticReconnect({ nextRetryDelayInMilliseconds: (ctx) => Math.min(1000 * 2 ** ctx.previousRetryCount, 5000) })
      .configureLogging(LogLevel.Warning)
      .build()
    connectionRef.current = connection

    connection.on('roomState', (state: RoomSnapshot) => {
      setClockOffset(Date.parse(state.serverTimeUtc) - Date.now())
      setSnapshot(state)
    })
    // Banned by the admin: stop, and don't reconnect into a room that refuses us.
    connection.on('banned', () => {
      kickedRef.current = true
      setKicked(true)
      void connection.stop()
    })

    const runAttach = async () => {
      try {
        await attachRef.current?.(connection)
        setError(null)
      } catch (e) {
        setError(errorKey(e))
      }
    }

    runAttachRef.current = runAttach

    const start = async () => {
      while (!disposed) {
        try {
          setStatus('connecting')
          await connection.start()
          setStatus('connected')
          await runAttach()
          return
        } catch {
          setStatus('disconnected')
          await new Promise((r) => setTimeout(r, 3000))
        }
      }
    }

    connection.onreconnecting(() => setStatus('reconnecting'))
    connection.onreconnected(() => {
      setStatus('connected')
      void runAttach()
    })
    connection.onclose(() => {
      if (disposed || kickedRef.current) return
      setStatus('disconnected')
      // Automatic reconnect gave up: keep trying in the background (TV left on overnight etc.).
      void start()
    })

    void start()
    return () => {
      disposed = true
      connectionRef.current = null
      runAttachRef.current = null
      void connection.stop()
    }
  }, [enabled])

  const invoke = useCallback(async <T = void>(method: string, ...args: unknown[]): Promise<T | undefined> => {
    const connection = connectionRef.current
    if (!connection || connection.state !== HubConnectionState.Connected) {
      setError('connection.disconnected')
      return undefined
    }
    try {
      return await connection.invoke<T>(method, ...args)
    } catch (e) {
      setError(errorKey(e))
      return undefined
    }
  }, [])

  /** Like invoke, but resolves to whether the call succeeded (errors still go to `error`). */
  const tryInvoke = useCallback(async (method: string, ...args: unknown[]): Promise<boolean> => {
    const connection = connectionRef.current
    if (!connection || connection.state !== HubConnectionState.Connected) {
      setError('connection.disconnected')
      return false
    }
    try {
      await connection.invoke(method, ...args)
      return true
    } catch (e) {
      setError(errorKey(e))
      return false
    }
  }, [])

  /** Tries to attach again, e.g. after the join was refused (wrong code, banned) and the user retries. */
  const reattach = useCallback(async () => {
    const connection = connectionRef.current
    if (connection?.state === HubConnectionState.Connected) await runAttachRef.current?.()
  }, [])

  return { snapshot, status, error, setError, invoke, tryInvoke, clockOffset, kicked, reattach }
}

export type GameConnection = ReturnType<typeof useGameConnection>
