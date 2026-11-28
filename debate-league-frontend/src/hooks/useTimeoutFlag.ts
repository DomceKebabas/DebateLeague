import { useEffect, useState } from 'react';

/** Becomes true after `ms` of `active` being true; resets as soon as `active` turns false. */
export function useTimeoutFlag(active: boolean, ms: number) {
  const [elapsed, setElapsed] = useState(false);

  useEffect(() => {
    if (!active) return undefined;
    const timer = setTimeout(() => setElapsed(true), ms);
    return () => {
      clearTimeout(timer);
      setElapsed(false);
    };
  }, [active, ms]);

  return active && elapsed;
}
