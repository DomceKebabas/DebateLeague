import React, { createContext, useContext, useState, useEffect } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import api from '../services/api';

const AuthContext = createContext(null);

export const useAuth = () => {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  return context;
};

export const AuthProvider = ({ children }) => {
  const queryClient = useQueryClient();
  const [user, setUser] = useState(null);
  const [token, setToken] = useState(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    // Use sessionStorage instead of localStorage for tab-specific sessions
    const storedToken = sessionStorage.getItem('token');
    const storedUser = sessionStorage.getItem('user');

    if (storedToken && storedUser) {
      setToken(storedToken);
      setUser(JSON.parse(storedUser));
    }
    setLoading(false);
  }, []);

  // api.js renews the access token (using the refresh cookie) when it expires.
  useEffect(() => {
    const onRefreshed = (event) => setToken(event.detail);
    window.addEventListener('auth:token-refreshed', onRefreshed);
    return () => window.removeEventListener('auth:token-refreshed', onRefreshed);
  }, []);

  useEffect(() => {
    const onSignedOut = () => {
      queryClient.clear();
      setToken(null);
      setUser(null);
    };
    window.addEventListener('auth:signed-out', onSignedOut);
    return () => window.removeEventListener('auth:signed-out', onSignedOut);
  }, [queryClient]);

  const login = async (email, password) => {
    try {
      const response = await api.post('/Auth/login', { email, password });
      const { token: newToken, user: newUser } = response.data;

      // Store in sessionStorage (tab-specific)
      sessionStorage.setItem('token', newToken);
      sessionStorage.setItem('user', JSON.stringify(newUser));

      queryClient.clear();
      setToken(newToken);
      setUser(newUser);

      return { success: true };
    } catch (error) {
      return {
        success: false,
        error: error.response?.data?.message || 'Login failed',
      };
    }
  };

  const register = async (username, email, password) => {
    try {
      const response = await api.post('/Auth/register', {
        username,
        email,
        password,
      });
      const { token: newToken, user: newUser } = response.data;

      // Store in sessionStorage (tab-specific)
      sessionStorage.setItem('token', newToken);
      sessionStorage.setItem('user', JSON.stringify(newUser));

      queryClient.clear();
      setToken(newToken);
      setUser(newUser);

      return { success: true };
    } catch (error) {
      return {
        success: false,
        error: error.response?.data?.message || 'Registration failed',
      };
    }
  };

  const logout = () => {
    // Ends the session on the server too (best effort).
    if (user?.id) {
      api.post('/Auth/logout', { userId: user.id }).catch(() => {});
    }
    sessionStorage.removeItem('token');
    sessionStorage.removeItem('user');
    queryClient.clear();
    setToken(null);
    setUser(null);
  };

  const value = {
    user,
    token,
    loading,
    login,
    register,
    logout,
    isAuthenticated: !!token,
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
};