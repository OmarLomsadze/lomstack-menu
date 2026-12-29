import { Component, inject } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { I18n } from './core/i18n';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink],
  template: `
    <a class="skip" href="#main" (click)="skip($event)">{{ i18n.t('skip') }}</a>
    <header class="wrap top">
      <a routerLink="/" class="brand">
        <svg viewBox="0 0 32 32" width="34" height="34" aria-hidden="true"><path d="M4 3h17v23H4z" fill="#fff" stroke="currentColor" stroke-width="2.2"/><path d="M11 8h17v21H11z" fill="var(--m-copy)" stroke="currentColor" stroke-width="2.2"/><path d="M15 14h9M15 18.5h9M15 23h5" stroke="currentColor" stroke-width="2.2"/></svg>
        <span>LomStack Menu</span>
      </a>
      <span class="beta">{{ i18n.t('beta') }}</span>
      <nav aria-label="Main">
        <a class="wide" routerLink="/how-it-works">{{ i18n.t('nav.how') }}</a>
        <a class="wide" routerLink="/privacy">{{ i18n.t('nav.privacy') }}</a>
        <button type="button" (click)="i18n.toggle()" [attr.lang]="i18n.lang() === 'en' ? 'ka' : 'en'">{{ i18n.t('nav.lang') }}</button>
      </nav>
    </header>
    <main id="main" tabindex="-1"><router-outlet /></main>
    <footer>
      <div class="wrap foot">
        <p>{{ i18n.t('footer.product') }}. {{ i18n.t('footer.line') }}</p>
        <ul>
          <li><a routerLink="/how-it-works">{{ i18n.t('nav.how') }}</a></li>
          <li><a routerLink="/privacy">{{ i18n.t('nav.privacy') }}</a></li>
          <li><a routerLink="/terms">{{ i18n.t('footer.terms') }}</a></li>
          <li><a href="https://github.com/OmarLomsadze/lomstack-menu">{{ i18n.t('footer.source') }}</a></li>
          <li><a href="https://lomstack.com">lomstack.com</a></li>
        </ul>
      </div>
    </footer>
  `,
  styles: `
    :host { display: grid; grid-template-rows: auto 1fr auto; grid-template-columns: minmax(0, 1fr); min-height: 100dvh; }
    .skip { position: absolute; left: 1rem; top: -6rem; background: var(--m-ink); color: #fff; padding: 0.8rem 1.1rem; border-radius: 6px; z-index: 30; }
    .skip:focus { top: 1rem; }
    main { min-height: calc(100dvh - 4.5rem); }
    main:focus { outline: none; }
    .top { display: flex; align-items: center; min-height: 4.5rem; gap: 0.7rem; }
    .brand { display: inline-flex; align-items: center; gap: 0.6rem; min-height: 2.75rem; text-decoration: none; font-weight: 700; font-stretch: 82%; font-size: 1.3rem; white-space: nowrap; }
    .beta { font-size: 0.85rem; color: var(--m-ink-soft); }
    nav { display: flex; gap: 1.6rem; align-items: center; margin-left: auto; }
    nav a { text-decoration: none; min-height: 2.75rem; display: inline-flex; align-items: center; }
    nav a:hover { text-decoration: underline; }
    nav button { background: none; border: 1.5px solid var(--m-line-strong); border-radius: 6px; min-height: 2.75rem; padding: 0 0.9rem; cursor: pointer; }
    footer { margin-top: 5rem; background: var(--m-ink); color: #fff; }
    .foot { display: grid; gap: 1.25rem; padding-block: 2.5rem; }
    .foot p { max-width: 44rem; }
    ul { list-style: none; margin: 0; padding: 0; display: flex; flex-wrap: wrap; gap: 0 1.75rem; }
    li a { display: inline-flex; align-items: center; min-height: 2.75rem; }
    footer :focus-visible { outline-color: var(--m-copy); }
    @media (max-width: 47rem) { nav .wide { display: none; } }
    @media (max-width: 23.9rem) { .beta { display: none; } }
  `,
})
export class App {
  protected readonly i18n = inject(I18n);

  protected skip(event: Event): void {
    event.preventDefault();
    document.getElementById('main')?.focus();
  }
}
