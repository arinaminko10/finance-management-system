import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import axios from 'axios'

export const useAuthStore = defineStore('auth', () => {
  const user = ref(null)
  const token = ref(localStorage.getItem('token'))
  const isInitialized = ref(false)

  const API_URL = 'http://localhost:5207/api'

  const api = axios.create({
    baseURL: API_URL,
    headers: {
      'Content-Type': 'application/json'
    }
  })

  if (token.value) {
    api.defaults.headers.common['Authorization'] = `Bearer ${token.value}`
  }

  const isAuthenticated = computed(() => !!token.value)
  const isAdmin = computed(() => user.value?.role === 'Admin')
  const isManager = computed(() => user.value?.role === 'Manager')
  const isUser = computed(() => user.value?.role === 'User')
  const role = computed(() => user.value?.role || 'User')
  
  // Права доступа
  const canEditUsers = computed(() => isAdmin.value)
  const canCreateSystemCategories = computed(() => isAdmin.value)
  const canViewAllTransactions = computed(() => isAdmin.value || isManager.value)
  const canViewAllBudgets = computed(() => isAdmin.value || isManager.value)
  const canViewAllReports = computed(() => isAdmin.value || isManager.value)
  const canEditOthersData = computed(() => isAdmin.value)
  const isReadOnly = computed(() => isManager.value)

  const initialize = async () => {
    if (token.value) {
      try {
        const response = await api.get('/auth/me')
        user.value = response.data
      } catch (error) {
        console.error('Ошибка при проверке токена:', error)
        clearAuthData()
      }
    }
    isInitialized.value = true
  }

  const login = async (credentials) => {
    try {
      const response = await api.post('/auth/login', credentials)
      
      if (response.data.token) {
        token.value = response.data.token
        user.value = response.data.user
        
        localStorage.setItem('token', token.value)
        api.defaults.headers.common['Authorization'] = `Bearer ${token.value}`
        
        return { success: true, user: response.data.user }
      }
      
      return { success: false, error: 'Ошибка сервера: токен не получен' }
      
    } catch (error) {
      console.error('Login error:', error)
      
      if (error.response) {
        const serverMessage = error.response.data?.message || ''
        
        switch (error.response.status) {
          case 400:
            return { success: false, error: serverMessage || 'Неверный формат данных' }
          case 401:
            return { success: false, error: serverMessage || 'Неверный email или пароль' }
          case 404:
            return { success: false, error: 'Сервер авторизации недоступен' }
          case 500:
            return { success: false, error: serverMessage || 'Внутренняя ошибка сервера. Попробуйте позже.' }
          default:
            return { success: false, error: serverMessage || `Ошибка ${error.response.status}` }
        }
      } else if (error.request) {
        return { success: false, error: 'Не удалось подключиться к серверу. Проверьте интернет-соединение.' }
      } else {
        return { success: false, error: 'Ошибка при отправке запроса' }
      }
    }
  }

  const register = async (userData) => {
    try {
      const response = await api.post('/auth/register', userData)
      
      if (response.data.token) {
        token.value = response.data.token
        user.value = response.data.user
        localStorage.setItem('token', token.value)
        api.defaults.headers.common['Authorization'] = `Bearer ${token.value}`
        
        return { success: true, user: response.data.user }
      }
      
      return { success: false, error: 'Регистрация завершена, но токен не получен' }
      
    } catch (error) {
      console.error('Register error:', error)
      
      if (error.response) {
        const serverMessage = error.response.data?.message || ''
        
        switch (error.response.status) {
          case 400:
            return { success: false, error: serverMessage || 'Неверные данные для регистрации' }
          case 500:
            return { success: false, error: serverMessage || 'Внутренняя ошибка сервера' }
          default:
            return { success: false, error: serverMessage || 'Ошибка регистрации' }
        }
      }
      
      return { success: false, error: 'Ошибка соединения' }
    }
  }

  const logout = async () => {
    try {
      await api.post('/auth/logout', null, {
        timeout: 3000
      })
    } catch (error) {
      console.log('Logout API call completed (optional)')
    } finally {
      clearAuthData()
    }
  }

  const clearAuthData = () => {
    user.value = null
    token.value = null
    localStorage.removeItem('token')
    delete api.defaults.headers.common['Authorization']
  }

  const checkManagerAccess = async () => {
    try {
      const response = await api.get('/auth/check-manager')
      return response.data.isManager === true
    } catch (error) {
      console.error('Ошибка проверки роли менеджера:', error)
      return false
    }
  }

  return {
    user,
    token,
    isAuthenticated,
    isAdmin,
    isManager,
    isUser,
    role,
    isInitialized,
    canEditUsers,
    canCreateSystemCategories,
    canViewAllTransactions,
    canViewAllBudgets,
    canViewAllReports,
    canEditOthersData,
    isReadOnly,
    initialize,
    login,
    register,
    logout,
    clearAuthData,
    checkManagerAccess
  }
})
