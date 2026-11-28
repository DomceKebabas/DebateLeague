import { AlertTriangle, Loader } from 'lucide-react';

interface Props {
  timedOut: boolean;
  onCheckAgain: () => void;
}

export default function EvaluationBanner({ timedOut, onCheckAgain }: Props) {
  if (timedOut) {
    return (
      <div className="bg-red-500 text-white shadow-lg rounded-lg p-6 mb-4">
        <div className="flex items-center gap-3 mb-3">
          <AlertTriangle size={32} />
          <h3 className="text-xl font-bold">Evaluation Taking Longer Than Expected</h3>
        </div>
        <p className="mb-3">
          The AI evaluation seems to be taking longer than usual. This can happen during high load.
        </p>
        <button
          onClick={onCheckAgain}
          className="bg-white text-red-500 px-6 py-2 rounded-lg hover:bg-gray-100 transition font-medium"
        >
          Check Again
        </button>
      </div>
    );
  }

  return (
    <div className="bg-gradient-to-r from-blue-500 to-purple-600 text-white shadow-lg rounded-lg p-8 mb-4 text-center animate-pulse">
      <Loader className="mx-auto mb-4 animate-spin" size={48} />
      <h3 className="text-2xl font-bold mb-2">🤖 AI is Evaluating...</h3>
      <p className="text-blue-100 mb-4">
        All arguments have been submitted. Our AI is analyzing the debate and will provide results
        shortly.
      </p>
      <p className="text-sm text-blue-200">
        This usually takes 10-30 seconds. The page will refresh automatically.
      </p>
    </div>
  );
}
