import { CommonModule } from '@angular/common';
import { Component, OnInit, signal } from '@angular/core';
import { ApiService } from '../core/api.service';
import { Exam, ExamDetail, Group, Student, StudentProgress } from '../core/models';
import { ToastService } from '../core/toast.service';

function todayIso(): string {
  const now = new Date();
  const offset = now.getTimezoneOffset() * 60_000;
  return new Date(now.getTime() - offset).toISOString().slice(0, 10);
}

@Component({
  selector: 'app-exams-screen',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="chips">
      @for (group of groups(); track group.id) {
        <button class="gchip" type="button" [class.active]="group.id === groupId()" (click)="selectGroup(group.id)">
          {{ group.name }}
        </button>
      }
    </div>

    <div class="card row" style="margin-top:10px">
      <button class="seg" type="button" [class.active]="mode() === 'exams'" (click)="mode.set('exams')">الامتحانات</button>
      <button class="seg" type="button" [class.active]="mode() === 'progress'" (click)="mode.set('progress')">تقدم طالب</button>
    </div>

    @if (mode() === 'exams') {
      @if (detail(); as exam) {
        <div class="card" style="margin-top:10px">
          <div class="row">
            <div class="who">
              <span class="nm">{{ exam.exam.title }}</span>
              <span class="meta">من {{ exam.exam.maxScore }} · {{ exam.exam.date }}</span>
            </div>
            <button class="chip due" type="button" (click)="closeDetail()">رجوع</button>
          </div>
        </div>
        <ul class="list">
          @for (entry of exam.entries; track entry.studentId) {
            <li class="item">
              <div class="who"><span class="nm">{{ entry.name }}</span></div>
              <input
                class="score"
                type="number"
                inputmode="decimal"
                [value]="entry.score ?? ''"
                (change)="setScore(entry.studentId, $event)"
                placeholder="—" />
            </li>
          }
        </ul>
        @if (exam.entries.length === 0) {
          <div class="empty">مفيش طلبة في المجموعة دي.</div>
        }
      } @else {
        <ul class="list">
          @for (exam of exams(); track exam.id) {
            <li class="item" (click)="openExam(exam.id)">
              <div class="who">
                <span class="nm">{{ exam.title }}</span>
                <span class="meta">{{ exam.date }} · {{ exam.gradedCount }}/{{ exam.studentCount }} مصحح</span>
              </div>
              <button class="chip paid" type="button">صحح</button>
            </li>
          }
        </ul>
        @if (exams().length === 0) {
          <div class="empty">مفيش امتحانات لسه.</div>
        }

        <button class="addToggle" type="button" (click)="showAdd.set(!showAdd())">
          {{ showAdd() ? '× إلغاء' : '+ امتحان جديد' }}
        </button>
        @if (showAdd()) {
          <div class="addCard">
            <input class="field" placeholder="اسم الامتحان" [value]="title()" (input)="title.set(value($event))" />
            <input class="field" type="date" [value]="examDate()" (change)="examDate.set(value($event))" />
            <input class="field" placeholder="الدرجة النهائية" inputmode="numeric" [value]="maxScore()" (input)="maxScore.set(value($event))" />
            <button class="btn primary" style="margin-top:0" type="button" (click)="createExam()">حفظ الامتحان</button>
          </div>
        }
      }
    } @else {
      <div class="addCard" style="margin-top:10px">
        <select class="field" [value]="studentId()" (change)="pickStudent($event)">
          <option value="">اختار طالب</option>
          @for (student of students(); track student.id) {
            <option [value]="student.id">{{ student.name }}</option>
          }
        </select>
      </div>

      @if (progress(); as p) {
        <div class="card" style="margin-top:10px">
          <div class="row">
            <div class="who"><span class="nm">{{ p.name }}</span></div>
            <div class="pill">متوسط {{ p.averagePercent }}%</div>
          </div>
        </div>
        <ul class="list">
          @for (point of p.points; track point.title + point.date) {
            <li class="item">
              <div class="who">
                <span class="nm">{{ point.title }}</span>
                <span class="meta">{{ point.date }}</span>
              </div>
              <div class="pill">{{ point.score }} / {{ point.maxScore }} · {{ point.percent }}%</div>
            </li>
          }
        </ul>
        @if (p.points.length === 0) {
          <div class="empty">مفيش درجات مسجلة للطالب ده.</div>
        }
      }
    }
  `
})
export class ExamsScreenComponent implements OnInit {
  readonly groups = signal<Group[]>([]);
  readonly groupId = signal<string | null>(null);
  readonly exams = signal<Exam[]>([]);
  readonly detail = signal<ExamDetail | null>(null);
  readonly students = signal<Student[]>([]);
  readonly progress = signal<StudentProgress | null>(null);
  readonly studentId = signal<string>('');
  readonly mode = signal<'exams' | 'progress'>('exams');
  readonly showAdd = signal(false);
  readonly title = signal('');
  readonly examDate = signal(todayIso());
  readonly maxScore = signal('20');

  constructor(private readonly api: ApiService, private readonly toast: ToastService) {}

  ngOnInit(): void {
    void this.loadGroups();
  }

  value(event: Event): string {
    return (event.target as HTMLInputElement).value;
  }

  async loadGroups(): Promise<void> {
    try {
      const groups = await this.api.getGroups();
      this.groups.set(groups);
      if (!this.groupId() && groups.length > 0) this.groupId.set(groups[0].id);
      await Promise.all([this.loadExams(), this.loadStudents()]);
    } catch (error) {
      this.toast.error((error as Error).message);
    }
  }

  async loadExams(): Promise<void> {
    try {
      this.exams.set(await this.api.getExams(this.groupId()));
    } catch (error) {
      this.toast.error((error as Error).message);
    }
  }

  async loadStudents(): Promise<void> {
    try {
      this.students.set(await this.api.getStudents());
    } catch (error) {
      this.toast.error((error as Error).message);
    }
  }

  selectGroup(id: string): void {
    this.groupId.set(id);
    this.detail.set(null);
    this.progress.set(null);
    void this.loadExams();
  }

  async openExam(id: string): Promise<void> {
    try {
      this.detail.set(await this.api.getExam(id));
    } catch (error) {
      this.toast.error((error as Error).message);
    }
  }

  closeDetail(): void {
    this.detail.set(null);
    void this.loadExams();
  }

  async setScore(studentId: string, event: Event): Promise<void> {
    const exam = this.detail();
    if (!exam) return;
    const raw = (event.target as HTMLInputElement).value;
    const score = raw === '' ? null : Number(raw);

    try {
      this.detail.set(await this.api.setGrade(exam.exam.id, studentId, score));
      this.toast.show('اتحفظت الدرجة.');
    } catch (error) {
      this.toast.error((error as Error).message);
    }
  }

  async createExam(): Promise<void> {
    const groupId = this.groupId();
    if (!groupId) {
      this.toast.error('اختار المجموعة الأول.');
      return;
    }
    const title = this.title().trim();
    const maxScore = Number(this.maxScore());
    if (!title) {
      this.toast.error('اكتب اسم الامتحان.');
      return;
    }

    try {
      await this.api.createExam(groupId, title, this.examDate(), Number.isFinite(maxScore) ? maxScore : 20);
      this.title.set('');
      this.showAdd.set(false);
      await this.loadExams();
      this.toast.show('اتضاف الامتحان.');
    } catch (error) {
      this.toast.error((error as Error).message);
    }
  }

  async pickStudent(event: Event): Promise<void> {
    const id = (event.target as HTMLSelectElement).value;
    this.studentId.set(id);
    if (!id) {
      this.progress.set(null);
      return;
    }
    try {
      this.progress.set(await this.api.getProgress(id));
    } catch (error) {
      this.toast.error((error as Error).message);
    }
  }
}
