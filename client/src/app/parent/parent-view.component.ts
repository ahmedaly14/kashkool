import { CommonModule } from '@angular/common';
import { Component, Input, OnInit, signal } from '@angular/core';
import { ApiService } from '../core/api.service';
import { ParentView } from '../core/models';

@Component({
  selector: 'app-parent-view',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="app">
      <div class="top">
        <div class="brand">كشكول<span>.</span></div>
        <div class="sub">صفحة ولي الأمر</div>
      </div>

      @if (error()) {
        <div class="empty">{{ error() }}</div>
      } @else if (!view()) {
        <div class="loading">بنفتح الصفحة…</div>
      } @else {
        @if (view(); as data) {
        <div class="card">
          <div class="who">
            <span class="nm">{{ data.studentName }}</span>
            <span class="meta">{{ data.groupName }}</span>
          </div>
        </div>

        <div class="stats">
          <div class="stat"><b>{{ data.owedThisMonth }}</b><small>مطلوب الشهر ده (جنيه)</small></div>
          <div class="stat"><b>{{ data.absences }}</b><small>غياب</small></div>
          <div class="stat"><b>{{ data.makeUps }}</b><small>حصص تعويض</small></div>
        </div>

        <div class="sectionTitle">الدرجات</div>
        @if (data.grades.length === 0) {
          <div class="empty">مفيش درجات مسجلة لسه.</div>
        } @else {
          <ul class="list">
            @for (grade of data.grades; track grade.title + grade.date) {
              <li class="item">
                <div class="who">
                  <span class="nm">{{ grade.title }}</span>
                  <span class="meta">{{ grade.date }}</span>
                </div>
                <div class="pill">{{ grade.score }} / {{ grade.maxScore }}</div>
              </li>
            }
          </ul>
        }

        <div class="sectionTitle">الحضور</div>
        @if (data.attendance.length === 0) {
          <div class="empty">مفيش حصص مسجلة لسه.</div>
        } @else {
          <ul class="list">
            @for (row of data.attendance; track row.date) {
              <li class="item">
                <div class="who"><span class="nm">{{ row.date }}</span></div>
                <div class="chip" [class.paid]="row.present" [class.due]="!row.present">
                  {{ row.present ? 'حاضر' : 'غايب' }}
                </div>
              </li>
            }
          </ul>
        }

        <div class="foot"><span class="linkBtn">الصفحة دي للعرض فقط</span></div>
        }
      }
    </div>
  `
})
export class ParentViewComponent implements OnInit {
  @Input({ required: true }) token!: string;

  readonly view = signal<ParentView | null>(null);
  readonly error = signal<string | null>(null);

  constructor(private readonly api: ApiService) {}

  ngOnInit(): void {
    void this.load();
  }

  async load(): Promise<void> {
    try {
      this.view.set(await this.api.getParentView(this.token));
    } catch (error) {
      this.error.set((error as Error).message);
    }
  }
}
