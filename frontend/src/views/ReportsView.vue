<template>
  <div class="reports-view">
    <div class="reports-header">
      <h1>Отчеты и аналитика</h1>
      <div class="filters-container">
        <div class="period-selector">
          <select v-model="selectedPeriod" @change="handlePeriodChange">
            <option value="7days">Последние 7 дней</option>
            <option value="30days">Последние 30 дней</option>
            <option value="currentMonth">Текущий месяц</option>
            <option value="lastMonth">Прошлый месяц</option>
            <option value="custom">Произвольный период</option>
          </select>
          
          <div v-if="selectedPeriod === 'custom'" class="custom-dates">
            <div class="date-input-group">
              <label>С</label>
              <input 
                type="date" 
                v-model="customStart" 
                @change="loadReports"
                :max="customEnd || today"
              />
            </div>
            <div class="date-input-group">
              <label>По</label>
              <input 
                type="date" 
                v-model="customEnd" 
                @change="loadReports"
                :min="customStart"
                :max="today"
              />
            </div>
          </div>
        </div>

        <div v-if="isAdmin || isManager" class="user-filter">
          <select v-model="selectedUserId" @change="loadReports" class="form-select">
            <option :value="currentUserId">Мои данные</option>
            <option value="all">Все пользователи</option>
            <option v-for="user in allUsers" :key="user.id" :value="user.id">
              {{ user.fullName || user.email }}
            </option>
          </select>
        </div>
      </div>
    </div>

    <div class="metrics-grid">
      <div class="metric-card income">
        <div class="metric-content">
          <div class="metric-value">{{ formatCurrency(metrics.totalIncome) }}</div>
          <div class="metric-label">Общий доход</div>
          <div class="metric-change" :class="{ positive: metrics.incomeChange > 0 }">
            {{ metrics.incomeChange > 0 ? '↑' : '↓' }} 
            {{ Math.abs(metrics.incomeChange) }}%
          </div>
        </div>
      </div>
      
      <div class="metric-card expense">
        <div class="metric-content">
          <div class="metric-value">{{ formatCurrency(metrics.totalExpense) }}</div>
          <div class="metric-label">Общий расход</div>
          <div class="metric-change" :class="{ positive: metrics.expenseChange < 0 }">
            {{ metrics.expenseChange < 0 ? '↓' : '↑' }} 
            {{ Math.abs(metrics.expenseChange) }}%
          </div>
        </div>
      </div>
      
      <div class="metric-card balance">
        <div class="metric-content">
          <div class="metric-value">{{ formatCurrency(metrics.balance) }}</div>
          <div class="metric-label">Баланс</div>
          <div class="metric-sub">Доход - Расход</div>
        </div>
      </div>
      
      <div class="metric-card average">
        <div class="metric-content">
          <div class="metric-value">{{ formatCurrency(metrics.averageExpense) }}</div>
          <div class="metric-label">Средний расход в день</div>
          <div class="metric-sub" v-if="periodDays > 0">
            За {{ periodDays }} дней
          </div>
        </div>
      </div>
    </div>

    <div class="charts-grid">
      <div class="chart-card">
        <h3>Динамика доходов и расходов (по дням)</h3>
        <div v-if="lineChartData.labels.length > 0" class="chart-container">
          <canvas ref="lineChart"></canvas>
        </div>
        <div v-else class="no-data">
          <p>Нет данных для отображения графика</p>
        </div>
      </div>
      
      <div class="chart-card">
        <h3>Расходы по категориям</h3>
        <div v-if="pieChartData.labels.length > 0" class="chart-container">
          <canvas ref="pieChart"></canvas>
        </div>
        <div v-else class="no-data">
          <p>Нет данных для отображения графика</p>
        </div>
      </div>
    </div>

    <div class="additional-reports">
      <div class="report-section">
        <h3>Топ категорий расходов</h3>
        <div v-if="topCategories.length > 0" class="categories-list">
          <div 
            v-for="(category, index) in topCategories" 
            :key="category.id || index"
            class="category-item"
          >
            <div class="category-rank">{{ index + 1 }}</div>
            <div class="category-info">
              <div class="category-name">{{ category.name }}</div>
              <div class="category-progress">
                <div 
                  class="progress-bar"
                  :style="{ width: Math.min(category.percentage || 0, 100) + '%' }"
                ></div>
              </div>
            </div>
            <div class="category-amount">{{ formatCurrency(category.amount) }}</div>
          </div>
        </div>
        <div v-else class="no-data">
          <p>Нет данных о категориях расходов</p>
        </div>
      </div>
      
      <div class="report-section">
        <h3>Крупнейшие транзакции</h3>
        <div v-if="topTransactions.length > 0" class="transactions-list">
          <div 
            v-for="transaction in topTransactions" 
            :key="transaction.id"
            class="transaction-item"
            :class="{ expense: transaction.isExpense }"
          >
            <div class="transaction-date">
              {{ formatDate(transaction.date) }}
            </div>
            <div class="transaction-desc">
              {{ transaction.categoryName || 'Без категории' }}
              <span v-if="(isAdmin || isManager) && selectedUserId === 'all' && transaction.userName" class="transaction-owner">
                ({{ transaction.userName }})
              </span>
            </div>
            <div class="transaction-amount" :class="{ expense: transaction.isExpense }">
              {{ transaction.isExpense ? '-' : '+' }}{{ formatCurrency(transaction.amount) }}
            </div>
          </div>
        </div>
        <div v-else class="no-data">
          <p>Нет данных о транзакциях</p>
        </div>
      </div>
    </div>

    <div class="refresh-action">
      <button class="refresh-btn" @click="loadReports" :disabled="loading">
        <span v-if="loading" class="btn-loading">⌛</span>
        <span v-else>Обновить данные</span>
      </button>
    </div>

    <div v-if="loading" class="loading-overlay">
      <div class="loading-spinner"></div>
      <div>Загрузка отчетов...</div>
    </div>
  </div>
</template>

<script>
import { ref, onMounted, computed } from 'vue'
import { useAuthStore } from '@/stores/auth'
import Chart from 'chart.js/auto'

export default {
  name: 'ReportsView',
  
  setup() {
    const authStore = useAuthStore()

    const selectedPeriod = ref('30days')
    const customStart = ref('')
    const customEnd = ref('')
    const today = ref(new Date().toISOString().split('T')[0])
    const loading = ref(false)
    const periodDays = ref(0)
    const selectedUserId = ref(0)
    const allUsers = ref([])

    const currentUserId = computed(() => {
      return authStore.user?.id || authStore.user?.userId || 0
    })
    
    const isAdmin = computed(() => authStore.user?.role === 'Admin')
    const isManager = computed(() => authStore.user?.role === 'Manager')

    const metrics = ref({
      totalIncome: 0,
      totalExpense: 0,
      balance: 0,
      averageExpense: 0,
      incomeChange: 0,
      expenseChange: 0
    })

    const lineChartData = ref({
      labels: [],
      income: [],
      expense: []
    })

    const pieChartData = ref({
      labels: [],
      values: [],
      colors: []
    })

    const topCategories = ref([])
    const topTransactions = ref([])

    const lineChart = ref(null)
    const pieChart = ref(null)
    let lineChartInstance = null
    let pieChartInstance = null

    const formatCurrency = (amount) => {
      return new Intl.NumberFormat('ru-RU', {
        style: 'currency',
        currency: 'RUB',
        minimumFractionDigits: 0
      }).format(amount)
    }

    const formatDate = (dateString) => {
      return new Date(dateString).toLocaleDateString('ru-RU')
    }

    const formatDateForChart = (dateString) => {
      const date = new Date(dateString)
      return `${date.getDate()}.${date.getMonth() + 1}`
    }

    const loadUsersList = async () => {
      if (!isAdmin.value && !isManager.value) return
      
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
        } else {
          console.error('Ошибка при загрузке пользователей:', await res.text())
          allUsers.value = []
        }
      } catch (err) {
        console.error('Ошибка при загрузке пользователей:', err)
        allUsers.value = []
      }
    }

    const handlePeriodChange = () => {
      const todayDate = new Date()
      const startDate = new Date()
      
      switch (selectedPeriod.value) {
        case '7days':
          startDate.setDate(todayDate.getDate() - 7)
          customStart.value = startDate.toISOString().split('T')[0]
          customEnd.value = todayDate.toISOString().split('T')[0]
          break
        case '30days':
          startDate.setDate(todayDate.getDate() - 30)
          customStart.value = startDate.toISOString().split('T')[0]
          customEnd.value = todayDate.toISOString().split('T')[0]
          break
        case 'currentMonth':
          startDate.setDate(1)
          customStart.value = startDate.toISOString().split('T')[0]
          customEnd.value = todayDate.toISOString().split('T')[0]
          break
        case 'lastMonth':
          startDate.setMonth(todayDate.getMonth() - 1, 1)
          const endDate = new Date(todayDate.getFullYear(), todayDate.getMonth(), 0)
          customStart.value = startDate.toISOString().split('T')[0]
          customEnd.value = endDate.toISOString().split('T')[0]
          break
        case 'custom':
          if (!customStart.value || !customEnd.value) {
            startDate.setDate(todayDate.getDate() - 30)
            customStart.value = startDate.toISOString().split('T')[0]
            customEnd.value = todayDate.toISOString().split('T')[0]
          }
          break
      }
      
      if (selectedPeriod.value !== 'custom' || (customStart.value && customEnd.value)) {
        loadReports()
      }
    }

    const calculatePeriodDays = () => {
      if (customStart.value && customEnd.value) {
        const start = new Date(customStart.value)
        const end = new Date(customEnd.value)
        const diffTime = Math.abs(end - start)
        periodDays.value = Math.ceil(diffTime / (1000 * 60 * 60 * 24)) + 1
      } else {
        periodDays.value = 0
      }
    }

    const generateDateRange = (startDate, endDate) => {
      const dates = []
      const currentDate = new Date(startDate)
      const lastDate = new Date(endDate)
      
      while (currentDate <= lastDate) {
        dates.push(new Date(currentDate).toISOString().split('T')[0])
        currentDate.setDate(currentDate.getDate() + 1)
      }
      
      return dates
    }

    const loadDailyData = async (startDate, endDate) => {
      const token = localStorage.getItem('token')
      if (!token) return { labels: [], income: [], expense: [] }

      try {
        const allDates = generateDateRange(startDate, endDate)
        const incomeByDate = {}
        const expenseByDate = {}
        
        let url = `http://localhost:5207/api/transactions?startDate=${startDate}&endDate=${endDate}`
        
        if ((isAdmin.value || isManager.value) && selectedUserId.value !== 'all' && selectedUserId.value !== currentUserId.value) {
          url += `&userId=${selectedUserId.value}`
        }
        
        const response = await fetch(url, {
          headers: { 
            'Authorization': `Bearer ${token}`,
            'Content-Type': 'application/json'
          }
        })
        
        if (response.ok) {
          const transactions = await response.json()
          
          transactions.forEach(tx => {
            const txDate = tx.date?.split('T')[0]
            if (!txDate) return
            
            if (tx.isExpense && !tx.isTransfer) {
              expenseByDate[txDate] = (expenseByDate[txDate] || 0) + tx.amount
            } else if (!tx.isExpense && !tx.isTransfer) {
              incomeByDate[txDate] = (incomeByDate[txDate] || 0) + tx.amount
            }
          })
        } else {
          console.error('Ошибка загрузки транзакций:', await response.text())
        }
        
        const labels = []
        const income = []
        const expense = []
        
        allDates.forEach(date => {
          labels.push(formatDateForChart(date))
          income.push(Math.round(incomeByDate[date] || 0))
          expense.push(Math.round(expenseByDate[date] || 0))
        })
        
        return { labels, income, expense }
        
      } catch (error) {
        console.error('Ошибка загрузки ежедневных данных:', error)
        return { labels: [], income: [], expense: [] }
      }
    }

    const loadReports = async () => {
      if (!customStart.value || !customEnd.value) {
        handlePeriodChange()
        return
      }
      
      calculatePeriodDays()
      loading.value = true
      
      try {
        const token = localStorage.getItem('token')
        
        if (!token) {
          console.error('Нет токена авторизации')
          return
        }
        
        const params = new URLSearchParams({
          startDate: customStart.value,
          endDate: customEnd.value
        })
        
        if ((isAdmin.value || isManager.value) && selectedUserId.value !== currentUserId.value) {
          if (selectedUserId.value !== 'all') {
            params.append('userId', selectedUserId.value)
          }
        }
        
        const summaryRes = await fetch(
          `http://localhost:5207/api/reports/summary?${params.toString()}`,
          {
            headers: { 
              'Authorization': `Bearer ${token}`,
              'Content-Type': 'application/json'
            }
          }
        )
        
        if (summaryRes.ok) {
          const summaryData = await summaryRes.json()
          metrics.value = {
            totalIncome: summaryData.totals?.income || 0,
            totalExpense: summaryData.totals?.expense || 0,
            balance: (summaryData.totals?.income || 0) - (summaryData.totals?.expense || 0),
            averageExpense: periodDays.value > 0 ? (summaryData.totals?.expense || 0) / periodDays.value : 0,
            incomeChange: summaryData.changes?.income || 0,
            expenseChange: summaryData.changes?.expense || 0
          }
        } else {
          console.error('Ошибка загрузки сводки:', await summaryRes.text())
        }
        
        const dailyData = await loadDailyData(customStart.value, customEnd.value)
        lineChartData.value = dailyData
        updateLineChart()
        
        const categoriesRes = await fetch(
          `http://localhost:5207/api/reports/category-breakdown?${params.toString()}&limit=8`,
          {
            headers: { 
              'Authorization': `Bearer ${token}`,
              'Content-Type': 'application/json'
            }
          }
        )
        
        if (categoriesRes.ok) {
          const categoriesData = await categoriesRes.json()
          
          let categories = []
          if (categoriesData.categories && Array.isArray(categoriesData.categories)) {
            categories = categoriesData.categories
          } else if (Array.isArray(categoriesData)) {
            categories = categoriesData
          }
          
          if (categories.length > 0) {
            pieChartData.value = {
              labels: categories.map(c => c.categoryName || c.name || 'Без названия'),
              values: categories.map(c => Math.round(c.amount || 0)),
              colors: [
                '#f06292', '#ec407a', '#d81b60', '#ad1457',
                '#2196f3', '#1976d2', '#0d47a1', '#004d40'
              ].slice(0, categories.length)
            }
            
            topCategories.value = categories.slice(0, 5).map((cat, index) => ({
              id: cat.categoryId || cat.id || index,
              name: cat.categoryName || cat.name || 'Без названия',
              amount: Math.round(cat.amount || 0),
              percentage: cat.percentage || 0
            }))
            
            updatePieChart()
          }
        }
        
        const transactionsRes = await fetch(
          `http://localhost:5207/api/reports/top-transactions?${params.toString()}&limit=5&type=expense`,
          {
            headers: { 
              'Authorization': `Bearer ${token}`,
              'Content-Type': 'application/json'
            }
          }
        )
        
        if (transactionsRes.ok) {
          const responseData = await transactionsRes.json()
          
          let transactionsData = []
          
          if (responseData.transactions && Array.isArray(responseData.transactions)) {
            transactionsData = responseData.transactions
          } else if (Array.isArray(responseData)) {
            transactionsData = responseData
          } else if (responseData && typeof responseData === 'object') {
            transactionsData = [responseData]
          }
          
          topTransactions.value = transactionsData.map(tx => ({
            id: tx.id || Date.now() + Math.random(),
            date: tx.date || new Date().toISOString(),
            amount: Math.round(tx.amount || 0),
            isExpense: tx.isExpense !== undefined ? tx.isExpense : true,
            categoryName: tx.categoryName || 'Без категории',
            userName: tx.userName || ''
          })).filter(tx => tx.amount > 0)
          
        } else {
          console.error('Ошибка загрузки транзакций:', await transactionsRes.text())
          topTransactions.value = []
        }
        
      } catch (error) {
        console.error('Ошибка загрузки отчетов:', error)
        topTransactions.value = []
      } finally {
        loading.value = false
      }
    }

    const updateLineChart = () => {
      if (!lineChart.value) return
      
      if (lineChartInstance) {
        lineChartInstance.destroy()
      }
      
      setTimeout(() => {
        if (!lineChart.value) return
        
        const ctx = lineChart.value.getContext('2d')
        lineChartInstance = new Chart(ctx, {
          type: 'line',
          data: {
            labels: lineChartData.value.labels,
            datasets: [
              {
                label: 'Доходы',
                data: lineChartData.value.income,
                borderColor: '#4caf50',
                backgroundColor: 'rgba(76, 175, 80, 0.1)',
                tension: 0.2,
                fill: false,
                pointRadius: 3,
                pointHoverRadius: 6,
                borderWidth: 2
              },
              {
                label: 'Расходы',
                data: lineChartData.value.expense,
                borderColor: '#f44336',
                backgroundColor: 'rgba(244, 67, 54, 0.1)',
                tension: 0.2,
                fill: false,
                pointRadius: 3,
                pointHoverRadius: 6,
                borderWidth: 2
              }
            ]
          },
          options: {
            responsive: true,
            maintainAspectRatio: false,
            plugins: {
              legend: {
                position: 'top',
                labels: {
                  font: {
                    size: 12
                  },
                  padding: 20
                }
              },
              tooltip: {
                callbacks: {
                  label: function(context) {
                    let label = context.dataset.label || ''
                    if (label) {
                      label += ': '
                    }
                    label += formatCurrency(context.raw)
                    return label
                  }
                }
              }
            },
            scales: {
              x: {
                grid: {
                  display: true,
                  color: 'rgba(0,0,0,0.05)'
                },
                ticks: {
                  maxRotation: 45,
                  minRotation: 45,
                  font: {
                    size: 10
                  }
                }
              },
              y: {
                beginAtZero: true,
                grid: {
                  color: 'rgba(0,0,0,0.05)'
                },
                ticks: {
                  callback: function(value) {
                    if (value >= 1000) {
                      return Math.round(value / 1000) + 'K ₽'
                    }
                    return Math.round(value) + ' ₽'
                  },
                  font: {
                    size: 11
                  }
                }
              }
            },
            interaction: {
              intersect: false,
              mode: 'index'
            }
          }
        })
      }, 100)
    }

    const updatePieChart = () => {
      if (!pieChart.value) return
      
      if (pieChartInstance) {
        pieChartInstance.destroy()
      }
      
      setTimeout(() => {
        if (!pieChart.value) return
        
        const ctx = pieChart.value.getContext('2d')
        pieChartInstance = new Chart(ctx, {
          type: 'pie',
          data: {
            labels: pieChartData.value.labels,
            datasets: [{
              data: pieChartData.value.values,
              backgroundColor: pieChartData.value.colors,
              borderWidth: 2,
              borderColor: '#fff'
            }]
          },
          options: {
            responsive: true,
            maintainAspectRatio: false,
            plugins: {
              legend: {
                position: 'right',
                labels: {
                  font: {
                    size: 12
                  },
                  padding: 15
                }
              },
              tooltip: {
                callbacks: {
                  label: function(context) {
                    const label = context.label || ''
                    const value = context.raw || 0
                    const total = context.dataset.data.reduce((a, b) => a + b, 0)
                    const percentage = Math.round((value / total) * 100)
                    return `${label}: ${formatCurrency(value)} (${percentage}%)`
                  }
                }
              }
            }
          }
        })
      }, 100)
    }

    onMounted(async () => {
      if (isAdmin.value || isManager.value) {
        await loadUsersList()
      }
      selectedUserId.value = currentUserId.value
      handlePeriodChange()
    })

    return {
      selectedPeriod,
      customStart,
      customEnd,
      today,
      loading,
      periodDays,
      selectedUserId,
      allUsers,
      currentUserId,
      isAdmin,
      isManager,
      metrics,
      lineChartData,
      pieChartData,
      topCategories,
      topTransactions,
      lineChart,
      pieChart,
      formatCurrency,
      formatDate,
      loadUsersList,
      handlePeriodChange,
      loadReports,
      updateLineChart,
      updatePieChart
    }
  },
  
  unmounted() {
    if (this.lineChartInstance) {
      this.lineChartInstance.destroy()
    }
    if (this.pieChartInstance) {
      this.pieChartInstance.destroy()
    }
  }
}
</script>

<style scoped>
.reports-view {
  padding: 20px;
  max-width: 1400px;
  margin: 0 auto;
}

.reports-header {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  margin-bottom: 30px;
  flex-wrap: wrap;
  gap: 20px;
}

.reports-header h1 {
  color: #d81b60;
  font-size: 28px;
  margin: 0;
}

.filters-container {
  display: flex;
  flex-direction: column;
  gap: 15px;
  min-width: 350px;
}

.period-selector {
  display: flex;
  flex-direction: column;
  gap: 15px;
}

.period-selector select {
  padding: 12px 15px;
  border: 2px solid #f48fb1;
  border-radius: 8px;
  font-size: 14px;
  background: white;
  cursor: pointer;
  width: 100%;
}

.period-selector select:focus {
  outline: none;
  border-color: #d81b60;
}

.custom-dates {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 15px;
}

.date-input-group {
  display: flex;
  flex-direction: column;
  gap: 5px;
}

.date-input-group label {
  font-size: 12px;
  color: #666;
  font-weight: 600;
}

.date-input-group input[type="date"] {
  padding: 10px 12px;
  border: 2px solid #f48fb1;
  border-radius: 6px;
  font-size: 14px;
}

.date-input-group input[type="date"]:focus {
  outline: none;
  border-color: #d81b60;
}

.user-filter {
  display: flex;
  flex-direction: column;
  gap: 5px;
}

.user-filter .form-select {
  padding: 12px 15px;
  border: 2px solid #f48fb1;
  border-radius: 8px;
  font-size: 14px;
  background: white;
  cursor: pointer;
  width: 100%;
}

.user-filter .form-select:focus {
  outline: none;
  border-color: #d81b60;
}

.metrics-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(240px, 1fr));
  gap: 20px;
  margin-bottom: 30px;
}

.metric-card {
  background: white;
  border-radius: 12px;
  padding: 25px;
  box-shadow: 0 4px 12px rgba(216, 27, 96, 0.05);
  transition: transform 0.3s, box-shadow 0.3s;
  border: 1px solid #f0f0f0;
}

.metric-card:hover {
  transform: translateY(-5px);
  box-shadow: 0 8px 25px rgba(216, 27, 96, 0.1);
}

.metric-card.income {
  border-top: 4px solid #4caf50;
}

.metric-card.expense {
  border-top: 4px solid #f44336;
}

.metric-card.balance {
  border-top: 4px solid #2196f3;
}

.metric-card.average {
  border-top: 4px solid #ff9800;
}

.metric-content {
  text-align: center;
}

.metric-value {
  font-size: 28px;
  font-weight: 800;
  color: #333;
  margin-bottom: 8px;
  line-height: 1;
}

.metric-label {
  font-size: 14px;
  color: #666;
  margin-bottom: 10px;
  font-weight: 600;
}

.metric-change {
  font-size: 13px;
  font-weight: 600;
  padding: 4px 8px;
  border-radius: 4px;
  display: inline-block;
}

.metric-change.positive {
  background: #e8f5e9;
  color: #2e7d32;
}

.metric-change:not(.positive) {
  background: #ffebee;
  color: #c2185b;
}

.metric-sub {
  font-size: 12px;
  color: #888;
  margin-top: 5px;
}

.charts-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(500px, 1fr));
  gap: 30px;
  margin-bottom: 40px;
}

@media (max-width: 1100px) {
  .charts-grid {
    grid-template-columns: 1fr;
  }
}

.chart-card {
  background: white;
  border-radius: 12px;
  padding: 25px;
  box-shadow: 0 4px 12px rgba(216, 27, 96, 0.05);
  border: 1px solid #f0f0f0;
  height: 400px;
}

.chart-card h3 {
  margin-bottom: 20px;
  color: #333;
  font-size: 18px;
  font-weight: 700;
}

.chart-container {
  height: 320px;
  position: relative;
}

.no-data {
  height: 320px;
  display: flex;
  align-items: center;
  justify-content: center;
  color: #888;
  font-size: 16px;
}

.additional-reports {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(400px, 1fr));
  gap: 30px;
  margin-bottom: 30px;
}

@media (max-width: 900px) {
  .additional-reports {
    grid-template-columns: 1fr;
  }
}

.report-section {
  background: white;
  border-radius: 12px;
  padding: 25px;
  box-shadow: 0 4px 12px rgba(216, 27, 96, 0.05);
  border: 1px solid #f0f0f0;
}

.report-section h3 {
  margin-bottom: 20px;
  color: #333;
  font-size: 18px;
  font-weight: 700;
}

.categories-list {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.category-item {
  display: flex;
  align-items: center;
  gap: 15px;
  padding: 15px;
  background: #f9f9f9;
  border-radius: 8px;
  transition: background-color 0.2s;
}

.category-item:hover {
  background: #f5f5f5;
}

.category-rank {
  width: 30px;
  height: 30px;
  background: linear-gradient(135deg, #f06292, #d81b60);
  color: white;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  font-weight: 800;
  font-size: 14px;
  flex-shrink: 0;
}

.category-info {
  flex: 1;
  min-width: 0;
}

.category-name {
  font-weight: 600;
  color: #333;
  margin-bottom: 6px;
  font-size: 14px;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.category-progress {
  height: 6px;
  background: #e0e0e0;
  border-radius: 3px;
  overflow: hidden;
}

.progress-bar {
  height: 100%;
  background: linear-gradient(90deg, #f06292, #d81b60);
  border-radius: 3px;
  transition: width 0.3s;
}

.category-amount {
  font-weight: 700;
  color: #333;
  font-size: 14px;
  flex-shrink: 0;
}

.transactions-list {
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.transaction-item {
  display: grid;
  grid-template-columns: 100px 1fr auto;
  gap: 15px;
  align-items: center;
  padding: 12px 15px;
  background: #f9f9f9;
  border-radius: 8px;
  transition: background-color 0.2s;
}

.transaction-item:hover {
  background: #f5f5f5;
}

.transaction-date {
  color: #666;
  font-size: 13px;
  font-weight: 500;
}

.transaction-desc {
  font-weight: 500;
  color: #333;
  font-size: 14px;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.transaction-owner {
  font-size: 11px;
  color: #888;
  font-style: italic;
}

.transaction-amount {
  font-weight: 700;
  font-size: 14px;
}

.transaction-amount:not(.expense) {
  color: #2e7d32;
}

.transaction-amount.expense {
  color: #c2185b;
}

.refresh-action {
  display: flex;
  justify-content: center;
  margin-top: 30px;
}

.refresh-btn {
  padding: 14px 28px;
  background: linear-gradient(135deg, #f06292, #d81b60);
  color: white;
  border: none;
  border-radius: 8px;
  font-size: 15px;
  font-weight: 700;
  cursor: pointer;
  transition: all 0.3s;
  min-width: 200px;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 10px;
}

.refresh-btn:hover:not(:disabled) {
  background: linear-gradient(135deg, #ec407a, #ad1457);
  transform: translateY(-2px);
  box-shadow: 0 8px 20px rgba(216, 27, 96, 0.2);
}

.refresh-btn:disabled {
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
</style>
