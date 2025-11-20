import React, { useState, useEffect } from 'react';
import { useAuth } from '../../contexts/AuthContext';
import api from '../../services/api';
import { Trophy, Award, TrendingUp, Target, Users, MessageSquare, Zap, Star } from 'lucide-react';

const DebateResults = ({ debateId, onBack }) => {
  const { user } = useAuth();
  const [results, setResults] = useState(null);
  const [individualEvals, setIndividualEvals] = useState([]);
  const [myEval, setMyEval] = useState(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    fetchResults();
  }, [debateId]);

  const fetchResults = async () => {
    try {
      setLoading(true);

      // Fetch debate results
      const resultRes = await api.get(`/Debate/${debateId}/result`);
      setResults(resultRes.data);

      // Fetch all team members to get individual evaluations
      const teamsRes = await api.get(`/Team/debate/${debateId}`);
      const teams = teamsRes.data || [];

      const allMembers = teams.flatMap(t => t.members);
      const evaluations = [];

      for (const member of allMembers) {
        try {
          const evalRes = await api.get(`/AI/individual/${debateId}/${member.userId}`);
          evaluations.push(evalRes.data);
        } catch (err) {
          console.log(`No evaluation for ${member.username}`);
        }
      }

      setIndividualEvals(evaluations);

      // Find my evaluation
      const myEvaluation = evaluations.find(e => e.userId === user?.id);
      setMyEval(myEvaluation);

    } catch (error) {
      console.error('Failed to fetch results:', error);
    } finally {
      setLoading(false);
    }
  };

  if (loading) {
    return (
      <div className="bg-white shadow-md rounded-lg p-8 text-center">
        <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-blue-500 mx-auto mb-4"></div>
        <p className="text-gray-600">Loading results...</p>
      </div>
    );
  }

  if (!results) {
    return (
      <div className="bg-white shadow-md rounded-lg p-8 text-center">
        <p className="text-gray-600">No results available yet</p>
      </div>
    );
  }

  const proWon = results.proScore > results.conScore;
  const conWon = results.conScore > results.proScore;
  const tie = results.proScore === results.conScore;

  return (
    <div className="space-y-6">
      {/* Winner Banner */}
      <div className={`rounded-lg p-8 text-center shadow-lg ${
        proWon ? 'bg-gradient-to-r from-green-500 to-green-600' :
        conWon ? 'bg-gradient-to-r from-red-500 to-red-600' :
        'bg-gradient-to-r from-gray-500 to-gray-600'
      } text-white`}>
        <Trophy className="mx-auto mb-4" size={64} />
        <h2 className="text-4xl font-bold mb-2">
          {tie ? "It's a Tie!" : proWon ? 'PRO Team Wins!' : 'CON Team Wins!'}
        </h2>
        <div className="flex justify-center gap-8 mt-6">
          <div className="bg-white bg-opacity-20 rounded-lg p-4">
            <div className="text-sm opacity-90">PRO Score</div>
            <div className="text-5xl font-bold">{results.proScore}</div>
          </div>
          <div className="text-4xl font-bold flex items-center">VS</div>
          <div className="bg-white bg-opacity-20 rounded-lg p-4">
            <div className="text-sm opacity-90">CON Score</div>
            <div className="text-5xl font-bold">{results.conScore}</div>
          </div>
        </div>
      </div>

      {/* AI Summary */}
      <div className="bg-white shadow-md rounded-lg p-6">
        <div className="flex items-center gap-2 mb-4">
          <MessageSquare className="text-blue-500" size={24} />
          <h3 className="text-xl font-bold text-gray-800">AI Analysis</h3>
        </div>
        <p className="text-gray-700 leading-relaxed">{results.summary}</p>
      </div>

      {/* My Individual Evaluation */}
      {myEval && (
        <div className="bg-gradient-to-r from-blue-500 to-purple-600 text-white rounded-lg shadow-lg p-6">
          <div className="flex items-center gap-3 mb-4">
            <Star size={32} />
            <div>
              <h3 className="text-2xl font-bold">Your Performance</h3>
              <p className="text-blue-100">Personal Evaluation</p>
            </div>
          </div>

          <div className="grid grid-cols-2 md:grid-cols-4 gap-4 mb-6">
            <div className="bg-white bg-opacity-20 rounded-lg p-3">
              <div className="text-sm opacity-90">Total Score</div>
              <div className="text-3xl font-bold">{myEval.totalScore}</div>
              <div className="text-xs opacity-75">out of 1000</div>
            </div>
            <div className="bg-white bg-opacity-20 rounded-lg p-3">
              <div className="text-sm opacity-90">Content</div>
              <div className="text-3xl font-bold">{myEval.contentScore}</div>
              <div className="text-xs opacity-75">/ 400 (40%)</div>
            </div>
            <div className="bg-white bg-opacity-20 rounded-lg p-3">
              <div className="text-sm opacity-90">Structure</div>
              <div className="text-3xl font-bold">{myEval.structureScore}</div>
              <div className="text-xs opacity-75">/ 200 (20%)</div>
            </div>
            <div className="bg-white bg-opacity-20 rounded-lg p-3">
              <div className="text-sm opacity-90">Style</div>
              <div className="text-3xl font-bold">{myEval.styleScore}</div>
              <div className="text-xs opacity-75">/ 200 (20%)</div>
            </div>
          </div>

          <div className="space-y-3 bg-white bg-opacity-10 rounded-lg p-4">
            <div>
              <div className="font-semibold mb-1 flex items-center gap-2">
                <Trophy size={16} /> Strengths
              </div>
              <p className="text-sm">{myEval.strengths}</p>
            </div>
            <div>
              <div className="font-semibold mb-1 flex items-center gap-2">
                <TrendingUp size={16} /> Areas to Improve
              </div>
              <p className="text-sm">{myEval.improvementAreas}</p>
            </div>
          </div>
        </div>
      )}

      {/* All Individual Evaluations */}
      <div className="bg-white shadow-md rounded-lg p-6">
        <div className="flex items-center gap-2 mb-4">
          <Users className="text-purple-500" size={24} />
          <h3 className="text-xl font-bold text-gray-800">Individual Scores</h3>
        </div>

        <div className="space-y-4">
          {individualEvals
            .sort((a, b) => b.totalScore - a.totalScore)
            .map((evaluation, index) => {
              const isMe = evaluation.userId === user?.id;
              const rank = index + 1;
              const medal = rank === 1 ? '🥇' : rank === 2 ? '🥈' : rank === 3 ? '🥉' : null;

              return (
                <div
                  key={evaluation.id}
                  className={`border-2 rounded-lg p-4 ${
                    isMe ? 'border-blue-500 bg-blue-50' : 'border-gray-200 bg-white'
                  }`}
                >
                  <div className="flex items-center justify-between mb-3">
                    <div className="flex items-center gap-3">
                      <div className="text-2xl font-bold text-gray-400">#{rank}</div>
                      {medal && <span className="text-3xl">{medal}</span>}
                      <div>
                        <div className="font-bold text-gray-800 flex items-center gap-2">
                          {evaluation.username}
                          {isMe && (
                            <span className="text-xs bg-blue-500 text-white px-2 py-1 rounded">
                              You
                            </span>
                          )}
                        </div>
                      </div>
                    </div>
                    <div className="text-right">
                      <div className="text-3xl font-bold text-purple-600">
                        {evaluation.totalScore}
                      </div>
                      <div className="text-xs text-gray-500">points</div>
                    </div>
                  </div>

                  <div className="grid grid-cols-2 md:grid-cols-4 gap-2 text-sm">
                    <div className="bg-gray-50 rounded p-2">
                      <div className="text-gray-600">Content</div>
                      <div className="font-semibold text-blue-600">{evaluation.contentScore}/400</div>
                    </div>
                    <div className="bg-gray-50 rounded p-2">
                      <div className="text-gray-600">Structure</div>
                      <div className="font-semibold text-green-600">{evaluation.structureScore}/200</div>
                    </div>
                    <div className="bg-gray-50 rounded p-2">
                      <div className="text-gray-600">Style</div>
                      <div className="font-semibold text-purple-600">{evaluation.styleScore}/200</div>
                    </div>
                    <div className="bg-gray-50 rounded p-2">
                      <div className="text-gray-600">Teamwork</div>
                      <div className="font-semibold text-orange-600">{evaluation.teamworkScore}/200</div>
                    </div>
                  </div>

                  {/* Detailed Feedback - Expandable */}
                  <details className="mt-3">
                    <summary className="cursor-pointer text-sm text-blue-600 hover:text-blue-800 font-medium">
                      View Detailed Feedback
                    </summary>
                    <div className="mt-3 space-y-2 text-sm">
                      <div className="bg-blue-50 rounded p-3">
                        <div className="font-semibold text-blue-900 mb-1">💡 Content</div>
                        <p className="text-gray-700">{evaluation.contentFeedback}</p>
                      </div>
                      <div className="bg-green-50 rounded p-3">
                        <div className="font-semibold text-green-900 mb-1">📐 Structure</div>
                        <p className="text-gray-700">{evaluation.structureFeedback}</p>
                      </div>
                      <div className="bg-purple-50 rounded p-3">
                        <div className="font-semibold text-purple-900 mb-1">✨ Style</div>
                        <p className="text-gray-700">{evaluation.styleFeedback}</p>
                      </div>
                      <div className="bg-orange-50 rounded p-3">
                        <div className="font-semibold text-orange-900 mb-1">🤝 Teamwork</div>
                        <p className="text-gray-700">{evaluation.teamworkFeedback}</p>
                      </div>
                      <div className="bg-green-50 rounded p-3 border-2 border-green-500">
                        <div className="font-semibold text-green-900 mb-1">💪 Strengths</div>
                        <p className="text-gray-700">{evaluation.strengths}</p>
                      </div>
                      <div className="bg-yellow-50 rounded p-3 border-2 border-yellow-500">
                        <div className="font-semibold text-yellow-900 mb-1">📈 Improvement Areas</div>
                        <p className="text-gray-700">{evaluation.improvementAreas}</p>
                      </div>
                    </div>
                  </details>
                </div>
              );
            })}
        </div>
      </div>

      {/* Back Button */}
      <div className="text-center">
        <button
          onClick={onBack}
          className="bg-blue-500 text-white px-8 py-3 rounded-lg hover:bg-blue-600 transition font-medium"
        >
          Back to Debate Room
        </button>
      </div>
    </div>
  );
};

export default DebateResults;