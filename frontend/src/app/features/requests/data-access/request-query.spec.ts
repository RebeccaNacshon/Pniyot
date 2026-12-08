import {
  DEFAULT_QUERY,
  fromQueryParams,
  hasActiveFilters,
  RequestQuery,
  toHttpParams,
  toQueryParams,
} from './request-query';

describe('request query', () => {
  const query: RequestQuery = {
    ...DEFAULT_QUERY,
    search: 'permit',
    status: ['New', 'Waiting'],
    priority: ['High'],
    createdFrom: '2026-01-01',
    createdTo: '2026-01-31',
    sortBy: 'Priority',
    sortDirection: 'Asc',
    page: 3,
    pageSize: 50,
  };

  it('round-trips through the URL without losing anything', () => {
    expect(fromQueryParams(toQueryParams(query))).toEqual(query);
  });

  it('keeps the URL short: defaults are not written', () => {
    expect(toQueryParams(DEFAULT_QUERY)).toEqual({});
  });

  it('falls back to defaults for broken or malicious URL values', () => {
    const parsed = fromQueryParams({
      status: ['New', 'Deleted'],
      sortBy: 'Password',
      sortDirection: 'sideways',
      page: '-4',
      pageSize: '100000',
      createdFrom: '2026-13-99T00:00',
    });

    expect(parsed.status).toEqual(['New']);
    expect(parsed.sortBy).toBe(DEFAULT_QUERY.sortBy);
    expect(parsed.sortDirection).toBe(DEFAULT_QUERY.sortDirection);
    expect(parsed.page).toBe(1);
    expect(parsed.pageSize).toBe(DEFAULT_QUERY.pageSize);
    expect(parsed.createdFrom).toBeNull();
  });

  it('sends multi-value filters as repeated keys and dates as whole local days', () => {
    const params = toHttpParams(query);

    expect(params.getAll('status')).toEqual(['New', 'Waiting']);
    expect(params.get('createdFrom')).toBe(new Date(2026, 0, 1).toISOString());
    expect(params.get('createdTo')).toBe(new Date(2026, 0, 31, 23, 59, 59, 999).toISOString());
    expect(params.has('organizationName')).toBe(false);
  });

  it('knows when a filter is active', () => {
    expect(hasActiveFilters(DEFAULT_QUERY)).toBe(false);
    expect(hasActiveFilters({ ...DEFAULT_QUERY, sortBy: 'Title' })).toBe(false);
    expect(hasActiveFilters({ ...DEFAULT_QUERY, assignedTo: 'Dana' })).toBe(true);
  });
});
