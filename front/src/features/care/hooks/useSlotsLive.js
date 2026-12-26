import { useEffect, useRef } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { QUERY_KEYS } from '@/core/api/queryKeys';
import { createQueueHubConnection, QUEUE_CHANGED_EVENT } from '@/core/api/queueHub';

/**
 * اشتراک زنده در دسترس‌پذیری/اسلات یک پزشک. وقتی بک‌اند رویداد `queueChanged`
 * (مثلاً به‌خاطر رزرو/لغو/تغییرزمان/انقضای hold همان پزشک) می‌فرستد، کوئری‌های
 * اسلات آن پزشک باطل می‌شوند تا بیمارِ در حال رزرو، بلافاصله اسلات‌های تازه ببیند.
 *
 * fail-safe: اگر WebSocket در دسترس نباشد، همان refetchInterval (polling) کار می‌کند.
 */
export function useSlotsLive(doctorId) {
  const queryClient = useQueryClient();
  const activeId = useRef(doctorId);
  const connRef = useRef(null);
  const joinedRef = useRef(null);

  useEffect(() => {
    activeId.current = doctorId;
  }, [doctorId]);

  const invalidateSlots = (id) => {
    if (!id) return;
    // باطل‌کردن بر اساس پیشوند → همهٔ تاریخ‌های همان پزشک (بیمار + پرسنل).
    queryClient.invalidateQueries({ queryKey: [...QUERY_KEYS.public.availability(id).slice(0, 3)] });
    queryClient.invalidateQueries({ queryKey: [...QUERY_KEYS.care.slots(id).slice(0, 3)] });
  };

  useEffect(() => {
    if (!doctorId) return undefined;

    const conn = createQueueHubConnection();
    connRef.current = conn;

    conn.on(QUEUE_CHANGED_EVENT, (payload) => invalidateSlots(payload?.doctorId || activeId.current));

    let cancelled = false;
    conn
      .start()
      .then(() => {
        if (!cancelled) {
          conn.invoke('JoinDoctorAsync', activeId.current).catch(() => {});
          joinedRef.current = activeId.current;
        }
      })
      .catch(() => {
        /* اتصال ناموفق → polling کافی است */
      });

    return () => {
      cancelled = true;
      conn.off(QUEUE_CHANGED_EVENT);
      conn.stop().catch(() => {});
      connRef.current = null;
      joinedRef.current = null;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [doctorId]);
}
