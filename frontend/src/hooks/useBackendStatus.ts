import { useEffect, useState } from 'react';
import { getOperations, type Operation } from '../api/calculatorApi';

export type BackendStatus = 'checking' | 'online' | 'offline';

/** How often to re-check the backend so the UI recovers automatically when it returns. */
const POLL_INTERVAL_MS = 5000;

export interface BackendState {
  status: BackendStatus;
  operations: Operation[];
}

/**
 * Polls the backend (via the operations endpoint, which doubles as a reachability check)
 * and keeps the available operations in sync. Status transitions checking → online/offline
 * and recovers on its own once the backend is reachable again.
 */
export function useBackendStatus(): BackendState {
  const [status, setStatus] = useState<BackendStatus>('checking');
  const [operations, setOperations] = useState<Operation[]>([]);

  useEffect(() => {
    const controller = new AbortController();
    let cancelled = false;
    let timer: ReturnType<typeof setTimeout> | undefined;

    async function poll() {
      try {
        const ops = await getOperations(controller.signal);
        if (cancelled) return;
        setOperations(ops);
        setStatus('online');
      } catch {
        if (cancelled) return;
        setStatus('offline');
      }
      if (!cancelled) {
        timer = setTimeout(poll, POLL_INTERVAL_MS);
      }
    }

    poll();

    return () => {
      cancelled = true;
      controller.abort();
      if (timer) clearTimeout(timer);
    };
  }, []);

  return { status, operations };
}
