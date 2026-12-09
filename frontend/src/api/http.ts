import axios, { AxiosError } from 'axios'

export const http = axios.create({ baseURL: '/api', timeout: 20000 })

http.interceptors.request.use((c) => {
  const t = localStorage.getItem('hanlo-token')
  if (t) c.headers.Authorization = `Bearer ${t}`
  return c
})
http.interceptors.response.use(
  (r) => r,
  (e: AxiosError) => {
    // Token hết hạn: xoá phiên, giữ người dùng ở trang hiện tại (nội dung bài vẫn xem được khi chưa đăng nhập)
    if (e.response?.status === 401 && !e.config?.url?.includes('/auth/')) {
      localStorage.removeItem('hanlo-token')
      localStorage.removeItem('hanlo-user')
      window.dispatchEvent(new Event('hanlo-logout'))
    }
    return Promise.reject(e)
  }
)

export function errorText(e: unknown) {
  const err = e as AxiosError<{ detail?: string; title?: string }>
  return err.response?.data?.detail || err.response?.data?.title || err.message || 'Có lỗi xảy ra'
}
