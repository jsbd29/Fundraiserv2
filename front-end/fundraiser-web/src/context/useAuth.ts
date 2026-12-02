import { createContext, useContext } from 'react';
import type { AuthResponse } from '../types/api';

// Kept in a separate .ts file from <AuthProvider>: Vite's fast refresh (hot reload)
// only works when a .tsx file exports nothing but components.

export interface AuthUser {
    id: string;
    email: string;
    nickname: string;
}

export interface AuthContextType {
    user: AuthUser | null;
    token: string | null;
    isAuthenticated: boolean;
    setAuth: (auth: AuthResponse) => void;
    logout: () => void;
}

export const AuthContext = createContext<AuthContextType | undefined>(undefined);

export function useAuth() {
    const context = useContext(AuthContext);
    if (!context) {
        throw new Error('useAuth must be used within an AuthProvider');
    }
    return context;
}
