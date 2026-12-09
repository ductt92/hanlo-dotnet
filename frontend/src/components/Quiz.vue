<!-- Bộ câu trắc nghiệm dùng chung cho tab Luyện tập của bài và trang Luyện tập theo cấp -->
<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { http, errorText } from '@/api/http'
import type { Question } from '@/api/types'
import { speak } from '@/lib/speech'
import { useAuth } from '@/stores/auth'

const props = defineProps<{ lessonId?: string; level?: number; count?: number }>()
const emit = defineEmits<{ (e: 'finished', score: number): void }>()
const auth = useAuth()

const qs = ref<Question[]>([])
const i = ref(0)
const chosen = ref<number | null>(null)
const correct = ref(0)
const done = ref(false)
const error = ref('')
const saved = ref<string>('')
const q = computed(() => qs.value[i.value])
const prompt: Record<Question['type'], string> = { meaning: 'Chọn nghĩa đúng', hanzi: 'Chọn chữ Hán đúng nghĩa', pinyin: 'Chọn pinyin đúng', listen: 'Nghe và chọn chữ' }

async function load() {
  error.value = ''; done.value = false; i.value = 0; correct.value = 0; chosen.value = null; saved.value = ''
  try {
    qs.value = (await http.get<Question[]>('/practice', { params: { lessonId: props.lessonId, level: props.level, count: props.count ?? 10 } })).data
    if (q.value?.type === 'listen') speak(q.value.hanzi)
  } catch (e) { error.value = errorText(e) }
}
function choose(k: number) {
  if (chosen.value !== null) return
  chosen.value = k
  if (k === q.value.answer) correct.value++
  speak(q.value.hanzi)
}
async function next() {
  if (i.value < qs.value.length - 1) {
    i.value++; chosen.value = null
    if (q.value.type === 'listen') setTimeout(() => speak(q.value.hanzi), 200)
    return
  }
  done.value = true
  const score = Math.round((100 * correct.value) / qs.value.length)
  if (auth.loggedIn) {
    try {
      await http.post('/practice/result', { lessonId: props.lessonId, correct: correct.value, total: qs.value.length })
      saved.value = 'Đã lưu kết quả.'
      auth.refresh()
    } catch (e) { saved.value = errorText(e) }
  } else saved.value = 'Đăng nhập để lưu kết quả và tính vào mục tiêu ngày.'
  emit('finished', score)
}
onMounted(load)
</script>

<template>
  <div class="quiz">
    <p v-if="error" class="err">{{ error }}</p>
    <div v-else-if="done" class="card result">
      <div class="score num">{{ correct }} / {{ qs.length }}</div>
      <p>{{ correct === qs.length ? 'Tuyệt vời, đúng hết!' : correct / qs.length >= 0.7 ? 'Tốt lắm, tiếp tục nhé.' : 'Ôn lại từ mới rồi thử lần nữa.' }}</p>
      <p class="muted">{{ saved }}</p>
      <button class="btn primary" @click="load">Làm bộ khác</button>
    </div>
    <div v-else-if="q" class="card">
      <div class="row"><span class="eyebrow">{{ prompt[q.type] }}</span><span class="spacer" /><span class="muted num">{{ i + 1 }} / {{ qs.length }}</span></div>
      <div class="bar" style="margin: 8px 0 18px"><i :style="{ width: (i / qs.length) * 100 + '%' }" /></div>
      <div class="prompt">
        <template v-if="q.type === 'meaning' || q.type === 'pinyin'">
          <div class="hz big">{{ q.hanzi }}</div>
          <div v-if="q.type === 'meaning'" class="muted">{{ q.pinyin }}</div>
        </template>
        <div v-else-if="q.type === 'hanzi'" class="meaning">{{ q.meaning }}</div>
        <button v-else class="btn" @click="speak(q.hanzi)">🔊 Nghe lại</button>
      </div>
      <div class="opts">
        <button v-for="(o, k) in q.options" :key="k" class="opt" :class="{ hz: q.type === 'hanzi' || q.type === 'listen',
          ok: chosen !== null && k === q.answer, bad: chosen === k && k !== q.answer }" @click="choose(k)">{{ o }}</button>
      </div>
      <div v-if="chosen !== null" class="row feedback">
        <span :class="chosen === q.answer ? 'tag jade' : 'tag red'">{{ chosen === q.answer ? 'Đúng' : 'Chưa đúng' }}</span>
        <span><b class="hz">{{ q.hanzi }}</b> {{ q.pinyin }} · {{ q.meaning }}</span>
        <span class="spacer" />
        <button class="btn primary" @click="next">{{ i < qs.length - 1 ? 'Câu tiếp' : 'Xem kết quả' }}</button>
      </div>
    </div>
  </div>
</template>

<style scoped>
.prompt { text-align: center; margin: 6px 0 22px; min-height: 70px; display: grid; place-items: center; }
.big { font-size: 56px; line-height: 1.2; }
.meaning { font-size: 20px; font-weight: 600; }
.opts { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; }
.opt { border: 1px solid var(--line); background: #fff; border-radius: 12px; padding: 14px; font: inherit; cursor: pointer; text-align: center; }
.opt.hz { font-family: var(--hz); font-size: 24px; }
.opt:hover { border-color: #cfc6b8; }
.opt.ok { background: var(--jade-soft); border-color: var(--jade); color: var(--jade); }
.opt.bad { background: var(--seal-soft); border-color: var(--seal); color: var(--seal); }
.feedback { margin-top: 16px; }
.result { text-align: center; }
.score { font-size: 44px; font-weight: 700; color: var(--seal); }
@media (max-width: 520px) { .opts { grid-template-columns: 1fr; } }
</style>
