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
        <header className="border-b border-slate-200 bg-white">
            <div className="mx-auto flex max-w-5xl items-center justify-between px-4 py-4">
                <Link to="/" className="text-xl font-bold tracking-tight text-emerald-600">
                    Fundraiser
                </Link>

                <nav className="flex items-center gap-4">
                    <Link
                        to="/"
                        className="text-sm font-medium text-slate-600 hover:text-slate-900"
                    >
                        Explore
                    </Link>

                    {isAuthenticated ? (
                        <>
                            <Link
                                to="/campaigns/new"
                                className="rounded-lg bg-emerald-600 px-3.5 py-2 text-sm font-semibold text-white hover:bg-emerald-700"
                            >
                                + Start a Campaign
                            </Link>
                            <span className="text-sm font-medium text-slate-700">
                                Hi, <span className="font-semibold">{user?.nickname}</span>
                            </span>
                            <button
                                onClick={handleLogout}
                                className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm font-medium text-slate-700 hover:bg-slate-50"
                            >
                                Log out
                            </button>
                        </>
                    ) : (
                        <Link
                            to="/login"
                            className="rounded-lg bg-slate-900 px-4 py-2 text-sm font-semibold text-white hover:bg-slate-800"
                        >
                            Log in / Sign up
                        </Link>
                    )}
                </nav>
            </div>
        </header>
    );
}
