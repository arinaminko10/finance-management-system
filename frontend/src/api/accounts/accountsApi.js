import http from '../http'

export const getAccounts = (endpoint = '/accounts') => {
  return http.get(endpoint)
}

export const createAccount = (data) => {
  return http.post('/accounts', data)
}

export const deleteAccount = (id) => {
  return http.delete(`/accounts/${id}`)
}

export const updateAccount = (id, data) => {
  return http.put(`/accounts/${id}`, data)
}

export const getAccountById = (id) => {
  return http.get(`/accounts/${id}`)
}

export const getAccountsByUser = (userId) => {
  return http.get(`/accounts/by-user/${userId}`)
}

export const getTotalBalanceStats = () => {
  return http.get('/accounts/total-balance')
}
