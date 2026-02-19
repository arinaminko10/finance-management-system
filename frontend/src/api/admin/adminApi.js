import http from '../http'

export const getAdminUsers = () => {
  return http.get('/admin/users')
}

export const getAdminStats = () => {
  return http.get('/admin/stats')
}

export const updateUserRole = (userId, role) => {
  return http.put(`/admin/users/${userId}/role`, { role })
}

export const seedDefaultCategories = () => {
  return http.post('/admin/seed-categories')
}
