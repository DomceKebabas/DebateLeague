import axios from 'axios';

const API_BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:5024/api';

const api = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
  // The refresh token lives in an httpOnly cookie that the browser sends to /Auth/refresh.
  withCredentials: true,
});

// Request interceptor to add JWT token
api.interceptors.request.use(
  (config) => {
    // Use sessionStorage instead of localStorage
    const token = sessionStorage.getItem('token');
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => {
    return Promise.reject(error);
  }
);

// Access tokens last about an hour. When one expires, ask for a new one using the refresh cookie.
// Several requests failing at once share one refresh call.
let refreshPromise = null;

const refreshAccessToken = () => {
  const storedUser = sessionStorage.getItem('user');
  if (!storedUser) {
    return Promise.reject(new Error('Not signed in'));
  }

  if (!refreshPromise) {
    const { id } = JSON.parse(storedUser);
    refreshPromise = axios
      .post(`${API_BASE_URL}/Auth/refresh`, { userId: id }, { withCredentials: true })
      .then((response) => {
        const newToken = response.data.token;
        sessionStorage.setItem('token', newToken);
        // Lets AuthContext (and through it the SignalR connection) pick up the new token.
        window.dispatchEvent(new CustomEvent('auth:token-refreshed', { detail: newToken }));
        return newToken;
      })
      .finally(() => {
        refreshPromise = null;
      });
  }
  return refreshPromise;
};

const signOutLocally = () => {
  sessionStorage.removeItem('token');
  sessionStorage.removeItem('user');
  // AuthProvider clears its state and the router sends the user to /login (no page reload).
  window.dispatchEvent(new Event('auth:signed-out'));
};

// Response interceptor to handle 401 errors
api.interceptors.response.use(
  (response) => response,
  async (error) => {
    const original = error.config;
    const isAuthCall = original?.url?.includes('/Auth/');

    if (error.response?.status === 401 && original && !isAuthCall) {
      if (!original._retried) {
        original._retried = true;
        try {
          const newToken = await refreshAccessToken();
          original.headers.Authorization = `Bearer ${newToken}`;
          return api(original);
        } catch (refreshError) {
          // The session is over (expired or revoked): fall through to sign out.
        }
      }
      signOutLocally();
    }
    return Promise.reject(error);
  }
);

export default api;
