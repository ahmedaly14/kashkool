export interface Group {
  id: string;
  name: string;
  daysCsv: string;
  daysLabel: string;
  startTime: string;
  studentCount: number;
  isActive: boolean;
}

export interface TodayGroup {
  id: string;
  name: string;
  startTime: string;
  studentCount: number;
}

export interface Student {
  id: string;
  name: string;
  parentPhone: string | null;
  monthlyFee: number;
  isActive: boolean;
  groupId: string | null;
  groupName: string | null;
}

export interface SessionStudent {
  id: string;
  name: string;
  isPresent: boolean;
}

export interface SessionView {
  groupId: string;
  groupName: string;
  date: string;
  students: SessionStudent[];
  todayGroups: TodayGroup[];
  presentCount: number;
  totalCount: number;
}

export interface MonthRow {
  studentId: string;
  name: string;
  parentPhone: string | null;
  fee: number;
  paid: boolean;
  paidAmount: number;
}

export interface MonthView {
  year: number;
  month: number;
  totalExpected: number;
  totalCollected: number;
  totalOutstanding: number;
  rows: MonthRow[];
}

export interface Exam {
  id: string;
  groupId: string;
  title: string;
  date: string;
  maxScore: number;
  gradedCount: number;
  studentCount: number;
}

export interface GradeEntry {
  studentId: string;
  name: string;
  score: number | null;
}

export interface ExamDetail {
  exam: Exam;
  entries: GradeEntry[];
}

export interface ProgressPoint {
  date: string;
  title: string;
  score: number;
  maxScore: number;
  percent: number;
}

export interface StudentProgress {
  studentId: string;
  name: string;
  points: ProgressPoint[];
  averagePercent: number;
}

export interface ParentAttendance {
  date: string;
  present: boolean;
}

export interface ParentGrade {
  title: string;
  date: string;
  score: number;
  maxScore: number;
}

export interface ParentView {
  studentName: string;
  groupName: string;
  monthlyFee: number;
  owedThisMonth: number;
  absences: number;
  makeUps: number;
  attendance: ParentAttendance[];
  grades: ParentGrade[];
}

export interface GroupMoney {
  groupId: string;
  groupName: string;
  expected: number;
  collected: number;
}

export interface Money {
  year: number;
  month: number;
  expected: number;
  collected: number;
  outstanding: number;
  groups: GroupMoney[];
}

export interface Balance {
  studentId: string;
  name: string;
  absences: number;
  makeUps: number;
  sessionsOwed: number;
}

export interface AuthResult {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
  email: string;
  workspaceName: string;
}
