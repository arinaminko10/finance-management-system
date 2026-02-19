<template>
  <div class="layout">
    <aside class="sidebar">
      <h2 @click="goToHome" class="clickable-logo">
        FinanceApp
      </h2>
      
      <div class="user-info" v-if="auth.user">
        <p class="user-name">{{ auth.user.fullName || auth.user.email }}</p>
        <p class="user-email">{{ auth.user.email }}</p>
        <p class="user-role">
          <span :class="roleClass">{{ formattedRole }}</span>
        </p>
      </div>

      <nav>
        <a @click.prevent="go('/')" :class="{ active: $route.name === 'Home' || $route.path === '/' }">
          Главная
        </a>
        <a @click.prevent="go('/accounts')" :class="{ active: $route.name === 'Accounts' }">
          Счета
        </a>
        <a @click.prevent="go('/transactions')" :class="{ active: $route.name === 'Transactions' }">
          Транзакции
        </a>
        <a @click.prevent="go('/budgets')" :class="{ active: $route.name === 'Budgets' }">
          Бюджеты
        </a>
        <a @click.prevent="go('/reports')" :class="{ active: $route.name === 'Reports' }">
          Отчеты
        </a>
        
        <a v-if="auth.isAdmin" @click.prevent="go('/categories')" 
           :class="{ active: $route.name === 'Categories', 'admin-link': true }">
          Категории
        </a>

        <a v-if="auth.isAdmin" @click.prevent="go('/admin/users')" 
           :class="{ active: $route.name === 'AdminUsers', 'admin-link': true }">
          Пользователи
        </a>
        
        <div class="logout-section-nav">
          <button class="logout-nav" @click="logout">
            <span class="logout-text">Выйти</span>
          </button>
        </div>
      </nav>
    </aside>

    <main class="content">
      <router-view />
    </main>
  </div>
</template>

<script setup>
import { useRouter, useRoute } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { computed } from 'vue'

const router = useRouter()
const route = useRoute()
const auth = useAuthStore()

const go = (path) => {
  if (route.path !== path) {
    router.push(path)
  }
}

const goToHome = () => {
  if (route.path !== '/') {
    router.push('/')
  }
}

const logout = async () => {
  if (confirm('Вы уверены, что хотите выйти?')) {
    try {
      await auth.logout()
      router.push('/login')
    } catch (error) {
      console.error('Logout error:', error)
      auth.clearAuthData()
      router.push('/login')
    }
  }
}

const roleClass = computed(() => {
  switch (auth.role) {
    case 'Admin': return 'role-admin'
    case 'Manager': return 'role-manager'
    default: return 'role-user'
  }
})

const formattedRole = computed(() => {
  switch (auth.role) {
    case 'Admin': return 'Админ'
    case 'Manager': return 'Менеджер'
    default: return 'Пользователь'
  }
})
</script>

<style scoped>
.layout {
  display: flex;
  min-height: 100vh;
  background: linear-gradient(135deg, #ffe4f1 0%, #fff0f7 100%);
}

.sidebar {
  width: 260px;
  background: linear-gradient(180deg, #f06292 0%, #d81b60 100%);
  color: white;
  padding: 25px 20px;
  display: flex;
  flex-direction: column;
  box-shadow: 3px 0 15px rgba(0, 0, 0, 0.1);
  position: relative;
  min-height: 100vh;
}

.clickable-logo {
  margin-bottom: 30px;
  font-size: 24px;
  text-align: center;
  font-weight: 700;
  text-shadow: 1px 1px 2px rgba(0, 0, 0, 0.2);
  cursor: pointer;
  transition: transform 0.2s;
}

.clickable-logo:hover {
  transform: scale(1.05);
}

.user-info {
  background: rgba(255, 255, 255, 0.15);
  padding: 20px;
  border-radius: 12px;
  margin-bottom: 25px;
  backdrop-filter: blur(10px);
  border: 1px solid rgba(255, 255, 255, 0.2);
}

.user-name {
  font-weight: 600;
  margin-bottom: 5px;
  font-size: 16px;
  color: white;
}

.user-email {
  font-size: 13px;
  opacity: 0.85;
  margin-bottom: 10px;
  color: rgba(255, 255, 255, 0.9);
}

.user-role {
  font-size: 12px;
  opacity: 0.9;
}

.role-admin, .role-manager, .role-user {
  display: inline-block;
  padding: 4px 12px;
  border-radius: 15px;
  font-size: 11px;
  font-weight: bold;
  text-transform: uppercase;
  letter-spacing: 0.5px;
}

.role-admin {
  background: rgba(194, 24, 91, 0.8);
  box-shadow: 0 2px 5px rgba(194, 24, 91, 0.3);
}

.role-manager {
  background: rgba(123, 31, 162, 0.8);
  box-shadow: 0 2px 5px rgba(123, 31, 162, 0.3);
}

.role-user {
  background: rgba(25, 118, 210, 0.8);
  box-shadow: 0 2px 5px rgba(25, 118, 210, 0.3);
}

nav {
  flex: 1;
  display: flex;
  flex-direction: column;
  gap: 8px;
}

nav a {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 14px 18px;
  cursor: pointer;
  font-weight: 500;
  border-radius: 10px;
  transition: all 0.3s cubic-bezier(0.4, 0, 0.2, 1);
  text-decoration: none;
  color: white;
  font-size: 15px;
  border: 1px solid transparent;
}

nav a:hover {
  background: rgba(255, 255, 255, 0.2);
  transform: translateX(8px);
  border-color: rgba(255, 255, 255, 0.3);
}

nav a.active {
  background: rgba(255, 255, 255, 0.25);
  font-weight: 600;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.1);
}

.admin-link {
  background: rgba(194, 24, 91, 0.25);
}

.admin-link:hover {
  background: rgba(194, 24, 91, 0.4);
}

.logout-section-nav {
  margin-top: 30px;
  padding-top: 20px;
  border-top: 1px solid rgba(255, 255, 255, 0.2);
}

.logout-nav {
  width: 100%;
  padding: 14px;
  background: rgba(194, 24, 91, 0.9);
  color: white;
  border: 2px solid rgba(255, 255, 255, 0.4);
  border-radius: 10px;
  cursor: pointer;
  font-weight: 600;
  font-size: 15px;
  transition: all 0.3s;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 10px;
  box-shadow: 0 4px 15px rgba(0, 0, 0, 0.2);
}

.logout-nav:hover {
  background: rgba(173, 20, 87, 1);
  transform: translateY(-3px);
  box-shadow: 0 6px 20px rgba(0, 0, 0, 0.3);
  border-color: rgba(255, 255, 255, 0.6);
}

.logout-nav:active {
  transform: translateY(-1px);
}

.content {
  flex: 1;
  padding: 35px;
  background: #fff0f7;
  min-height: 100vh;
  overflow-y: auto;
  position: relative;
}

.content::before {
  content: '';
  position: absolute;
  top: 0;
  left: 0;
  right: 0;
  height: 4px;
  background: linear-gradient(90deg, #f06292, #d81b60);
}

/* Адаптивность */
@media (max-width: 768px) {
  .layout {
    flex-direction: column;
  }
  
  .sidebar {
    width: 100%;
    height: auto;
    padding: 20px;
    min-height: auto;
  }
  
  nav {
    flex-direction: row;
    flex-wrap: wrap;
    gap: 8px;
    margin-bottom: 20px;
  }
  
  nav a {
    flex: 1;
    min-width: 140px;
    justify-content: center;
    text-align: center;
  }
  
  nav a:hover {
    transform: translateY(-3px);
  }
  
  .logout-section-nav {
    position: static;
    margin-top: 15px;
    padding-top: 15px;
    width: 100%;
  }
  
  .content {
    padding: 25px 20px;
  }
}

/* Для очень маленьких экранов */
@media (max-width: 480px) {
  nav a {
    min-width: 120px;
    padding: 12px 10px;
    font-size: 14px;
  }
  
  .logout-nav {
    padding: 12px;
    font-size: 14px;
  }
}
</style>
