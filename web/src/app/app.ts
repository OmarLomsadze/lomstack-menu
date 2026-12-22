import { Component, inject } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { I18n } from './core/i18n';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink],
  template: `
    <a class="skip" href="#main">Skip to content</a>
    <header class="top">
      <div class="wrap bar">
        <a routerLink="/" class="brand">
          <svg viewBox="0 0 32 32" width="28" height="28" aria-hidden="true"><rect width="32" height="32" rx="8" fill="currentColor"/><path d="M9 11h14M9 16h10M9 21h12" stroke="var(--ls-accent)" stroke-width="2.6" stroke-linecap="round"/></svg>
          <span>LomStack <b>Menu</b></span><span class="beta">{{ i18n.t('beta') }}</span>
        </a>
        <nav aria-label="Main">
          <a routerLink="/how-it-works">{{ i18n.t('nav.how') }}</a>
          <a routerLink="/privacy">{{ i18n.t('nav.privacy') }}</a>
          <button type="button" class="lang" (click)="i18n.toggle()" [attr.lang]="i18n.lang() === 'en' ? 'ka' : 'en'">{{ i18n.t('nav.lang') }}</button>
        </nav>
      </div>
    </header>
    <main id="main" tabindex="-1"><router-outlet /></main>
    <footer>
      <div class="wrap foot">
        <p class="label">{{ i18n.t('footer.product') }}</p>
        <p>{{ i18n.t('footer.line') }} <a routerLink="/privacy">{{ i18n.t('nav.privacy') }}</a> · <a routerLink="/terms">{{ i18n.t('footer.terms') }}</a> · <a href="https://github.com/OmarLomsadze/lomstack-menu">AGPL-3.0 source</a> · <a href="https://lomstack.com">lomstack.com</a></p>
      </div>
    </footer>
  `,
  styles: `
    :host { display: grid; grid-template-rows: auto 1fr auto; min-height: 100dvh; }
    .skip { position: absolute; left: 1rem; top: -4rem; background: var(--ls-ink); color: var(--ls-bg); padding: 0.6rem 1rem; border-radius: 8px; z-index: 10; }
    .skip:focus { top: 1rem; }
    main { min-height: calc(100dvh - 4rem); }
    main:focus { outline: none; }
    .top { border-bottom: 1px solid var(--ls-line); }
    .bar { display: flex; align-items: center; justify-content: space-between; min-height: 4rem; gap: 1rem; flex-wrap: wrap; }
    .brand { display: inline-flex; align-items: center; gap: 0.55rem; color: var(--ls-ink); text-decoration: none; font-size: 1.05rem; }
    .brand b { color: var(--ls-accent-text); font-weight: 600; }
    .beta { font-family: var(--ls-font-mono); font-size: 0.68rem; text-transform: uppercase; letter-spacing: 0.08em; border: 1px solid var(--ls-line); border-radius: 999px; padding: 0 0.45rem; color: var(--ls-ink-muted); }
    nav { display: flex; gap: 1.1rem; align-items: center; font-size: 0.95rem; }
    nav a { color: var(--ls-ink); text-decoration: none; padding-block: 0.5rem; }
    nav a:hover { text-decoration: underline; }
    .lang { background: none; border: 1px solid var(--ls-line); border-radius: 999px; padding: 0.25rem 0.8rem; cursor: pointer; }
    footer { border-top: 1px solid var(--ls-line); margin-top: 4rem; font-size: 0.9rem; color: var(--ls-ink-muted); }
    .foot { display: grid; gap: 0.4rem; padding-block: 1.75rem 2.5rem; }
    footer a { color: var(--ls-ink); }
  `,
})
export class App {
  protected readonly i18n = inject(I18n);
}
