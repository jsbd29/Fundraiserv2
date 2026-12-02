import { useState, useEffect, type ReactNode } from 'react';
import { TOKEN_STORAGE_KEY, UNAUTHORIZED_EVENT } from '../api/client';
import type { AuthResponse } from '../types/api';
import { AuthContext, type AuthUser } from './useAuth';

function parseJwtUser(token: string): AuthUser | null {
    try {
        const payloadBase64 = token.split('.')[1];
        if (!payloadBase64) return null;

        // Decode Base64Url safely
        const base64 = payloadBase64.replace(/-/g, '+').replace(/_/g, '/');
        const jsonPayload = decodeURIComponent(
            atob(base64)
                .split('')
                .map((c) => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2))
                .join('')
        );

        const claims = JSON.parse(jsonPayload) as {
            sub?: string;
            email?: string;
            nickname?: string;
            exp?: number;
        };

        // Check if token is expired (exp is in seconds)
        if (claims.exp && claims.exp * 1000 < Date.now()) {
            return null;
        }

        if (!claims.sub || !claims.email || !claims.nickname) {
            return null;
        }

        return {
            id: claims.sub,
            email: claims.email,
            nickname: claims.nickname,
        };
    } catch {
        return null;
    }
}

interface AuthState {
    token: string | null;
    user: AuthUser | null;
}

// Runs ONCE on page load: read the saved token and decode it. If it's missing, malformed
// or expired, throw it away. Doing this in the useState initializer (instead of a useEffect
// that calls setState afterwards) avoids an extra render with a stale "logged in" state.
function loadInitialAuth(): AuthState {
    const saved = localStorage.getItem(TOKEN_STORAGE_KEY);
    if (!saved) return { token: null, user: null };

    const user = parseJwtUser(saved);
    if (!user) {
        localStorage.removeItem(TOKEN_STORAGE_KEY);
        return { token: null, user: null };
    }
    return { token: saved, user };
}

export function AuthProvider({ children }: { children: ReactNode }) {
    const [{ token, user }, setState] = useState<AuthState>(loadInitialAuth);

    // Token expired or was rejected mid-session (see client.ts) → log out.
    useEffect(() => {
        const handleUnauthorized = () => {
            localStorage.removeItem(TOKEN_STORAGE_KEY);
            setState({ token: null, user: null });
        };
        window.addEventListener(UNAUTHORIZED_EVENT, handleUnauthorized);
        return () => window.removeEventListener(UNAUTHORIZED_EVENT, handleUnauthorized);
    }, []);

    const setAuth = (auth: AuthResponse) => {
        localStorage.setItem(TOKEN_STORAGE_KEY, auth.token);
        setState({
            token: auth.token,
            user: {
                id: auth.user.id,
                email: auth.user.email,
                nickname: auth.user.nickname,
            },
        });
    };

    const logout = () => {
        localStorage.removeItem(TOKEN_STORAGE_KEY);
        setState({ token: null, user: null });
    };

    return (
        <AuthContext.Provider
            value={{
                user,
                token,
                isAuthenticated: !!user && !!token,
                setAuth,
                logout,
            }}
        >
            {children}
        </AuthContext.Provider>
    );
}
