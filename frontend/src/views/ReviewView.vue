<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref } from 'vue'
import { RouterLink } from 'vue-router'
import { http, errorText } from '@/api/http'
import { fmtWait, type ReviewItem } from '@/api/types'
import { speak } from '@/lib/speech'
import { useAuth } from '@/stores/auth'

const auth = useAuth()
const items = ref<ReviewItem[]>([])
const due = ref(0)
const flipped = ref(false)
const loading = ref(true)
const error = ref('')
const reviewed = ref(0)
const cur = computed(() => items.value[0])
const RATINGS = [{ r: 'Again', label: 'Quên', cls: 'again' }, { r: 'Hard', label: 'Khó', cls: 'hard' }, { r: 'Good', label: 'Nhớ', cls: 'good' }, { r: 'Easy', label: 'Dễ', cls: 'easy' }]

async function load() {
  loading.value = true
  try { const { data } = await http.get('/review/queue', { params: { limit: 30 } }); items.value = data.items; due.value = data.dueCount }
  catch (e) { error.value = errorText(e) } finally { loading.value = false }
}
function flip() { flipped.value = true; speak(cur.value.word.hanzi) }
async function rate(r: string) {
  const it = cur.value
  const { data } = await http.post(`/review/${it.word.id}`, { rating: r })
  due.value = data.dueCount; reviewed.value++; flipped.value = false
  items.value.shift()
  if (!items.value.length && data.dueCount > 0) await load()
  auth.refresh()
}
function onKey(e: KeyboardEvent) {
  if (!cur.value) return
  if (!flipped.value && (e.key === ' ' || e.key === 'Enter')) { e.preventDefault(); flip() }
  else if (flipped.value && ['1', '2', '3', '4'].includes(e.key)) rate(RATINGS[+e.key - 1].r)
}
onMounted(() => { load(); window.addEventListener('keydown', onKey) })
onUnmounted(() => window.removeEventListener('keydown', onKey))
</script>

<template>
  <section>
    <h1>Ôn tập</h1>
    <p class="muted">Ôn ngắt quãng (SM-2): nhớ càng chắc, thẻ quay lại càng thưa. Phím tắt: Space để lật, 1–4 để chấm.</p>
    <p v-if="error" class="err">{{ error }}</p>
    <p v-else-if="loading" class="muted">Đang tải…</p>
    <div v-else-if="!cur" class="card empty">
      <div class="hz" style="font-size: 44px">完</div>
      <p v-if="reviewed">Xong! Hôm nay bạn đã ôn {{ reviewed }} thẻ.</p>
      <p v-else>Không có thẻ nào đến hạn.</p>
      <p class="muted">Vào một bài học, tab <b>Từ mới</b>, bấm “Thêm cả bài vào Ôn tập” để có thẻ mới.</p>
      <RouterLink to="/" class="btn primary">Về Lộ trình</RouterLink>
    </div>
    <template v-else>
      <div class="row"><span class="tag red">{{ due }} thẻ đến hạn</span><span class="muted small">{{ cur.lessonTitle }} · Cấp {{ cur.word.level }}</span></div>
      <div class="card flash" @click="!flipped && flip()">
        <div class="hz front">{{ cur.word.hanzi }}</div>
        <template v-if="flipped">
          <div class="py">{{ cur.word.pinyin }} <button class="icon-btn" @click.stop="speak(cur.word.hanzi)">🔊</button></div>
          <div class="muted">{{ cur.word.hanViet }}</div>
          <div class="vi">{{ cur.word.meaning }}</div>
          <div v-if="cur.word.example" class="ex"><span class="hz">{{ cur.word.example.replace(/\|/g, '') }}</span><div class="muted small">{{ cur.word.examplePinyin }}</div><div class="small">{{ cur.word.exampleMeaning }}</div></div>
        </template>
        <p v-else class="muted">Nhớ nghĩa và cách đọc, rồi bấm để lật thẻ</p>
      </div>
      <div v-if="flipped" class="rates">
        <button v-for="(x, k) in RATINGS" :key="x.r" class="rate" :class="x.cls" @click="rate(x.r)">
          <b>{{ x.label }}</b><small>{{ fmtWait(cur.previewSeconds[k]) }}</small>
        </button>
      </div>
      <button v-else class="btn primary block" @click="flip">Lật thẻ</button>
    </template>
  </section>
</template>

<style scoped>
.flash { text-align: center; padding: 34px 20px; margin: 14px 0; cursor: pointer; display: grid; gap: 6px; min-height: 280px; align-content: center; }
.front { font-size: 72px; line-height: 1.15; }
.py { color: var(--seal); font-size: 20px; font-weight: 600; display: flex; gap: 8px; justify-content: center; align-items: center; }
.vi { font-size: 18px; font-weight: 600; }
.ex { background: #faf7f2; border-radius: 10px; padding: 10px; margin-top: 8px; }
.rates { display: grid; grid-template-columns: repeat(4, 1fr); gap: 10px; }
.rate { border: 1px solid var(--line); background: #fff; border-radius: 12px; padding: 10px; cursor: pointer; display: grid; font: inherit; }
.rate small { color: var(--muted); }
.again { border-color: #f0c9c5; } .again b { color: var(--seal); }
.hard b { color: var(--gold); } .good b { color: var(--jade); } .easy b { color: #2563eb; }
.small { font-size: 13px; }
</style>
