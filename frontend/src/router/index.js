import { createRouter, createWebHistory } from 'vue-router'
import Login from '@/views/Login.vue'
import HomeView from '@/views/HomeView.vue'
import AccountsView from '@/views/AccountsView.vue'
import BudgetsView from '@/views/BudgetsView.vue'
import TransactionsView from '@/views/TransactionsView.vue'
import CategoriesView from '@/views/CategoriesView.vue'
import UsersView from '@/views/admin/UsersView.vue'
import MainLayout from '@/layouts/MainLayout.vue'
import RegisterView from '@/views/RegisterView.vue'
import ReportsView from '@/views/ReportsView.vue'
import { useAuthStore } from '@/stores/auth'

const routes = [
  { 
    path: '/login', 
    name: 'Login',
    component: Login,
    meta: { guestOnly: true }
  },
  { 
    path: '/register',
    name: 'Register',
    component: RegisterView,
    meta: { guestOnly: true }
  },
  {
    path: '/',
    component: MainLayout,
    meta: { requiresAuth: true },
    children: [
      {
        path: '',
        name: 'Home',
        component: HomeView,
        alias: '/home'
      },
      { 
        path: 'accounts', 
        name: 'Accounts',
        component: AccountsView,
        meta: { requiresAuth: true, managerReadOnly: true }
      },
      { 
        path: 'budgets', 
        name: 'Budgets',
        component: BudgetsView,
        meta: { requiresAuth: true, managerReadOnly: true }
      },
      { 
        path: 'transactions', 
        name: 'Transactions',
        component: TransactionsView,
        meta: { requiresAuth: true, managerReadOnly: true }
      },
      { 
        path: 'categories', 
 name: 'Categories',
        component: CategoriesView,
        meta: { requiresAuth: true }
      },
      { 
        path: 'admin/users', 
        name: 'AdminUsers',
        component: UsersView,
        meta: { requiresAdmin: true }
      },
      {
        path: 'reports',
        name: 'Reports',
        component: ReportsView,
        meta: { requiresAuth: true, managerAccess: true }
      }
    ]
  },
  { 
    path: '/:pathMatch(.*)*', 
    redirect: '/' 
  }
]

const router = createRouter({
  history: createWebHistory(),
  routes
})

router.beforeEach(async (to, from, next) => {
  const authStore = useAuthStore()
  
  if (!authStore.isInitialized) {
    await authStore.initialize()
  }
  
  if (to.meta.guestOnly && authStore.isAuthenticated) {
    next('/')
    return
  }
  
  if (to.meta.requiresAuth && !authStore.isAuthenticated) {
    next('/login')
    return
  }
  
  if (to.meta.requiresAdmin && !authStore.isAdmin) {
    alert('Доступ только для администраторов')
    next('/')
    return
  }
  
  if (to.meta.managerReadOnly && authStore.isManager) {
    next()
    return
  }
  
  next()
})

export default router
