import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { renderHook } from '@testing-library/react';
import { act } from 'react';

// mock اتصال SignalR — هندلر رویداد را ضبط می‌کنیم تا رفتار هوک را بسنجیم.
let capturedHandler = null;
const fakeConn = {
  state: 'Connected',
  on: vi.fn((event, handler) => {
    if (event === 'queueChanged') capturedHandler = handler;
  }),
  off: vi.fn(),
  start: vi.fn(() => Promise.resolve()),
  stop: vi.fn(() => Promise.resolve()),
  invoke: vi.fn(() => Promise.resolve()),
};

vi.mock('@/core/api/queueHub', () => ({
  createQueueHubConnection: () => fakeConn,
  QUEUE_CHANGED_EVENT: 'queueChanged',
}));

const invalidateQueries = vi.fn();
vi.mock('@tanstack/react-query', () => ({
  useQueryClient: () => ({ invalidateQueries }),
}));

// QUERY_KEYS.care.queue باید مثل هوک کار کند؛ همان ماژول واقعی را نگه می‌داریم.
import { useQueueLive } from '@/features/care/hooks/useQueueLive';
import { QUERY_KEYS } from '@/core/api/queryKeys';

describe('useQueueLive', () => {
  beforeEach(() => {
    capturedHandler = null;
    invalidateQueries.mockClear();
    fakeConn.on.mockClear();
    fakeConn.invoke.mockClear();
    fakeConn.start.mockClear();
  });
  afterEach(() => vi.clearAllMocks());

  it('does nothing when doctorId is empty', () => {
    renderHook(() => useQueueLive(''));
    expect(fakeConn.start).not.toHaveBeenCalled();
  });

  it('joins the doctor group after connecting', async () => {
    const id = 'doctor-123';
    renderHook(() => useQueueLive(id));
    await act(async () => {
      await Promise.resolve();
    });
    expect(fakeConn.invoke).toHaveBeenCalledWith('JoinDoctorAsync', id);
  });

  it('invalidates the queue query when queueChanged fires', async () => {
    const id = 'doctor-123';
    renderHook(() => useQueueLive(id));
    await act(async () => {
      await Promise.resolve();
    });
    expect(capturedHandler).toBeTypeOf('function');
    act(() => capturedHandler({ doctorId: id, reason: 'enqueue' }));
    expect(invalidateQueries).toHaveBeenCalledWith({
      queryKey: QUERY_KEYS.care.queue(id),
    });
  });
});
