<script setup lang="ts">
import { nextTick, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import HanziWriter from 'hanzi-writer'
import { http } from '@/api/http'
import type { Word } from '@/api/types'
import { speak } from '@/lib/speech'

const route = useRoute()
const router = useRouter()
const text = ref((route.params.ch as string) || '学习')
const chars = ref<string[]>([])
const idx = ref(0)
const info = ref<Word | null>(null)
const status = ref('')
const target = ref<HTMLDivElement>()
let writer: HanziWriter | null = null

const SUGGEST = ['你', '好', '学', '中', '国', '爱', '家', '谢', '朋', '友']

function hanzi(s: string) { return [...s].filter((c) => /\p{Script=Han}/u.test(c)) }

async function draw() {
  await nextTick()
  if (!target.value || !chars.value.length) return
  target.value.innerHTML = ''
  status.value = ''
  // Dữ liệu nét chữ hanzi-writer tải từ CDN jsDelivr theo từng chữ
  writer = HanziWriter.create(target.value, chars.value[idx.value], {
    width: 280, height: 280, padding: 12, showOutline: true, strokeColor: '#1f2328', radicalColor: '#b8322a',
    outlineColor: '#ece5da', drawingColor: '#b8322a', highlightColor: '#2f7d5b', strokeAnimationSpeed: 1.2, delayBetweenStrokes: 180,
    onLoadCharDataError: () => { status.value = 'Không tải được dữ liệu nét chữ (cần mạng).' },
  })
}
async function load() {
  chars.value = hanzi(text.value)
  idx.value = 0
  info.value = null
  if (!chars.value.length) return
  router.replace(`/write/${chars.value.join('')}`)
  const { data } = await http.get('/dict', { params: { q: chars.value.join(''), pageSize: 1 } })
  info.value = data.items[0]?.word.hanzi === chars.value.join('') ? data.items[0].word : null
  draw()
}
function animate() { writer?.animateCharacter() }
function quiz() {
  status.value = 'Viết từng nét vào khung…'
  writer?.quiz({
    onMistake: (s) => { status.value = `Nét ${s.strokeNum + 1} chưa đúng, thử lại (sai ${s.totalMistakes} lần)` },
    onComplete: (s) => { status.value = s.totalMistakes ? `Xong! Sai ${s.totalMistakes} nét.` : 'Hoàn hảo, không sai nét nào!'; speak(chars.value[idx.value]) },
  })
}
watch(idx, draw)
onMounted(load)
</script>

<template>
  <section>
    <h1>Tập viết</h1>
    <p class="muted">Xem thứ tự nét rồi tự viết bằng chuột hoặc ngón tay. Nhập một chữ hay một từ.</p>
    <form class="row" @submit.prevent="load">
      <input v-model="text" class="hz" style="font-size: 20px; width: 200px" />
      <button class="btn primary">Viết</button>
      <span class="muted small">Gợi ý:</span>
      <button v-for="s in SUGGEST" :key="s" type="button" class="btn small hz" @click="text = s; load()">{{ s }}</button>
    </form>
    <div v-if="chars.length" class="write">
      <div class="card pad">
        <div v-if="chars.length > 1" class="row pick">
          <button v-for="(c, k) in chars" :key="k" class="btn small hz" :class="{ primary: k === idx }" @click="idx = k">{{ c }}</button>
        </div>
        <div ref="target" class="target" />
        <div class="row center">
          <button class="btn" @click="animate">▶ Xem nét</button>
          <button class="btn primary" @click="quiz">✍ Tự viết</button>
          <button class="icon-btn" @click="speak(chars[idx])">🔊</button>
        </div>
        <p class="muted small center-text">{{ status }}</p>
      </div>
      <div v-if="info" class="card">
        <div class="hz" style="font-size: 40px">{{ info.hanzi }}</div>
        <div class="py">{{ info.pinyin }}</div>
        <div class="muted">Hán Việt: {{ info.hanViet }}</div>
        <p><b>{{ info.meaning }}</b></p>
        <RouterLink :to="`/lesson/${info.lessonId}`" class="btn small">Xem trong bài học</RouterLink>
      </div>
    </div>
  </section>
</template>

<style scoped>
.write { display: grid; grid-template-columns: auto 1fr; gap: 16px; margin-top: 16px; align-items: start; }
.pad { display: grid; justify-items: center; gap: 10px; }
.target { width: 280px; height: 280px; background:
  linear-gradient(#f1ebe1, #f1ebe1) center / 100% 1px no-repeat, linear-gradient(#f1ebe1, #f1ebe1) center / 1px 100% no-repeat, #fffdf9;
  border: 1px solid var(--line); border-radius: 12px; }
.center { justify-content: center; } .center-text { text-align: center; min-height: 20px; margin: 0; }
.py { color: var(--seal); font-weight: 600; font-size: 18px; }
.small { font-size: 13px; }
@media (max-width: 820px) { .write { grid-template-columns: 1fr; } }
</style>
