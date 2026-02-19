<template>
  <div class="budgets-view">
    <div class="header">
      <h1>Бюджеты</h1>
      <div class="total-summary">
        Всего бюджетов: <span class="total-count">{{ budgets.length }}</span>
      </div>
    </div>

    <div v-if="isAdminOrManager" class="card filter-card">
      <h3>Фильтры</h3>
      <div class="filter-row">
        <div class="form-group">
          <label>Фильтр по пользователю</label>
          <select v-model="selectedUserId" @change="onUserFilterChange" class="form-select">
            <option value="0">Все пользователи</option>
            <option v-for="user in accessibleUsers" :key="user.id" :value="user.id">
              {{ user.fullName || user.email }}
            </option>
          </select>
        </div>
        
        <div v-if="isAdmin" class="form-group">
          <label>Пользователь для нового бюджета</label>
          <select v-model="newBudgetUserId" class="form-select" @change="onUserChange">
            <option :value="currentUserId">Для себя</option>
            <option v-for="user in accessibleUsers" :key="user.id" :value="user.id">
              {{ user.fullName || user.email }}
            </option>
          </select>
        </div>
      </div>
    </div>

    <div v-if="canCreateBudget" class="card form-card">
      <h3>Создать новый бюджет</h3>
      <form @submit.prevent="addBudget" class="budget-form">
        <div class="form-row">
          <div class="form-group">
            <label>Название бюджета *</label>
            <input
              v-model="name"
              placeholder="Например: Еда на март"
              required
              class="form-input"
            />
          </div>
          
          <div class="form-group">
            <label>Лимит расходов *</label>
            <input
              v-model.number="plannedAmount"
              type="number"
              min="0"
              step="0.01"
              placeholder="0.00"
              required
              class="form-input"
            />
          </div>
        </div>
        
        <div class="form-row">
          <div class="form-group">
            <label>Категория (необязательно)</label>
            <select v-model="categoryId" class="form-select">
              <option value="">Без категории (все расходы)</option>
              <option
                v-for="c in availableCategories"
                :key="c.id"
                :value="c.id"
              >
                {{ c.name }}
              </option>
            </select>
          </div>
        </div>
        
        <div class="form-row">
          <div class="form-group">
            <label>Начало *</label>
            <input 
              type="date" 
              v-model="startDate" 
              required 
              class="form-input"
            />
          </div>
          
          <div class="form-group">
            <label>Окончание *</label>
            <input 
              type="date" 
              v-model="endDate" 
              required 
              class="form-input"
            />
          </div>
        </div>
        
        <div class="form-actions">
          <button type="submit" class="submit-btn">
            Создать бюджет
          </button>
        </div>
        
        <p v-if="error" class="error-message">{{ error }}</p>
      </form>
    </div>

    <div v-if="loading" class="loading-overlay">
      <div class="loading-spinner"></div>
      <div>Загрузка...</div>
    </div>

    <div v-if="!loading && budgets.length > 0" class="stats-grid">
      <div class="stat-card">
        <div class="stat-label">Общий лимит</div>
        <div class="stat-value total-limit">{{ formatCurrency(totalPlannedAmount) }}</div>
      </div>
      <div class="stat-card">
        <div class="stat-label">Потрачено</div>
        <div class="stat-value total-spent">{{ formatCurrency(totalActualAmount) }}</div>
      </div>
      <div class="stat-card">
        <div class="stat-label">Активных</div>
        <div class="stat-value active-count">{{ activeBudgetsCount }}</div>
      </div>
      <div class="stat-card">
        <div class="stat-label">Осталось</div>
        <div class="stat-value total-remaining">{{ formatCurrency(totalRemainingAmount) }}</div>
      </div>
    </div>

    <div class="budgets-grid">
      <div 
        v-for="budget in budgets" 
        :key="budget.id"
        class="budget-card"
        :class="{ 
          exceeded: budget.isExceeded, 
          completed: !budget.isActive,
          'other-user': isAdminOrManager && budget.userId !== currentUserId,
          'view-only': isManager && budget.userId !== currentUserId
        }"
      >
        <div class="budget-header">
          <div class="budget-name-row">
            <div class="budget-name">{{ budget.name }}</div>
            <div v-if="isAdminOrManager && budget.userName" class="budget-owner">
              Владелец: {{ budget.userName }}
            </div>
          </div>
          <div class="budget-status" :class="getStatusClass(budget)">
            {{ getStatusText(budget) }}
          </div>
        </div>
        
        <div class="budget-category">
          <span class="category-label">Категория:</span>
          <span class="category-value">{{ budget.categoryName || 'Без категории' }}</span>
        </div>
        
        <div class="budget-period">
          {{ formatDate(budget.startDate) }} — {{ formatDate(budget.endDate) }}
          <span v-if="budget.isActive" class="days-remaining">
            • Осталось дней: {{ budget.daysRemaining }}
          </span>
        </div>
  
        <div class="budget-progress">
          <div class="progress-bar-container">
            <div 
              class="progress-bar" 
              :class="getProgressBarClass(budget)"
              :style="{ width: Math.min(100, budget.progressPercentage) + '%' }"
            ></div>
          </div>
          
          <div class="progress-info">
            <div class="amount-spent">{{ formatCurrency(budget.actualAmount) }}</div>
            <div class="progress-percentage">{{ Math.round(budget.progressPercentage * 10) / 10 }}%</div>
            <div class="amount-total">{{ formatCurrency(budget.plannedAmount) }}</div>
          </div>
        </div>
  
        <div class="budget-details">
          <div class="detail-item">
            <span class="detail-label">Осталось:</span>
            <span class="detail-value remaining" :class="{ exceeded: budget.remainingAmount < 0 }">
              {{ formatCurrency(budget.remainingAmount) }}
              <span v-if="budget.remainingAmount < 0" class="exceeded-badge">(превышение)</span>
            </span>
          </div>
          <div class="detail-item">
            <span class="detail-label">В день:</span>
            <span class="detail-value daily">{{ formatCurrency(budget.dailyBudget) }}</span>
          </div>
          <div v-if="isManager && budget.userId !== currentUserId" class="detail-item">
            <span class="detail-label">Только просмотр</span>
            <span class="detail-value view-only-badge">👁️</span>
          </div>
        </div>
        
        <div class="budget-actions">
          <button 
            class="edit-btn" 
            @click="showEditModal(budget)"
            v-if="canEditBudget(budget)"
            :title="!canEditBudget(budget) ? 'Редактирование чужих бюджетов недоступно' : 'Редактировать бюджет'"
          >
            Изменить
          </button>
          <div v-if="!canEditBudget(budget)" class="view-only-text">
            Только просмотр
          </div>
          <button 
            class="delete-btn" 
            @click="deleteBudget(budget)"
            v-if="canDeleteBudget(budget)"
            :title="!canDeleteBudget(budget) ? 'Удаление чужих бюджетов недоступно' : 'Удалить бюджет'"
          >
            Удалить
          </button>
        </div>
      </div>
    </div>

    <div v-if="!loading && budgets.length === 0" class="empty-state">
      <h3>Нет бюджетов</h3>
      <p>{{ isAdminOrManager && selectedUserId === 0 ? 'Нет бюджетов в системе' : 'У пользователя нет бюджетов' }}</p>
    </div>

    <div v-if="showEditModalFlag" class="modal-overlay">
      <div class="modal-content">
        <h3>Редактировать бюджет</h3>
        <p class="modal-subtitle">{{ editingBudget?.name }}</p>
        
        <form @submit.prevent="saveEditedBudget" class="edit-form">
          <div class="form-row">
            <div class="form-group">
              <label>Название *</label>
              <input
                v-model="editingBudget.name"
                required
                class="form-input"
              />
            </div>
            
            <div class="form-group">
              <label>Лимит расходов *</label>
              <input
                v-model.number="editingBudget.plannedAmount"
                type="number"
                min="0"
                step="0.01"
                required
                class="form-input"
              />
            </div>
          </div>
          
          <div class="form-row">
            <div class="form-group">
              <label>Категория</label>
              <select v-model="editingBudget.categoryId" class="form-select">
                <option :value="null">Без категории</option>
                <option
                  v-for="c in availableCategories"
                  :key="c.id"
                  :value="c.id"
                >
                  {{ c.name }}
                </option>
              </select>
            </div>
          </div>
          
          <div class="form-row">
            <div class="form-group">
              <label>Начало *</label>
              <input 
                type="date" 
                v-model="editingBudget.startDate" 
                required 
                class="form-input"
              />
            </div>
            
            <div class="form-group">
              <label>Окончание *</label>
              <input 
                type="date" 
                v-model="editingBudget.endDate" 
                required 
                class="form-input"
              />
            </div>
          </div>
          
          <div class="modal-actions">
            <button type="button" @click="closeEditModal" class="cancel-btn">
              Отмена
            </button>
            <button type="submit" class="submit-btn">
              Сохранить
            </button>
          </div>
          
          <p v-if="editError" class="error-message">{{ editError }}</p>
        </form>
      </div>
    </div>
  </div>
</template>

<script>
import { ref, onMounted, computed } from 'vue'
import { 
  getBudgets, 
  createBudget, 
  deleteBudget as apiDeleteBudget,
  updateBudget as apiUpdateBudget
} from '@/api/budgets/budgetsApi'
import { getCategories } from '@/api/categories/categoriesApi'
import { useAuthStore } from '@/stores/auth'

export default {
  name: 'BudgetsView',
  
  setup() {
    const authStore = useAuthStore()

    const budgets = ref([])
    const allCategories = ref([])
    const allUsers = ref([])
    const error = ref('')
    const loading = ref(true)

    const showEditModalFlag = ref(false)
    const editingBudget = ref(null)
    const editError = ref('')

    const name = ref('')
    const plannedAmount = ref(0)
    const startDate = ref('')
    const endDate = ref('')
    const categoryId = ref('')
    const selectedUserId = ref(0)
    const newBudgetUserId = ref(0)

    const currentUserId = computed(() => {
      return authStore.user?.id || authStore.user?.userId || 0
    })
    
    const isAdmin = computed(() => authStore.user?.role === 'Admin')
    const isManager = computed(() => authStore.user?.role === 'Manager')
    const isAdminOrManager = computed(() => isAdmin.value || isManager.value)
    
    const canCreateBudget = computed(() => {
      if (isAdmin.value) return true
      if (isManager.value) {
        return selectedUserId.value === currentUserId.value
      }
      return true
    })

    const accessibleUsers = computed(() => {
      if (isAdmin.value || isManager.value) {
        return allUsers.value
      }
      return []
    })

    const canEditBudget = (budget) => {
      if (isAdmin.value) return true
      if (isManager.value) {
        return budget.userId === currentUserId.value
      }
      return budget.userId === currentUserId.value
    }

    const canDeleteBudget = (budget) => {
      if (isAdmin.value) return true
      if (isManager.value) {
        return budget.userId === currentUserId.value
      }
      return budget.userId === currentUserId.value
    }

    const loadUsers = async () => {
      if (!isAdminOrManager.value) return
      
      try {
        const token = localStorage.getItem('token')
        if (!token) return
        
        const res = await fetch('http://localhost:5207/api/auth/users', {
          headers: { 
            'Authorization': `Bearer ${token}`,
            'Content-Type': 'application/json'
          }
        })
        
        if (res.ok) {
          const data = await res.json()
          allUsers.value = data || []
          
          if (allUsers.value.length > 0) {
            newBudgetUserId.value = currentUserId.value
          }
        } else {
          console.error('Ошибка при загрузке пользователей:', await res.text())
          allUsers.value = []
        }
      } catch (err) {
        console.error('Ошибка при загрузке пользователей:', err)
        allUsers.value = []
      }
    }

    const onUserFilterChange = () => {
      loadBudgets()
    }

    const loadBudgets = async () => {
      loading.value = true
      try {
        let endpoint = '/budgets'
        
        if (isAdminOrManager.value && selectedUserId.value > 0) {
          endpoint = `/budgets/by-user/${selectedUserId.value}`
        }
        
        const res = await getBudgets(endpoint)
        budgets.value = (res.data || []).map(budget => {
          const now = new Date()
          const start = new Date(budget.startDate)
          const end = new Date(budget.endDate)
          const daysPassed = Math.max(0, Math.ceil((now - start) / (1000 * 60 * 60 * 24)))
          const daysRemaining = Math.max(0, Math.ceil((end - now) / (1000 * 60 * 60 * 24)))
          
          const actualAmount = budget.actualAmount || 0
          const plannedAmount = budget.plannedAmount || 0
          const remainingAmount = plannedAmount - actualAmount
          const progressPercentage = plannedAmount > 0 ? (actualAmount / plannedAmount) * 100 : 0
          const dailyBudget = daysRemaining > 0 ? remainingAmount / daysRemaining : 0
          
          return {
            ...budget,
            isActive: now >= start && now <= end,
            isExceeded: actualAmount > plannedAmount,
            daysRemaining,
            remainingAmount,
            progressPercentage,
            dailyBudget
          }
        })
      } catch (err) {
        console.error('Ошибка загрузки бюджетов:', err)
        error.value = 'Не удалось загрузить бюджеты'
      } finally {
        loading.value = false
      }
    }

    const loadCategories = async () => {
      try {
        const res = await getCategories()
        allCategories.value = res.data || []
      } catch (err) {
        console.error('Ошибка загрузки категорий:', err)
      }
    }

    const availableCategories = computed(() => {
      if (selectedUserId.value > 0) {
        const targetUserId = selectedUserId.value
        return allCategories.value.filter(c => 
          c.userId === targetUserId || c.isSystem === true
        )
      }
      return allCategories.value.filter(c => 
        c.userId === currentUserId.value || c.isSystem === true
      )
    })

    const totalRemainingAmount = computed(() => {
      return budgets.value.reduce((sum, b) => sum + b.remainingAmount, 0)
    })

    const onUserChange = () => {
      categoryId.value = ''
    }

    const addBudget = async () => {
      error.value = ''
      
      if (!name.value.trim()) {
        error.value = 'Введите название бюджета'
        return
      }
      
      if (plannedAmount.value <= 0) {
        error.value = 'Лимит должен быть больше 0'
        return
      }
      
      if (!startDate.value || !endDate.value) {
        error.value = 'Укажите даты начала и окончания'
        return
      }
      
      if (new Date(startDate.value) > new Date(endDate.value)) {
        error.value = 'Дата начала не может быть позже даты окончания'
        return
      }
      
      const start = new Date(startDate.value)
      const end = new Date(endDate.value)
      const diffDays = Math.ceil((end - start) / (1000 * 60 * 60 * 24))
      if (diffDays < 1) {
        error.value = 'Бюджет должен быть как минимум на 1 день'
        return
      }

      const budgetData = {
        name: name.value.trim(),
        plannedAmount: parseFloat(plannedAmount.value),
        startDate: startDate.value,
        endDate: endDate.value,
        categoryId: categoryId.value ? parseInt(categoryId.value) : null
      }
      
      if (isAdmin.value && newBudgetUserId.value > 0 && newBudgetUserId.value !== currentUserId.value) {
        budgetData.userId = newBudgetUserId.value
      } else if (isManager.value && selectedUserId.value === currentUserId.value) {
        budgetData.userId = currentUserId.value
      }

      try {
        await createBudget(budgetData)
        
        name.value = ''
        plannedAmount.value = 0
        startDate.value = ''
        endDate.value = ''
        categoryId.value = ''
        
        if (isAdmin.value) {
          newBudgetUserId.value = currentUserId.value
        }

        await loadBudgets()
        error.value = ''
      } catch (err) {
        console.error('Ошибка создания бюджета:', err)
        error.value = err.response?.data?.message || 'Ошибка при создании бюджета'
      }
    }

    const showEditModal = (budget) => {
      if (!canEditBudget(budget)) {
        alert('Недостаточно прав для редактирования этого бюджета')
        return
      }
      
      editingBudget.value = {
        ...budget,
        categoryId: budget.categoryId || null,
        startDate: budget.startDate.split('T')[0], 
        endDate: budget.endDate.split('T')[0]
      }
      showEditModalFlag.value = true
      editError.value = ''
    }

    const closeEditModal = () => {
      showEditModalFlag.value = false
      editingBudget.value = null
      editError.value = ''
    }

    const saveEditedBudget = async () => {
      if (!editingBudget.value) return
      
      editError.value = ''
     
      if (!editingBudget.value.name.trim()) {
        editError.value = 'Введите название бюджета'
        return
      }
      
      if (editingBudget.value.plannedAmount <= 0) {
        editError.value = 'Лимит должен быть больше 0'
        return
      }
      
      if (!editingBudget.value.startDate || !editingBudget.value.endDate) {
        editError.value = 'Укажите даты начала и окончания'
        return
      }
      
      if (new Date(editingBudget.value.startDate) > new Date(editingBudget.value.endDate)) {
        editError.value = 'Дата начала не может быть позже даты окончания'
        return
      }
      
      const start = new Date(editingBudget.value.startDate)
      const end = new Date(editingBudget.value.endDate)
      const diffDays = Math.ceil((end - start) / (1000 * 60 * 60 * 24))
      if (diffDays < 1) {
        editError.value = 'Бюджет должен быть как минимум на 1 день'
        return
      }

      try {
        const updateData = {
          id: editingBudget.value.id,
          name: editingBudget.value.name.trim(),
          plannedAmount: parseFloat(editingBudget.value.plannedAmount),
          startDate: editingBudget.value.startDate,
          endDate: editingBudget.value.endDate,
          categoryId: editingBudget.value.categoryId
        }
        
        await apiUpdateBudget(editingBudget.value.id, updateData)
        
        closeEditModal()
        await loadBudgets()
      } catch (err) {
        console.error('Ошибка обновления бюджета:', err)
        editError.value = err.response?.data?.message || 'Ошибка при обновлении бюджета'
      }
    }

    const deleteBudget = async (budget) => {
      if (!canDeleteBudget(budget)) {
        alert('Недостаточно прав для удаления этого бюджета')
        return
      }
      
      if (!confirm(`Удалить бюджет "${budget.name}"?`)) return
      
      try {
        await apiDeleteBudget(budget.id)
        await loadBudgets()
      } catch (err) {
        console.error('Ошибка удаления бюджета:', err)
        error.value = 'Ошибка при удалении бюджета'
      }
    }

    const formatDate = (val) => {
      if (!val) return '—'
      return new Date(val).toLocaleDateString('ru-RU', {
        day: 'numeric',
        month: 'short',
        year: 'numeric'
      })
    }

    const formatCurrency = (amount) => {
      return new Intl.NumberFormat('ru-RU', {
        style: 'currency',
        currency: 'RUB',
        minimumFractionDigits: 0
      }).format(amount)
    }

    const getStatusClass = (budget) => {
      if (!budget.isActive) return 'completed'
      if (budget.isExceeded) return 'exceeded'
      if (budget.progressPercentage >= 80) return 'warning'
      return 'active'
    }

    const getStatusText = (budget) => {
      if (!budget.isActive) return 'Завершен'
      if (budget.isExceeded) return 'Превышен'
      if (budget.progressPercentage >= 80) return 'Почти исчерпан'
      return 'Активен'
    }

    const getProgressBarClass = (budget) => {
      if (budget.isExceeded) return 'exceeded'
      if (budget.progressPercentage >= 80) return 'warning'
      return 'normal'
    }

    const totalPlannedAmount = computed(() => {
      return budgets.value.reduce((sum, b) => sum + b.plannedAmount, 0)
    })

    const totalActualAmount = computed(() => {
      return budgets.value.reduce((sum, b) => sum + (b.actualAmount || 0), 0)
    })

    const activeBudgetsCount = computed(() => {
      return budgets.value.filter(b => b.isActive).length
    })

    onMounted(async () => {
      if (isAdminOrManager.value) {
        await loadUsers()
        newBudgetUserId.value = currentUserId.value
      }
      
      await loadCategories()
      await loadBudgets()
    })

    return {
      budgets,
      allCategories,
      allUsers,
      error,
      loading,
      showEditModalFlag,
      editingBudget,
      editError,
      name,
      plannedAmount,
      startDate,
      endDate,
      categoryId,
      selectedUserId,
      newBudgetUserId,
      currentUserId,
      isAdmin,
      isManager,
      isAdminOrManager,
      canCreateBudget,
      accessibleUsers,
      canEditBudget,
      canDeleteBudget,
      loadUsers,
      onUserFilterChange,
      loadBudgets,
      loadCategories,
      availableCategories,
      totalRemainingAmount,
      onUserChange,
      addBudget,
      showEditModal,
      closeEditModal,
      saveEditedBudget,
      deleteBudget,
      formatDate,
      formatCurrency,
      getStatusClass,
      getStatusText,
      getProgressBarClass,
      totalPlannedAmount,
      totalActualAmount,
      activeBudgetsCount
    }
  }
}
</script>

<style scoped>
.budgets-view {
  padding: 20px;
  max-width: 1200px;
  margin: 0 auto;
}

.header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 30px;
  flex-wrap: wrap;
  gap: 15px;
}

h1 {
  color: #d81b60;
  margin: 0;
  font-size: 28px;
}

.total-summary {
  font-size: 18px;
  color: #555;
  background: #fce4ec;
  padding: 12px 20px;
  border-radius: 10px;
  border: 2px solid #f8bbd0;
  font-weight: 600;
}

.total-count {
  color: #d81b60;
  font-weight: 800;
  font-size: 20px;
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
  margin-bottom: 15px;
}

.card {
  background: white;
  border-radius: 12px;
  padding: 25px;
  margin-bottom: 30px;
  box-shadow: 0 4px 12px rgba(216, 27, 96, 0.05);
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

.budget-form {
  display: flex;
  flex-direction: column;
  gap: 20px;
}

.form-row {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
  gap: 20px;
}

@media (max-width: 768px) {
  .form-row,
  .filter-row {
    grid-template-columns: 1fr;
  }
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

.error-message {
  color: #d32f2f;
  background: #ffebee;
  padding: 12px;
  border-radius: 8px;
  margin-top: 10px;
  font-size: 14px;
  border: 1px solid #ffcdd2;
}

.loading-overlay {
  position: fixed;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background: rgba(255, 255, 255, 0.95);
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  z-index: 1000;
  backdrop-filter: blur(2px);
}

.loading-spinner {
  width: 50px;
  height: 50px;
  border: 4px solid #f3f3f3;
  border-top: 4px solid #f06292;
  border-radius: 50%;
  animation: spin 1s linear infinite;
  margin-bottom: 20px;
}

@keyframes spin {
  0% { transform: rotate(0deg); }
  100% { transform: rotate(360deg); }
}

.stats-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
  gap: 20px;
  margin-bottom: 30px;
}

.stat-card {
  background: white;
  border-radius: 12px;
  padding: 20px;
  text-align: center;
  box-shadow: 0 4px 12px rgba(216, 27, 96, 0.05);
  border: 2px solid #f8bbd0;
  transition: all 0.3s;
}

.stat-card:hover {
  transform: translateY(-5px);
  box-shadow: 0 8px 25px rgba(216, 27, 96, 0.1);
  border-color: #f06292;
}

.stat-label {
  font-size: 14px;
  color: #666;
  margin-bottom: 8px;
  font-weight: 600;
}

.stat-value {
  font-size: 24px;
  font-weight: 800;
}

.total-limit {
  color: #d81b60;
}

.total-spent {
  color: #f06292;
}

.active-count {
  color: #4caf50;
}

.total-remaining {
  color: #2196f3;
}

.budgets-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(300px, 1fr));
  gap: 20px;
  margin-top: 30px;
}

@media (max-width: 768px) {
  .budgets-grid {
    grid-template-columns: 1fr;
  }
}

.budget-card {
  background: white;
  border-radius: 12px;
  padding: 20px;
  box-shadow: 0 4px 12px rgba(216, 27, 96, 0.05);
  border: 2px solid #f8bbd0;
  transition: all 0.3s;
}

.budget-card:hover {
  transform: translateY(-5px);
  box-shadow: 0 8px 25px rgba(216, 27, 96, 0.1);
  border-color: #f06292;
}

.budget-card.exceeded {
  border-color: #f44336;
  background: #ffebee;
}

.budget-card.completed {
  border-color: #ccc;
  background: #fafafa;
  border-style: dashed;
}

.budget-card.other-user {
  border-left: 4px solid #7B1FA2;
}

.budget-card.view-only {
  background: linear-gradient(135deg, #f9f9f9, #f5f5f5);
  border-color: #e0e0e0;
}

.budget-card.view-only:hover {
  border-color: #bdbdbd;
  box-shadow: 0 8px 25px rgba(0, 0, 0, 0.05);
}

.budget-header {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  margin-bottom: 15px;
  padding-bottom: 15px;
  border-bottom: 1px solid #f0f0f0;
}

.budget-name-row {
  flex: 1;
  padding-right: 10px;
}

.budget-name {
  font-weight: 700;
  color: #333;
  font-size: 18px;
  margin-bottom: 5px;
}

.budget-owner {
  font-size: 12px;
  color: #666;
  background: #f5f5f5;
  padding: 4px 8px;
  border-radius: 4px;
  display: inline-block;
  margin-top: 5px;
}

.budget-status {
  padding: 4px 12px;
  border-radius: 20px;
  font-size: 12px;
  font-weight: 600;
  white-space: nowrap;
}

.budget-status.active {
  background: #e8f5e9;
  color: #2e7d32;
}

.budget-status.warning {
  background: #fff3e0;
  color: #ef6c00;
}

.budget-status.exceeded {
  background: #ffebee;
  color: #d32f2f;
}

.budget-status.completed {
  background: #f5f5f5;
  color: #666;
}

.budget-category {
  margin-bottom: 10px;
  font-size: 14px;
}

.category-label {
  color: #666;
}

.category-value {
  color: #333;
  font-weight: 600;
  margin-left: 5px;
}

.budget-period {
  color: #999;
  font-size: 13px;
  margin-bottom: 16px;
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 10px;
}

.days-remaining {
  color: #2196f3;
  font-weight: 500;
}

.budget-progress {
  margin-bottom: 20px;
}

.progress-bar-container {
  height: 10px;
  background: #f0f0f0;
  border-radius: 5px;
  overflow: hidden;
  margin-bottom: 8px;
}

.progress-bar {
  height: 100%;
  border-radius: 5px;
  transition: width 0.5s ease;
}

.progress-bar.normal {
  background: linear-gradient(90deg, #4caf50, #8bc34a);
}

.progress-bar.warning {
  background: linear-gradient(90deg, #ff9800, #ffb74d);
}

.progress-bar.exceeded {
  background: linear-gradient(90deg, #f44336, #ef5350);
}

.progress-info {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.amount-spent {
  font-weight: 600;
  font-size: 14px;
  color: #f06292;
}

.progress-percentage {
  font-weight: 700;
  font-size: 16px;
  color: #333;
}

.amount-total {
  font-weight: 600;
  font-size: 14px;
  color: #666;
}

.budget-details {
  margin-bottom: 20px;
}

.detail-item {
  display: flex;
  justify-content: space-between;
  margin-bottom: 8px;
  font-size: 14px;
}

.detail-label {
  color: #666;
}

.detail-value {
  font-weight: 600;
}

.detail-value.remaining {
  color: #4caf50;
}

.detail-value.remaining.exceeded {
  color: #d32f2f;
}

.detail-value.daily {
  color: #2196f3;
}

.detail-value.view-only-badge {
  color: #7B1FA2;
  font-weight: bold;
}

.exceeded-badge {
  font-size: 12px;
  color: #d32f2f;
  margin-left: 5px;
  font-weight: bold;
}

.budget-actions {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 10px;
}

.edit-btn {
  padding: 10px 20px;
  background: #e3f2fd;
  color: #1976d2;
  border: 1px solid #bbdefb;
  border-radius: 6px;
  font-size: 14px;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.2s;
  flex: 1;
}

.edit-btn:hover {
  background: #bbdefb;
  transform: translateY(-1px);
}

.delete-btn {
  padding: 10px 20px;
  background: #ffebee;
  color: #c2185b;
  border: 1px solid #ffcdd2;
  border-radius: 6px;
  font-size: 14px;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.2s;
  flex: 1;
}

.delete-btn:hover {
  background: #ffcdd2;
  transform: translateY(-1px);
}

.view-only-text {
  text-align: center;
  width: 100%;
  padding: 10px;
  background: #f5f5f5;
  color: #666;
  border-radius: 6px;
  font-size: 13px;
  font-weight: 600;
  border: 1px dashed #bdbdbd;
}

.empty-state {
  text-align: center;
  padding: 60px 20px;
  color: #888;
}

.empty-state h3 {
  color: #666;
  margin-bottom: 10px;
  font-size: 20px;
}

.empty-state p {
  font-size: 16px;
  max-width: 400px;
  margin: 0 auto;
  line-height: 1.5;
}

.modal-overlay {
  position: fixed;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background: rgba(0, 0, 0, 0.5);
  display: flex;
  justify-content: center;
  align-items: center;
  z-index: 1000;
}

.modal-content {
  background: white;
  border-radius: 12px;
  padding: 30px;
  max-width: 500px;
  width: 90%;
  max-height: 90vh;
  overflow-y: auto;
  box-shadow: 0 10px 30px rgba(0, 0, 0, 0.2);
}

.modal-content h3 {
  color: #d81b60;
  margin-top: 0;
  margin-bottom: 5px;
}

.modal-subtitle {
  color: #666;
  margin-bottom: 20px;
  font-size: 14px;
}

.edit-form {
  display: flex;
  flex-direction: column;
  gap: 20px;
}

.modal-actions {
  display: flex;
  justify-content: flex-end;
  gap: 12px;
  margin-top: 20px;
}

.cancel-btn {
  padding: 10px 20px;
  background: #f5f5f5;
  color: #666;
  border: 1px solid #e0e0e0;
  border-radius: 6px;
  font-size: 14px;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.2s;
}

.cancel-btn:hover {
  background: #e0e0e0;
}

@media (max-width: 768px) {
  .modal-content {
    width: 95%;
    padding: 20px;
  }
  
  .modal-actions {
    flex-direction: column;
  }
}
</style>