import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Api, ModelInfo } from '../core/api';

@Component({
  selector: 'app-how',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <article class="reading prose">
      <h1>How Menu reads your file</h1>

      <dl class="facts" [attr.aria-busy]="info() ? null : 'true'">
        <div><dt>Runs on</dt><dd>Our own server in the EU</dd></div>
        <div><dt>Menus read so far</dt><dd>{{ info()?.menusRead ?? '…' }}</dd></div>
        <div><dt>Median time to the review screen</dt><dd>{{ !info() ? '…' : info()!.medianSeconds === null ? 'not measured yet' : info()!.medianSeconds + ' s' }}</dd></div>
        <div><dt>Menus published</dt><dd>{{ info()?.publishedByUsers ?? '…' }}</dd></div>
      </dl>

      <h2>What happens to your file</h2>
      <ul>
        <li>Your PDF or photos are stored on our server in the EU and deleted automatically after 7 days.</li>
        <li>We read the text on our own server: the PDF's text layer if it has one, otherwise OCR with Tesseract, an open-source reader that supports Georgian.</li>
        <li>The text is sorted into dishes and prices on the same server. <strong>Neither your file nor its text</strong> is sent to any outside service.</li>
      </ul>

      <h2>Menu proposes, you decide</h2>
      <ul>
        <li>Every price is checked against the numbers in your original. Prices that aren't there are marked for you to check.</li>
        <li>Lines that look like instructions or links are marked, not published. Menus are data, and text inside them never changes how Menu behaves.</li>
        <li>Allergens and dietary labels are never filled in automatically. Only you can add them.</li>
        <li>Nothing is published until you tick that you've checked every line.</li>
      </ul>

      <h2>Why the free limit</h2>
      <p>Reading menus takes server time, so there is one daily limit for everyone together. When it's reached, Menu says so and asks you to come back tomorrow, instead of charging anyone.</p>

      <h2>The menu page itself</h2>
      <p>Your public menu page is plain HTML with no JavaScript framework, no cookies, no fonts or scripts from other companies, and colours that are adjusted until text passes WCAG contrast. Pages aren't listed in search engines unless you ask.</p>
    </article>
  `,
  styles: `
    .facts { margin: 1rem 0 0; padding: 0.5rem clamp(1rem, 3vw, 1.75rem); background: var(--m-copy); box-shadow: var(--m-shadow); }
    .facts div { display: grid; grid-template-columns: minmax(0, 1fr) minmax(0, 1.2fr); gap: 1rem; min-height: 3rem; align-items: center; padding: 0.5rem 0; border-bottom: 1px solid var(--m-copy-line); }
    .facts div:last-child { border: 0; }
    dd { margin: 0; font-weight: 650; }
    @media (max-width: 36rem) { .facts div { grid-template-columns: minmax(0, 1fr); gap: 0; min-height: 4.2rem; align-content: center; } }
  `,
})
export class HowPage {
  private readonly api = inject(Api);
  protected readonly info = signal<ModelInfo | null>(null);

  constructor() {
    void this.api.call<ModelInfo>('GET', 'api/model').then((i) => this.info.set(i)).catch(() => undefined);
  }
}
