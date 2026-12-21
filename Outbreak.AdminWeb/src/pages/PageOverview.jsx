import { useState, useEffect } from 'react';
import {
  Users, Trophy, BookOpen, Zap, TrendingUp, RefreshCw,
  Bot, Activity, Shield, AlertTriangle
} from 'lucide-react';
import {
  AreaChart, Area, XAxis, YAxis, Tooltip, ResponsiveContainer,
  PieChart, Pie, Cell, Legend
} from 'recharts';

const FACTION_COLORS = {
  Survivor: '#10b981',
  Infected: '#f43f5e',
  DCA:      '#f59e0b',
};

const StatCard = ({ icon: Icon, label, value, sub, color = 'cyan', glow = false }) => (
  <div className={`stat-card ${glow ? 'glow-' + color : ''}`}>
    <div className="flex items-center justify-between">
      <span className="text-slate-400 text-sm font-medium">{label}</span>
      <div className={`w-8 h-8 rounded-lg bg-${color}-500/20 border border-${color}-500/30 flex items-center justify-center`}>
        <Icon size={15} className={`text-${color}-400`} />
      </div>
    </div>
    <p className={`text-3xl font-bold text-${color}-400 mt-1`}>{value ?? '—'}</p>
    {sub && <p className="text-xs text-slate-500 mt-0.5">{sub}</p>}
  </div>
);

const factionWinData = (stats) => {
  if (!stats?.factionWins) return [];
  return [
    { name: 'Survivor', value: stats.factionWins.survivor, color: FACTION_COLORS.Survivor },
    { name: 'Infected', value: stats.factionWins.infected, color: FACTION_COLORS.Infected },
    { name: 'DCA',      value: stats.factionWins.dca,      color: FACTION_COLORS.DCA },
  ].filter(d => d.value > 0);
};

const CustomTooltip = ({ active, payload, label }) => {
  if (!active || !payload?.length) return null;
  return (
    <div className="bg-slate-800 border border-slate-700 rounded-lg px-3 py-2 text-xs">
      <p className="text-slate-300 font-medium">{label}</p>
      {payload.map((p, i) => (
        <p key={i} style={{ color: p.color }}>{p.name}: {p.value}</p>
      ))}
    </div>
  );
};

export default function PageOverview({ stats, onRefresh }) {
  const [refreshing, setRefreshing] = useState(false);

  const handleRefresh = async () => {
    setRefreshing(true);
    await onRefresh?.();
    setTimeout(() => setRefreshing(false), 800);
  };

  const winData = factionWinData(stats);
  const total   = winData.reduce((s, d) => s + d.value, 0);
  const trendData = Array.isArray(stats?.matchesByDay) && stats.matchesByDay.length > 0
    ? stats.matchesByDay.map(d => ({ day: d.day, trận: d.count ?? 0 }))
    : [];

  return (
    <div className="p-6 space-y-6">
      {/* Header */}
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold text-slate-100">Tổng Quan Hệ Thống</h1>
          <p className="text-slate-400 text-sm mt-0.5">OUTBREAK — Game Control Dashboard</p>
        </div>
        <button onClick={handleRefresh} className="btn-ghost flex items-center gap-2">
          <RefreshCw size={14} className={refreshing ? 'animate-spin' : ''} />
          Làm mới
        </button>
      </div>

      {/* AI Status banner */}
      <div className={`flex items-center gap-3 px-4 py-3 rounded-xl border ${
        stats?.aiStatus?.enabled
          ? 'bg-emerald-500/10 border-emerald-500/20 text-emerald-300'
          : 'bg-rose-500/10 border-rose-500/20 text-rose-300'
      }`}>
        <Bot size={18} />
        <div className="flex-1">
          <span className="font-semibold">AI Gemini {stats?.aiStatus?.enabled ? 'đang hoạt động' : 'đã tắt'}</span>
          {stats?.aiStatus?.enabled && (
            <span className="ml-2 text-sm opacity-70">
              — {stats.aiStatus.model} · Gọi AI với xác suất {stats.aiStatus.chancePercent}%
            </span>
          )}
        </div>
        <span className={`w-2.5 h-2.5 rounded-full animate-pulse ${stats?.aiStatus?.enabled ? 'bg-emerald-400' : 'bg-rose-400'}`} />
      </div>

      {/* Stat Cards */}
      <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
        <StatCard icon={Users}    label="Tổng Người Chơi" value={stats?.totalUsers}     color="cyan"    glow />
        <StatCard icon={Activity} label="Tổng Trận Đấu"   value={stats?.totalMatches}   color="violet" />
        <StatCard icon={BookOpen} label="Kho Câu Hỏi Quiz" value={stats?.totalQuestions} color="amber"  />
        <StatCard icon={Zap}      label="Phiên AI/Tuần"    value="~30"                    color="emerald" sub="Ước tính với xác suất 10%" />
      </div>

      {/* Charts */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-4">
        {/* Trend chart */}
        <div className="lg:col-span-2 card-glow">
          <div className="flex items-center justify-between mb-4">
            <h3 className="font-semibold text-slate-200">Số Trận Theo Ngày (7 ngày gần nhất)</h3>
            <TrendingUp size={16} className="text-slate-500" />
          </div>
          {trendData.length > 0 ? (
            <ResponsiveContainer width="100%" height={180}>
              <AreaChart data={trendData} margin={{ top: 8, right: 16, left: -12, bottom: 0 }}>
                <defs>
                  <linearGradient id="colorTran" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="5%"  stopColor="#06b6d4" stopOpacity={0.3} />
                    <stop offset="95%" stopColor="#06b6d4" stopOpacity={0} />
                  </linearGradient>
                </defs>
                <XAxis dataKey="day" tick={{ fill: '#64748b', fontSize: 11 }} axisLine={false} tickLine={false} />
                <YAxis allowDecimals={false} tick={{ fill: '#64748b', fontSize: 11 }} axisLine={false} tickLine={false} />
                <Tooltip content={<CustomTooltip />} />
                <Area type="monotone" dataKey="trận" stroke="#06b6d4" strokeWidth={2} fill="url(#colorTran)" name="Trận đấu" isAnimationActive={false} />
              </AreaChart>
            </ResponsiveContainer>
          ) : (
            <div className="h-[180px] flex items-center justify-center text-slate-500 text-sm">
              Chưa có dữ liệu trận đấu trong 7 ngày gần nhất
            </div>
          )}
        </div>

        {/* Pie chart */}
        <div className="card-glow flex flex-col">
          <h3 className="font-semibold text-slate-200 mb-3">Tỉ Lệ Thắng Theo Phe</h3>
          {total > 0 ? (
            <ResponsiveContainer width="100%" height={180}>
              <PieChart>
                <Pie data={winData} cx="50%" cy="50%" innerRadius={48} outerRadius={72}
                     startAngle={90} endAngle={-270} isAnimationActive={false}
                     dataKey="value" nameKey="name" paddingAngle={2}>
                  {winData.map((d, i) => <Cell key={i} fill={d.color} />)}
                </Pie>
                <Tooltip formatter={(value, name) => [`${value} trận (${Math.round((value / total) * 100)}%)`, name]} />
                <Legend
                  iconType="circle"
                  iconSize={8}
                  formatter={(value) => {
                    const entry = winData.find(d => d.name === value);
                    const pct = entry && total > 0 ? Math.round((entry.value / total) * 100) : 0;
                    return `${value} (${pct}%)`;
                  }}
                  wrapperStyle={{ fontSize: 12, color: '#94a3b8' }}
                />
              </PieChart>
            </ResponsiveContainer>
          ) : (
            <div className="flex-1 flex items-center justify-center text-slate-500 text-sm">
              Chưa có dữ liệu trận đấu
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
