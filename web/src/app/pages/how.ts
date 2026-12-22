import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { Api, ModelInfo } from '../core/api';

@Component({
  selector: 'app-how',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <article class="wrap-narrow page prose">
      <p class="label">How it works</p>
      <h1>Which AI, what it sees, and what it costs</h1>

      <dl class="facts" [attr.aria-busy]="info() ? null : 'true'">
        <div><dt>Model</dt><dd class="mono">{{ info()?.model ?? '…' }}</dd></div>
        <div><dt>Runs on</dt><dd>{{ info()?.provider ?? '…' }}</dd></div>
        <div><dt>Menus read so far</dt><dd>{{ info()?.menusRead ?? '…' }}</dd></div>
        <div><dt>Median cost per menu</dt><dd>{{ !info() ? '…' : info()!.medianNeurons === null ? 'not measured yet' : (info()!.medianNeurons | number) + ' neurons' }}</dd></div>
        <div><dt>Median time to the review screen</dt><dd>{{ !info() ? '…' : info()!.medianSeconds === null ? 'not measured yet' : info()!.medianSeconds + ' s' }}</dd></div>
        <div><dt>Menus published by venues</dt><dd>{{ info()?.publishedByUsers ?? '…' }}</dd></div>
      </dl>

      <h2>What happens to your file</h2>
      <ul>
        <li>Your PDF or photos are stored on our server in the EU and deleted automatically after 7 days.</li>
        <li>We read the text on our own server: the PDF's text layer if it has one, otherwise OCR with Tesseract, an open-source reader that supports Georgian.</li>
        <li><strong>Only the text</strong> is sent to the AI model, never the file or the photo.</li>
        <li>The model runs on Cloudflare Workers AI. Cloudflare states that it does not use content processed by Workers AI to train models.</li>
      </ul>

      <h2>The model proposes, you decide</h2>
      <ul>
        <li>The AI's answer must fit a fixed format. Anything else is rejected and tried once more.</li>
        <li>Every price is checked against the numbers in your original. Prices that aren't there are marked for you to check.</li>
        <li>Lines that look like instructions or links are marked, not published. Menus are data, and text inside them never changes how Menu behaves.</li>
        <li>The AI never fills in allergens or dietary labels. Only you can add them.</li>
        <li>Nothing is published until you tick that you've checked every line.</li>
        <li>Translations are labelled “machine translation” on your page until you mark them as checked.</li>
      </ul>

      <h2>Why the free limit</h2>
      <p>The model runs on Cloudflare's free allowance of 10,000 neurons a day. When it's used up, Menu says so and asks you to come back tomorrow, instead of charging anyone. When the AI isn't switched on, a simple offline reader on our server does the job and is named above.</p>

      <h2>The menu page itself</h2>
      <p>Your public menu page is plain HTML with no JavaScript framework, no cookies, no fonts or scripts from other companies, and colours that are adjusted until text passes WCAG contrast. Pages aren't listed in search engines unless you ask.</p>
    </article>
  `,
  styles: `.page { padding-block: 3rem 1rem; } h1 { font-size: var(--ls-step-3); } .facts { margin: 0; display: grid; gap: 0; border-top: 1px solid var(--ls-line); } .facts div { display: grid; grid-template-columns: 14rem 1fr; min-height: 2.6rem; gap: 1rem; padding: 0.6rem 0; border-bottom: 1px solid var(--ls-line); } dt { color: var(--ls-ink-muted); } dd { margin: 0; } .mono { font-family: var(--ls-font-mono); font-size: 0.9rem; } @media (max-width: 36rem) { .facts div { grid-template-columns: 1fr; gap: 0.1rem; } }`,
  imports: [DecimalPipe],
})
export class HowPage {
  private readonly api = inject(Api);
  protected readonly info = signal<ModelInfo | null>(null);

  constructor() {
    void this.api.call<ModelInfo>('GET', 'api/model').then((i) => this.info.set(i)).catch(() => undefined);
  }
}
