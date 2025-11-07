import { useEffect } from 'react';
import { useAuth } from '../contexts/AuthContext';

export default function AuthChecker({ screen, setScreen, children }) {
  const { user, loading } = useAuth();

  useEffect(() => {
    if (!loading && !user && screen !== 'login') {
      setScreen('login');
    }
  }, [user, loading, screen, setScreen]);

  if (loading) {
    return (
      <div className="min-h-screen bg-gray-50 flex items-center justify-center">
        <div className="text-center">
          <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-purple-600 mx-auto"></div>
          <p className="mt-4 text-gray-600">Loading...</p>
        </div>
      </div>
    );
  }

  return children;
}
