import i18n from 'i18next'
import LanguageDetector from 'i18next-browser-languagedetector'
import { initReactI18next } from 'react-i18next'
import en from './en.json'
import pl from './pl.json'

export const languages = ['pl', 'en'] as const

void i18n
  .use(LanguageDetector)
  .use(initReactI18next)
  .init({
    resources: { pl: { translation: pl }, en: { translation: en } },
    fallbackLng: 'pl',
    supportedLngs: languages,
    interpolation: { escapeValue: false },
    // Outside a room the language follows the device (?lang=en overrides, for testing).
    // Nothing is cached: inside a room the admin's choice applies, and it must not stick afterwards.
    detection: { order: ['querystring', 'navigator'], lookupQuerystring: 'lang', caches: [] },
  })

i18n.on('languageChanged', (lng) => document.documentElement.setAttribute('lang', lng))

/** Server errors arrive as i18n keys (e.g. "errors.notAdmin"), possibly wrapped by SignalR. */
export function errorKey(error: unknown): string {
  const message = error instanceof Error ? error.message : String(error)
  const match = message.match(/errors\.[A-Za-z]+/)
  return match ? match[0] : 'errors.generic'
}

export default i18n
