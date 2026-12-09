<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { http } from '@/api/http'
import { speak } from '@/lib/speech'
import { useAuth } from '@/stores/auth'

// Nội dung Nhập môn giữ như bản React (src/core/data.js)
const TONES = [
  { t: 1, name: 'Thanh 1', how: 'Cao, đều, kéo dài', pts: '4,6 68,6', ex: '妈', py: 'mā' },
  { t: 2, name: 'Thanh 2', how: 'Đi lên, giống dấu sắc', pts: '4,24 68,6', ex: '麻', py: 'má' },
  { t: 3, name: 'Thanh 3', how: 'Xuống thấp rồi lên', pts: '4,30 30,42 68,14', ex: '马', py: 'mǎ' },
  { t: 4, name: 'Thanh 4', how: 'Rơi mạnh từ cao xuống', pts: '4,6 68,42', ex: '骂', py: 'mà' },
  { t: 5, name: 'Thanh nhẹ', how: 'Ngắn, nhẹ, không dấu', pts: '', ex: '吗', py: 'ma' },
]
const INITIALS: { g: string; note: string; k: [string, string][] }[] = [
  { g: 'Âm môi', note: 'b gần “p” tiếng Việt, không bật hơi; p bật hơi mạnh.', k: [['b', '八'], ['p', '爬'], ['m', '妈'], ['f', '发']] },
  { g: 'Đầu lưỡi giữa', note: 'd gần “t”, t bật hơi như “th”.', k: [['d', '大'], ['t', '他'], ['n', '你'], ['l', '拉']] },
  { g: 'Gốc lưỡi', note: 'g gần “c”, k bật hơi như “kh” nhẹ, h xát từ cuống họng.', k: [['g', '哥'], ['k', '课'], ['h', '喝']] },
  { g: 'Mặt lưỡi', note: 'j gần “ch”, q là “ch” bật hơi, x gần “x” mềm. Chỉ đi với i, ü.', k: [['j', '鸡'], ['q', '七'], ['x', '西']] },
  { g: 'Uốn lưỡi', note: 'Cong đầu lưỡi lên: zh gần “tr”, ch là “tr” bật hơi, sh là “s” uốn lưỡi.', k: [['zh', '知'], ['ch', '吃'], ['sh', '是'], ['r', '日']] },
  { g: 'Đầu lưỡi trước', note: 'Lưỡi thẳng: z như “ch” nhẹ, c bật hơi “ts”, s gần “x”.', k: [['z', '字'], ['c', '次'], ['s', '四']] },
]
const STROKES = [['一', '横', 'héng', 'Ngang', 'Kéo từ trái sang phải'], ['丨', '竖', 'shù', 'Sổ', 'Kéo từ trên xuống'], ['丿', '撇', 'piě', 'Phẩy', 'Cong xuống bên trái'], ['丶', '点', 'diǎn', 'Chấm', 'Chấm ngắn xuống phải'], ['㇏', '捺', 'nà', 'Mác', 'Kéo xuống bên phải, đuôi loe'], ['㇀', '提', 'tí', 'Hất', 'Hất lên bên phải'], ['𠃍', '折', 'zhé', 'Gập', 'Đổi hướng giữa nét'], ['亅', '钩', 'gōu', 'Móc', 'Móc ở cuối nét']]

const auth = useAuth()
const table = ref<Record<string, [string, string, string]>>({})
const filter = ref('')
onMounted(async () => { table.value = (await http.get('/pinyin')).data })
const syllables = computed(() => Object.entries(table.value).filter(([k]) => k.startsWith(filter.value.trim().toLowerCase())))
async function finish() { await http.post('/me/intro-done'); auth.refresh() }
</script>

<template>
  <section>
    <p class="eyebrow">Cấp 0</p>
    <h1>Nhập môn: pinyin, thanh điệu, nét chữ</h1>
    <p class="muted">Bấm vào chữ để nghe. Pinyin là cách ghi âm tiếng Trung bằng chữ Latinh: mỗi âm tiết gồm thanh mẫu (phụ âm đầu), vận mẫu (phần vần) và thanh điệu.</p>

    <h2>4 thanh điệu và thanh nhẹ</h2>
    <div class="grid">
      <button v-for="t in TONES" :key="t.t" class="card tone" @click="speak(t.ex)">
        <svg viewBox="0 0 72 48" class="curve"><line x1="4" y1="6" x2="68" y2="6" class="guide" /><line x1="4" y1="42" x2="68" y2="42" class="guide" />
          <polyline v-if="t.pts" :points="t.pts" /><circle v-else cx="36" cy="30" r="4" /></svg>
        <b>{{ t.name }}</b><span class="hz big">{{ t.ex }}</span><span class="py">{{ t.py }}</span><span class="muted small">{{ t.how }}</span>
      </button>
    </div>

    <h2>Thanh mẫu</h2>
    <div class="stack">
      <div v-for="g in INITIALS" :key="g.g" class="card">
        <div class="row"><b>{{ g.g }}</b><span class="muted small">{{ g.note }}</span></div>
        <div class="row keys"><button v-for="[p, h] in g.k" :key="p" class="key" @click="speak(h)"><b>{{ p }}</b><span class="hz">{{ h }}</span></button></div>
      </div>
    </div>

    <h2>Bảng âm tiết</h2>
    <div class="row"><input v-model="filter" placeholder="Lọc theo âm tiết, ví dụ: zh, ma" style="width: 260px" /><span class="muted small">{{ syllables.length }} âm tiết</span></div>
    <div class="sylls">
      <button v-for="[k, v] in syllables" :key="k" class="syl" :title="v[2]" @click="speak(v[0])"><b>{{ k }}</b><span class="hz">{{ v[0] }}</span><small>{{ v[1] }}</small></button>
    </div>

    <h2>8 nét cơ bản</h2>
    <div class="grid">
      <div v-for="s in STROKES" :key="s[0]" class="card stroke"><span class="hz big">{{ s[0] }}</span><div><b>{{ s[3] }}</b> <span class="hz">{{ s[1] }}</span> <span class="muted">{{ s[2] }}</span><div class="muted small">{{ s[4] }}</div></div></div>
    </div>

    <div class="row" style="margin-top: 26px">
      <button v-if="auth.loggedIn" class="btn primary" :disabled="auth.user?.introDone" @click="finish">{{ auth.user?.introDone ? 'Đã xong Nhập môn' : 'Hoàn thành Nhập môn' }}</button>
      <RouterLink to="/level/1" class="btn">Sang Cấp 1 →</RouterLink>
    </div>
  </section>
</template>

<style scoped>
.tone { display: grid; justify-items: center; gap: 2px; cursor: pointer; font: inherit; }
.curve { width: 90px; height: 54px; } .curve polyline { fill: none; stroke: var(--seal); stroke-width: 4; stroke-linecap: round; stroke-linejoin: round; }
.curve circle { fill: var(--seal); } .guide { stroke: #eee5d8; stroke-dasharray: 3 3; }
.big { font-size: 36px; line-height: 1.2; } .py { color: var(--seal); font-weight: 600; }
.stack { display: grid; gap: 10px; } .keys { margin-top: 8px; }
.key { border: 1px solid var(--line); background: #faf7f2; border-radius: 10px; padding: 6px 14px; cursor: pointer; display: flex; gap: 8px; align-items: center; font: inherit; }
.key .hz { font-size: 20px; }
.sylls { display: grid; grid-template-columns: repeat(auto-fill, minmax(84px, 1fr)); gap: 8px; margin-top: 12px; max-height: 420px; overflow: auto; padding: 2px; }
.syl { border: 1px solid var(--line); background: #fff; border-radius: 10px; padding: 6px; display: grid; justify-items: center; cursor: pointer; font: inherit; }
.syl:hover { border-color: var(--seal); } .syl .hz { font-size: 20px; } .syl small { color: var(--muted); }
.stroke { display: flex; gap: 14px; align-items: center; }
.small { font-size: 13px; }
</style>
