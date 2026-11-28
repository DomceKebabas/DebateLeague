import { useState } from 'react';
import type { FormEvent } from 'react';
import { Users } from 'lucide-react';
import { useToast } from '../Toast';
import { errorMessage, useCreateDebate } from '../../api/queries';

interface Props {
  groupId: number;
  isOwner: boolean;
}

export default function NoActiveDebate({ groupId, isOwner }: Props) {
  const [showForm, setShowForm] = useState(false);
  const [topic, setTopic] = useState('');
  const createDebate = useCreateDebate(groupId);
  const toast = useToast();

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!topic.trim()) return;
    try {
      await createDebate.mutateAsync(topic.trim());
      setTopic('');
      setShowForm(false);
    } catch (error) {
      console.error('Failed to create debate:', error);
      toast.error(errorMessage(error, 'Failed to create debate'));
    }
  };

  return (
    <div className="bg-white shadow-md rounded-lg p-8 text-center">
      <Users className="mx-auto mb-4 text-gray-400" size={64} />
      <h2 className="text-2xl font-bold text-gray-800 mb-2">No Active Debate</h2>
      {!isOwner ? (
        <p className="text-gray-600">Waiting for the group owner to start a debate.</p>
      ) : showForm ? (
        <form onSubmit={handleSubmit} className="max-w-md mx-auto">
          <input
            type="text"
            value={topic}
            onChange={(e) => setTopic(e.target.value)}
            placeholder="Enter debate topic..."
            aria-label="Debate topic"
            className="w-full px-4 py-2 border border-gray-300 rounded-lg mb-4 focus:ring-2 focus:ring-blue-500"
            autoFocus
          />
          <div className="flex gap-2">
            <button
              type="submit"
              disabled={createDebate.isPending}
              className="flex-1 bg-blue-500 text-white py-2 px-4 rounded-lg hover:bg-blue-600 transition disabled:bg-gray-400"
            >
              Create Debate
            </button>
            <button
              type="button"
              onClick={() => setShowForm(false)}
              className="px-4 py-2 bg-gray-300 text-gray-700 rounded-lg hover:bg-gray-400 transition"
            >
              Cancel
            </button>
          </div>
        </form>
      ) : (
        <>
          <p className="text-gray-600 mb-6">Start a new debate to get the conversation going!</p>
          <button
            onClick={() => setShowForm(true)}
            className="bg-blue-500 text-white px-6 py-3 rounded-lg hover:bg-blue-600 transition font-medium"
          >
            Create New Debate
          </button>
        </>
      )}
    </div>
  );
}
