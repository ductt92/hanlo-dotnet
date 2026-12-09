<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { RouterLink } from 'vue-router'
import { http } from '@/api/http'
import type { Level } from '@/api/types'
import { useAuth } from '@/stores/auth'

const auth = useAuth()
const levels = ref<Level[]>([])
onMounted(async () => { levels.value = (await http.get<Level[]>('/levels')).data; auth.refresh() })

const stages = computed(() => ['Sơ cấp', 'Trung cấp', 'Cao cấp'].map((s) => ({ name: s, levels: levels.value.filter((l) => l.stage === s) })))
const hello = computed(() => { const h = new Date().getHours(); return h < 11 ? 'Chào buổi sáng' : h < 18 ? 'Chào buổi chiều' : 'Chào buổi tối' })
</script>

<template>
  <section>
    <p class="eyebrow">{{ hello }}{{ auth.user ? ', ' + auth.user.displayName : '' }}</p>
    <h1>Lộ trình tiếng Trung theo HSK 3.0</h1>
    <p class="muted">340 bài từ Nhập môn đến Cấp 7–9: từ mới, ngữ pháp, hội thoại, luyện tập và ôn tập ngắt quãng.</p>

    <div class="hero grid">
      <RouterLink v-if="auth.summary?.nextLesson" :to="`/lesson/${auth.summary.nextLesson.id}`" class="card next">
        <span class="eyebrow">Học tiếp</span>
        <div class="hz zh">{{ auth.summary.nextLesson.zh }}</div>
        <b>Cấp {{ auth.summary.nextLesson.level }} · Bài {{ auth.summary.nextLesson.no }}: {{ auth.summary.nextLesson.title }}</b>
      </RouterLink>
      <RouterLink v-else-if="!auth.loggedIn" to="/intro" class="card next">
        <span class="eyebrow">Bắt đầu</span>
        <div class="hz zh">你好</div>
        <b>Nhập môn: pinyin và 4 thanh điệu</b>
      </RouterLink>
      <RouterLink to="/review" class="card stat">
        <span class="eyebrow">Ôn tập hôm nay</span>
        <div class="big num">{{ auth.summary?.dueCards ?? 0 }}</div>
        <span class="muted">thẻ đến hạn · tổng {{ auth.summary?.totalCards ?? 0 }} thẻ</span>
      </RouterLink>
      <div v-if="auth.summary" class="card stat">
        <span class="eyebrow">Thành tích</span>
        <div class="big num">{{ auth.summary.lessonsDone }}</div>
        <span class="muted">bài đã xong · đúng {{ auth.summary.accuracy }}% · 🔥 {{ auth.summary.streak }} ngày</span>
      </div>
    </div>

    <template v-for="s in stages" :key="s.name">
      <h2>{{ s.name }}</h2>
      <div class="grid">
        <RouterLink v-for="l in s.levels" :key="l.number" :to="l.number === 0 ? '/intro' : `/level/${l.number}`" class="card level">
          <div class="row">
            <span class="hz lv">{{ l.hanzi }}</span>
            <span class="spacer" />
            <span v-if="l.number > 0" class="tag" :class="{ jade: l.doneCount === l.lessonCount && l.lessonCount > 0 }">{{ l.doneCount }}/{{ l.lessonCount }} bài</span>
            <span v-else-if="auth.user?.introDone" class="tag jade">Đã xong</span>
          </div>
          <h3>{{ l.name }}</h3>
          <p class="muted">{{ l.summary }}</p>
          <div v-if="l.words" class="muted small">{{ l.words.toLocaleString('vi-VN') }} từ · {{ l.grammar }} điểm ngữ pháp</div>
          <div v-if="l.lessonCount" class="bar"><i :style="{ width: (l.doneCount / l.lessonCount) * 100 + '%' }" /></div>
        </RouterLink>
      </div>
    </template>
  </section>
</template>

<style scoped>
.hero { margin-top: 22px; }
.card { text-decoration: none; display: grid; gap: 6px; transition: .15s; }
a.card:hover { border-color: #d8cfc1; transform: translateY(-1px); }
.next { background: linear-gradient(135deg, #fff, #fbf1ef); border-color: #efd5d1; }
.zh { font-size: 26px; color: var(--seal); }
.big { font-size: 34px; font-weight: 700; line-height: 1.1; }
.lv { font-size: 28px; color: var(--seal); }
.level p { margin: 0; font-size: 14px; }
.small { font-size: 13px; }
</style>
