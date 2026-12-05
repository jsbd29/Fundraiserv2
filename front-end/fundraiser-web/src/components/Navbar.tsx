import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/useAuth';

export function Navbar() {
    const { user, isAuthenticated, logout } = useAuth();
    const navigate = useNavigate();

    const handleLogout = () => {
        logout();
        navigate('/');
    };

    return (
        // "sticky top-4" keeps the bar floating at the top while you scroll. Because it is
        // glass (see the `glass` utility in index.css), the page content blurs behind it.
        <header className="sticky top-4 z-20 mx-auto max-w-5xl px-4 pt-6">
            <div className="glass flex items-center justify-between rounded-full px-5 py-3">
                <Link to="/" className="flex items-center gap-2 text-lg font-bold tracking-tight text-steel-600">
                    {/* Small pink → lavender "logo" bubble */}
                    <span className="grid h-8 w-8 place-items-center rounded-full bg-linear-to-br from-blush-400 to-lavender-500 text-sm text-white shadow-glass-sm">
                        F
                    </span>
                    Fundraiser
                </Link>

                <nav className="flex items-center gap-3">
                    <Link to="/" className="text-sm font-medium text-ink-muted hover:text-ink">
                        Explore
                    </Link>

                    {isAuthenticated ? (
                        <>
                            <Link to="/campaigns/new" className="btn btn-primary btn-sm">
                                + Start a Campaign
                            </Link>
                            <span className="hidden text-sm text-ink-muted sm:inline">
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
            </div>
        </header>
    );
}
