import {
  CartesianGrid,
  Line,
  LineChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts';
import { STATUS_COLOR } from '../config';
import type { EngineState, HistoryPoint, ModelInfo } from '../types';

interface EngineDetailProps {
  engine: EngineState | undefined;
  history: HistoryPoint[];
  info: ModelInfo;
}

// Draw a marker only on cycles flagged anomalous.
function AnomalyDot(props: { cx?: number; cy?: number; payload?: HistoryPoint }) {
  const { cx, cy, payload } = props;
  if (!payload?.anomaly || cx == null || cy == null) return null;
  return <circle cx={cx} cy={cy} r={4} fill="#ff5c72" stroke="#0b0f19" strokeWidth={1} />;
}

export function EngineDetail({ engine, history, info }: EngineDetailProps) {
  if (!engine) {
    return <div className="detail detail--empty">Select an engine to inspect its live telemetry.</div>;
  }

  const color = STATUS_COLOR[engine.status];

  return (
    <div className="detail">
      <div className="detail__head">
        <h2>Engine #{engine.id}</h2>
        <span className="detail__status" style={{ color }}>
          {engine.status} · {Math.round(engine.predictedRul)} cycles predicted RUL
        </span>
      </div>

      <div className="detail__chart">
        <div className="detail__chart-title">Predicted vs actual RUL</div>
        <ResponsiveContainer width="100%" height={220}>
          <LineChart data={history} margin={{ top: 6, right: 12, left: 0, bottom: 0 }}>
            <CartesianGrid stroke="#232a3a" vertical={false} />
            <XAxis dataKey="cycle" stroke="#5b667d" fontSize={11} minTickGap={40} />
            <YAxis stroke="#5b667d" fontSize={11} width={36} domain={[0, info.rulCap]} />
            <Tooltip
              contentStyle={{ background: '#111725', border: '1px solid #2a3346', borderRadius: 8, color: '#e6ebf5' }}
              labelFormatter={(c) => `cycle ${c}`}
            />
            <Line
              type="monotone"
              dataKey="trueRul"
              name="Actual"
              stroke="#5b667d"
              strokeWidth={2}
              strokeDasharray="4 4"
              dot={false}
              isAnimationActive={false}
            />
            <Line
              type="monotone"
              dataKey="predictedRul"
              name="Predicted"
              stroke={color}
              strokeWidth={2.5}
              dot={<AnomalyDot />}
              isAnimationActive={false}
            />
          </LineChart>
        </ResponsiveContainer>
        <div className="detail__legend">
          <span><i style={{ background: color }} /> Predicted (ML.NET)</span>
          <span><i className="dashed" /> Actual (ground truth)</span>
          <span><i style={{ background: '#ff5c72', borderRadius: '50%' }} /> Anomaly (SSA)</span>
        </div>
      </div>

      <div className="detail__sensors">
        {info.chartSensors.map((s) => (
          <div key={s} className="spark">
            <div className="spark__title">{s}</div>
            <ResponsiveContainer width="100%" height={72}>
              <LineChart data={history} margin={{ top: 4, right: 4, left: 4, bottom: 0 }}>
                <YAxis hide domain={['dataMin', 'dataMax']} />
                <Line
                  type="monotone"
                  dataKey={s}
                  stroke="#4f9cff"
                  strokeWidth={1.5}
                  dot={false}
                  isAnimationActive={false}
                />
              </LineChart>
            </ResponsiveContainer>
          </div>
        ))}
      </div>
    </div>
  );
}
