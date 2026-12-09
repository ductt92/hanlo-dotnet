<script setup lang="ts">
import { computed, onMounted, watch } from 'vue'
import { RouterLink, RouterView, useRoute, useRouter } from 'vue-router'
import { useAuth } from '@/stores/auth'
import { stopSpeaking } from '@/lib/speech'

const auth = useAuth()
const route = useRoute()
const router = useRouter()
onMounted(() => auth.refresh())
watch(() => route.fullPath, stopSpeaking)

const nav = computed(() => [
  { to: '/', label: 'Lộ trình', icon: '路', active: route.path === '/' || /^\/(level|lesson|intro)/.test(route.path) },
  { to: '/review', label: 'Ôn tập', icon: '复', badge: auth.summary?.dueCards || 0 },
  { to: '/practice', label: 'Luyện tập', icon: '练' },
  { to: '/write', label: 'Tập viết', icon: '写' },
  { to: '/dict', label: 'Tra từ', icon: '查' },
])
const goalPct = computed(() => auth.summary ? Math.min(1, auth.summary.today / auth.summary.goal) : 0)
function logout() { auth.logout(); router.push('/') }
</script>

<template>
  <div class="shell">
    <aside class="side">
      <RouterLink to="/" class="brand"><span class="seal">汉路</span><span><b>Hán Lộ</b><small>Tiếng Trung theo HSK 3.0</small></span></RouterLink>
      <nav>
        <RouterLink v-for="n in nav" :key="n.to" :to="n.to" class="nav-item" :class="{ on: n.active ?? route.path.startsWith(n.to) }">
          <span class="nav-ico">{{ n.icon }}</span>{{ n.label }}
          <span v-if="n.badge" class="badge">{{ n.badge }}</span>
        </RouterLink>
      </nav>
      <div class="side-foot">
        <template v-if="auth.summary">
          <div class="goal">
            <span class="eyebrow">Mục tiêu hôm nay</span>
            <b class="num">{{ Math.min(auth.summary.today, auth.summary.goal) }} / {{ auth.summary.goal }} lượt</b>
            <div class="bar"><i :style="{ width: goalPct * 100 + '%' }" /></div>
            <span class="muted">🔥 {{ auth.summary.streak }} ngày liên tiếp</span>
          </div>
          <div class="who"><span>{{ auth.user?.displayName }}</span><button class="link" @click="logout">Đăng xuất</button></div>
        </template>
        <RouterLink v-else to="/login" class="btn primary block">Đăng nhập để lưu tiến độ</RouterLink>
      </div>
    </aside>

    <main class="main"><RouterView :key="route.path" /></main>

    <nav class="tabbar">
      <RouterLink v-for="n in nav" :key="n.to" :to="n.to" :class="{ on: n.active ?? route.path.startsWith(n.to) }">
        <span class="nav-ico">{{ n.icon }}</span><small>{{ n.label }}</small>
        <span v-if="n.badge" class="badge">{{ n.badge }}</span>
      </RouterLink>
    </nav>
  </div>
</template>
