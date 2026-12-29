import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Api, ApiError, Usage } from '../core/api';
import { I18n } from '../core/i18n';
import { Select } from '../shared/select';
import { LineJourney } from './line-journey';

@Component({
  selector: 'app-home',
  imports: [RouterLink, LineJourney, Select],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="wrap hero">
      <div class="say">
        <h1>{{ i18n.t('home.title') }}</h1>
        <p class="lede">{{ i18n.t('home.lede') }}</p>
        <ul class="samples">
          <li><a href="m/sample-cafe">{{ i18n.t('home.sample1') }}</a></li>
          <li><a routerLink="/sample">{{ i18n.t('home.sample2') }}</a></li>
        </ul>
      </div>

      <div class="pad">
        @if (usage()?.limitReached) {
          <p class="closed" role="status">{{ i18n.t('home.limit') }}</p>
        } @else {
          <form (submit)="submit($event)" novalidate>
            <div class="drop" [class.over]="over()" [class.wrong]="error()" (dragover)="over.set(true)" (dragleave)="over.set(false)" (drop)="over.set(false)">
              <label for="file">{{ i18n.t('home.file') }}</label>
              <span class="pick" aria-hidden="true">
                @if (files().length) { @for (f of files(); track f.name) { <span class="file">{{ f.name }}</span> } } @else { {{ i18n.t('home.choose') }} }
              </span>
              <span id="file-hint" class="hint">{{ i18n.t('home.fileHint') }}</span>
              <input id="file" type="file" accept="application/pdf,image/jpeg,image/png,image/webp" multiple (change)="pick($event)" [attr.aria-describedby]="error() ? 'file-error file-hint' : 'file-hint'" [attr.aria-invalid]="error() ? 'true' : null">
            </div>
            @if (error()) { <p id="file-error" class="error" role="alert">{{ error() }}</p> }
            <app-select [label]="i18n.t('home.language')" [options]="languages()" [value]="language()" (chosen)="language.set($event)" />
            <button class="button" type="submit" [disabled]="busy()">{{ busy() ? i18n.t('home.sending') : i18n.t('home.submit') }}</button>
            <p class="small">{{ i18n.t('home.privacy') }}</p>
          </form>
        }
      </div>
    </section>

    <section class="wrap journey" [attr.aria-label]="i18n.t('nav.how')"><app-line-journey /></section>
  `,
  styles: `
    .hero { display: grid; grid-template-columns: minmax(0, 1.15fr) minmax(0, 0.85fr); gap: clamp(2rem, 6vw, 6rem); align-items: center; padding-block: clamp(1.5rem, 5vw, 4rem) clamp(4rem, 8vw, 6.5rem); }
    .say { display: grid; gap: 1.5rem; }
    h1 { font-size: clamp(3.1rem, 7.6vw, 6.4rem); line-height: 0.94; }
    :host-context(html[lang='ka']) h1 { font-size: clamp(2.3rem, 4.8vw, 4.2rem); line-height: 1.14; }
    .lede { font-size: 1.2rem; max-width: 34rem; }
    .samples { list-style: none; margin: 0; padding: 0; display: grid; justify-items: start; }
    .samples a { display: inline-flex; align-items: center; min-height: 2.75rem; font-weight: 650; }
    .pad { position: relative; }
    .pad::before { content: ""; position: absolute; inset: 0; background: var(--m-paper); box-shadow: var(--m-shadow); transform: rotate(-3deg); transform-origin: 100% 0; }
    form, .closed { position: relative; background: var(--m-copy); box-shadow: var(--m-shadow); padding: 2.6rem clamp(1.25rem, 3vw, 2.25rem) 2rem; display: grid; gap: 1.15rem; }
    form::before, .closed::before { content: ""; position: absolute; inset: 0.75rem 1rem auto; height: 6px; background: radial-gradient(circle at 3px 3px, var(--m-table) 2.6px, transparent 3px) 0 0 / 14px 6px repeat-x; }
    .closed { font-size: 1.35rem; font-weight: 650; min-height: 16rem; align-content: center; }
    .drop { position: relative; display: grid; gap: 0.35rem; align-content: center; justify-items: center; text-align: center; min-height: 11.5rem; padding: 1rem; background: rgb(255 255 255 / 0.55); border: 2px dashed var(--m-ink); border-radius: 6px; transition: background-color 140ms ease; }
    .drop.over, .drop:hover { background: #fff; }
    .drop.wrong { border-color: var(--m-pencil); }
    .drop:focus-within { outline: 3px solid var(--m-focus); outline-offset: 2px; }
    .drop label { font-weight: 650; }
    .drop input { position: absolute; inset: 0; width: 100%; height: 100%; opacity: 0; cursor: pointer; }
    .pick { display: grid; font-size: 1.6rem; font-weight: 700; font-stretch: 78%; line-height: 1.15; max-width: 100%; }
    .file { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; font-size: 1.2rem; }
    .drop .hint, .small { color: var(--m-ink); }
    .small { font-size: 0.925rem; }
    .button { min-height: 3.4rem; font-size: 1.1rem; }
    @media (max-width: 56rem) { .hero { grid-template-columns: minmax(0, 1fr); } .pad::before { transform: rotate(-1.6deg); } .samples { order: 1; } }
  `,
})
export class HomePage {
  protected readonly i18n = inject(I18n);
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  protected readonly usage = signal<Usage | null>(null);
  protected readonly files = signal<File[]>([]);
  protected readonly language = signal(this.i18n.lang() === 'ka' ? 'ka' : 'en');
  protected readonly languages = computed(() => [{ value: 'ka', label: this.i18n.t('lang.ka') }, { value: 'en', label: this.i18n.t('lang.en') }, { value: 'ru', label: this.i18n.t('lang.ru') }]);
  protected readonly over = signal(false);
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  constructor() {
    void this.api.call<Usage>('GET', 'api/usage').then((u) => this.usage.set(u)).catch(() => undefined);
  }

  pick(event: Event): void {
    this.files.set(Array.from((event.target as HTMLInputElement).files ?? []));
    this.error.set('');
  }

  async submit(event: Event): Promise<void> {
    event.preventDefault();
    const files = this.files();
    if (files.length === 0) {
      this.error.set(this.i18n.t('home.none'));
      document.getElementById('file')?.focus();
      return;
    }
    const body = new FormData();
    files.forEach((f) => body.append('files', f, f.name));
    body.append('language', this.language());
    this.busy.set(true);
    try {
      const result = await this.api.call<{ id: string; editToken: string }>('POST', 'api/menus', body);
      await this.router.navigate(['/edit', result.id], { fragment: result.editToken });
    } catch (error) {
      this.error.set(error instanceof ApiError && error.message ? error.message : this.i18n.t('error.generic'));
      if (error instanceof ApiError && error.code === 'limit_reached') this.usage.set({ extractions: 0, extractionLimit: 0, limitReached: true });
    } finally {
      this.busy.set(false);
    }
  }
}
