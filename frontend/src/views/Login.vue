<template>
  <div class="login-container">
    <div class="login-card">
      <h1>Финансовый учет</h1>
      
      <form @submit.prevent="handleLogin" class="login-form">
        <div class="form-group">
          <label>Логин (email)</label>
          <input 
            v-model="credentials.email" 
            type="email" 
            placeholder="user@example.com"
            required
            class="form-input"
            :class="{ 'input-error': fieldErrors.email }"
            @input="clearFieldError('email')"
          />
          <p v-if="fieldErrors.email" class="field-error">{{ fieldErrors.email }}</p>
        </div>
        
        <div class="form-group password-group">
          <label>Пароль</label>
          <div class="password-wrapper">
            <input 
              v-model="credentials.password" 
              :type="showPassword ? 'text' : 'password'" 
              placeholder="••••••••"
              required
              class="form-input password-input"
              :class="{ 'input-error': fieldErrors.password }"
              @input="clearFieldError('password')"
            />
            <button 
              type="button" 
              class="password-toggle"
              @click="togglePasswordVisibility"
              tabindex="-1"
              :title="showPassword ? 'Скрыть пароль' : 'Показать пароль'"
            >
              <span v-if="showPassword" class="toggle-icon">👁️</span>
              <span v-else class="toggle-icon">👁️‍🗨️</span>
            </button>
          </div>
          <p v-if="fieldErrors.password" class="field-error">{{ fieldErrors.password }}</p>
        </div>
        
        <button type="submit" :disabled="loading" class="login-btn">
          <span v-if="loading" class="btn-loading"></span>
          <span v-else>Войти</span>
        </button>
       
        <div v-if="error" class="error-card">
          <div class="error-icon">⚠️</div>
          <div class="error-content">
            <h4>Ошибка входа</h4>
            <p>{{ error }}</p>
            <ul v-if="errorTips.length" class="error-tips">
              <li v-for="tip in errorTips" :key="tip">{{ tip }}</li>
            </ul>
          </div>
        </div>
        
        <p class="register-link">
          Нет аккаунта? 
          <router-link to="/register">Зарегистрироваться</router-link>
        </p>
      </form>
    </div>
  </div>
</template>

<script setup>
import { ref, computed } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'

const router = useRouter()
const authStore = useAuthStore()

const credentials = ref({
  email: '',
  password: ''
})
const loading = ref(false)
const error = ref('')
const showPassword = ref(false)
const fieldErrors = ref({
  email: '',
  password: ''
})

const errorTips = computed(() => {
  if (!error.value) return []
  
  const tips = []
  
  if (error.value.includes('email')) {
    tips.push('Проверьте правильность email адреса')
    tips.push('Email должен содержать @ и домен (например, user@example.com)')
  }
  
  if (error.value.includes('парол')) {
    tips.push('Пароль должен быть не менее 6 символов')
    tips.push('Проверьте раскладку клавиатуры (Caps Lock)')
    tips.push('Попробуйте сбросить пароль, если забыли')
  }
  
  if (error.value.includes('сервер') || error.value.includes('подключ')) {
    tips.push('Проверьте интернет-соединение')
    tips.push('Убедитесь, что бэкенд сервер запущен')
    tips.push('Попробуйте обновить страницу')
  }
  
  return tips
})

const togglePasswordVisibility = () => {
  showPassword.value = !showPassword.value
}

const clearFieldError = (field) => {
  if (fieldErrors.value[field]) {
    fieldErrors.value[field] = ''
  }
  if (error.value) {
    error.value = ''
  }
}

const validateEmail = (email) => {
  const re = /^[^\s@]+@[^\s@]+\.[^\s@]+$/
  return re.test(email)
}

const validateForm = () => {
  let isValid = true
  fieldErrors.value = { email: '', password: '' }
  
  if (!credentials.value.email.trim()) {
    fieldErrors.value.email = 'Email обязателен для заполнения'
    isValid = false
  } else if (!validateEmail(credentials.value.email)) {
    fieldErrors.value.email = 'Введите корректный email адрес'
    isValid = false
  }

  if (!credentials.value.password) {
    fieldErrors.value.password = 'Пароль обязателен для заполнения'
    isValid = false
  } else if (credentials.value.password.length < 6) {
    fieldErrors.value.password = 'Пароль должен быть не менее 6 символов'
    isValid = false
  }
  
  return isValid
}

const handleLogin = async () => {
  if (!validateForm()) {
    return
  }
  
  loading.value = true
  error.value = ''
 
  const result = await authStore.login(credentials.value)
  
  if (result.success) {
    router.push('/')
  } else {
    error.value = result.error || 'Неверный логин или пароль'
   
    if (result.error.includes('email') || result.error.includes('Пользователь')) {
      fieldErrors.value.email = result.error
    } else if (result.error.includes('парол')) {
      fieldErrors.value.password = result.error
    }
  }
  
  loading.value = false
}
</script>

<style scoped>
.login-container {
  min-height: 100vh;
  display: flex;
  align-items: center;
  justify-content: center;
  background: linear-gradient(135deg, #fce4ec 0%, #f8bbd0 100%);
  padding: 20px;
}

.login-card {
  background: white;
  border-radius: 15px;
  padding: 40px;
  width: 100%;
  max-width: 400px;
  box-shadow: 0 10px 30px rgba(0,0,0,0.1);
}

h1 {
  color: #d81b60;
  text-align: center;
  margin-bottom: 30px;
  font-size: 24px;
}

.form-group {
  margin-bottom: 20px;
}

.form-group label {
  display: block;
  margin-bottom: 8px;
  color: #555;
  font-weight: 500;
}

.form-input {
  width: 100%;
  padding: 12px 15px;
  border: 2px solid #f48fb1;
  border-radius: 8px;
  font-size: 16px;
  transition: all 0.3s;
  box-sizing: border-box;
}

.form-input:focus {
  outline: none;
  border-color: #d81b60;
  box-shadow: 0 0 0 3px rgba(216, 27, 96, 0.1);
}

.form-input.input-error {
  border-color: #f44336;
  background-color: #fffbfb;
}

.form-input.input-error:focus {
  border-color: #d32f2f;
  box-shadow: 0 0 0 3px rgba(244, 67, 54, 0.1);
}

.field-error {
  color: #d32f2f;
  font-size: 13px;
  margin-top: 5px;
  margin-bottom: 0;
}

.password-group {
  margin-bottom: 25px;
}

.password-wrapper {
  position: relative;
  display: flex;
  align-items: center;
}

.password-input {
  padding-right: 45px;
}

.password-toggle {
  position: absolute;
  right: 10px;
  background: transparent;
  border: none;
  cursor: pointer;
  padding: 5px;
  display: flex;
  align-items: center;
  justify-content: center;
  color: #666;
  transition: color 0.3s;
  outline: none;
  border-radius: 4px;
}

.password-toggle:hover {
  color: #d81b60;
  background: rgba(240, 98, 146, 0.1);
}

.password-toggle:focus {
  outline: 2px solid #d81b60;
}

.toggle-icon {
  font-size: 18px;
  display: flex;
  align-items: center;
  justify-content: center;
  width: 24px;
  height: 24px;
}

.login-btn {
  width: 100%;
  padding: 14px;
  background: linear-gradient(135deg, #f06292, #d81b60);
  color: white;
  border: none;
  border-radius: 8px;
  font-size: 16px;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.3s;
  margin-top: 10px;
  position: relative;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 10px;
}

.login-btn:hover:not(:disabled) {
  background: linear-gradient(135deg, #ec407a, #ad1457);
  transform: translateY(-2px);
  box-shadow: 0 4px 12px rgba(216, 27, 96, 0.2);
}

.login-btn:disabled {
  background: #ccc;
  cursor: not-allowed;
  transform: none;
  box-shadow: none;
}

.btn-loading {
  width: 18px;
  height: 18px;
  border: 2px solid rgba(255, 255, 255, 0.3);
  border-top: 2px solid white;
  border-radius: 50%;
  animation: spin 1s linear infinite;
}

@keyframes spin {
  0% { transform: rotate(0deg); }
  100% { transform: rotate(360deg); }
}

.error-card {
  background: #ffebee;
  border: 1px solid #ffcdd2;
  border-radius: 8px;
  padding: 16px;
  margin-top: 20px;
  display: flex;
  gap: 12px;
  animation: slideIn 0.3s ease;
}

@keyframes slideIn {
  from {
    opacity: 0;
    transform: translateY(-10px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

.error-icon {
  font-size: 20px;
  color: #d32f2f;
  flex-shrink: 0;
}

.error-content {
  flex: 1;
}

.error-content h4 {
  margin: 0 0 6px 0;
  color: #d32f2f;
  font-size: 15px;
  font-weight: 600;
}

.error-content p {
  margin: 0 0 10px 0;
  color: #d32f2f;
  font-size: 14px;
  line-height: 1.4;
}

.error-tips {
  margin: 0;
  padding-left: 18px;
  color: #666;
  font-size: 13px;
  line-height: 1.5;
}

.error-tips li {
  margin-bottom: 4px;
}

.register-link {
  text-align: center;
  margin-top: 25px;
  color: #666;
  font-size: 15px;
}

.register-link a {
  color: #f06292;
  text-decoration: none;
  font-weight: 500;
}

.register-link a:hover {
  text-decoration: underline;
}

/* Адаптивность */
@media (max-width: 480px) {
  .login-card {
    padding: 30px 25px;
  }
  
  h1 {
    font-size: 22px;
    margin-bottom: 25px;
  }
  
  .form-input {
    padding: 10px 12px;
    font-size: 15px;
  }
  
  .login-btn {
    padding: 12px;
    font-size: 15px;
  }
  
  .error-card {
    padding: 14px;
  }
}
</style>
