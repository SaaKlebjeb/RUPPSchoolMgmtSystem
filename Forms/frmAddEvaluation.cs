using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using SchoolManagementSystem.DataAccess;

namespace SchoolManagementSystem.Forms
{
    public class frmAddEvaluation : Form
    {
        public int SelectedStudentId { get; private set; }
        public string SelectedStudentName { get; private set; } = "";
        public string SelectedTerm { get; private set; } = "";
        public decimal AverageExamScore { get; private set; }
        public decimal AttendanceScore { get; private set; }
        public string Status { get; private set; } = "";
        public string Comments { get; private set; } = "";
        public List<EvaluationBatchItem> EvaluationItems { get; private set; } =
            new List<EvaluationBatchItem>();

        private const decimal EXAM_WEIGHT = 0.7m;
        private const decimal ATTENDANCE_WEIGHT = 0.3m;
        private const decimal MAX_ATTENDANCE_SCORE = 10.0m;
        private const decimal PASS_MARK = 50.0m;

        private readonly DataTable _candidates;

        private ComboBox cmbCandidate;
        private Label lblClass;
        private Label lblYear;
        private Label lblSubjectCount;
        private Label lblSubjects;
        private Label lblExamScoreValue;
        private NumericUpDown nudAttendance;
        private Label lblPreview;
        private ComboBox cmbStatus;
        private TextBox txtComments;
        private Button btnSave;
        private Button btnCancel;

        private CandidateItem CurrentCandidate => cmbCandidate.SelectedItem as CandidateItem;

        public frmAddEvaluation(DataTable candidates)
        {
            _candidates = candidates ?? new DataTable();
            BuildForm();
        }

        private void BuildForm()
        {
            Text = "Evaluate Student";
            Size = new Size(620, 590);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = Color.White;

            var pnlTitle = new Panel
            {
                Dock = DockStyle.Top,
                Height = 48,
                BackColor = Color.FromArgb(44, 62, 80)
            };
            pnlTitle.Controls.Add(new Label
            {
                Text = "Evaluate Student",
                Dock = DockStyle.Fill,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            });

            var pnlBtn = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 55,
                BackColor = Color.FromArgb(236, 240, 241)
            };

            btnSave = new Button
            {
                Text = "Save",
                Size = new Size(120, 36),
                Location = new Point(180, 10),
                BackColor = Color.FromArgb(39, 174, 96),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                DialogResult = DialogResult.OK
            };
            btnSave.FlatAppearance.BorderSize = 0;

            btnCancel = new Button
            {
                Text = "Cancel",
                Size = new Size(100, 36),
                Location = new Point(318, 10),
                BackColor = Color.FromArgb(127, 140, 141),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f),
                DialogResult = DialogResult.Cancel
            };
            btnCancel.FlatAppearance.BorderSize = 0;
            pnlBtn.Controls.AddRange(new Control[] { btnSave, btnCancel });

            var tbl = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                Padding = new Padding(24, 14, 24, 8),
                AutoScroll = true
            };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            Label SectionLbl(string text) => new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(41, 128, 185),
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 12, 0, 4)
            };

            Label FieldLbl(string text) => new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(60, 60, 60),
                Margin = new Padding(0, 4, 8, 4)
            };

            void AddSection(string text)
            {
                var label = SectionLbl(text);
                tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                tbl.Controls.Add(label);
                tbl.SetColumnSpan(label, 2);
            }

            void AddRow(string label, Control ctrl)
            {
                tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                tbl.Controls.Add(FieldLbl(label));
                tbl.Controls.Add(ctrl);
            }

            AddSection("Evaluation Batch");

            cmbCandidate = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9f),
                Margin = new Padding(0, 4, 0, 4)
            };
            foreach (DataRow row in _candidates.Rows)
            {
                int subjectCount = Convert.ToInt32(row["SubjectCount"]);
                string display = $"{row["StudentName"]}  ({row["Term"]})  -  {subjectCount} subject(s) ready";
                cmbCandidate.Items.Add(new CandidateItem
                {
                    StudentId = Convert.ToInt32(row["StudentID"]),
                    StudentName = row["StudentName"]?.ToString() ?? "",
                    Term = row["Term"]?.ToString() ?? "",
                    Class = row["Class"]?.ToString() ?? "",
                    AcademicYear = ExtractYear(row["Term"]?.ToString() ?? ""),
                    SubjectCount = subjectCount,
                    SubjectsList = row["SubjectsList"]?.ToString() ?? "",
                    AverageExamScore = Convert.ToDecimal(row["CalculatedExamScore"]),
                    Display = display
                });
            }
            cmbCandidate.DisplayMember = "Display";
            if (cmbCandidate.Items.Count > 0) cmbCandidate.SelectedIndex = 0;
            AddRow("Student :", cmbCandidate);

            lblClass = CreateValueLabel(Color.FromArgb(41, 128, 185));
            lblYear = CreateValueLabel(Color.FromArgb(142, 68, 173));
            lblSubjectCount = CreateValueLabel(Color.FromArgb(211, 84, 0));
            lblSubjects = new Label
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                MaximumSize = new Size(360, 0),
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(60, 60, 60),
                Margin = new Padding(0, 4, 0, 4)
            };

            AddRow("Class :", lblClass);
            AddRow("Academic Year :", lblYear);
            AddRow("Subjects :", lblSubjectCount);
            AddRow("Subject List :", lblSubjects);

            AddSection("Score Summary");

            var pnlInfo = new Panel
            {
                Dock = DockStyle.Fill,
                Height = 50,
                BackColor = Color.FromArgb(232, 245, 233),
                Margin = new Padding(0, 2, 0, 6)
            };
            pnlInfo.Controls.Add(new Label
            {
                Text = "Teacher can evaluate only when every enrolled subject already has score data.",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Italic),
                ForeColor = Color.FromArgb(39, 174, 96),
                Padding = new Padding(6, 0, 0, 0)
            });
            tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tbl.Controls.Add(pnlInfo);
            tbl.SetColumnSpan(pnlInfo, 2);

            lblExamScoreValue = CreateValueLabel(Color.FromArgb(41, 128, 185), 10f, true);
            AddRow("Average Exam (70%) :", lblExamScoreValue);

            nudAttendance = new NumericUpDown
            {
                Dock = DockStyle.Fill,
                Minimum = 0,
                Maximum = MAX_ATTENDANCE_SCORE,
                DecimalPlaces = 2,
                Font = new Font("Segoe UI", 9f),
                Margin = new Padding(0, 4, 0, 4)
            };
            AddRow("Attendance (0 - 10) :", nudAttendance);

            lblPreview = new Label
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.FromArgb(235, 245, 255),
                Padding = new Padding(10, 0, 0, 0),
                Margin = new Padding(0, 4, 0, 8),
                Height = 48
            };
            tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tbl.Controls.Add(lblPreview);
            tbl.SetColumnSpan(lblPreview, 2);

            AddSection("Status & Notes");

            cmbStatus = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9f),
                Margin = new Padding(0, 4, 0, 4)
            };
            cmbStatus.Items.AddRange(new object[] { "Completed", "Incomplete" });
            cmbStatus.SelectedIndex = 0;
            AddRow("Status :", cmbStatus);

            txtComments = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                Height = 60,
                Font = new Font("Segoe UI", 9f),
                Margin = new Padding(0, 4, 0, 4)
            };
            AddRow("Comments :", txtComments);

            Controls.Add(tbl);
            Controls.Add(pnlBtn);
            Controls.Add(pnlTitle);

            cmbCandidate.SelectedIndexChanged += (s, e) => RefreshInfo();
            nudAttendance.ValueChanged += (s, e) => UpdatePreview();
            btnSave.Click += btnSave_Click;

            AcceptButton = btnSave;
            CancelButton = btnCancel;

            RefreshInfo();
        }

        private static Label CreateValueLabel(Color color, float size = 9f, bool bold = false)
        {
            return new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = color,
                Margin = new Padding(0, 4, 0, 4)
            };
        }

        private static string ExtractYear(string term)
        {
            if (string.IsNullOrWhiteSpace(term)) return "";
            int spaceIndex = term.IndexOf(' ');
            return spaceIndex > 0 ? term.Substring(0, spaceIndex) : term;
        }

        private void RefreshInfo()
        {
            if (CurrentCandidate == null) return;

            lblClass.Text = CurrentCandidate.Class;
            lblYear.Text = CurrentCandidate.AcademicYear;
            lblSubjectCount.Text = $"{CurrentCandidate.SubjectCount} subject(s)";
            lblSubjects.Text = CurrentCandidate.SubjectsList;
            lblExamScoreValue.Text = $"{CurrentCandidate.AverageExamScore:0.##}  (average of all subjects)";
            lblExamScoreValue.ForeColor = CurrentCandidate.AverageExamScore >= PASS_MARK
                ? Color.FromArgb(39, 174, 96)
                : Color.FromArgb(192, 57, 43);

            UpdatePreview();
        }

        private void UpdatePreview()
        {
            decimal averageExam = CurrentCandidate?.AverageExamScore ?? 0m;
            decimal final = (averageExam * EXAM_WEIGHT) + ConvertAttendanceToWeightedPercent(nudAttendance.Value);
            bool passed = final >= PASS_MARK;

            lblPreview.Text = $"Final Score: {final:0.##}%    (Exam {averageExam:0.##}x70% + Att {nudAttendance.Value:0.##}/10x30%)\n" +
                              (passed ? "PASSED" : "FAILED") + $"   (need >= {PASS_MARK}%)";
            lblPreview.ForeColor = passed ? Color.DarkGreen : Color.DarkRed;
        }

        private static decimal ClampAttendanceScore(decimal attendanceScore)
        {
            if (attendanceScore < 0m) return 0m;
            if (attendanceScore > MAX_ATTENDANCE_SCORE) return MAX_ATTENDANCE_SCORE;
            return attendanceScore;
        }

        private static decimal ConvertAttendanceToWeightedPercent(decimal attendanceScore)
        {
            decimal normalizedAttendance = ClampAttendanceScore(attendanceScore) * 10m;
            return normalizedAttendance * ATTENDANCE_WEIGHT;
        }

        private DataTable LoadEvaluationDetails(int studentId, string term)
        {
            const string query = @"
SELECT
    e.EnrollmentID,
    sub.SubjectName,
    CAST(ROUND(ISNULL(AVG(CAST(sc.Score AS decimal(10,2))), 0), 2) AS decimal(10,2)) AS CalculatedExamScore,
    COUNT(sc.ScoreID) AS ScoreCount
FROM Enrollments e
INNER JOIN Subjects sub ON e.SubjectID = sub.SubjectID
LEFT JOIN Scores sc
       ON sc.StudentID = e.StudentID
      AND sc.SubjectID = e.SubjectID
WHERE e.StudentID = @StudentID
  AND e.Term = @Term
GROUP BY e.EnrollmentID, sub.SubjectName
ORDER BY sub.SubjectName";

            return DbHelper.ExecuteQuery(query, new[]
            {
                new SqlParameter("@StudentID", studentId),
                new SqlParameter("@Term", term)
            });
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (CurrentCandidate == null)
            {
                MessageBox.Show("Please select a student to evaluate.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
                return;
            }

            DataTable details = LoadEvaluationDetails(CurrentCandidate.StudentId, CurrentCandidate.Term);
            if (details.Rows.Count == 0)
            {
                MessageBox.Show("No enrollment details were found for the selected student.",
                    "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
                return;
            }

            foreach (DataRow row in details.Rows)
            {
                if (Convert.ToInt32(row["ScoreCount"]) <= 0)
                {
                    MessageBox.Show(
                        "This student still has subject(s) without scores. Please complete all scores first.",
                        "Scores Incomplete", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    DialogResult = DialogResult.None;
                    return;
                }
            }

            SelectedStudentId = CurrentCandidate.StudentId;
            SelectedStudentName = CurrentCandidate.StudentName;
            SelectedTerm = CurrentCandidate.Term;
            AverageExamScore = CurrentCandidate.AverageExamScore;
            AttendanceScore = ClampAttendanceScore(nudAttendance.Value);
            Status = cmbStatus.Text;
            Comments = txtComments.Text.Trim();
            EvaluationItems = new List<EvaluationBatchItem>();

            foreach (DataRow row in details.Rows)
            {
                EvaluationItems.Add(new EvaluationBatchItem
                {
                    EnrollmentId = Convert.ToInt32(row["EnrollmentID"]),
                    SubjectName = row["SubjectName"]?.ToString() ?? "",
                    ExamScore = Convert.ToDecimal(row["CalculatedExamScore"])
                });
            }
        }

        private class CandidateItem
        {
            public int StudentId { get; set; }
            public string StudentName { get; set; }
            public string Term { get; set; }
            public string Class { get; set; }
            public string AcademicYear { get; set; }
            public int SubjectCount { get; set; }
            public string SubjectsList { get; set; }
            public decimal AverageExamScore { get; set; }
            public string Display { get; set; }
            public override string ToString() => Display;
        }

        public class EvaluationBatchItem
        {
            public int EnrollmentId { get; set; }
            public string SubjectName { get; set; }
            public decimal ExamScore { get; set; }
        }
    }
}
