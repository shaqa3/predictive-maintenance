import { useEffect, useRef, useState } from 'react';
import {
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
  type HubConnection,
} from '@microsoft/signalr';
import { HUB_URL } from '../config';
import type { ConnectionState, EngineState, HistoryPoint, ModelInfo } from '../types';

const MAX_HISTORY = 120;

function appendHistory(
  prev: Map<number, HistoryPoint[]>,
  batch: EngineState[],
): Map<number, HistoryPoint[]> {
  const next = new Map(prev);
  for (const e of batch) {
    let arr = next.get(e.id) ?? [];
    // An engine loops back to cycle 0 when its replay ends — start a fresh trace.
    if (arr.length && e.cycle < arr[arr.length - 1].cycle) arr = [];

    const point: HistoryPoint = {
      cycle: e.cycle,
      predictedRul: e.predictedRul,
      trueRul: e.trueRul,
      anomaly: e.anomaly,
    };
    for (const s of e.sensors) point[s.name] = s.value;

    arr = [...arr, point];
    if (arr.length > MAX_HISTORY) arr = arr.slice(arr.length - MAX_HISTORY);
    next.set(e.id, arr);
  }
  return next;
}

export function useTelemetry() {
  const [connection, setConnection] = useState<ConnectionState>('connecting');
  const [modelInfo, setModelInfo] = useState<ModelInfo | null>(null);
  const [fleet, setFleet] = useState<EngineState[]>([]);
  const [history, setHistory] = useState<Map<number, HistoryPoint[]>>(new Map());
  const connRef = useRef<HubConnection | null>(null);

  useEffect(() => {
    const conn = new HubConnectionBuilder()
      .withUrl(HUB_URL)
      .withAutomaticReconnect([0, 1000, 2000, 5000, 10000])
      .configureLogging(LogLevel.Warning)
      .build();
    connRef.current = conn;

    conn.on('modelInfo', (info: ModelInfo) => setModelInfo(info));
    conn.on('fleet', (batch: EngineState[]) => {
      setFleet(batch);
      setHistory((prev) => appendHistory(prev, batch));
    });

    conn.onreconnecting(() => setConnection('reconnecting'));
    conn.onreconnected(() => setConnection('connected'));
    conn.onclose(() => setConnection('disconnected'));

    let cancelled = false;
    conn
      .start()
      .then(() => !cancelled && setConnection('connected'))
      .catch(() => !cancelled && setConnection('disconnected'));

    return () => {
      cancelled = true;
      conn.off('modelInfo');
      conn.off('fleet');
      if (conn.state !== HubConnectionState.Disconnected) void conn.stop();
    };
  }, []);

  return { connection, modelInfo, fleet, history };
}
