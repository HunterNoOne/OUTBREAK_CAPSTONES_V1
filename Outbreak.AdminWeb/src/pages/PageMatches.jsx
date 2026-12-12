import { useState, useEffect } from 'react';
import { RefreshCw, Clock, Users } from 'lucide-react';
import { adminApi } from '../api';

const FACTION_STYLES = {
  Survivor:    'bg-emerald-500/10 text-emerald-300 border-emerald-500/20',
  Containment: 'bg-emerald-500/10 text-emerald-300 border-emerald-500/20',
  Infected:    'bg-rose-500/10 text-rose-300 border-rose-500/20',
  DCA:         'bg-amber-500/10 text-amber-300 border-amber-500/20',
};

function formatDuration(durationSeconds, startTime, endTime) {
  let secs = null;
  if (typeof durationSeconds === 'number' && !isNaN(durationSeconds)) {
    secs = Math.max(0, Math.floor(durationSeconds));
  } else if (startTime && endTime) {
    const startMs = typeof startTime === 'string' ? new Date(startTime).getTime() : Number(startTime);
    const endMs = typeof endTime === 'string' ? new Date(endTime).getTime() : Number(endTime);
    if (!isNaN(startMs) && !isNaN(endMs) && endMs >= startMs) {
      secs = Math.floor((endMs - startMs) / 1000);
    }
  }
  if (secs === null) return '—';
  const m = Math.floor(secs / 60);
  const s = secs % 60;
  return `${m}m ${s}s`;
}

function timeAgo(dateValue) {
  if (!dateValue) return '—';
  const timestamp = typeof dateValue === 'string' ? new Date(dateValue).getTime() : Number(dateValue);
  if (isNaN(timestamp)) return '—';
  const diff = Date.now() - timestamp;
  if (diff < 0) return 'vừa xong';
  const mins = Math.floor(diff / 60000);
  if (mins < 1) return 'vừa xong';
  if (mins < 60) return `${mins} phút trước`;
  const hrs = Math.floor(mins / 60);
  if (hrs < 24) return `${hrs} giờ trước`;
  return `${Math.floor(hrs / 24)} ngày trước`;
}

export default function PageMatches() {
  const [matches, setMatches] = useState([]);
  const [loading, setLoading] = useState(true);
  const [limit, setLimit]     = useState(20);

  const loadMatches = async () => {
    setLoading(true);
    try {
      const data = await adminApi.getMatches(limit);
      setMatches(Array.isArray(data) ? data : []);
    } catch { setMatches([]); }
    finally { setLoading(false); }
  };

  useEffect(() => { loadMatches(); }, [limit]);

  return (
    <div className="p-6 space-y-5">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold text-slate-100">Lịch Sử Trận Đấu</h1>
          <p className="text-slate-400 text-sm mt-0.5">{matches.length} trận gần nhất</p>
        </div>
        <div className="flex gap-2">
          <select className="input w-24 text-xs" value={limit} onChange={e => setLimit(Number(e.target.value))}>
            {[10, 20, 50, 100].map(n => <option key={n} value={n}>Top {n}</option>)}
          </select>
          <button onClick={loadMatches} className="btn-ghost flex items-center gap-2">
            <RefreshCw size={14} className={loading ? 'animate-spin' : ''} />
            Làm mới
          </button>
        </div>
      </div>

      <div className="card-glow overflow-hidden">
        <div className="overflow-x-auto">
          <table className="w-full">
            <thead className="bg-slate-900/50">
              <tr>
                <th className="table-header text-left">Trận ID</th>
                <th className="table-header text-left">Map / Mode</th>
                <th className="table-header text-center">Người Chơi</th>
                <th className="table-header text-center">Quiz (Đúng/Sai)</th>
                <th className="table-header text-center">Phe Thắng</th>
                <th className="table-header text-center">Thời Gian</th>
                <th className="table-header text-right">Khi nào</th>
              </tr>
            </thead>
            <tbody>
              {loading ? (
                <tr><td colSpan={7} className="table-cell text-center text-slate-500 py-12">Đang tải...</td></tr>
              ) : matches.length === 0 ? (
                <tr><td colSpan={7} className="table-cell text-center text-slate-500 py-12">
                  Chưa có lịch sử trận nào. Thêm dữ liệu vào Firestore collection <code className="text-cyan-400">match_history</code>.
                </td></tr>
              ) : matches.map(m => (
                <tr key={m.matchId || m.id} className="table-row">
                  <td className="table-cell">
                    <span className="font-mono text-xs text-slate-400">
                      {(m.matchId || m.id || '').toString().slice(0, 8)}…
                    </span>
                  </td>
                  <td className="table-cell">
                    <p className="text-slate-200 font-medium">{m.mapName || m.mapId || 'Unknown Map'}</p>
                    <p className="text-xs text-slate-500">
                      {m.mode || 'Standard'}{m.endReason ? ` • ${m.endReason}` : ''}
                    </p>
                  </td>
                  <td className="table-cell text-center">
                    <div className="flex items-center justify-center gap-1.5">
                      <Users size={13} className="text-slate-500" />
                      <span>{m.playerCount ?? (m.players?.length ?? '—')}</span>
                    </div>
                  </td>
                  <td className="table-cell text-center font-mono text-xs">
                    <span className="text-emerald-400">{m.quizTotalCorrect ?? 0}</span>
                    <span className="text-slate-500"> / </span>
                    <span className="text-rose-400">{m.quizTotalWrong ?? 0}</span>
                  </td>
                  <td className="table-cell text-center">
                    {m.winningFaction ? (
                      <span className={`badge border ${FACTION_STYLES[m.winningFaction] ?? 'bg-slate-700 text-slate-300 border-slate-600'}`}>
                        {m.winningFaction}
                      </span>
                    ) : '—'}
                  </td>
                  <td className="table-cell text-center">
                    <div className="flex items-center justify-center gap-1 text-slate-400">
                      <Clock size={12} />
                      {formatDuration(m.durationSeconds, m.startedAt || m.startTime, m.endedAt || m.endTime)}
                    </div>
                  </td>
                  <td className="table-cell text-right text-slate-500 text-xs">
                    {timeAgo(m.endedAt || m.createdAt || m.endTime || m.startTime)}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}
