import { CommonModule } from '@angular/common';
import { Component, OnInit, signal } from '@angular/core';
import { ApiService } from '../core/api.service';
import { MonthRow, MonthView } from '../core/models';
import { ToastService } from '../core/toast.service';

@Component({
  selector: 'app-month-screen',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="card monthNav">
      <button class="iconBtn" type="button" (click)="shift(-1)" aria-label="الشهر اللي فات">›</button>
      <div class="lbl">{{ label() }}</div>
      <button class="iconBtn" type="button" (click)="shift(1)" aria-label="الشهر الجاي">‹</button>
    </div>

    <div class="stats">
      <div class="stat">
        <b>{{ month()?.totalCollected ?? 0 }}</b>
        <small>اتحصّل (جنيه)</small>
      </div>
      <div class="stat due">
        <b>{{ month()?.totalOutstanding ?? 0 }}</b>
        <small>متأخر (جنيه)</small>
      </div>
    </div>

    <div class="hint">دوس على "مدفوع" تسجّل الدفع، ودوس على واتساب تبعت تذكير لولي الأمر.</div>

    @if (loading()) {
      <div class="loading">بنحسب الشهر…</div>
    } @else if (!month() || month()!.rows.length === 0) {
      <div class="empty">مفيش طلبة في المجموعة.</div>
    } @else {
      <ul class="list">
        @for (row of month()!.rows; track row.studentId) {
          <li class="item">
            <div class="who">
              <span class="nm">{{ row.name }}</span>
              <span class="meta">{{ row.fee }} جنيه{{ row.parentPhone ? '' : ' · مفيش رقم' }}</span>
            </div>
            <div class="acts">
              <button
                class="chip"
                type="button"
                [class.paid]="row.paid"
                [class.due]="!row.paid"
                (click)="togglePaid(row)">
                {{ row.paid ? 'مدفوع' : 'متأخر' }}
              </button>
              <button
                class="wa"
                type="button"
                [class.add]="!row.parentPhone"
                [attr.aria-label]="'تذكير واتساب لـ' + row.name"
                (click)="whatsapp(row)">
                {{ row.parentPhone ? '✆' : '+' }}
              </button>
              <button class="wa" type="button" [attr.aria-label]="'تقرير ' + row.name" (click)="report(row)">⇩</button>
            </div>
          </li>
        }
      </ul>
    }

    <div class="foot">
      <button class="linkBtn" type="button" (click)="startFresh()">ابدأ مجموعة جديدة ببيانات تجريبية</button>
    </div>
  `
})
export class MonthScreenComponent implements OnInit {
  readonly month = signal<MonthView | null>(null);
  readonly loading = signal(true);
  readonly year = signal(new Date().getFullYear());
  readonly monthNumber = signal(new Date().getMonth() + 1);

  constructor(private readonly api: ApiService, private readonly toast: ToastService) {}

  ngOnInit(): void {
    void this.load();
  }

  label(): string {
    return new Date(this.year(), this.monthNumber() - 1, 1)
      .toLocaleDateString('ar-EG', { month: 'long', year: 'numeric' });
  }

  shift(delta: number): void {
    const date = new Date(this.year(), this.monthNumber() - 1 + delta, 1);
    this.year.set(date.getFullYear());
    this.monthNumber.set(date.getMonth() + 1);
    void this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      this.month.set(await this.api.getMonth(this.year(), this.monthNumber()));
    } catch (error) {
      this.toast.error((error as Error).message);
    } finally {
      this.loading.set(false);
    }
  }

  async togglePaid(row: MonthRow): Promise<void> {
    try {
      this.month.set(await this.api.setPayment(this.year(), this.monthNumber(), row.studentId, !row.paid));
      this.toast.show(row.paid ? 'اتشال تسجيل الدفع.' : `اتسجل دفع ${row.name}.`);
    } catch (error) {
      this.toast.error((error as Error).message);
    }
  }

  async whatsapp(row: MonthRow): Promise<void> {
    let phone = row.parentPhone;

    if (!phone) {
      const entered = window.prompt(`رقم واتساب ولي أمر ${row.name}`);
      if (!entered) return;
      try {
        const updated = await this.api.setParentPhone(row.studentId, entered);
        phone = updated.parentPhone;
        await this.load();
      } catch (error) {
        this.toast.error((error as Error).message);
        return;
      }
    }

    if (!phone) return;

    const text = `أهلاً، تذكير بمصاريف شهر ${this.label()} لـ${row.name}: ${row.fee} جنيه. شكراً 🙏`;
    window.open(`https://wa.me/2${phone}?text=${encodeURIComponent(text)}`, '_blank');
  }

  async report(row: MonthRow): Promise<void> {
    try {
      await this.api.downloadReport(`/reports/student/${row.studentId}/${this.year()}/${this.monthNumber()}`);
    } catch (error) {
      this.toast.error((error as Error).message);
    }
  }

  async startFresh(): Promise<void> {
    if (!window.confirm('هتفتح مجموعة تجريبية جديدة وتفقد البيانات الحالية. تمام؟')) return;
    localStorage.removeItem('kashkool.auth');
    try {
      await this.api.startDemo();
      this.year.set(new Date().getFullYear());
      this.monthNumber.set(new Date().getMonth() + 1);
      await this.load();
      this.toast.show('فتحنا مجموعة جديدة.');
    } catch (error) {
      this.toast.error((error as Error).message);
    }
  }
}
