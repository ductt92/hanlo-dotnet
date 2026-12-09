<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import { http } from '@/api/http'
import type { Word } from '@/api/types'
import { speak } from '@/lib/speech'
import { useAuth } from '@/stores/auth'

interface Item { word: Word; lessonTitle: string }
const route = useRoute()
const router = useRouter()
const auth = useAuth()
const q = ref((route.query.q as string) || '')
const level = ref<number | ''>('')
const items = ref<Item[]>([])
const total = ref(0)
const page = ref(1)
const sel = ref<Item | null>(null)
const added = ref<Record<number, boolean>>({})
let timer: ReturnType<typeof setTimeout> | undefined

async function search(reset = true) {
  if (reset) page.value = 1
  const { data } = await http.get('/dict', { params: { q: q.value || undefined, level: level.value === '' ? undefined : level.value, page: page.value, pageSize: 30 } })
  items.value = reset ? data.items : [...items.value, ...data.items]
  total.value = data.total
  if (reset) sel.value = items.value[0] ?? null
  router.replace({ query: q.value ? { q: q.value } : {} })
}
watch(q, () => { clearTimeout(timer); timer = setTimeout(() => search(), 250) })  // debounce khi gõ
watch(level, () => search())
onMounted(() => search())
function more() { page.value++; search(false) }
async function addCard(w: Word) { await http.post('/review/cards', { wordIds: [w.id] }); added.value[w.id] = true; auth.refresh() }
</script>

<template>
  <section>
    <h1>Tra từ</h1>
    <p class="muted">Gõ chữ Hán, pinyin (có hay không dấu: “nihao”, “nǐ hǎo”), nghĩa tiếng Việt hoặc âm Hán Việt. Tra trong {{ '10.263' }} từ của 340 bài.</p>
    <div class="row">
      <input v-model="q" class="search" placeholder="Ví dụ: 学习, xuexi, học, học tập" autofocus />
      <select v-model="level"><option value="">Mọi cấp</option><option v-for="n in [1, 2, 3, 4, 5, 6, 7]" :key="n" :value="n">{{ n === 7 ? 'Cấp 7–9' : `Cấp ${n}` }}</option></select>
      <span class="muted small">{{ total.toLocaleString('vi-VN') }} kết quả</span>
    </div>
    <div class="dict">
      <ul class="results">
        <li v-for="it in items" :key="it.word.id" :class="{ on: sel?.word.id === it.word.id }" @click="sel = it">
          <span class="hz rhz">{{ it.word.hanzi }}</span>
          <span class="py">{{ it.word.pinyin }}</span>
          <span class="muted ell">{{ it.word.meaning }}</span>
        </li>
        <li v-if="items.length < total" class="more"><button class="btn small" @click="more">Xem thêm</button></li>
        <li v-if="!items.length" class="empty">Không tìm thấy.</li>
      </ul>
      <div v-if="sel" class="card detail">
        <div class="row"><RouterLink :to="`/write/${sel.word.hanzi}`" class="hz dhz" title="Tập viết">{{ sel.word.hanzi }}</RouterLink><button class="icon-btn" @click="speak(sel.word.hanzi)">🔊</button></div>
        <div class="py big">{{ sel.word.pinyin }}</div>
        <div class="muted">Hán Việt: {{ sel.word.hanViet }}</div>
        <div class="vi">{{ sel.word.meaning }}</div>
        <div v-if="sel.word.example" class="ex" @click="speak(sel.word.example)"><span class="hz">{{ sel.word.example.replace(/\|/g, '') }}</span><div class="muted small">{{ sel.word.examplePinyin }}</div><div class="small">{{ sel.word.exampleMeaning }}</div></div>
        <div class="row">
          <RouterLink :to="`/lesson/${sel.word.lessonId}`" class="btn small">Cấp {{ sel.word.level }} · {{ sel.lessonTitle }}</RouterLink>
          <RouterLink :to="`/write/${sel.word.hanzi}`" class="btn small">Tập viết</RouterLink>
          <button v-if="auth.loggedIn" class="btn small" :disabled="added[sel.word.id]" @click="addCard(sel.word)">{{ added[sel.word.id] ? 'Đã thêm' : '＋ Ôn tập' }}</button>
        </div>
      </div>
    </div>
  </section>
</template>

<style scoped>
.search { flex: 1; min-width: 220px; font-size: 16px; }
.dict { display: grid; grid-template-columns: minmax(0, 1fr) minmax(0, 1fr); gap: 16px; margin-top: 16px; align-items: start; }
.results { list-style: none; margin: 0; padding: 0; background: #fff; border: 1px solid var(--line); border-radius: var(--radius); max-height: 70vh; overflow: auto; }
.results li { display: flex; gap: 10px; align-items: baseline; padding: 9px 14px; border-bottom: 1px solid #f2ede5; cursor: pointer; }
.results li.on { background: var(--seal-soft); } .results li:hover { background: #faf7f2; }
.rhz { font-size: 20px; min-width: 52px; } .py { color: var(--seal); white-space: nowrap; }
.ell { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; font-size: 14px; }
.more { justify-content: center; }
.detail { position: sticky; top: 20px; display: grid; gap: 8px; }
.dhz { font-size: 64px; text-decoration: none; color: var(--ink); line-height: 1.1; }
.big { font-size: 20px; font-weight: 600; } .vi { font-size: 17px; font-weight: 600; }
.ex { background: #faf7f2; border-radius: 10px; padding: 10px; cursor: pointer; }
.small { font-size: 13px; }
@media (max-width: 820px) { .dict { grid-template-columns: 1fr; } .detail { position: static; order: -1; } }
</style>
