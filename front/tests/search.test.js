import { describe, it, expect } from 'vitest';
import { matchesQuery, filterByQuery, normalizeText } from '../src/core/utils/search';

describe('search helpers', () => {
  it('empty query matches everything', () => {
    expect(matchesQuery({ name: 'علی' }, ['name'], '')).toBe(true);
    expect(matchesQuery(null, ['name'], '')).toBe(true);
  });

  it('is case and space insensitive across multiple fields', () => {
    const row = { fullName: 'Sara  Mohammadi', specialty: 'Dentistry' };
    expect(matchesQuery(row, ['fullName', 'specialty'], '  sara  ')).toBe(true);
    expect(matchesQuery(row, ['fullName', 'specialty'], 'DENTISTRY')).toBe(true);
    expect(matchesQuery(row, ['fullName', 'specialty'], 'cardio')).toBe(false);
  });

  it('handles missing fields and nulls without throwing', () => {
    expect(matchesQuery({ a: null }, ['a', 'b'], 'x')).toBe(false);
    expect(matchesQuery({}, ['a'], 'x')).toBe(false);
  });

  it('filterByQuery returns only matches', () => {
    const rows = [{ n: 'a' }, { n: 'b' }, { n: 'ab' }];
    expect(filterByQuery(rows, ['n'], 'a')).toHaveLength(2);
    expect(filterByQuery(rows, ['n'], '')).toHaveLength(3);
  });

  it('normalizeText trims and lowercases', () => {
    expect(normalizeText('  Foo ')).toBe('foo');
    expect(normalizeText(undefined)).toBe('');
  });
});
