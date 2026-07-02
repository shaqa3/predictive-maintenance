import {
  CartesianGrid,
  ReferenceLine,
  ResponsiveContainer,
  Scatter,
  ScatterChart,
  Tooltip,
  XAxis,
  YAxis,
  ZAxis,
} from 'recharts';
import type { ModelInfo } from '../types';

export function ScatterPanel({ info }: { info: ModelInfo }) {
  const max = Math.max(
    info.rulCap,
    ...info.predictions.map((p) => Math.max(p.actual, p.predicted)),
  );
  const data = info.predictions.map((p) => ({ x: p.actual, y: p.predicted, unit: p.unit }));

  return (
    <div className="panel">
      <div className="panel__head">
        <h2>Model performance</h2>
        <span className="panel__sub">
          Predicted vs actual RUL across {info.testEngines} held-out test engines ·
          points near the diagonal are accurate
        </span>
      </div>
      <ResponsiveScatter data={data} max={max} />
    </div>
  );
}

function ResponsiveScatter({
  data,
  max,
}: {
  data: { x: number; y: number; unit: number }[];
  max: number;
}) {
  return (
    <ResponsiveContainer width="100%" height={300}>
      <ScatterChart margin={{ top: 10, right: 20, left: 0, bottom: 10 }}>
        <CartesianGrid stroke="#232a3a" />
        <XAxis
          type="number"
          dataKey="x"
          name="Actual RUL"
          domain={[0, Math.ceil(max / 10) * 10]}
          stroke="#5b667d"
          fontSize={11}
          label={{ value: 'Actual RUL', position: 'insideBottom', offset: -4, fill: '#5b667d', fontSize: 11 }}
        />
        <YAxis
          type="number"
          dataKey="y"
          name="Predicted RUL"
          domain={[0, Math.ceil(max / 10) * 10]}
          stroke="#5b667d"
          fontSize={11}
          width={44}
          label={{ value: 'Predicted', angle: -90, position: 'insideLeft', fill: '#5b667d', fontSize: 11 }}
        />
        <ZAxis range={[36, 36]} />
        <ReferenceLine
          segment={[{ x: 0, y: 0 }, { x: max, y: max }]}
          stroke="#ffb020"
          strokeDasharray="5 5"
          ifOverflow="extendDomain"
        />
        <Tooltip
          cursor={{ strokeDasharray: '3 3' }}
          contentStyle={{ background: '#111725', border: '1px solid #2a3346', borderRadius: 8, color: '#e6ebf5' }}
          formatter={(value, name) =>
            [Math.round(Number(value)), name === 'y' ? 'Predicted' : 'Actual'] as [number, string]
          }
          labelFormatter={() => ''}
        />
        <Scatter data={data} fill="#4f9cff" fillOpacity={0.65} />
      </ScatterChart>
    </ResponsiveContainer>
  );
}
