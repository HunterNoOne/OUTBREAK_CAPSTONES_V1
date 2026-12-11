import { useState, useEffect, useCallback } from 'react';
import {
  LayoutDashboard, Users, Package, Trophy, History,
  Bot, BookOpen, ChevronDown, Menu, X, AlertTriangle,
  Shield, LogOut, Wifi, Activity, ShoppingBag,
} from 'lucide-react';
import { adminApi } from './api';
import PageOverview   from './pages/PageOverview';
import PageUsers      from './pages/PageUsers';
import PageAiConfig   from './pages/PageAiConfig';
import PageQuizPool   from './pages/PageQuizPool';
import PageItems      from './pages/PageItems';
import PageMatches    from './pages/PageMatches';
import PageLogin      from './pages/PageLogin';
import PageLogs       from './pages/PageLogs';
import PageShop       from './pages/PageShop';

const NAV_ITEMS = [
  { id: 'overview',  label: 'Tổng Quan',      icon: LayoutDashboard },
  { id: 'logs',      label: 'Crash & Logs',   icon: Activity },
  { id: 'users',     label: 'Người Dùng',      icon: Users },
  { id: 'shop',      label: 'Shop & Giao Dịch',icon: ShoppingBag },
  { id: 'items',     label: 'Vật Phẩm & Spawn',icon: Package },
  { id: 'matches',   label: 'Lịch Sử Trận',    icon: History },
  { id: 'rankings',  label: 'Xếp Hạng',        icon: Trophy },
  { divider: true },
  { id: 'ai-config', label: 'Cấu Hình AI',     icon: Bot },
  { id: 'quiz-pool', label: 'Kho Câu Hỏi',     icon: BookOpen },
];

function Sidebar({ active, setActive, stats, sidebarOpen, setSidebarOpen }) {
  return (
    <>
      {/* Mobile overlay */}
      {sidebarOpen && (
        <div
          className="fixed inset-0 z-20 bg-black/60 lg:hidden"
          onClick={() => setSidebarOpen(false)}
        />
      )}

      <aside className={`
        fixed top-0 left-0 h-full z-30 flex flex-col
        w-64 bg-slate-900 border-r border-slate-700/50
        transition-transform duration-300
        ${sidebarOpen ? 'translate-x-0' : '-translate-x-full'}
        lg:translate-x-0 lg:static lg:z-auto
      `}>
        {/* Logo */}
        <div className="flex items-center gap-3 px-5 py-4 border-b border-slate-700/50">
          <div className="w-9 h-9 rounded-lg bg-cyan-500/20 border border-cyan-500/30 flex items-center justify-center">
            <AlertTriangle size={18} className="text-cyan-400" />
          </div>
          <div>
            <p className="font-bold text-sm text-slate-100 leading-none">OUTBREAK</p>
            <p className="text-xs text-slate-400 mt-0.5">Admin Control Panel</p>
          </div>
          <button className="ml-auto lg:hidden" onClick={() => setSidebarOpen(false)}>
            <X size={18} className="text-slate-400" />
          </button>
        </div>

        {/* AI Status badge */}
        <div className="px-5 py-3 border-b border-slate-700/50">
          <div className={`flex items-center gap-2 px-3 py-2 rounded-lg text-xs font-medium
            ${stats?.aiStatus?.enabled
              ? 'bg-emerald-500/10 text-emerald-400 border border-emerald-500/20'
              : 'bg-rose-500/10 text-rose-400 border border-rose-500/20'}`}>
            <span className={`w-2 h-2 rounded-full ${stats?.aiStatus?.enabled ? 'bg-emerald-400' : 'bg-rose-400'} animate-pulse`}/>
            AI Gemini: {stats?.aiStatus?.enabled ? `BẬT (${stats.aiStatus.chancePercent}%)` : 'TẮT'}
          </div>
        </div>

        {/* Navigation */}
        <nav className="flex-1 px-3 py-3 overflow-y-auto space-y-0.5">
          {NAV_ITEMS.map((item, i) => {
            if (item.divider) return <div key={i} className="my-2 border-t border-slate-700/50" />;
            const Icon = item.icon;
            return (
              <button
                key={item.id}
                onClick={() => { setActive(item.id); setSidebarOpen(false); }}
                className={`w-full text-left ${active === item.id ? 'nav-item-active' : 'nav-item'}`}
              >
                <Icon size={16} />
                {item.label}
              </button>
            );
          })}
        </nav>

        {/* Stats summary */}
        <div className="px-5 py-3 border-t border-slate-700/50 space-y-1">
          <p className="text-xs text-slate-500">
            <span className="text-slate-300 font-medium">{stats?.totalUsers ?? '—'}</span> người chơi
          </p>
          <p className="text-xs text-slate-500">
            <span className="text-slate-300 font-medium">{stats?.totalQuestions ?? '—'}</span> câu hỏi Quiz
          </p>
        </div>
      </aside>
    </>
  );
}

function Topbar({ activeName, setSidebarOpen }) {
  return (
    <header className="h-14 bg-slate-900/80 backdrop-blur-sm border-b border-slate-700/50
                       flex items-center px-4 gap-4 sticky top-0 z-10">
      <button className="lg:hidden" onClick={() => setSidebarOpen(s => !s)}>
        <Menu size={20} className="text-slate-400" />
      </button>
      <div className="flex items-center gap-2 text-sm">
        <span className="text-slate-500">Dashboard</span>
        <ChevronDown size={14} className="text-slate-600" />
        <span className="text-slate-200 font-medium">{activeName}</span>
      </div>
      <div className="ml-auto flex items-center gap-3">
        <div className="hidden sm:flex items-center gap-2 px-3 py-1.5 rounded-lg bg-slate-800 border border-slate-700">
          <Shield size={14} className="text-violet-400" />
          <span className="text-xs text-slate-300">Admin</span>
        </div>
        <Wifi size={16} className="text-emerald-400" title="API Connected" />
        <button
          onClick={() => {
            localStorage.removeItem('admin_token');
            window.location.reload();
          }}
          className="p-1.5 hover:bg-rose-500/10 rounded-lg text-slate-400 hover:text-rose-400 transition-colors"
          title="Đăng xuất"
        >
          <LogOut size={16} />
        </button>
      </div>
    </header>
  );
}

function PageRankings({ stats }) {
  return (
    <div className="p-6">
      <h2 className="text-xl font-bold text-slate-100 mb-4">Bảng Xếp Hạng</h2>
      <div className="card text-slate-400 text-sm">
        Tính năng Top leaderboard sẽ hiển thị ở đây. Data từ Firestore collection{' '}
        <code className="text-cyan-400">leaderboard</code>.
      </div>
      {stats && (
        <div className="mt-4 card">
          <p className="text-sm text-slate-400 mb-3">Tỉ lệ thắng các phe (tổng {stats.totalMatches ?? 0} trận)</p>
          <div className="flex gap-4 flex-wrap">
            {[
              { label: 'Survivor',  value: stats.factionWins?.survivor ?? 0, color: 'emerald' },
              { label: 'Infected',  value: stats.factionWins?.infected ?? 0, color: 'rose' },
              { label: 'DCA',       value: stats.factionWins?.dca      ?? 0, color: 'amber' },
            ].map(f => (
              <div key={f.label} className={`flex-1 min-w-[120px] rounded-lg p-3 bg-${f.color}-500/10 border border-${f.color}-500/20 text-center`}>
                <p className={`text-2xl font-bold text-${f.color}-400`}>{f.value}</p>
                <p className="text-xs text-slate-400 mt-1">{f.label} Wins</p>
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}

export default function App() {
  const [active, setActive]         = useState('overview');
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const [stats, setStats]           = useState(null);
  const [isAuthenticated, setIsAuthenticated] = useState(!!localStorage.getItem('admin_token'));

  const loadStats = useCallback(async () => {
    try {
      const data = await adminApi.getStats();
      setStats(data);
    } catch { /* silent fail */ }
  }, []);

  useEffect(() => {
    if (!isAuthenticated) return;
    loadStats();
    const interval = setInterval(loadStats, 30000);
    return () => clearInterval(interval);
  }, [isAuthenticated, loadStats]);

  const NAV_LABELS = {
    'overview': 'Tổng Quan', 'logs': 'Crash & Logs', 'users': 'Người Dùng',
    'items': 'Vật Phẩm & Spawn', 'matches': 'Lịch Sử Trận',
    'rankings': 'Xếp Hạng', 'ai-config': 'Cấu Hình AI', 'quiz-pool': 'Kho Câu Hỏi',
  };

  const renderPage = () => {
    switch (active) {
      case 'overview':  return <PageOverview  stats={stats} onRefresh={loadStats} />;
      case 'logs':      return <PageLogs />;
      case 'users':     return <PageUsers />;
      case 'shop':      return <PageShop />;
      case 'ai-config': return <PageAiConfig  onRefresh={loadStats} />;
      case 'quiz-pool': return <PageQuizPool />;
      case 'items':     return <PageItems />;
      case 'matches':   return <PageMatches />;
      case 'rankings':  return <PageRankings  stats={stats} />;
      default:          return <PageOverview  stats={stats} onRefresh={loadStats} />;
    }
  };

  if (!isAuthenticated) {
    return <PageLogin onLoginSuccess={() => setIsAuthenticated(true)} />;
  }

  return (
    <div className="flex h-screen overflow-hidden">
      <Sidebar
        active={active} setActive={setActive} stats={stats}
        sidebarOpen={sidebarOpen} setSidebarOpen={setSidebarOpen}
      />
      <div className="flex-1 flex flex-col overflow-hidden">
        <Topbar activeName={NAV_LABELS[active] ?? active} setSidebarOpen={setSidebarOpen} />
        <main className="flex-1 overflow-y-auto">
          {renderPage()}
        </main>
      </div>
    </div>
  );
}
