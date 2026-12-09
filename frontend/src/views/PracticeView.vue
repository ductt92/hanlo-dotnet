<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { http } from '@/api/http'
import type { Level } from '@/api/types'
import Quiz from '@/components/Quiz.vue'

const route = useRoute()
const router = useRouter()
const levels = ref<Level[]>([])
const level = ref<number | null>(route.query.level ? Number(route.query.level) : null)
const round = ref(0)
onMounted(async () => { levels.value = (await http.get<Level[]>('/levels')).data.filter((l) => l.lessonCount > 0) })
function pick(n: number) { level.value = n; round.value++; router.replace({ query: { level: n } }) }
</script>

<template>
  <section>
    <h1>Luyện tập</h1>
    <p class="muted">Trắc nghiệm ngẫu nhiên theo cấp: xem chữ chọn nghĩa, xem nghĩa chọn chữ, chọn pinyin, nghe chọn chữ.</p>
    <div class="row levels">
      <button v-for="l in levels" :key="l.number" class="btn" :class="{ primary: level === l.number }" @click="pick(l.number)">
        <span class="hz">{{ l.hanzi }}</span> {{ l.name }}
      </button>
    </div>
    <Quiz v-if="level !== null" :key="`${level}-${round}`" :level="level" :count="10" />
    <div v-else class="card empty">Chọn một cấp để bắt đầu.</div>
  </section>
</template>

<style scoped>.levels { margin: 16px 0; }</style>
