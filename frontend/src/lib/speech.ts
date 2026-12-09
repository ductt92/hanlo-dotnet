// Đọc bằng giọng có sẵn của trình duyệt (bản React dùng file mp3 tạo sẵn; bản này không kèm 1,2 GB audio)
let zh: SpeechSynthesisVoice | undefined
let vi: SpeechSynthesisVoice | undefined
function pick() {
  const vs = speechSynthesis.getVoices()
  zh = vs.find((v) => /zh[-_]CN/i.test(v.lang)) || vs.find((v) => v.lang.startsWith('zh'))
  vi = vs.find((v) => v.lang.startsWith('vi'))
}
if ('speechSynthesis' in window) { pick(); speechSynthesis.onvoiceschanged = pick }

export const canSpeak = 'speechSynthesis' in window

export function speak(text: string, lang: 'zh' | 'vi' = 'zh', rate = 0.85) {
  if (!canSpeak || !text) return
  speechSynthesis.cancel()
  const u = new SpeechSynthesisUtterance(text.replace(/\|/g, ''))
  u.lang = lang === 'zh' ? 'zh-CN' : 'vi-VN'
  const v = lang === 'zh' ? zh : vi
  if (v) u.voice = v
  u.rate = rate
  speechSynthesis.speak(u)
}

export const stopSpeaking = () => canSpeak && speechSynthesis.cancel()
