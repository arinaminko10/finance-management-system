<template>
  <div class="transactions-view">
    <h1>Транзакции</h1>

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

    <div v-if="canCreateTransaction" class="card form-card">
      <h3>Добавить транзакцию</h3>
      <form @submit.prevent="addTransaction" class="transaction-form">
        <div class="form-row">
          <div class="form-group">
            <label>Сумма *</label>
            <input
              type="number"
              v-model.number="amount"
              min="1"
              step="1"
              placeholder="Сумма в рублях"
              required
              class="form-input"
            />
            <small class="form-hint">Только целые числа</small>
          </div>

          <div class="form-group">
            <label>Тип операции *</label>
            <div class="transaction-type">
              <label class="type-option">
                <input 
                  type="radio" 
                  v-model="transactionType" 
                  value="income"
                  class="type-radio"
                />
                <div class="type-card">
                  <span class="type-title">Доход</span>
                </div>
              </label>
              
              <label class="type-option">
                <input 
                  type="radio" 
                  v-model="transactionType" 
                  value="expense"
                  class="type-radio"
                />
                <div class="type-card">
                  <span class="type-title">Расход</span>
                </div>
              </label>
            </div>
          </div>
        </div>

        <div class="form-row">
          <div class="form-group">
            <label>Счет *</label>
            <select v-model="accountId" required class="form-select">
              <option disabled value="">Выберите счет</option>
              <option v-for="a in availableAccounts" :key="a.id" :value="a.id">
                {{ a.name }} ({{ formatAmount(a.balance) }} ₽)
              </option>
            </select>
          </div>

          <div class="form-group">
            <label>Категория</label>
            <select v-model="categoryId" class="form-select">
              <option value="">Без категории</option>
              <option v-for="c in availableCategories" :key="c.id" :value="c.id">
                {{ c.name }}
              </option>
            </select>
          </div>
        </div>

        <div v-if="isAdmin" class="form-row">
          <div class="form-group">
            <label>Для пользователя</label>
            <select v-model="newTransactionUserId" class="form-select">
              <option v-for="user in accessibleUsers" :key="user.id" :value="user.id">
                {{ user.fullName || user.email }}
              </option>
            </select>
          </div>
        </div>

        <div class="form-actions">
          <button type="submit" class="submit-btn" :disabled="!accountId || !amount">
            Добавить транзакцию
          </button>
        </div>
      </form>
    </div>

    <div class="card transactions-card">
      <div class="card-header">
        <h3>История транзакций</h3>
        <div class="total-summary">
          <span class="total-income">Доходы: {{ formatAmount(totalIncome) }} ₽</span>
          <span class="total-expense">Расходы: {{ formatAmount(totalExpense) }} ₽</span>
          <span class="total-balance">Итого: {{ formatAmount(totalIncome - totalExpense) }} ₽</span>
        </div>
      </div>

      <div v-if="transactions.length === 0" class="empty-state">
        <p>{{ isAdminOrManager && selectedUserId === 0 ? 'Нет транзакций в системе' : 'У пользователя нет транзакций' }}</p>
      </div>

      <div v-else class="transactions-table">
        <table>
          <thead>
            <tr>
              <th>Дата</th>
              <th>Тип</th>
              <th>Сумма</th>
              <th>Счет</th>
              <th>Категория</th>
              <th v-if="isAdminOrManager">Владелец</th>
              <th>Действия</th>
            </tr>
          </thead>
          <tbody>
            <tr 
              v-for="t in transactions" 
              :key="t.id"
              :class="{ 'other-user': isAdminOrManager && t.userId !== currentUserId }"
            >
              <td>{{ formatDate(t.date) }}</td>
              <td>
                <span :class="t.isExpense ? 'type-badge expense' : 'type-badge income'">
                  {{ t.isExpense ? 'Расход' : 'Доход' }}
                </span>
              </td>
              <td :class="t.isExpense ? 'expense-amount' : 'income-amount'">
                {{ t.isExpense ? '-' : '+' }}{{ formatAmount(t.amount) }} ₽
              </td>
              <td>{{ t.accountName || 'Счет не найден' }}</td>
              <td>{{ t.categoryName || 'Без категории' }}</td>
              <td v-if="isAdminOrManager">
                {{ allUsers.find(u => u.id === t.userId)?.fullName || allUsers.find(u => u.id === t.userId)?.email || 'Неизвестно' }}
                <span v-if="isManager && t.userId !== currentUserId" class="view-badge">👁️</span>
              </td>
              <td>
                <button 
                  class="delete-btn" 
                  @click="removeTransaction(t)"
                  v-if="canDeleteTransaction(t)"
                  :title="!canDeleteTransaction(t) ? 'Удаление чужих транзакций недоступно' : 'Удалить транзакцию'"
                >
                  Удалить
                </button>
                <span v-if="!canDeleteTransaction(t)" class="view-only">
                  Только просмотр
                </span>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>

    <div v-if="loading" class="loading-overlay">
      <div class="loading-spinner"></div>
      <div>Загрузка...</div>
    </div>
  </div>
</template>

<script>
import { ref, onMounted, computed } from 'vue'
import {
  getTransactions,
  createTransaction,
  deleteTransaction
} from '@/api/transactions/transactionsApi'
import { getAccounts } from '@/api/accounts/accountsApi'
import { getCategories } from '@/api/categories/categoriesApi'
import { useAuthStore } from '@/stores/auth'

export default {
  name: 'TransactionsView',
  
  setup() {
    const authStore = useAuthStore()

    const amount = ref(null)
    const accountId = ref('')
    const categoryId = ref('')
    const transactionType = ref('expense')
    const selectedUserId = ref(0)
    const newTransactionUserId = ref(0)
    const loading = ref(false)

    const transactions = ref([])
    const allAccounts = ref([])
    const allCategories = ref([])
    const allUsers = ref([])

    const currentUserId = computed(() => {
      const id = authStore.user?.id || authStore.user?.userId || 0
      return id
    })

    const isAdmin = computed(() => authStore.user?.role === 'Admin')
    const isManager = computed(() => authStore.user?.role === 'Manager')
    const isAdminOrManager = computed(() => isAdmin.value || isManager.value)
    const canCreateTransaction = computed(() => {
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

    const canDeleteTransaction = (transaction) => {
      if (isAdmin.value) return true
      if (isManager.value) {
        return transaction.userId === currentUserId.value
      }
      return transaction.userId === currentUserId.value
    }

    // ИСПРАВЛЕНО: Используем прямой fetch как в AccountsView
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
            newTransactionUserId.value = currentUserId.value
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
      loadTransactions()
      loadAccounts()
      loadCategories()
    }

    const loadTransactions = async () => {
      loading.value = true
      try {
        if (isAdminOrManager.value && selectedUserId.value > 0) {
          const res = await getTransactions(`/transactions/by-user/${selectedUserId.value}`)
          transactions.value = res.data || []
        } else {
          const res = await getTransactions()
          transactions.value = res.data || []
        }
      } catch (err) {
        console.error('Ошибка при загрузке транзакций:', err)
        alert('Ошибка при загрузке транзакций')
      } finally {
        loading.value = false
      }
    }

    const loadAccounts = async () => {
      try {
        const res = await getAccounts()
        allAccounts.value = res.data || []
      } catch (err) {
        console.error('Ошибка при загрузке счетов:', err)
      }
    }

    const loadCategories = async () => {
      try {
        const res = await getCategories()
        allCategories.value = res.data || []
      } catch (err) {
        console.error('Ошибка при загрузке категорий:', err)
      }
    }

    const availableAccounts = computed(() => {
      if (isAdmin.value && newTransactionUserId.value > 0) {
        return allAccounts.value.filter(a => a.userId === newTransactionUserId.value)
      } else if (selectedUserId.value > 0) {
        return allAccounts.value.filter(a => a.userId === selectedUserId.value)
      } else {
        return allAccounts.value.filter(a => a.userId === currentUserId.value)
      }
    })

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

    const totalIncome = computed(() => {
      return transactions.value
        .filter(t => !t.isExpense)
        .reduce((sum, t) => sum + Number(t.amount), 0)
    })

    const totalExpense = computed(() => {
      return transactions.value
        .filter(t => t.isExpense)
        .reduce((sum, t) => sum + Number(t.amount), 0)
    })

    const addTransaction = async () => {
      if (!accountId.value) {
        alert('Выберите счет')
        return
      }

      if (!amount.value || amount.value < 1) {
        alert('Введите корректную сумму (минимум 1 рубль)')
        return
      }

      const isExpense = transactionType.value === 'expense'
      
      const transactionData = {
        amount: amount.value,
        description: '',
        accountId: accountId.value,
        categoryId: categoryId.value || null,
        isExpense: isExpense,
        isTransfer: false,
        date: new Date().toISOString()
      }
      
      if (isAdmin.value && newTransactionUserId.value > 0 && newTransactionUserId.value !== currentUserId.value) {
        transactionData.userId = newTransactionUserId.value
      } else if (isManager.value && selectedUserId.value === currentUserId.value) {
        transactionData.userId = currentUserId.value
      }

      try {
        await createTransaction(transactionData)
        
        amount.value = null
        accountId.value = ''
        categoryId.value = ''
        transactionType.value = 'expense'
        
        if (isAdmin.value) {
          newTransactionUserId.value = currentUserId.value
        }

        await loadTransactions()
        await loadAccounts()
        
        alert('Транзакция успешно создана!')
      } catch (err) {
        console.error('Ошибка при создании транзакции:', err)
        alert('Ошибка при создании транзакции: ' + (err.response?.data?.message || err.message))
      }
    }

    const removeTransaction = async (transaction) => {
      if (!canDeleteTransaction(transaction)) {
        alert('Недостаточно прав для удаления этой транзакции')
        return
      }
      
      if (!confirm(`Удалить транзакцию ${transaction.isExpense ? 'расхода' : 'дохода'} на ${formatAmount(transaction.amount)} ₽?`)) return
      
      try {
        await deleteTransaction(transaction.id)
        await loadTransactions()
        await loadAccounts()
        alert('Транзакция успешно удалена!')
      } catch (err) {
        console.error('Ошибка при удалении транзакции:', err)
        alert('Ошибка при удалении транзакции: ' + (err.response?.data?.message || err.message))
      }
    }

    const formatDate = (val) => {
      if (!val) return '—'
      const d = new Date(val)
      return d.toLocaleDateString('ru-RU')
    }

    const formatAmount = (val) => {
      if (val === undefined || val === null) return '0'
      return Number(val).toLocaleString('ru-RU')
    }

    onMounted(async () => {
      if (isAdminOrManager.value) {
        await loadUsers()
      }
      await loadAccounts()
      await loadCategories()
      await loadTransactions()
    })

    return {
      amount,
      accountId,
      categoryId,
      transactionType,
      selectedUserId,
      newTransactionUserId,
      loading,
      transactions,
      allAccounts,
      allCategories,
      allUsers,
      currentUserId,
      isAdmin,
      isManager,
      isAdminOrManager,
      canCreateTransaction,
      accessibleUsers,
      canDeleteTransaction,
      loadUsers,
      onUserFilterChange,
      loadTransactions,
      loadAccounts,
      loadCategories,
      availableAccounts,
      availableCategories,
      totalIncome,
      totalExpense,
      addTransaction,
      removeTransaction,
      formatDate,
      formatAmount
    }
  }
}
</script>

<style scoped>
.transactions-view {
  padding: 20px;
  max-width: 1200px;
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
  margin-bottom: 25px;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.08);
  border: 1px solid #f0f0f0;
}

.filter-card {
  background: #f9f9f9;
  border: 1px solid #e0e0e0;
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

.form-card {
  background: linear-gradient(135deg, #fff9fa, #fff0f5);
}

.form-card h3 {
  color: #d81b60;
  margin-bottom: 20px;
  font-size: 20px;
}

.transaction-form {
  display: flex;
  flex-direction: column;
  gap: 20px;
}

.form-row {
  display: grid;
  grid-template-columns: 1fr 1fr;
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

.transaction-type {
  display: flex;
  gap: 15px;
  margin-top: 5px;
}

.type-option {
  cursor: pointer;
  flex: 1;
}

.type-radio {
  display: none;
}

.type-radio:checked + .type-card {
  border-color: #d81b60;
  background: #fce4ec;
  transform: translateY(-2px);
}

.type-card {
  border: 2px solid #f8bbd0;
  border-radius: 8px;
  padding: 15px;
  text-align: center;
  transition: all 0.3s;
  background: white;
}

.type-card:hover {
  border-color: #f06292;
  transform: translateY(-1px);
}

.type-title {
  font-weight: 700;
  color: #333;
  font-size: 16px;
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
  width: 100%;
  padding: 15px;
  background: linear-gradient(135deg, #f06292, #d81b60);
  color: white;
  border: none;
  border-radius: 8px;
  font-size: 16px;
  font-weight: 700;
  cursor: pointer;
  transition: all 0.3s;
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

.transactions-card .card-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20px;
  flex-wrap: wrap;
  gap: 15px;
}

.total-summary {
  display: flex;
  gap: 25px;
  font-size: 14px;
  font-weight: 600;
}

.total-income {
  color: #2e7d32;
}

.total-expense {
  color: #c2185b;
}

.total-balance {
  color: #d81b60;
}

.empty-state {
  text-align: center;
  padding: 40px;
  color: #888;
  font-size: 16px;
}

.transactions-table {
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
  padding: 12px 15px;
  text-align: left;
  font-weight: 700;
  color: #555;
  border-bottom: 2px solid #f8bbd0;
  white-space: nowrap;
}

td {
  padding: 12px 15px;
  border-bottom: 1px solid #f0f0f0;
  vertical-align: middle;
}

tbody tr:hover {
  background: #fff9fa;
}

tbody tr.other-user {
  background: #f9f9f9;
}

tbody tr.other-user:hover {
  background: #f5f5f5;
}

.type-badge {
  padding: 6px 12px;
  border-radius: 20px;
  font-size: 12px;
  font-weight: 700;
  white-space: nowrap;
}

.type-badge.income {
  background: #e8f5e9;
  color: #2e7d32;
}

.type-badge.expense {
  background: #ffebee;
  color: #c2185b;
}

.income-amount {
  color: #2e7d32;
  font-weight: 700;
  white-space: nowrap;
}

.expense-amount {
  color: #c2185b;
  font-weight: 700;
  white-space: nowrap;
}

.view-badge {
  margin-left: 5px;
  color: #7B1FA2;
  font-size: 12px;
}

.delete-btn {
  padding: 8px 16px;
  background: #ffebee;
  color: #c2185b;
  border: 1px solid #ffcdd2;
  border-radius: 6px;
  font-size: 14px;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.2s;
  white-space: nowrap;
}

.delete-btn:hover {
  background: #ffcdd2;
  transform: translateY(-1px);
}

.view-only {
  padding: 8px 12px;
  background: #f5f5f5;
  color: #666;
  border: 1px dashed #bdbdbd;
  border-radius: 6px;
  font-size: 13px;
  font-weight: 600;
  white-space: nowrap;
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
