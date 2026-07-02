import type { ConnectionState } from '../types';

const LABELS: Record<ConnectionState, string> = {
  connecting: 'Connecting',
  connected: 'Live',
  reconnecting: 'Reconnecting',
  disconnected: 'Offline',
};

export function ConnectionBadge({ state }: { state: ConnectionState }) {
  return (
    <span className={`conn conn--${state}`}>
      <span className="conn__dot" />
      {LABELS[state]}
    </span>
  );
}
