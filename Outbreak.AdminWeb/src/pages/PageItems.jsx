import { useState, useEffect } from 'react';
import { Package, RefreshCw, Save, Percent, ChevronDown } from 'lucide-react';
import { adminApi } from '../api';

const RARITY_COLORS = {
  Common:    'text-slate-300',
  Uncommon:  'text-emerald-300',
  Rare:      'text-cyan-300',
  Epic:      'text-violet-300',
  Legendary: 'text-amber-300',
};

export default function PageItems() {
  const [items, setItems]     = useState([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving]   = useState(null);
  const [changed, setChanged] = useState({});

  useEffect(() => {
    (async () => {
      try {
        const data = await adminApi.getItems();
        setItems(Array.isArray(data) ? data : []);
      } catch { setItems([]); }
      finally { setLoading(false); }
    })();
  }, []);

  const updateLocal = (itemId, field, value) => {
    setItems(prev => prev.map(i => i.itemId === itemId ? { ...i, [field]: value } : i));
    setChanged(prev => ({ ...prev, [itemId]: true }));
  };

  const handleSave = async (item) => {
    setSaving(item.itemId);
    await adminApi.updateItem(item.itemId, { spawnRate: item.spawnRate, isActive: item.isActive });
    setChanged(prev => { const n = {...prev}; delete n[item.itemId]; return n; });
    setSaving(null);
  };

  if (loading) return (
    <div className="p-6 text-slate-400 text-sm flex items-center gap-2">
      <RefreshCw size={14} className="animate-spin" /> Đang tải vật phẩm...
    </div>
  );

  return (
    <div className="p-6 space-y-5">
      <div>
        <h1 className="text-2xl font-bold text-slate-100">Vật Phẩm & Tỉ Lệ Spawn</h1>
        <p className="text-slate-400 text-sm mt-0.5">Điều chỉnh tỉ lệ xuất hiện và trạng thái vật phẩm</p>
      </div>

      {items.length === 0 ? (
        <div className="card text-center text-slate-500 py-10">
          Chưa có vật phẩm nào. Hãy thêm vào Firestore collection <code className="text-cyan-400">items</code>.
        </div>
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-4">
          {items.map(item => (
            <div key={item.itemId} className={`card-glow transition-all ${changed[item.itemId] ? 'border-amber-500/30' : ''}`}>
              <div className="flex items-center gap-3 mb-3">
                <div className="w-10 h-10 rounded-lg bg-slate-900 border border-slate-700 flex items-center justify-center text-xl">
                  {item.icon || '📦'}
                </div>
                <div>
                  <p className="font-semibold text-slate-100 text-sm">{item.name}</p>
                  <p className={`text-xs ${RARITY_COLORS[item.rarity] ?? 'text-slate-400'}`}>{item.rarity ?? 'Common'}</p>
                </div>
                <div className="ml-auto">
                  <label className="relative inline-flex items-center cursor-pointer">
                    <input type="checkbox" checked={item.isActive ?? true}
                      onChange={e => updateLocal(item.itemId, 'isActive', e.target.checked)}
                      className="sr-only peer" />
                    <div className="w-9 h-5 bg-slate-700 rounded-full peer peer-checked:bg-emerald-500 
                                    after:content-[''] after:absolute after:top-[2px] after:left-[2px] 
                                    after:bg-white after:rounded-full after:h-4 after:w-4 
                                    after:transition-all peer-checked:after:translate-x-4" />
                  </label>
                </div>
              </div>

              <div>
                <div className="flex items-center justify-between mb-1">
                  <span className="text-xs text-slate-400">Spawn Rate</span>
                  <span className="text-amber-300 text-xs font-semibold">{item.spawnRate ?? 1}%</span>
                </div>
                <input
                  type="range" min={0} max={100} step={0.5}
                  value={item.spawnRate ?? 1}
                  onChange={e => updateLocal(item.itemId, 'spawnRate', parseFloat(e.target.value))}
                  className="w-full h-1.5 rounded-full accent-amber-500"
                />
              </div>

              {changed[item.itemId] && (
                <button
                  onClick={() => handleSave(item)}
                  disabled={saving === item.itemId}
                  className="mt-3 btn-primary w-full flex items-center justify-center gap-2"
                >
                  <Save size={13} />
                  {saving === item.itemId ? 'Đang lưu...' : 'Lưu Thay Đổi'}
                </button>
              )}
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
