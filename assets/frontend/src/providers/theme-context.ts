import { createContext } from 'react'

export const themePreferences = ['light', 'dark', 'system'] as const
export const systemColorSchemeQuery = '(prefers-color-scheme: dark)'

export type ThemePreference = (typeof themePreferences)[number]
export type ResolvedTheme = Exclude<ThemePreference, 'system'>

export const ThemeContext = createContext<{
  theme: ThemePreference
  resolvedTheme: ResolvedTheme
  setTheme: (theme: ThemePreference) => void
} | null>(null)

export function isThemePreference(
  value: string | null,
): value is ThemePreference {
  return themePreferences.some((theme) => theme === value)
}
