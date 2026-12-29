import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { Api, ApiError } from '../core/api';
import { I18n } from '../core/i18n';

@Component({
  selector: 'app-report',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="reading page">
      <h1>{{ i18n.t('report.title') }}</h1>
      <p class="hint">lomstack.com/menu/m/{{ slug() }}</p>
      @if (sent()) {
        <p class="sheet sent" role="status">{{ i18n.t('report.sent') }}</p>
      } @else {
        <form (submit)="send($event)" class="sheet">
          <fieldset><legend>{{ i18n.t('report.reason') }}</legend>
            @for (r of reasons; track r) {
              <label class="choice"><input type="radio" name="reason" [value]="r" [checked]="reason() === r" (change)="reason.set(r)"> {{ i18n.t($any('reason.' + r)) }}</label>
            }
          </fieldset>
          <div class="field"><label for="details">{{ i18n.t('report.details') }}</label><textarea id="details" maxlength="1000" (input)="details.set($any($event.target).value)"></textarea></div>
          @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
          <button class="button" type="submit" [disabled]="busy()">{{ i18n.t('report.send') }}</button>
        </form>
      }
    </section>
  `,
  styles: `
    .page { padding-block: clamp(2.5rem, 6vw, 4.5rem) 1rem; display: grid; gap: 0.75rem; }
    .sheet { margin-top: 1rem; padding: clamp(1.25rem, 4vw, 2rem); display: grid; gap: 1.5rem; }
    .sent { font-size: 1.2rem; font-weight: 600; background: var(--m-copy); }
    fieldset { border: 0; padding: 0; margin: 0; }
    legend { font-weight: 650; padding: 0; margin-bottom: 0.4rem; }
    .choice + .choice { border-top: 1px solid var(--m-line); }
    .choice { min-height: 3.1rem; }
    .button { justify-self: start; }
  `,
})
export class ReportPage {
  readonly slug = input.required<string>();
  protected readonly i18n = inject(I18n);
  private readonly api = inject(Api);
  protected readonly reasons = ['wrong', 'offensive', 'impersonation', 'unsafe', 'other'];
  protected readonly reason = signal('wrong');
  protected readonly details = signal('');
  protected readonly sent = signal(false);
  protected readonly error = signal('');
  protected readonly busy = signal(false);

  async send(event: Event): Promise<void> {
    event.preventDefault();
    this.error.set('');
    this.busy.set(true);
    try {
      await this.api.call('POST', 'api/reports', { slug: this.slug(), reason: this.reason(), details: this.details() });
      this.sent.set(true);
    } catch (error) {
      this.error.set(error instanceof ApiError && error.message ? error.message : this.i18n.t('error.generic'));
    } finally {
      this.busy.set(false);
    }
  }
}
