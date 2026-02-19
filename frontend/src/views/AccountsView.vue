<template>
  <div class="accounts-view">
    <div class="header">
      <h1>Счета</h1>
      <div class="total-balance">
        Общий баланс: <span class="total-amount">{{ formatCurrency(totalBalance) }}</span>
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
      </div>
    </div>

    <div v-if="canCreateAccount" class="card form-card">
      <h3>Добавить новый счет</h3>
      <form @submit.prevent="addAccount" class="account-form">
        <div class="form-row">
          <div class="form-group">
            <label>Название счета *</label>
            <input 
              v-model="name" 
              placeholder="Название счета"
              required
              class="form-input"
            />
          </div>
          
          <div class="form-group">
            <label>Начальный баланс *</label>
            <input 
              v-model.number="balance" 
              type="number" 
              min="0"
              step="1"
              placeholder="Баланс"
              required
              class="form-input"
            />
            <small class="form-hint">Только целые числа (без копеек)</small>
          </div>
        </div>

        <div v-if="isAdmin" class="form-row">
          <div class="form-group">
            <label>Для пользователя</label>
            <select v-model="newAccountUserId" class="form-select">
              <option v-for="user in accessibleUsers" :key="user.id" :value="user.id">
                {{ user.fullName || user.email }}
              </option>
            </select>
          </div>
        </div>
        
        <div class="form-actions">
          <button type="submit" class="submit-btn" :disabled="!name || balance < 0">
            Создать счет
          </button>
        </div>
      </form>
    </div>

    <div class="accounts-grid">
      <div 
        v-for="account in filteredAccounts" 
        :key="account.id"
        class="account-card"
        :class="{ 
          'zero-balance': account.balance === 0,
          'other-user': isAdminOrManager && account.userId !== currentUserId,
          'view-only': isManager && account.userId !== currentUserId
        }"
      >
        <div class="account-header">
          <div class="account-name-row">
            <div class="account-name">{{ account.name }}</div>
            <div v-if="isAdminOrManager && selectedUserId === 0 && account.userName" class="account-owner">
              Владелец: {{ account.userName }}
            </div>
          </div>
          <div class="account-balance" :class="{ positive: account.balance > 0, negative: account.balance < 0 }">
            {{ formatCurrency(account.balance) }}
          </div>
        </div>
        
        <div class="account-details">
          <div v-if="isAdminOrManager && selectedUserId === 0 && account.userId !== currentUserId" class="account-info">
            <span class="info-label">ID владельца:</span>
            <span class="info-value">{{ account.userId }}</span>
          </div>
          <div class="account-info">
            <span class="info-label">Создан:</span>
            <span class="info-value">{{ formatDate(account.createdAt) }}</span>
          </div>
          <div class="account-info">
            <span class="info-label">Статус:</span>
            <span class="info-value" :class="{ active: account.isActive, inactive: !account.isActive }">
              {{ account.isActive ? 'Активен' : 'Неактивен' }}
            </span>
          </div>
          <div v-if="isManager && account.userId !== currentUserId" class="account-info">
            <span class="info-label">Только просмотр</span>
            <span class="info-value view-only-badge">👁️</span>
          </div>
        </div>
        
        <div class="account-actions">
          <button 
            class="delete-btn" 
            @click="deleteAccount(account)"
            :disabled="account.balance !== 0 || !canDeleteAccount(account)"
            :title="getDeleteTooltip(account)"
            v-if="canDeleteAccount(account)"
          >
            Удалить
          </button>
          <div v-if="!canDeleteAccount(account)" class="view-only-text">
            Только просмотр
          </div>
        </div>
        
        <div v-if="account.balance !== 0 && canDeleteAccount(account)" class="delete-hint">
          Для удаления счета баланс должен быть равен 0
        </div>
        <div v-if="!canDeleteAccount(account) && account.balance === 0" class="delete-hint">
          Нельзя удалять чужие счета
        </div>
      </div>
    </div>

    <div v-if="filteredAccounts.length === 0" class="empty-state">
      <h3>Нет счетов</h3>
      <p>{{ isAdminOrManager && selectedUserId === 0 ? 'Нет счетов в системе' : 'У пользователя нет счетов' }}</p>
    </div>

    <div v-if="loading" class="loading-overlay">
      <div class="loading-spinner"></div>
      <div>Загрузка...</div>
    </div>
  </div>
</template>

<script>
import { ref, onMounted, computed } from 'vue'
import { getAccounts, createAccount, deleteAccount as deleteAccountApi } from '@/api/accounts/accountsApi'
import { useAuthStore } from '@/stores/auth'

export default {
  name: 'AccountsView',
  
  setup() {
    const authStore = useAuthStore()

    const accounts = ref([])
    const name = ref('')
    const balance = ref(0)
    const loading = ref(false)
    const allUsers = ref([])
    const selectedUserId = ref(0)
    const newAccountUserId = ref(0)

    const currentUserId = computed(() => {
      const id = authStore.user?.id || authStore.user?.userId || 0
      return id
    })

    const isAdmin = computed(() => authStore.user?.role === 'Admin')
    const isManager = computed(() => authStore.user?.role === 'Manager')
    const isAdminOrManager = computed(() => isAdmin.value || isManager.value)
    const canCreateAccount = computed(() => {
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

    const filteredAccounts = computed(() => {
      if (isAdminOrManager.value) {
        if (selectedUserId.value === 0) {
          return accounts.value
        } else {
          return accounts.value.filter(a => a.userId === selectedUserId.value)
        }
      } else {
        return accounts.value.filter(a => a.userId === currentUserId.value)
      }
    })

    const totalBalance = computed(() => {
      const myAccounts = accounts.value.filter(a => a.userId === currentUserId.value)
      return myAccounts.reduce((sum, account) => sum + Number(account.balance), 0)
    })

    const formatCurrency = (amount) => {
      return new Intl.NumberFormat('ru-RU', {
        style: 'currency',
        currency: 'RUB',
        minimumFractionDigits: 0,
        maximumFractionDigits: 0
      }).format(amount)
    }

    const formatDate = (dateString) => {
      if (!dateString) return '—'
      const date = new Date(dateString)
      return date.toLocaleDateString('ru-RU')
    }

    const canDeleteAccount = (account) => {
      if (isAdmin.value) {
        return true
      }
      if (isManager.value) {
        return account.userId === currentUserId.value
      }
      return account.userId === currentUserId.value
    }

    const getDeleteTooltip = (account) => {
      if (account.balance !== 0) {
        return 'Нельзя удалить счет с ненулевым балансом'
      }
      if (!canDeleteAccount(account)) {
        return 'Нельзя удалять чужие счета'
      }
      return 'Удалить счет'
    }

    // ИСПРАВЛЕНО: Используем прямой fetch как в ReportsView
    const loadUsers = async () => {
      if (!isAdminOrManager.value) return
      
      try {
        const token = localStorage.getItem('token')
        if (!token) return
        
        // Используем endpoint из AuthController или UsersController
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
            newAccountUserId.value = currentUserId.value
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
      loadAccounts()
    }

    const loadAccounts = async () => {
      loading.value = true
      try {
        const response = await getAccounts()
        accounts.value = response.data || []
      } catch (err) {
        console.error('Ошибка при загрузке счетов:', err)
        alert('Ошибка при загрузке счетов')
      } finally {
        loading.value = false
      }
    }

    const addAccount = async () => {
      if (!name.value.trim()) {
        alert('Введите название счета')
        return
      }
      
      if (balance.value < 0) {
        alert('Баланс не может быть отрицательным')
        return
      }
      
      try {
        const accountData = {
          name: name.value.trim(),
          balance: Number(balance.value),
          currency: 'RUB'
        }
        
        if (isAdmin.value && newAccountUserId.value > 0 && newAccountUserId.value !== currentUserId.value) {
          accountData.userId = newAccountUserId.value
        } else if (isManager.value && selectedUserId.value === currentUserId.value) {
          accountData.userId = currentUserId.value
        }
        
        await createAccount(accountData)
    
        name.value = ''
        balance.value = 0
        if (isAdmin.value) {
          newAccountUserId.value = currentUserId.value
        }
        
        await loadAccounts()
        alert('Счет успешно создан!')
      } catch (err) {
        console.error('Ошибка при создании счета:', err)
        alert('Ошибка при создании счета: ' + (err.response?.data?.message || err.message))
      }
    }

    const deleteAccount = async (account) => {
      if (account.balance !== 0) {
        alert('Нельзя удалить счет с ненулевым балансом. Обнулите баланс перед удалением.')
        return
      }
      
      if (!canDeleteAccount(account)) {
        alert('Нельзя удалять чужие счета')
        return
      }
      
      if (!confirm(`Удалить счет "${account.name}"?`)) {
        return
      }
      
      try {
        await deleteAccountApi(account.id)
        await loadAccounts()
        alert('Счет успешно удален!')
      } catch (err) {
        console.error('Ошибка при удалении счета:', err)
        alert('Ошибка при удалении счета: ' + (err.response?.data?.message || err.message))
      }
    }

    onMounted(async () => {
      if (isAdminOrManager.value) {
        await loadUsers()
      }
      await loadAccounts()
    })

    return {
      accounts,
      name,
      balance,
      loading,
      allUsers,
      selectedUserId,
      newAccountUserId,
      currentUserId,
      isAdmin,
      isManager,
      isAdminOrManager,
      canCreateAccount,
      accessibleUsers,
      filteredAccounts,
      totalBalance,
      formatCurrency,
      formatDate,
      canDeleteAccount,
      getDeleteTooltip,
      loadUsers,
      onUserFilterChange,
      loadAccounts,
      addAccount,
      deleteAccount
    }
  }
}
</script>

<style scoped>
.accounts-view {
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

.total-balance {
  font-size: 18px;
  color: #555;
  background: #fce4ec;
  padding: 12px 20px;
  border-radius: 10px;
  border: 2px solid #f8bbd0;
  font-weight: 600;
}

.total-amount {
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

.manager-notice {
  background: linear-gradient(135deg, rgba(123, 31, 162, 0.1), rgba(156, 39, 176, 0.1));
  border-left: 3px solid #7B1FA2;
  padding: 12px 15px;
  border-radius: 6px;
  display: flex;
  align-items: center;
  gap: 12px;
  font-size: 13px;
}

.manager-badge {
  background: #7B1FA2;
  color: white;
  padding: 5px 10px;
  border-radius: 15px;
  font-weight: bold;
  font-size: 11px;
  white-space: nowrap;
}

.manager-hint {
  color: #6a1b9a;
  flex: 1;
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

.account-form {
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

.accounts-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(300px, 1fr));
  gap: 20px;
  margin-top: 30px;
}

@media (max-width: 768px) {
  .accounts-grid {
    grid-template-columns: 1fr;
  }
}

.account-card {
  background: white;
  border-radius: 12px;
  padding: 20px;
  box-shadow: 0 4px 12px rgba(216, 27, 96, 0.05);
  border: 2px solid #f8bbd0;
  transition: all 0.3s;
}

.account-card:hover {
  transform: translateY(-5px);
  box-shadow: 0 8px 25px rgba(216, 27, 96, 0.1);
  border-color: #f06292;
}

.account-card.zero-balance {
  border-style: dashed;
  border-color: #ccc;
  background: #fafafa;
}

.account-card.zero-balance:hover {
  border-color: #999;
}

.account-card.other-user {
  border-left: 4px solid #7B1FA2;
}

.account-card.view-only {
  background: linear-gradient(135deg, #f9f9f9, #f5f5f5);
  border-color: #e0e0e0;
}

.account-card.view-only:hover {
  border-color: #bdbdbd;
  box-shadow: 0 8px 25px rgba(0, 0, 0, 0.05);
}

.account-header {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  margin-bottom: 15px;
  padding-bottom: 15px;
  border-bottom: 1px solid #f0f0f0;
}

.account-name-row {
  flex: 1;
  padding-right: 10px;
}

.account-name {
  font-weight: 700;
  color: #333;
  font-size: 18px;
  margin-bottom: 5px;
}

.account-owner {
  font-size: 12px;
  color: #666;
  background: #f5f5f5;
  padding: 4px 8px;
  border-radius: 4px;
  display: inline-block;
  margin-top: 5px;
}

.account-balance {
  font-weight: 800;
  font-size: 20px;
  white-space: nowrap;
}

.account-balance.positive {
  color: #2e7d32;
}

.account-balance.negative {
  color: #c2185b;
}

.account-balance:not(.positive):not(.negative) {
  color: #666;
}

.account-details {
  margin-bottom: 20px;
}

.account-info {
  display: flex;
  justify-content: space-between;
  margin-bottom: 8px;
  font-size: 14px;
}

.info-label {
  color: #666;
}

.info-value {
  color: #333;
  font-weight: 500;
}

.info-value.active {
  color: #2e7d32;
}

.info-value.inactive {
  color: #f44336;
}

.view-only-badge {
  color: #7B1FA2;
  font-weight: bold;
}

.account-actions {
  display: flex;
  justify-content: flex-end;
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
  width: 100%;
}

.delete-btn:hover:not(:disabled) {
  background: #ffcdd2;
  transform: translateY(-1px);
}

.delete-btn:disabled {
  background: #f5f5f5;
  color: #aaa;
  border-color: #e0e0e0;
  cursor: not-allowed;
  transform: none;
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

.delete-hint {
  margin-top: 10px;
  font-size: 12px;
  color: #ff9800;
  text-align: center;
  padding: 8px;
  background: #fff3e0;
  border-radius: 4px;
  border: 1px dashed #ffb74d;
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
</style>
