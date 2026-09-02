import { useState, useEffect, useCallback } from 'react';
import { Search, RefreshCw, Shield, Ban, UserCheck, Edit2, ChevronDown, X } from 'lucide-react';
import { adminApi } from '../api';

const ROLE_OPTIONS = ['All', 'Admin', 'Manager', 'Player'];

const RoleBadge = ({ role }) => {
  const map = {
    Admin:   'badge-admin',
    Manager: 'badge-manager',
    Player:  'badge-player',
  };
  return <span className={map[role] || 'badge-player'}>{role}</span>;
};

function EloEditModal({ user, onClose, onSave }) {
  const [elo, setElo] = useState(user.eloRating ?? 1000);
  const [saving, setSaving] = useState(false);
  const handleSave = async () => {
    setSaving(true);
    await onSave(parseFloat(elo));
    setSaving(false);
    onClose();
  };
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/60">
      <div className="card w-80">
        <div className="flex items-center justify-between mb-4">
          <h3 className="font-semibold text-slate-100">Chỉnh ELO — {user.username}</h3>
          <button onClick={onClose}><X size={16} className="text-slate-400" /></button>
        </div>
        <input type="number" value={elo} onChange={e => setElo(e.target.value)} className="input mb-4" min={0} max={5000} />
        <div className="flex gap-2">
          <button onClick={onClose} className="btn-ghost flex-1">Hủy</button>
          <button onClick={handleSave} disabled={saving} className="btn-primary flex-1">
            {saving ? 'Đang lưu...' : 'Lưu'}
          </button>
        </div>
      </div>
    </div>
  );
}

export default function PageUsers() {
  const [users, setUsers]       = useState([]);
  const [loading, setLoading]   = useState(true);
  const [search, setSearch]     = useState('');
  const [roleFilter, setRoleFilter] = useState('All');
  const [editEloUser, setEditEloUser] = useState(null);
  const [saving, setSaving]     = useState(null);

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
    await adminApi.toggleBan(uid, !isBanned);
    setUsers(prev => prev.map(u => u.uid === uid ? { ...u, isBanned: !isBanned } : u));
    setSaving(null);
  };

  const handleEloSave = async (elo) => {
    await adminApi.updateElo(editEloUser.uid, elo);
    setUsers(prev => prev.map(u => u.uid === editEloUser.uid ? { ...u, eloRating: elo } : u));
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
                <th className="table-header text-center">ELO</th>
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
                    <div className="flex items-center justify-center gap-1">
                      <span className="text-amber-300 font-semibold">{Math.round(user.eloRating)}</span>
                      <button onClick={() => setEditEloUser(user)} className="text-slate-500 hover:text-slate-300">
                        <Edit2 size={12} />
                      </button>
                    </div>
                  </td>
                  <td className="table-cell text-center">
                    {user.isBanned
                      ? <span className="badge-banned">Đã Khóa</span>
                      : <span className="badge-active">Hoạt Động</span>}
                  </td>
                  <td className="table-cell text-center">
                    <button
                      onClick={() => handleBanToggle(user.uid, user.isBanned)}
                      disabled={saving === user.uid + ':ban'}
                      className={user.isBanned ? 'btn-ghost text-xs' : 'btn-danger text-xs'}
                    >
                      {user.isBanned ? <><UserCheck size={12} className="inline mr-1"/>Mở Khóa</> : <><Ban size={12} className="inline mr-1"/>Khóa</>}
                    </button>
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

      {editEloUser && (
        <EloEditModal user={editEloUser} onClose={() => setEditEloUser(null)} onSave={handleEloSave} />
      )}
    </div>
  );
}
