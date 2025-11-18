/**
 * Count words in a text string
 * @param {string} text - The text to count words in
 * @returns {number} - The number of words
 */
export const countWords = (text) => {
  if (!text || text.trim().length === 0) return 0;
  return text.trim().split(/\s+/).length;
};

/**
 * Validate word limit against personal and team limits
 * @param {string} text - The text to validate
 * @param {number} personalLimit - Personal word limit
 * @param {number} teamUsed - Words already used by team
 * @param {number} teamLimit - Total team word limit
 * @returns {{isValid: boolean, message?: string}}
 */
export const validateWordLimit = (text, personalLimit, teamUsed, teamLimit) => {
  const wordCount = countWords(text);

  if (wordCount > personalLimit) {
    return {
      isValid: false,
      message: `Exceeds your word limit (${wordCount}/${personalLimit})`,
    };
  }

  const teamRemaining = teamLimit - teamUsed;
  if (wordCount > teamRemaining) {
    return {
      isValid: false,
      message: `Exceeds team word limit (${wordCount}/${teamRemaining} remaining)`,
    };
  }

  return { isValid: true };
};
