import { useEffect, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { useTranslation } from 'react-i18next'

interface Props {
  title: ReactNode
  onClose: () => void
  children: ReactNode
  wide?: boolean
}

/**
 * A panel that slides in from the top with a big ✕. Rendered into <body>: inside a sticky,
 * blurred bar a fixed element would be positioned against the bar instead of the screen.
 */
export function Sheet({ title, onClose, children, wide }: Props) {
  const { t } = useTranslation()
  // Escape / the TV remote's Back key closes it.
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && onClose()
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onClose])
  return createPortal(
    <div className="modal" role="dialog" aria-modal="true" onClick={onClose}>
      <div className={`modal__body ${wide ? 'modal__body--wide' : ''}`} onClick={(e) => e.stopPropagation()}>
        <header className="modal__header">
          <h3 className="neon-label">{title}</h3>
          <button type="button" className="modal__close" onClick={onClose} aria-label={t('common.close')} autoFocus>
            ✕
          </button>
        </header>
        {children}
      </div>
    </div>,
    document.body,
  )
}
