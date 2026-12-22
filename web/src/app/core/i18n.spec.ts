import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { I18n } from './i18n';

describe('I18n', () => {
  it('switches between English and Georgian', () => {
    const i18n = TestBed.inject(I18n);
    i18n.lang.set('en');
    expect(i18n.t('done.title')).toBe('Your menu is live');
    i18n.toggle();
    expect(i18n.lang()).toBe('ka');
    expect(i18n.t('done.title')).toContain('მენიუ');
    expect(document.documentElement.lang).toBe('ka');
  });

  it('fills in values', () => {
    const i18n = TestBed.inject(I18n);
    i18n.lang.set('en');
    expect(i18n.t('publish.open', { n: 3 })).toBe('3 lines still marked');
  });
});
