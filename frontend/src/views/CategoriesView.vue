<template>
  <div class="categories-container">
    <h1>Категории</h1>

    <div v-if="isAdmin" class="card filter-card">
      <h3>Фильтры</h3>
      <div class="filter-row">
        <div class="form-group">
          <label>Фильтр по пользователю</label>
          <select v-model="selectedUserId" @change="loadCategories" class="form-select">
            <option value="0">Все пользователи</option>
            <option value="system">Только системные</option>
            <option v-for="user in allUsers" :key="user.id" :value="user.id">
              {{ user.fullName || user.email }}
            </option>
          </select>
        </div>
        
        <div class="form-group">
          <label>Пользователь для новой категории</label>
          <select v-model="newCategoryUserId" class="form-select" @change="onNewUserChange">
            <option :value="currentUserId">Для себя</option>
            <option value="system">Системная (для всех)</option>
            <option v-for="user in allUsers" :key="user.id" :value="user.id">
              {{ user.fullName || user.email }}
            </option>
          </select>
        </div>
      </div>
    </div>

    <div class="create-card card">
      <h3>Создать категорию</h3>
      <form @submit.prevent="addCategory" class="category-form">
        <div class="form-row">
          <input
            v-model="name"
            placeholder="Название категории"
            required
            class="form-input"
          />
          
          <input
            v-model="color"
            type="color"
            title="Выберите цвет"
            class="color-input"
          />
          
          <button type="submit" class="btn-pink">
            Создать
          </button>
        </div>
        
        <div v-if="isAdmin" class="admin-options">
          <label class="checkbox-label">
            <input type="checkbox" v-model="isSystemCategory" />
            <span>Сделать системной категорией</span>
          </label>
        </div>
      </form>
    </div>

    <div class="categories-list card">
      <div class="list-header">
        <h3>Доступные категории ({{ filteredCategories.length }})</h3>
        <div class="filter-controls">
          <select v-if="isAdmin" v-model="filterOwner" class="filter-select">
            <option value="all">Все категории</option>
            <option value="system">Системные</option>
            <option value="user">Пользовательские</option>
            <option value="mine">Мои</option>
          </select>
        </div>
      </div>
      
      <div v-if="filteredCategories.length" class="table-container">
        <table class="styled-table">
          <thead>
            <tr>
              <th>Название</th>
              <th>Цвет</th>
              <th>Статус</th>
              <th v-if="isAdmin">Владелец</th>
              <th>Дата создания</th>
              <th>Действия</th>
            </tr>
          </thead>
          <tbody>
            <tr 
              v-for="c in filteredCategories" 
              :key="c.id"
              :class="{ 'system-row': c.isSystem }"
            >
              <td>{{ c.name }}</td>
              <td>
                <span class="color-box" :style="{ backgroundColor: c.color || '#f06292' }"></span>
                <span class="color-hex">{{ c.color || '#f06292' }}</span>
              </td>
              <td>
                <span v-if="c.isSystem" class="system-badge">
                  Системная
                </span>
                <span v-else class="user-badge">
                  Пользовательская
                </span>
              </td>
              <td v-if="isAdmin">
                <span v-if="c.isSystem">Система</span>
                <span v-else>{{ c.userName || 'Пользователь ' + c.userId }}</span>
              </td>
              <td>{{ formatDate(c.createdAt) }}</td>
              <td>
                <button 
                  @click="deleteCategory(c)" 
                  class="btn-delete"
                  :disabled="!canDeleteCategory(c)"
                  :title="getDeleteTooltip(c)"
                >
                  Удалить
                </button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
      
      <div v-else class="empty-state">
        Категории не найдены
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted, computed } from 'vue'
import { useAuthStore } from '@/stores/auth'
import {
  getCategories,
  createCategory,
  deleteCategory as apiDeleteCategory
} from '@/api/categories/categoriesApi'
import { getUsers } from '@/api/users/usersApi'

const authStore = useAuthStore()
const categories = ref([])
const allUsers = ref([])
const name = ref('')
const color = ref('#f06292')
const isSystemCategory = ref(false)
const selectedUserId = ref(0)
const newCategoryUserId = ref(0)
const filterOwner = ref('all')

const currentUserId = computed(() => authStore.user?.userId || 0)
const isAdmin = computed(() => authStore.user?.role === 'Admin')

const loadUsers = async () => {
  if (!isAdmin.value) return
  
  try {
    const res = await getUsers()
    allUsers.value = res.data || []
  } catch (err) {
    console.error('Ошибка при загрузке пользователей:', err)
  }
}

const loadCategories = async () => {
  try {
    let endpoint = '/categories'
    
    if (isAdmin.value) {
      if (selectedUserId.value === 'system') {
        endpoint = '/categories/system'
      } else if (selectedUserId.value > 0) {
        endpoint = `/categories/by-user/${selectedUserId.value}`
      }
    }
    
    const res = await getCategories(endpoint)
    categories.value = res.data || []
  } catch (err) {
    console.error('Ошибка загрузки категорий:', err)
    alert('Ошибка при загрузке категорий')
  }
}

const onNewUserChange = () => {
  if (isAdmin.value && newCategoryUserId.value === 'system') {
    isSystemCategory.value = true
  } else if (isAdmin.value) {
    isSystemCategory.value = false
  }
}

const addCategory = async () => {
  if (!name.value) {
    alert('Введите название категории')
    return
  }

  try {
    const categoryData = {
      name: name.value,
      color: color.value
    }
    
    if (isAdmin.value) {
      if (newCategoryUserId.value === 'system') {
        categoryData.userId = currentUserId.value
        categoryData.isSystem = true
      } else if (newCategoryUserId.value > 0 && newCategoryUserId.value !== currentUserId.value) {
        categoryData.userId = newCategoryUserId.value
        categoryData.isSystem = isSystemCategory.value
      } else {
        categoryData.isSystem = isSystemCategory.value
      }
    }

    await createCategory(categoryData)

    name.value = ''
    color.value = '#f06292'
    isSystemCategory.value = false
    if (isAdmin.value) {
      newCategoryUserId.value = currentUserId.value
    }

    await loadCategories()
  } catch (err) {
    console.error('Ошибка создания категории:', err)
    alert('Ошибка при создании категории: ' + 
      (err.response?.data?.message || err.message))
  }
}

const canDeleteCategory = (category) => {
  if (isAdmin.value) {
    return true
  }
  return !category.isSystem && category.userId === currentUserId.value
}

const getDeleteTooltip = (category) => {
  if (category.isSystem && !isAdmin.value) {
    return 'Нельзя удалять системные категории'
  }
  if (!isAdmin.value && category.userId !== currentUserId.value) {
    return 'Нельзя удалять чужие категории'
  }
  return 'Удалить категорию'
}

const deleteCategory = async (category) => {
  if (!canDeleteCategory(category)) {
    alert(getDeleteTooltip(category))
    return
  }

  if (!confirm(`Удалить категорию "${category.name}"?`)) return

  try {
    await apiDeleteCategory(category.id)
    await loadCategories()
  } catch (err) {
    console.error('Ошибка удаления категории:', err)
    alert('Ошибка при удалении категории: ' + 
      (err.response?.data?.message || 'Категория используется в транзакциях или бюджетах'))
  }
}

const formatDate = (dateString) => {
  if (!dateString) return '—'
  return new Date(dateString).toLocaleDateString('ru-RU')
}

const filteredCategories = computed(() => {
  return categories.value.filter(c => {
    if (isAdmin.value && filterOwner.value !== 'all') {
      switch (filterOwner.value) {
        case 'system':
          if (!c.isSystem) return false
          break
        case 'user':
          if (c.isSystem) return false
          break
        case 'mine':
          if (c.userId !== currentUserId.value) return false
          break
      }
    }
    
    if (!isAdmin.value) {
      return c.userId === currentUserId.value || c.isSystem
    }
    
    return true
  })
})

onMounted(async () => {
  if (isAdmin.value) {
    await loadUsers()
    newCategoryUserId.value = currentUserId.value
  }
  await loadCategories()
})
</script>

<style scoped>
.categories-container {
  max-width: 1200px;
  margin: 0 auto;
  padding: 20px;
}

h1, h3 {
  color: #d81b60;
  margin: 0;
}

.filter-card {
  background: #f9f9f9;
  border: 1px solid #e0e0e0;
  margin-bottom: 20px;
}

.filter-card h3 {
  color: #666;
  margin-bottom: 15px;
  font-size: 18px;
}

.filter-row {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(250px, 1fr));
  gap: 20px;
}

.form-group {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.form-group label {
  font-size: 14px;
  color: #555;
  font-weight: 600;
}

.card {
  background: white;
  border-radius: 12px;
  padding: 25px;
  margin-bottom: 25px;
  box-shadow: 0 3px 10px rgba(0,0,0,0.08);
}

.category-form {
  margin-bottom: 0;
}

.form-row {
  display: flex;
  gap: 10px;
  align-items: center;
  flex-wrap: wrap;
  margin-bottom: 15px;
}

.form-input, .form-select {
  padding: 10px 12px;
  border-radius: 8px;
  border: 2px solid #f48fb1;
  font-size: 15px;
  transition: all 0.3s;
  flex: 1;
  min-width: 150px;
  box-sizing: border-box;
  background: white;
}

.form-input:focus, .form-select:focus {
  outline: none;
  border-color: #d81b60;
  box-shadow: 0 0 0 3px rgba(216, 27, 96, 0.1);
}

.color-input {
  width: 50px;
  height: 40px;
  padding: 2px;
  border: 2px solid #f48fb1;
  border-radius: 6px;
  cursor: pointer;
  background: white;
}

.color-input:focus {
  border-color: #d81b60;
}

.btn-pink {
  background: linear-gradient(135deg, #f06292, #d81b60);
  color: white;
  border: none;
  padding: 12px 24px;
  border-radius: 8px;
  cursor: pointer;
  font-weight: 600;
  font-size: 15px;
  transition: all 0.3s;
  white-space: nowrap;
}

.btn-pink:hover {
  background: linear-gradient(135deg, #ec407a, #ad1457);
  transform: translateY(-1px);
  box-shadow: 0 4px 12px rgba(216, 27, 96, 0.2);
}

.admin-options {
  margin-top: 15px;
  padding: 15px;
  background: #f9f9f9;
  border-radius: 8px;
  border: 1px solid #e0e0e0;
}

.checkbox-label {
  display: flex;
  align-items: center;
  gap: 10px;
  cursor: pointer;
  font-size: 14px;
  color: #555;
}

.checkbox-label input[type="checkbox"] {
  width: 18px;
  height: 18px;
  cursor: pointer;
}

.list-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20px;
  flex-wrap: wrap;
  gap: 15px;
}

.filter-controls {
  display: flex;
  gap: 15px;
  align-items: center;
}

.filter-select {
  padding: 8px 12px;
  border: 2px solid #f48fb1;
  border-radius: 8px;
  font-size: 14px;
  cursor: pointer;
  background: white;
  min-width: 150px;
}

.filter-select:focus {
  outline: none;
  border-color: #d81b60;
}

.table-container {
  overflow-x: auto;
}

.styled-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 14px;
}

.styled-table th {
  background: #fce4ec;
  color: #d81b60;
  padding: 12px 15px;
  text-align: left;
  font-weight: 700;
  border-bottom: 2px solid #f8bbd0;
  white-space: nowrap;
}

.styled-table td {
  padding: 12px 15px;
  border-bottom: 1px solid #f0f0f0;
  vertical-align: middle;
}

.styled-table tbody tr:hover {
  background: #fff9fa;
}

.styled-table tbody tr.system-row {
  background: #f0f9ff;
}

.color-box {
  display: inline-block;
  width: 24px;
  height: 24px;
  border-radius: 4px;
  border: 1px solid #ddd;
  vertical-align: middle;
  margin-right: 8px;
}

.color-hex {
  font-family: monospace;
  font-size: 12px;
  color: #666;
}

.system-badge, .user-badge {
  padding: 6px 12px;
  border-radius: 20px;
  font-size: 12px;
  font-weight: 700;
  display: inline-block;
  min-width: 100px;
  text-align: center;
}

.system-badge {
  background: #e3f2fd;
  color: #1565c0;
}

.user-badge {
  background: #f5f5f5;
  color: #666;
}

.btn-delete {
  background: #ffebee;
  color: #c2185b;
  border: 1px solid #ffcdd2;
  padding: 8px 16px;
  border-radius: 6px;
  cursor: pointer;
  font-size: 14px;
  font-weight: 600;
  transition: all 0.3s;
  white-space: nowrap;
}

.btn-delete:hover:not(:disabled) {
  background: #ffcdd2;
  transform: translateY(-1px);
}

.btn-delete:disabled {
  background: #f5f5f5;
  color: #aaa;
  border-color: #e0e0e0;
  cursor: not-allowed;
  transform: none;
}

.empty-state {
  text-align: center;
  padding: 60px 20px;
  color: #999;
  font-size: 16px;
}

@media (max-width: 768px) {
  .categories-container {
    padding: 15px;
  }
  
  .form-row {
    flex-direction: column;
    align-items: stretch;
  }
  
  .form-input, .form-select, .color-input, .btn-pink {
    width: 100%;
  }
  
  .filter-row {
    grid-template-columns: 1fr;
    gap: 15px;
  }
  
  .list-header {
    flex-direction: column;
    align-items: flex-start;
  }
  
  .filter-controls {
    flex-direction: column;
    align-items: stretch;
    width: 100%;
  }
  
  .filter-select {
    width: 100%;
  }
}
</style>
