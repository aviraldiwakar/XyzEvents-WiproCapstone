import { createContext, useContext, useState } from 'react';
import api from '../api/client';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
    const [user, setUser] = useState(() => {
        const saved = localStorage.getItem('user');
        return saved ? JSON.parse(saved) : null;
    });

    const saveAuth = (data) => {
        const userData = {
            userId: data.userId,
            fullName: data.fullName,
            email: data.email,
            roles: data.roles || [],
        };
        localStorage.setItem('token', data.token);
        localStorage.setItem('user', JSON.stringify(userData));
        setUser(userData);
        return userData;
    };

    const login = async (email, password) => {
        const { data } = await api.post('/auth/login', { email, password });
        return saveAuth(data);
    };

    const register = async (fullName, email, password) => {
        const { data } = await api.post('/auth/register', { fullName, email, password });
        return saveAuth(data);
    };

    const logout = () => {
        localStorage.removeItem('token');
        localStorage.removeItem('user');
        setUser(null);
    };

    const hasRole = (...roles) => {
        if (!user?.roles) return false;
        return roles.some((role) => user.roles.includes(role));
    };

    return (
        <AuthContext.Provider value={{ user, login, register, logout, hasRole }}>
            {children}
        </AuthContext.Provider>
    );
}

export const useAuth = () => useContext(AuthContext);