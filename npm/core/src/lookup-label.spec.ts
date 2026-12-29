import { lookupLabel } from './lookup-label.js';
import { isRetiredLookup } from './is-retired-lookup.js';
import { lookupOptions } from './lookup-options.js';

const entries = [
  { value: '1', name: 'Low', label: 'Low' },
  { value: '5', name: 'Normal', label: 'Normal priority' },
];

describe('lookupLabel', () => {
  it('matches by value or by name', () => {
    expect(lookupLabel(entries, 5)).toBe('Normal priority');
    expect(lookupLabel(entries, 'Normal')).toBe('Normal priority');
  });

  it('never shows a blank cell for an unknown value', () => {
    expect(lookupLabel(entries, 99)).toBe('99');
    expect(lookupLabel(entries, 99, 'Unknown')).toBe('Unknown');
    expect(lookupLabel(entries, null)).toBe('');
    expect(lookupLabel(entries, undefined, '-')).toBe('-');
  });
});

describe('lookupOptions', () => {
  it('binds values by default and names on request', () => {
    expect(lookupOptions(entries)).toEqual([
      { value: '1', label: 'Low' },
      { value: '5', label: 'Normal priority' },
    ]);
    expect(lookupOptions(entries, 'name').map((option) => option.value)).toEqual(['Low', 'Normal']);
  });
});

describe('retired entries', () => {
  const withRetired = [
    ...entries,
    { value: '9', name: 'Critical', label: 'Critical', attributes: { retired: 'true' } },
  ];

  it('still give their label but are left out of the options', () => {
    expect(lookupLabel(withRetired, 9)).toBe('Critical');
    expect(lookupOptions(withRetired).map((option) => option.value)).toEqual(['1', '5']);
    expect(lookupOptions(withRetired, 'name').map((option) => option.value)).toEqual(['Low', 'Normal']);
  });

  it('are only the ones marked "true"', () => {
    expect(isRetiredLookup(withRetired[2]!)).toBe(true);
    expect(isRetiredLookup({ value: '2', name: 'Two', label: 'Two', attributes: { retired: 'false' } })).toBe(false);
    expect(isRetiredLookup(entries[0]!)).toBe(false);
  });
});
