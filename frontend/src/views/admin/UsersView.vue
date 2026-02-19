<template>
  <div class="users-view">
    <h1>Управление пользователями</h1>
    
    <!-- Форма создания пользователя -->
    <div class="card form-card">
      <h3>Создать нового пользователя</h3>
      <form @submit.prevent="createUser" class="user-form">
        <div class="form-row">
          <div class="form-group">
            <label>Полное имя</label>
            <input v-model="newUser.fullName" placeholder="Иванов Иван Иванович" class="form-input" />
            <small class="form-hint">Оставьте пустым для случайного имени</small>
          </div>
          
          <div class="form-group">
            <label>Email *</label>
            <input 
              v-model="newUser.email" 
              type="email" 
              placeholder="user@example.com" 
              required 
              class="form-input"
            />
          </div>
        </div>
        
        <div class="form-row">
          <div class="form-group">
            <label>Пароль *</label>
            <input 
              v-model="newUser.password" 
              type="password" 
              placeholder="Минимум 6 символов" 
              required 
              class="form-input"
            />
          </div>
          
          <div class="form-group">
            <label>Роль *</label>
            <select v-model="newUser.role" class="form-select" required>
              <option value="User">Пользователь</option>
              <option value="Manager">Менеджер</option>
              <option value="Admin">Администратор</option>
            </select>
          </div>
        </div>
        
        <div class="form-actions">
          <button type="submit" class="submit-btn" :disabled="creatingUser">
            {{ creatingUser ? 'Создание...' : 'Создать пользователя' }}
          </button>
        </div>
      </form>
    </div>

    <!-- Список пользователей -->
    <div class="card users-card">
      <div class="card-header">
        <h3>Все пользователи</h3>
        <div class="total-count">Всего: {{ users.length }}</div>
      </div>

      <div class="users-table">
        <table>
          <thead>
            <tr>
              <th>ID</th>
              <th>ФИО</th>
              <th>Email</th>
              <th>Роль</th>
              <th>Статус</th>
              <th>Дата регистрации</th>
              <th>Последний вход</th>
              <th>Действия</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="user in users" :key="user.id" :class="{ inactive: !user.isActive }">
              <td>{{ user.id }}</td>
              <td>{{ user.fullName }}</td>
              <td>{{ user.email }}</td>
              <td>
                <span :class="'role-badge ' + user.role.toLowerCase()">
                  {{ getRoleName(user.role) }}
                </span>
              </td>
              <td>
                <span :class="user.isActive ? 'status-active' : 'status-inactive'">
                  {{ user.isActive ? 'Активен' : 'Неактивен' }}
                </span>
              </td>
              <td>{{ formatDate(user.createdAt) }}</td>
              <td>
                <span v-if="user.lastLogin" class="last-login">
                  {{ formatDateTime(user.lastLogin) }}
                </span>
                <span v-else class="never-logged">Никогда</span>
              </td>
              <td>
                <div class="user-actions">
                  <button 
                    v-if="user.isActive" 
                    class="deactivate-btn" 
                    @click="toggleUserStatus(user)"
                    :disabled="user.id === currentUserId"
                  >
                    Деактивировать
                  </button>
                  <button 
                    v-else 
                    class="activate-btn" 
                    @click="toggleUserStatus(user)"
                  >
                    Активировать
                  </button>
                  <button 
                    v-if="user.id !== currentUserId" 
                    class="reset-btn"
                    @click="showResetPasswordModal(user)"
                  >
                    Сбросить пароль
                  </button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>

    <!-- Модальное окно сброса пароля -->
    <div v-if="showResetModal" class="modal-overlay">
      <div class="modal-content">
        <h3>Сброс пароля пользователя</h3>
        <p>Вы собираетесь сбросить пароль для пользователя:</p>
        <p class="user-info">{{ selectedUser.fullName }} ({{ selectedUser.email }})</p>
        
        <div class="form-group">
          <label>Новый пароль</label>
          <input 
            v-model="newPassword" 
            type="password" 
            placeholder="Введите новый пароль" 
            class="form-input"
          />
          <small class="form-hint">Минимум 6 символов</small>
        </div>
        
        <div class="modal-actions">
          <button class="cancel-btn" @click="closeResetModal">Отмена</button>
          <button 
            class="confirm-btn" 
            @click="resetUserPassword"
            :disabled="!newPassword || newPassword.length < 6"
          >
            Сбросить пароль
          </button>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted, computed } from 'vue'
import { getUsers, createUser, updateUser } from '@/api/users/usersApi'
import { useAuthStore } from '@/stores/auth'

const authStore = useAuthStore()
const users = ref([])
const creatingUser = ref(false)
const showResetModal = ref(false)
const selectedUser = ref(null)
const newPassword = ref('')

// Данные для нового пользователя
const newUser = ref({
  fullName: '',
  email: '',
  password: '',
  role: 'User'
})

// Текущий пользователь
const currentUserId = computed(() => {
  return authStore.user?.id || authStore.user?.userId || 0
})

// Получение названия роли
const getRoleName = (role) => {
  const roles = {
    'Admin': 'Администратор',
    'Manager': 'Менеджер',
    'User': 'Пользователь'
  }
  return roles[role] || role
}

// Форматирование даты
const formatDate = (dateString) => {
  if (!dateString) return '—'
  const date = new Date(dateString)
  return date.toLocaleDateString('ru-RU')
}

// Форматирование даты и времени
const formatDateTime = (dateString) => {
  if (!dateString) return '—'
  const date = new Date(dateString)
  return date.toLocaleString('ru-RU', {
    day: 'numeric',
    month: 'numeric',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit'
  })
}

// Загрузка пользователей
const loadUsers = async () => {
  try {
    const response = await getUsers()
    users.value = response.data || []
  } catch (error) {
    console.error('Ошибка загрузки пользователей:', error)
    alert('Ошибка загрузки пользователей')
  }
}

// Создание пользователя
const createUserHandler = async () => {
  if (!newUser.value.email || !newUser.value.password) {
    alert('Заполните обязательные поля: email и пароль')
    return
  }

  if (newUser.value.password.length < 6) {
    alert('Пароль должен быть минимум 6 символов')
    return
  }

  creatingUser.value = true
  try {
    await createUser(newUser.value)
    
    // Сброс формы
    newUser.value = {
      fullName: '',
      email: '',
      password: '',
      role: 'User'
    }
    
    await loadUsers()
    alert('Пользователь успешно создан!')
  } catch (error) {
    console.error('Ошибка создания пользователя:', error)
    alert('Ошибка создания пользователя: ' + (error.response?.data?.message || error.message))
  } finally {
    creatingUser.value = false
  }
}

// Переключение статуса пользователя
const toggleUserStatus = async (user) => {
  if (user.id === currentUserId.value) {
    alert('Нельзя деактивировать самого себя')
    return
  }

  const newStatus = !user.isActive
  const confirmMessage = newStatus 
    ? `Активировать пользователя ${user.fullName}?`
    : `Деактивировать пользователя ${user.fullName}?`

  if (!confirm(confirmMessage)) return

  try {
    await updateUser(user.id, { isActive: newStatus })
    await loadUsers()
    alert(`Пользователь успешно ${newStatus ? 'активирован' : 'деактивирован'}!`)
  } catch (error) {
    console.error('Ошибка изменения статуса пользователя:', error)
    alert('Ошибка изменения статуса пользователя')
  }
}

// Показать модальное окно сброса пароля
const showResetPasswordModal = (user) => {
  selectedUser.value = user
  newPassword.value = ''
  showResetModal.value = true
}

// Закрыть модальное окно
const closeResetModal = () => {
  showResetModal.value = false
  selectedUser.value = null
  newPassword.value = ''
}

// Сброс пароля пользователя
const resetUserPassword = async () => {
  if (!newPassword.value || newPassword.value.length < 6) {
    alert('Пароль должен быть минимум 6 символов')
    return
  }

  try {
    await updateUser(selectedUser.value.id, { 
      password: newPassword.value 
    })
    
    closeResetModal()
    alert('Пароль успешно сброшен!')
  } catch (error) {
    console.error('Ошибка сброса пароля:', error)
    alert('Ошибка сброса пароля')
  }
}

onMounted(() => {
  loadUsers()
})
</script>

<style scoped>
.users-view {
  padding: 20px;
  max-width: 1400px;
  margin: 0 auto;
}

h1 {
  color: #d81b60;
  margin-bottom: 30px;
  font-size: 28px;
}

.card {
  background: white;
  border-radius: 12px;
  padding: 25px;
  margin-bottom: 30px;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.05);
  border: 1px solid #f0f0f0;
}

.form-card {
  background: linear-gradient(135deg, #fff9fa, #fff0f5);
}

.form-card h3 {
  color: #d81b60;
  margin-bottom: 20px;
  font-size: 20px;
}

.user-form {
  display: flex;
  flex-direction: column;
  gap: 20px;
}

.form-row {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(250px, 1fr));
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
}

.form-input {
  width: 100%;
  padding: 12px 15px;
  border: 2px solid #f48fb1;
  border-radius: 8px;
  font-size: 16px;
  transition: all 0.3s;
  box-sizing: border-box;
  background: white;
}

.form-input:focus {
  outline: none;
  border-color: #d81b60;
  box-shadow: 0 0 0 3px rgba(216, 27, 96, 0.1);
}

.form-hint {
  display: block;
  margin-top: 5px;
  color: #888;
  font-size: 12px;
}

.form-select {
  width: 100%;
  padding: 12px 15px;
  border: 2px solid #f48fb1;
  border-radius: 8px;
  font-size: 16px;
  transition: all 0.3s;
  box-sizing: border-box;
  background: white;
  cursor: pointer;
  appearance: none;
  background-image: url("data:image/svg+xml;charset=UTF-8,%3csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='%23d81b60' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'%3e%3cpolyline points='6 9 12 15 18 9'%3e%3c/polyline%3e%3c/svg%3e");
  background-repeat: no-repeat;
  background-position: right 15px center;
  background-size: 16px;
}

.form-select:focus {
  outline: none;
  border-color: #d81b60;
  box-shadow: 0 0 0 3px rgba(216, 27, 96, 0.1);
}

.form-actions {
  margin-top: 10px;
}

.submit-btn {
  padding: 14px 28px;
  background: linear-gradient(135deg, #f06292, #d81b60);
  color: white;
  border: none;
  border-radius: 8px;
  font-size: 16px;
  font-weight: 700;
  cursor: pointer;
  transition: all 0.3s;
  min-width: 200px;
}

.submit-btn:hover:not(:disabled) {
  background: linear-gradient(135deg, #ec407a, #ad1457);
  transform: translateY(-2px);
  box-shadow: 0 8px 20px rgba(216, 27, 96, 0.2);
}

.submit-btn:disabled {
  background: #ccc;
  cursor: not-allowed;
  transform: none;
}

.users-card .card-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20px;
}

.total-count {
  font-weight: 600;
  color: #555;
  background: #f5f5f5;
  padding: 8px 16px;
  border-radius: 6px;
}

.users-table {
  overflow-x: auto;
}

table {
  width: 100%;
  border-collapse: collapse;
  font-size: 14px;
}

thead {
  background: #fce4ec;
}

th {
  padding: 14px 16px;
  text-align: left;
  font-weight: 700;
  color: #555;
  border-bottom: 2px solid #f8bbd0;
  white-space: nowrap;
}

td {
  padding: 14px 16px;
  border-bottom: 1px solid #f0f0f0;
  vertical-align: middle;
}

tbody tr:hover {
  background: #fff9fa;
}

tbody tr.inactive {
  background-color: #f9f9f9;
  color: #999;
}

tbody tr.inactive:hover {
  background-color: #f5f5f5;
}

/* Бейджи ролей */
.role-badge {
  padding: 6px 12px;
  border-radius: 20px;
  font-size: 12px;
  font-weight: 700;
  white-space: nowrap;
  display: inline-block;
}

.role-badge.admin {
  background: #ffebee;
  color: #c2185b;
}

.role-badge.manager {
  background: #e3f2fd;
  color: #1565c0;
}

.role-badge.user {
  background: #f5f5f5;
  color: #666;
}

/* Статусы */
.status-active {
  color: #2e7d32;
  font-weight: 600;
}

.status-inactive {
  color: #f44336;
  font-weight: 600;
}

/* Последний вход */
.last-login {
  font-size: 13px;
  color: #666;
  white-space: nowrap;
}

.never-logged {
  font-size: 13px;
  color: #999;
  font-style: italic;
}

/* Действия */
.user-actions {
  display: flex;
  flex-direction: column;
  gap: 8px;
  min-width: 120px;
}

.deactivate-btn,
.activate-btn,
.reset-btn {
  padding: 8px 12px;
  border: none;
  border-radius: 6px;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.2s;
  white-space: nowrap;
  text-align: center;
}

.deactivate-btn {
  background: #ffebee;
  color: #c2185b;
}

.deactivate-btn:hover:not(:disabled) {
  background: #ffcdd2;
}

.activate-btn {
  background: #e8f5e9;
  color: #2e7d32;
}

.activate-btn:hover:not(:disabled) {
  background: #c8e6c9;
}

.reset-btn {
  background: #fff3e0;
  color: #ef6c00;
  border: 1px solid #ffcc80;
}

.reset-btn:hover {
  background: #ffe0b2;
}

.deactivate-btn:disabled {
  background: #f5f5f5;
  color: #aaa;
  cursor: not-allowed;
}

/* Модальное окно */
.modal-overlay {
  position: fixed;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background: rgba(0, 0, 0, 0.5);
  display: flex;
  align-items: center;
  justify-content: center;
  z-index: 1000;
  backdrop-filter: blur(2px);
}

.modal-content {
  background: white;
  border-radius: 12px;
  padding: 30px;
  max-width: 500px;
  width: 90%;
  max-height: 90vh;
  overflow-y: auto;
}

.modal-content h3 {
  color: #d81b60;
  margin-bottom: 20px;
  font-size: 20px;
}

.user-info {
  background: #f9f9f9;
  padding: 15px;
  border-radius: 8px;
  margin: 15px 0;
  font-weight: 600;
}

.modal-actions {
  display: flex;
  justify-content: flex-end;
  gap: 15px;
  margin-top: 25px;
}

.cancel-btn {
  padding: 12px 24px;
  background: #f5f5f5;
  color: #666;
  border: none;
  border-radius: 6px;
  font-size: 14px;
  font-weight: 600;
  cursor: pointer;
}

.cancel-btn:hover {
  background: #e0e0e0;
}

.confirm-btn {
  padding: 12px 24px;
  background: linear-gradient(135deg, #f06292, #d81b60);
  color: white;
  border: none;
  border-radius: 6px;
  font-size: 14px;
  font-weight: 600;
  cursor: pointer;
}

.confirm-btn:hover:not(:disabled) {
  background: linear-gradient(135deg, #ec407a, #ad1457);
}

.confirm-btn:disabled {
  background: #ccc;
  cursor: not-allowed;
}
</style>
