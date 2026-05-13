using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using SchoolManagementSystem.DataAccess;

namespace SchoolManagementSystem.Forms
{
    public partial class ucDashboard : UserControl
    {
        public string UserRole { get; set; } = "";

        private int _totalStudents = 0;
        private int _totalSubjects = 0;
        private int _totalEnrollments = 0;
        private int _totalPassed = 0;      // ← Now: count of STUDENTS who passed (not subjects)
        private int _totalFailed = 0;      // ← Now: count of STUDENTS who failed (not subjects)
        private int _totalEvaluated = 0;   // ← NEW: total unique students with evaluations
        private int _enrolled = 0;
        private int _notEnrolled = 0;

        public ucDashboard()
        {
            InitializeComponent();
        }

        // ════════════════════════════════════════════════════════════════════
        // LOAD
        // ════════════════════════════════════════════════════════════════════
        private void ucDashboard_Load(object sender, EventArgs e)
        {
            this.BackColor = Color.FromArgb(245, 247, 250);
            this.AutoScroll = true;
            this.HorizontalScroll.Maximum = 0;
            this.AutoScrollMinSize = new Size(0, 600);
            BuildDashboard();
            LoadAllData();
        }

        // ════════════════════════════════════════════════════════════════════
        // BUILD ENTIRE DASHBOARD UI
        // ════════════════════════════════════════════════════════════════════
        private void BuildDashboard()
        {
            this.Controls.Clear();

            var root = new TableLayoutPanel
            {
                Location = new Point(0, 0),
                Width = this.ClientSize.Width,
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
                ColumnCount = 1,
                RowCount = 5,
                BackColor = Color.FromArgb(245, 247, 250),
                Padding = new Padding(16, 12, 16, 12),
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };

            this.Resize += (s, ev) => root.Width = this.ClientSize.Width;

            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));   // header
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));  // stat cards
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 130));  // progress
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 350));  // grids
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));   // bottom pad
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            this.Controls.Add(root);

            // ── Row 0: Header ──────────────────────────────────────────────
            var pnlHeader = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

            pnlHeader.Controls.Add(MakeLabel(
                "📊  School Management Dashboard",
                new Point(0, 2), new Size(700, 34),
                new Font("Segoe UI", 15f, FontStyle.Bold),
                Color.FromArgb(30, 60, 120)));

            pnlHeader.Controls.Add(MakeLabel(
                DateTime.Now.ToString("dddd, dd MMMM yyyy"),
                new Point(0, 40), new Size(500, 20),
                new Font("Segoe UI", 9f), Color.Gray));

            var btnRefresh = new Button
            {
                Text = "🔄  Refresh",
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Size = new Size(110, 30),
                BackColor = Color.FromArgb(41, 128, 185),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            pnlHeader.Layout += (s, ev) =>
                btnRefresh.Location = new Point(pnlHeader.Width - btnRefresh.Width, 30);
            btnRefresh.FlatAppearance.BorderSize = 0;
            btnRefresh.Click += (s, ev) => { BuildDashboard(); LoadAllData(); };
            pnlHeader.Controls.Add(btnRefresh);

            root.Controls.Add(pnlHeader, 0, 0);

            // ── Row 1: 5 Stat cards ────────────────────────────────────────
            var cardRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            for (int i = 0; i < 5; i++)
                cardRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
            cardRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            AddStatCardTo(cardRow, 0, "👥 Total Students", "0", Color.FromArgb(41, 128, 185), "lblStudents");
            AddStatCardTo(cardRow, 1, "📚 Total Subjects", "0", Color.FromArgb(39, 174, 96), "lblSubjects");
            AddStatCardTo(cardRow, 2, "📋 Enrollments", "0", Color.FromArgb(142, 68, 173), "lblEnrollments");
            AddStatCardTo(cardRow, 3, "✅ Passed", "0", Color.FromArgb(26, 188, 156), "lblPassed");
            AddStatCardTo(cardRow, 4, "❌ Failed", "0", Color.FromArgb(231, 76, 60), "lblFailed");

            root.Controls.Add(cardRow, 0, 1);

            // ── Row 2: Progress panels ─────────────────────────────────────
            var progressRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            progressRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            progressRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));
            progressRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var pnlEnroll = MakeSectionPanel(0, 0, 0, 0, "📌  Enrollment Status", "pnlEnrollContent");
            pnlEnroll.Dock = DockStyle.Fill;
            pnlEnroll.Margin = new Padding(0, 0, 8, 0);

            var pnlPass = MakeSectionPanel(0, 0, 0, 0, "📈  Pass / Fail Rate", "pnlPassContent");
            pnlPass.Dock = DockStyle.Fill;
            pnlPass.Margin = new Padding(8, 0, 0, 0);

            progressRow.Controls.Add(pnlEnroll, 0, 0);
            progressRow.Controls.Add(pnlPass, 1, 0);
            root.Controls.Add(progressRow, 0, 2);

            // ── Row 3: Recent evaluations + Not enrolled ───────────────────
            var bottomRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));
            bottomRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var pnlRecent = MakeSectionPanel(0, 0, 0, 0, "🕐  Recent Evaluations (Last 8)", "pnlRecentContent");
            pnlRecent.Dock = DockStyle.Fill;
            pnlRecent.Margin = new Padding(0, 0, 8, 0);

            var dgvRecent = new DataGridView
            {
                Name = "dgvRecent",
                Dock = DockStyle.Fill,
                Margin = new Padding(0),
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                Font = new Font("Segoe UI", 8.5f),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                GridColor = Color.FromArgb(230, 230, 230)
            };
            dgvRecent.DefaultCellStyle.BackColor = Color.White;
            dgvRecent.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 250, 255);
            dgvRecent.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(52, 73, 94);
            dgvRecent.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvRecent.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            dgvRecent.EnableHeadersVisualStyles = false;
            dgvRecent.DataError += (s, ev) => ev.ThrowException = false;

            var recentContent = pnlRecent.Controls.OfType<Panel>()
                .FirstOrDefault(p => p.Name == "pnlRecentContent");
            (recentContent ?? pnlRecent).Controls.Add(dgvRecent);
            bottomRow.Controls.Add(pnlRecent, 0, 0);

            var pnlNotEnrolled = MakeSectionPanel(0, 0, 0, 0, "⚠️  Students Not Yet Enrolled", "pnlNotEnrolledContent");
            pnlNotEnrolled.Dock = DockStyle.Fill;
            pnlNotEnrolled.Margin = new Padding(8, 10, 0, 0);

            var lstNotEnrolled = new ListBox
            {
                Name = "lstNotEnrolled",
                Dock = DockStyle.Fill,
                Margin = new Padding(0),
                Font = new Font("Segoe UI", 9.5f),
                BorderStyle = BorderStyle.None,
                BackColor = Color.White
            };
            var notEnrolledContent = pnlNotEnrolled.Controls.OfType<Panel>()
                .FirstOrDefault(p => p.Name == "pnlNotEnrolledContent");
            (notEnrolledContent ?? pnlNotEnrolled).Controls.Add(lstNotEnrolled);
            bottomRow.Controls.Add(pnlNotEnrolled, 1, 0);

            root.Controls.Add(bottomRow, 0, 3);
        }

        // ── Stat-card helper ───────────────────────────────────────────────
        private void AddStatCardTo(TableLayoutPanel parent, int col,
                                    string title, string value, Color color, string valName)
        {
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(4),
                BackColor = color
            };

            var lblVal = new Label
            {
                Name = valName,
                Text = value,
                Dock = DockStyle.Top,
                Height = 52,
                Padding = new Padding(10, 6, 0, 0),
                Font = new Font("Segoe UI", 26f, FontStyle.Bold),
                ForeColor = Color.White
            };

            var lblTitle = new Label
            {
                Text = title,
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 0, 0, 6),
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(220, Color.White)
            };

            card.Controls.Add(lblTitle);
            card.Controls.Add(lblVal);
            RoundCorners(card, 10);
            parent.Controls.Add(card, col, 0);
        }

        // ════════════════════════════════════════════════════════════════════
        // LOAD DATA
        // ════════════════════════════════════════════════════════════════════
        private void LoadAllData()
        {
            try
            {
                LoadStatCards();
                LoadProgressBars();
                LoadRecentEvaluations();
                LoadNotEnrolledStudents();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Dashboard error: " + ex.Message,
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // STEP 1: FIXED — LoadStatCards now counts STUDENTS (not subjects)
        // ════════════════════════════════════════════════════════════════════
        private void LoadStatCards()
        {
            // ── Basic counts ───────────────────────────────────────────────
            _totalStudents = Convert.ToInt32(
                DbHelper.ExecuteScalar("SELECT COUNT(*) FROM Students") ?? 0);
            _totalSubjects = Convert.ToInt32(
                DbHelper.ExecuteScalar("SELECT COUNT(*) FROM Subjects") ?? 0);
            _totalEnrollments = Convert.ToInt32(
                DbHelper.ExecuteScalar("SELECT COUNT(*) FROM Enrollments") ?? 0);

            // ── STEP 1A: Get Pass/Fail per STUDENT (grouped by StudentID + Term)
            // This matches ucEvaluation's grouping logic exactly
            DataTable dtStudentResults = DbHelper.ExecuteQuery(@"
                SELECT
                    s.StudentID,
                    s.FullName,
                    e.Term,
                    CAST(ROUND(AVG(CAST(
                        (ev.Score * 0.7) +
                        ((CASE
                            WHEN ev.AttendanceScore > 10 THEN 10
                            WHEN ev.AttendanceScore < 0 THEN 0
                            ELSE ev.AttendanceScore
                        END * 10) * 0.3)
                    AS decimal(10,2))), 2) AS decimal(10,2)) AS FinalScore
                FROM Evaluations ev
                INNER JOIN Enrollments e ON ev.EnrollmentID = e.EnrollmentID
                INNER JOIN Students s ON e.StudentID = s.StudentID
                GROUP BY s.StudentID, s.FullName, e.Term
                HAVING COUNT(*) > 0");

            // ── STEP 1B: Count unique students who passed vs failed
            // A student appears once per term. We count each student-term as one result.
            _totalPassed = 0;
            _totalFailed = 0;
            _totalEvaluated = dtStudentResults.Rows.Count;

            foreach (DataRow row in dtStudentResults.Rows)
            {
                decimal finalScore = row["FinalScore"] != DBNull.Value
                    ? Convert.ToDecimal(row["FinalScore"])
                    : 0m;

                if (finalScore >= 50m)
                    _totalPassed++;
                else
                    _totalFailed++;
            }

            // ── Enrollment counts ──────────────────────────────────────────
            _enrolled = Convert.ToInt32(
                DbHelper.ExecuteScalar("SELECT COUNT(DISTINCT StudentID) FROM Enrollments") ?? 0);
            _notEnrolled = _totalStudents - _enrolled;

            // ── Update UI ──────────────────────────────────────────────────
            SetLabel("lblStudents", _totalStudents.ToString());
            SetLabel("lblSubjects", _totalSubjects.ToString());
            SetLabel("lblEnrollments", _totalEnrollments.ToString());
            SetLabel("lblPassed", _totalPassed.ToString());
            SetLabel("lblFailed", _totalFailed.ToString());
        }

        // ════════════════════════════════════════════════════════════════════
        // STEP 2: FIXED — LoadProgressBars uses student-based percentages
        // ════════════════════════════════════════════════════════════════════
        private void LoadProgressBars()
        {
            // ── Enrollment Progress ────────────────────────────────────────
            var pnlE = FindByName("pnlEnrollContent") as Panel;
            if (pnlE != null)
            {
                pnlE.Controls.Clear();
                double pctEnrolled = _totalStudents > 0
                    ? (double)_enrolled / _totalStudents : 0;
                double pctNot = _totalStudents > 0
                    ? (double)_notEnrolled / _totalStudents : 0;

                AddProgressRow(pnlE,
                    $"Enrolled: {_enrolled} of {_totalStudents} students  ({(int)(pctEnrolled * 100)}%)",
                    pctEnrolled, Color.FromArgb(39, 174, 96), 8);
                AddProgressRow(pnlE,
                    $"Not Enrolled: {_notEnrolled} students  ({(int)(pctNot * 100)}%)",
                    pctNot, Color.FromArgb(231, 76, 60), 56);
            }

            // ── STEP 2A: Pass/Fail Progress — based on total evaluated students
            var pnlP = FindByName("pnlPassContent") as Panel;
            if (pnlP != null)
            {
                pnlP.Controls.Clear();

                // Use _totalEvaluated as denominator (not _totalPassed + _totalFailed)
                // This ensures percentages are based on all students who have evaluations
                int totalEvaluated = _totalEvaluated;
                double pctPassed = totalEvaluated > 0 ? (double)_totalPassed / totalEvaluated : 0;
                double pctFailed = totalEvaluated > 0 ? (double)_totalFailed / totalEvaluated : 0;

                // STEP 2B: Match the image format exactly
                // "Passed: 3 (75%)"  and  "Failed: 1 (25%)"
                AddProgressRow(pnlP,
                    $"Passed: {_totalPassed} ({(int)(pctPassed * 100)}%)",
                    pctPassed, Color.FromArgb(26, 188, 156), 8);
                AddProgressRow(pnlP,
                    $"Failed: {_totalFailed} ({(int)(pctFailed * 100)}%)",
                    pctFailed, Color.FromArgb(231, 76, 60), 56);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // STEP 3: FIXED — LoadRecentEvaluations uses same grouping as ucEvaluation
        // ════════════════════════════════════════════════════════════════════
        private void LoadRecentEvaluations()
        {
            // Same query as ucEvaluation — one row per student per term
            DataTable dt = DbHelper.ExecuteQuery(@"
                SELECT TOP 8
                    s.FullName   AS Student,
                    e.Term,
                    MAX(ISNULL(e.Class, s.Class))  AS Class,
                    COUNT(*)                        AS Subjects,
                    CAST(ROUND(AVG(CAST(ev.Score AS decimal(10,2))), 1)
                         AS decimal(10,1))          AS ExamScore,
                    CAST(ROUND(AVG(CAST(
                        CASE
                            WHEN ev.AttendanceScore > 10 THEN 10
                            WHEN ev.AttendanceScore < 0  THEN 0
                            ELSE ev.AttendanceScore
                        END AS decimal(10,2))), 1)
                         AS decimal(10,1))          AS AttScore,
                    CAST(ROUND(AVG(CAST(
                        (ev.Score * 0.7) +
                        ((CASE
                            WHEN ev.AttendanceScore > 10 THEN 10
                            WHEN ev.AttendanceScore < 0  THEN 0
                            ELSE ev.AttendanceScore
                        END * 10) * 0.3)
                    AS decimal(10,2))), 1)
                         AS decimal(10,1))          AS FinalScore,
                    CASE
                        WHEN AVG(CAST(
                            (ev.Score * 0.7) +
                            ((CASE
                                WHEN ev.AttendanceScore > 10 THEN 10
                                WHEN ev.AttendanceScore < 0  THEN 0
                                ELSE ev.AttendanceScore
                            END * 10) * 0.3)
                        AS decimal(10,2))) >= 50
                        THEN 'PASSED' ELSE 'FAILED'
                    END                             AS Result,
                    CONVERT(VARCHAR(10), MAX(ev.EvaluationDate), 103) AS [Date]
                FROM  Evaluations ev
                INNER JOIN Enrollments e ON ev.EnrollmentID = e.EnrollmentID
                INNER JOIN Students    s ON e.StudentID     = s.StudentID
                GROUP BY s.StudentID, s.FullName, e.Term
                ORDER BY MAX(ev.EvaluationDate) DESC");

            var dgv = FindByName("dgvRecent") as DataGridView;
            if (dgv == null) return;

            dgv.Columns.Clear();
            dgv.AutoGenerateColumns = true;
            dgv.DataSource = dt;

            // Column headers
            if (dgv.Columns.Contains("Student")) dgv.Columns["Student"].HeaderText = "Student Name";
            if (dgv.Columns.Contains("Term")) dgv.Columns["Term"].HeaderText = "Term";
            if (dgv.Columns.Contains("Class")) dgv.Columns["Class"].HeaderText = "Class";
            if (dgv.Columns.Contains("Subjects")) dgv.Columns["Subjects"].HeaderText = "Subjects";
            if (dgv.Columns.Contains("ExamScore")) dgv.Columns["ExamScore"].HeaderText = "Avg Exam";
            if (dgv.Columns.Contains("AttScore")) dgv.Columns["AttScore"].HeaderText = "Att (/10)";
            if (dgv.Columns.Contains("FinalScore")) dgv.Columns["FinalScore"].HeaderText = "Final (%)";
            if (dgv.Columns.Contains("Result")) dgv.Columns["Result"].HeaderText = "Result";
            if (dgv.Columns.Contains("Date")) dgv.Columns["Date"].HeaderText = "Date";

            // Column widths
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            void FW(string n, float w)
            {
                if (dgv.Columns.Contains(n)) dgv.Columns[n].FillWeight = w;
            }
            FW("Student", 130); FW("Term", 100); FW("Class", 80);
            FW("Subjects", 60); FW("ExamScore", 80); FW("AttScore", 75);
            FW("FinalScore", 80); FW("Result", 80); FW("Date", 85);

            // Center numeric / result columns
            foreach (string col in new[] { "Subjects", "ExamScore", "AttScore", "FinalScore", "Result" })
                if (dgv.Columns.Contains(col))
                    dgv.Columns[col].DefaultCellStyle.Alignment =
                        DataGridViewContentAlignment.MiddleCenter;

            dgv.CellFormatting -= DgvRecent_CellFormatting;
            dgv.CellFormatting += DgvRecent_CellFormatting;
        }

        private void DgvRecent_CellFormatting(object sender,
            DataGridViewCellFormattingEventArgs e)
        {
            var dgv = sender as DataGridView;
            if (dgv == null || e.RowIndex < 0 || e.ColumnIndex < 0) return;

            string col = dgv.Columns[e.ColumnIndex].Name;

            // Final Score: format as % with pass/fail colour
            if (col == "FinalScore")
            {
                if (e.Value != null && e.Value != DBNull.Value)
                {
                    decimal val = Convert.ToDecimal(e.Value);
                    e.Value = $"{val:0.#}%";
                    e.FormattingApplied = true;
                    e.CellStyle.ForeColor = val >= 50 ? Color.DarkGreen : Color.DarkRed;
                    e.CellStyle.Font = new Font(dgv.Font, FontStyle.Bold);
                }
                return;
            }

            // Exam / Attendance Score: plain number
            if (col == "ExamScore" || col == "AttScore")
            {
                if (e.Value != null && e.Value != DBNull.Value)
                {
                    decimal val = Convert.ToDecimal(e.Value);
                    e.Value = $"{val:0.#}";
                    e.FormattingApplied = true;
                }
                return;
            }

            // Result badge: green / red background
            if (col == "Result")
            {
                string val = e.Value?.ToString();
                e.CellStyle.Font = new Font(dgv.Font, FontStyle.Bold);
                if (val == "PASSED")
                {
                    e.CellStyle.ForeColor = Color.DarkGreen;
                    e.CellStyle.BackColor = Color.FromArgb(220, 255, 220);
                }
                else
                {
                    e.CellStyle.ForeColor = Color.DarkRed;
                    e.CellStyle.BackColor = Color.FromArgb(255, 220, 220);
                }
                return;
            }
        }

        private void LoadNotEnrolledStudents()
        {
            DataTable dt = DbHelper.ExecuteQuery(@"
                SELECT FullName FROM Students
                WHERE StudentID NOT IN (SELECT DISTINCT StudentID FROM Enrollments)
                ORDER BY FullName");

            var lst = FindByName("lstNotEnrolled") as ListBox;
            if (lst == null) return;

            lst.Items.Clear();
            if (dt.Rows.Count == 0)
            {
                lst.ForeColor = Color.DarkGreen;
                lst.Items.Add("✅  All students are enrolled!");
            }
            else
            {
                lst.ForeColor = Color.DarkRed;
                foreach (DataRow row in dt.Rows)
                    lst.Items.Add($"⚠  {row["FullName"]}");
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // UI BUILDER HELPERS (unchanged)
        // ════════════════════════════════════════════════════════════════════
        private void AddStatCard(string title, string value, Color color,
                                 int x, int y, string valName)
        {
            var card = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(162, 100),
                BackColor = color
            };

            var lblVal = new Label
            {
                Name = valName,
                Text = value,
                Location = new Point(12, 10),
                Size = new Size(138, 50),
                Font = new Font("Segoe UI", 28f, FontStyle.Bold),
                ForeColor = Color.White
            };

            var lblTitle = new Label
            {
                Text = title,
                Location = new Point(12, 62),
                Size = new Size(138, 30),
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(220, Color.White)
            };

            card.Controls.Add(lblVal);
            card.Controls.Add(lblTitle);
            RoundCorners(card, 10);
            Controls.Add(card);
        }

        private Panel MakeSectionPanel(int x, int y, int w, int h,
                                string title, string contentName)
        {
            var pnl = new Panel
            {
                BackColor = Color.White
            };
            RoundCorners(pnl, 8);

            var strip = new Panel
            {
                Dock = DockStyle.Top,
                Height = 30,
                BackColor = Color.FromArgb(52, 73, 94)
            };
            strip.Controls.Add(new Label
            {
                Text = title,
                Location = new Point(10, 6),
                Size = new Size(600, 20),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.White
            });
            if (!string.IsNullOrEmpty(contentName))
            {
                var content = new Panel
                {
                    Name = contentName,
                    Dock = DockStyle.Fill,
                    Padding = new Padding(6),
                    BackColor = Color.White
                };
                pnl.Controls.Add(content);
            }

            var topGap = new Panel { Dock = DockStyle.Top, Height = 4, BackColor = Color.White };
            pnl.Controls.Add(topGap);
            pnl.Controls.Add(strip);

            return pnl;
        }

        private void AddProgressRow(Panel parent, string text,
                                    double pct, Color color, int y)
        {
            int barW = parent.Width - 10;
            int filled = (int)(barW * Math.Min(pct, 1.0));

            parent.Controls.Add(new Label
            {
                Text = text,
                Location = new Point(0, y),
                Size = new Size(barW, 18),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(50, 50, 50)
            });

            var bg = new Panel
            {
                Location = new Point(0, y + 20),
                Size = new Size(barW, 14),
                BackColor = Color.FromArgb(210, 210, 210)
            };
            RoundCorners(bg, 6);

            if (filled > 4)
            {
                var fill = new Panel
                {
                    Location = new Point(0, 0),
                    Size = new Size(filled, 14),
                    BackColor = color
                };
                bg.Controls.Add(fill);
            }

            parent.Controls.Add(bg);
        }

        private void RoundCorners(Panel pnl, int radius)
        {
            pnl.Paint += (s, e) =>
            {
                var p = s as Panel;
                if (p == null) return;
                using (var path = new GraphicsPath())
                {
                    int r = radius;
                    path.AddArc(0, 0, r, r, 180, 90);
                    path.AddArc(p.Width - r, 0, r, r, 270, 90);
                    path.AddArc(p.Width - r, p.Height - r, r, r, 0, 90);
                    path.AddArc(0, p.Height - r, r, r, 90, 90);
                    path.CloseAllFigures();
                    p.Region = new Region(path);
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var pen = new Pen(Color.FromArgb(180, 180, 180), 1))
                        e.Graphics.DrawPath(pen, path);
                }
            };
        }

        private Label MakeLabel(string text, Point loc, Size size,
                                Font font, Color color)
        {
            return new Label
            {
                Text = text,
                Location = loc,
                Size = size,
                Font = font,
                ForeColor = color
            };
        }

        private void SetLabel(string name, string value)
        {
            var ctrl = FindByName(name);
            if (ctrl is Label lbl) lbl.Text = value;
        }

        private Control FindByName(string name)
            => FindIn(this.Controls, name);

        private Control FindIn(Control.ControlCollection ctrls, string name)
        {
            foreach (Control c in ctrls)
            {
                if (c.Name == name) return c;
                var found = FindIn(c.Controls, name);
                if (found != null) return found;
            }
            return null;
        }
        // ════════════════════════════════════════════════════════════════════
        // PUBLIC: Called from other UserControls when data changes
        // ════════════════════════════════════════════════════════════════════
        public void RefreshDashboard()
        {
            LoadAllData();
        }
    }

}