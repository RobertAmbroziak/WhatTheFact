import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import type { ConnectionStatus } from '../game/useGameConnection'

interface Props {
  status: ConnectionStatus
  error: string | null
  onDismiss: () => void
}

/** Connection banner plus a self-dismissing error toast (errors are i18n keys). */
export function StatusBar({ status, error, onDismiss }: Props) {
  const { t } = useTranslation()
  useEffect(() => {
    if (!error) return
    const id = window.setTimeout(onDismiss, 4000)
    return () => window.clearTimeout(id)
  }, [error, onDismiss])
  return (
    <>
      {status !== 'connected' && <div className={`banner banner--${status}`}>{t(`connection.${status}`)}</div>}
      {error && (
        <button type="button" className="toast" onClick={onDismiss}>
          {t(error)}
        </button>
      )}
    </>
  )
}
