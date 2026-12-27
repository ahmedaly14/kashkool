import { Injectable, signal } from '@angular/core';
import { AuthResult, Balance, Exam, ExamDetail, Group, Money, MonthView, ParentView, SessionView, Student, StudentProgress } from './models';

const STORAGE_KEY = 'kashkool.auth';

/**
 * Thin client over the Kashkool API. Holds the JWT, refreshes it once on a 401
 * and re-issues the demo session when there is no stored token at all.
 */
@Injectable({ providedIn: 'root' })
export class ApiService {
  readonly workspaceName = signal('');
  private accessToken: string | null = null;
  private refreshToken: string | null = null;

  async ensureSession(): Promise<void> {
    if (this.accessToken) return;

    const stored = localStorage.getItem(STORAGE_KEY);
    if (stored) {
      try {
        const auth = JSON.parse(stored) as AuthResult;
        this.apply(auth);
        return;
      } catch {
        localStorage.removeItem(STORAGE_KEY);
      }
    }

    await this.startDemo();
  }

  async startDemo(): Promise<void> {
    const auth = await this.send<AuthResult>('POST', '/auth/demo');
    this.apply(auth);
  }

  getSession(date: string, groupId?: string | null): Promise<SessionView> {
    const suffix = groupId ? `?groupId=${groupId}` : '';
    return this.request<SessionView>('GET', `/sessions/${date}${suffix}`);
  }

  saveSession(groupId: string, date: string, presentStudentIds: string[]): Promise<SessionView> {
    return this.request<SessionView>('PUT', `/sessions/${date}`, { groupId, presentStudentIds });
  }

  getGroups(): Promise<Group[]> {
    return this.request<Group[]>('GET', '/groups');
  }

  createGroup(name: string, days: string[], startTime: string): Promise<Group> {
    return this.request<Group>('POST', '/groups', { name, days, startTime });
  }

  updateGroup(id: string, name: string, days: string[], startTime: string): Promise<Group> {
    return this.request<Group>('PUT', `/groups/${id}`, { name, days, startTime });
  }

  getExams(groupId?: string | null): Promise<Exam[]> {
    const suffix = groupId ? `?groupId=${groupId}` : '';
    return this.request<Exam[]>('GET', `/exams${suffix}`);
  }

  createExam(groupId: string, title: string, date: string, maxScore: number): Promise<Exam> {
    return this.request<Exam>('POST', '/exams', { groupId, title, date, maxScore });
  }

  getExam(id: string): Promise<ExamDetail> {
    return this.request<ExamDetail>('GET', `/exams/${id}`);
  }

  setGrade(examId: string, studentId: string, score: number | null): Promise<ExamDetail> {
    return this.request<ExamDetail>('PUT', `/exams/${examId}/grades`, { studentId, score });
  }

  getProgress(studentId: string): Promise<StudentProgress> {
    return this.request<StudentProgress>('GET', `/exams/students/${studentId}/progress`);
  }

  getMoney(year: number, month: number): Promise<Money> {
    return this.request<Money>('GET', `/money/${year}/${month}`);
  }

  getBalances(groupId?: string | null): Promise<Balance[]> {
    const suffix = groupId ? `?groupId=${groupId}` : '';
    return this.request<Balance[]>('GET', `/makeups/balances${suffix}`);
  }

  addMakeUp(studentId: string, date: string, note: string | null): Promise<unknown> {
    return this.request<unknown>('POST', '/makeups', { studentId, date, note });
  }

  getParentLink(studentId: string): Promise<{ token: string }> {
    return this.request<{ token: string }>('GET', `/students/${studentId}/link`);
  }

  async downloadReport(path: string): Promise<void> {
    await this.ensureSession();
    const response = await fetch(`/api${path}`, { headers: { Authorization: `Bearer ${this.accessToken}` } });
    if (!response.ok) throw new Error('مش قادر أجهّز التقرير.');
    const blob = await response.blob();
    const url = URL.createObjectURL(blob);

    // A real download rather than window.open: popup blockers drop blob tabs on mobile.
    const link = document.createElement('a');
    link.href = url;
    link.download = 'kashkool-report.pdf';
    document.body.appendChild(link);
    link.click();
    link.remove();
    setTimeout(() => URL.revokeObjectURL(url), 5000);
  }

  getParentView(token: string): Promise<ParentView> {
    return this.publicRequest<ParentView>(`/parent/${token}`);
  }

  private async publicRequest<T>(path: string): Promise<T> {
    const response = await fetch(`/api${path}`);
    if (!response.ok) {
      let message = 'الرابط مش صحيح أو اتوقف.';
      try {
        const problem = await response.json();
        if (problem?.error) message = problem.error;
      } catch {
        /* keep the default message */
      }
      throw new Error(message);
    }
    return (await response.json()) as T;
  }

  getStudents(): Promise<Student[]> {
    return this.request<Student[]>('GET', '/students');
  }

  addStudent(name: string, parentPhone: string | null, monthlyFee: number, groupId: string | null): Promise<Student> {
    return this.request<Student>('POST', '/students', { name, parentPhone, monthlyFee, groupId });
  }

  updateStudent(id: string, name: string, parentPhone: string | null, monthlyFee: number, groupId: string | null): Promise<Student> {
    return this.request<Student>('PUT', `/students/${id}`, { name, parentPhone, monthlyFee, groupId });
  }

  setParentPhone(studentId: string, parentPhone: string | null): Promise<Student> {
    return this.request<Student>('PUT', `/students/${studentId}/phone`, { parentPhone });
  }

  getMonth(year: number, month: number): Promise<MonthView> {
    return this.request<MonthView>('GET', `/payments/${year}/${month}`);
  }

  setPayment(year: number, month: number, studentId: string, paid: boolean): Promise<MonthView> {
    return this.request<MonthView>('PUT', `/payments/${year}/${month}/${studentId}`, { paid });
  }

  private async request<T>(method: string, path: string, body?: unknown): Promise<T> {
    await this.ensureSession();
    let response = await this.send<T>(method, path, body, true);

    if (response === null) {
      await this.refreshOrRestart();
      response = await this.send<T>(method, path, body, true);
    }

    return response as T;
  }

  /** Returns null when the API answered 401 so the caller can retry after a refresh. */
  private async send<T>(method: string, path: string, body?: unknown, withAuth = false): Promise<T> {
    const headers: Record<string, string> = { 'Content-Type': 'application/json' };
    if (withAuth && this.accessToken) headers['Authorization'] = `Bearer ${this.accessToken}`;

    const response = await fetch(`/api${path}`, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body)
    });

    if (response.status === 401 && withAuth) return null as T;

    if (!response.ok) {
      let message = 'حصل خطأ، جرّب تاني.';
      try {
        const problem = await response.json();
        if (problem?.error) message = problem.error;
      } catch {
        /* keep the default message */
      }
      throw new Error(message);
    }

    if (response.status === 204) return undefined as T;
    return (await response.json()) as T;
  }

  private async refreshOrRestart(): Promise<void> {
    if (!this.refreshToken) {
      await this.startDemo();
      return;
    }

    try {
      const response = await fetch('/api/auth/refresh', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ refreshToken: this.refreshToken })
      });

      if (!response.ok) throw new Error('refresh failed');
      this.apply((await response.json()) as AuthResult);
    } catch {
      localStorage.removeItem(STORAGE_KEY);
      this.accessToken = null;
      this.refreshToken = null;
      await this.startDemo();
    }
  }

  private apply(auth: AuthResult): void {
    this.accessToken = auth.accessToken;
    this.refreshToken = auth.refreshToken;
    this.workspaceName.set(auth.workspaceName);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(auth));
  }
}
