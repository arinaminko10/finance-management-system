import axios from 'axios'
import { useAuthStore } from '@/stores/auth'

const http = axios.create({
  baseURL: 'http://localhost:5207/api',
  headers: {
    'Content-Type': 'application/json'
  }
})

http.interceptors.request.use(config => {
  const auth = useAuthStore()
  console.log(`[HTTP Request] ${config.method?.toUpperCase()} ${config.baseURL}${config.url}`)
  
  if (auth.token) {
    config.headers.Authorization = `Bearer ${auth.token}`
    console.log('[HTTP] Token added to headers')
  } else {
    console.warn('[HTTP] No token found in auth store')
  }
  
  return config
})

http.interceptors.response.use(
  response => {
    console.log(`[HTTP Response] ${response.status} ${response.config.url}`)
    return response
  },
  error => {
    console.error('[HTTP Error]', {
      url: error.config?.url,
      method: error.config?.method,
      status: error.response?.status,
      statusText: error.response?.statusText,
      data: error.response?.data
    })
    
    if (error.response?.status === 401) {
      console.log('[HTTP] Unauthorized, redirecting to login')
      const auth = useAuthStore()
      auth.logout()
      window.location.href = '/login'
    }
    
    return Promise.reject(error)
  }
)

export default http
