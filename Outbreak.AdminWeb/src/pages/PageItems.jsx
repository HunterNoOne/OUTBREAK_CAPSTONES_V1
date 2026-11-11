import { useState, useEffect } from 'react';
import { Package, RefreshCw, Save, Plus, Trash2, X } from 'lucide-react';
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
  const [showModal, setShowModal] = useState(false);
  const [newItem, setNewItem] = useState({ itemId: '', itemType: '', maxCount: 1, spawnRate: 1, mapId: 'Map1_MedicalFacility' });

  useEffect(() => {
    loadItems();
  }, []);

  const loadItems = async () => {
    setLoading(true);
    try {
      const data = await adminApi.getItems();
      setItems(Array.isArray(data) ? data : []);
    } catch {
      setItems([]);
    } finally {
      setLoading(false);
    }
  };

  const updateLocal = (itemId, field, value) => {
    setItems(prev => prev.map(i => i.itemId === itemId ? { ...i, [field]: value } : i));
    setChanged(prev => ({ ...prev, [itemId]: true }));
  };

  const handleSave = async (item) => {
    setSaving(item.itemId);
    try {
      await adminApi.updateItem(item.itemId, {
        itemType: item.itemType,
        maxCount: item.maxCount,
        spawnRate: item.spawnRate,
        mapId: item.mapId
      });
      setChanged(prev => { const n = {...prev}; delete n[item.itemId]; return n; });
    } catch (e) {
      alert("Lỗi khi lưu: " + (e.response?.data?.error || e.message));
    }
    setSaving(null);
  };

  const handleDelete = async (itemId) => {
    if (!confirm(`Bạn có chắc muốn xóa vật phẩm ${itemId} không?`)) return;
    try {
      await adminApi.deleteItem(itemId);
      await loadItems();
    } catch (e) {
      alert("Lỗi khi xóa: " + (e.response?.data?.error || e.message));
    }
  };

  const handleCreate = async (e) => {
    e.preventDefault();
    try {
      await adminApi.createItem({
        itemId: newItem.itemId,
        itemType: newItem.itemType || newItem.itemId,
        maxCount: parseInt(newItem.maxCount),
        spawnRate: parseFloat(newItem.spawnRate),
        mapId: newItem.mapId
      });
      setShowModal(false);
      setNewItem({ itemId: '', itemType: '', maxCount: 1, spawnRate: 1, mapId: 'Map1_MedicalFacility' });
      await loadItems();
    } catch (e) {
      alert("Lỗi khi tạo: " + (e.response?.data?.error || e.message));
    }
  };

  if (loading) return (
    <div className="p-6 text-slate-400 text-sm flex items-center gap-2">
      <RefreshCw size={14} className="animate-spin" /> Đang tải vật phẩm...
    </div>
  );

  return (
    <div className="p-6 space-y-5 relative">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold text-slate-100">Vật Phẩm & Tỉ Lệ Spawn</h1>
          <p className="text-slate-400 text-sm mt-0.5">Quản lý cấu hình sinh vật phẩm (SpawnConfig)</p>
        </div>
        <button
          onClick={() => setShowModal(true)}
          className="btn-primary flex items-center gap-2 px-4 py-2"
        >
          <Plus size={16} /> Thêm Mới
        </button>
      </div>

      {items.length === 0 ? (
        <div className="card text-center text-slate-500 py-10">
          Chưa có vật phẩm nào. Bấm Thêm Mới để bắt đầu.
        </div>
      ) : (
        <div className="grid grid-cols-1 xl:grid-cols-2 gap-4">
          {items.map(item => (
            <div key={item.itemId} className={`card-glow transition-all flex flex-col gap-3 ${changed[item.itemId] ? 'border-amber-500/30' : ''}`}>
              <div className="flex items-start justify-between">
                <div className="flex gap-3">
                  <div className="w-10 h-10 rounded-lg bg-slate-900 border border-slate-700 flex items-center justify-center text-xl">
                    📦
                  </div>
                  <div>
                    <p className="font-bold text-cyan-400 text-sm">{item.itemId}</p>
                    <p className="text-xs text-slate-400">Map: {item.mapId}</p>
                  </div>
                </div>
                <button
                  onClick={() => handleDelete(item.itemId)}
                  className="text-slate-500 hover:text-rose-400 transition-colors p-1 rounded-md hover:bg-rose-500/10"
                  title="Xóa vật phẩm"
                >
                  <Trash2 size={16} />
                </button>
              </div>

              <div className="grid grid-cols-2 gap-4 bg-slate-900/50 p-3 rounded-lg border border-slate-800">
                <div>
                  <label className="block text-xs text-slate-400 mb-1">Max Count</label>
                  <input
                    type="number" min={1}
                    value={item.maxCount ?? 1}
                    onChange={e => updateLocal(item.itemId, 'maxCount', parseInt(e.target.value))}
                    className="w-full bg-slate-900 border border-slate-700 rounded-md px-2 py-1 text-sm text-slate-200 outline-none focus:border-cyan-500/50"
                  />
                </div>
                <div>
                  <div className="flex justify-between mb-1">
                    <span className="text-xs text-slate-400">Spawn Rate</span>
                    <span className="text-amber-300 text-xs">{item.spawnRate ?? 1}%</span>
                  </div>
                  <input
                    type="range" min={0} max={100} step={0.5}
                    value={item.spawnRate ?? 1}
                    onChange={e => updateLocal(item.itemId, 'spawnRate', parseFloat(e.target.value))}
                    className="w-full h-1.5 rounded-full accent-amber-500 mt-2"
                  />
                </div>
              </div>

              {changed[item.itemId] && (
                <button
                  onClick={() => handleSave(item)}
                  disabled={saving === item.itemId}
                  className="btn-primary w-full flex items-center justify-center gap-2 py-2"
                >
                  <Save size={14} />
                  {saving === item.itemId ? 'Đang lưu...' : 'Lưu Thay Đổi'}
                </button>
              )}
            </div>
          ))}
        </div>
      )}

      {/* Modal Thêm Mới */}
      {showModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-sm p-4">
          <div className="card w-full max-w-md bg-slate-900 shadow-2xl border border-slate-700">
            <div className="flex justify-between items-center mb-4">
              <h2 className="text-lg font-bold text-slate-100">Thêm Vật Phẩm Mới</h2>
              <button onClick={() => setShowModal(false)} className="text-slate-400 hover:text-slate-200">
                <X size={20} />
              </button>
            </div>
            
            <form onSubmit={handleCreate} className="space-y-4">
              <div>
                <label className="block text-sm text-slate-400 mb-1">Item ID / Tên định danh</label>
                <input
                  type="text" required value={newItem.itemId}
                  onChange={e => setNewItem({...newItem, itemId: e.target.value})}
                  className="w-full bg-slate-950 border border-slate-700 rounded-lg p-2 text-sm text-slate-200 focus:border-cyan-500/50 outline-none"
                  placeholder="VD: medkit, pistol_ammo"
                />
              </div>
              
              <div className="grid grid-cols-2 gap-4">
                <div>
                  <label className="block text-sm text-slate-400 mb-1">Max Count</label>
                  <input
                    type="number" min={1} required value={newItem.maxCount}
                    onChange={e => setNewItem({...newItem, maxCount: e.target.value})}
                    className="w-full bg-slate-950 border border-slate-700 rounded-lg p-2 text-sm text-slate-200 focus:border-cyan-500/50 outline-none"
                  />
                </div>
                <div>
                  <label className="block text-sm text-slate-400 mb-1">Spawn Rate (%)</label>
                  <input
                    type="number" min={0} max={100} step={0.1} required value={newItem.spawnRate}
                    onChange={e => setNewItem({...newItem, spawnRate: e.target.value})}
                    className="w-full bg-slate-950 border border-slate-700 rounded-lg p-2 text-sm text-slate-200 focus:border-cyan-500/50 outline-none"
                  />
                </div>
              </div>

              <div>
                <label className="block text-sm text-slate-400 mb-1">Map ID</label>
                <input
                  type="text" required value={newItem.mapId}
                  onChange={e => setNewItem({...newItem, mapId: e.target.value})}
                  className="w-full bg-slate-950 border border-slate-700 rounded-lg p-2 text-sm text-slate-200 focus:border-cyan-500/50 outline-none"
                />
              </div>

              <div className="flex justify-end gap-3 pt-2">
                <button type="button" onClick={() => setShowModal(false)} className="px-4 py-2 text-sm text-slate-300 hover:text-white transition-colors">
                  Hủy
                </button>
                <button type="submit" className="btn-primary px-4 py-2 text-sm">
                  Tạo Mới
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
