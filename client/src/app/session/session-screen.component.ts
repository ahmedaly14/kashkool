import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, signal } from '@angular/core';
import { ApiService } from '../core/api.service';
import { SessionStudent, TodayGroup } from '../core/models';
import { ToastService } from '../core/toast.service';

function todayIso(): string {
  const now = new Date();
  const offset = now.getTimezoneOffset() * 60_000;
  return new Date(now.getTime() - offset).toISOString().slice(0, 10);
}

@Component({
  selector: 'app-session-screen',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="card row">
      <input class="dateInput" type="date" [value]="date()" (change)="onDateChange($event)" />
      <div class="pill">{{ presentCount() }} حاضر من {{ students().length }}</div>
    </div>

    @if (groups().length > 1) {
      <div class="chips">
        @for (group of groups(); track group.id) {
          <button class="gchip" type="button" [class.active]="group.id === groupId()" (click)="selectGroup(group.id)">
            {{ group.name }}
            <small>{{ group.startTime.slice(0, 5) }} · {{ group.studentCount }}</small>
          </button>
        }
      </div>
    } @else if (groups().length === 1) {
      <div class="hint">{{ groups()[0].name }} · {{ groups()[0].startTime.slice(0, 5) }}</div>
    }

    <div class="hint">دوس على اسم الطالب اللي حاضر. اللي مش هتدوس عليه يتحسب غايب.</div>

    @if (loading()) {
      <div class="loading">بنجيب الطلبة…</div>
    } @else if (students().length === 0) {
      <div class="empty">مفيش طلبة في المجموعة دي. ضيف أول طالب من تحت.</div>
    } @else {
      <ul class="list">
        @for (student of students(); track student.id) {
          <li class="item" [class.present]="student.isPresent" (click)="toggle(student)">
            <div class="who"><span class="nm">{{ student.name }}</span></div>
            <button class="tog" [class.on]="student.isPresent" type="button">
              {{ student.isPresent ? 'حاضر' : 'غايب' }}
            </button>
          </li>
        }
      </ul>
    }

    <button class="addToggle" type="button" (click)="showAdd.set(!showAdd())">
      {{ showAdd() ? '× إلغاء' : '+ طالب جديد' }}
    </button>

    @if (showAdd()) {
      <div class="addCard">
        <input class="field" placeholder="اسم الطالب" [value]="newName()" (input)="newName.set(value($event))" />
        <input class="field" placeholder="رقم ولي الأمر (اختياري)" inputmode="tel" [value]="newPhone()" (input)="newPhone.set(value($event))" />
        <input class="field" placeholder="المصاريف الشهرية بالجنيه" inputmode="numeric" [value]="newFee()" (input)="newFee.set(value($event))" />
        <button class="btn primary" style="margin-top:0" type="button" [disabled]="saving()" (click)="addStudent()">ضيف الطالب</button>
      </div>
    }

    <button class="btn primary" type="button" [disabled]="saving() || students().length === 0" (click)="save()">
      {{ saving() ? 'بيتحفظ…' : 'حفظ الحصة' }}
    </button>

    @if (savedMessage()) {
      <div class="done">{{ savedMessage() }}</div>
    }
  `
})
export class SessionScreenComponent implements OnInit {
  readonly date = signal(todayIso());
  readonly students = signal<SessionStudent[]>([]);
  readonly groups = signal<TodayGroup[]>([]);
  readonly groupId = signal<string | null>(null);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly savedMessage = signal<string | null>(null);
  readonly showAdd = signal(false);
  readonly presentCount = computed(() => this.students().filter(student => student.isPresent).length);

  readonly newName = signal('');
  readonly newPhone = signal('');
  readonly newFee = signal('');

  constructor(private readonly api: ApiService, private readonly toast: ToastService) {}

  ngOnInit(): void {
    void this.load();
  }

  value(event: Event): string {
    return (event.target as HTMLInputElement).value;
  }

  onDateChange(event: Event): void {
    this.date.set(this.value(event));
    void this.load();
  }

  selectGroup(id: string): void {
    this.groupId.set(id);
    this.savedMessage.set(null);
    void this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      const session = await this.api.getSession(this.date(), this.groupId());
      this.students.set(session.students);
      this.groups.set(session.todayGroups);
      this.groupId.set(session.groupId);
    } catch (error) {
      this.toast.error((error as Error).message);
    } finally {
      this.loading.set(false);
    }
  }

  toggle(student: SessionStudent): void {
    this.students.update(list =>
      list.map(item => (item.id === student.id ? { ...item, isPresent: !item.isPresent } : item))
    );
    this.savedMessage.set(null);
  }

  async save(): Promise<void> {
    const groupId = this.groupId();
    if (!groupId) {
      this.toast.error('اختار المجموعة الأول.');
      return;
    }

    this.saving.set(true);
    try {
      const present = this.students().filter(student => student.isPresent).map(student => student.id);
      const session = await this.api.saveSession(groupId, this.date(), present);
      this.students.set(session.students);
      this.savedMessage.set(`اتحفظت: ${session.presentCount} حاضر و ${session.totalCount - session.presentCount} غايب.`);
    } catch (error) {
      this.toast.error((error as Error).message);
    } finally {
      this.saving.set(false);
    }
  }

  async addStudent(): Promise<void> {
    const name = this.newName().trim();
    if (!name) {
      this.toast.error('اكتب اسم الطالب.');
      return;
    }

    this.saving.set(true);
    try {
      const fee = Number(this.newFee() || 0);
      await this.api.addStudent(name, this.newPhone().trim() || null, Number.isFinite(fee) ? fee : 0, this.groupId());
      this.newName.set('');
      this.newPhone.set('');
      this.newFee.set('');
      this.showAdd.set(false);
      await this.load();
      this.toast.show('اتضاف الطالب.');
    } catch (error) {
      this.toast.error((error as Error).message);
    } finally {
      this.saving.set(false);
    }
  }
}
