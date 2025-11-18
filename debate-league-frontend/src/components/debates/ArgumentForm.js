import React, { useState, useEffect } from 'react';
import { countWords, validateWordLimit } from '../../utils/wordCounter';
import { Send, AlertCircle } from 'lucide-react';

const ArgumentForm = ({
  onSubmit,
  wordsAllocated,
  wordsUsed,
  teamWordsUsed,
  teamWordLimit,
}) => {
  const [content, setContent] = useState('');
  const [wordCount, setWordCount] = useState(0);
  const [error, setError] = useState(null);
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    setWordCount(countWords(content));
  }, [content]);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError(null);

    if (!content.trim()) {
      setError('Please enter your argument');
      return;
    }

    const validation = validateWordLimit(
      content,
      wordsAllocated - wordsUsed,
      teamWordsUsed,
      teamWordLimit
    );

    if (!validation.isValid) {
      setError(validation.message || 'Invalid word count');
      return;
    }

    setSubmitting(true);
    try {
      await onSubmit(content);
      setContent('');
      setWordCount(0);
    } catch (err) {
      setError(err.message || 'Failed to submit argument');
    } finally {
      setSubmitting(false);
    }
  };

  const personalRemaining = wordsAllocated - wordsUsed;
  const teamRemaining = teamWordLimit - teamWordsUsed;
  const isOverPersonalLimit = wordCount > personalRemaining;
  const isOverTeamLimit = wordCount > teamRemaining;
  const isNearLimit = wordCount > personalRemaining * 0.9 || wordCount > teamRemaining * 0.9;

  return (
    <div className="bg-white shadow-lg rounded-lg p-6 mb-4 border-2 border-blue-500">
      <div className="flex items-center gap-2 mb-4">
        <Send className="text-blue-500" size={24} />
        <h3 className="text-xl font-bold text-gray-800">Submit Your Argument</h3>
      </div>

      <form onSubmit={handleSubmit}>
        <textarea
          className="w-full border-2 border-gray-300 rounded-lg p-4 mb-3 h-48 focus:ring-2 focus:ring-blue-500 focus:border-transparent resize-none"
          placeholder="Write your argument here... Make it count!"
          value={content}
          onChange={(e) => setContent(e.target.value)}
          disabled={submitting}
        />

        {/* Word Count Display */}
        <div className="bg-gray-50 rounded-lg p-4 mb-4">
          <div className="flex justify-between items-center mb-2">
            <div className="text-sm space-y-1">
              <div
                className={`font-medium ${
                  isOverPersonalLimit ? 'text-red-600' : isNearLimit ? 'text-orange-600' : ''
                }`}
              >
                Current: <span className="font-bold text-lg">{wordCount}</span> words
              </div>
              <div className={isOverPersonalLimit ? 'text-red-600 font-bold' : 'text-gray-600'}>
                Your limit: {personalRemaining} words remaining
              </div>
              <div className={isOverTeamLimit ? 'text-red-600 font-bold' : 'text-gray-600'}>
                Team remaining: {teamRemaining} words
              </div>
            </div>

            <div className="text-right">
              <div className="text-2xl font-bold text-blue-600">{personalRemaining - wordCount}</div>
              <div className="text-xs text-gray-500">words left</div>
            </div>
          </div>

          {/* Progress Bar */}
          <div className="w-full bg-gray-200 rounded-full h-2">
            <div
              className={`h-2 rounded-full transition-all duration-300 ${
                isOverPersonalLimit || isOverTeamLimit
                  ? 'bg-red-500'
                  : isNearLimit
                  ? 'bg-orange-500'
                  : 'bg-green-500'
              }`}
              style={{
                width: `${Math.min((wordCount / personalRemaining) * 100, 100)}%`,
              }}
            />
          </div>
        </div>

        <div className="flex justify-between items-center">
          <div className="text-sm text-gray-500">
            {submitting ? 'Submitting...' : 'Make sure to review before submitting'}
          </div>

          <button
            type="submit"
            disabled={
              submitting ||
              !content.trim() ||
              isOverPersonalLimit ||
              isOverTeamLimit ||
              wordCount === 0
            }
            className="flex items-center gap-2 bg-blue-500 text-white px-6 py-3 rounded-lg hover:bg-blue-600 transition disabled:bg-gray-400 disabled:cursor-not-allowed font-medium shadow-md"
          >
            <Send size={18} />
            {submitting ? 'Submitting...' : 'Submit Argument'}
          </button>
        </div>

        {error && (
          <div className="mt-4 flex items-center gap-2 text-red-600 bg-red-50 p-3 rounded-lg">
            <AlertCircle size={20} />
            <span className="text-sm font-medium">{error}</span>
          </div>
        )}
      </form>
    </div>
  );
};

export default ArgumentForm;
