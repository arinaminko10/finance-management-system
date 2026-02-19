import apiClient from './axios'

export const authApi = {
  async login(credentials) {
    const response = await apiClient.post('/auth/login', credentials)
    if (response.data.token) {
      localStorage.setItem('token', response.data.token)
      localStorage.setItem('user', JSON.stringify(response.data.user))
    }
    return response.data
  },

  async logout() {
    localStorage.removeItem('token')
    localStorage.removeItem('user')
  },

  async getCurrentUser() {
    try {
      const response = await apiClient.get('/auth/me')
      return response.data
    } catch (error) {
      if (error.response?.status === 401) {
        this.logout()
      }
      throw error
    }
  },

  async register(userData) {
    const response = await apiClient.post('/auth/register', userData)
    return response.data
  }
}

export const login = authApi.login
export const logout = authApi.logout
export const getCurrentUser = authApi.getCurrentUser
export const register = authApi.register

export default authApi