import React, { useState } from 'react';
import { AuthProvider } from './contexts/AuthContext';
import { SignalRProvider } from './contexts/SignalRContext';
import AuthChecker from './components/AuthChecker';
import LoginScreen from './screens/LoginScreen';
import GroupsScreen from './screens/GroupsScreen';
import DebateRoomScreen from './screens/DebateRoomScreen';
import LeaderboardScreen from './screens/LeaderboardScreen';

export default function App() {
  const [screen, setScreen] = useState('login');
  const [selectedGroupId, setSelectedGroupId] = useState(null);

  const navigateToDebate = (groupId) => {
    setSelectedGroupId(groupId);
    setScreen('debate');
  };

  const navigateToLeaderboard = (groupId = null) => {
    setSelectedGroupId(groupId);
    setScreen('leaderboard');
  };

  const navigateToGroups = () => {
    setSelectedGroupId(null);
    setScreen('groups');
  };

  return (
    <AuthProvider>
      <SignalRProvider>
        <AuthChecker screen={screen} setScreen={setScreen}>
          {screen === 'login' && (
            <LoginScreen onNavigate={setScreen} />
          )}

          {screen === 'groups' && (
            <GroupsScreen
              onNavigate={setScreen}
              onSelectGroup={navigateToDebate}
              onViewLeaderboard={navigateToLeaderboard}
            />
          )}

          {screen === 'debate' && selectedGroupId && (
            <DebateRoomScreen
              groupId={selectedGroupId}
              onBack={navigateToGroups}
              onViewLeaderboard={() => navigateToLeaderboard(selectedGroupId)}
            />
          )}

          {screen === 'leaderboard' && (
            <LeaderboardScreen
              groupId={selectedGroupId}
              onBack={navigateToGroups}
            />
          )}
        </AuthChecker>
      </SignalRProvider>
    </AuthProvider>
  );
}