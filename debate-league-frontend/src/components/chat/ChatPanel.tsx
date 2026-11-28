import { useEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { MessageCircle, Send, ChevronDown, ChevronUp } from 'lucide-react';
import { useAuth } from '../../contexts/AuthContext';
import { useSignalR } from '../../contexts/SignalRContext';
import { errorMessage, roomKeys, useMessages, useSendMessage } from '../../api/queries';
import type { Message } from '../../api/types';
import { useToast } from '../../components/Toast';
import { formatDateTime } from '../../utils/dateFormatter';

interface Props {
  groupId: number;
  debateId?: number | null;
}

export default function ChatPanel({ groupId, debateId = null }: Props) {
  const [newMessage, setNewMessage] = useState('');
  const [isCollapsed, setIsCollapsed] = useState(false);
  const messagesEndRef = useRef<HTMLDivElement>(null);
  const { user } = useAuth();
  const { connection, isConnected, joinGroup } = useSignalR();
  const queryClient = useQueryClient();
  const toast = useToast();

  const { data: messages = [], isLoading } = useMessages(groupId, debateId);
  const sendMessage = useSendMessage(groupId, debateId);

  // Receive group pushes (the hub sends every message of the group to everyone who joined it).
  useEffect(() => {
    if (!isConnected || !connection) return undefined;
    joinGroup(groupId);

    const onReceive = (message: Message) => {
      if (message.groupId !== groupId) return;
      if (debateId && message.debateRoundId !== debateId) return;
      queryClient.setQueryData<Message[]>(roomKeys.messages(groupId, debateId), (old = []) =>
        old.some((m) => m.id === message.id) ? old : [...old, message]
      );
    };
    connection.on('ReceiveMessage', onReceive);
    return () => connection.off('ReceiveMessage', onReceive);
  }, [isConnected, connection, groupId, debateId, joinGroup, queryClient]);

  useEffect(() => {
    messagesEndRef.current?.scrollIntoView?.({ behavior: 'smooth' });
  }, [messages.length]);

  const handleSendMessage = async (e: FormEvent) => {
    e.preventDefault();
    const content = newMessage.trim();
    if (!content) return;

    try {
      await sendMessage.mutateAsync(content);
      setNewMessage('');
    } catch (error) {
      console.error('Failed to send message:', error);
      toast.error(errorMessage(error, 'Failed to send message'));
    }
  };

  if (isCollapsed) {
    return (
      <div className="bg-white shadow-md rounded-lg p-4 mb-4">
        <button
          onClick={() => setIsCollapsed(false)}
          className="flex items-center gap-2 text-gray-700 hover:text-blue-500 transition"
        >
          <MessageCircle size={20} />
          <span className="font-medium">Show Chat ({messages.length})</span>
          <ChevronDown size={20} />
        </button>
      </div>
    );
  }

  return (
    <div className="bg-white shadow-md rounded-lg mb-4">
      <div className="bg-gray-100 p-4 rounded-t-lg flex items-center justify-between">
        <div className="flex items-center gap-2">
          <MessageCircle className="text-blue-500" size={24} />
          <h3 className="text-lg font-bold text-gray-800">Chat</h3>
          <span className="text-sm text-gray-500">({messages.length})</span>
        </div>
        <button
          onClick={() => setIsCollapsed(true)}
          aria-label="Hide chat"
          className="text-gray-600 hover:text-gray-800 transition"
        >
          <ChevronUp size={20} />
        </button>
      </div>

      <div className="p-4">
        <div className="h-64 overflow-y-auto mb-4 space-y-2 bg-gray-50 rounded-lg p-3">
          {isLoading ? (
            <div className="text-center text-gray-500">Loading messages...</div>
          ) : messages.length === 0 ? (
            <div className="text-center text-gray-500">No messages yet. Start the conversation!</div>
          ) : (
            messages.map((message, index) => {
              const isOwnMessage = message.userId === user?.id;
              return (
                <div
                  key={message.id ?? index}
                  className={`flex ${isOwnMessage ? 'justify-end' : 'justify-start'}`}
                >
                  <div
                    className={`max-w-xs lg:max-w-md px-4 py-2 rounded-lg ${
                      isOwnMessage
                        ? 'bg-blue-500 text-white'
                        : 'bg-white text-gray-800 border border-gray-200'
                    }`}
                  >
                    <div className="text-xs font-semibold mb-1">
                      {isOwnMessage ? 'You' : message.username || 'Unknown'}
                    </div>
                    <div className="text-sm break-words">{message.content}</div>
                    <div className={`text-xs mt-1 ${isOwnMessage ? 'text-blue-100' : 'text-gray-500'}`}>
                      {formatDateTime(message.sentAt)}
                    </div>
                  </div>
                </div>
              );
            })
          )}
          <div ref={messagesEndRef} />
        </div>

        <form onSubmit={handleSendMessage} className="flex gap-2">
          <input
            type="text"
            value={newMessage}
            onChange={(e) => setNewMessage(e.target.value)}
            placeholder="Type a message..."
            aria-label="Message"
            className="flex-1 border border-gray-300 rounded-lg px-4 py-2 focus:ring-2 focus:ring-blue-500 focus:border-transparent"
          />
          <button
            type="submit"
            disabled={!newMessage.trim() || sendMessage.isPending}
            className="bg-blue-500 text-white px-6 py-2 rounded-lg hover:bg-blue-600 transition disabled:bg-gray-400 disabled:cursor-not-allowed flex items-center gap-2"
          >
            <Send size={18} />
            Send
          </button>
        </form>
      </div>
    </div>
  );
}
