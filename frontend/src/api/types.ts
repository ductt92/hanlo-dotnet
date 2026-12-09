export interface User { id: number; email: string; displayName: string; dailyGoal: number; introDone: boolean }
export interface Level {
  number: number; hanzi: string; name: string; summary: string; stage: string
  words?: number; grammar?: number; characters?: number; source?: string; lessonCount: number; doneCount: number
}
export interface LessonSummary { id: string; level: number; no: number; title: string; zh: string; tag: string; wordCount: number; grammarCount: number; partsDone: number; score?: number }
export interface Word { id: number; lessonId: string; level: number; hanzi: string; pinyin: string; hanViet: string; meaning: string; example: string; examplePinyin: string; exampleMeaning: string }
export interface Sentence { zh: string; py: string; vi: string }
export interface Grammar { title: string; formula: string[]; keyIndex?: number; note: string; examples: Sentence[] }
export interface DialogLine { speaker: string; zh: string; py: string; vi: string }
export interface Dialog { title: string; lines: DialogLine[] }
export interface Lesson {
  id: string; level: number; no: number; title: string; zh: string; goals: string[]
  lecture: { intro: string; tips: string[]; outro: string }
  words: Word[]; grammar: Grammar[]; dialogs: Dialog[]; prevId?: string; nextId?: string
  progress?: { parts: boolean[]; score?: number; cardsAdded: number }
}
export interface Question { type: 'meaning' | 'hanzi' | 'pinyin' | 'listen'; wordId: number; hanzi: string; pinyin: string; meaning: string; options: string[]; answer: number }
export interface ReviewItem { word: Word; lessonTitle: string; reps: number; lapses: number; interval: number; previewSeconds: number[] }
export interface Summary {
  user: User; today: number; goal: number; streak: number; dueCards: number; totalCards: number
  answers: number; accuracy: number; lessonsDone: number; nextLesson?: { id: string; level: number; no: number; title: string; zh: string }
}

export const PARTS = ['Bài giảng', 'Từ mới', 'Ngữ pháp', 'Hội thoại', 'Luyện tập']

export function fmtWait(sec: number) {
  const m = Math.round(sec / 60)
  if (m < 60) return m <= 1 ? '< 1 phút' : `${m} phút`
  const d = sec / 86400
  if (d < 1) return `${Math.round(m / 60)} giờ`
  if (d < 30) return `${Math.round(d)} ngày`
  return `${Math.round(d / 30)} tháng`
}
