import { useState, type FormEvent } from 'react';
import { useLocation, useNavigate, useSearchParams } from 'react-router-dom';
import searchIcon from '../assets/icon-search.svg';

// The grey search pill from the Figma header ("Fundraising name, @name, #tags...").
// Submitting goes to /browse?search=<text>, so a search result is a normal URL that can
// be bookmarked, shared or opened again with the Back button.
export function SearchBar({ className = '' }: { className?: string }) {
    const navigate = useNavigate();
    const location = useLocation();
    const [params] = useSearchParams();

    // On /browse, start from the current search so the box shows what the list is filtered by.
    const current = location.pathname === '/browse' ? (params.get('search') ?? '') : '';
    const [text, setText] = useState(current);

    // Keep the box in sync when the URL changes (Back button, "Clear search" link...).
    // This is React's "adjust state while rendering" pattern: cheaper than a useEffect,
    // and it can't show one frame of the old value first.
    const [lastCurrent, setLastCurrent] = useState(current);
    if (current !== lastCurrent) {
        setLastCurrent(current);
        setText(current);
    }

    const handleSubmit = (e: FormEvent) => {
        e.preventDefault();
        const q = text.trim();
        navigate(q ? `/browse?search=${encodeURIComponent(q)}` : '/browse');
    };

    return (
        // role="search" lets screen-reader users jump straight to the search box.
        <form role="search" onSubmit={handleSubmit} className={`relative ${className}`}>
            {/* A visible placeholder is not a label: screen readers need a real one. */}
            <label htmlFor="site-search" className="sr-only">
                Search fundraisers
            </label>
            <input
                id="site-search"
                type="search"
                value={text}
                onChange={(e) => setText(e.target.value)}
                placeholder="Fundraising name, @name, #tags..."
                className="h-12 w-full rounded-sheet bg-field pl-6 pr-14 text-base text-ink placeholder:text-field-ink focus:shadow-glow focus:outline-none"
            />
            <button
                type="submit"
                aria-label="Search"
                className="absolute inset-y-0 right-2 grid w-11 place-items-center rounded-full focus-visible:shadow-glow focus-visible:outline-none"
            >
                {/* Figma's magnifier is drawn in black: invert it in dark mode so it stays visible. */}
                <img src={searchIcon} alt="" width={26} height={26} className="dark:invert" />
            </button>
        </form>
    );
}
