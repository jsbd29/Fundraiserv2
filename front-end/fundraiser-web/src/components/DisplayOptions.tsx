import { useEffect, useId, useRef, useState } from 'react';
import { usePreferences, type TextSize, type ThemeChoice } from '../context/usePreferences';

const THEMES: { value: ThemeChoice; label: string }[] = [
    { value: 'system', label: 'System' },
    { value: 'light', label: 'Light' },
    { value: 'dark', label: 'Dark' },
];

const TEXT_SIZES: { value: TextSize; label: string; name: string }[] = [
    { value: 100, label: 'A', name: 'Normal text' },
    { value: 115, label: 'A+', name: 'Large text' },
    { value: 130, label: 'A++', name: 'Extra large text' },
];

// The "Aa" button in the navbar and its popover panel: theme, text size, color-blind
// palette and reduce motion. Every change applies instantly (PreferencesContext writes
// data-* attributes on <html>) and is remembered in localStorage.
export function DisplayOptions() {
    const prefs = usePreferences();
    const [open, setOpen] = useState(false);
    const buttonRef = useRef<HTMLButtonElement>(null);
    const panelRef = useRef<HTMLDivElement>(null);
    const panelId = useId();

    // While open: Escape closes (and puts keyboard focus back on the button, so a keyboard
    // user doesn't lose their place). A click/tap anywhere outside also closes it.
    useEffect(() => {
        if (!open) return;

        const onKeyDown = (e: KeyboardEvent) => {
            if (e.key === 'Escape') {
                setOpen(false);
                buttonRef.current?.focus();
            }
        };
        const onPointerDown = (e: PointerEvent) => {
            const target = e.target as Node;
            if (!panelRef.current?.contains(target) && !buttonRef.current?.contains(target)) {
                setOpen(false);
            }
        };

        document.addEventListener('keydown', onKeyDown);
        document.addEventListener('pointerdown', onPointerDown);
        return () => {
            document.removeEventListener('keydown', onKeyDown);
            document.removeEventListener('pointerdown', onPointerDown);
        };
    }, [open]);

    return (
        // md:relative: on desktop the panel hangs under this button. On phones the wrapper is
        // NOT positioned, so the panel anchors to the whole navbar pill instead and spans its
        // width (a 20rem panel under a button near the edge would run off a phone screen).
        <div className="md:relative">
            <button
                ref={buttonRef}
                type="button"
                onClick={() => setOpen((o) => !o)}
                aria-label="Display options"
                aria-expanded={open}
                aria-controls={panelId}
                className="btn btn-secondary btn-sm w-9 px-0 font-serif pointer-coarse:min-w-11"
            >
                Aa
            </button>

            {open && (
                <div
                    ref={panelRef}
                    id={panelId}
                    role="dialog"
                    aria-label="Display options"
                    className="popover absolute inset-x-0 top-full z-30 mt-3 space-y-5 p-5 md:inset-x-auto md:right-0 md:w-80"
                >
                    <fieldset>
                        <legend className="label">Theme</legend>
                        <div className="segmented grid-cols-3">
                            {THEMES.map((t) => (
                                <button
                                    key={t.value}
                                    type="button"
                                    aria-pressed={prefs.theme === t.value}
                                    onClick={() => prefs.setPreferences({ theme: t.value })}
                                    className={`segmented-item ${prefs.theme === t.value ? 'segmented-item-active' : ''}`}
                                >
                                    {t.label}
                                </button>
                            ))}
                        </div>
                    </fieldset>

                    <fieldset>
                        <legend className="label">Text size</legend>
                        <div className="segmented grid-cols-3">
                            {TEXT_SIZES.map((t) => (
                                <button
                                    key={t.value}
                                    type="button"
                                    aria-label={t.name}
                                    aria-pressed={prefs.textSize === t.value}
                                    onClick={() => prefs.setPreferences({ textSize: t.value })}
                                    className={`segmented-item ${prefs.textSize === t.value ? 'segmented-item-active' : ''}`}
                                >
                                    {t.label}
                                </button>
                            ))}
                        </div>
                    </fieldset>

                    <div className="space-y-1">
                        <Switch
                            label="Color-blind friendly"
                            description="Blue / orange palette instead of green / red"
                            checked={prefs.colorBlind}
                            onChange={(colorBlind) => prefs.setPreferences({ colorBlind })}
                        />
                        <Switch
                            label="Reduce motion"
                            description="No animations or hover movement"
                            checked={prefs.reduceMotion}
                            onChange={(reduceMotion) => prefs.setPreferences({ reduceMotion })}
                        />
                    </div>
                </div>
            )}
        </div>
    );
}

interface SwitchProps {
    label: string;
    description: string;
    checked: boolean;
    onChange: (checked: boolean) => void;
}

// An on/off toggle. role="switch" + aria-checked makes screen readers announce
// "Color-blind friendly, switch, on". The whole row is the button, so it's a big target.
function Switch({ label, description, checked, onChange }: SwitchProps) {
    return (
        <button
            type="button"
            role="switch"
            aria-checked={checked}
            onClick={() => onChange(!checked)}
            className="flex w-full items-center justify-between gap-3 rounded-2xl px-2 py-2 text-left transition hover:bg-glass/40 focus-visible:shadow-glow focus-visible:outline-none"
        >
            <span>
                <span className="block text-sm font-medium text-ink">{label}</span>
                <span className="block text-xs text-ink-muted">{description}</span>
            </span>
            {/* The visual track + knob. aria-hidden: the button's role/state already says it all. */}
            <span
                aria-hidden
                className={`relative h-6 w-11 shrink-0 rounded-full shadow-pressed transition ${checked ? 'bg-sage-700' : 'bg-ink-muted/40'}`}
            >
                <span
                    className={`absolute left-0.5 top-0.5 h-5 w-5 rounded-full bg-white shadow-glass-sm transition ${checked ? 'translate-x-5' : ''}`}
                />
            </span>
        </button>
    );
}
