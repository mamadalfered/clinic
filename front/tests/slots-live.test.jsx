import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { renderHook } from '@testing-library/react';
import { act } from 'react';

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

import { useSlotsLive } from '@/features/care/hooks/useSlotsLive';

describe('useSlotsLive', () => {
  beforeEach(() => {
    capturedHandler = null;
    invalidateQueries.mockClear();
    fakeConn.invoke.mockClear();
    fakeConn.start.mockClear();
  });
  afterEach(() => vi.clearAllMocks());

  it('does nothing when doctorId is empty', () => {
    renderHook(() => useSlotsLive(''));
    expect(fakeConn.start).not.toHaveBeenCalled();
  });

  it('joins the doctor group after connecting', async () => {
    renderHook(() => useSlotsLive('doc-1'));
    await act(async () => { await Promise.resolve(); });
    expect(fakeConn.invoke).toHaveBeenCalledWith('JoinDoctorAsync', 'doc-1');
  });

  it('invalidates both public availability and staff slots on queueChanged', async () => {
    renderHook(() => useSlotsLive('doc-1'));
    await act(async () => { await Promise.resolve(); });
    expect(capturedHandler).toBeTypeOf('function');
    act(() => capturedHandler({ doctorId: 'doc-1', reason: 'appointment' }));
    expect(invalidateQueries).toHaveBeenCalledWith({ queryKey: ['public', 'availability', 'doc-1'] });
    expect(invalidateQueries).toHaveBeenCalledWith({ queryKey: ['care', 'slots', 'doc-1'] });
  });
});
