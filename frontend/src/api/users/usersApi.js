import http from '../http'

export const getCurrentUser = () => {
  return http.get('/users/me')
}

export const updateCurrentUser = (data) => {
  return http.put('/users/me', data)
}

export const getUsers = () => {
  return http.get('/admin/users')
}

export const createUser = (data) => {
  return http.post('/admin/users', data)
}

export const updateUser = (id, data) => {
  return http.put(`/admin/users/${id}`, data)
}

export const deleteUser = (id) => {
  return http.delete(`/admin/users/${id}`)
}

export const updateUserStatus = (id, data) => {
  return http.put(`/admin/users/${id}/status`, data)
}

export const resetUserPassword = (id, data) => {
  return http.put(`/admin/users/${id}/reset-password`, data)
}
