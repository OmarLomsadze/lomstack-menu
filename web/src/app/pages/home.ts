import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Api, ApiError, Usage } from '../core/api';
import { I18n } from '../core/i18n';

@Component({
  selector: 'app-home',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="wrap hero">
      <p class="label">{{ i18n.t('home.eyebrow') }}</p>
      <h1>{{ i18n.t('home.title') }}</h1>
      <p class="lede">{{ i18n.t('home.lede') }}</p>

      @if (usage()?.limitReached) {
        <p class="notice" role="status">{{ i18n.t('home.limit') }}</p>
      } @else {
        <form class="upload" (submit)="submit($event)" novalidate>
          <div class="field">
            <label for="file">{{ i18n.t('home.file') }}</label>
            <input id="file" type="file" accept="application/pdf,image/jpeg,image/png,image/webp" multiple (change)="pick($event)" aria-describedby="file-hint" [attr.aria-invalid]="error() ? 'true' : null">
            <span id="file-hint" class="hint">{{ i18n.t('home.fileHint') }}</span>
          </div>
          <div class="field lang">
            <label for="language">{{ i18n.t('home.language') }}</label>
            <select id="language" [value]="language()" (change)="language.set($any($event.target).value)">
              <option value="ka">{{ i18n.t('lang.ka') }}</option>
              <option value="en">{{ i18n.t('lang.en') }}</option>
              <option value="ru">{{ i18n.t('lang.ru') }}</option>
            </select>
          </div>
          <button class="button" type="submit" [disabled]="busy()">{{ busy() ? i18n.t('home.sending') : i18n.t('home.submit') }}</button>
          @if (error()) { <p class="notice error" role="alert">{{ error() }}</p> }
          <p class="hint">{{ i18n.t('home.privacy') }}</p>
        </form>
      }

      <p class="samples"><a href="m/sample-cafe">{{ i18n.t('home.sample1') }}</a> · <a routerLink="/sample">{{ i18n.t('home.sample2') }}</a></p>
    </section>

    <section class="wrap steps" aria-label="Steps">
      <article><p class="label">01</p><h2>{{ i18n.t('home.step1') }}</h2><p>{{ i18n.t('home.step1t') }}</p></article>
      <article><p class="label">02</p><h2>{{ i18n.t('home.step2') }}</h2><p>{{ i18n.t('home.step2t') }}</p></article>
      <article><p class="label">03</p><h2>{{ i18n.t('home.step3') }}</h2><p>{{ i18n.t('home.step3t') }}</p></article>
    </section>
  `,
  styles: `
    .hero { padding-block: clamp(2.5rem, 8vw, 5.5rem) 2.5rem; display: grid; gap: 1.1rem; }
    h1 { font-size: var(--ls-step-4); max-width: 20ch; }
    .lede { font-size: var(--ls-step-1); color: var(--ls-ink-muted); max-width: 42rem; }
    .upload { display: grid; gap: 1rem; max-width: 34rem; padding: 1.4rem; border: 1px solid var(--ls-line); border-radius: var(--ls-radius-lg); background: var(--ls-surface); margin-top: 0.75rem; }
    input[type='file'] { padding: 0.6rem; border: 1px dashed color-mix(in srgb, var(--ls-ink) 40%, transparent); border-radius: 8px; background: var(--ls-bg); }
    .lang select { max-width: 14rem; }
    .samples { font-size: 0.95rem; }
    .steps { display: grid; gap: 1px; grid-template-columns: repeat(auto-fit, minmax(15rem, 1fr)); background: var(--ls-line); border: 1px solid var(--ls-line); border-radius: var(--ls-radius-lg); overflow: hidden; }
    .steps article { background: var(--ls-bg); padding: 1.5rem; display: grid; gap: 0.5rem; align-content: start; }
    .steps h2 { font-size: var(--ls-step-1); }
    .steps p:not(.label) { color: var(--ls-ink-muted); }
  `,
})
export class HomePage {
  protected readonly i18n = inject(I18n);
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  protected readonly usage = signal<Usage | null>(null);
  protected readonly files = signal<File[]>([]);
  protected readonly language = signal(this.i18n.lang() === 'ka' ? 'ka' : 'en');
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
      this.error.set(this.i18n.lang() === 'ka' ? 'აირჩიეთ PDF ან ფოტოები.' : 'Choose a PDF or photos of your menu.');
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
