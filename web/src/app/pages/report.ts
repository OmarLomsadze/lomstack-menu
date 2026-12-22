import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { Api, ApiError } from '../core/api';
import { I18n } from '../core/i18n';

@Component({
  selector: 'app-report',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="wrap-narrow page">
      <h1>{{ i18n.t('report.title') }}</h1>
      <p class="mono">lomstack.com/menu/m/{{ slug() }}</p>
      @if (sent()) {
        <p class="notice ok" role="status">{{ i18n.t('report.sent') }}</p>
      } @else {
        <form (submit)="send($event)" class="form">
          <fieldset><legend class="flabel">{{ i18n.t('report.reason') }}</legend>
            @for (r of reasons; track r) {
              <label class="check"><input type="radio" name="reason" [value]="r" [checked]="reason() === r" (change)="reason.set(r)"> {{ i18n.t($any('reason.' + r)) }}</label>
            }
          </fieldset>
          <div class="field"><label for="details">{{ i18n.t('report.details') }}</label><textarea id="details" maxlength="1000" (input)="details.set($any($event.target).value)"></textarea></div>
          @if (error()) { <p class="notice error" role="alert">{{ error() }}</p> }
          <button class="button" type="submit">{{ i18n.t('report.send') }}</button>
        </form>
      }
    </section>
  `,
  styles: `.page { padding-block: 3rem; display: grid; gap: 1rem; } h1 { font-size: var(--ls-step-3); } .mono { font-family: var(--ls-font-mono); color: var(--ls-ink-muted); } .form { display: grid; gap: 1rem; } fieldset { border: 0; padding: 0; margin: 0; display: grid; gap: 0.5rem; } legend { font-weight: 600; margin-bottom: 0.4rem; } .check { display: flex; gap: 0.5rem; }`,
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

  async send(event: Event): Promise<void> {
    event.preventDefault();
    try {
      await this.api.call('POST', 'api/reports', { slug: this.slug(), reason: this.reason(), details: this.details() });
      this.sent.set(true);
    } catch (error) {
      this.error.set(error instanceof ApiError && error.message ? error.message : this.i18n.t('error.generic'));
    }
  }
}
