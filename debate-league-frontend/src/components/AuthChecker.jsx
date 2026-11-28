import { useEffect } from 'react';
import { useAuth } from '../contexts/AuthContext';

/**
 * Component to check authentication state and redirect if necessary
 */
const AuthChecker = ({ screen, setScreen, children }) => {
  const { isAuthenticated, loading } = useAuth();

  useEffect(() => {
    if (!loading) {
      // If not authenticated and not on login screen, redirect to login
      if (!isAuthenticated && screen !== 'login') {
        setScreen('login');
      }
      // If authenticated and on login screen, redirect to groups
      else if (isAuthenticated && screen === 'login') {
        setScreen('groups');
      }
    }
  }, [isAuthenticated, loading, screen, setScreen]);

  if (loading) {
    return (
      <div className="flex items-center justify-center h-screen bg-gray-100">
        <div className="text-center">
          <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-blue-500 mx-auto mb-4"></div>
          <p className="text-gray-600">Loading...</p>
        </div>
      </div>
    );
  }

  return children;
};

export default AuthChecker;
