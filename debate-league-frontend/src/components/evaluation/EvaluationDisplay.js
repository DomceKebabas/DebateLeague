import React from 'react';
import { Trophy, Award, MessageSquare, Target, Users, ChevronRight } from 'lucide-react';
import { EVALUATION_MAX_SCORES } from '../../utils/constants';
import { formatScore } from '../../utils/formatters';

export default function EvaluationDisplay({ result, individualEvaluation }) {
  if (!result) return null;

  const proWon = result.proScore > result.conScore;
  const conWon = result.conScore > result.proScore;
  const tie = result.proScore === result.conScore;

  return (
    <div className="space-y-6">
      {/* Overall Result */}
      <div className="bg-gradient-to-br from-purple-900 to-blue-900 rounded-lg p-6 border border-purple-700">
        <div className="text-center mb-4">
          <Trophy className="w-16 h-16 text-yellow-400 mx-auto mb-2" />
          <h3 className="text-2xl font-bold text-white mb-1">
            {tie ? "It's a Tie!" : proWon ? 'PRO Team Wins!' : 'CON Team Wins!'}
          </h3>
          <p className="text-gray-300">
            Final Score: {formatScore(result.proScore)} vs {formatScore(result.conScore)}
          </p>
        </div>
        <div className="grid grid-cols-2 gap-4">
          <div className="bg-green-900 bg-opacity-30 rounded-lg p-4 text-center">
            <div className="text-3xl font-bold text-green-400">{formatScore(result.proScore)}</div>
            <div className="text-sm text-green-300">PRO Team</div>
          </div>
          <div className="bg-red-900 bg-opacity-30 rounded-lg p-4 text-center">
            <div className="text-3xl font-bold text-red-400">{formatScore(result.conScore)}</div>
            <div className="text-sm text-red-300">CON Team</div>
          </div>
        </div>
      </div>

      {/* Individual Evaluation */}
      {individualEvaluation && (
        <div className="bg-gray-700 rounded-lg p-6">
          <h3 className="text-xl font-bold text-white mb-4">Your Performance</h3>
          
          <div className="grid md:grid-cols-2 gap-4 mb-6">
            <div className="bg-gray-800 rounded-lg p-4 text-center">
              <div className="text-4xl font-bold text-purple-400 mb-1">
                {formatScore(individualEvaluation.totalScore)}
              </div>
              <div className="text-gray-400">Total Score</div>
            </div>
            <div className="bg-gray-800 rounded-lg p-4 text-center">
              <div className="text-4xl font-bold text-green-400 mb-1">
                +{formatScore(individualEvaluation.pointsGained || 0)}
              </div>
              <div className="text-gray-400">Points Gained</div>
            </div>
          </div>

          {/* Score Breakdown */}
          <div className="space-y-4">
            <h4 className="font-semibold text-white">Score Breakdown</h4>

            {/* Content */}
            <ScoreCriteria
              icon={MessageSquare}
              title="Content & Arguments"
              weight="40%"
              score={individualEvaluation.contentScore}
              maxScore={EVALUATION_MAX_SCORES.CONTENT}
              color="blue"
              feedback={individualEvaluation.contentFeedback}
            />

            {/* Structure */}
            <ScoreCriteria
              icon={Target}
              title="Structure"
              weight="20%"
              score={individualEvaluation.structureScore}
              maxScore={EVALUATION_MAX_SCORES.STRUCTURE}
              color="green"
              feedback={individualEvaluation.structureFeedback}
            />

            {/* Style */}
            <ScoreCriteria
              icon={Award}
              title="Style & Presentation"
              weight="20%"
              score={individualEvaluation.styleScore}
              maxScore={EVALUATION_MAX_SCORES.STYLE}
              color="purple"
              feedback={individualEvaluation.styleFeedback}
            />

            {/* Teamwork */}
            <ScoreCriteria
              icon={Users}
              title="Teamwork"
              weight="20%"
              score={individualEvaluation.teamworkScore}
              maxScore={EVALUATION_MAX_SCORES.TEAMWORK}
              color="yellow"
              feedback={individualEvaluation.teamworkFeedback}
            />
          </div>
        </div>
      )}

      {/* AI Summary */}
      {result.summary && (
        <div className="bg-gray-700 rounded-lg p-4">
          <h3 className="font-semibold text-white mb-3 flex items-center space-x-2">
            <Award className="w-5 h-5 text-purple-400" />
            <span>AI Summary</span>
          </h3>
          <p className="text-gray-300 leading-relaxed">{result.summary}</p>
        </div>
      )}

      {/* Strengths & Improvements */}
      {individualEvaluation && (
        <div className="grid md:grid-cols-2 gap-4">
          <div className="bg-green-900 bg-opacity-20 border border-green-700 rounded-lg p-4">
            <h4 className="font-semibold text-green-400 mb-3">Strengths</h4>
            <ul className="space-y-2 text-sm text-green-200">
              {individualEvaluation.strengths?.split('\n').map((strength, idx) => (
                <li key={idx} className="flex items-start space-x-2">
                  <ChevronRight className="w-4 h-4 mt-0.5 flex-shrink-0" />
                  <span>{strength}</span>
                </li>
              ))}
            </ul>
          </div>
          <div className="bg-orange-900 bg-opacity-20 border border-orange-700 rounded-lg p-4">
            <h4 className="font-semibold text-orange-400 mb-3">Areas for Improvement</h4>
            <ul className="space-y-2 text-sm text-orange-200">
              {individualEvaluation.improvementAreas?.split('\n').map((area, idx) => (
                <li key={idx} className="flex items-start space-x-2">
                  <ChevronRight className="w-4 h-4 mt-0.5 flex-shrink-0" />
                  <span>{area}</span>
                </li>
              ))}
            </ul>
          </div>
        </div>
      )}
    </div>
  );
}

function ScoreCriteria({ icon: Icon, title, weight, score, maxScore, color, feedback }) {
  const percentage = (score / maxScore) * 100;
  
  const colorClasses = {
    blue: { text: 'text-blue-400', bar: 'bg-blue-500' },
    green: { text: 'text-green-400', bar: 'bg-green-500' },
    purple: { text: 'text-purple-400', bar: 'bg-purple-500' },
    yellow: { text: 'text-yellow-400', bar: 'bg-yellow-500' }
  };

  const colors = colorClasses[color];

  return (
    <div className="space-y-2">
      <div className="flex items-center justify-between">
        <div className="flex items-center space-x-2">
          <Icon className={`w-4 h-4 ${colors.text}`} />
          <span className="text-gray-300">{title}</span>
          <span className="text-xs text-gray-500">({weight} weight)</span>
        </div>
        <span className={`text-lg font-bold ${colors.text}`}>
          {score} / {maxScore}
        </span>
      </div>
      <div className="h-2 bg-gray-600 rounded-full overflow-hidden">
        <div 
          className={`h-full ${colors.bar} transition-all duration-300`}
          style={{ width: `${percentage}%` }}
        />
      </div>
      {feedback && (
        <p className="text-sm text-gray-400">{feedback}</p>
      )}
    </div>
  );
}
