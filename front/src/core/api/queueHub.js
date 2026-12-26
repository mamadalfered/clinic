import * as signalR from '@microsoft/signalr';
import { tokenStorage } from '@/core/storage';

/**
 * مسیر hub صف — باید با `QueueHub.Route` در بک‌اند یکسان باشد.
 * رویداد: `queueChanged` با payload `{ doctorId, reason }`.
 */
export const QUEUE_HUB_URL = '/hubs/queue';
export const QUEUE_CHANGED_EVENT = 'queueChanged';

/**
 * یک اتصال SignalR به hub صف می‌سازد (با توکن JWT به‌صورت query).
 * اتصال فقط ساخته می‌شود؛ فراخوان `start()` به عهدهٔ مصرف‌کننده است تا
 * خطاهای شبکه را fail-safe مدیریت کند (صف با polling هم کار می‌کند).
 */
export function createQueueHubConnection() {
  return new signalR.HubConnectionBuilder()
    .withUrl(QUEUE_HUB_URL, {
      accessTokenFactory: () => tokenStorage.getAccess() || '',
    })
    .withAutomaticReconnect([0, 2000, 5000, 10000])
    .configureLogging(signalR.LogLevel.Warning)
    .build();
}
