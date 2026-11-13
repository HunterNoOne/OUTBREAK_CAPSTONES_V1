import { useState, useEffect, useCallback } from 'react';
import { BookOpen, RefreshCw, Trash2, Sparkles, Filter, CheckCircle, Circle } from 'lucide-react';
import { adminApi } from '../api';

const CATEGORIES = ['All', 'prevention', 'vaccination', 'quarantine', 'contact_tracing', 'epidemiology', 'general'];

export default function PageQuizPool() {
  const [questions, setQuestions] = useState([]);
  const [loading, setLoading]     = useState(true);
  const [category, setCategory]   = useState('All');
  const [generating, setGenerating] = useState(false);
  const [genCount, setGenCount]   = useState(5);
  const [genCategory, setGenCategory] = useState('prevention');
  const [deleting, setDeleting]   = useState(null);

  const loadPool = useCallback(async () => {
    setLoading(true);
    try {
      const data = await adminApi.getQuizPool(category === 'All' ? undefined : category);
      setQuestions(Array.isArray(data) ? data : []);
    } catch { setQuestions([]); }
    finally { setLoading(false); }
  }, [category]);

  useEffect(() => { loadPool(); }, [category]);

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

      {/* Generate panel */}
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

      {/* Category filter */}
      <div className="flex items-center gap-2 flex-wrap">
        <Filter size={14} className="text-slate-500" />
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

      {/* Questions list */}
      <div className="space-y-2">
        {loading ? (
          <div className="card text-center text-slate-500 py-10">
            <RefreshCw size={20} className="animate-spin mx-auto mb-2" />Đang tải...
          </div>
        ) : questions.length === 0 ? (
          <div className="card text-center text-slate-500 py-10">
            Chưa có câu hỏi nào trong danh mục này
          </div>
        ) : questions.map((q, i) => {
          const id = q.contentId || q.id || i;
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
                  <div className="mt-2 flex items-center gap-3 text-xs text-slate-500">
                    {q.category && <span className="px-2 py-0.5 rounded-full bg-violet-500/10 text-violet-300 border border-violet-500/20">{q.category}</span>}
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
