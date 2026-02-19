<template>
  <router-view />
</template>

<script setup>
import { onMounted } from 'vue'
import { useAuthStore } from '@/stores/auth'

const authStore = useAuthStore()

onMounted(async () => {
  console.log('App mounted, initializing auth...')
  await authStore.initialize()
  console.log('Auth initialized:', {
    isAuthenticated: authStore.isAuthenticated,
    user: authStore.user
  })
})
</script>

<style>
body {
  margin: 0;
  font-family: Arial, sans-serif;
  background-color: #ffe4f1;
}
</style>
