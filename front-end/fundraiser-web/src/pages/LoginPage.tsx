import { useState } from 'react';
import { Navigate, useNavigate } from 'react-router-dom';
import { useMutation } from '@tanstack/react-query';
import { api, ApiError } from '../api/client';
import { useAuth } from '../context/useAuth';
import type { AuthResponse } from '../types/api';

type Mode = 'login' | 'register';

// One page with two tabs. Both endpoints return { token, user } (AuthResponse),
// so after either one succeeds we do the same thing: store the auth and go home.
export function LoginPage() {
    const { isAuthenticated, setAuth } = useAuth();
    const navigate = useNavigate();

    const [mode, setMode] = useState<Mode>('login');
    const [identifier, setIdentifier] = useState(''); // login: email OR nickname
    const [email, setEmail] = useState('');           // register only
    const [nickname, setNickname] = useState('');     // register only
    const [password, setPassword] = useState('');
    const [error, setError] = useState<string | null>(null);

    const authMutation = useMutation({
        mutationFn: (): Promise<AuthResponse> =>
            mode === 'login'
                ? api.login({ identifier, password })
                : api.register({ email, nickname, password }),
        onSuccess: (auth) => {
            setAuth(auth);
            navigate('/');
        },
        onError: (err) => {
            // 401 on login = wrong credentials. The API deliberately doesn't say WHICH
            // part was wrong (prevents discovering which accounts exist).
            if (err instanceof ApiError && err.status === 401) {
                setError('Invalid email/nickname or password.');
            } else {
                setError(err instanceof ApiError ? err.message : 'Something went wrong.');
            }
        },
    });

    // Already logged in? Nothing to do here.
    if (isAuthenticated) {
        return <Navigate to="/" replace />;
    }

    const switchMode = (next: Mode) => {
        setMode(next);
        setError(null);
    };

    const handleSubmit = (e: React.SubmitEvent<HTMLFormElement>) => {
        e.preventDefault();
        setError(null);
        authMutation.mutate();
    };

    const inputClass =
        'mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none';

    return (
        <div className="mx-auto max-w-md rounded-2xl border border-slate-200 bg-white p-8 shadow-sm">
            {/* Tabs */}
            <div className="mb-6 grid grid-cols-2 rounded-lg bg-slate-100 p-1 text-sm font-semibold">
                {(['login', 'register'] as const).map((m) => (
                    <button
                        key={m}
                        type="button"
                        onClick={() => switchMode(m)}
                        className={`rounded-md py-2 ${mode === m ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-500'}`}
                    >
                        {m === 'login' ? 'Log in' : 'Sign up'}
                    </button>
                ))}
            </div>

            {error && (
                <div className="mb-4 rounded-lg bg-red-50 p-3 text-sm font-medium text-red-700">{error}</div>
            )}

            <form onSubmit={handleSubmit} className="space-y-4">
                {mode === 'login' ? (
                    <div>
                        <label className="block text-sm font-medium text-slate-700">Email or nickname</label>
                        <input
                            type="text"
                            required
                            maxLength={254}
                            autoComplete="username"
                            value={identifier}
                            onChange={(e) => setIdentifier(e.target.value)}
                            className={inputClass}
                        />
                    </div>
                ) : (
                    <>
                        <div>
                            <label className="block text-sm font-medium text-slate-700">Email</label>
                            <input
                                type="email"
                                required
                                maxLength={254}
                                autoComplete="email"
                                value={email}
                                onChange={(e) => setEmail(e.target.value)}
                                className={inputClass}
                            />
                        </div>
                        <div>
                            <label className="block text-sm font-medium text-slate-700">Nickname</label>
                            {/* Same rules as RegisterRequest.cs: 3–20 chars, letters/digits/underscore */}
                            <input
                                type="text"
                                required
                                minLength={3}
                                maxLength={20}
                                pattern="[a-zA-Z0-9_]+"
                                title="Letters, numbers and underscore only"
                                autoComplete="nickname"
                                value={nickname}
                                onChange={(e) => setNickname(e.target.value)}
                                className={inputClass}
                            />
                        </div>
                    </>
                )}

                <div>
                    <label className="block text-sm font-medium text-slate-700">Password</label>
                    <input
                        type="password"
                        required
                        minLength={mode === 'register' ? 8 : undefined}
                        maxLength={128}
                        autoComplete={mode === 'login' ? 'current-password' : 'new-password'}
                        value={password}
                        onChange={(e) => setPassword(e.target.value)}
                        className={inputClass}
                    />
                </div>

                <button
                    type="submit"
                    disabled={authMutation.isPending}
                    className="w-full rounded-lg bg-emerald-600 py-2.5 text-sm font-semibold text-white hover:bg-emerald-700 disabled:opacity-50"
                >
                    {authMutation.isPending
                        ? 'Please wait...'
                        : mode === 'login'
                            ? 'Log in'
                            : 'Create account'}
                </button>
            </form>
        </div>
    );
}
