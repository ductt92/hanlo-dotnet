import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { http } from '@/api/http'
import type { Summary, User } from '@/api/types'

export const useAuth = defineStore('auth', () => {
  const token = ref<string | null>(localStorage.getItem('hanlo-token'))
  const user = ref<User | null>(JSON.parse(localStorage.getItem('hanlo-user') || 'null'))
  const summary = ref<Summary | null>(null)
  const loggedIn = computed(() => !!token.value)

  function setSession(t: string, u: User) {
    token.value = t; user.value = u
    localStorage.setItem('hanlo-token', t)
    localStorage.setItem('hanlo-user', JSON.stringify(u))
  }
  async function login(email: string, password: string) {
    const { data } = await http.post('/auth/login', { email, password })
    setSession(data.token, data.user)
    await refresh()
  }
  async function register(email: string, password: string, displayName: string) {
    const { data } = await http.post('/auth/register', { email, password, displayName })
    setSession(data.token, data.user)
    await refresh()
  }
  function logout() {
    token.value = null; user.value = null; summary.value = null
    localStorage.removeItem('hanlo-token'); localStorage.removeItem('hanlo-user')
  }
  /** Tải lại số liệu tổng hợp (mục tiêu ngày, chuỗi ngày, thẻ đến hạn) sau mỗi thao tác học */
  async function refresh() {
    if (!token.value) return
    try {
      summary.value = (await http.get<Summary>('/me/summary')).data
      user.value = summary.value.user
      localStorage.setItem('hanlo-user', JSON.stringify(user.value))
    } catch { /* 401 đã được interceptor xử lý */ }
  }
  window.addEventListener('hanlo-logout', logout)

  return { token, user, summary, loggedIn, login, register, logout, refresh }
})
