import { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/useAuth';
import { DisplayOptions } from './DisplayOptions';

// Two layouts from one component:
//  - md and wider (≥ 768px, tablets in landscape and desktops): every link in one row.
//  - narrower (phones, small tablets): logo + "Aa" + a ☰ button that opens a stacked menu.
// Tailwind's `hidden md:flex` / `md:hidden` swaps between them with CSS only.
export function Navbar() {
    const { user, isAuthenticated, logout } = useAuth();
    const navigate = useNavigate();
    const [menuOpen, setMenuOpen] = useState(false);

    // Escape closes the phone menu.
    useEffect(() => {
        if (!menuOpen) return;
        const onKeyDown = (e: KeyboardEvent) => {
            if (e.key === 'Escape') setMenuOpen(false);
        };
        document.addEventListener('keydown', onKeyDown);
        return () => document.removeEventListener('keydown', onKeyDown);
    }, [menuOpen]);

    // Every menu link calls this, so the menu closes once you navigate.
    const closeMenu = () => setMenuOpen(false);

    const handleLogout = () => {
        closeMenu();
        logout();
        navigate('/');
    };

    return (
        // "sticky top-4" keeps the bar floating at the top while you scroll. Because it is
        // glass (see the `glass` utility in index.css), the page content blurs behind it.
        // Same max width and side padding as <main> in App.tsx, so the edges line up.
        <header className="sticky top-4 z-20 mx-auto max-w-6xl px-4 pt-6 sm:px-6 lg:px-8">
            {/* relative: the Display options panel and the phone menu position against this bar */}
            <div className="glass relative flex items-center justify-between gap-3 rounded-full py-2.5 pl-4 pr-2.5 sm:py-3 sm:pl-5 sm:pr-3">
                <Link
                    to="/"
                    onClick={closeMenu}
                    className="flex items-center gap-2 text-lg font-bold tracking-tight text-steel-600 dark:text-accent-200"
                >
                    {/* Small pink → lavender "logo" bubble */}
                    <span
                        aria-hidden
                        className="grid h-8 w-8 place-items-center rounded-full bg-linear-to-br from-blush-400 to-accent-500 text-sm text-white shadow-glass-sm"
                    >
                        F
                    </span>
                    Fundraiser
                </Link>

                <div className="flex items-center gap-2 md:gap-3">
                    {/* Desktop / tablet row */}
                    <nav aria-label="Main" className="hidden items-center gap-3 md:flex">
                        <Link to="/" className="text-sm font-medium text-ink-muted hover:text-ink">
                            Explore
                        </Link>

                        {isAuthenticated ? (
                            <>
                                <Link to="/campaigns/new" className="btn btn-primary btn-sm">
                                    + Start a Campaign
                                </Link>
                                <span className="hidden text-sm text-ink-muted lg:inline">
                                    Hi, <span className="font-semibold text-ink">{user?.nickname}</span>
                                </span>
                                <button onClick={handleLogout} className="btn btn-secondary btn-sm">
                                    Log out
                                </button>
                            </>
                        ) : (
                            <Link to="/login" className="btn btn-blush btn-sm">
                                Log in / Sign up
                            </Link>
                        )}
                    </nav>

                    <DisplayOptions />

                    {/* Phone menu button: only below md */}
                    <button
                        type="button"
                        onClick={() => setMenuOpen((o) => !o)}
                        aria-label={menuOpen ? 'Close menu' : 'Open menu'}
                        aria-expanded={menuOpen}
                        aria-controls="mobile-menu"
                        className="btn btn-secondary btn-sm w-9 px-0 text-base md:hidden pointer-coarse:min-w-11"
                    >
                        <span aria-hidden>{menuOpen ? '✕' : '☰'}</span>
                    </button>
                </div>

                {/* Phone menu: a glass panel under the bar with full-width, easy-to-tap buttons */}
                {menuOpen && (
                    <nav
                        id="mobile-menu"
                        aria-label="Main"
                        className="popover absolute inset-x-0 top-full z-30 mt-3 flex flex-col gap-2 p-4 md:hidden"
                    >
                        <Link to="/" onClick={closeMenu} className="btn btn-secondary w-full">
                            Explore campaigns
                        </Link>

                        {isAuthenticated ? (
                            <>
                                <Link to="/campaigns/new" onClick={closeMenu} className="btn btn-primary w-full">
                                    + Start a Campaign
                                </Link>
                                <p className="px-1 pt-1 text-center text-sm text-ink-muted">
                                    Signed in as <span className="font-semibold text-ink">{user?.nickname}</span>
                                </p>
                                <button onClick={handleLogout} className="btn btn-secondary w-full">
                                    Log out
                                </button>
                            </>
                        ) : (
                            <Link to="/login" onClick={closeMenu} className="btn btn-blush w-full">
                                Log in / Sign up
                            </Link>
                        )}
                    </nav>
                )}
            </div>
        </header>
    );
}
