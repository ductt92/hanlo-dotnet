<script setup lang="ts">
import { ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuth } from '@/stores/auth'
import { errorText } from '@/api/http'

const auth = useAuth()
const router = useRouter()
const route = useRoute()
const mode = ref<'login' | 'register'>('login')
const email = ref('')
const password = ref('')
const name = ref('')
const error = ref('')
const busy = ref(false)

async function submit() {
  error.value = ''; busy.value = true
  try {
    if (mode.value === 'login') await auth.login(email.value, password.value)
    else await auth.register(email.value, password.value, name.value)
    router.push((route.query.next as string) || '/')
  } catch (e) { error.value = errorText(e) } finally { busy.value = false }
}
</script>

<template>
  <div class="wrap">
    <form class="card" @submit.prevent="submit">
      <div class="hz seal-big">汉路</div>
      <h1>{{ mode === 'login' ? 'Đăng nhập' : 'Tạo tài khoản' }}</h1>
      <p class="muted">Tiến độ bài học, thẻ ôn tập và chuỗi ngày được lưu trên máy chủ, học trên máy nào cũng tiếp tục được.</p>
      <label v-if="mode === 'register'">Tên hiển thị<input v-model="name" autocomplete="nickname" placeholder="Ví dụ: Đức" /></label>
      <label>Email<input v-model="email" type="email" required autocomplete="email" /></label>
      <label>Mật khẩu<input v-model="password" type="password" required minlength="6" :autocomplete="mode === 'login' ? 'current-password' : 'new-password'" /></label>
      <p v-if="error" class="err">{{ error }}</p>
      <button class="btn primary block" :disabled="busy">{{ mode === 'login' ? 'Đăng nhập' : 'Đăng ký' }}</button>
      <p class="muted switch">
        {{ mode === 'login' ? 'Chưa có tài khoản?' : 'Đã có tài khoản?' }}
        <button type="button" class="link" @click="mode = mode === 'login' ? 'register' : 'login'; error = ''">{{ mode === 'login' ? 'Đăng ký' : 'Đăng nhập' }}</button>
      </p>
    </form>
  </div>
</template>

<style scoped>
.wrap { display: grid; place-items: center; min-height: 70vh; }
form { width: min(420px, 100%); display: grid; gap: 12px; }
label { display: grid; gap: 4px; font-size: 14px; font-weight: 500; }
.seal-big { width: 56px; height: 56px; display: grid; place-items: center; background: var(--seal); color: #fff; border-radius: 12px; font-size: 20px; }
.switch { text-align: center; margin: 0; font-size: 14px; }
</style>
