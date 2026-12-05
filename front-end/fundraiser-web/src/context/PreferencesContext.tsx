import { useEffect, useState, type ReactNode } from 'react';
import {
    PREFS_STORAGE_KEY,
    PreferencesContext,
    type Preferences,
    type TextSize,
} from './usePreferences';

const DARK_QUERY = '(prefers-color-scheme: dark)';
const REDUCED_MOTION_QUERY = '(prefers-reduced-motion: reduce)';

// Runs ONCE on page load (lazy useState initializer, same idea as loadInitialAuth in
// AuthContext.tsx). Anything missing or invalid in localStorage falls back to a default,
// so a corrupted or old saved value can never break the page.
function loadInitialPreferences(): Preferences {
    const defaults: Preferences = {
        theme: 'system',
        colorBlind: false,
        textSize: 100,
        // First visit: respect the OS "reduce motion" setting.
        reduceMotion: window.matchMedia(REDUCED_MOTION_QUERY).matches,
    };

    try {
        const saved = JSON.parse(localStorage.getItem(PREFS_STORAGE_KEY) ?? 'null') as Partial<Preferences> | null;
        if (!saved) return defaults;

        return {
            theme: saved.theme === 'light' || saved.theme === 'dark' ? saved.theme : 'system',
            colorBlind: saved.colorBlind === true,
            textSize: ([100, 115, 130] as TextSize[]).includes(saved.textSize as TextSize)
                ? (saved.textSize as TextSize)
                : 100,
            reduceMotion: typeof saved.reduceMotion === 'boolean' ? saved.reduceMotion : defaults.reduceMotion,
        };
    } catch {
        return defaults;
    }
}

// Holds the Display options and applies them to <html> as data-* attributes.
// index.css then restyles the whole app from those attributes, e.g.
//   <html data-theme="dark" data-palette="cb" data-text="115" data-motion="reduce">
export function PreferencesProvider({ children }: { children: ReactNode }) {
    const [prefs, setPrefs] = useState<Preferences>(loadInitialPreferences);
    const [systemDark, setSystemDark] = useState(() => window.matchMedia(DARK_QUERY).matches);

    // Follow the device live: if the phone switches to dark mode at sunset while the page
    // is open and the user chose "System", the page switches too.
    useEffect(() => {
        const query = window.matchMedia(DARK_QUERY);
        const onChange = (e: MediaQueryListEvent) => setSystemDark(e.matches);
        query.addEventListener('change', onChange);
        return () => query.removeEventListener('change', onChange);
    }, []);

    const resolvedTheme = prefs.theme === 'system' ? (systemDark ? 'dark' : 'light') : prefs.theme;

    // Write the attributes on <html> and remember the choice for the next visit.
    useEffect(() => {
        const root = document.documentElement;
        root.dataset.theme = resolvedTheme;
        root.dataset.palette = prefs.colorBlind ? 'cb' : 'default';
        root.dataset.text = String(prefs.textSize);
        root.dataset.motion = prefs.reduceMotion ? 'reduce' : 'auto';
        // Makes native parts (date picker, scrollbars, form controls) match the theme.
        root.style.colorScheme = resolvedTheme;

        localStorage.setItem(PREFS_STORAGE_KEY, JSON.stringify(prefs));
    }, [prefs, resolvedTheme]);

    const setPreferences = (patch: Partial<Preferences>) =>
        setPrefs((current) => ({ ...current, ...patch }));

    return (
        <PreferencesContext.Provider value={{ ...prefs, resolvedTheme, setPreferences }}>
            {children}
        </PreferencesContext.Provider>
    );
}
