import { useEffect, useState } from 'react';
import { Link, NavLink, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/useAuth';
import { DisplayOptions } from './DisplayOptions';
import { SearchBar } from './SearchBar';
import logo from '../assets/fundfriends-logo.png';

// Text links from the Figma header. NavLink knows whether its route is the current page:
// it sets aria-current="page" for screen readers and gives us `isActive` for the styling.
// Active = pink underline (Figma) + bold. The pink alone is too faint (2.24:1), so the
// weight change is what makes the state visible to everyone.
const linkClass = ({ isActive }: { isActive: boolean }) =>
    `rounded-sm text-lg text-ink decoration-rule decoration-2 underline-offset-8 hover:underline focus-visible:shadow-glow focus-visible:outline-none xl:text-xl ${
        isActive ? 'font-semibold underline' : ''
    }`;

// Same links, as big tappable rows for the phone menu.
const menuLinkClass = ({ isActive }: { isActive: boolean }) =>
    `btn w-full ${isActive ? 'btn-primary' : 'btn-secondary'}`;

// The FundFriends header: logo, search pill, links. Two layouts from one component:
//  - lg and wider (≥ 1024px): logo | search | links in one row, like the Figma frame.
//  - narrower: logo + "Aa" + ☰ on the first row, the search pill full width below,
//    and the links in a dropdown menu.
export function Navbar() {
    const { isAuthenticated, logout } = useAuth();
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

    const closeMenu = () => setMenuOpen(false);

    const handleLogout = () => {
        closeMenu();
        logout();
        navigate('/');
    };

    // One list of links for both layouts, so desktop and phone can't drift apart.
    // Guest: Home · Browse · Login. Logged in: Home · Browse · Create · Log out (Figma).
    // ("Dashboard" joins this list in the dashboard PR, when the page exists.)
    // `end` on Home: otherwise "/" would count as active on every page.
    const links = [
        { to: '/', label: 'Home', end: true },
        { to: '/browse', label: 'Browse' },
        ...(isAuthenticated ? [{ to: '/campaigns/new', label: 'Create' }] : [{ to: '/login', label: 'Login' }]),
    ];

    return (
        <header className="relative px-4 pt-4 pb-4 sm:px-8 lg:pt-2 lg:pb-3">
            <div className="flex items-center gap-4 lg:gap-8">
                <Link
                    to="/"
                    onClick={closeMenu}
                    className="shrink-0 rounded-2xl focus-visible:shadow-glow focus-visible:outline-none"
                >
                    {/* Figma shows the 500×500 logo cropped to a 200×137 box (object-cover),
                        which trims the empty margin around the round badge. Same here,
                        scaled down on small screens. dark:invert keeps the black lines visible. */}
                    <img
                        src={logo}
                        alt="FundFriends home"
                        width={200}
                        height={137}
                        className="aspect-[200/137] w-28 object-cover dark:invert sm:w-36 xl:w-[200px]"
                    />
                </Link>

                <SearchBar className="hidden max-w-[631px] flex-1 lg:block" />

                <nav aria-label="Main" className="ml-auto hidden items-center gap-6 lg:flex">
                    {links.map((l) => (
                        <NavLink key={l.to} to={l.to} end={l.end} className={linkClass}>
                            {l.label}
                        </NavLink>
                    ))}
                    {isAuthenticated && (
                        <button type="button" onClick={handleLogout} className={linkClass({ isActive: false })}>
                            Logout
                        </button>
                    )}
                </nav>

                <div className="ml-auto flex items-center gap-2 lg:ml-0">
                    <DisplayOptions />
                    <button
                        type="button"
                        onClick={() => setMenuOpen((o) => !o)}
                        aria-label={menuOpen ? 'Close menu' : 'Open menu'}
                        aria-expanded={menuOpen}
                        aria-controls="mobile-menu"
                        className="btn btn-secondary btn-sm w-9 px-0 text-base lg:hidden pointer-coarse:min-w-11"
                    >
                        <span aria-hidden>{menuOpen ? '✕' : '☰'}</span>
                    </button>
                </div>
            </div>

            {/* Below lg the search pill gets its own full-width row. */}
            <SearchBar className="mt-3 lg:hidden" />

            {menuOpen && (
                <nav
                    id="mobile-menu"
                    aria-label="Main"
                    className="popover absolute inset-x-4 top-full z-30 mt-2 flex flex-col gap-2 p-4 lg:hidden"
                >
                    {links.map((l) => (
                        <NavLink key={l.to} to={l.to} end={l.end} onClick={closeMenu} className={menuLinkClass}>
                            {l.label}
                        </NavLink>
                    ))}
                    {isAuthenticated && (
                        <button type="button" onClick={handleLogout} className="btn btn-secondary w-full">
                            Logout
                        </button>
                    )}
                </nav>
            )}
        </header>
    );
}
