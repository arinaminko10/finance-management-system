import http from '../http'

export const getCategories = (endpoint = '/categories') => {
  return http.get(endpoint)
}

export const createCategory = (data) => {
  return http.post('/categories', data)
}

export const deleteCategory = (id) => {
  return http.delete(`/categories/${id}`)
}

export const updateCategory = (id, data) => {
  return http.put(`/categories/${id}`, data)
}

export const getCategoryById = (id) => {
  return http.get(`/categories/${id}`)
}

export const getCategoriesByUser = (userId) => {
  return http.get(`/categories/by-user/${userId}`)
}

export const getSystemCategories = () => {
  return http.get('/categories/system')
}
