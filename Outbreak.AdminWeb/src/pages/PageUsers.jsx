import { useState, useEffect, useCallback } from 'react';
import { Search, RefreshCw, Ban, UserCheck, Edit3, Trash2, Save, X } from 'lucide-react';
import { adminApi } from '../api';

const ROLE_OPTIONS = ['All', 'Admin', 'Manager', 'Player'];

export default function PageUsers() {
  const [users, setUsers]       = useState([]);
  const [loading, setLoading]   = useState(true);
  const [search, setSearch]     = useState('');
  const [roleFilter, setRoleFilter] = useState('All');
  const [saving, setSaving]     = useState(null);
  const [editingUser, setEditingUser] = useState(null);
  const [toast, setToast] = useState(null);

  const showToast = (message, type = 'success') => {
    setToast({ message, type });
    setTimeout(() => setToast(null), 3000);
  };

  const loadUsers = useCallback(async () => {
    setLoading(true);
    try {
      const data = await adminApi.getUsers(search || undefined, roleFilter === 'All' ? undefined : roleFilter);
      setUsers(data);
    } catch (e) {
      console.error(e);
    } finally {
      setLoading(false);
    }
  }, [search, roleFilter]);

  useEffect(() => { loadUsers(); }, []);

  const handleRoleChange = async (uid, newRole) => {
    setSaving(uid + ':role');
    await adminApi.updateRole(uid, newRole);
    setUsers(prev => prev.map(u => u.uid === uid ? { ...u, role: newRole } : u));
    setSaving(null);
  };

  const handleBanToggle = async (uid, isBanned) => {
    setSaving(uid + ':ban');
    try {
      await adminApi.toggleBan(uid, !isBanned);
      setUsers(prev => prev.map(u => u.uid === uid ? { ...u, isBanned: !isBanned } : u));
      showToast(!isBanned ? 'Đã khóa tài khoản' : 'Đã mở khóa tài khoản');
    } catch {
      showToast('Cập nhật trạng thái khóa thất bại', 'error');
    } finally {
      setSaving(null);
    }
  };

  const handleSaveUserModal = async () => {
    if (!editingUser || !editingUser.username.trim()) {
      showToast('Username không được để trống', 'error');
      return;
    }
    setSaving(editingUser.uid + ':edit');
    try {
      const updated = await adminApi.updateUser(editingUser.uid, {
        username: editingUser.username.trim(),
        coins: Math.max(0, Number(editingUser.coins) || 0),
        role: editingUser.role,
        isBanned: Boolean(editingUser.isBanned),
      });
      setUsers(prev => prev.map(u => u.uid === editingUser.uid ? { ...u, ...updated } : u));
      setEditingUser(null);
      showToast('Đã cập nhật thông tin người dùng!');
    } catch (err) {
      showToast(err?.response?.data?.error || 'Cập nhật thất bại', 'error');
    } finally {
      setSaving(null);
    }
  };

  const handleDeleteUser = async (user) => {
    if (!confirm(`Xóa tài khoản "${user.username}" (${user.email}) khỏi hệ thống?`)) return;
    setSaving(user.uid + ':delete');
    try {
      await adminApi.deleteUser(user.uid);
      setUsers(prev => prev.filter(u => u.uid !== user.uid));
      showToast(`Đã xóa tài khoản ${user.username}`);
    } catch (err) {
      showToast(err?.response?.data?.error || 'Xóa tài khoản thất bại', 'error');
    } finally {
      setSaving(null);
    }
  };

  return (
    <div className="p-6 space-y-5">
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold text-slate-100">Quản Lý Người Dùng</h1>
        <button onClick={loadUsers} className="btn-ghost flex items-center gap-2">
          <RefreshCw size={14} className={loading ? 'animate-spin' : ''} />
          Làm mới
        </button>
      </div>

      {/* Filters */}
      <div className="flex flex-col sm:flex-row gap-3">
        <div className="relative flex-1">
          <Search size={15} className="absolute left-3 top-1/2 -translate-y-1/2 text-slate-500" />
          <input
            placeholder="Tìm theo username, email..."
            className="input pl-9"
            value={search}
            onChange={e => setSearch(e.target.value)}
            onKeyDown={e => e.key === 'Enter' && loadUsers()}
          />
        </div>
        <div className="flex gap-2">
          {ROLE_OPTIONS.map(r => (
            <button
              key={r}
              onClick={() => setRoleFilter(r)}
              className={`px-3 py-1.5 rounded-lg text-sm font-medium transition-all ${
                roleFilter === r
                  ? 'bg-cyan-500/20 text-cyan-400 border border-cyan-500/30'
                  : 'bg-slate-800 text-slate-400 border border-slate-700 hover:border-slate-600'
              }`}
            >
              {r}
            </button>
          ))}
        </div>
        <button onClick={loadUsers} className="btn-primary">Tìm</button>
      </div>

      {/* Table */}
      <div className="card-glow overflow-hidden">
        <div className="overflow-x-auto">
          <table className="w-full">
            <thead className="bg-slate-900/50">
              <tr>
                <th className="table-header text-left">Người Dùng</th>
                <th className="table-header text-left">Email</th>
                <th className="table-header text-center">Role</th>
                <th className="table-header text-center">Coins</th>
                <th className="table-header text-center">Trạng Thái</th>
                <th className="table-header text-center">Thao Tác</th>
              </tr>
            </thead>
            <tbody>
              {loading ? (
                <tr><td colSpan={6} className="table-cell text-center text-slate-500 py-12">Đang tải...</td></tr>
              ) : users.length === 0 ? (
                <tr><td colSpan={6} className="table-cell text-center text-slate-500 py-12">Không tìm thấy người dùng</td></tr>
              ) : users.map(user => (
                <tr key={user.uid} className="table-row">
                  <td className="table-cell">
                    <div className="flex items-center gap-3">
                      <img src={user.avatarUrl} alt="" className="w-8 h-8 rounded-full bg-slate-700 object-cover" onError={e => e.target.src = `https://api.dicebear.com/7.x/pixel-art/svg?seed=${user.username}`} />
                      <div>
                        <p className="font-medium text-slate-200 text-sm">{user.username}</p>
                        <p className="text-xs text-slate-500 font-mono">{user.uid.slice(0,12)}…</p>
                      </div>
                    </div>
                  </td>
                  <td className="table-cell text-slate-400">{user.email}</td>
                  <td className="table-cell text-center">
                    <select
                      className="bg-slate-900 border border-slate-700 rounded-md px-2 py-1 text-xs text-slate-300 focus:outline-none focus:border-cyan-500 cursor-pointer"
                      value={user.role}
                      onChange={e => handleRoleChange(user.uid, e.target.value)}
                      disabled={saving === user.uid + ':role'}
                    >
                      <option value="Player">Player</option>
                      <option value="Manager">Manager</option>
                      <option value="Admin">Admin</option>
                    </select>
                  </td>
                  <td className="table-cell text-center">
                    <span className="text-amber-300 font-semibold">{user.coins ?? 0}</span>
                  </td>
                  <td className="table-cell text-center">
                    {user.isBanned
                      ? <span className="badge-banned">Đã Khóa</span>
                      : <span className="badge-active">Hoạt Động</span>}
                  </td>
                  <td className="table-cell text-center">
                    <div className="flex items-center justify-center gap-1.5">
                      <button
                        onClick={() => setEditingUser({ ...user })}
                        className="btn-primary text-xs px-2.5 py-1 flex items-center gap-1"
                      >
                        <Edit3 size={12} />
                        Sửa
                      </button>
                      <button
                        onClick={() => handleBanToggle(user.uid, user.isBanned)}
                        disabled={saving === user.uid + ':ban'}
                        className={user.isBanned ? 'btn-ghost text-xs' : 'btn-danger text-xs'}
                      >
                        {user.isBanned ? <><UserCheck size={12} className="inline mr-1"/>Mở</> : <><Ban size={12} className="inline mr-1"/>Khóa</>}
                      </button>
                      <button
                        onClick={() => handleDeleteUser(user)}
                        disabled={saving === user.uid + ':delete'}
                        className="btn-ghost text-xs px-2 py-1 text-rose-400 hover:text-rose-300"
                        title="Xóa tài khoản"
                      >
                        <Trash2 size={13} />
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        {!loading && (
          <div className="px-4 py-2.5 border-t border-slate-700/50 text-xs text-slate-500">
            Hiển thị {users.length} người dùng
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

      {editingUser && (
        <div className="fixed inset-0 z-50 bg-black/70 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="w-full max-w-md bg-slate-900 border border-cyan-500/40 rounded-2xl p-5 space-y-4 shadow-2xl">
            <div className="flex items-center justify-between border-b border-slate-800 pb-3">
              <div>
                <h3 className="text-lg font-bold text-slate-100">Chỉnh Sửa Người Dùng</h3>
                <p className="text-xs text-slate-400">{editingUser.email}</p>
              </div>
              <button onClick={() => setEditingUser(null)} className="text-slate-400 hover:text-white">
                <X size={18} />
              </button>
            </div>

            <div className="space-y-3">
              <div>
                <label className="text-xs text-slate-400 block mb-1">Username</label>
                <input
                  type="text"
                  className="input w-full text-sm"
                  value={editingUser.username || ''}
                  onChange={e => setEditingUser(prev => ({ ...prev, username: e.target.value }))}
                />
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="text-xs text-slate-400 block mb-1">Coins</label>
                  <input
                    type="number"
                    min={0}
                    className="input w-full text-sm font-mono"
                    value={editingUser.coins ?? 0}
                    onChange={e => setEditingUser(prev => ({ ...prev, coins: e.target.value }))}
                  />
                </div>
                <div>
                  <label className="text-xs text-slate-400 block mb-1">Role</label>
                  <select
                    className="input w-full text-sm"
                    value={editingUser.role || 'Player'}
                    onChange={e => setEditingUser(prev => ({ ...prev, role: e.target.value }))}
                  >
                    <option value="Player">Player</option>
                    <option value="Manager">Manager</option>
                    <option value="Admin">Admin</option>
                  </select>
                </div>
              </div>

              <label className="flex items-center gap-2 text-sm text-slate-200 cursor-pointer pt-1">
                <input
                  type="checkbox"
                  checked={Boolean(editingUser.isBanned)}
                  onChange={e => setEditingUser(prev => ({ ...prev, isBanned: e.target.checked }))}
                />
                Khóa tài khoản (tự kick nếu đang online)
              </label>
            </div>

            <div className="flex justify-end gap-2 pt-2 border-t border-slate-800">
              <button onClick={() => setEditingUser(null)} className="btn-ghost text-xs px-4 py-2">
                Hủy
              </button>
              <button
                onClick={handleSaveUserModal}
                disabled={saving === editingUser.uid + ':edit'}
                className="btn-primary text-xs px-5 py-2 flex items-center gap-1.5"
              >
                <Save size={14} />
                {saving === editingUser.uid + ':edit' ? 'Đang lưu...' : 'Lưu Thay Đổi'}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
