// Word counting utility functions

export const countWords = (text) => {
  if (!text || typeof text !== 'string') return 0;
  
  // Remove extra whitespace and split by spaces
  const words = text.trim().split(/\s+/);
  
  // Filter out empty strings
  return words.filter(word => word.length > 0).length;
};

export const getRemainingWords = (used, limit) => {
  return Math.max(0, limit - used);
};

export const getWordLimitPercentage = (used, limit) => {
  if (limit === 0) return 0;
  return Math.min(100, (used / limit) * 100);
};

export const isWithinWordLimit = (text, limit) => {
  const wordCount = countWords(text);
  return wordCount <= limit;
};

export const getWordLimitStatus = (used, limit) => {
  const percentage = getWordLimitPercentage(used, limit);
  
  if (percentage >= 100) return 'exceeded';
  if (percentage >= 90) return 'critical';
  if (percentage >= 75) return 'warning';
  return 'safe';
};

export const formatWordCount = (count, limit) => {
  return `${count} / ${limit} words`;
};
