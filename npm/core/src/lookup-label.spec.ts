import { lookupLabel } from './lookup-label.js';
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
