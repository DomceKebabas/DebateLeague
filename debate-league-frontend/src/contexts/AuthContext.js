import React, { useState, useEffect } from 'react';
import { api } from '../services/api';

const AuthContext = React.createContext(null);

export const AuthProvider = ({ children }) => {
  const [user, setUser] = useState(null);
  const [token, setToken] = useState(() => {
    if (typeof window !== 'undefined') {
      return localStorage.getItem('token');
    }
    return null;
  });
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    if (token) {
      api.auth.getCurrentUser(token)
        .then(setUser)
        .catch(() => {
          if (typeof window !== 'undefined') {
            localStorage.removeItem('token');
          }
          setToken(null);
        })
        .finally(() => setLoading(false));
    } else {
      setLoading(false);
    }
  }, [token]);

  const login = async (email, password) => {
    const { user, token } = await api.auth.login(email, password);
    setUser(user);
    setToken(token);
    if (typeof window !== 'undefined') {
      localStorage.setItem('token', token);
    }
  };

  const register = async (username, email, password) => {
    const { user, token } = await api.auth.register(username, email, password);
    setUser(user);
    setToken(token);
    if (typeof window !== 'undefined') {
      localStorage.setItem('token', token);
    }
  };

  const logout = () => {
    setUser(null);
    setToken(null);
    if (typeof window !== 'undefined') {
      localStorage.removeItem('token');
    }
  };

  return (
    <AuthContext.Provider value={{ user, token, login, register, logout, loading }}>
      {children}
    </AuthContext.Provider>
  );
};

export const useAuth = () => React.useContext(AuthContext);
