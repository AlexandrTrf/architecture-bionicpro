import { useState, useEffect } from 'react';

const AUTH_API_URL =
    process.env.REACT_APP_AUTH_APP_URL || 'http://localhost:8000';

interface AuthState {
    authenticated: boolean;
    loading: boolean;
}

export function useAuth(): AuthState & {
    login: () => void;
    logout: () => void;
} {
    const [state, setState] = useState<AuthState>({
        authenticated: false,
        loading: true,
    });

    useEffect(() => {
        fetch(`${AUTH_API_URL}/api/auth/me`, {
            credentials: 'include',
        })
            .then((res) => {
                setState({
                    authenticated: res.ok,
                    loading: false,
                });
            })
            .catch(() => {
                setState({
                    authenticated: false,
                    loading: false,
                });
            });
    }, []);

    const login = () => {
        // ❗ OIDC login = browser navigation
        window.location.href = `${AUTH_API_URL}/api/auth/login`;
    };

    const logout = () => {
        // logout тоже navigation
        window.location.href = `${AUTH_API_URL}/api/auth/logout`;
    };

    return {
        ...state,
        login,
        logout,
    };
}
