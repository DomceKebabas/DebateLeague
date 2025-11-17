import React, { useState, useEffect } from 'react';
import { api } from '../services/api';

const AuthContext = React.createContext(null);

export const AuthProvider = ({ children }) => {
  const [user, setUser] = useState(null);
  const [token, setToken] = useState(() => {
    // Initialize from localStorage on load
    return localStorage.getItem('token');
  });
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const initAuth = async () => {
      const savedToken = localStorage.getItem('token');
      
      if (savedToken) {
        try {
          // Verify token is still valid by fetching user
          const userData = await api.auth.getCurrentUser();
          setUser(userData);
          setToken(savedToken);
        } catch (err) {
          // Token is invalid, clear it
          console.error('Token validation failed:', err);
          localStorage.removeItem('token');
          setToken(null);
          setUser(null);
        }
      }
      
      setLoading(false);
    };

    initAuth();
  }, []); // Only run on mount

  const login = async (email, password) => {
    try {
      const response = await api.auth.login(email, password);
      if (!response || !response.user || !response.token) {
        throw new Error('Invalid response from server');
      }
      setUser(response.user);
      setToken(response.token);
      localStorage.setItem('token', response.token);
      return response;
    } catch (err) {
      console.error('Login failed:', err);
      // Clear any stale auth data
      setUser(null);
      setToken(null);
      localStorage.removeItem('token');
      throw err; // Re-throw so caller can handle
    }
  };

  const register = async (username, email, password) => {
    try {
      const response = await api.auth.register(username, email, password);
      if (!response || !response.user || !response.token) {
        throw new Error('Invalid response from server');
      }
      setUser(response.user);
      setToken(response.token);
      localStorage.setItem('token', response.token);
      return response;
    } catch (err) {
      console.error('Registration failed:', err);
      // Clear any stale auth data
      setUser(null);
      setToken(null);
      localStorage.removeItem('token');
      throw err; // Re-throw so caller can handle
    }
  };

  const logout = () => {
    setUser(null);
    setToken(null);
    localStorage.removeItem('token');
  };

  return (
    <AuthContext.Provider value={{ user, token, login, register, logout, loading }}>
      {children}
    </AuthContext.Provider>
  );
};

export const useAuth = () => React.useContext(AuthContext);