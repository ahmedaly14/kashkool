import { CommonModule } from '@angular/common';
import { Component, OnInit, signal } from '@angular/core';
import { ApiService } from '../core/api.service';
import { Balance, Money } from '../core/models';
import { ToastService } from '../core/toast.service';

@Component({
  selector: 'app-money-screen',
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
        <b>{{ money()?.collected ?? 0 }}</b>
        <small>اتحصّل (جنيه)</small>
      </div>
      <div class="stat due">
        <b>{{ money()?.outstanding ?? 0 }}</b>
        <small>متأخر (جنيه)</small>
      </div>
    </div>
    <div class="hint">المتوقع الشهر ده {{ money()?.expected ?? 0 }} جنيه على {{ money()?.groups?.length ?? 0 }} مجموعات.</div>

    <ul class="list">
      @for (group of money()?.groups ?? []; track group.groupId) {
        <li class="item">
          <div class="who">
            <span class="nm">{{ group.groupName }}</span>
            <span class="meta">اتحصّل {{ group.collected }} من {{ group.expected }}</span>
          </div>
          <div class="acts">
            <div class="pill" [class.warn]="group.expected > group.collected">
              {{ group.expected - group.collected }} باقي
            </div>
            <button class="wa" type="button" [attr.aria-label]="'تقرير ' + group.groupName" (click)="groupReport(group.groupId)">⇩</button>
          </div>
        </li>
      }
    </ul>

    <div class="sectionTitle">حصص متأخرة وغياب</div>
    <ul class="list">
      @for (row of balances(); track row.studentId) {
        <li class="item">
          <div class="who">
            <span class="nm">{{ row.name }}</span>
            <span class="meta">غياب {{ row.absences }} · تعويض {{ row.makeUps }}</span>
          </div>
          <div class="pill" [class.warn]="row.sessionsOwed > 0">عليه {{ row.sessionsOwed }}</div>
        </li>
      }
    </ul>
    @if (balances().length === 0) {
      <div class="empty">مفيش غياب مسجّل.</div>
    }
  `
})
export class MoneyScreenComponent implements OnInit {
  readonly money = signal<Money | null>(null);
  readonly balances = signal<Balance[]>([]);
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

  async groupReport(groupId: string): Promise<void> {
    if (!groupId) return;
    try {
      await this.api.downloadReport(`/reports/group/${groupId}/${this.year()}/${this.monthNumber()}`);
    } catch (error) {
      this.toast.error((error as Error).message);
    }
  }

  async load(): Promise<void> {
    try {
      const [money, balances] = await Promise.all([
        this.api.getMoney(this.year(), this.monthNumber()),
        this.api.getBalances()
      ]);
      this.money.set(money);
      this.balances.set(balances.filter(row => row.sessionsOwed > 0 || row.absences > 0));
    } catch (error) {
      this.toast.error((error as Error).message);
    }
  }
}
