import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { I18n } from '../core/i18n';

@Component({
  selector: 'app-line-journey',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <ol>
      <li>
        <div class="stage white" aria-hidden="true">
          <div class="print">
            <b>Café Demo</b>
            <p><span>Espresso</span><span>5 GEL</span></p>
            <p class="hot"><span>Flat white</span><span class="smudge">8 GEL</span></p>
            <p><span>Cappuccino</span><span>8 GEL</span></p>
            <p><span>Iced latte</span><span>9.5 GEL</span></p>
          </div>
        </div>
        <div class="text"><h2>{{ i18n.t('home.step1') }}</h2><p>{{ i18n.t('home.step1t') }}</p></div>
      </li>
      <li>
        <div class="stage copy" aria-hidden="true">
          <div class="read">
            <p><span>Espresso</span><span>5</span></p>
            <p class="hot"><span>Flat white</span><span class="ringed">3<svg viewBox="0 0 100 60" preserveAspectRatio="none"><path d="M58 5C28 1 4 14 5 32c1 17 26 25 51 23 24-2 41-13 39-28C93 11 67 2 38 9" /></svg></span></p>
            <p class="flag">{{ i18n.t('flag.price_not_in_source') }}</p>
            <p><span>Cappuccino</span><span>8</span></p>
          </div>
        </div>
        <div class="text"><h2>{{ i18n.t('home.step2') }}</h2><p>{{ i18n.t('home.step2t') }}</p></div>
      </li>
      <li>
        <div class="stage" aria-hidden="true">
          <div class="phone">
            <b>Café Demo</b>
            <p><span>Espresso</span><i></i><span>5 ₾</span></p>
            <p class="hot"><span>Flat white</span><i></i><span>8 ₾</span></p>
            <p><span>Cappuccino</span><i></i><span>8 ₾</span></p>
            <p><span>Iced latte</span><i></i><span>9.50 ₾</span></p>
          </div>
        </div>
        <div class="text"><h2>{{ i18n.t('home.step3') }}</h2><p>{{ i18n.t('home.step3t') }}</p></div>
      </li>
    </ol>
  `,
  styles: `
    ol { list-style: none; margin: 0; padding: 0; display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); }
    li { display: grid; grid-template-rows: 17rem auto; }
    .stage { display: grid; align-items: end; overflow: hidden; padding: 0 1.75rem; border-bottom: 2px solid var(--m-ink); }
    .stage p { margin: 0; display: flex; justify-content: space-between; align-items: baseline; gap: 0.5rem; }
    .print, .read, .phone { min-height: 14.5rem; padding: 1.4rem 1.4rem 0; }
    .print { background: #fff; box-shadow: var(--m-shadow); font-family: Georgia, "Times New Roman", serif; font-size: 1rem; line-height: 2.1; transform: rotate(-2.5deg) translateY(0.6rem); transform-origin: 0 100%; }
    .print b { display: block; font-size: 1.35rem; text-align: center; margin-bottom: 0.3rem; }
    .smudge { filter: blur(1.1px); }
    .read { background: var(--m-copy); box-shadow: var(--m-shadow); font-size: 1.15rem; }
    .read p { min-height: 2.8rem; border-bottom: 1px solid var(--m-copy-line); align-items: center; }
    .read .hot { border: 0; font-weight: 700; }
    .read .flag { font-size: 0.95rem; line-height: 1.25; color: var(--m-pencil); font-weight: 650; justify-content: flex-end; text-align: right; min-height: 2.2rem; padding-bottom: 0.5rem; }
    .ringed { position: relative; padding: 0 0.3rem; }
    svg { position: absolute; inset: -0.35rem -0.85rem; width: calc(100% + 1.7rem); height: calc(100% + 0.7rem); fill: none; stroke: var(--m-pencil); stroke-width: 2.5; }
    path { vector-effect: non-scaling-stroke; stroke-dasharray: 260; animation: ring 900ms 500ms var(--m-ease) both; }
    @keyframes ring { from { stroke-dashoffset: 260; } to { stroke-dashoffset: 0; } }
    .phone { background: #fff; border: 7px solid var(--m-ink); border-bottom: 0; border-radius: 26px 26px 0 0; width: min(100%, 17rem); margin-inline: auto; line-height: 2.2; }
    .phone b { display: block; font-size: 1.5rem; font-stretch: 75%; line-height: 1.3; }
    .phone i { flex: 1; border-bottom: 2px dotted var(--m-line-strong); }
    .phone .hot { font-weight: 700; }
    .text { padding: 1.25rem 1.75rem 0; display: grid; gap: 0.4rem; align-content: start; }
    @media (max-width: 56rem) {
      ol { grid-template-columns: minmax(0, 1fr); gap: 2.5rem; }
      li { grid-template-rows: auto auto; }
      .stage { padding: 0.5rem 0.5rem 0; }
      .print, .read, .phone { min-height: 12.5rem; }
      .text { padding-inline: 0; }
    }
  `,
})
export class LineJourney {
  protected readonly i18n = inject(I18n);
}
