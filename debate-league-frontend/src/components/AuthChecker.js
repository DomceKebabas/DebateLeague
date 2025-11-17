import { useEffect } from 'react';
import { useAuth } from '../contexts/AuthContext';

export default function AuthChecker({ screen, setScreen, children }) {
  const { isAuthenticated, loading } = useAuth();

  useEffect(() => {
    if (!loading) {
      if (!isAuthenticated && screen !== 'login') {
        setScreen('login');
      } else if (isAuthenticated && screen === 'login') {
        setScreen('groups');
      }
    }
  }, [isAuthenticated, loading, screen, setScreen]);

  if (loading) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-gray-50">
        <div className="text-center">
          <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-green-500 mx-auto"></div>
          <p className="mt-4 text-gray-600">Kraunama...</p>
        </div>
      </div>
    );
  }

  return children;
}
