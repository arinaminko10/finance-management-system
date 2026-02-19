<template>
  <div class="home-view">
    <div class="welcome-header">
      <div class="welcome-text">
        <h1>{{ greeting }}, {{ userName }}!</h1>
      </div>
      <div class="user-avatar" :style="avatarStyle">
        {{ userInitials }}
      </div>
    </div>

    <div class="quick-actions">
      <h2>Быстрые действия</h2>
      <div class="actions-grid">
        <button class="action-card" @click="goTo('/transactions')">
          <span class="action-icon">
            <svg width="32" height="32" viewBox="0 0 24 24" fill="none">
              <path d="M20 8H10V4H4V20H20V8ZM10 18H6V6H8V8H10V6H18V16H10V18ZM16 12H8V10H16V12Z" fill="currentColor"/>
            </svg>
          </span>
          <span class="action-text">Добавить транзакцию</span>
        </button>
        
        <button class="action-card" @click="goTo('/accounts')">
          <span class="action-icon">
            <svg width="32" height="32" viewBox="0 0 24 24" fill="none">
              <path d="M5 8H19V20H5V8ZM12 10C13.1046 10 14 10.8954 14 12C14 13.1046 13.1046 14 12 14C10.8954 14 10 13.1046 10 12C10 10.8954 10.8954 10 12 10ZM7 16H17V18H7V16Z" fill="currentColor"/>
              <path d="M4 4H20V6H4V4Z" fill="currentColor"/>
            </svg>
          </span>
          <span class="action-text">Посмотреть счета</span>
        </button>
        
        <button class="action-card" @click="goTo('/budgets')">
          <span class="action-icon">
            <svg width="32" height="32" viewBox="0 0 24 24" fill="none">
              <path d="M12 2C6.48 2 2 6.48 2 12C2 17.52 6.48 22 12 22C17.52 22 22 17.52 22 12C22 6.48 17.52 2 12 2ZM12 20C7.59 20 4 16.41 4 12C4 7.59 7.59 4 12 4C16.41 4 20 7.59 20 12C20 16.41 16.41 20 12 20ZM12.5 7H11V13L16.2 16.2L17 14.9L12.5 12.2V7Z" fill="currentColor"/>
            </svg>
          </span>
          <span class="action-text">Проверить бюджеты</span>
        </button>
        
        <button class="action-card" @click="goTo('/reports')">
          <span class="action-icon">
            <svg width="32" height="32" viewBox="0 0 24 24" fill="none">
              <path d="M16 6L18.29 8.29L13.41 13.17L9.41 9.17L2 16.59L3.41 18L9.41 12L13.41 16L19.71 9.71L22 12V6H16Z" fill="currentColor"/>
            </svg>
          </span>
          <span class="action-text">Посмотреть отчеты</span>
        </button>
      </div>
    </div>

    <div class="metrics-section">
      <h2>Ваша финансовая картина</h2>
      <div class="metrics-grid">
        <div class="metric-card total-balance">
          <div class="metric-content">
            <div class="metric-label">Общий баланс</div>
            <div class="metric-value">{{ formatCurrency(totalBalance) }}</div>
          </div>
        </div>
        
        <div class="metric-card monthly-income">
          <div class="metric-content">
            <div class="metric-label">Доход за месяц</div>
            <div class="metric-value">{{ formatCurrency(monthlyIncome) }}</div>
          </div>
        </div>
        
        <div class="metric-card monthly-expense">
          <div class="metric-content">
            <div class="metric-label">Расход за месяц</div>
            <div class="metric-value">{{ formatCurrency(monthlyExpense) }}</div>
          </div>
        </div>
      </div>
    </div>

    <div class="fun-section">
      <h2>Финансовый совет</h2>
      <div class="fun-card">
        <div class="fun-icon">{{ funEmoji }}</div>
        <div class="fun-content">
          <h3>{{ funTitle }}</h3>
          <p>{{ funAdvice }}</p>
          <button class="refresh-advice" @click="generateNewAdvice">
            Новый совет
          </button>
        </div>
      </div>
    </div>

    <div class="recent-transactions">
      <div class="section-header">
        <h2>Последние операции</h2>
        <button class="view-all" @click="goTo('/transactions')">Все операции →</button>
      </div>
      <div class="transactions-list">
        <div v-if="recentTransactions.length === 0" class="empty-state">
          <span class="empty-text">Нет транзакций</span>
          <button class="add-goal-btn" @click="goTo('/transactions')">Добавить первую</button>
        </div>
        <div v-else>
          <div v-for="transaction in recentTransactions" :key="transaction.id" 
               class="transaction-card">
            <div class="transaction-info">
              <div class="transaction-details">
                <div class="transaction-category">
                  Категория: {{ transaction.categoryName || 'Без категории' }}
                </div>
                <div class="transaction-date">{{ formatDate(transaction.date) }}</div>
                <div v-if="isAdmin && transaction.userName" class="transaction-owner">
                  Владелец: {{ transaction.userName }}
                </div>
              </div>
              <div class="transaction-amount-wrapper">
                <div class="transaction-amount" :class="{ expense: transaction.isExpense, income: !transaction.isExpense }">
                  {{ transaction.isExpense ? '-' : '+' }}{{ formatCurrency(transaction.amount) }}
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>

    <div class="accounts-section">
      <div class="section-header">
        <h2>Ваши счета</h2>
        <button class="view-all" @click="goTo('/accounts')">Все счета →</button>
      </div>
      <div class="accounts-list">
        <div v-if="userAccounts.length === 0" class="empty-state">
          <span class="empty-text">Нет счетов</span>
          <button class="add-goal-btn" @click="goTo('/accounts')">Добавить счет</button>
        </div>
        <div v-else>
          <div v-for="account in userAccounts" :key="account.id" class="account-card">
            <div class="account-info">
              <div class="account-name">{{ account.name }}</div>
              <div class="account-balance-wrapper">
                <div class="account-balance">{{ formatCurrency(account.balance) }}</div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>

    <div class="budget-progress">
      <div class="section-header">
        <h2>Активные бюджеты</h2>
        <button class="view-all" @click="goTo('/budgets')">Все бюджеты →</button>
      </div>
      <div class="budgets-list">
        <div v-if="userBudgets.length === 0" class="empty-state">
          <span class="empty-text">Нет активных бюджетов</span>
          <button class="add-goal-btn" @click="goTo('/budgets')">Создать бюджет</button>
        </div>
        <div v-else>
          <div v-for="budget in userBudgets" :key="budget.id" class="budget-card">
            <div class="budget-info">
              <div class="budget-name">{{ budget.name || 'Общий бюджет' }}</div>
              <div class="budget-stats">
                <div class="goal-progress">
                  <div class="progress-bar" :style="{ width: calculateBudgetProgress(budget) + '%' }"></div>
                </div>
                <div class="goal-amount-wrapper">
                  <div class="goal-amount">
                    {{ formatCurrency(budget.spentAmount || budget.actualAmount || 0) }} / {{ formatCurrency(budget.plannedAmount || 0) }}
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>

    <div class="motivation-section">
      <div class="motivation-card">
        <div class="motivation-text">"{{ motivationQuote }}"</div>
        <div class="motivation-author">— {{ motivationAuthor }}</div>
        <button class="new-quote" @click="getNewMotivation">Новое вдохновение</button>
      </div>
    </div>

    <div v-if="loading" class="loading-overlay">
      <div class="loading-spinner"></div>
      <div>Загружаем данные...</div>
    </div>
  </div>
</template>

<script>
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { getTransactions } from '@/api/transactions/transactionsApi'
import { getAccounts } from '@/api/accounts/accountsApi'
import { getBudgets } from '@/api/budgets/budgetsApi'

export default {
  name: 'HomeView',
  
  setup() {
    const router = useRouter()
    const authStore = useAuthStore()

    const loading = ref(false)
    const totalBalance = ref(0)
    const monthlyIncome = ref(0)
    const monthlyExpense = ref(0)
    const recentTransactions = ref([])
    const allAccounts = ref([])
    const allBudgets = ref([])
    const funIndex = ref(Math.floor(Math.random() * 5))
    const motivationIndex = ref(Math.floor(Math.random() * 5))

    const funAdvices = [
      {
        emoji: '🐷',
        title: 'Свинка-копилка довольна!',
        advice: 'Вы откладываете больше 40% дохода - это уровень финансового ниндзя!'
      },
      {
        emoji: '☕',
        title: 'Кофе на вынос или богатство?',
        advice: 'Если бы вы готовили кофе дома, за год сэкономили бы на новый телефон!'
      },
      {
        emoji: '📱',
        title: 'Цифровой детокс для кошелька',
        advice: 'Отпишитесь от 3 платных подписок - ваш бюджет скажет спасибо!'
      },
      {
        emoji: '🎮',
        title: 'Геймификация экономии',
        advice: 'Попробуйте "не тратить сегодня" - это как игра в Dark Souls финансов!'
      },
      {
        emoji: '🌱',
        title: 'Финансовый сад',
        advice: 'Ваши сбережения растут как бамбук после дождя!'
      }
    ]

    const motivations = [
      { quote: 'Богатство — это не сколько вы зарабатываете, а сколько сохраняете', author: 'Роберт Кийосаки' },
      { quote: 'Каждая монета — это семя, из которого может вырасти дерево богатства', author: 'Джеймс Алтучер' },
      { quote: 'Финансовая свобода начинается с первой сохраненной копейки', author: 'Дэйв Рэмси' },
      { quote: 'Инвестируй в себя — это лучшая инвестиция', author: 'Уоррен Баффет' },
      { quote: 'Бюджет — это рассказ о ваших деньгах на их языке', author: 'Джошуа Бекер' }
    ]

    const userName = computed(() => {
      return authStore.user?.fullName || authStore.user?.email || 'Финансист'
    })

    const userInitials = computed(() => {
      const name = authStore.user?.fullName || ''
      return name.split(' ').map(n => n[0]).join('').toUpperCase() || 'П'
    })

    const isAdmin = computed(() => authStore.user?.role === 'Admin')

    const avatarStyle = computed(() => {
      const colors = ['#f06292', '#ec407a', '#d81b60', '#ad1457', '#f48fb1']
      const color = colors[userName.value.length % colors.length]
      return {
        background: `linear-gradient(135deg, ${color}, ${color}dd)`,
        color: 'white'
      }
    })

    const greeting = computed(() => {
      const hour = new Date().getHours()
      if (hour < 5) return 'Доброй ночи'
      if (hour < 12) return 'Доброе утро'
      if (hour < 18) return 'Добрый день'
      return 'Добрый вечер'
    })

    const userAccounts = computed(() => {
      const userId = authStore.user?.userId || authStore.user?.id
      return allAccounts.value.filter(a => a.userId === userId)
    })

    const userBudgets = computed(() => {
      const userId = authStore.user?.userId || authStore.user?.id
      return allBudgets.value.filter(b => b.userId === userId)
    })

    const funEmoji = computed(() => funAdvices[funIndex.value].emoji)
    const funTitle = computed(() => funAdvices[funIndex.value].title)
    const funAdvice = computed(() => funAdvices[funIndex.value].advice)
    const motivationQuote = computed(() => motivations[motivationIndex.value].quote)
    const motivationAuthor = computed(() => motivations[motivationIndex.value].author)

    const goTo = (path) => {
      router.push(path)
    }

    const formatCurrency = (amount) => {
      if (amount === undefined || amount === null) return '0 ₽'
      return new Intl.NumberFormat('ru-RU', {
        style: 'currency',
        currency: 'RUB',
        minimumFractionDigits: 0
      }).format(amount)
    }

    const formatDate = (dateStr) => {
      try {
        return new Date(dateStr).toLocaleDateString('ru-RU', {
          day: 'numeric',
          month: 'short'
        })
      } catch {
        return dateStr
      }
    }

    const calculateBudgetProgress = (budget) => {
      if (!budget.plannedAmount || budget.plannedAmount === 0) return 0
      const spent = budget.spentAmount || budget.actualAmount || 0
      const progress = (spent / budget.plannedAmount) * 100
      return Math.min(100, Math.round(progress))
    }

    const generateNewAdvice = () => {
      funIndex.value = (funIndex.value + 1) % funAdvices.length
    }

    const getNewMotivation = () => {
      motivationIndex.value = (motivationIndex.value + 1) % motivations.length
    }

    const loadAccounts = async () => {
      try {
        const response = await getAccounts()
        if (response.data && Array.isArray(response.data)) {
          allAccounts.value = response.data
          const userId = authStore.user?.userId || authStore.user?.id
          const myAccounts = allAccounts.value.filter(a => a.userId === userId)
          totalBalance.value = myAccounts.reduce((sum, account) => sum + (Number(account.balance) || 0), 0)
        }
      } catch (error) {
        console.error('Ошибка загрузки счетов:', error)
      }
    }

    const loadRecentTransactions = async () => {
      try {
        const response = await getTransactions()
        let transactions = []
        if (response.data && Array.isArray(response.data)) {
          transactions = response.data
        }
      
        const userId = authStore.user?.userId || authStore.user?.id
        const userTransactions = transactions.filter(t => t.userId === userId)
        
        recentTransactions.value = userTransactions.slice(0, 5)
       
        const now = new Date()
        const startOfMonth = new Date(now.getFullYear(), now.getMonth(), 1)
        const endOfMonth = new Date(now.getFullYear(), now.getMonth() + 1, 0)
        
        const monthTransactions = userTransactions.filter(t => {
          try {
            const date = new Date(t.date)
            return date >= startOfMonth && date <= endOfMonth
          } catch {
            return false
          }
        })
        
        monthlyIncome.value = monthTransactions
          .filter(t => !t.isExpense)
          .reduce((sum, t) => sum + (Number(t.amount) || 0), 0)
        
        monthlyExpense.value = monthTransactions
          .filter(t => t.isExpense)
          .reduce((sum, t) => sum + (Number(t.amount) || 0), 0)
        
      } catch (error) {
        console.error('Ошибка загрузки транзакций:', error)
      }
    }

    const loadBudgets = async () => {
      try {
        const response = await getBudgets()
        if (response.data && Array.isArray(response.data)) {
          allBudgets.value = response.data
        }
      } catch (error) {
        console.error('Ошибка загрузки бюджетов:', error)
      }
    }

    const loadData = async () => {
      loading.value = true
      try {
        await Promise.all([
          loadAccounts(),
          loadRecentTransactions(),
          loadBudgets()
        ])
      } catch (error) {
        console.error('Ошибка загрузки данных:', error)
      } finally {
        loading.value = false
      }
    }

    onMounted(() => {
      loadData()
    })

    return {
      loading,
      totalBalance,
      monthlyIncome,
      monthlyExpense,
      recentTransactions,
      userAccounts,
      userBudgets,
      userName,
      userInitials,
      isAdmin,
      avatarStyle,
      greeting,
      funEmoji,
      funTitle,
      funAdvice,
      motivationQuote,
      motivationAuthor,
      goTo,
      formatCurrency,
      formatDate,
      calculateBudgetProgress,
      generateNewAdvice,
      getNewMotivation
    }
  }
}
</script>

<style scoped>
.home-view {
  padding: 20px;
  max-width: 1200px;
  margin: 0 auto;
}

.welcome-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 40px;
  padding: 25px;
  background: linear-gradient(135deg, #fce4ec, #f8bbd0);
  border-radius: 20px;
  box-shadow: 0 8px 32px rgba(0, 0, 0, 0.08);
}

.welcome-text h1 {
  margin: 0;
  font-size: 2.2rem;
  color: #5d4037;
}

.user-avatar {
  width: 80px;
  height: 80px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 1.8rem;
  font-weight: bold;
  box-shadow: 0 6px 20px rgba(0, 0, 0, 0.15);
}

.quick-actions {
  margin-bottom: 40px;
}

.quick-actions h2 {
  margin-bottom: 20px;
  color: #455a64;
  font-size: 1.4rem;
}

.actions-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
  gap: 20px;
}

.action-card {
  padding: 25px 20px;
  background: white;
  border: none;
  border-radius: 15px;
  cursor: pointer;
  transition: all 0.3s ease;
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 15px;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.05);
}

.action-card:hover {
  transform: translateY(-5px);
  box-shadow: 0 12px 20px rgba(0, 0, 0, 0.1);
  background: linear-gradient(135deg, #f9f9f9, #f0f0f0);
}

.action-icon {
  color: #d81b60;
  display: flex;
  align-items: center;
  justify-content: center;
}

.action-icon svg {
  transition: transform 0.3s ease;
}

.action-card:hover .action-icon svg {
  transform: scale(1.1);
}

.action-text {
  font-size: 0.95rem;
  color: #546e7a;
  font-weight: 500;
  text-align: center;
}

.metrics-section {
  margin-bottom: 40px;
}

.metrics-section h2 {
  margin-bottom: 20px;
  color: #455a64;
  font-size: 1.4rem;
}

.metrics-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(240px, 1fr));
  gap: 20px;
}

.metric-card {
  padding: 25px;
  border-radius: 15px;
  background: white;
  display: flex;
  gap: 20px;
  align-items: center;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.05);
}

.metric-card.total-balance {
  border-left: 5px solid #4caf50;
}

.metric-card.monthly-income {
  border-left: 5px solid #2196f3;
}

.metric-card.monthly-expense {
  border-left: 5px solid #f44336;
}

.metric-content {
  flex: 1;
}

.metric-label {
  font-size: 0.9rem;
  color: #78909c;
  margin-bottom: 5px;
}

.metric-value {
  font-size: 1.6rem;
  font-weight: bold;
  color: #37474f;
}

.fun-section {
  margin-bottom: 40px;
}

.fun-section h2 {
  margin-bottom: 20px;
  color: #455a64;
  font-size: 1.4rem;
}

.fun-card {
  background: linear-gradient(135deg, #e3f2fd, #bbdefb);
  padding: 25px;
  border-radius: 20px;
  display: flex;
  gap: 25px;
  align-items: center;
  box-shadow: 0 8px 25px rgba(33, 150, 243, 0.15);
}

.fun-icon {
  font-size: 3.5rem;
}

.fun-content h3 {
  margin: 0 0 10px 0;
  color: #1565c0;
  font-size: 1.3rem;
}

.fun-content p {
  margin: 0 0 15px 0;
  color: #37474f;
  line-height: 1.5;
}

.refresh-advice {
  background: transparent;
  border: 2px solid #2196f3;
  color: #2196f3;
  padding: 8px 16px;
  border-radius: 25px;
  cursor: pointer;
  font-weight: 500;
  transition: all 0.3s ease;
}

.refresh-advice:hover {
  background: #2196f3;
  color: white;
}

.section-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20px;
}

.section-header h2 {
  margin: 0;
  color: #455a64;
  font-size: 1.4rem;
}

.view-all {
  background: transparent;
  border: none;
  color: #2196f3;
  cursor: pointer;
  font-weight: 500;
  font-size: 0.95rem;
  transition: color 0.3s ease;
}

.view-all:hover {
  color: #0d47a1;
}

.recent-transactions {
  margin-bottom: 40px;
}

.transactions-list {
  display: grid;
  gap: 15px;
}

.transaction-card {
  background: white;
  border-radius: 15px;
  padding: 20px;
  display: flex;
  align-items: center;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.05);
  transition: all 0.3s ease;
  border: 1px solid #f0f0f0;
  margin-bottom: 10px;
}

.transaction-card:hover {
  transform: translateY(-2px);
  box-shadow: 0 8px 16px rgba(0, 0, 0, 0.1);
  border-color: #e0e0e0;
}

.transaction-info {
  flex: 1;
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 20px;
}

.transaction-details {
  flex: 1;
}

.transaction-category {
  font-weight: 500;
  color: #37474f;
  margin-bottom: 8px;
  font-size: 0.95rem;
}

.transaction-date {
  font-size: 0.85rem;
  color: #78909c;
  margin-bottom: 4px;
}

.transaction-owner {
  font-size: 0.75rem;
  color: #9e9e9e;
  font-style: italic;
}

.transaction-amount-wrapper {
  display: flex;
  justify-content: center;
  align-items: center;
}

.transaction-amount {
  font-weight: bold;
  font-size: 1.1rem;
  white-space: nowrap;
  padding: 8px 16px;
  border-radius: 8px;
  text-align: center;
}

.transaction-amount.expense {
  color: #f44336;
  background: rgba(244, 67, 54, 0.1);
  border: 1px solid rgba(244, 67, 54, 0.2);
}

.transaction-amount.income {
  color: #4caf50;
  background: rgba(76, 175, 80, 0.1);
  border: 1px solid rgba(76, 175, 80, 0.2);
}

.accounts-section {
  margin-bottom: 40px;
}

.accounts-list {
  display: grid;
  gap: 15px;
}

.account-card {
  background: white;
  border-radius: 15px;
  padding: 20px;
  display: flex;
  align-items: center;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.05);
  transition: all 0.3s ease;
  border: 1px solid #f0f0f0;
  margin-bottom: 10px;
}

.account-card:hover {
  transform: translateY(-2px);
  box-shadow: 0 8px 16px rgba(0, 0, 0, 0.1);
  border-color: #e0e0e0;
}

.account-info {
  flex: 1;
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 20px;
}

.account-name {
  font-weight: 500;
  color: #37474f;
  margin-bottom: 4px;
  font-size: 0.95rem;
}

.account-balance-wrapper {
  display: flex;
  justify-content: center;
  align-items: center;
}

.account-balance {
  font-weight: bold;
  font-size: 1.1rem;
  white-space: nowrap;
  padding: 8px 16px;
  border-radius: 8px;
  text-align: center;
  color: #2196f3;
  background: rgba(33, 150, 243, 0.1);
  border: 1px solid rgba(33, 150, 243, 0.2);
}

.budget-progress {
  margin-bottom: 40px;
}

.budgets-list {
  display: grid;
  gap: 15px;
}

.budget-card {
  background: white;
  border-radius: 15px;
  padding: 20px;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.05);
  transition: all 0.3s ease;
  border: 1px solid #f0f0f0;
  margin-bottom: 10px;
}

.budget-card:hover {
  transform: translateY(-2px);
  box-shadow: 0 8px 16px rgba(0, 0, 0, 0.1);
  border-color: #e0e0e0;
}

.budget-info {
  flex: 1;
}

.budget-name {
  font-weight: 500;
  color: #37474f;
  margin-bottom: 15px;
  font-size: 0.95rem;
}

.budget-stats {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 20px;
}

.goal-progress {
  flex: 1;
  height: 8px;
  background: #f0f0f0;
  border-radius: 4px;
  overflow: hidden;
}

.progress-bar {
  height: 100%;
  background: linear-gradient(90deg, #f06292, #ec407a);
  border-radius: 4px;
  transition: width 0.5s ease;
}

.goal-amount-wrapper {
  display: flex;
  justify-content: center;
  align-items: center;
}

.goal-amount {
  font-size: 0.9rem;
  color: #f06292;
  font-weight: 500;
  white-space: nowrap;
  padding: 8px 16px;
  border-radius: 8px;
  text-align: center;
  background: rgba(240, 98, 146, 0.1);
  border: 1px solid rgba(240, 98, 146, 0.2);
}

.empty-state {
  background: white;
  border-radius: 15px;
  padding: 40px 20px;
  text-align: center;
  color: #78909c;
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 15px;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.05);
  border: 1px solid #f0f0f0;
}

.empty-text {
  font-size: 1rem;
}

.add-goal-btn {
  background: #fce4ec;
  border: 2px solid #f8bbd0;
  color: #d81b60;
  padding: 8px 16px;
  border-radius: 20px;
  cursor: pointer;
  font-weight: 500;
  transition: all 0.3s ease;
}

.add-goal-btn:hover {
  background: #f8bbd0;
  transform: translateY(-2px);
}

.motivation-section {
  margin-bottom: 40px;
}

.motivation-card {
  background: linear-gradient(135deg, #f1f8e9, #dcedc8);
  padding: 30px;
  border-radius: 20px;
  text-align: center;
  box-shadow: 0 8px 25px rgba(139, 195, 74, 0.15);
}

.motivation-text {
  font-size: 1.3rem;
  font-style: italic;
  color: #33691e;
  margin-bottom: 15px;
  line-height: 1.6;
}

.motivation-author {
  color: #689f38;
  font-weight: 500;
  margin-bottom: 20px;
}

.new-quote {
  background: transparent;
  border: 2px solid #689f38;
  color: #689f38;
  padding: 10px 20px;
  border-radius: 25px;
  cursor: pointer;
  font-weight: 500;
  transition: all 0.3s ease;
}

.new-quote:hover {
  background: #689f38;
  color: white;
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
  justify-content: center;
  align-items: center;
  z-index: 1000;
  gap: 20px;
  font-size: 1.1rem;
  color: #546e7a;
}

.loading-spinner {
  width: 50px;
  height: 50px;
  border: 5px solid #e0e0e0;
  border-top: 5px solid #2196f3;
  border-radius: 50%;
  animation: spin 1s linear infinite;
}

@keyframes spin {
  0% { transform: rotate(0deg); }
  100% { transform: rotate(360deg); }
}

/* Адаптивность */
@media (max-width: 768px) {
  .home-view {
    padding: 15px;
  }

  .welcome-header {
    flex-direction: column;
    text-align: center;
    gap: 20px;
    padding: 20px;
  }

  .actions-grid {
    grid-template-columns: repeat(2, 1fr);
  }

  .metrics-grid {
    grid-template-columns: repeat(2, 1fr);
  }

  .fun-card {
    flex-direction: column;
    text-align: center;
    gap: 15px;
  }

  .transaction-info,
  .account-info,
  .budget-stats {
    flex-direction: column;
    align-items: flex-start;
    gap: 15px;
  }

  .transaction-amount-wrapper,
  .account-balance-wrapper,
  .goal-amount-wrapper {
    align-self: stretch;
  }
  
  .transaction-amount,
  .account-balance,
  .goal-amount {
    width: 100%;
  }
}

@media (max-width: 480px) {
  .actions-grid {
    grid-template-columns: 1fr;
  }

  .metrics-grid {
    grid-template-columns: 1fr;
  }

  .welcome-text h1 {
    font-size: 1.8rem;
  }

  .user-avatar {
    width: 60px;
    height: 60px;
    font-size: 1.4rem;
  }
}
</style>
