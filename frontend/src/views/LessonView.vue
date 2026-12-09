<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { RouterLink, useRoute } from 'vue-router'
import { http, errorText } from '@/api/http'
import { PARTS, type Lesson } from '@/api/types'
import { speak } from '@/lib/speech'
import { useAuth } from '@/stores/auth'
import Quiz from '@/components/Quiz.vue'

const route = useRoute()
const auth = useAuth()
const lesson = ref<Lesson | null>(null)
const error = ref('')
const tab = ref(0)
const showPy = ref(true)
const showVi = ref(true)
const note = ref('')

onMounted(async () => {
  try { lesson.value = (await http.get<Lesson>(`/lessons/${route.params.id}`)).data }
  catch (e) { error.value = errorText(e) }
})

const done = (i: number) => !!lesson.value?.progress?.parts[i]
async function markDone(i: number) {
  if (!auth.loggedIn || !lesson.value) return
  const { data } = await http.post(`/lessons/${lesson.value.id}/parts/${i}`)
  lesson.value.progress = { ...data, cardsAdded: lesson.value.progress?.cardsAdded ?? 0 }
  auth.refresh()
  if (i < 4) tab.value = i + 1
}
async function addCards() {
  if (!lesson.value) return
  const { data } = await http.post('/review/cards', { lessonId: lesson.value.id })
  note.value = data.added ? `Đã thêm ${data.added} thẻ vào Ôn tập.` : 'Các từ của bài đã có trong Ôn tập.'
  if (lesson.value.progress) lesson.value.progress.cardsAdded = lesson.value.words.length
  auth.refresh()
}
function onQuiz() { if (lesson.value?.progress) lesson.value.progress.parts[4] = true }
const exampleWords = (s: string) => s.split('|')
</script>

<template>
  <p v-if="error" class="err">{{ error }}</p>
  <article v-else-if="lesson">
    <RouterLink :to="`/level/${lesson.level}`" class="muted">← Cấp {{ lesson.level }}</RouterLink>
    <p class="eyebrow" style="margin-top: 10px">Cấp {{ lesson.level }} · Bài {{ lesson.no }}</p>
    <h1>{{ lesson.title }}</h1>
    <div class="row"><span class="hz zh">{{ lesson.zh }}</span><button class="icon-btn" title="Nghe" @click="speak(lesson.zh)">🔊</button></div>

    <div class="tabs">
      <button v-for="(p, i) in PARTS" :key="p" :class="{ on: tab === i }" @click="tab = i">{{ p }}<span v-if="done(i)" class="ok">✓</span></button>
      <span class="spacer" />
      <label class="toggle"><input v-model="showPy" type="checkbox" /> Pinyin</label>
      <label class="toggle"><input v-model="showVi" type="checkbox" /> Nghĩa</label>
    </div>

    <!-- 0. Bài giảng -->
    <section v-if="tab === 0" class="stack">
      <div class="card">
        <h3>Mục tiêu bài học</h3>
        <ul><li v-for="g in lesson.goals" :key="g">{{ g }}</li></ul>
      </div>
      <div v-if="lesson.lecture.intro" class="card lecture">
        <div class="row"><h3>Lời giảng</h3><span class="spacer" /><button class="btn small" @click="speak(lesson.lecture.intro, 'vi', 1)">🔊 Đọc</button></div>
        <p>{{ lesson.lecture.intro }}</p>
        <div v-for="t in lesson.lecture.tips" :key="t" class="tip">💡 {{ t }}</div>
        <p class="muted">{{ lesson.lecture.outro }}</p>
      </div>
    </section>

    <!-- 1. Từ mới -->
    <section v-else-if="tab === 1" class="stack">
      <div class="row">
        <span class="muted">{{ lesson.words.length }} từ</span><span class="spacer" />
        <span class="muted small">{{ note }}</span>
        <button v-if="auth.loggedIn" class="btn small" @click="addCards">＋ Thêm cả bài vào Ôn tập</button>
      </div>
      <div class="words">
        <div v-for="w in lesson.words" :key="w.id" class="card word">
          <div class="row">
            <RouterLink :to="`/write/${w.hanzi}`" class="hz whz" title="Tập viết">{{ w.hanzi }}</RouterLink>
            <div class="wmeta">
              <div v-if="showPy" class="py">{{ w.pinyin }}</div>
              <div class="muted small">{{ w.hanViet }}</div>
            </div>
            <span class="spacer" /><button class="icon-btn" @click="speak(w.hanzi)">🔊</button>
          </div>
          <div v-if="showVi" class="vi">{{ w.meaning }}</div>
          <div v-if="w.example" class="ex" @click="speak(w.example)">
            <span class="hz"><template v-for="(t, k) in exampleWords(w.example)" :key="k"><b v-if="t.includes(w.hanzi)">{{ t }}</b><template v-else>{{ t }}</template></template></span>
            <div v-if="showPy" class="muted small">{{ w.examplePinyin }}</div>
            <div v-if="showVi" class="small">{{ w.exampleMeaning }}</div>
          </div>
        </div>
      </div>
    </section>

    <!-- 2. Ngữ pháp -->
    <section v-else-if="tab === 2" class="stack">
      <div v-for="g in lesson.grammar" :key="g.title" class="card">
        <h3>{{ g.title }}</h3>
        <div class="formula"><span v-for="(f, k) in g.formula" :key="k" class="hz chip" :class="{ key: k === g.keyIndex }">{{ f }}</span></div>
        <p>{{ g.note }}</p>
        <div v-for="ex in g.examples" :key="ex.zh" class="ex" @click="speak(ex.zh)">
          <span class="hz">{{ ex.zh }}</span>
          <div v-if="showPy" class="muted small">{{ ex.py }}</div>
          <div v-if="showVi" class="small">{{ ex.vi }}</div>
        </div>
      </div>
    </section>

    <!-- 3. Hội thoại -->
    <section v-else-if="tab === 3" class="stack">
      <div v-for="d in lesson.dialogs" :key="d.title" class="card">
        <div class="row"><h3>{{ d.title }}</h3><span class="spacer" /><button class="btn small" @click="speak(d.lines.map((l) => l.zh).join('。'))">🔊 Nghe cả đoạn</button></div>
        <div v-for="(l, k) in d.lines" :key="k" class="line" :class="{ right: k % 2 === 1 }" @click="speak(l.zh)">
          <span class="who hz">{{ l.speaker }}</span>
          <div class="bubble">
            <span class="hz">{{ l.zh }}</span>
            <div v-if="showPy" class="muted small">{{ l.py }}</div>
            <div v-if="showVi" class="small">{{ l.vi }}</div>
          </div>
        </div>
      </div>
    </section>

    <!-- 4. Luyện tập -->
    <section v-else>
      <Quiz :lesson-id="lesson.id" :count="Math.min(10, lesson.words.length)" @finished="onQuiz" />
    </section>

    <div class="row foot">
      <button v-if="tab < 4 && auth.loggedIn" class="btn primary" :disabled="done(tab)" @click="markDone(tab)">
        {{ done(tab) ? 'Đã xong phần này' : `Xong phần ${PARTS[tab]}` }}
      </button>
      <RouterLink v-else-if="!auth.loggedIn" :to="`/login?next=${route.fullPath}`" class="muted">Đăng nhập để đánh dấu tiến độ</RouterLink>
      <span class="spacer" />
      <RouterLink v-if="lesson.prevId" :to="`/lesson/${lesson.prevId}`" class="btn ghost">← Bài trước</RouterLink>
      <RouterLink v-if="lesson.nextId" :to="`/lesson/${lesson.nextId}`" class="btn">Bài tiếp →</RouterLink>
    </div>
  </article>
</template>

<style scoped>
.zh { font-size: 24px; color: var(--seal); }
.toggle { display: flex; align-items: center; gap: 4px; font-size: 13px; color: var(--muted); white-space: nowrap; padding: 0 6px; }
.toggle input { padding: 0; }
.stack { display: grid; gap: 14px; }
.lecture p { margin: 6px 0 10px; }
.tip { background: #fff8e8; border: 1px solid #f1e2bd; border-radius: 10px; padding: 8px 12px; margin: 8px 0; font-size: 14px; }
.words { display: grid; gap: 12px; grid-template-columns: repeat(auto-fill, minmax(280px, 1fr)); }
.word { display: grid; gap: 6px; padding: 14px 16px; }
.whz { font-size: 34px; text-decoration: none; color: var(--ink); line-height: 1.1; }
.whz:hover { color: var(--seal); }
.py { color: var(--seal); font-weight: 500; }
.vi { font-weight: 500; }
.ex { background: #faf7f2; border-radius: 10px; padding: 8px 10px; cursor: pointer; font-size: 15px; }
.ex b { color: var(--seal); font-weight: 600; }
.formula { display: flex; flex-wrap: wrap; gap: 6px; margin: 8px 0; }
.chip { padding: 4px 10px; border-radius: 8px; background: #f3eee6; font-size: 14px; }
.chip.key { background: var(--seal); color: #fff; }
.line { display: flex; gap: 10px; margin: 10px 0; cursor: pointer; align-items: flex-start; }
.line.right { flex-direction: row-reverse; text-align: right; }
.who { width: 34px; height: 34px; border-radius: 50%; background: var(--seal-soft); color: var(--seal); display: grid; place-items: center; flex: none; }
.bubble { background: #faf7f2; border-radius: 12px; padding: 8px 12px; max-width: 78%; }
.foot { margin-top: 26px; }
.small { font-size: 13px; }
</style>
