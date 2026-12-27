import { CommonModule } from '@angular/common';
import { Component, OnInit, signal } from '@angular/core';
import { ApiService } from './core/api.service';
import { ToastService } from './core/toast.service';
import { ExamsScreenComponent } from './exams/exams-screen.component';
import { MoneyScreenComponent } from './money/money-screen.component';
import { MonthScreenComponent } from './month/month-screen.component';
import { ParentViewComponent } from './parent/parent-view.component';
import { SessionScreenComponent } from './session/session-screen.component';

type Tab = 'session' | 'month' | 'exams' | 'money';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, SessionScreenComponent, MonthScreenComponent, ExamsScreenComponent, MoneyScreenComponent, ParentViewComponent],
  template: `
    @if (parentToken()) {
      <app-parent-view [token]="parentToken()!" />
    } @else {
      <div class="app">
        <div class="top">
          <div class="brand">كشكول<span>.</span></div>
          <div class="sub">{{ today }}</div>
        </div>

        @if (ready()) {
          @switch (tab()) {
            @case ('session') { <app-session-screen /> }
            @case ('month') { <app-month-screen /> }
            @case ('exams') { <app-exams-screen /> }
            @case ('money') { <app-money-screen /> }
          }
        } @else {
          <div class="loading">لحظة…</div>
        }
      </div>

      <nav class="tabs">
        <button class="tab" [class.active]="tab() === 'session'" (click)="tab.set('session')">الحصة</button>
        <button class="tab" [class.active]="tab() === 'month'" (click)="tab.set('month')">الشهر</button>
        <button class="tab" [class.active]="tab() === 'exams'" (click)="tab.set('exams')">الدرجات</button>
        <button class="tab" [class.active]="tab() === 'money'" (click)="tab.set('money')">الفلوس</button>
      </nav>

      <div class="toast" [class.show]="toast.message()" [class.error]="toast.isError()">{{ toast.message() }}</div>
    }
  `
})
export class AppComponent implements OnInit {
  readonly tab = signal<Tab>('session');
  readonly ready = signal(false);
  readonly parentToken = signal<string | null>(null);
  today = '';

  constructor(public api: ApiService, public toast: ToastService) {}

  async ngOnInit(): Promise<void> {
    const match = window.location.pathname.match(/^\/parent\/([A-Za-z0-9_-]{10,})/);
    if (match) {
      this.parentToken.set(match[1]);
      return;
    }

    this.today = new Date().toLocaleDateString('ar-EG', { weekday: 'long', day: 'numeric', month: 'long' });

    try {
      await this.api.ensureSession();
      this.ready.set(true);
    } catch {
      this.toast.error('مش قادر أوصل للسيرفر. جرّب تحديث الصفحة.');
    }
  }
}
