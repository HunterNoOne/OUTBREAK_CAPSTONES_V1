import { useState, useEffect, useCallback } from 'react';
import { ShoppingBag, RefreshCw, Save, Receipt, Coins, Plus, Trash2, Edit3, X, Upload, Image as ImageIcon, ShieldCheck, FileSpreadsheet } from 'lucide-react';
import * as XLSX from 'xlsx';
import { adminApi } from '../api';

export default function PageShop() {
  const [items, setItems] = useState([]);
  const [characters, setCharacters] = useState([]);
  const [txData, setTxData] = useState({ totalTransactions: 0, totalRevenueCoins: 0, items: [] });
  const [payOsData, setPayOsData] = useState({ totalOrders: 0, paidOrders: 0, totalRevenueVnd: 0, items: [] });
  const [loading, setLoading] = useState(true);
  const [savingId, setSavingId] = useState(null);
  const [reconcilingId, setReconcilingId] = useState(null);
  const [reconcilingAll, setReconcilingAll] = useState(false);
  const [savingCharId, setSavingCharId] = useState(null);
  const [newMap, setNewMap] = useState({ mapId: '', name: '', price: 1000, thumbnailUrl: '', isActive: true });
  const [newChar, setNewChar] = useState({
    characterId: '',
    name: '',
    price: 2000,
    prefabKey: 'Player_V2_2',
    thumbnailUrl: '',
    description: '',
    isActive: true,
  });
  const [uploadingThumb, setUploadingThumb] = useState(false);
  const [creating, setCreating] = useState(false);
  const [creatingChar, setCreatingChar] = useState(false);
  const [editingChar, setEditingChar] = useState(null);
  const [editingMap, setEditingMap] = useState(null);
  const [toast, setToast] = useState(null);

  const showToast = (message, type = 'success') => {
    setToast({ message, type });
    setTimeout(() => setToast(null), 3000);
  };

  const loadAll = useCallback(async () => {
    setLoading(true);
    try {
      const [shopItems, shopChars, transactions, payOsOrders] = await Promise.all([
        adminApi.getShopItems(),
        adminApi.getShopCharacters().catch(() => []),
        adminApi.getShopTransactions(50),
        adminApi.getPayOsOrders(50).catch(() => ({ totalOrders: 0, paidOrders: 0, totalRevenueVnd: 0, items: [] })),
      ]);
      setItems(Array.isArray(shopItems) ? shopItems : []);
      setCharacters(Array.isArray(shopChars) ? shopChars : []);
      setTxData(transactions || { totalTransactions: 0, totalRevenueCoins: 0, items: [] });
      setPayOsData(payOsOrders || { totalOrders: 0, paidOrders: 0, totalRevenueVnd: 0, items: [] });
    } catch {
      setItems([]);
      setCharacters([]);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { loadAll(); }, [loadAll]);

  const updateField = (mapId, field, value) => {
    setItems(prev => prev.map(item => (item.mapId === mapId ? { ...item, [field]: value } : item)));
  };

  const handleUploadMapThumb = async (file, isEditingModal = false) => {
    if (!file) return;
    setUploadingThumb(true);
    try {
      const res = await adminApi.uploadCharacterThumbnail(file);
      if (res?.url) {
        if (isEditingModal) {
          setEditingMap(prev => (prev ? { ...prev, thumbnailUrl: res.url } : prev));
        } else {
          setNewMap(prev => ({ ...prev, thumbnailUrl: res.url }));
        }
        showToast('Upload ảnh Map thành công!');
      }
    } catch (err) {
      showToast(err?.response?.data?.error || 'Upload ảnh Map thất bại', 'error');
    } finally {
      setUploadingThumb(false);
    }
  };

  const handleSaveMapModal = async () => {
    if (!editingMap || !editingMap.name.trim()) {
      showToast('Tên Map không được để trống', 'error');
      return;
    }
    setSavingId(editingMap.mapId);
    try {
      await adminApi.updateShopItem(editingMap.mapId, {
        name: editingMap.name.trim(),
        price: Number(editingMap.price) || 0,
        thumbnailUrl: (editingMap.thumbnailUrl || '').trim(),
        isActive: Boolean(editingMap.isActive),
      });
      setEditingMap(null);
      await loadAll();
      showToast('Đã cập nhật thông tin Map!');
    } catch {
      showToast('Lưu cấu hình Map thất bại', 'error');
    } finally {
      setSavingId(null);
    }
  };

  const handleSave = async (item) => {
    setSavingId(item.mapId);
    try {
      await adminApi.updateShopItem(item.mapId, {
        name: item.name,
        price: Number(item.price) || 0,
        thumbnailUrl: (item.thumbnailUrl || '').trim(),
        isActive: Boolean(item.isActive),
      });
      await loadAll();
      showToast('Đã lưu cấu hình Map!');
    } catch {
      showToast('Lưu cấu hình Map thất bại', 'error');
    } finally {
      setSavingId(null);
    }
  };

  const handleCreate = async () => {
    if (newMap.mapId === '' || !newMap.name.trim()) {
      showToast('Vui lòng nhập Map ID và Tên Map', 'error');
      return;
    }
    setCreating(true);
    try {
      await adminApi.createShopItem({
        mapId: Number(newMap.mapId),
        name: newMap.name.trim(),
        price: Number(newMap.price) || 0,
        thumbnailUrl: (newMap.thumbnailUrl || '').trim(),
        isActive: Boolean(newMap.isActive),
      });
      setNewMap({ mapId: '', name: '', price: 1000, thumbnailUrl: '', isActive: true });
      await loadAll();
      showToast('Đã thêm Map mới vào Shop!');
    } catch (err) {
      showToast(err?.response?.data?.error || 'Thêm Map thất bại', 'error');
    } finally {
      setCreating(false);
    }
  };

  const handleDelete = async (mapId) => {
    if (!confirm(`Xóa Map #${mapId} khỏi Shop?`)) return;
    try {
      await adminApi.deleteShopItem(mapId);
      await loadAll();
    } catch {
      alert('Xóa Map thất bại');
    }
  };

  const handleReconcileOrder = async (orderCode) => {
    setReconcilingId(orderCode);
    try {
      const res = await adminApi.reconcilePayOsOrder(orderCode);
      await loadAll();
      alert(`Đơn #${orderCode}: ${res.message}`);
    } catch {
      alert(`Đối soát đơn #${orderCode} thất bại.`);
    } finally {
      setReconcilingId(null);
    }
  };

  const handleReconcileAll = async () => {
    setReconcilingAll(true);
    try {
      const res = await adminApi.reconcileAllPayOsOrders();
      await loadAll();
      alert(`Đã đối soát ${res.checkedCount} đơn trong 24h: cộng bù ${res.creditedCount} đơn PAID, cập nhật ${res.expiredCount} đơn EXPIRED/CANCELLED.`);
    } catch {
      alert('Đối soát hàng loạt thất bại.');
    } finally {
      setReconcilingAll(false);
    }
  };

  const handleExportExcel = () => {
    const orders = payOsData.items ?? [];
    const rows = orders.map(o => ({
      'Mã đơn': `#${o.orderCode}`,
      'Người chơi': o.username,
      'UID': o.uid,
      'Gói nạp': o.packageId,
      'Số tiền (VNĐ)': o.amountVnd ?? 0,
      'Coins': o.coins ?? 0,
      'Trạng thái': o.status,
      'Nguồn đối soát': o.reconciledBy || '—',
      'Coins trước': o.coinsBefore ?? '—',
      'Coins sau': o.coinsAfter ?? '—',
      'Thời gian tạo': o.createdAt ? new Date(o.createdAt).toLocaleString('vi-VN') : '—',
      'Thời gian thanh toán': o.paidAt ? new Date(o.paidAt).toLocaleString('vi-VN') : '—',
    }));

    rows.push({
      'Mã đơn': 'TỔNG CỘNG (PAID)',
      'Người chơi': `${payOsData.paidOrders ?? 0} đơn thành công`,
      'UID': '',
      'Gói nạp': '',
      'Số tiền (VNĐ)': payOsData.totalRevenueVnd ?? 0,
      'Coins': orders.filter(o => o.status === 'PAID').reduce((sum, o) => sum + (o.coins ?? 0), 0),
      'Trạng thái': '',
      'Nguồn đối soát': '',
      'Coins trước': '',
      'Coins sau': '',
      'Thời gian tạo': '',
      'Thời gian thanh toán': '',
    });

    const worksheet = XLSX.utils.json_to_sheet(rows);
    worksheet['!cols'] = [
      { wch: 18 }, { wch: 18 }, { wch: 28 }, { wch: 14 },
      { wch: 15 }, { wch: 10 }, { wch: 12 }, { wch: 16 },
      { wch: 12 }, { wch: 12 }, { wch: 22 }, { wch: 22 },
    ];

    const workbook = XLSX.utils.book_new();
    XLSX.utils.book_append_sheet(workbook, worksheet, 'PayOS_Reconciliation');

    const stamp = new Date().toISOString().slice(0, 10).replace(/-/g, '');
    XLSX.writeFile(workbook, `payos_reconciliation_${stamp}.xlsx`);
  };

  const updateCharField = (characterId, field, value) => {
    setCharacters(prev => prev.map(c => (c.characterId === characterId ? { ...c, [field]: value } : c)));
  };

  const handleUploadThumb = async (file, isEditingModal = false) => {
    if (!file) return;
    setUploadingThumb(true);
    try {
      const res = await adminApi.uploadCharacterThumbnail(file);
      if (res?.url) {
        if (isEditingModal) {
          setEditingChar(prev => (prev ? { ...prev, thumbnailUrl: res.url } : prev));
        } else {
          setNewChar(prev => ({ ...prev, thumbnailUrl: res.url }));
        }
        showToast('Upload ảnh thành công!');
      }
    } catch (err) {
      showToast(err?.response?.data?.error || 'Upload ảnh thất bại', 'error');
    } finally {
      setUploadingThumb(false);
    }
  };

  const handleCreateChar = async () => {
    if (!newChar.characterId.trim() || !newChar.name.trim()) {
      showToast('Vui lòng nhập Character ID và Tên Nhân Vật', 'error');
      return;
    }
    setCreatingChar(true);
    try {
      await adminApi.createShopCharacter({
        characterId: newChar.characterId.trim().toLowerCase(),
        name: newChar.name.trim(),
        price: Number(newChar.price) || 0,
        prefabKey: newChar.prefabKey.trim() || 'Player_V2',
        thumbnailUrl: newChar.thumbnailUrl.trim(),
        description: newChar.description.trim(),
        isActive: Boolean(newChar.isActive),
      });
      setNewChar({ characterId: '', name: '', price: 2000, prefabKey: 'Player_V2_2', thumbnailUrl: '', description: '', isActive: true });
      await loadAll();
      showToast('Đã thêm nhân vật mới vào Shop!');
    } catch (err) {
      showToast(err?.response?.data?.error || 'Thêm Nhân vật thất bại', 'error');
    } finally {
      setCreatingChar(false);
    }
  };

  const handleSaveCharModal = async () => {
    if (!editingChar || !editingChar.name.trim()) {
      showToast('Tên nhân vật không được để trống', 'error');
      return;
    }
    setSavingCharId(editingChar.characterId);
    try {
      await adminApi.updateShopCharacter(editingChar.characterId, {
        name: editingChar.name.trim(),
        price: Number(editingChar.price) || 0,
        prefabKey: (editingChar.prefabKey || 'Player_V2').trim(),
        thumbnailUrl: (editingChar.thumbnailUrl || '').trim(),
        description: (editingChar.description || '').trim(),
        isActive: Boolean(editingChar.isActive),
      });
      setEditingChar(null);
      await loadAll();
      showToast('Đã cập nhật thông tin nhân vật!');
    } catch (err) {
      showToast(err?.response?.data?.error || 'Lưu cấu hình Nhân vật thất bại', 'error');
    } finally {
      setSavingCharId(null);
    }
  };

  const handleDeleteChar = async (characterId) => {
    if (!confirm(`Xóa Nhân vật '${characterId}' khỏi Shop?`)) return;
    try {
      await adminApi.deleteShopCharacter(characterId);
      await loadAll();
      showToast(`Đã xóa nhân vật '${characterId}'`);
    } catch {
      showToast('Xóa Nhân vật thất bại', 'error');
    }
  };

  return (
    <div className="p-6 space-y-6">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold text-slate-100">Quản Lý Shop & Giao Dịch</h1>
          <p className="text-slate-400 text-sm mt-0.5">Đồng bộ giá Map trực tiếp xuống Unity Client</p>
        </div>
        <button onClick={loadAll} className="btn-ghost flex items-center gap-2">
          <RefreshCw size={14} className={loading ? 'animate-spin' : ''} />
          Làm mới
        </button>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-4 gap-3">
        <div className="card-glow">
          <div className="flex items-center gap-2 text-slate-400 text-xs mb-1">
            <ShoppingBag size={14} className="text-cyan-400" />
            Tổng Map trong Shop
          </div>
          <p className="text-2xl font-bold text-slate-100">{items.length}</p>
        </div>
        <div className="card-glow">
          <div className="flex items-center gap-2 text-slate-400 text-xs mb-1">
            <Receipt size={14} className="text-violet-400" />
            Tổng lượt mua Shop
          </div>
          <p className="text-2xl font-bold text-violet-300">{txData.totalTransactions ?? 0}</p>
        </div>
        <div className="card-glow">
          <div className="flex items-center gap-2 text-slate-400 text-xs mb-1">
            <Coins size={14} className="text-amber-400" />
            Doanh thu Shop (Coins)
          </div>
          <p className="text-2xl font-bold text-amber-400">{(txData.totalRevenueCoins ?? 0).toLocaleString()}</p>
        </div>
        <div className="card-glow">
          <div className="flex items-center gap-2 text-slate-400 text-xs mb-1">
            <Coins size={14} className="text-emerald-400" />
            Doanh thu PayOS ({payOsData.paidOrders ?? 0} đơn)
          </div>
          <p className="text-2xl font-bold text-emerald-400">{(payOsData.totalRevenueVnd ?? 0).toLocaleString()}đ</p>
        </div>
      </div>

      <div className="card-glow space-y-3">
        <h3 className="font-semibold text-slate-200 flex items-center gap-2">
          <Plus size={16} className="text-cyan-400" />
          Thêm Nhân Vật Mới Vào Shop
        </h3>
        <div className="grid grid-cols-1 md:grid-cols-12 gap-3 items-center">
          <input
            type="text"
            placeholder="Character ID (vd: hunter)"
            className="input md:col-span-3 text-sm"
            value={newChar.characterId}
            onChange={e => setNewChar(prev => ({ ...prev, characterId: e.target.value }))}
          />
          <input
            type="text"
            placeholder="Tên Nhân Vật (vd: HUNTER)"
            className="input md:col-span-4 text-sm"
            value={newChar.name}
            onChange={e => setNewChar(prev => ({ ...prev, name: e.target.value }))}
          />
          <input
            type="number"
            min={0}
            placeholder="Giá (Coins)"
            className="input md:col-span-2 text-sm"
            value={newChar.price}
            onChange={e => setNewChar(prev => ({ ...prev, price: e.target.value }))}
          />
          <label className="md:col-span-1 flex items-center gap-1.5 text-xs text-slate-300">
            <input
              type="checkbox"
              checked={Boolean(newChar.isActive)}
              onChange={e => setNewChar(prev => ({ ...prev, isActive: e.target.checked }))}
            />
            Bán
          </label>
          <input
            type="text"
            placeholder="Prefab Key (vd: Player_V2_2)"
            className="input md:col-span-3 text-sm"
            value={newChar.prefabKey}
            onChange={e => setNewChar(prev => ({ ...prev, prefabKey: e.target.value }))}
          />
          <input
            type="text"
            placeholder="Link Ảnh hoặc bấm Upload"
            className="input md:col-span-5 text-sm"
            value={newChar.thumbnailUrl}
            onChange={e => setNewChar(prev => ({ ...prev, thumbnailUrl: e.target.value }))}
          />
          <label className="btn-ghost md:col-span-2 text-xs py-2 text-center cursor-pointer">
            {uploadingThumb ? 'Đang tải...' : 'Upload Ảnh'}
            <input
              type="file"
              accept=".png,.jpg,.jpeg,.webp"
              className="hidden"
              onChange={e => handleUploadThumb(e.target.files?.[0])}
            />
          </label>
          <button
            onClick={handleCreateChar}
            disabled={creatingChar}
            className="btn-primary md:col-span-2 text-xs py-2 flex items-center justify-center gap-1.5"
          >
            <Plus size={14} />
            {creatingChar ? 'Đang thêm...' : 'Thêm Nhân Vật'}
          </button>
        </div>

        {characters.length > 0 && (
          <div className="pt-2 space-y-2">
            {characters.map(c => (
              <div key={c.characterId} className="flex flex-wrap md:flex-nowrap items-center justify-between gap-3 bg-slate-900/60 p-3 rounded-xl border border-slate-800 hover:border-cyan-500/40 transition-colors">
                <div className="flex items-center gap-3 min-w-0">
                  <div className="w-12 h-12 rounded-lg overflow-hidden bg-slate-800 border border-slate-700 flex items-center justify-center shrink-0">
                    {c.thumbnailUrl ? (
                      <img src={c.thumbnailUrl} alt={c.name} className="w-full h-full object-cover" />
                    ) : (
                      <ImageIcon size={18} className="text-slate-500" />
                    )}
                  </div>
                  <div className="min-w-0">
                    <div className="flex items-center gap-2">
                      <span className="font-bold text-slate-100 text-sm truncate">{c.name}</span>
                      <span className="font-mono text-[11px] px-1.5 py-0.5 rounded bg-slate-800 text-cyan-400">{c.characterId}</span>
                      <span className="font-mono text-[11px] px-1.5 py-0.5 rounded bg-slate-800 text-slate-300">{c.prefabKey || 'Player_V2'}</span>
                      <span className={`text-[11px] font-semibold px-2 py-0.5 rounded-full ${c.isActive ? 'bg-emerald-500/15 text-emerald-400' : 'bg-slate-700 text-slate-400'}`}>
                        {c.isActive ? 'Đang bán' : 'Đang ẩn'}
                      </span>
                    </div>
                    <p className="text-xs text-slate-400 truncate mt-0.5">{c.description || 'Chưa có mô tả'}</p>
                  </div>
                </div>

                <div className="flex items-center gap-3 shrink-0">
                  <span className="text-sm font-bold text-amber-400">{(c.price ?? 0).toLocaleString()} Coins</span>
                  <button
                    onClick={() => setEditingChar({ ...c })}
                    className="btn-primary text-xs px-3 py-1.5 flex items-center gap-1.5"
                  >
                    <Edit3 size={13} />
                    Sửa
                  </button>
                  <button
                    onClick={() => handleDeleteChar(c.characterId)}
                    className="btn-ghost text-xs px-2.5 py-1.5 text-rose-400 hover:text-rose-300"
                  >
                    <Trash2 size={13} />
                  </button>
                </div>
              </div>
            ))}
          </div>
        )}
      </div>

      {toast && (
        <div className={`fixed bottom-6 right-6 z-50 px-4 py-2.5 rounded-xl text-sm font-semibold shadow-lg border ${
          toast.type === 'error'
            ? 'bg-rose-950/95 border-rose-500/50 text-rose-200'
            : 'bg-emerald-950/95 border-emerald-500/50 text-emerald-200'
        }`}>
          {toast.message}
        </div>
      )}

      {editingChar && (
        <div className="fixed inset-0 z-50 bg-black/70 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="w-full max-w-lg bg-slate-900 border border-cyan-500/40 rounded-2xl p-5 space-y-4 shadow-2xl">
            <div className="flex items-center justify-between border-b border-slate-800 pb-3">
              <div>
                <h3 className="text-lg font-bold text-slate-100">Chỉnh Sửa Nhân Vật</h3>
                <p className="text-xs font-mono text-cyan-400">ID: {editingChar.characterId}</p>
              </div>
              <button onClick={() => setEditingChar(null)} className="text-slate-400 hover:text-white">
                <X size={18} />
              </button>
            </div>

            <div className="flex items-center gap-4">
              <div className="w-20 h-20 rounded-xl overflow-hidden bg-slate-800 border border-slate-700 flex items-center justify-center shrink-0">
                {editingChar.thumbnailUrl ? (
                  <img src={editingChar.thumbnailUrl} alt={editingChar.name} className="w-full h-full object-cover" />
                ) : (
                  <ImageIcon size={24} className="text-slate-500" />
                )}
              </div>
              <div className="flex-1 space-y-2">
                <input
                  type="text"
                  placeholder="Link ảnh Cloudinary hoặc URL ngoài"
                  className="input w-full text-xs"
                  value={editingChar.thumbnailUrl || ''}
                  onChange={e => setEditingChar(prev => ({ ...prev, thumbnailUrl: e.target.value }))}
                />
                <label className="btn-ghost inline-flex items-center gap-1.5 text-xs px-3 py-1.5 cursor-pointer">
                  <Upload size={13} />
                  {uploadingThumb ? 'Đang upload...' : 'Upload Ảnh Mới (Cloudinary)'}
                  <input
                    type="file"
                    accept=".png,.jpg,.jpeg,.webp"
                    className="hidden"
                    onChange={e => handleUploadThumb(e.target.files?.[0], true)}
                  />
                </label>
              </div>
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="text-xs text-slate-400 block mb-1">Tên Hiển Thị</label>
                <input
                  type="text"
                  className="input w-full text-sm"
                  value={editingChar.name || ''}
                  onChange={e => setEditingChar(prev => ({ ...prev, name: e.target.value }))}
                />
              </div>
              <div>
                <label className="text-xs text-slate-400 block mb-1">Giá (Coins)</label>
                <input
                  type="number"
                  min={0}
                  className="input w-full text-sm"
                  value={editingChar.price ?? 0}
                  onChange={e => setEditingChar(prev => ({ ...prev, price: e.target.value }))}
                />
              </div>
            </div>

            <div className="grid grid-cols-2 gap-3 items-center">
              <div>
                <label className="text-xs text-slate-400 block mb-1">Prefab Key (Unity)</label>
                <input
                  type="text"
                  className="input w-full text-sm font-mono"
                  value={editingChar.prefabKey || 'Player_V2'}
                  onChange={e => setEditingChar(prev => ({ ...prev, prefabKey: e.target.value }))}
                />
              </div>
              <label className="flex items-center gap-2 text-sm text-slate-200 pt-5 cursor-pointer">
                <input
                  type="checkbox"
                  checked={Boolean(editingChar.isActive)}
                  onChange={e => setEditingChar(prev => ({ ...prev, isActive: e.target.checked }))}
                />
                Đang mở bán trong Shop
              </label>
            </div>

            <div>
              <label className="text-xs text-slate-400 block mb-1">Mô Tả Nhân Vật</label>
              <textarea
                rows={2}
                className="input w-full text-sm"
                placeholder="Nhập mô tả ngắn cho nhân vật..."
                value={editingChar.description || ''}
                onChange={e => setEditingChar(prev => ({ ...prev, description: e.target.value }))}
              />
            </div>

            <div className="flex justify-end gap-2 pt-2 border-t border-slate-800">
              <button onClick={() => setEditingChar(null)} className="btn-ghost text-xs px-4 py-2">
                Hủy
              </button>
              <button
                onClick={handleSaveCharModal}
                disabled={savingCharId === editingChar.characterId}
                className="btn-primary text-xs px-5 py-2 flex items-center gap-1.5"
              >
                <Save size={14} />
                {savingCharId === editingChar.characterId ? 'Đang lưu...' : 'Lưu Thay Đổi'}
              </button>
            </div>
          </div>
        </div>
      )}

      <div className="card-glow space-y-3">
        <h3 className="font-semibold text-slate-200 flex items-center gap-2">
          <Plus size={16} className="text-emerald-400" />
          Thêm Map Mới Vào Shop
        </h3>
        <div className="grid grid-cols-1 md:grid-cols-12 gap-3 items-center">
          <input
            type="number"
            min={0}
            placeholder="Map ID"
            className="input md:col-span-2 text-sm"
            value={newMap.mapId}
            onChange={e => setNewMap(prev => ({ ...prev, mapId: e.target.value }))}
          />
          <input
            type="text"
            placeholder="Tên Map (vd: Map 4: Underground)"
            className="input md:col-span-5 text-sm"
            value={newMap.name}
            onChange={e => setNewMap(prev => ({ ...prev, name: e.target.value }))}
          />
          <input
            type="number"
            min={0}
            placeholder="Giá (Coins)"
            className="input md:col-span-2 text-sm"
            value={newMap.price}
            onChange={e => setNewMap(prev => ({ ...prev, price: e.target.value }))}
          />
          <label className="md:col-span-1 flex items-center gap-1.5 text-xs text-slate-300">
            <input
              type="checkbox"
              checked={newMap.isActive}
              onChange={e => setNewMap(prev => ({ ...prev, isActive: e.target.checked }))}
            />
            Bán
          </label>
          <input
            type="text"
            placeholder="Link Ảnh Map hoặc bấm Upload"
            className="input md:col-span-8 text-sm"
            value={newMap.thumbnailUrl}
            onChange={e => setNewMap(prev => ({ ...prev, thumbnailUrl: e.target.value }))}
          />
          <label className="btn-ghost md:col-span-2 text-xs py-2 text-center cursor-pointer">
            {uploadingThumb ? 'Đang tải...' : 'Upload Ảnh'}
            <input
              type="file"
              accept=".png,.jpg,.jpeg,.webp"
              className="hidden"
              onChange={e => handleUploadMapThumb(e.target.files?.[0], false)}
            />
          </label>
          <div className="md:col-span-2 flex justify-end">
            <button onClick={handleCreate} disabled={creating} className="btn-primary flex items-center gap-1.5 text-xs px-3 py-2">
              <Plus size={13} />
              {creating ? 'Đang thêm...' : 'Thêm Map'}
            </button>
          </div>
        </div>

        {items.length > 0 && (
          <div className="pt-2 space-y-2">
            {items.map(item => (
              <div key={item.mapId} className="flex flex-wrap md:flex-nowrap items-center justify-between gap-3 bg-slate-900/60 p-3 rounded-xl border border-slate-800 hover:border-cyan-500/40 transition-colors">
                <div className="flex items-center gap-3 min-w-0">
                  <div className="w-12 h-12 rounded-lg overflow-hidden bg-slate-800 border border-slate-700 flex items-center justify-center shrink-0">
                    {item.thumbnailUrl ? (
                      <img src={item.thumbnailUrl} alt={item.name} className="w-full h-full object-cover" />
                    ) : (
                      <ImageIcon size={18} className="text-slate-500" />
                    )}
                  </div>
                  <div className="min-w-0">
                    <div className="flex items-center gap-2">
                      <span className="font-bold text-slate-100 text-sm truncate">{item.name}</span>
                      <span className="font-mono text-[11px] px-1.5 py-0.5 rounded bg-slate-800 text-cyan-400">#{item.mapId}</span>
                      <span className={`text-[11px] font-semibold px-2 py-0.5 rounded-full ${item.isActive ? 'bg-emerald-500/15 text-emerald-400' : 'bg-slate-700 text-slate-400'}`}>
                        {item.isActive ? 'Đang bán' : 'Đang ẩn'}
                      </span>
                    </div>
                  </div>
                </div>

                <div className="flex items-center gap-3 shrink-0">
                  <span className="text-sm font-bold text-amber-400">{(item.price ?? 0).toLocaleString()} Coins</span>
                  <button
                    onClick={() => setEditingMap({ ...item })}
                    className="btn-primary text-xs px-3 py-1.5 flex items-center gap-1.5"
                  >
                    <Edit3 size={13} />
                    Sửa
                  </button>
                  <button
                    onClick={() => handleDelete(item.mapId)}
                    className="btn-ghost text-xs px-2.5 py-1.5 text-rose-400 hover:text-rose-300"
                  >
                    <Trash2 size={13} />
                  </button>
                </div>
              </div>
            ))}
          </div>
        )}
      </div>

      {editingMap && (
        <div className="fixed inset-0 z-50 bg-black/70 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="w-full max-w-lg bg-slate-900 border border-cyan-500/40 rounded-2xl p-5 space-y-4 shadow-2xl">
            <div className="flex items-center justify-between border-b border-slate-800 pb-3">
              <div>
                <h3 className="text-lg font-bold text-slate-100">Chỉnh Sửa Map</h3>
                <p className="text-xs font-mono text-cyan-400">Map ID: #{editingMap.mapId}</p>
              </div>
              <button onClick={() => setEditingMap(null)} className="text-slate-400 hover:text-white">
                <X size={18} />
              </button>
            </div>

            <div className="flex items-center gap-4">
              <div className="w-20 h-20 rounded-xl overflow-hidden bg-slate-800 border border-slate-700 flex items-center justify-center shrink-0">
                {editingMap.thumbnailUrl ? (
                  <img src={editingMap.thumbnailUrl} alt={editingMap.name} className="w-full h-full object-cover" />
                ) : (
                  <ImageIcon size={24} className="text-slate-500" />
                )}
              </div>
              <div className="flex-1 space-y-2">
                <input
                  type="text"
                  placeholder="Link ảnh Cloudinary hoặc URL ngoài"
                  className="input w-full text-xs"
                  value={editingMap.thumbnailUrl || ''}
                  onChange={e => setEditingMap(prev => ({ ...prev, thumbnailUrl: e.target.value }))}
                />
                <label className="btn-ghost inline-flex items-center gap-1.5 text-xs px-3 py-1.5 cursor-pointer">
                  <Upload size={13} />
                  {uploadingThumb ? 'Đang upload...' : 'Upload Ảnh Mới (Cloudinary)'}
                  <input
                    type="file"
                    accept=".png,.jpg,.jpeg,.webp"
                    className="hidden"
                    onChange={e => handleUploadMapThumb(e.target.files?.[0], true)}
                  />
                </label>
              </div>
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="text-xs text-slate-400 block mb-1">Tên Map</label>
                <input
                  type="text"
                  className="input w-full text-sm"
                  value={editingMap.name || ''}
                  onChange={e => setEditingMap(prev => ({ ...prev, name: e.target.value }))}
                />
              </div>
              <div>
                <label className="text-xs text-slate-400 block mb-1">Giá (Coins)</label>
                <input
                  type="number"
                  min={0}
                  className="input w-full text-sm"
                  value={editingMap.price ?? 0}
                  onChange={e => setEditingMap(prev => ({ ...prev, price: e.target.value }))}
                />
              </div>
            </div>

            <label className="flex items-center gap-2 text-sm text-slate-200 cursor-pointer">
              <input
                type="checkbox"
                checked={Boolean(editingMap.isActive)}
                onChange={e => setEditingMap(prev => ({ ...prev, isActive: e.target.checked }))}
              />
              Đang mở bán trong Shop
            </label>

            <div className="flex justify-end gap-2 pt-2 border-t border-slate-800">
              <button onClick={() => setEditingMap(null)} className="btn-ghost text-xs px-4 py-2">
                Hủy
              </button>
              <button
                onClick={handleSaveMapModal}
                disabled={savingId === editingMap.mapId}
                className="btn-primary text-xs px-5 py-2 flex items-center gap-1.5"
              >
                <Save size={14} />
                {savingId === editingMap.mapId ? 'Đang lưu...' : 'Lưu Thay Đổi'}
              </button>
            </div>
          </div>
        </div>
      )}

      <div className="card-glow space-y-3">
        <h3 className="font-semibold text-slate-200 flex items-center gap-2">
          <ShoppingBag size={16} className="text-cyan-400" />
          Danh Mục Map Đang Bán
        </h3>
        <div className="space-y-2">
          {items.map(item => (
            <div key={item.mapId} className="grid grid-cols-1 md:grid-cols-12 gap-3 items-center p-3 rounded-lg bg-slate-800/60 border border-slate-700/50">
              <div className="md:col-span-1 text-xs font-mono text-cyan-400">#{item.mapId}</div>
              <div className="md:col-span-5">
                <input
                  type="text"
                  className="input w-full text-sm"
                  value={item.name}
                  onChange={e => updateField(item.mapId, 'name', e.target.value)}
                />
              </div>
              <div className="md:col-span-2">
                <input
                  type="number"
                  min={0}
                  className="input w-full text-sm font-mono"
                  value={item.price}
                  onChange={e => updateField(item.mapId, 'price', Number(e.target.value))}
                />
              </div>
              <div className="md:col-span-2 flex items-center gap-2 text-xs text-slate-300">
                <input
                  type="checkbox"
                  checked={Boolean(item.isActive)}
                  onChange={e => updateField(item.mapId, 'isActive', e.target.checked)}
                />
                Đang bán
              </div>
              <div className="md:col-span-2 flex justify-end gap-2">
                <button
                  onClick={() => handleSave(item)}
                  disabled={savingId === item.mapId}
                  className="btn-primary flex items-center gap-1.5 text-xs px-3 py-2"
                >
                  <Save size={13} />
                  {savingId === item.mapId ? 'Đang lưu...' : 'Lưu'}
                </button>
                <button
                  onClick={() => handleDelete(item.mapId)}
                  className="btn-ghost text-rose-400 hover:text-rose-300 p-2"
                  title="Xóa Map"
                >
                  <Trash2 size={14} />
                </button>
              </div>
            </div>
          ))}
        </div>
      </div>

      <div className="card-glow space-y-3">
        <h3 className="font-semibold text-slate-200 flex items-center gap-2">
          <Receipt size={16} className="text-violet-400" />
          Lịch Sử Mua Hàng Gần Nhất
        </h3>
        {(txData.items?.length ?? 0) === 0 ? (
          <p className="text-slate-500 text-sm py-6 text-center">Chưa có giao dịch nào.</p>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-xs text-left">
              <thead className="text-slate-400 border-b border-slate-700/60">
                <tr>
                  <th className="py-2 pr-3">Người chơi</th>
                  <th className="py-2 px-2">Vật phẩm</th>
                  <th className="py-2 px-2 text-right">Giá</th>
                  <th className="py-2 px-2 text-right">Số dư (Trước → Sau)</th>
                  <th className="py-2 pl-2 text-right">Thời gian</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-800">
                {txData.items.map(tx => (
                  <tr key={tx.transactionId} className="text-slate-300">
                    <td className="py-2 pr-3 font-medium">{tx.username}</td>
                    <td className="py-2 px-2">{tx.mapName}</td>
                    <td className="py-2 px-2 text-right font-mono text-amber-400">-{tx.price}</td>
                    <td className="py-2 px-2 text-right font-mono text-slate-400">
                      {tx.coinsBefore} → <span className="text-emerald-400">{tx.coinsAfter}</span>
                    </td>
                    <td className="py-2 pl-2 text-right text-slate-400">
                      {tx.purchasedAt ? new Date(tx.purchasedAt).toLocaleString('vi-VN') : '—'}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
      <div className="card-glow space-y-3">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h3 className="font-semibold text-slate-200 flex items-center gap-2">
            <Coins size={16} className="text-emerald-400" />
            Lịch Sử Nạp Coins (PayOS VietQR)
          </h3>
          <div className="flex items-center gap-2">
            <button
              onClick={handleReconcileAll}
              disabled={reconcilingAll}
              className="btn-ghost text-xs flex items-center gap-1.5 px-3 py-1.5 border border-cyan-500/30 text-cyan-300"
            >
              <ShieldCheck size={14} className={reconcilingAll ? 'animate-spin' : ''} />
              {reconcilingAll ? 'Đang đối soát...' : 'Đối soát với PayOS'}
            </button>
            <button
              onClick={handleExportExcel}
              disabled={(payOsData.items?.length ?? 0) === 0}
              className="btn-ghost text-xs flex items-center gap-1.5 px-3 py-1.5 border border-emerald-500/30 text-emerald-300"
            >
              <FileSpreadsheet size={14} />
              Xuất Excel (.xlsx)
            </button>
          </div>
        </div>
        {(payOsData.items?.length ?? 0) === 0 ? (
          <p className="text-slate-500 text-sm py-6 text-center">Chưa có đơn nạp PayOS nào.</p>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-xs text-left">
              <thead className="text-slate-400 border-b border-slate-700/60">
                <tr>
                  <th className="py-2 pr-3">Mã đơn</th>
                  <th className="py-2 px-2">Người chơi</th>
                  <th className="py-2 px-2">Gói</th>
                  <th className="py-2 px-2 text-right">Số tiền (VNĐ)</th>
                  <th className="py-2 px-2 text-right">Coins</th>
                  <th className="py-2 px-2 text-center">Trạng thái</th>
                  <th className="py-2 px-2 text-center">Nguồn</th>
                  <th className="py-2 px-2 text-right">Thời gian</th>
                  <th className="py-2 pl-2 text-right">Đối soát</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-800">
                {payOsData.items.map(order => (
                  <tr key={order.orderCode} className="text-slate-300">
                    <td className="py-2 pr-3 font-mono text-cyan-400">#{order.orderCode}</td>
                    <td className="py-2 px-2 font-medium">{order.username}</td>
                    <td className="py-2 px-2">{order.packageId}</td>
                    <td className="py-2 px-2 text-right font-mono text-emerald-400">{(order.amountVnd ?? 0).toLocaleString()}đ</td>
                    <td className="py-2 px-2 text-right font-mono text-amber-400">+{order.coins}</td>
                    <td className="py-2 px-2 text-center">
                      <span className={`px-2 py-0.5 rounded-full border text-[11px] ${
                        order.status === 'PAID'
                          ? 'bg-emerald-500/10 text-emerald-300 border-emerald-500/30'
                          : order.status === 'EXPIRED' || order.status === 'CANCELLED'
                            ? 'bg-slate-700/50 text-slate-400 border-slate-600/50'
                            : 'bg-amber-500/10 text-amber-300 border-amber-500/30'
                      }`}>
                        {order.status}
                      </span>
                    </td>
                    <td className="py-2 px-2 text-center font-mono text-[11px] text-slate-400">
                      {order.reconciledBy || '—'}
                    </td>
                    <td className="py-2 px-2 text-right text-slate-400">
                      {order.createdAt ? new Date(order.createdAt).toLocaleString('vi-VN') : '—'}
                    </td>
                    <td className="py-2 pl-2 text-right">
                      {order.status !== 'PAID' ? (
                        <button
                          onClick={() => handleReconcileOrder(order.orderCode)}
                          disabled={reconcilingId === order.orderCode}
                          className="text-cyan-400 hover:text-cyan-300 text-xs font-medium"
                        >
                          {reconcilingId === order.orderCode ? '...' : 'Kiểm tra'}
                        </button>
                      ) : (
                        <span className="text-emerald-500 text-xs">✓</span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}
