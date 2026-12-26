import { useEffect, useRef } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { QUERY_KEYS } from '@/core/api/queryKeys';
import { createQueueHubConnection, QUEUE_CHANGED_EVENT } from '@/core/api/queueHub';

/**
 * اشتراک زنده در صف یک پزشک. وقتی بک‌اند رویداد `queueChanged` را می‌فرستد،
 * کلید کوئری صف باطل (invalidate) می‌شود تا داده بلافاصله تازه شود.
 *
 * fail-safe: اگر اتصال برقرار نشود، صفحه همان‌طور با polling (refetchInterval)
 * به‌روز می‌ماند؛ این هوک فقط تأخیر را از ~۴ ثانیه به ~زودتر کاهش می‌دهد.
 */
export function useQueueLive(doctorId) {
  const queryClient = useQueryClient();
  const activeId = useRef(doctorId);
  const connRef = useRef(null);
  const joinedRef = useRef(null);

  // همیشه آخرین doctorId را نگه دار تا هندلر رویداد از آن استفاده کند.
  useEffect(() => {
    activeId.current = doctorId;
  }, [doctorId]);

  useEffect(() => {
    if (!doctorId) return undefined;

    const conn = createQueueHubConnection();
    connRef.current = conn;

    conn.on(QUEUE_CHANGED_EVENT, (payload) => {
      const id = payload?.doctorId || activeId.current;
      if (id) queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.queue(id) });
    });

    const join = (id) => {
      conn.invoke('JoinDoctorAsync', id).catch(() => {});
      joinedRef.current = id;
    };

    let cancelled = false;
    conn
      .start()
      .then(() => {
        if (!cancelled) join(activeId.current);
      })
      .catch(() => {
        /* اتصال ناموفق → polling به‌عنوان fallback کافی است */
      });

    return () => {
      cancelled = true;
      conn.off(QUEUE_CHANGED_EVENT);
      conn.stop().catch(() => {});
      connRef.current = null;
      joinedRef.current = null;
    };
    // اتصال فقط با تغییر doctorId بازسازی می‌شود (ساده و قابل‌اتکا).
  }, [doctorId, queryClient]);

  // تغییر پزشک در همان اتصال: از گروه قبلی خارج و به گروه جدید بپیوند.
  useEffect(() => {
    const conn = connRef.current;
    if (!conn || conn.state !== 'Connected') return;
    const prev = joinedRef.current;
    if (prev && prev !== doctorId) conn.invoke('LeaveDoctorAsync', prev).catch(() => {});
    if (doctorId && doctorId !== prev) {
      conn.invoke('JoinDoctorAsync', doctorId).catch(() => {});
      joinedRef.current = doctorId;
    }
  }, [doctorId]);
}
