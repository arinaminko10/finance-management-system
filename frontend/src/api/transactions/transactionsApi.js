import http from '../http'

export const getTransactions = (endpoint = '/transactions') => {
  return http.get(endpoint)
}

export const createTransaction = (data) => {
  return http.post('/transactions', data)
}

export const deleteTransaction = (id) => {
  return http.delete(`/transactions/${id}`)
}

export const updateTransaction = (id, data) => {
  return http.put(`/transactions/${id}`, data)
}

export const getTransactionById = (id) => {
  return http.get(`/transactions/${id}`)
}

export const getTransactionsByUser = (userId) => {
  return http.get(`/transactions/by-user/${userId}`)
}
