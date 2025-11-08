import React, { useState, useEffect } from 'react';
import { Send, AlertCircle } from 'lucide-react';
import { countWords, getRemainingWords, getWordLimitStatus } from '../../utils/wordCounter';

export default function ArgumentInput({ onSubmit, wordLimit, disabled = false, placeholder = "Type your argument here..." }) {
  const [content, setContent] = useState('');
  const [wordCount, setWordCount] = useState(0);
  const [status, setStatus] = useState('safe');

  useEffect(() => {
    const words = countWords(content);
    setWordCount(words);
    setStatus(getWordLimitStatus(words, wordLimit));
  }, [content, wordLimit]);

  const handleSubmit = () => {
    if (content.trim() && wordCount <= wordLimit) {
      onSubmit(content);
      setContent('');
    }
  };

  const remaining = getRemainingWords(wordCount, wordLimit);
  const canSubmit = content.trim() && wordCount > 0 && wordCount <= wordLimit && !disabled;

  const getStatusColor = () => {
    switch (status) {
      case 'exceeded': return 'text-red-400';
      case 'critical': return 'text-orange-400';
      case 'warning': return 'text-yellow-400';
      default: return 'text-purple-400';
    }
  };

  return (
    <div className="bg-gray-700 rounded-lg p-4">
      <h3 className="font-semibold text-white mb-3">Submit Your Argument</h3>
      
      <textarea
        value={content}
        onChange={(e) => setContent(e.target.value)}
        placeholder={placeholder}
        disabled={disabled}
        className="w-full h-32 px-4 py-2 bg-gray-600 border border-gray-500 rounded-lg text-white resize-none focus:ring-2 focus:ring-purple-500 focus:border-transparent disabled:opacity-50 disabled:cursor-not-allowed"
      />
      
      <div className="flex justify-between items-center mt-3">
        <div className="flex items-center space-x-2">
          <span className="text-sm text-gray-400">
            <span className={`font-semibold ${getStatusColor()}`}>{wordCount}</span> / {wordLimit} words
          </span>
          {status === 'exceeded' && (
            <div className="flex items-center space-x-1 text-red-400">
              <AlertCircle className="w-4 h-4" />
              <span className="text-xs">Exceeds limit!</span>
            </div>
          )}
          {status === 'critical' && (
            <span className="text-xs text-orange-400">({remaining} remaining)</span>
          )}
        </div>
        
        <button
          onClick={handleSubmit}
          disabled={!canSubmit}
          className="flex items-center space-x-2 bg-purple-600 px-6 py-2 rounded-lg text-white hover:bg-purple-700 transition disabled:opacity-50 disabled:cursor-not-allowed"
        >
          <Send className="w-4 h-4" />
          <span>Submit</span>
        </button>
      </div>

      {status === 'warning' && (
        <div className="mt-3 bg-yellow-900 bg-opacity-20 border border-yellow-700 rounded-lg p-3">
          <p className="text-sm text-yellow-200">
            You have only {remaining} words remaining. Make them count!
          </p>
        </div>
      )}
    </div>
  );
}
