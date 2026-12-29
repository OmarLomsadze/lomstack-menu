import { ChangeDetectionStrategy, Component, ElementRef, Injector, afterNextRender, booleanAttribute, computed, inject, input, output, signal } from '@angular/core';

export interface Item<T> { value: T; label: string; }

const ROOM = 340;
let count = 0;

@Component({
  selector: 'app-select',
  host: { '[class.bare]': 'bare()' },
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <span class="name" [id]="id + '-name'" (click)="button.focus()">{{ label() }}</span>
    <button #button type="button" role="combobox" aria-haspopup="listbox" [attr.aria-expanded]="open()" [attr.aria-controls]="id + '-list'" [attr.aria-labelledby]="id + '-name ' + id + '-value'" [attr.aria-activedescendant]="open() ? id + '-' + at() : null" (click)="toggle()" (keydown)="key($event)" (blur)="shut()">
      <span class="value" [id]="id + '-value'">{{ current()?.label }}</span>
      <svg viewBox="0 0 20 20" aria-hidden="true"><path d="M5 7.500l5 5 5-5" /></svg>
    </button>
    <ul role="listbox" [id]="id + '-list'" [attr.aria-labelledby]="id + '-name'" [class.open]="open()" [class.up]="up()" [class]="fit()" (mousedown)="$event.preventDefault()">
      @for (o of options(); track o.value) {
        <li role="option" [id]="id + '-' + $index" [attr.aria-selected]="o.value === value()" [class.at]="$index === at()" (mousemove)="at.set($index)" (click)="take($index)"><span>{{ o.label }}</span><svg viewBox="0 0 20 20" aria-hidden="true"><path d="M4.500 10.500l3.700 3.700 7.300-8" /></svg></li>
      }
    </ul>
  `,
  styles: `
    :host { position: relative; display: grid; gap: 0.35rem; min-width: 0; }
    .name { font-weight: 650; font-size: 1rem; cursor: default; justify-self: start; }
    button { display: grid; grid-template-columns: minmax(0, 1fr) auto; align-items: center; gap: 0.7rem; width: 100%; min-height: 3rem; padding: 0.4rem 0.8rem 0.4rem 0.8rem; border: 1.5px solid var(--m-line-strong); border-radius: 6px; background: var(--m-paper); color: var(--m-ink); text-align: start; cursor: pointer; transition: border-color 140ms ease; }
    button[aria-expanded='true'] { border-color: var(--m-ink); }
    @media (hover: hover) and (pointer: fine) { button:hover { border-color: var(--m-ink); } }
    .value { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    svg { width: 1.15rem; fill: none; stroke: currentColor; stroke-width: 2; stroke-linecap: round; stroke-linejoin: round; }
    button svg { transition: transform 200ms var(--m-ease); }
    [aria-expanded='true'] svg { transform: rotate(180deg); }
    ul { display: none; opacity: 0; transform: translateY(-0.3rem) scale(0.96); transition: opacity 130ms var(--m-ease), transform 130ms var(--m-ease), display 130ms allow-discrete; pointer-events: none; position: absolute; z-index: 30; top: calc(100% + 0.4rem); left: 0; min-width: 100%; width: max-content; max-width: min(24rem, 88vw); max-height: min(20rem, 60svh); margin: 0; padding: 0.35rem; overflow-y: auto; overscroll-behavior: contain; scrollbar-width: thin; scrollbar-color: var(--m-line-strong) transparent; list-style: none; border-radius: 9px; background: var(--m-paper); color: var(--m-ink); box-shadow: 0 0 0 1.5px rgb(36 19 95 / 0.14), 0 18px 36px -16px rgb(36 19 95 / 0.5); transform-origin: 50% 0; }
    ul.open { display: block; opacity: 1; transform: none; transition-duration: 180ms; pointer-events: auto; @starting-style { opacity: 0; transform: translateY(-0.3rem) scale(0.96); } }
    ul.up { top: auto; bottom: calc(3rem + 0.4rem); transform-origin: 50% 100%; }
    ul.end { left: auto; right: 0; }
    ul.full { right: 0; width: auto; }
    li { display: grid; grid-template-columns: minmax(0, 1fr) 1.15rem; align-items: center; gap: 1.2rem; min-height: 2.75rem; padding: 0.3rem 0.7rem; border-radius: 5px; line-height: 1.3; cursor: pointer; }
    li.at { background: var(--m-copy); }
    li[aria-selected='true'] { font-weight: 650; }
    li svg { color: var(--m-ink); stroke-width: 2.2; visibility: hidden; }
    li[aria-selected='true'] svg { visibility: visible; }
    :host(.bare) .name { position: absolute; width: 1px; height: 1px; overflow: hidden; clip-path: inset(50%); white-space: nowrap; }
    @media (forced-colors: active) { li.at { outline: 2px solid; outline-offset: -2px; } }
  `,
})
export class Select<T> {
  readonly label = input.required<string>();
  readonly options = input.required<Item<T>[]>();
  readonly value = input.required<T>();
  readonly bare = input(false, { transform: booleanAttribute });
  readonly chosen = output<T>();
  protected readonly id = `select-${++count}`;
  protected readonly open = signal(false);
  protected readonly up = signal(false);
  protected readonly fit = signal<'' | 'end' | 'full'>('');
  protected readonly at = signal(0);
  protected readonly current = computed(() => this.options().find((o) => o.value === this.value()) ?? this.options()[0] ?? null);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly injector = inject(Injector);
  private typed = '';
  private last = 0;

  protected toggle(): void {
    if (this.open()) this.shut();
    else this.show();
  }

  protected shut(): void {
    this.open.set(false);
  }

  protected take(at: number): void {
    const option = this.options()[at];
    this.shut();
    if (option && option.value !== this.value()) this.chosen.emit(option.value);
  }

  protected key(event: KeyboardEvent): void {
    const { key } = event;
    const end = this.options().length - 1;
    if (event.ctrlKey || event.metaKey) return;
    if (key === 'Tab') return this.open() ? this.take(this.at()) : undefined;
    if (key === 'Escape') {
      if (!this.open()) return;
      event.stopPropagation();
      this.shut();
    } else if (key === 'Enter' || (key === ' ' && !this.typing())) {
      if (this.open()) this.take(this.at());
      else this.show();
    } else if (key === 'ArrowDown' || key === 'ArrowUp') {
      if (event.altKey && key === 'ArrowUp' && this.open()) this.take(this.at());
      else if (!this.open()) this.show();
      else this.go(this.at() + (key === 'ArrowDown' ? 1 : -1));
    } else if (key === 'Home' || key === 'End') {
      if (!this.open()) this.show();
      this.go(key === 'Home' ? 0 : end);
    } else if (key === 'PageDown' || key === 'PageUp') {
      if (this.open()) this.go(this.at() + (key === 'PageDown' ? 7 : -7));
    } else if (key.length === 1) this.find(key);
    else return;
    event.preventDefault();
  }

  private typing(): boolean {
    return !!this.typed && performance.now() - this.last < 600;
  }

  private find(letter: string): void {
    this.typed = (this.typing() ? this.typed : '') + letter.toLocaleLowerCase();
    this.last = performance.now();
    const options = this.options();
    const same = [...this.typed].every((c) => c === this.typed[0]);
    const text = same ? this.typed[0] : this.typed;
    const from = this.open() ? this.at() + (same ? 1 : 0) : 0;
    const hit = options.map((_, i) => (from + i) % options.length).find((i) => options[i].label.toLocaleLowerCase().startsWith(text));
    if (!this.open()) this.show();
    if (hit !== undefined) this.go(hit);
  }

  private show(): void {
    const box = this.host.querySelector('button')!.getBoundingClientRect();
    const below = innerHeight - box.bottom;
    this.up.set(below < Math.min(ROOM, this.options().length * 47 + 20) && box.top > below);
    this.fit.set('');
    this.open.set(true);
    afterNextRender(() => {
      const edge = this.host.closest('dialog')?.getBoundingClientRect() ?? { left: 0, right: document.documentElement.clientWidth };
      const wide = this.host.querySelector('ul')!.offsetWidth;
      if (box.left + wide > edge.right - 8) this.fit.set(box.right - wide < edge.left + 8 ? 'full' : 'end');
    }, { injector: this.injector });
    this.go(Math.max(0, this.options().findIndex((o) => o.value === this.value())));
  }

  private go(at: number): void {
    this.at.set(Math.max(0, Math.min(this.options().length - 1, at)));
    afterNextRender(() => {
      const list = this.host.querySelector('ul')!;
      const item = list.children[this.at()] as HTMLElement | undefined;
      if (!item) return;
      if (item.offsetTop < list.scrollTop) list.scrollTop = item.offsetTop - 6;
      else if (item.offsetTop + item.offsetHeight > list.scrollTop + list.clientHeight) list.scrollTop = item.offsetTop + item.offsetHeight - list.clientHeight + 6;
    }, { injector: this.injector });
  }
}
