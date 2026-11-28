import { useEffect, useRef, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import api from '../services/api';

/** /join/:code: accepts an invitation code, then opens the groups page. */
const JoinScreen = () => {
  const { code } = useParams();
  const navigate = useNavigate();
  const [error, setError] = useState('');
  const started = useRef(false); // StrictMode runs effects twice; accept only once

  useEffect(() => {
    if (started.current) return;
    started.current = true;
    api
      .post(`/Invitation/${encodeURIComponent(code)}/accept`)
      .then(() => navigate('/groups', { replace: true }))
      .catch((err) => setError(err.response?.data?.message || 'Invalid or expired invitation code'));
  }, [code, navigate]);

  return (
    <div className="flex items-center justify-center h-screen bg-gray-100">
      <div className="text-center">
        {error ? (
          <>
            <p className="text-red-600 mb-4">{error}</p>
            <Link to="/groups" className="text-blue-600 underline">Go to my groups</Link>
          </>
        ) : (
          <p className="text-gray-600">Joining group...</p>
        )}
      </div>
    </div>
  );
};

export default JoinScreen;
