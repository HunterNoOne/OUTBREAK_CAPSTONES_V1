import React, { useState, useEffect } from 'react';
import { adminApi } from '../api';
import { 
  AlertTriangle, RefreshCw, ExternalLink, Cpu, 
  Monitor, User, Clock, ChevronRight, X, Layers, Bug, CheckCircle2,
  Search, ShieldAlert, Wifi, Activity, Terminal
} from 'lucide-react';

export default function PageLogs() {
  const [logs, setLogs] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const [projectInfo, setProjectInfo] = useState('');

  // Bộ lọc & Tìm kiếm
  const [searchTerm, setSearchTerm] = useState('');
  const [levelFilter, setLevelFilter] = useState('all'); // all | error | warning | info

  // Modal xem chi tiết
  const [selectedIssue, setSelectedIssue] = useState(null);
  const [detailData, setDetailData] = useState(null);
  const [detailLoading, setDetailLoading] = useState(false);
  const [detailTab, setDetailTab] = useState('summary'); // 'summary' | 'breadcrumbs' | 'stacktrace' | 'device'
  const [breadcrumbCategory, setBreadcrumbCategory] = useState('all');

  const fetchLogs = async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await adminApi.getSentryLogs(50);
      if (res && res.data) {
        setLogs(res.data);
        setProjectInfo(res.project || '');
      }
    } catch (err) {
      console.error(err);
      setError(err?.response?.data?.error || err.message || 'Không thể tải logs từ server');
    } finally {
      setLoading(false);
    }
  };

  const handleOpenDetail = async (issue) => {
    setSelectedIssue(issue);
    setDetailData(null);
    setDetailLoading(true);
    setDetailTab('summary');
    setBreadcrumbCategory('all');
    try {
      const res = await adminApi.getSentryIssueDetail(issue.id);
      setDetailData(res);
    } catch (err) {
      console.error(err);
    } finally {
      setDetailLoading(false);
    }
  };

  useEffect(() => {
    fetchLogs();
  }, []);

  const formatDate = (isoStr) => {
    if (!isoStr) return 'N/A';
    try {
      const d = new Date(isoStr);
      return d.toLocaleString('vi-VN');
    } catch {
      return isoStr;
    }
  };

  // Lọc logs
  const filteredLogs = logs.filter((item) => {
    const matchSearch = !searchTerm || 
      item.title?.toLowerCase().includes(searchTerm.toLowerCase()) ||
      item.shortId?.toLowerCase().includes(searchTerm.toLowerCase()) ||
      item.culprit?.toLowerCase().includes(searchTerm.toLowerCase());

    const matchLevel = levelFilter === 'all' || item.level?.toLowerCase() === levelFilter.toLowerCase();
    return matchSearch && matchLevel;
  });

  // Phân loại Breadcrumb
  const filteredBreadcrumbs = (detailData?.breadcrumbs || []).filter((b) => {
    if (breadcrumbCategory === 'all') return true;
    const cat = (b.category || b.type || '').toLowerCase();
    if (breadcrumbCategory === 'auth') return cat.includes('auth');
    if (breadcrumbCategory === 'scene') return cat.includes('scene');
    if (breadcrumbCategory === 'network') return cat.includes('network');
    if (breadcrumbCategory === 'gameplay') return cat.includes('gameplay');
    return true;
  });

  const getBreadcrumbBadgeStyle = (category, level) => {
    const cat = (category || '').toLowerCase();
    if (cat.includes('auth')) return 'bg-emerald-500/10 text-emerald-400 border-emerald-500/20';
    if (cat.includes('scene')) return 'bg-sky-500/10 text-sky-400 border-sky-500/20';
    if (cat.includes('network')) return 'bg-amber-500/10 text-amber-400 border-amber-500/20';
    if (level === 'error') return 'bg-rose-500/10 text-rose-400 border-rose-500/20';
    return 'bg-slate-800 text-slate-300 border-slate-700';
  };

  return (
    <div className="space-y-6 p-6">
      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-100 flex items-center gap-2.5">
            <span className="p-2 rounded-xl bg-rose-500/10 border border-rose-500/20 text-rose-400 shadow-inner">
              <Bug size={22} />
            </span>
            Sentry Crash & Game Logs
          </h1>
          <p className="text-sm text-slate-400 mt-1">
            Trung tâm giám sát ngoại lệ, mạng Photon, hành trình người chơi (Breadcrumbs) từ Unity Client.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <button
            onClick={fetchLogs}
            disabled={loading}
            className="px-4 py-2 bg-indigo-600 hover:bg-indigo-500 text-white rounded-lg text-sm font-medium transition-all shadow-sm disabled:opacity-50 flex items-center gap-2"
          >
            <RefreshCw size={15} className={loading ? "animate-spin" : ""} />
            {loading ? 'Đang tải...' : 'Làm mới'}
          </button>
          <a
            href="https://hun-ci.sentry.io/issues/?project=4512446690492416"
            target="_blank"
            rel="noreferrer"
            className="px-3.5 py-2 bg-slate-800 hover:bg-slate-700 text-slate-300 border border-slate-700 rounded-lg text-sm font-medium transition-colors flex items-center gap-1.5"
          >
            <span>Sentry Web</span>
            <ExternalLink size={14} />
          </a>
        </div>
      </div>

      {/* Thông báo lỗi nếu có */}
      {error && (
        <div className="p-4 bg-rose-500/10 border border-rose-500/20 rounded-xl text-rose-400 text-sm flex items-center gap-3">
          <AlertTriangle size={18} />
          <span>{error}</span>
        </div>
      )}

      {/* Thanh tìm kiếm & Bộ lọc tinh gọn */}
      <div className="flex flex-col sm:flex-row items-center justify-between gap-3 bg-slate-900/80 border border-slate-800 p-3 rounded-xl">
        <div className="relative w-full sm:w-80">
          <Search size={16} className="absolute left-3 top-1/2 -translate-y-1/2 text-slate-500" />
          <input
            type="text"
            placeholder="Tìm theo mã lỗi, tên exception, file..."
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            className="w-full pl-9 pr-3 py-1.5 bg-slate-950 border border-slate-800 rounded-lg text-sm text-slate-200 placeholder-slate-500 focus:outline-none focus:border-indigo-500 transition-colors"
          />
        </div>

        <div className="flex items-center gap-2 w-full sm:w-auto justify-end">
          <span className="text-xs text-slate-400">Cấp độ:</span>
          {['all', 'error', 'warning'].map((lvl) => (
            <button
              key={lvl}
              onClick={() => setLevelFilter(lvl)}
              className={`px-3 py-1 rounded-lg text-xs font-semibold uppercase transition-all ${
                levelFilter === lvl
                  ? 'bg-indigo-600 text-white shadow'
                  : 'bg-slate-800 text-slate-400 hover:text-slate-200'
              }`}
            >
              {lvl === 'all' ? 'Tất cả' : lvl}
            </button>
          ))}
        </div>
      </div>

      {/* Danh sách Issues / Crashes */}
      <div className="bg-slate-900 border border-slate-800 rounded-xl overflow-hidden shadow-sm">
        <div className="overflow-x-auto">
          <table className="min-w-full divide-y divide-slate-800">
            <thead className="bg-slate-800/40">
              <tr>
                <th className="px-5 py-3 text-left text-xs font-semibold text-slate-400 uppercase tracking-wider">Mã Sự Cố</th>
                <th className="px-5 py-3 text-left text-xs font-semibold text-slate-400 uppercase tracking-wider">Thông Điệp / Exception</th>
                <th className="px-5 py-3 text-center text-xs font-semibold text-slate-400 uppercase tracking-wider">Cấp Độ</th>
                <th className="px-5 py-3 text-center text-xs font-semibold text-slate-400 uppercase tracking-wider">Lần Gặp</th>
                <th className="px-5 py-3 text-center text-xs font-semibold text-slate-400 uppercase tracking-wider">Users</th>
                <th className="px-5 py-3 text-left text-xs font-semibold text-slate-400 uppercase tracking-wider">Gần Nhất</th>
                <th className="px-5 py-3 text-right text-xs font-semibold text-slate-400 uppercase tracking-wider">Xem</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-800 text-sm">
              {loading && logs.length === 0 ? (
                <tr>
                  <td colSpan="7" className="px-6 py-12 text-center text-slate-500">
                    <RefreshCw className="animate-spin inline mr-2 text-indigo-400" size={18} />
                    Đang nạp dữ liệu crash logs từ Sentry...
                  </td>
                </tr>
              ) : filteredLogs.length === 0 ? (
                <tr>
                  <td colSpan="7" className="px-6 py-12 text-center text-slate-500">
                    <CheckCircle2 className="inline text-emerald-400 mr-2" size={20} />
                    {logs.length === 0 ? 'Tuyệt vời! Không phát hiện Crash hoặc Lỗi nào trong game.' : 'Không có sự cố nào khớp với bộ lọc.'}
                  </td>
                </tr>
              ) : (
                filteredLogs.map((item) => (
                  <tr 
                    key={item.id} 
                    className="hover:bg-slate-800/40 transition-colors cursor-pointer group"
                    onClick={() => handleOpenDetail(item)}
                  >
                    <td className="px-5 py-3.5 whitespace-nowrap font-mono font-bold text-indigo-400 text-xs">
                      {item.shortId || `#${item.id}`}
                    </td>
                    <td className="px-5 py-3.5 max-w-lg">
                      <div className="font-semibold text-slate-200 truncate group-hover:text-indigo-300 transition-colors" title={item.title}>
                        {item.title}
                      </div>
                      {item.culprit && (
                        <div className="text-xs text-slate-500 font-mono mt-0.5 truncate">
                          {item.culprit}
                        </div>
                      )}
                    </td>
                    <td className="px-5 py-3.5 whitespace-nowrap text-center">
                      <span
                        className={`inline-flex items-center px-2 py-0.5 rounded text-[11px] font-bold uppercase border ${
                          item.level === 'fatal' || item.level === 'error'
                            ? 'bg-rose-500/10 text-rose-400 border-rose-500/20'
                            : item.level === 'warning'
                            ? 'bg-amber-500/10 text-amber-400 border-amber-500/20'
                            : 'bg-blue-500/10 text-blue-400 border-blue-500/20'
                        }`}
                      >
                        {item.level}
                      </span>
                    </td>
                    <td className="px-5 py-3.5 whitespace-nowrap text-center font-bold text-slate-200 text-xs">
                      {item.count}
                    </td>
                    <td className="px-5 py-3.5 whitespace-nowrap text-center text-slate-400 text-xs">
                      {item.userCount}
                    </td>
                    <td className="px-5 py-3.5 whitespace-nowrap text-slate-400 text-xs">
                      {formatDate(item.lastSeen)}
                    </td>
                    <td className="px-5 py-3.5 whitespace-nowrap text-right">
                      <button
                        onClick={(e) => {
                          e.stopPropagation();
                          handleOpenDetail(item);
                        }}
                        className="px-2.5 py-1 bg-slate-800 hover:bg-indigo-600 text-slate-300 hover:text-white rounded-md text-xs font-medium transition-all inline-flex items-center gap-1"
                      >
                        <span>Chi tiết</span>
                        <ChevronRight size={13} />
                      </button>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      </div>

      {/* MODAL CHI TIẾT SỰ CỐ - ĐƯỢC THIẾT KẾ GỌN GÀNG, TRỰC QUAN */}
      {selectedIssue && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/75 backdrop-blur-sm animate-in fade-in duration-150">
          <div className="bg-slate-900 border border-slate-700/80 rounded-2xl w-full max-w-4xl max-h-[88vh] flex flex-col shadow-2xl overflow-hidden">
            
            {/* Modal Header */}
            <div className="px-6 py-4 border-b border-slate-800 flex items-center justify-between gap-4 bg-slate-950/40">
              <div className="flex-1 min-w-0">
                <div className="flex items-center gap-2 mb-1">
                  <span className="font-mono text-xs px-2 py-0.5 rounded bg-indigo-500/20 text-indigo-300 font-bold">
                    {selectedIssue.shortId || `#${selectedIssue.id}`}
                  </span>
                  <span className="text-[10px] px-2 py-0.5 rounded uppercase font-bold bg-rose-500/20 text-rose-300">
                    {selectedIssue.level}
                  </span>
                  <span className="text-xs text-slate-500">
                    Gần nhất: {formatDate(selectedIssue.lastSeen)}
                  </span>
                </div>
                <h2 className="text-base font-bold text-slate-100 truncate" title={selectedIssue.title}>
                  {selectedIssue.title}
                </h2>
              </div>
              <div className="flex items-center gap-2">
                <a
                  href={selectedIssue.permalink}
                  target="_blank"
                  rel="noreferrer"
                  className="p-1.5 text-slate-400 hover:text-slate-200 hover:bg-slate-800 rounded-lg transition-colors"
                  title="Mở trên Sentry Web"
                >
                  <ExternalLink size={16} />
                </a>
                <button
                  onClick={() => setSelectedIssue(null)}
                  className="p-1.5 text-slate-400 hover:text-rose-400 hover:bg-slate-800 rounded-lg transition-colors"
                >
                  <X size={18} />
                </button>
              </div>
            </div>

            {/* Modal Navigation Tabs */}
            <div className="flex items-center gap-1 px-6 border-b border-slate-800 bg-slate-950/20 text-xs">
              <button
                onClick={() => setDetailTab('summary')}
                className={`py-3 px-3 font-semibold border-b-2 transition-colors flex items-center gap-1.5 ${
                  detailTab === 'summary'
                    ? 'border-indigo-500 text-indigo-400'
                    : 'border-transparent text-slate-400 hover:text-slate-200'
                }`}
              >
                <Activity size={14} /> Tổng quan & Người chơi
              </button>
              <button
                onClick={() => setDetailTab('breadcrumbs')}
                className={`py-3 px-3 font-semibold border-b-2 transition-colors flex items-center gap-1.5 ${
                  detailTab === 'breadcrumbs'
                    ? 'border-indigo-500 text-indigo-400'
                    : 'border-transparent text-slate-400 hover:text-slate-200'
                }`}
              >
                <Clock size={14} /> Dòng thời gian ({detailData?.breadcrumbs?.length || 0})
              </button>
              <button
                onClick={() => setDetailTab('stacktrace')}
                className={`py-3 px-3 font-semibold border-b-2 transition-colors flex items-center gap-1.5 ${
                  detailTab === 'stacktrace'
                    ? 'border-indigo-500 text-indigo-400'
                    : 'border-transparent text-slate-400 hover:text-slate-200'
                }`}
              >
                <Terminal size={14} /> Mã lỗi StackTrace
              </button>
              <button
                onClick={() => setDetailTab('device')}
                className={`py-3 px-3 font-semibold border-b-2 transition-colors flex items-center gap-1.5 ${
                  detailTab === 'device'
                    ? 'border-indigo-500 text-indigo-400'
                    : 'border-transparent text-slate-400 hover:text-slate-200'
                }`}
              >
                <Monitor size={14} /> Thiết bị & Phần cứng
              </button>
            </div>

            {/* Modal Content Body */}
            <div className="p-6 overflow-y-auto flex-1 space-y-4">
              {detailLoading ? (
                <div className="py-16 text-center text-slate-400 text-sm">
                  <RefreshCw className="animate-spin inline mr-2 text-indigo-400" size={18} />
                  Đang nạp chi tiết từ Sentry API...
                </div>
              ) : !detailData ? (
                <div className="text-center py-12 text-slate-500 text-sm">
                  Chưa thể nạp dữ liệu chi tiết cho sự cố này.
                </div>
              ) : (
                <>
                  {/* TAB 1: TỔNG QUAN & USER GẶP LỖI */}
                  {detailTab === 'summary' && (
                    <div className="space-y-4 text-xs">
                      {/* Box thông tin Người chơi */}
                      <div className="bg-slate-950/70 border border-slate-800 rounded-xl p-4">
                        <div className="flex items-center gap-2 text-indigo-400 font-bold text-sm mb-3">
                          <User size={16} /> Thông tin Người Chơi gặp lỗi
                        </div>
                        <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                          <div className="bg-slate-900/60 p-3 rounded-lg border border-slate-800">
                            <span className="text-slate-500 block mb-1">Username / Tên hiển thị:</span>
                            <span className="text-slate-100 font-semibold text-sm">
                              {detailData.user?.username || detailData.tags?.['user.name'] || 'Chưa định danh (Guest)'}
                            </span>
                          </div>
                          <div className="bg-slate-900/60 p-3 rounded-lg border border-slate-800">
                            <span className="text-slate-500 block mb-1">User ID / UID:</span>
                            <span className="text-slate-100 font-mono text-xs truncate block" title={detailData.user?.id}>
                              {detailData.user?.id || 'anonymous'}
                            </span>
                          </div>
                          <div className="bg-slate-900/60 p-3 rounded-lg border border-slate-800">
                            <span className="text-slate-500 block mb-1">Scene xảy ra lỗi:</span>
                            <span className="text-amber-400 font-bold text-sm">
                              {detailData.tags?.current_scene || detailData.tags?.scene || 'N/A'}
                            </span>
                          </div>
                        </div>
                      </div>

                      {/* Box tóm tắt nguyên nhân lỗi */}
                      <div className="bg-slate-950/70 border border-slate-800 rounded-xl p-4">
                        <span className="text-slate-400 font-bold block mb-2 text-sm">Mô tả sự cố:</span>
                        <div className="bg-slate-900/90 p-3 rounded-lg border border-slate-800 font-mono text-slate-200">
                          {detailData.formattedMessage?.formatted || detailData.message || selectedIssue.title}
                        </div>
                      </div>

                      {/* Tags phân loại */}
                      {detailData.tags && Object.keys(detailData.tags).length > 0 && (
                        <div className="bg-slate-950/70 border border-slate-800 rounded-xl p-4">
                          <span className="text-slate-400 font-bold block mb-2.5">Các thẻ phân loại (Tags):</span>
                          <div className="flex flex-wrap gap-2">
                            {Object.entries(detailData.tags).map(([k, v]) => (
                              <div key={k} className="px-2.5 py-1 rounded bg-slate-900 border border-slate-800 text-[11px]">
                                <span className="text-slate-500 mr-1">{k}:</span>
                                <span className="text-slate-200 font-medium">{String(v)}</span>
                              </div>
                            ))}
                          </div>
                        </div>
                      )}
                    </div>
                  )}

                  {/* TAB 2: DÒNG THỜI GIAN BREADCRUMBS (CỰC KỲ TRỰC QUAN) */}
                  {detailTab === 'breadcrumbs' && (
                    <div className="space-y-3">
                      {/* Filter category */}
                      <div className="flex items-center gap-1.5 pb-2 border-b border-slate-800 text-xs">
                        <span className="text-slate-400 mr-1">Lọc sự kiện:</span>
                        {[
                          { id: 'all', label: 'Tất cả' },
                          { id: 'auth', label: 'Đăng nhập / Thoát' },
                          { id: 'scene', label: 'Chuyển Scene' },
                          { id: 'network', label: 'Mạng Photon' }
                        ].map((c) => (
                          <button
                            key={c.id}
                            onClick={() => setBreadcrumbCategory(c.id)}
                            className={`px-2.5 py-1 rounded text-[11px] font-medium transition-colors ${
                              breadcrumbCategory === c.id
                                ? 'bg-indigo-600 text-white'
                                : 'bg-slate-800 text-slate-400 hover:text-slate-200'
                            }`}
                          >
                            {c.label}
                          </button>
                        ))}
                      </div>

                      {filteredBreadcrumbs.length === 0 ? (
                        <p className="text-slate-500 text-center py-8 text-xs">Không có breadcrumb nào phù hợp.</p>
                      ) : (
                        <div className="relative pl-6 border-l-2 border-slate-800 space-y-4 my-2">
                          {filteredBreadcrumbs.map((b, bi) => (
                            <div key={bi} className="relative group text-xs">
                              {/* Dot marker */}
                              <div className="absolute -left-[31px] top-1.5 w-2.5 h-2.5 rounded-full bg-slate-700 group-hover:bg-indigo-400 transition-colors" />

                              <div className="bg-slate-950/80 border border-slate-800 p-3 rounded-xl hover:border-slate-700 transition-colors">
                                <div className="flex items-center justify-between gap-2 mb-1">
                                  <span className={`px-2 py-0.5 rounded text-[10px] font-bold uppercase border ${getBreadcrumbBadgeStyle(b.category, b.level)}`}>
                                    {b.category || b.type || 'system'}
                                  </span>
                                  <span className="text-[11px] text-slate-500 font-mono">
                                    {formatDate(b.timestamp)}
                                  </span>
                                </div>
                                <p className="text-slate-200 font-medium mt-1">{b.message}</p>
                                {b.data && Object.keys(b.data).length > 0 && (
                                  <div className="mt-2 bg-slate-900/90 p-2.5 rounded-lg border border-slate-800/80 text-[11px] font-mono text-slate-400">
                                    {Object.entries(b.data).map(([dk, dv]) => (
                                      <div key={dk} className="flex gap-2">
                                        <span className="text-slate-500">{dk}:</span>
                                        <span className="text-indigo-300">{String(dv)}</span>
                                      </div>
                                    ))}
                                  </div>
                                )}
                              </div>
                            </div>
                          ))}
                        </div>
                      )}
                    </div>
                  )}

                  {/* TAB 3: MÃ LỖI STACKTRACE */}
                  {detailTab === 'stacktrace' && (
                    <div className="space-y-4 text-xs font-mono">
                      {detailData.exception?.values ? (
                        detailData.exception.values.map((exc, i) => (
                          <div key={i} className="bg-slate-950 border border-slate-800 rounded-xl p-4">
                            <div className="text-rose-400 font-bold text-sm mb-1">
                              {exc.type}: {exc.value}
                            </div>
                            <div className="text-slate-500 mb-3 text-[11px]">Module: {exc.module}</div>
                            <div className="space-y-1.5 border-t border-slate-800/80 pt-3">
                              {exc.stacktrace?.frames?.slice().reverse().map((f, fi) => (
                                <div key={fi} className="p-2 rounded bg-slate-900/60 border border-slate-800/40">
                                  <div className="text-slate-200 font-semibold">{f.function || '(anonymous)'}</div>
                                  <div className="text-slate-500 text-[11px] mt-0.5">
                                    {f.filename}:{f.lineno} {f.package ? `(${f.package})` : ''}
                                  </div>
                                </div>
                              ))}
                            </div>
                          </div>
                        ))
                      ) : (
                        <div className="bg-slate-950 border border-slate-800 p-4 rounded-xl text-slate-300">
                          {detailData.formattedMessage?.formatted || detailData.message || 'Không có stacktrace chi tiết.'}
                        </div>
                      )}
                    </div>
                  )}

                  {/* TAB 4: THIẾT BỊ & PHẦN CỨNG */}
                  {detailTab === 'device' && (
                    <div className="grid grid-cols-1 md:grid-cols-2 gap-4 text-xs">
                      <div className="bg-slate-950 border border-slate-800 rounded-xl p-4 space-y-2.5">
                        <div className="flex items-center gap-2 text-indigo-400 font-bold text-sm mb-3">
                          <Cpu size={16} /> Thiết bị & Hệ điều hành
                        </div>
                        <div className="flex justify-between border-b border-slate-800 py-1.5">
                          <span className="text-slate-500">Hệ điều hành:</span>
                          <span className="text-slate-200 font-semibold">{detailData.contexts?.os?.name || 'Windows'} {detailData.contexts?.os?.version || ''}</span>
                        </div>
                        <div className="flex justify-between border-b border-slate-800 py-1.5">
                          <span className="text-slate-500">Dòng máy:</span>
                          <span className="text-slate-200 font-semibold">{detailData.contexts?.device?.model || detailData.contexts?.device?.name || 'PC Standalone'}</span>
                        </div>
                        <div className="flex justify-between border-b border-slate-800 py-1.5">
                          <span className="text-slate-500">Bộ nhớ RAM:</span>
                          <span className="text-slate-200 font-semibold">{detailData.contexts?.device?.memory_size ? `${detailData.contexts?.device?.memory_size} MB` : 'N/A'}</span>
                        </div>
                      </div>

                      <div className="bg-slate-950 border border-slate-800 rounded-xl p-4 space-y-2.5">
                        <div className="flex items-center gap-2 text-emerald-400 font-bold text-sm mb-3">
                          <Monitor size={16} /> Card đồ họa (GPU)
                        </div>
                        <div className="flex justify-between border-b border-slate-800 py-1.5">
                          <span className="text-slate-500">Tên GPU:</span>
                          <span className="text-slate-200 font-semibold">{detailData.contexts?.gpu?.name || 'N/A'}</span>
                        </div>
                        <div className="flex justify-between border-b border-slate-800 py-1.5">
                          <span className="text-slate-500">Dung lượng VRAM:</span>
                          <span className="text-slate-200 font-semibold">{detailData.contexts?.gpu?.memory_size ? `${detailData.contexts?.gpu?.memory_size} MB` : 'N/A'}</span>
                        </div>
                        <div className="flex justify-between border-b border-slate-800 py-1.5">
                          <span className="text-slate-500">API Đồ họa:</span>
                          <span className="text-slate-200 font-semibold">{detailData.contexts?.gpu?.api_type || 'DirectX / Vulkan'}</span>
                        </div>
                      </div>
                    </div>
                  )}
                </>
              )}
            </div>

            {/* Modal Footer */}
            <div className="px-6 py-3 border-t border-slate-800 flex justify-end bg-slate-950/40">
              <button
                onClick={() => setSelectedIssue(null)}
                className="px-4 py-1.5 bg-slate-800 hover:bg-slate-700 text-slate-200 rounded-lg text-xs font-semibold transition-colors"
              >
                Đóng
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
