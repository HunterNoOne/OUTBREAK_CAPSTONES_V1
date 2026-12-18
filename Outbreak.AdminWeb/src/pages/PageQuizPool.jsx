import { useState, useEffect, useCallback, useMemo } from 'react';
import { RefreshCw, Trash2, Sparkles, Filter, CheckCircle, Circle, BarChart3, AlertTriangle, Search, RotateCcw, X } from 'lucide-react';
import { adminApi } from '../api';

const CATEGORIES = ['All', 'prevention', 'vaccination', 'quarantine', 'contact_tracing', 'epidemiology', 'general'];

const normalizeText = (value) =>
  String(value || '')
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/đ/g, 'd')
    .replace(/Đ/g, 'D')
    .toLowerCase();

export default function PageQuizPool() {
  const [questions, setQuestions] = useState([]);
  const [analytics, setAnalytics] = useState(null);
  const [loading, setLoading]     = useState(true);
  const [category, setCategory]   = useState('All');
  const [searchTerm, setSearchTerm] = useState('');
  const [sourceFilter, setSourceFilter] = useState('all');
  const [statusFilter, setStatusFilter] = useState('all');
  const [sortBy, setSortBy] = useState('default');
  const [generating, setGenerating] = useState(false);
  const [genCount, setGenCount]   = useState(5);
  const [genCategory, setGenCategory] = useState('prevention');
  const [deleting, setDeleting]   = useState(null);

  const loadPool = useCallback(async () => {
    setLoading(true);
    try {
      const params = {
        category: category === 'All' ? undefined : category,
        search: searchTerm.trim() || undefined,
        source: sourceFilter === 'all' ? undefined : sourceFilter,
        status: statusFilter === 'all' ? undefined : statusFilter,
        sort: sortBy === 'default' ? undefined : sortBy,
      };
      const [poolData, analyticsData] = await Promise.all([
        adminApi.getQuizPool(params),
        adminApi.getEducationalAnalytics(5).catch(() => null),
      ]);
      setQuestions(Array.isArray(poolData) ? poolData : []);
      setAnalytics(analyticsData);
    } catch {
      setQuestions([]);
    } finally {
      setLoading(false);
    }
  }, [category, searchTerm, sourceFilter, statusFilter, sortBy]);

  useEffect(() => {
    const timer = setTimeout(() => { loadPool(); }, 250);
    return () => clearTimeout(timer);
  }, [loadPool]);

  const analyticsById = useMemo(() => {
    const map = new Map();
    for (const item of analytics?.mostMissed ?? []) map.set(item.contentId, item);
    for (const item of analytics?.mostAccurate ?? []) map.set(item.contentId, item);
    return map;
  }, [analytics]);

  const filteredQuestions = useMemo(() => {
    const keyword = normalizeText(searchTerm.trim());

    const list = questions.filter(q => {
      const id = q.contentId || q.id;
      const stat = analyticsById.get(id);
      const attempts = q.totalAttempts ?? stat?.totalAttempts ?? 0;
      const wrongCount = q.wrongCount ?? stat?.wrongCount ?? 0;
      const wrongRate = attempts > 0 ? (wrongCount * 100) / attempts : 0;

      if (keyword) {
        const optionsText = Array.isArray(q.options) ? q.options.join(' ') : '';
        const text = normalizeText(`${id || ''} ${q.question || q.content || ''} ${optionsText} ${q.explanation || ''}`);
        if (!text.includes(keyword)) return false;
      }

      if (sourceFilter === 'ai' && !q.aiGenerated) return false;
      if (sourceFilter === 'manual' && q.aiGenerated) return false;

      if (statusFilter === 'attempted' && attempts <= 0) return false;
      if (statusFilter === 'unattempted' && attempts > 0) return false;
      if (statusFilter === 'high_wrong' && (attempts <= 0 || wrongRate < 50)) return false;

      return true;
    });

    if (sortBy === 'default') return list;

    return [...list].sort((a, b) => {
      const statA = analyticsById.get(a.contentId || a.id);
      const statB = analyticsById.get(b.contentId || b.id);
      const attemptsA = a.totalAttempts ?? statA?.totalAttempts ?? 0;
      const attemptsB = b.totalAttempts ?? statB?.totalAttempts ?? 0;
      const wrongA = a.wrongCount ?? statA?.wrongCount ?? 0;
      const wrongB = b.wrongCount ?? statB?.wrongCount ?? 0;
      const correctA = a.correctCount ?? statA?.correctCount ?? 0;
      const correctB = b.correctCount ?? statB?.correctCount ?? 0;

      if (sortBy === 'most_wrong') return wrongB - wrongA || attemptsB - attemptsA;
      if (sortBy === 'most_correct') return correctB - correctA || attemptsB - attemptsA;
      if (sortBy === 'most_attempts') return attemptsB - attemptsA;
      return 0;
    });
  }, [questions, analyticsById, searchTerm, sourceFilter, statusFilter, sortBy]);

  const hasActiveFilters = searchTerm.trim() !== '' || sourceFilter !== 'all' || statusFilter !== 'all' || sortBy !== 'default' || category !== 'All';

  const resetFilters = () => {
    setCategory('All');
    setSearchTerm('');
    setSourceFilter('all');
    setStatusFilter('all');
    setSortBy('default');
  };

  const handleGenerate = async () => {
    setGenerating(true);
    try {
      const result = await adminApi.generateBatch(genCount, genCategory);
      await loadPool();
      alert(`✅ Đã sinh thêm ${result.generated ?? genCount} câu hỏi (${genCategory})`);
    } catch { alert('❌ Sinh câu hỏi thất bại'); }
    finally { setGenerating(false); }
  };

  const handleDelete = async (id) => {
    if (!confirm('Xóa câu hỏi này?')) return;
    setDeleting(id);
    try {
      await adminApi.deleteQuestion(id);
      setQuestions(prev => prev.filter(q => q.contentId !== id && q.id !== id));
    } catch { alert('Xóa thất bại'); }
    finally { setDeleting(null); }
  };

  return (
    <div className="p-6 space-y-5">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold text-slate-100">Kho Câu Hỏi Quiz</h1>
          <p className="text-slate-400 text-sm mt-0.5">{questions.length} câu đang trong pool</p>
        </div>
        <button onClick={loadPool} className="btn-ghost flex items-center gap-2">
          <RefreshCw size={14} className={loading ? 'animate-spin' : ''} />
          Làm mới
        </button>
      </div>

      {analytics && (
        <div className="space-y-3">
          <div className="grid grid-cols-1 md:grid-cols-3 gap-3">
            <div className="card-glow">
              <div className="flex items-center gap-2 text-slate-400 text-xs mb-1">
                <BarChart3 size={14} className="text-cyan-400" />
                Tổng lượt trả lời
              </div>
              <p className="text-2xl font-bold text-slate-100">{analytics.totalAttempts}</p>
            </div>
            <div className="card-glow">
              <div className="flex items-center gap-2 text-slate-400 text-xs mb-1">
                <CheckCircle size={14} className="text-emerald-400" />
                Tỉ lệ đúng trung bình
              </div>
              <p className="text-2xl font-bold text-emerald-400">{analytics.overallAccuracyRate}%</p>
            </div>
            <div className="card-glow">
              <div className="flex items-center gap-2 text-slate-400 text-xs mb-1">
                <AlertTriangle size={14} className="text-rose-400" />
                Câu hỏi có dữ liệu sai
              </div>
              <p className="text-2xl font-bold text-rose-400">{analytics.mostMissed?.length ?? 0}</p>
            </div>
          </div>

          {analytics.mostMissed?.length > 0 && (
            <div className="card-glow border-rose-500/20">
              <div className="flex items-center gap-2 mb-3">
                <AlertTriangle size={16} className="text-rose-400" />
                <h3 className="font-semibold text-slate-200">Top Câu Hỏi Sai Nhiều Nhất</h3>
              </div>
              <div className="overflow-x-auto">
                <table className="w-full text-xs text-left">
                  <thead className="text-slate-400 border-b border-slate-700/60">
                    <tr>
                      <th className="py-2 pr-3">Câu hỏi</th>
                      <th className="py-2 px-2">Chủ đề</th>
                      <th className="py-2 px-2 text-right">Sai / Tổng</th>
                      <th className="py-2 pl-2 text-right">Tỉ lệ sai</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-800">
                    {analytics.mostMissed.map(item => (
                      <tr
                        key={item.contentId}
                        onClick={() => { setCategory('All'); setSearchTerm(item.contentId || item.question); }}
                        title="Bấm để lọc nhanh câu hỏi này"
                        className="text-slate-300 hover:bg-slate-800/60 cursor-pointer transition-colors"
                      >
                        <td className="py-2 pr-3 max-w-md truncate">{item.question}</td>
                        <td className="py-2 px-2">
                          <span className="px-2 py-0.5 rounded-full bg-violet-500/10 text-violet-300 border border-violet-500/20">
                            {item.category}
                          </span>
                        </td>
                        <td className="py-2 px-2 text-right font-mono">{item.wrongCount}/{item.totalAttempts}</td>
                        <td className="py-2 pl-2 text-right font-semibold text-rose-400">{item.wrongRate}%</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          )}
        </div>
      )}

      <div className="card-glow bg-gradient-to-r from-violet-500/5 to-cyan-500/5 border-violet-500/20">
        <div className="flex items-center gap-2 mb-3">
          <Sparkles size={16} className="text-violet-400" />
          <h3 className="font-semibold text-slate-200">Sinh Câu Hỏi Mới Bằng AI</h3>
        </div>
        <div className="flex flex-wrap gap-3 items-end">
          <div>
            <label className="text-xs text-slate-400 block mb-1">Danh mục</label>
            <select className="input w-44" value={genCategory} onChange={e => setGenCategory(e.target.value)}>
              {CATEGORIES.filter(c => c !== 'All').map(c => <option key={c}>{c}</option>)}
            </select>
          </div>
          <div>
            <label className="text-xs text-slate-400 block mb-1">Số câu</label>
            <select className="input w-24" value={genCount} onChange={e => setGenCount(Number(e.target.value))}>
              {[3, 5, 10, 15, 20].map(n => <option key={n}>{n}</option>)}
            </select>
          </div>
          <button onClick={handleGenerate} disabled={generating} className="btn-primary flex items-center gap-2 px-5">
            <Sparkles size={14} className={generating ? 'animate-spin' : ''} />
            {generating ? 'Đang sinh...' : 'Sinh AI'}
          </button>
        </div>
      </div>

      <div className="card-glow space-y-3">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div className="flex items-center gap-2 text-sm font-semibold text-slate-200">
            <Filter size={15} className="text-cyan-400" />
            Bộ Lọc & Sắp Xếp
            <span className="text-xs font-normal text-slate-400">
              (Hiển thị {filteredQuestions.length} / {questions.length} câu)
            </span>
          </div>
          {hasActiveFilters && (
            <button onClick={resetFilters} className="btn-ghost text-xs flex items-center gap-1.5 py-1 px-2.5">
              <RotateCcw size={12} />
              Xóa bộ lọc
            </button>
          )}
        </div>

        <div className="grid grid-cols-1 md:grid-cols-4 gap-3">
          <div className="relative md:col-span-2">
            <Search size={14} className="text-slate-500 absolute left-3 top-1/2 -translate-y-1/2" />
            <input
              type="text"
              className="input w-full pl-9 pr-8"
              placeholder="Tìm nhanh theo ID, câu hỏi, đáp án (hỗ trợ gõ không dấu)..."
              value={searchTerm}
              onChange={e => setSearchTerm(e.target.value)}
            />
            {searchTerm && (
              <button
                type="button"
                onClick={() => setSearchTerm('')}
                className="text-slate-400 hover:text-slate-200 absolute right-2.5 top-1/2 -translate-y-1/2"
              >
                <X size={14} />
              </button>
            )}
          </div>

          <select className="input w-full" value={sourceFilter} onChange={e => setSourceFilter(e.target.value)}>
            <option value="all">Nguồn: Tất cả</option>
            <option value="ai">Nguồn: AI sinh</option>
            <option value="manual">Nguồn: Thủ công / Seed</option>
          </select>

          <select className="input w-full" value={statusFilter} onChange={e => setStatusFilter(e.target.value)}>
            <option value="all">Hiệu suất: Tất cả</option>
            <option value="high_wrong">Hay sai (≥ 50% sai)</option>
            <option value="attempted">Đã có lượt trả lời</option>
            <option value="unattempted">Chưa có lượt trả lời</option>
          </select>
        </div>

        <div className="flex flex-wrap items-center justify-between gap-2 pt-1">
          <div className="flex items-center gap-2 flex-wrap">
            {CATEGORIES.map(c => (
              <button
                key={c}
                onClick={() => setCategory(c)}
                className={`px-3 py-1 rounded-full text-xs font-medium border transition-all ${
                  category === c
                    ? 'bg-cyan-500/20 text-cyan-400 border-cyan-500/30'
                    : 'bg-slate-800 text-slate-400 border-slate-700 hover:border-slate-600'
                }`}
              >
                {c}
              </button>
            ))}
          </div>

          <select className="input w-48 text-xs" value={sortBy} onChange={e => setSortBy(e.target.value)}>
            <option value="default">Sắp xếp: Mặc định</option>
            <option value="most_wrong">Sai nhiều nhất</option>
            <option value="most_correct">Đúng nhiều nhất</option>
            <option value="most_attempts">Nhiều lượt trả lời nhất</option>
          </select>
        </div>
      </div>

      <div className="space-y-2">
        {loading ? (
          <div className="card text-center text-slate-500 py-10">
            <RefreshCw size={20} className="animate-spin mx-auto mb-2" />Đang tải...
          </div>
        ) : filteredQuestions.length === 0 ? (
          <div className="card text-center text-slate-500 py-10">
            Không có câu hỏi nào khớp với bộ lọc hiện tại
          </div>
        ) : filteredQuestions.map((q, i) => {
          const id = q.contentId || q.id || i;
          const stat = analyticsById.get(id);
          const attempts = q.totalAttempts ?? stat?.totalAttempts ?? 0;
          const wrongCount = q.wrongCount ?? stat?.wrongCount ?? 0;
          const wrongRate = attempts > 0 ? Math.round((wrongCount * 100) / attempts) : 0;
          return (
            <div key={id} className="card-glow hover:border-slate-600/70 transition-all">
              <div className="flex items-start gap-3">
                <span className="text-slate-500 text-xs font-mono mt-0.5 w-6 flex-shrink-0">{i+1}</span>
                <div className="flex-1 min-w-0">
                  <p className="text-slate-200 text-sm font-medium leading-snug">{q.question || q.content}</p>
                  {q.options && (
                    <div className="mt-2 space-y-1">
                      {(q.options || q.choices || []).map((opt, oi) => (
                        <div key={oi} className={`flex items-center gap-2 text-xs px-2 py-1 rounded ${
                          oi === (q.correctIndex ?? q.correctAnswer)
                            ? 'bg-emerald-500/10 text-emerald-300'
                            : 'text-slate-400'
                        }`}>
                          {oi === (q.correctIndex ?? q.correctAnswer)
                            ? <CheckCircle size={11} className="text-emerald-400 flex-shrink-0" />
                            : <Circle size={11} className="text-slate-600 flex-shrink-0" />}
                          {opt}
                        </div>
                      ))}
                    </div>
                  )}
                  <div className="mt-2 flex flex-wrap items-center gap-2 text-xs text-slate-500">
                    {q.category && <span className="px-2 py-0.5 rounded-full bg-violet-500/10 text-violet-300 border border-violet-500/20">{q.category}</span>}
                    {q.aiGenerated && <span className="px-2 py-0.5 rounded-full bg-cyan-500/10 text-cyan-300 border border-cyan-500/20">AI</span>}
                    {attempts > 0 && (
                      <span className={`px-2 py-0.5 rounded-full border ${
                        wrongRate >= 50
                          ? 'bg-rose-500/10 text-rose-300 border-rose-500/20'
                          : 'bg-emerald-500/10 text-emerald-300 border-emerald-500/20'
                      }`}>
                        Sai {wrongCount}/{attempts} ({wrongRate}%)
                      </span>
                    )}
                    {q.explanation && <span className="truncate max-w-xs">💡 {q.explanation}</span>}
                  </div>
                </div>
                <button
                  onClick={() => handleDelete(id)}
                  disabled={deleting === id}
                  className="text-slate-600 hover:text-rose-400 transition-colors flex-shrink-0 p-1"
                >
                  {deleting === id ? <RefreshCw size={14} className="animate-spin" /> : <Trash2 size={14} />}
                </button>
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
}
