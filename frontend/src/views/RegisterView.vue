<template>
  <div class="register-page">
    <div class="register-container">
      <div class="register-card">
        <h1>Регистрация</h1>
        
        <div class="welcome-message">
          <p>Добро пожаловать в <span class="app-name">FinanceApp</span>!</p>
          <p class="subtitle">Создайте аккаунт и начните управлять финансами</p>
        </div>
        
        <form @submit.prevent="handleRegister" class="register-form">
          <div class="form-group name-group">
            <div class="name-row">
              <label>Имя (опционально)</label>
              <button type="button" @click="generateRandomName" class="generate-name-btn">
                Сгенерировать случайное имя
              </button>
            </div>
            <input 
              v-model="form.fullName" 
              type="text" 
              placeholder="Иван Иванов"
              class="form-input"
            />
            <small class="form-hint">Если оставить пустым, сгенерируется случайное имя</small>
          </div>
          
          <div class="form-group">
            <label>Email *</label>
            <input 
              v-model="form.email" 
              type="email" 
              placeholder="user@example.com"
              required
              class="form-input"
            />
          </div>
          
          <div class="form-group">
            <label>Пароль *</label>
            <div class="password-input-wrapper">
              <input 
                v-model="form.password" 
                :type="showPassword ? 'text' : 'password'"
                placeholder="минимум 6 символов"
                required
                minlength="6"
                class="form-input"
              />
              <button 
                type="button" 
                class="toggle-password"
                @click="showPassword = !showPassword"
              >
                {{ showPassword ? 'Скрыть' : 'Показать' }}
              </button>
            </div>
            <div class="password-strength" :class="passwordStrength">
              {{ passwordStrengthText }}
            </div>
          </div>
          
          <div class="form-group">
            <label>Подтверждение пароля *</label>
            <div class="password-input-wrapper">
              <input 
                v-model="form.confirmPassword" 
                :type="showConfirmPassword ? 'text' : 'password'"
                placeholder="повторите пароль"
                required
                class="form-input"
              />
              <button 
                type="button" 
                class="toggle-password"
                @click="showConfirmPassword = !showConfirmPassword"
              >
                {{ showConfirmPassword ? 'Скрыть' : 'Показать' }}
              </button>
            </div>
            <small class="form-hint" :class="{ error: form.password !== form.confirmPassword && form.confirmPassword }">
              {{ passwordMatchText }}
            </small>
          </div>
 
          <div class="form-group role-selection" v-if="showRoleSelection">
            <label class="role-label">Выберите роль</label>
            <div class="role-options">
              <label class="role-option">
                <input 
                  type="radio" 
                  v-model="form.role" 
                  value="User"
                  checked
                  class="role-radio"
                />
                <div class="role-card">
                  <span class="role-title">Пользователь</span>
                  <span class="role-desc">Базовый доступ к финансам</span>
                </div>
              </label>
              
              <label class="role-option" v-if="canCreateManager">
                <input 
                  type="radio" 
                  v-model="form.role" 
                  value="Manager"
                  class="role-radio"
                />
                <div class="role-card">
                  <span class="role-title">Менеджер</span>
                  <span class="role-desc">Расширенные отчеты и аналитика</span>
                </div>
              </label>
              
              <label class="role-option" v-if="canCreateAdmin">
                <input 
                  type="radio" 
                  v-model="form.role" 
                  value="Admin"
                  class="role-radio"
                />
                <div class="role-card">
                  <span class="role-title">Администратор</span>
                  <span class="role-desc">Полный доступ к системе</span>
                </div>
              </label>
            </div>
            
            <div class="role-hints">
              <small v-if="isFirstUser" class="role-hint">
                Вы первый пользователь системы! Рекомендуем выбрать Администратор
              </small>
              <small v-else-if="!isAdmin" class="role-hint">
                Только администраторы могут создавать пользователей с ролями Manager и Admin
              </small>
            </div>
          </div>
          
          <div class="form-actions">
            <button type="submit" :disabled="loading || !passwordsMatch" class="register-btn">
              <span v-if="loading" class="btn-loading">⌛</span>
              <span v-else>Зарегистрироваться</span>
            </button>
            
            <div class="divider">
              <span>или</span>
            </div>
            
            <div class="login-link">
              Уже есть аккаунт? 
              <router-link to="/login" class="login-link-text">Войти</router-link>
            </div>
          </div>
          
          <p v-if="error" class="error-message">{{ error }}</p>
          <p v-if="success" class="success-message">{{ success }}</p>
        </form>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'

const router = useRouter()
const authStore = useAuthStore()

const form = ref({
  fullName: '',
  email: '',
  password: '',
  confirmPassword: '',
  role: 'User'
})

const loading = ref(false)
const error = ref('')
const success = ref('')
const isFirstUser = ref(false)
const isAdmin = ref(false)
const showPassword = ref(false)
const showConfirmPassword = ref(false)

const passwordStrength = computed(() => {
  if (!form.value.password) return 'none'
  if (form.value.password.length < 6) return 'weak'
  if (form.value.password.length < 10) return 'medium'
  return 'strong'
})

const passwordStrengthText = computed(() => {
  switch (passwordStrength.value) {
    case 'weak': return 'Слабый пароль'
    case 'medium': return 'Нормальный пароль'
    case 'strong': return 'Сильный пароль'
    default: return 'Введите пароль'
  }
})

const passwordsMatch = computed(() => {
  return form.value.password === form.value.confirmPassword
})

const passwordMatchText = computed(() => {
  if (!form.value.confirmPassword) return 'Повторите пароль'
  return passwordsMatch.value ? 'Пароли совпадают' : 'Пароли не совпадают'
})

onMounted(async () => {
  try {
    const response = await fetch('http://localhost:5207/api/auth/check-first-user')
    if (response.ok) {
      const data = await response.json()
      isFirstUser.value = data.isFirstUser
      
      if (authStore.isAuthenticated) {
        isAdmin.value = authStore.isAdmin
      }
    }
  } catch (err) {
    console.log('Не удалось проверить первого пользователя:', err)
  }
})

const showRoleSelection = computed(() => {
  return isFirstUser.value || (authStore.isAuthenticated && authStore.isAdmin)
})

const canCreateManager = computed(() => {
  return isFirstUser.value || (authStore.isAuthenticated && authStore.isAdmin)
})

const canCreateAdmin = computed(() => {
  return isFirstUser.value
})

const generateRandomName = async () => {
  try {
    const response = await fetch('http://localhost:5207/api/auth/generate-name')
    if (response.ok) {
      const data = await response.json()
      form.value.fullName = data.fullName
    }
  } catch (err) {
    const names = [
      'Иван Петров', 'Анна Сидорова', 'Михаил Иванов',
      'Елена Кузнецова', 'Алексей Смирнов', 'Ольга Попова'
    ]
    form.value.fullName = names[Math.floor(Math.random() * names.length)]
  }
}

const handleRegister = async () => {
  if (!passwordsMatch.value) {
    error.value = 'Пароли не совпадают'
    return
  }
  
  if (form.value.password.length < 6) {
    error.value = 'Пароль должен быть минимум 6 символов'
    return
  }
  
  loading.value = true
  error.value = ''
  success.value = ''
  
  try {
    const result = await authStore.register({
      email: form.value.email,
      password: form.value.password,
      fullName: form.value.fullName || undefined,
      role: showRoleSelection.value ? form.value.role : undefined
    })
    
    if (result.success) {
      success.value = 'Регистрация успешна!'
      
      setTimeout(() => {
        if (isFirstUser.value || !authStore.isAuthenticated) {
          router.push('/')
        } else {
          router.push('/admin/users')
        }
      }, 1500)
    } else {
      error.value = result.error || 'Ошибка регистрации'
    }
  } catch (err) {
    error.value = 'Ошибка соединения с сервером'
    console.error('Registration error:', err)
  } finally {
    loading.value = false
  }
}
</script>

<style scoped>
.register-page {
  min-height: 100vh;
  background: linear-gradient(135deg, #fce4ec 0%, #f8bbd0 100%);
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 20px;
}

.register-container {
  width: 100%;
  max-width: 500px;
  display: block;
}

.register-card {
  background: white;
  border-radius: 20px;
  padding: 40px;
  box-shadow: 0 20px 60px rgba(216, 27, 96, 0.15);
  border: 2px solid rgba(240, 98, 146, 0.3);
}

h1 {
  color: #d81b60;
  text-align: center;
  margin-bottom: 20px;
  font-size: 32px;
  font-weight: 800;
  text-shadow: 2px 2px 4px rgba(0, 0, 0, 0.1);
}

.welcome-message {
  text-align: center;
  margin-bottom: 30px;
  padding: 15px;
  background: linear-gradient(135deg, #fce4ec, #f8bbd0);
  border-radius: 12px;
}

.app-name {
  color: #d81b60;
  font-weight: 700;
  font-size: 18px;
}

.subtitle {
  color: #666;
  font-size: 14px;
  margin-top: 5px;
}

/* Форма */
.register-form {
  display: flex;
  flex-direction: column;
  gap: 20px;
}

.form-group {
  display: flex;
  flex-direction: column;
}

.form-group label {
  margin-bottom: 8px;
  color: #555;
  font-weight: 600;
  font-size: 14px;
  display: flex;
  align-items: center;
  gap: 5px;
}

.name-row {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 8px;
}

.generate-name-btn {
  padding: 6px 12px;
  background: #fce4ec;
  color: #d81b60;
  border: 1px solid #f8bbd0;
  border-radius: 6px;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.2s;
}

.generate-name-btn:hover {
  background: #f8bbd0;
}

.form-input {
  width: 100%;
  padding: 14px 16px;
  border: 2px solid #f48fb1;
  border-radius: 10px;
  font-size: 16px;
  transition: all 0.3s;
  box-sizing: border-box;
  background: #fffafa;
}

.form-input:focus {
  outline: none;
  border-color: #d81b60;
  box-shadow: 0 0 0 3px rgba(216, 27, 96, 0.1);
  background: white;
}

.password-input-wrapper {
  position: relative;
  display: flex;
}

.toggle-password {
  position: absolute;
  right: 10px;
  top: 50%;
  transform: translateY(-50%);
  background: none;
  border: none;
  color: #d81b60;
  font-size: 12px;
  cursor: pointer;
  padding: 5px;
}

.form-hint {
  display: block;
  margin-top: 5px;
  color: #888;
  font-size: 12px;
}

.form-hint.error {
  color: #f44336;
}

.password-strength {
  margin-top: 5px;
  font-size: 12px;
  font-weight: 600;
  padding: 4px 8px;
  border-radius: 4px;
  display: inline-block;
  width: fit-content;
}

.password-strength.none {
  background: #f5f5f5;
  color: #888;
}

.password-strength.weak {
  background: #ffebee;
  color: #f44336;
}

.password-strength.medium {
  background: #fff3e0;
  color: #ff9800;
}

.password-strength.strong {
  background: #e8f5e9;
  color: #4caf50;
}

.role-selection {
  margin-top: 10px;
  padding: 20px;
  background: #fce4ec;
  border-radius: 12px;
  border: 2px dashed #f48fb1;
}

.role-label {
  margin-bottom: 15px !important;
  font-size: 16px !important;
  color: #d81b60 !important;
}

.role-options {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(160px, 1fr));
  gap: 15px;
  margin-bottom: 15px;
}

.role-option {
  cursor: pointer;
}

.role-radio {
  display: none;
}

.role-radio:checked + .role-card {
  border-color: #d81b60;
  background: #fce4ec;
  transform: translateY(-2px);
  box-shadow: 0 5px 15px rgba(216, 27, 96, 0.2);
}

.role-card {
  border: 2px solid #f8bbd0;
  border-radius: 12px;
  padding: 20px 15px;
  text-align: center;
  transition: all 0.3s;
  height: 100%;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  background: white;
}

.role-card:hover {
  border-color: #f06292;
  transform: translateY(-2px);
}

.role-title {
  font-weight: 700;
  margin-bottom: 5px;
  color: #333;
  font-size: 14px;
}

.role-desc {
  font-size: 11px;
  color: #666;
  line-height: 1.3;
}

.role-hints {
  margin-top: 10px;
}

.role-hint {
  color: #d81b60;
  font-size: 12px;
  display: block;
  line-height: 1.4;
  padding: 8px;
  background: rgba(255, 255, 255, 0.8);
  border-radius: 6px;
}

.form-actions {
  display: flex;
  flex-direction: column;
  gap: 15px;
  margin-top: 20px;
}

.register-btn {
  width: 100%;
  padding: 16px;
  background: linear-gradient(135deg, #f06292, #d81b60);
  color: white;
  border: none;
  border-radius: 10px;
  font-size: 16px;
  font-weight: 700;
  cursor: pointer;
  transition: all 0.3s;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 10px;
}

.register-btn:hover:not(:disabled) {
  background: linear-gradient(135deg, #ec407a, #ad1457);
  transform: translateY(-2px);
  box-shadow: 0 8px 25px rgba(216, 27, 96, 0.3);
}

.register-btn:disabled {
  background: #ccc;
  cursor: not-allowed;
  transform: none;
}

.btn-loading {
  animation: spin 1s linear infinite;
}

@keyframes spin {
  0% { transform: rotate(0deg); }
  100% { transform: rotate(360deg); }
}

.divider {
  display: flex;
  align-items: center;
  text-align: center;
  color: #888;
  font-size: 12px;
}

.divider::before,
.divider::after {
  content: '';
  flex: 1;
  border-bottom: 1px solid #f0f0f0;
}

.divider span {
  padding: 0 15px;
}

.error-message {
  color: #d32f2f;
  background: #ffebee;
  padding: 14px;
  border-radius: 10px;
  text-align: center;
  font-size: 14px;
  margin-top: 10px;
  border-left: 4px solid #f44336;
}

.success-message {
  color: #388e3c;
  background: #e8f5e9;
  padding: 14px;
  border-radius: 10px;
  text-align: center;
  font-size: 14px;
  margin-top: 10px;
  border-left: 4px solid #4caf50;
}

.login-link {
  text-align: center;
  color: #666;
  font-size: 14px;
}

.login-link-text {
  color: #f06292;
  text-decoration: none;
  font-weight: 700;
  margin-left: 5px;
  transition: color 0.3s;
}

.login-link-text:hover {
  color: #d81b60;
  text-decoration: underline;
}
</style>
