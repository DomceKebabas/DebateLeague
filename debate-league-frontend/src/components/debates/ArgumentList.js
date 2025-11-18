import React from 'react';
import { formatDateTime } from '../../utils/dateFormatter';
import { MessageSquare, ThumbsUp, ThumbsDown } from 'lucide-react';

const ArgumentList = ({ arguments }) => {
  if (!arguments || arguments.length === 0) {
    return (
      <div className="bg-white shadow-md rounded-lg p-8 text-center">
        <MessageSquare className="mx-auto mb-4 text-gray-400" size={48} />
        <p className="text-gray-500 text-lg">No arguments submitted yet</p>
        <p className="text-gray-400 text-sm mt-2">Be the first to make your case!</p>
      </div>
    );
  }

  return (
    <div className="space-y-4">
      <h3 className="text-xl font-bold text-gray-800 mb-4">Arguments</h3>
      {arguments.map((argument, index) => (
        <div
          key={argument.id || index}
          className={`bg-white shadow-md rounded-lg p-6 border-l-4 ${
            argument.isPro ? 'border-green-500' : 'border-red-500'
          } hover:shadow-lg transition-shadow`}
        >
          <div className="flex items-start justify-between mb-3">
            <div className="flex items-center gap-3">
              <div
                className={`p-2 rounded-full ${
                  argument.isPro ? 'bg-green-100' : 'bg-red-100'
                }`}
              >
                {argument.isPro ? (
                  <ThumbsUp className="text-green-600" size={20} />
                ) : (
                  <ThumbsDown className="text-red-600" size={20} />
                )}
              </div>
              <div>
                <div className="font-bold text-gray-800">{argument.username || 'Anonymous'}</div>
                <div className="flex items-center gap-2 text-sm">
                  <span
                    className={`font-semibold ${
                      argument.isPro ? 'text-green-600' : 'text-red-600'
                    }`}
                  >
                    {argument.isPro ? 'PRO' : 'CON'}
                  </span>
                  <span className="text-gray-400">•</span>
                  <span className="text-gray-500">
                    {formatDateTime(argument.createdAt || new Date().toISOString())}
                  </span>
                </div>
              </div>
            </div>
            {argument.wordCount && (
              <div className="text-sm text-gray-500 bg-gray-100 px-3 py-1 rounded">
                {argument.wordCount} words
              </div>
            )}
          </div>

          <div className="prose prose-sm max-w-none">
            <p className="text-gray-700 whitespace-pre-wrap leading-relaxed">
              {argument.content}
            </p>
          </div>
        </div>
      ))}
    </div>
  );
};

export default ArgumentList;
