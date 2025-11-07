import React, { useState, useEffect, useRef } from 'react';
import { Clock, CheckCircle, XCircle, Send, Trophy } from 'lucide-react';
import { useAuth } from '../contexts/AuthContext';
import { api } from '../services/api';

export default function DebateRoomScreen({ groupId, onBack }) {
  const [debate, setDebate] = useState(null);
  const [phase, setPhase] = useState('voting');
  const [vote, setVote] = useState(null);
  const [messages, setMessages] = useState([]);
  const [newMessage, setNewMessage] = useState('');
  const { user } = useAuth();
  const messagesEndRef = useRef(null);

  useEffect(() => {
    api.debates.getActive(groupId).then(debates => {
      if (debates.length > 0) {
        setDebate(debates[0]);
      }
    });
  }, [groupId]);

  useEffect(() => {
    messagesEndRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [messages]);

  const handleVote = (isPro) => {
    setVote(isPro);
    setTimeout(() => setPhase('debating'), 1000);
  };

  const handleSendMessage = () => {
    if (!newMessage.trim()) return;

    const message = {
      id: Date.now(),
      content: newMessage,
      username: user.username,
      timestamp: new Date(),
      isPro: vote
    };
    
    setMessages([...messages, message]);
    setNewMessage('');
  };

  const handleEndDebate = () => {
    setPhase('results');
  };

  if (!debate) {
    return (
      <div className="min-h-screen bg-gray-50 flex items-center justify-center">
        <div className="text-center">
          <Clock className="w-16 h-16 text-gray-400 mx-auto mb-4" />
          <p className="text-gray-600">No active debate. Waiting for next round...</p>
          <button
            onClick={onBack}
            className="mt-4 text-purple-600 hover:underline"
          >
            Back to Groups
          </button>
        </div>
      </div>
    );
  }

  return (
    <div className="min-h-screen bg-gray-50 flex flex-col">
      {/* Header */}
      <div className="bg-white shadow">
        <div className="max-w-7xl mx-auto px-4 py-4">
          <button onClick={onBack} className="text-purple-600 hover:underline mb-2">
            ← Back to Groups
          </button>
          <h1 className="text-2xl font-bold text-gray-800">{debate.topic}</h1>
          <div className="flex items-center space-x-4 mt-2 text-sm text-gray-600">
            <span className={`px-3 py-1 rounded-full ${
              phase === 'voting' ? 'bg-blue-100 text-blue-700' :
              phase === 'debating' ? 'bg-green-100 text-green-700' :
              'bg-purple-100 text-purple-700'
            }`}>
              {phase === 'voting' ? 'Voting Phase' : 
               phase === 'debating' ? 'Debate Phase' : 
               'Results'}
            </span>
            <Clock className="w-4 h-4" />
            <span>Ends in 45 minutes</span>
          </div>
        </div>
      </div>

      {/* Voting Phase */}
      {phase === 'voting' && (
        <div className="flex-1 flex items-center justify-center p-4">
          <div className="max-w-2xl w-full bg-white rounded-lg shadow-lg p-8">
            <h2 className="text-2xl font-bold text-center mb-8">Cast Your Vote</h2>
            <div className="grid grid-cols-2 gap-4">
              <button
                onClick={() => handleVote(true)}
                className={`p-8 rounded-lg border-2 transition ${
                  vote === true
                    ? 'border-green-500 bg-green-50'
                    : 'border-gray-300 hover:border-green-500'
                }`}
              >
                <CheckCircle className="w-16 h-16 text-green-500 mx-auto mb-4" />
                <h3 className="text-xl font-bold text-gray-800">PRO</h3>
                <p className="text-gray-600 mt-2">Support the statement</p>
              </button>
              <button
                onClick={() => handleVote(false)}
                className={`p-8 rounded-lg border-2 transition ${
                  vote === false
                    ? 'border-red-500 bg-red-50'
                    : 'border-gray-300 hover:border-red-500'
                }`}
              >
                <XCircle className="w-16 h-16 text-red-500 mx-auto mb-4" />
                <h3 className="text-xl font-bold text-gray-800">CON</h3>
                <p className="text-gray-600 mt-2">Oppose the statement</p>
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Debate Phase */}
      {phase === 'debating' && (
        <div className="flex-1 flex flex-col max-w-7xl w-full mx-auto p-4">
          <div className="bg-white rounded-lg shadow-lg flex-1 flex flex-col overflow-hidden">
            <div className="flex-1 overflow-y-auto p-4 space-y-3">
              {messages.map((msg) => (
                <div
                  key={msg.id}
                  className={`flex ${msg.username === user.username ? 'justify-end' : 'justify-start'}`}
                >
                  <div className={`max-w-xs lg:max-w-md px-4 py-2 rounded-lg ${
                    msg.username === user.username
                      ? 'bg-purple-600 text-white'
                      : msg.isPro
                      ? 'bg-green-100 text-gray-800'
                      : 'bg-red-100 text-gray-800'
                  }`}>
                    <div className="flex items-center space-x-2 mb-1">
                      <span className="font-semibold text-sm">{msg.username}</span>
                      {msg.isPro !== undefined && (
                        <span className={`text-xs px-2 py-0.5 rounded ${
                          msg.isPro ? 'bg-green-200 text-green-800' : 'bg-red-200 text-red-800'
                        }`}>
                          {msg.isPro ? 'PRO' : 'CON'}
                        </span>
                      )}
                    </div>
                    <p className="text-sm">{msg.content}</p>
                  </div>
                </div>
              ))}
              <div ref={messagesEndRef} />
            </div>

            <div className="border-t p-4">
              <div className="flex space-x-2">
                <input
                  type="text"
                  value={newMessage}
                  onChange={(e) => setNewMessage(e.target.value)}
                  onKeyPress={(e) => e.key === 'Enter' && handleSendMessage()}
                  placeholder="Share your argument..."
                  className="flex-1 px-4 py-2 border border-gray-300 rounded-lg focus:ring-2 focus:ring-purple-600 focus:border-transparent"
                />
                <button
                  onClick={handleSendMessage}
                  className="bg-purple-600 text-white px-6 py-2 rounded-lg hover:bg-purple-700 transition flex items-center space-x-2"
                >
                  <Send className="w-5 h-5" />
                  <span>Send</span>
                </button>
              </div>
            </div>
          </div>

          <button
            onClick={handleEndDebate}
            className="mt-4 bg-red-600 text-white px-6 py-2 rounded-lg hover:bg-red-700 transition"
          >
            End Debate & Get AI Evaluation
          </button>
        </div>
      )}

      {/* Results Phase */}
      {phase === 'results' && (
        <div className="flex-1 flex items-center justify-center p-4">
          <div className="max-w-2xl w-full bg-white rounded-lg shadow-lg p-8">
            <Trophy className="w-16 h-16 text-yellow-500 mx-auto mb-4" />
            <h2 className="text-3xl font-bold text-center mb-8">Debate Results</h2>
            
            <div className="grid grid-cols-2 gap-4 mb-8">
              <div className="text-center p-6 bg-green-50 rounded-lg">
                <h3 className="text-lg font-bold text-gray-800 mb-2">PRO Side</h3>
                <p className="text-4xl font-bold text-green-600">78</p>
                <p className="text-sm text-gray-600 mt-2">Points</p>
              </div>
              <div className="text-center p-6 bg-red-50 rounded-lg">
                <h3 className="text-lg font-bold text-gray-800 mb-2">CON Side</h3>
                <p className="text-4xl font-bold text-red-600">65</p>
                <p className="text-sm text-gray-600 mt-2">Points</p>
              </div>
            </div>

            <div className="bg-blue-50 p-6 rounded-lg mb-6">
              <h3 className="font-bold text-gray-800 mb-2">AI Summary</h3>
              <p className="text-gray-700 text-sm leading-relaxed">
                The PRO side presented stronger evidence-based arguments with clear logical structure. 
                They effectively countered the main CON points about innovation freedom by demonstrating 
                historical precedents of successful regulation. However, the CON side raised valid concerns 
                about implementation challenges that deserve consideration.
              </p>
            </div>

            <div className="text-center mb-6">
              <div className="inline-flex items-center space-x-2 bg-green-100 text-green-800 px-6 py-3 rounded-full">
                <Trophy className="w-5 h-5" />
                <span className="font-bold">PRO Side Wins!</span>
              </div>
            </div>

            <button
              onClick={onBack}
              className="w-full bg-purple-600 text-white py-2 rounded-lg hover:bg-purple-700 transition"
            >
              Back to Groups
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
