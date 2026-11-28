import React from 'react';
import { BrowserRouter, Navigate, Route, Routes, useNavigate, useParams } from 'react-router';
import { QueryClientProvider } from '@tanstack/react-query';
import { queryClient } from './api/queries';
import ErrorBoundary from './components/ErrorBoundary';
import { ToastProvider } from './components/Toast';
import { AuthProvider } from './contexts/AuthContext';
import { SignalRProvider } from './contexts/SignalRContext';
import { LoginRoute, ProtectedRoute } from './components/AuthChecker';
import LoginScreen from './screens/LoginScreen';
import GroupsScreen from './screens/GroupsScreen';
import DebateRoomScreen from './screens/DebateRoomScreen';
import LeaderboardScreen from './screens/LeaderboardScreen';
import JoinScreen from './screens/JoinScreen';

// Thin adapters: the screens still take callbacks; the router supplies them.
function GroupsRoute() {
  const navigate = useNavigate();
  return (
    <GroupsScreen
      onSelectGroup={(groupId) => navigate(`/groups/${groupId}`)}
      onViewLeaderboard={(groupId) =>
        navigate(groupId ? `/groups/${groupId}/leaderboard` : '/leaderboard')
      }
    />
  );
}

function DebateRoute() {
  const groupId = Number(useParams().groupId);
  const navigate = useNavigate();
  if (!Number.isInteger(groupId)) return <Navigate to="/groups" replace />;
  return (
    <DebateRoomScreen
      groupId={groupId}
      onBack={() => navigate('/groups')}
      onViewLeaderboard={() => navigate(`/groups/${groupId}/leaderboard`)}
    />
  );
}

function LeaderboardRoute() {
  const { groupId } = useParams();
  const navigate = useNavigate();
  return (
    <LeaderboardScreen
      groupId={groupId ? Number(groupId) : null}
      onBack={() => navigate('/groups')}
    />
  );
}

export default function App() {
  return (
    <ErrorBoundary>
      <QueryClientProvider client={queryClient}>
        <BrowserRouter>
          <AuthProvider>
            <SignalRProvider>
              <ToastProvider>
                <Routes>
                  <Route
                    path="/login"
                    element={
                      <LoginRoute>
                        <LoginScreen />
                      </LoginRoute>
                    }
                  />
                  <Route element={<ProtectedRoute />}>
                    <Route path="/groups" element={<GroupsRoute />} />
                    <Route path="/groups/:groupId" element={<DebateRoute />} />
                    <Route path="/groups/:groupId/leaderboard" element={<LeaderboardRoute />} />
                    <Route path="/leaderboard" element={<LeaderboardRoute />} />
                    <Route path="/join/:code" element={<JoinScreen />} />
                  </Route>
                  <Route path="*" element={<Navigate to="/groups" replace />} />
                </Routes>
              </ToastProvider>
            </SignalRProvider>
          </AuthProvider>
        </BrowserRouter>
      </QueryClientProvider>
    </ErrorBoundary>
  );
}
