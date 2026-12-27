import {
  type PropsWithChildren,
  useLayoutEffect,
  useState,
  useSyncExternalStore,
} from 'react'

import {
  isThemePreference,
  systemColorSchemeQuery,
  ThemeContext,
  type ThemePreference,
} from './theme-context'

// Keep the storage key and query aligned with the pre-paint script in index.html.
const themeStorageKey = 'app.theme'
const systemColorScheme = window.matchMedia(systemColorSchemeQuery)

function readTheme(): ThemePreference {
  try {
    const savedTheme = window.localStorage.getItem(themeStorageKey)
    return isThemePreference(savedTheme) ? savedTheme : 'system'
  } catch {
    return 'system'
  }
}

function subscribeToSystemTheme(onChange: () => void) {
  systemColorScheme.addEventListener('change', onChange)
  return () => systemColorScheme.removeEventListener('change', onChange)
}

function getSystemTheme() {
  return systemColorScheme.matches ? 'dark' : 'light'
}

export function ThemeProvider({ children }: PropsWithChildren) {
  const [theme, setThemePreference] = useState(readTheme)
  const systemTheme = useSyncExternalStore(
    subscribeToSystemTheme,
    getSystemTheme,
  )
  const resolvedTheme = theme === 'system' ? systemTheme : theme

  useLayoutEffect(() => {
    document.documentElement.dataset.theme = resolvedTheme
  }, [resolvedTheme])

  function setTheme(preference: ThemePreference) {
    setThemePreference(preference)
    try {
      window.localStorage.setItem(themeStorageKey, preference)
    } catch {
      // A blocked storage write must leave the current tab's selection usable.
    }
  }

  return (
    <ThemeContext value={{ theme, resolvedTheme, setTheme }}>
      {children}
    </ThemeContext>
  )
}
