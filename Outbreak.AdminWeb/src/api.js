import axios from 'axios';

const API_BASE = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5126';

const api = axios.create({
  baseURL: API_BASE,
  timeout: 15000,
  headers: { 'Content-Type': 'application/json' },
});

// Thêm interceptor để nhét token vào header của mọi request
api.interceptors.request.use(config => {
  const token = localStorage.getItem('admin_token');
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

// ── Admin API helpers ──────────────────────────────────────────────────
export const adminApi = {
  login:        (email, password) => api.post('/api/auth/login', { email, password }).then(r => r.data),
  loginWithGoogle: (idToken)      => api.post('/api/auth/google', { idToken }).then(r => r.data),
  
  getStats:     ()            => api.get('/api/admin/stats').then(r => r.data),
  
  getUsers:     (search, role) => api.get('/api/admin/users', { params: { search, role, limit: 100 } }).then(r => r.data),
  updateRole:   (uid, role)    => api.put(`/api/admin/users/${uid}/role`, { role }),
  toggleBan:    (uid, isBanned)=> api.put(`/api/admin/users/${uid}/ban`, { isBanned }),
  updateUser:   (uid, data)    => api.put(`/api/admin/users/${uid}`, data).then(r => r.data),
  deleteUser:   (uid)          => api.delete(`/api/admin/users/${uid}`).then(r => r.data),
  
  getAiConfig:    ()     => api.get('/api/admin/config/ai').then(r => r.data),
  updateAiConfig: (cfg)  => api.put('/api/admin/config/ai', cfg),
  
  getQuizPool:      (params = {}) => api.get('/api/admin/quiz/pool', { params: { limit: 200, ...params } }).then(r => r.data),
  getEducationalAnalytics: (top = 10) => api.get('/api/admin/educational/analytics', { params: { top } }).then(r => r.data),
  generateBatch:    (count, category) => api.post('/api/admin/quiz/generate-batch', null, { params: { count, category } }).then(r => r.data),
  deleteQuestion:   (contentId) => api.delete(`/api/admin/quiz/${contentId}`),
  
  getItems:     ()             => api.get('/api/admin/items').then(r => r.data),
  createItem:   (data)         => api.post('/api/admin/items', data),
  updateItem:   (itemId, data) => api.put(`/api/admin/items/${itemId}`, data),
  deleteItem:   (itemId)       => api.delete(`/api/admin/items/${itemId}`),
  
  getMatches:   (limit = 20)   => api.get('/api/admin/matches', { params: { limit } }).then(r => r.data),

  getShopItems:        ()           => api.get('/api/admin/shop/items').then(r => r.data),
  createShopItem:      (data)       => api.post('/api/admin/shop/items', data).then(r => r.data),
  updateShopItem:      (mapId, data)=> api.put(`/api/admin/shop/items/${mapId}`, data).then(r => r.data),
  deleteShopItem:      (mapId)      => api.delete(`/api/admin/shop/items/${mapId}`).then(r => r.data),
  getShopCharacters:   ()           => api.get('/api/admin/shop/characters').then(r => r.data),
  createShopCharacter: (data)       => api.post('/api/admin/shop/characters', data).then(r => r.data),
  updateShopCharacter: (id, data)   => api.put(`/api/admin/shop/characters/${id}`, data).then(r => r.data),
  deleteShopCharacter: (id)         => api.delete(`/api/admin/shop/characters/${id}`).then(r => r.data),
  uploadCharacterThumbnail: (file) => {
    const form = new FormData();
    form.append('file', file);
    return api.post('/api/admin/shop/characters/upload-thumbnail', form, {
      headers: { 'Content-Type': 'multipart/form-data' },
    }).then(r => r.data);
  },
  getShopTransactions: (limit = 50) => api.get('/api/admin/shop/transactions', { params: { limit } }).then(r => r.data),
  getPayOsOrders:        (limit = 50) => api.get('/api/admin/shop/payments', { params: { limit } }).then(r => r.data),
  reconcilePayOsOrder:   (orderCode)  => api.post(`/api/admin/shop/payments/${orderCode}/reconcile`).then(r => r.data),
  reconcileAllPayOsOrders: ()         => api.post('/api/admin/shop/payments/reconcile-all').then(r => r.data),
  
  // Sentry Crash & Error Logs
  getSentryLogs: (limit = 30)  => api.get('/api/admin/logs', { params: { limit } }).then(r => r.data),
  getSentryIssueDetail: (issueId) => api.get(`/api/admin/logs/${issueId}/latest`).then(r => r.data),
};

export default api;
