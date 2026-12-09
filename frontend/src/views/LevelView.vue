<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { RouterLink, useRoute } from 'vue-router'
import { http, errorText } from '@/api/http'
import type { Level, LessonSummary } from '@/api/types'

const route = useRoute()
const level = ref<Level | null>(null)
const lessons = ref<LessonSummary[]>([])
const error = ref('')
onMounted(async () => {
  try {
    const { data } = await http.get(`/levels/${route.params.n}`)
    level.value = data.level; lessons.value = data.lessons
  } catch (e) { error.value = errorText(e) }
})
</script>

<template>
  <p v-if="error" class="err">{{ error }}</p>
  <section v-else-if="level">
    <RouterLink to="/" class="muted">← Lộ trình</RouterLink>
    <div class="row head">
      <span class="hz lv">{{ level.hanzi }}</span>
      <div>
        <h1>{{ level.name }}</h1>
        <p class="muted">{{ level.summary }}<template v-if="level.words"> · {{ level.words.toLocaleString('vi-VN') }} từ, {{ level.grammar }} điểm ngữ pháp</template><template v-if="level.source"> · theo {{ level.source }}</template></p>
      </div>
    </div>
    <div class="row"><span class="tag jade">{{ level.doneCount }}/{{ level.lessonCount }} bài đã xong</span>
      <RouterLink :to="`/practice?level=${level.number}`" class="btn small">Luyện tập cả cấp</RouterLink></div>

    <ol class="list">
      <li v-for="l in lessons" :key="l.id">
        <RouterLink :to="`/lesson/${l.id}`" class="card item">
          <span class="no num">{{ l.no }}</span>
          <div class="body">
            <b>{{ l.title }}</b> <span class="hz muted">{{ l.zh }}</span>
            <div class="muted small">{{ l.tag }}</div>
          </div>
          <div class="meta">
            <div class="dots"><i v-for="k in 5" :key="k" :class="{ on: k <= l.partsDone }" /></div>
            <span class="muted small">{{ l.wordCount }} từ<template v-if="l.score != null"> · {{ l.score }}%</template></span>
          </div>
        </RouterLink>
      </li>
    </ol>
  </section>
</template>

<style scoped>
.head { margin: 10px 0 12px; align-items: flex-start; }
.lv { font-size: 44px; color: var(--seal); line-height: 1; }
.list { list-style: none; padding: 0; display: grid; gap: 10px; margin-top: 18px; }
.item { display: flex; gap: 14px; align-items: center; text-decoration: none; padding: 14px 18px; }
.item:hover { border-color: #d8cfc1; }
.no { width: 34px; height: 34px; border-radius: 50%; background: #f3eee6; display: grid; place-items: center; font-weight: 600; flex: none; }
.body { flex: 1; min-width: 0; }
.meta { display: grid; justify-items: end; gap: 4px; }
.small { font-size: 13px; }
</style>
