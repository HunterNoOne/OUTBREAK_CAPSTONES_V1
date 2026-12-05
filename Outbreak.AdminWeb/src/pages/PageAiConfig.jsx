import { useState, useEffect } from 'react';
import { Bot, Save, Zap, Percent, RefreshCw, ToggleLeft, ToggleRight, AlertTriangle } from 'lucide-react';
import { adminApi } from '../api';

const SliderField = ({ label, value, setValue, min = 0, max = 100, step = 5 }) => (
  <div>
    <div className="flex items-center justify-between mb-1.5">
      <label className="text-sm font-medium text-slate-300">{label}</label>
      <span className="text-cyan-400 font-semibold text-sm w-12 text-right">{value}%</span>
    </div>
    <input
      type="range" min={min} max={max} step={step} value={value}
      onChange={e => setValue(Number(e.target.value))}
      className="w-full h-2 rounded-full accent-cyan-500 cursor-pointer"
    />
    <div className="flex justify-between text-xs text-slate-600 mt-0.5">
      <span>{min}%</span><span>{max}%</span>
    </div>
  </div>
);

export default function PageAiConfig({ onRefresh }) {
  const [config, setConfig] = useState(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving]   = useState(false);
  const [saved, setSaved]     = useState(false);

  const [enabled, setEnabled]             = useState(true);
  const [chancePercent, setChancePercent] = useState(10);
  const [minPoolSize, setMinPoolSize]     = useState(10);
  const [batchSize, setBatchSize]         = useState(5);
  const [model, setModel]                 = useState('gemini-3.6-flash');

  useEffect(() => {
    (async () => {
      try {
        const data = await adminApi.getAiConfig();
        setConfig(data);
        setEnabled(data.aiEnabled ?? true);
        setChancePercent(data.aiChancePercent ?? 10);
        setMinPoolSize(data.minPoolSize ?? 10);
        setBatchSize(data.batchSize ?? 5);
        setModel(data.modelName ?? 'gemini-3.6-flash');
      } catch (e) {
        console.error(e);
      } finally {
        setLoading(false);
      }
    })();
  }, []);

  const handleSave = async () => {
    setSaving(true);
    await adminApi.updateAiConfig({ AiEnabled: enabled, AiChancePercent: chancePercent });
    setSaved(true);
    setSaving(false);
    onRefresh?.();
    setTimeout(() => setSaved(false), 3000);
  };

  if (loading) return (
    <div className="p-6 text-slate-400 text-sm flex items-center gap-2">
      <RefreshCw size={14} className="animate-spin" /> Đang tải cấu hình AI...
    </div>
  );

  return (
    <div className="p-6 space-y-6 max-w-2xl">
      <div>
        <h1 className="text-2xl font-bold text-slate-100">Cấu Hình AI Gemini</h1>
        <p className="text-slate-400 text-sm mt-0.5">Kiểm soát tần suất gọi AI sinh câu hỏi Quiz</p>
      </div>

      {/* Master toggle */}
      <div className={`flex items-center justify-between p-4 rounded-xl border ${
        enabled
          ? 'bg-emerald-500/10 border-emerald-500/30'
          : 'bg-slate-800 border-slate-700'
      } transition-all duration-300`}>
        <div className="flex items-center gap-3">
          <Bot size={22} className={enabled ? 'text-emerald-400' : 'text-slate-500'} />
          <div>
            <p className="font-semibold text-slate-100">AI Quiz Generator</p>
            <p className="text-xs text-slate-400 mt-0.5">Tự động sinh câu hỏi bằng Gemini API</p>
          </div>
        </div>
        <button onClick={() => setEnabled(e => !e)} className="flex-shrink-0">
          {enabled
            ? <ToggleRight size={36} className="text-emerald-400" />
            : <ToggleLeft  size={36} className="text-slate-500" />}
        </button>
      </div>

      {/* Config fields */}
      <div className={`space-y-5 card ${!enabled ? 'opacity-50 pointer-events-none' : ''}`}>
        <SliderField label="Xác suất gọi AI mỗi phiên Quiz" value={chancePercent} setValue={setChancePercent} />
        <SliderField label="Sinh AI khi kho < N câu" value={minPoolSize} setValue={setMinPoolSize} min={0} max={50} step={1} />

        <div>
          <label className="text-sm font-medium text-slate-300 block mb-1.5">Số câu sinh mỗi lần gọi AI</label>
          <div className="flex gap-2">
            {[3, 5, 10, 15, 20].map(n => (
              <button
                key={n}
                onClick={() => setBatchSize(n)}
                className={`flex-1 py-2 rounded-lg text-sm font-medium border transition-all ${
                  batchSize === n
                    ? 'bg-cyan-500/20 text-cyan-400 border-cyan-500/30'
                    : 'bg-slate-900 text-slate-400 border-slate-700 hover:border-slate-600'
                }`}
              >
                {n}
              </button>
            ))}
          </div>
        </div>

        <div>
          <label className="text-sm font-medium text-slate-300 block mb-1.5">Model Gemini</label>
          <select className="input" value={model} onChange={e => setModel(e.target.value)}>
            <option value="gemini-3.6-flash">gemini-3.6-flash (Mặc định - Nhanh, Mới)</option>
            <option value="gemini-2.5-flash">gemini-2.5-flash (Nhanh, Ổn định)</option>
            <option value="gemini-2.5-pro">gemini-2.5-pro (Thông Minh Hơn)</option>
          </select>
        </div>
      </div>

      {/* Info box */}
      <div className="flex gap-3 px-4 py-3 rounded-lg bg-amber-500/10 border border-amber-500/20">
        <AlertTriangle size={16} className="text-amber-400 flex-shrink-0 mt-0.5" />
        <div className="text-xs text-amber-200 space-y-1">
          <p><strong>Chiến lược Hybrid:</strong> 90% lấy từ Firestore pool, 10% (hoặc khi pool &lt; {minPoolSize}) gọi AI mới.</p>
          <p>Câu hỏi mới được lưu ngay vào Firestore để tái sử dụng cho lần sau.</p>
        </div>
      </div>

      {/* Save */}
      <div className="flex items-center gap-3">
        <button onClick={handleSave} disabled={saving} className="btn-primary flex items-center gap-2 px-6">
          <Save size={15} className={saving ? 'animate-pulse' : ''} />
          {saving ? 'Đang lưu...' : 'Lưu Cấu Hình'}
        </button>
        {saved && <span className="text-emerald-400 text-sm">✓ Đã lưu thành công!</span>}
      </div>
    </div>
  );
}
