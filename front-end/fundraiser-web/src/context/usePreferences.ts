import { createContext, useContext } from 'react';

// Kept in a separate .ts file from <PreferencesProvider> (same split as useAuth.ts):
// Vite's fast refresh only works when a .tsx file exports nothing but components.

export type ThemeChoice = 'system' | 'light' | 'dark';
export type TextSize = 100 | 115 | 130;

// What the user picked in the "Aa" Display options panel.
export interface Preferences {
    theme: ThemeChoice;   // 'system' = follow the phone/computer setting
    colorBlind: boolean;  // swap to the Okabe-Ito palette (safe for all common color-blindness types)
    textSize: TextSize;   // percent of the normal text size
    reduceMotion: boolean;
}

export interface PreferencesContextType extends Preferences {
    // The theme actually shown: 'system' already turned into 'light' or 'dark'.
    resolvedTheme: 'light' | 'dark';
    // Change one or more settings, e.g. setPreferences({ theme: 'dark' }).
    setPreferences: (patch: Partial<Preferences>) => void;
}

// Also read by the inline script in index.html, so keep the two in sync.
export const PREFS_STORAGE_KEY = 'fundraiser_prefs';

export const PreferencesContext = createContext<PreferencesContextType | undefined>(undefined);

export function usePreferences() {
    const context = useContext(PreferencesContext);
    if (!context) {
        throw new Error('usePreferences must be used within a PreferencesProvider');
    }
    return context;
}
