import { createRouter, createWebHistory } from 'vue-router'
import { useAuth } from '@/stores/auth'
import HomeView from '@/views/HomeView.vue'

declare module 'vue-router' { interface RouteMeta { title?: string; auth?: boolean } }

const router = createRouter({
  history: createWebHistory(),
  scrollBehavior: () => ({ top: 0 }),
  routes: [
    { path: '/', component: HomeView, meta: { title: 'Lộ trình' } },
    { path: '/login', component: () => import('@/views/LoginView.vue'), meta: { title: 'Đăng nhập' } },
    { path: '/level/:n', component: () => import('@/views/LevelView.vue'), meta: { title: 'Cấp độ' } },
    { path: '/lesson/:id', component: () => import('@/views/LessonView.vue'), meta: { title: 'Bài học' } },
    { path: '/intro', component: () => import('@/views/IntroView.vue'), meta: { title: 'Nhập môn & pinyin' } },
    { path: '/review', component: () => import('@/views/ReviewView.vue'), meta: { title: 'Ôn tập', auth: true } },
    { path: '/practice', component: () => import('@/views/PracticeView.vue'), meta: { title: 'Luyện tập' } },
    { path: '/dict', component: () => import('@/views/DictView.vue'), meta: { title: 'Tra từ' } },
    { path: '/write/:ch?', component: () => import('@/views/WriteView.vue'), meta: { title: 'Tập viết' } },
    { path: '/:pathMatch(.*)*', redirect: '/' }
  ]
})

router.beforeEach((to) => {
  if (to.meta.auth && !useAuth().loggedIn) return { path: '/login', query: { next: to.fullPath } }
  document.title = `${to.meta.title ?? ''} · Hán Lộ`
})

export default router
