import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

export interface MenuItem { name: string; description?: string | null; price?: number | null; nameTranslated?: string | null; descriptionTranslated?: string | null; allergens: string[]; dietary: string[]; sourcePage?: number | null; flags: string[]; }
export interface MenuSection { title: string; titleTranslated?: string | null; items: MenuItem[]; }
export interface MenuDocument { name: string; language: string; currency: string; sections: MenuSection[]; translationLanguage?: string | null; translationStatus: string; }
export interface OwnerMenu {
  id: string; status: 'processing' | 'review' | 'failed' | 'published' | 'taken_down';
  job: { kind: string; status: string; stage: string; error: string | null } | null;
  language: string; fileKind: string; pageCount: number; extractor: string | null; neurons: number; extractionSeconds: number | null; sourceText: string | null;
  draft: MenuDocument | null; openFlags: number; slug: string | null; theme: string; accent: string; publishedAt: string | null; publicUrl: string | null;
  filesDeleted: boolean; takenDownReason: string | null; allergens: string[]; dietary: string[]; isSample: boolean;
}
export interface Usage { extractions: number; extractionLimit: number; limitReached: boolean; }
export interface Theme { key: string; label: string; background: string; surface: string; text: string; muted: string; line: string; defaultAccent: string; }
export interface ModelInfo { model: string; provider: string; menusRead: number; medianNeurons: number | null; medianSeconds: number | null; publishedByUsers: number; }

export class ApiError extends Error {
  constructor(message: string, readonly status: number, readonly code: string) {
    super(message);
  }
}

@Injectable({ providedIn: 'root' })
export class Api {
  private readonly http = inject(HttpClient);

  private headers(token?: string | null): HttpHeaders {
    let headers = new HttpHeaders({ 'X-Menu-Request': '1' });
    if (token) headers = headers.set('X-Edit-Token', token);
    return headers;
  }

  async call<T>(method: 'GET' | 'POST' | 'PUT' | 'DELETE', url: string, body?: unknown, token?: string | null): Promise<T> {
    try {
      return await firstValueFrom(this.http.request<T>(method, url, { body, headers: this.headers(token) }));
    } catch (error) {
      if (error instanceof HttpErrorResponse) {
        const problem = (error.error ?? {}) as { detail?: string; code?: string; title?: string };
        throw new ApiError(problem.detail ?? (error.status === 429 ? 'Too many tries. Please wait and try again.' : ''), error.status, problem.code ?? problem.title ?? 'error');
      }
      throw error;
    }
  }

  async pageImage(id: string, page: number, token: string | null): Promise<string> {
    const blob = await firstValueFrom(this.http.get(`api/menus/${id}/pages/${page}`, { responseType: 'blob', headers: this.headers(token) }));
    return URL.createObjectURL(blob);
  }
}
