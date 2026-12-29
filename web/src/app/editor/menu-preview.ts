import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { MenuSection, Theme } from '../core/api';

@Component({
  selector: 'app-menu-preview',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[class]': 'look().key',
    '[style.background]': 'look().background',
    '[style.color]': 'look().text',
    '[style.--accent]': 'accent()',
    '[style.--line]': 'look().line',
    '[style.--surface]': 'look().surface',
    'aria-hidden': 'true',
  },
  template: `
    <p class="venue">{{ name() || '…' }}</p>
    @for (section of shown(); track $index) {
      <div class="part">
        <p class="title">{{ section.title }}</p>
        @for (item of section.items; track $index) {
          <p class="row" [class.priced]="item.price != null"><span>{{ item.name }}</span>@if (item.price != null) { <span class="cost">{{ item.price % 1 === 0 ? item.price : item.price.toFixed(2) }} ₾</span> }</p>
        }
      </div>
    }
  `,
  styles: `
    :host { display: block; overflow: hidden; padding: 1.1rem 1rem 0; font: 0.85rem/1.4 system-ui, "Noto Sans Georgian Variable", sans-serif; overflow-wrap: anywhere; }
    p { margin: 0; }
    .venue { font-size: 1.5rem; line-height: 1.15; font-weight: 800; letter-spacing: -0.02em; }
    .title { font-size: 1.05rem; font-weight: 700; color: var(--accent); }
    .part { margin-top: 0.9rem; }
    .row { display: flex; align-items: baseline; gap: 0.4rem; padding: 0.3rem 0; }
    .cost { order: 2; white-space: nowrap; font-weight: 700; }
    .row::before { content: ""; order: 1; flex: 1 0 0.8rem; }
    :host(.paper) { font-family: Georgia, "Noto Serif Georgian", "Noto Sans Georgian Variable", serif; }
    :host(.paper) .venue, :host(.paper) .title { text-align: center; font-weight: 700; letter-spacing: 0; }
    :host(.paper) .priced::before { border-bottom: 1.5px dotted currentColor; opacity: 0.55; }
    :host(.slate) .cost { color: var(--accent); }
    :host(.slate) .title { font-size: 1.3rem; font-weight: 800; color: inherit; }
    :host(.slate) .row { border-top: 1px solid var(--line); }
    :host(.garden) .part { background: var(--surface); border-radius: 10px; padding: 0.7rem 0.8rem; }
  `,
})
export class MenuPreview {
  readonly look = input.required<Theme>();
  readonly accent = input.required<string>();
  readonly name = input('');
  readonly sections = input<MenuSection[]>([]);
  readonly limit = input(3);
  protected readonly shown = computed(() => this.sections().slice(0, 2).map((s) => ({ ...s, items: s.items.slice(0, this.limit()) })));
}
