import http from '../http'

const budgetsApi = {
  async getBudgets(endpoint = '/budgets') {
    try {
      const response = await http.get(endpoint)
      return response
    } catch (error) {
      console.error('Error fetching budgets:', error)
      throw error
    }
  },

  async getBudget(id) {
    try {
      const response = await http.get(`/budgets/${id}`)
      return response
    } catch (error) {
      console.error(`Error fetching budget ${id}:`, error)
      throw error
    }
  },

  async createBudget(budgetData) {
    try {
      const response = await http.post('/budgets', budgetData)
      return response
    } catch (error) {
      console.error('Error creating budget:', error)
      throw error
    }
  },

  async updateBudget(id, budgetData) {
    try {
      console.log('Updating budget:', id, budgetData)
      const response = await http.put(`/budgets/${id}`, budgetData)
      return response
    } catch (error) {
      console.error(`Error updating budget ${id}:`, error)
      throw error
    }
  },

  async deleteBudget(id) {
    try {
      const response = await http.delete(`/budgets/${id}`)
      return response
    } catch (error) {
      console.error(`Error deleting budget ${id}:`, error)
      throw error
    }
  },

  async getCurrentBudgets() {
    try {
      const response = await http.get('/budgets/current')
      return response
    } catch (error) {
      console.error('Error fetching current budgets:', error)
      throw error
    }
  },

  async getBudgetStats() {
    try {
      const response = await http.get('/budgets/stats')
      return response
    } catch (error) {
      console.error('Error fetching budget stats:', error)
      throw error
    }
  },

  async getBudgetsByUser(userId) {
    try {
      const response = await http.get(`/budgets/by-user/${userId}`)
      return response
    } catch (error) {
      console.error(`Error fetching budgets for user ${userId}:`, error)
      throw error
    }
  },

  async recalculateBudget(id) {
    try {
      const response = await http.post(`/budgets/recalculate/${id}`)
      return response
    } catch (error) {
      console.error(`Error recalculating budget ${id}:`, error)
      throw error
    }
  },

  async recalculateAllBudgets() {
    try {
      const response = await http.post('/budgets/recalculate')
      return response
    } catch (error) {
      console.error('Error recalculating all budgets:', error)
      throw error
    }
  }
}

export const {
  getBudgets,
  getBudget,
  createBudget,
  updateBudget,
  deleteBudget,
  getCurrentBudgets,
  getBudgetStats,
  getBudgetsByUser,
  recalculateBudget,
  recalculateAllBudgets
} = budgetsApi
