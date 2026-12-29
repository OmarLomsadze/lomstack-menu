import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Api, ApiError, MenuDocument, MenuItem, ModelInfo, OwnerMenu, Theme } from '../core/api';
import { I18n, I18nKey } from '../core/i18n';
import { Live } from '../core/live';
import { Select } from '../shared/select';
import { MenuPreview } from './menu-preview';

@Component({
  selector: 'app-editor',
  imports: [RouterLink, MenuPreview, NgTemplateOutlet, Select],
  providers: [Live],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './editor.html',
  styleUrl: './editor.css',
})
export class EditorPage {
  protected readonly i18n = inject(I18n);
  private readonly api = inject(Api);
  private readonly live = inject(Live);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly isSample = !!this.route.snapshot.data['sample'];
  private readonly id = this.route.snapshot.paramMap.get('id') ?? '';
  private readonly token = this.route.snapshot.fragment ?? '';

  protected readonly menu = signal<OwnerMenu | null>(null);
  protected readonly draft = signal<MenuDocument | null>(null);
  protected readonly themes = signal<Theme[]>([]);
  protected readonly page = signal(1);
  protected readonly pageUrl = signal<string | null>(null);
  protected readonly pageFailed = signal(false);
  protected readonly error = signal('');
  protected readonly notFound = signal(false);
  protected readonly message = signal('');
  protected readonly dirty = signal(false);
  protected readonly copied = signal(false);
  protected readonly deleted = signal(false);
  protected readonly asking = signal(false);
  protected readonly tagsOpen = signal('');
  protected readonly originalHidden = signal(false);

  protected readonly name = signal('');
  protected readonly slug = signal('');
  protected readonly theme = signal('paper');
  protected readonly accent = signal('#9a3412');
  protected readonly accentUsed = signal<string | null>(null);
  protected readonly confirmed = signal(false);
  protected readonly canTranslate = signal(false);
  protected readonly targetLanguage = signal('en');
  protected readonly targets = computed(() => ['en', 'ka', 'ru'].filter((l) => l !== this.draft()?.language).map((l) => ({ value: l, label: this.i18n.t(`lang.${l}` as I18nKey) })));

  protected readonly readOnly = computed(() => this.isSample || this.menu()?.status === 'taken_down');
  protected readonly openFlags = computed(() => (this.draft()?.sections ?? []).flatMap((s) => s.items).filter((i) => this.needsLook(i)).length);
  protected readonly pages = computed(() => Array.from({ length: this.menu()?.pageCount ?? 0 }, (_, i) => i + 1));
  protected readonly editUrl = computed(() => `${new URL(`edit/${this.id}`, document.baseURI).href}#${this.token}`);
  protected readonly stageKey = computed(() => `progress.${this.menu()?.job?.stage ?? 'queued'}` as I18nKey);
  protected readonly translating = computed(() => this.menu()?.job?.kind === 'translate' && (this.menu()?.job?.status === 'queued' || this.menu()?.job?.status === 'running'));

  protected readonly look = computed(() => this.themes().find((t) => t.key === this.theme()) ?? null);

  constructor() {
    void this.load(true);
    void this.api.call<Theme[]>('GET', 'api/themes').then((t) => this.themes.set(t)).catch(() => undefined);
    if (!this.isSample) void this.api.call<ModelInfo>('GET', 'api/model').then((m) => this.canTranslate.set(m.model !== 'offline-heuristic')).catch(() => undefined);
    const timer = setInterval(() => {
      const m = this.menu();
      if (m && (m.status === 'processing' || this.translating())) void this.load(false);
    }, 4000);
    inject(DestroyRef).onDestroy(() => {
      clearInterval(timer);
      const url = this.pageUrl();
      if (url) URL.revokeObjectURL(url);
    });
  }

  private async load(first: boolean): Promise<void> {
    try {
      const menu = this.isSample
        ? await this.api.call<OwnerMenu>('GET', 'api/sample')
        : await this.api.call<OwnerMenu>('GET', `api/menus/${this.id}`, undefined, this.token);
      const wasProcessing = this.menu()?.status === 'processing' || this.translating();
      this.menu.set(menu);
      if (first || (wasProcessing && !this.dirty()) || !this.draft()) {
        this.draft.set(menu.draft ? structuredClone(menu.draft) : null);
        this.name.set(menu.draft?.name ?? '');
        this.slug.set(menu.slug ?? this.suggestSlug(menu.draft?.name ?? ''));
        this.theme.set(menu.theme);
        this.accent.set(menu.accent);
        this.targetLanguage.set(menu.language === 'en' ? 'ka' : 'en');
        if (menu.draft && !this.isSample) void this.checkAccent();
      }
      if (first && menu.status === 'processing') void this.live.watch(menu.id, () => void this.load(false));
      if (menu.pageCount > 0 && !menu.filesDeleted && (first || wasProcessing || !this.pageUrl())) await this.showPage(this.page());
    } catch (error) {
      if (error instanceof ApiError && error.status === 404) this.notFound.set(true);
      else this.error.set(this.i18n.t('error.generic'));
    }
  }

  async showPage(page: number): Promise<void> {
    this.page.set(page);
    const old = this.pageUrl();
    this.pageFailed.set(false);
    try {
      this.pageUrl.set(await this.api.pageImage(this.menu()!.id, page, this.isSample ? null : this.token));
    } catch {
      this.pageUrl.set(null);
      this.pageFailed.set(true);
    }
    if (old) URL.revokeObjectURL(old);
  }

  protected needsLook(item: MenuItem): boolean {
    return item.flags.some((f) => f === 'price_not_in_source' || f === 'no_price' || f === 'suspicious_text');
  }

  protected priceFlagged(item: MenuItem): boolean {
    return item.flags.some((f) => f === 'price_not_in_source' || f === 'no_price');
  }

  protected nextFlag(): void {
    const marked = Array.from(document.querySelectorAll<HTMLInputElement>('.item.flagged .price input'));
    const next = marked.find((el) => document.activeElement && !!(document.activeElement.compareDocumentPosition(el) & Node.DOCUMENT_POSITION_FOLLOWING)) ?? marked[0];
    next?.focus({ preventScroll: true });
    next?.scrollIntoView({ block: 'center' });
  }

  protected flagLabel(flag: string): string {
    return this.i18n.t(`flag.${flag}` as I18nKey);
  }

  private mutate(fn: (doc: MenuDocument) => void): void {
    const doc = structuredClone(this.draft()!);
    fn(doc);
    this.draft.set(doc);
    this.dirty.set(true);
    this.message.set('');
  }

  setSection(si: number, title: string): void { this.mutate((d) => (d.sections[si].title = title)); }
  setSectionTranslation(si: number, title: string): void { this.mutate((d) => (d.sections[si].titleTranslated = title)); }
  setItem(si: number, ii: number, patch: Partial<MenuItem>): void { this.mutate((d) => Object.assign(d.sections[si].items[ii], patch)); }
  setPrice(si: number, ii: number, value: string): void {
    const parsed = value.trim() === '' ? null : Number(value.replace(',', '.'));
    this.setItem(si, ii, { price: parsed === null || Number.isNaN(parsed) ? null : parsed, flags: [] });
  }
  confirm(si: number, ii: number): void { this.setItem(si, ii, { flags: ['confirmed'] }); }
  toggleTag(si: number, ii: number, list: 'allergens' | 'dietary', tag: string, on: boolean): void {
    this.mutate((d) => {
      const item = d.sections[si].items[ii];
      item[list] = on ? [...new Set([...item[list], tag])] : item[list].filter((t) => t !== tag);
    });
  }
  removeItem(si: number, ii: number): void { this.mutate((d) => d.sections[si].items.splice(ii, 1)); }
  addItem(si: number): void { this.mutate((d) => d.sections[si].items.push({ name: '', price: null, allergens: [], dietary: [], flags: ['no_price'] })); }
  addSection(): void { this.mutate((d) => d.sections.push({ title: this.i18n.t('review.section'), items: [{ name: '', price: null, allergens: [], dietary: [], flags: ['no_price'] }] })); }

  async save(): Promise<boolean> {
    this.error.set('');
    try {
      const doc = { ...this.draft()!, name: this.name() };
      const menu = await this.api.call<OwnerMenu>('PUT', `api/menus/${this.id}/draft`, doc, this.token);
      this.menu.set(menu);
      this.draft.set(structuredClone(menu.draft));
      this.dirty.set(false);
      this.message.set(this.i18n.t('review.saved'));
      return true;
    } catch (error) {
      this.error.set(error instanceof ApiError && error.message ? error.message : this.i18n.t('error.generic'));
      return false;
    }
  }

  async translate(): Promise<void> {
    if (this.dirty() && !(await this.save())) return;
    try {
      await this.api.call('POST', `api/menus/${this.id}/translate`, { language: this.targetLanguage() }, this.token);
      await this.load(false);
    } catch (error) {
      this.error.set(error instanceof ApiError && error.message ? error.message : this.i18n.t('error.generic'));
    }
  }

  markTranslationReviewed(on: boolean): void {
    this.mutate((d) => (d.translationStatus = on ? 'reviewed' : 'machine'));
  }

  async checkAccent(): Promise<void> {
    this.accentUsed.set(null);
    const result = await this.api.call<{ used: string; changed: boolean }>('GET', `api/colors/check?accent=${encodeURIComponent(this.accent())}&theme=${this.theme()}`).catch(() => null);
    this.accentUsed.set(result?.changed ? result.used : null);
  }

  async publish(event: Event): Promise<void> {
    event.preventDefault();
    if (this.dirty() && !(await this.save())) return;
    this.error.set('');
    try {
      await this.api.call('POST', `api/menus/${this.id}/publish`, { name: this.name(), slug: this.slug(), theme: this.theme(), accent: this.accent(), confirmed: this.confirmed() }, this.token);
      await this.load(false);
    } catch (error) {
      this.error.set(error instanceof ApiError && error.message ? error.message : this.i18n.t('error.generic'));
    }
  }

  protected ask(): void {
    this.asking.set(true);
    setTimeout(() => document.querySelector<HTMLElement>('.ask')?.focus());
  }

  async unpublish(): Promise<void> {
    await this.attempt(async () => {
      await this.api.call('POST', `api/menus/${this.id}/unpublish`, {}, this.token);
      await this.load(false);
    });
  }

  async remove(): Promise<void> {
    await this.attempt(async () => {
      await this.api.call('DELETE', `api/menus/${this.id}`, undefined, this.token);
      this.deleted.set(true);
      this.menu.set(null);
    });
    this.asking.set(false);
  }

  private async attempt(action: () => Promise<void>): Promise<void> {
    this.error.set('');
    try {
      await action();
    } catch (error) {
      this.error.set(error instanceof ApiError && error.message ? error.message : this.i18n.t('error.generic'));
    }
  }

  protected absolute(path: string | null): string {
    return path ? new URL(path, document.baseURI).href : '';
  }

  async copyLink(): Promise<void> {
    await navigator.clipboard.writeText(this.editUrl()).catch(() => undefined);
    this.copied.set(true);
  }

  private suggestSlug(name: string): string {
    const ascii = name.toLowerCase().normalize('NFKD').replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '');
    return ascii.length >= 3 ? ascii.slice(0, 40) : '';
  }
}
