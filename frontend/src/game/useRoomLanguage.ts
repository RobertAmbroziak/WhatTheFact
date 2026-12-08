import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'

/** Everyone in a room (TV and phones) uses the room's language, which only the admin changes. */
export function useRoomLanguage(language: string | undefined) {
  const { i18n } = useTranslation()
  useEffect(() => {
    if (language && i18n.resolvedLanguage !== language) void i18n.changeLanguage(language)
  }, [language, i18n])
}
