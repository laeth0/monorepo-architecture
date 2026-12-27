export const messages = {
  en: {
    brand: 'ProjectName',
    loading: 'Loading page…',
    language: 'Language',
    theme: 'Color theme',
    light: 'Light',
    dark: 'Dark',
    system: 'System',
  },
  ar: {
    brand: 'اسم المشروع',
    loading: 'جارٍ تحميل الصفحة…',
    language: 'اللغة',
    theme: 'المظهر',
    light: 'فاتح',
    dark: 'داكن',
    system: 'النظام',
  },
}

export type Language = keyof typeof messages

const preferenceKey = 'app.language'

function isLanguage(value: unknown): value is Language {
  return value === 'en' || value === 'ar'
}

export function getInitialLanguage(): Language {
  try {
    const saved = localStorage.getItem(preferenceKey)
    if (isLanguage(saved)) return saved
  } catch {
    // Browser storage can be unavailable.
  }

  for (const locale of navigator.languages) {
    const language = locale.toLowerCase().split('-')[0]
    if (isLanguage(language)) return language
  }

  return 'en'
}

export function saveLanguage(language: Language) {
  try {
    localStorage.setItem(preferenceKey, language)
  } catch {
    // The selection remains usable for this visit.
  }
}
