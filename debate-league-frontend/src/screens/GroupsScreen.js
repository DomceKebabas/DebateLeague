import { useState, useEffect } from 'react';
import { useAuth } from '../contexts/AuthContext';
import { groupService, invitationService, debateService } from '../services/api';
import Card from '../components/Card';
import Button from '../components/Button';
import Modal from '../components/Modal';
import Input from '../components/Input';
import Avatar from '../components/Avatar';
import Loader from '../components/Loader';
import { Users, Plus, LogOut, Crown, Link as LinkIcon, UserPlus, Trophy } from 'lucide-react';
import { copyToClipboard, generateInviteLink, getErrorMessage } from '../utils/helpers';

export default function GroupsScreen({ onNavigate, onSelectGroup, onViewLeaderboard }) {
  const { user, logout } = useAuth();
  const [groups, setGroups] = useState([]);
  const [loading, setLoading] = useState(true);

  // Modals
  const [showCreateModal, setShowCreateModal] = useState(false);
  const [showInviteModal, setShowInviteModal] = useState(false);
  const [showJoinModal, setShowJoinModal] = useState(false);
  const [showDebateModal, setShowDebateModal] = useState(false);
  const [selectedGroup, setSelectedGroup] = useState(null);

  // Form states
  const [groupName, setGroupName] = useState('');
  const [groupDescription, setGroupDescription] = useState('');
  const [inviteUsername, setInviteUsername] = useState('');
  const [inviteCode, setInviteCode] = useState('');
  const [inviteLink, setInviteLink] = useState('');
  const [debateTopic, setDebateTopic] = useState('');

  useEffect(() => {
    loadGroups();
  }, []);

  const loadGroups = async () => {
    try {
      setLoading(true);
      const data = await groupService.getAllGroups();
      // Filter groups where user is a member or owner
      const userGroups = data.filter(group =>
        group.ownerId === user.id ||
        group.members?.some(member => member.userId === user.id)
      );
      setGroups(userGroups);
    } catch (err) {
      console.error('Failed to load groups:', err);
    } finally {
      setLoading(false);
    }
  };

  const handleCreateGroup = async () => {
    try {
      const newGroup = await groupService.createGroup({
        name: groupName,
        description: groupDescription,
        ownerId: user.id
      });
      setGroups([...groups, newGroup]);
      setShowCreateModal(false);
      setGroupName('');
      setGroupDescription('');
    } catch (err) {
      alert(getErrorMessage(err));
    }
  };

  const handleGenerateInviteLink = async (group) => {
    try {
      const invitation = await invitationService.createInvitation(group.id);
      const link = generateInviteLink(invitation.code);
      setInviteLink(link);
      setInviteCode(invitation.code);
      setSelectedGroup(group);
      setShowInviteModal(true);
    } catch (err) {
      alert(getErrorMessage(err));
    }
  };

  const handleCopyInviteLink = async () => {
    const success = await copyToClipboard(inviteLink);
    if (success) {
      alert('Nuoroda nukopijuota!');
    }
  };

  const handleInviteByUsername = async () => {
    try {
      await invitationService.inviteByUsername(selectedGroup.id, inviteUsername);
      alert('Pakvietimas išsiųstas!');
      setInviteUsername('');
    } catch (err) {
      alert(getErrorMessage(err));
    }
  };

  const handleJoinByCode = async () => {
    try {
      await invitationService.acceptInvitation(inviteCode);
      await loadGroups();
      setShowJoinModal(false);
      setInviteCode('');
      alert('Sėkmingai prisijungėte prie grupės!');
    } catch (err) {
      alert(getErrorMessage(err));
    }
  };

  const handleLeaveGroup = async (groupId) => {
    if (!window.confirm('Ar tikrai norite išeiti iš šios grupės?')) return;

    try {
      await groupService.leaveGroup(groupId);
      setGroups(groups.filter(g => g.id !== groupId));
    } catch (err) {
      alert(getErrorMessage(err));
    }
  };

  const handleCreateDebate = async () => {
    if (!debateTopic.trim()) {
      alert('Įveskite debato temą');
      return;
    }

    try {
      const now = new Date();
      const endDate = new Date(now.getTime() + 24 * 60 * 60 * 1000); // 24 hours from now

      await debateService.createDebate({
        topic: debateTopic,
        startDate: now.toISOString(),
        endDate: endDate.toISOString(),
        groupId: selectedGroup.id.toString()
      });

      setShowDebateModal(false);
      setDebateTopic('');
      alert('Debatas sukurtas sėkmingai! Nariai dabar gali balsuoti.');

      // Navigate to debate room
      onSelectGroup(selectedGroup.id);
    } catch (err) {
      alert(getErrorMessage(err));
    }
  };

  if (loading) {
    return (
      <div className="min-h-screen bg-gray-50 flex items-center justify-center">
        <Loader text="Kraunamos grupės..." />
      </div>
    );
  }

  return (
    <div className="min-h-screen bg-gradient-to-br from-green-50 to-yellow-50">
      {/* Header */}
      <div className="bg-white shadow">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-4">
          <div className="flex items-center justify-between">
            <div className="flex items-center space-x-4">
              <Avatar name={user?.username || user?.email} size="lg" />
              <div>
                <h1 className="text-2xl font-bold text-gray-900">
                  Sveiki, {user?.firstName || user?.username}!
                </h1>
                <p className="text-gray-600">Pasirinkite grupę arba sukurkite naują</p>
              </div>
            </div>
            <div className="flex items-center space-x-3">
              <Button
                variant="outline"
                size="sm"
                onClick={() => onViewLeaderboard(null)}
              >
                <Trophy size={16} className="mr-1" />
                Globalus Reitingas
              </Button>
              <Button variant="ghost" size="sm" onClick={logout}>
                <LogOut size={16} className="mr-1" />
                Atsijungti
              </Button>
            </div>
          </div>
        </div>
      </div>

      {/* Content */}
      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
        {/* Action Buttons */}
        <div className="flex space-x-4 mb-8">
          <Button onClick={() => setShowCreateModal(true)}>
            <Plus size={20} className="mr-2" />
            Sukurti grupę
          </Button>
          <Button variant="secondary" onClick={() => setShowJoinModal(true)}>
            <UserPlus size={20} className="mr-2" />
            Prisijungti su kodu
          </Button>
        </div>

        {/* Groups Grid */}
        {groups.length === 0 ? (
          <Card className="p-12 text-center">
            <Users size={48} className="mx-auto text-gray-400 mb-4" />
            <h3 className="text-xl font-semibold text-gray-700 mb-2">
              Neturite grupių
            </h3>
            <p className="text-gray-600 mb-6">
              Sukurkite naują grupę arba prisijunkite prie esamos
            </p>
          </Card>
        ) : (
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
            {groups.map((group) => (
              <Card key={group.id} className="p-6 hover:scale-105 transition-transform">
                <div className="flex items-start justify-between mb-4">
                  <div className="flex items-center space-x-3">
                    <div className="w-12 h-12 bg-green-500 rounded-lg flex items-center justify-center">
                      <Users className="text-white" size={24} />
                    </div>
                    <div>
                      <h3 className="text-lg font-semibold text-gray-900 flex items-center">
                        {group.name}
                        {group.ownerId === user?.id && (
                          <Crown size={16} className="ml-2 text-yellow-500" />
                        )}
                      </h3>
                      <p className="text-sm text-gray-600">
                        {group.members?.length || 0} nariai
                      </p>
                    </div>
                  </div>
                </div>

                <p className="text-gray-700 mb-4 line-clamp-2">
                  {group.description || 'Nėra aprašymo'}
                </p>

                <div className="space-y-2">
                  <Button
                    size="sm"
                    className="w-full"
                    onClick={() => onSelectGroup(group.id)}
                  >
                    Atidaryti
                  </Button>

                  <div className="flex space-x-2">
                    {group.ownerId === user?.id && (
                      <>
                        <Button
                          size="sm"
                          variant="secondary"
                          className="flex-1"
                          onClick={() => {
                            setSelectedGroup(group);
                            setShowDebateModal(true);
                          }}
                        >
                          Naujas debatas
                        </Button>
                        <Button
                          size="sm"
                          variant="outline"
                          onClick={() => handleGenerateInviteLink(group)}
                        >
                          <LinkIcon size={16} />
                        </Button>
                      </>
                    )}

                    {group.ownerId !== user?.id && (
                      <Button
                        size="sm"
                        variant="danger"
                        className="w-full"
                        onClick={() => handleLeaveGroup(group.id)}
                      >
                        Išeiti
                      </Button>
                    )}
                  </div>
                </div>
              </Card>
            ))}
          </div>
        )}
      </div>

      {/* Create Group Modal */}
      <Modal
        isOpen={showCreateModal}
        onClose={() => setShowCreateModal(false)}
        title="Sukurti naują grupę"
      >
        <Input
          label="Grupės pavadinimas"
          value={groupName}
          onChange={(e) => setGroupName(e.target.value)}
          placeholder="Mano debatų grupė"
          required
        />
        <Input
          label="Aprašymas"
          value={groupDescription}
          onChange={(e) => setGroupDescription(e.target.value)}
          placeholder="Trumpas grupės aprašymas..."
        />
        <div className="flex justify-end space-x-3 mt-6">
          <Button variant="ghost" onClick={() => setShowCreateModal(false)}>
            Atšaukti
          </Button>
          <Button onClick={handleCreateGroup} disabled={!groupName}>
            Sukurti
          </Button>
        </div>
      </Modal>

      {/* Invite Modal */}
      <Modal
        isOpen={showInviteModal}
        onClose={() => setShowInviteModal(false)}
        title="Pakviesti narius"
      >
        <div className="space-y-6">
          <div>
            <label className="block text-sm font-medium text-gray-700 mb-2">
              Pakvietimo nuoroda
            </label>
            <div className="flex space-x-2">
              <input
                type="text"
                value={inviteLink}
                readOnly
                className="flex-1 px-4 py-2 border border-gray-300 rounded-lg bg-gray-50"
              />
              <Button onClick={handleCopyInviteLink}>
                Kopijuoti
              </Button>
            </div>
          </div>

          <div className="border-t pt-6">
            <label className="block text-sm font-medium text-gray-700 mb-2">
              Arba pakvieskite pagal vartotojo vardą
            </label>
            <div className="flex space-x-2">
              <Input
                value={inviteUsername}
                onChange={(e) => setInviteUsername(e.target.value)}
                placeholder="username"
                className="flex-1 mb-0"
              />
              <Button onClick={handleInviteByUsername} disabled={!inviteUsername}>
                Siųsti
              </Button>
            </div>
          </div>
        </div>
      </Modal>

      {/* Join by Code Modal */}
      <Modal
        isOpen={showJoinModal}
        onClose={() => setShowJoinModal(false)}
        title="Prisijungti prie grupės"
      >
        <Input
          label="Pakvietimo kodas"
          value={inviteCode}
          onChange={(e) => setInviteCode(e.target.value)}
          placeholder="Įveskite pakvietimo kodą"
          required
        />
        <div className="flex justify-end space-x-3 mt-6">
          <Button variant="ghost" onClick={() => setShowJoinModal(false)}>
            Atšaukti
          </Button>
          <Button onClick={handleJoinByCode} disabled={!inviteCode}>
            Prisijungti
          </Button>
        </div>
      </Modal>

      {/* Create Debate Modal */}
      <Modal
        isOpen={showDebateModal}
        onClose={() => {
          setShowDebateModal(false);
          setDebateTopic('');
        }}
        title="Sukurti naują debatą"
      >
        <div className="space-y-4">
          <p className="text-gray-600">
            Sukurkite naują debato temą grupei <strong>{selectedGroup?.name}</strong>
          </p>
          <Input
            label="Debato tema / Klausimas"
            value={debateTopic}
            onChange={(e) => setDebateTopic(e.target.value)}
            placeholder="Pvz: Ar dirbtinis intelektas yra pavojingas žmonijai?"
            required
          />
          <div className="bg-yellow-50 border border-yellow-200 rounded-lg p-4">
            <p className="text-sm text-gray-700">
              <strong>Pastaba:</strong> Debatas truks 24 valandas. Nariai pirmiausia balsuos už arba prieš poziciją,
              tada bus suformuotos komandos ir prasidės debatai.
            </p>
          </div>
        </div>
        <div className="flex justify-end space-x-3 mt-6">
          <Button
            variant="ghost"
            onClick={() => {
              setShowDebateModal(false);
              setDebateTopic('');
            }}
          >
            Atšaukti
          </Button>
          <Button onClick={handleCreateDebate} disabled={!debateTopic.trim()}>
            Sukurti debatą
          </Button>
        </div>
      </Modal>
    </div>
  );
}
