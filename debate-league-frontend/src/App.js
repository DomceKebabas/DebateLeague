import React, { useState } from 'react';
import { AuthProvider } from './contexts/AuthContext';
import AuthChecker from './components/AuthChecker';
import LoginScreen from './screens/LoginScreen';
import GroupsScreen from './screens/GroupsScreen';
import DebateRoomScreen from './screens/DebateRoomScreen';

export default function App() {
  const [screen, setScreen] = useState('login');
  const [selectedGroupId, setSelectedGroupId] = useState(null);

  return (
    <AuthProvider>
      <AuthChecker screen={screen} setScreen={setScreen}>
        {screen === 'login' && <LoginScreen onNavigate={setScreen} />}
        {screen === 'groups' && (
          <GroupsScreen
            onNavigate={setScreen}
            onSelectGroup={(id) => {
              setSelectedGroupId(id);
              setScreen('debate');
            }}
          />
        )}
        {screen === 'debate' && selectedGroupId && (
          <DebateRoomScreen
            groupId={selectedGroupId}
            onBack={() => setScreen('groups')}
          />
        )}
      </AuthChecker>
    </AuthProvider>
  );
}