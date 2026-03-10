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
        private int _totalPassed = 0;
        private int _totalFailed = 0;
        private int _enrolled = 0;
        private int _notEnrolled = 0;
        public ucDashboard()
        {
            InitializeComponent();
        }
        // ════════════════════════════════════════════════════════════════════
        // LOAD — wire this in Designer → Events ⚡ → Load → ucDashboard_Load
        // ════════════════════════════════════════════════════════════════════
        private void ucDashboard_Load(object sender, EventArgs e)
        {
            this.BackColor = Color.FromArgb(245, 247, 250);
            this.AutoScroll = true;
            BuildDashboard();
            LoadAllData();
        }

        // ════════════════════════════════════════════════════════════════════
        // BUILD ENTIRE DASHBOARD UI IN CODE — no Designer controls needed
        // ════════════════════════════════════════════════════════════════════
        private void BuildDashboard()
        {
            this.Controls.Clear();

            int y = 18;

            // ── Title ──────────────────────────────────────────────────────
            Controls.Add(MakeLabel(
                "📊  School Management Dashboard",
                new Point(20, y), new Size(860, 34),
                new Font("Segoe UI", 15f, FontStyle.Bold),
                Color.FromArgb(30, 60, 120)));

            Controls.Add(MakeLabel(
                DateTime.Now.ToString("dddd, dd MMMM yyyy"),
                new Point(20, y + 38), new Size(500, 20),
                new Font("Segoe UI", 9f), Color.Gray));

            // ── Refresh button ─────────────────────────────────────────────
            var btnRefresh = new Button
            {
                Text = "🔄  Refresh",
                Location = new Point(720, y + 28),
                Size = new Size(110, 30),
                BackColor = Color.FromArgb(41, 128, 185),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnRefresh.FlatAppearance.BorderSize = 0;
            btnRefresh.Click += (s, ev) => { BuildDashboard(); LoadAllData(); };
            Controls.Add(btnRefresh);
            y += 72;

            // ── Row 1: 5 Stat cards ────────────────────────────────────────
            AddStatCard("👥 Total Students", "0", Color.FromArgb(41, 128, 185), 20, y, "lblStudents");
            AddStatCard("📚 Total Subjects", "0", Color.FromArgb(39, 174, 96), 192, y, "lblSubjects");
            AddStatCard("📋 Enrollments", "0", Color.FromArgb(142, 68, 173), 364, y, "lblEnrollments");
            AddStatCard("✅ Passed", "0", Color.FromArgb(26, 188, 156), 536, y, "lblPassed");
            AddStatCard("❌ Failed", "0", Color.FromArgb(231, 76, 60), 708, y, "lblFailed");
            y += 115;

            // ── Row 2: Progress panels ─────────────────────────────────────
            var pnlEnroll = MakeSectionPanel(20, y, 415, 115, "📌  Enrollment Status", "pnlEnrollContent");
            var pnlPass = MakeSectionPanel(450, y, 380, 115, "📈  Pass / Fail Rate", "pnlPassContent");
            Controls.Add(pnlEnroll);
            Controls.Add(pnlPass);
            y += 132;

            // ── Row 3: Recent evaluations ──────────────────────────────────
            var pnlRecent = MakeSectionPanel(20, y, 415, 220, "🕐  Recent Evaluations (Last 8)", "");
            var dgvRecent = new DataGridView
            {
                Name = "dgvRecent",
                Location = new Point(10, 34),
                Size = new Size(395, 175),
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
            pnlRecent.Controls.Add(dgvRecent);
            Controls.Add(pnlRecent);

            // ── Row 3: Not enrolled students ───────────────────────────────
            var pnlNotEnrolled = MakeSectionPanel(450, y, 380, 220, "⚠️  Students Not Yet Enrolled", "");
            var lstNotEnrolled = new ListBox
            {
                Name = "lstNotEnrolled",
                Location = new Point(10, 34),
                Size = new Size(360, 175),
                Font = new Font("Segoe UI", 9.5f),
                BorderStyle = BorderStyle.None,
                BackColor = Color.White
            };
            pnlNotEnrolled.Controls.Add(lstNotEnrolled);
            Controls.Add(pnlNotEnrolled);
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

        private void LoadStatCards()
        {
            _totalStudents = Convert.ToInt32(
                DbHelper.ExecuteScalar("SELECT COUNT(*) FROM Students") ?? 0);
            _totalSubjects = Convert.ToInt32(
                DbHelper.ExecuteScalar("SELECT COUNT(*) FROM Subjects") ?? 0);
            _totalEnrollments = Convert.ToInt32(
                DbHelper.ExecuteScalar("SELECT COUNT(*) FROM Enrollments") ?? 0);

            DataTable dtEval = DbHelper.ExecuteQuery(@"
                SELECT
                    SUM(CASE WHEN (ISNULL(Score,0)*0.7 + ISNULL(AttendanceScore,0)*0.3) >= 50
                             THEN 1 ELSE 0 END) AS Passed,
                    SUM(CASE WHEN (ISNULL(Score,0)*0.7 + ISNULL(AttendanceScore,0)*0.3) < 50
                             THEN 1 ELSE 0 END) AS Failed
                FROM Evaluations");

            if (dtEval.Rows.Count > 0)
            {
                _totalPassed = dtEval.Rows[0]["Passed"] == DBNull.Value ? 0
                               : Convert.ToInt32(dtEval.Rows[0]["Passed"]);
                _totalFailed = dtEval.Rows[0]["Failed"] == DBNull.Value ? 0
                               : Convert.ToInt32(dtEval.Rows[0]["Failed"]);
            }

            _enrolled = Convert.ToInt32(
                DbHelper.ExecuteScalar("SELECT COUNT(DISTINCT StudentID) FROM Enrollments") ?? 0);
            _notEnrolled = _totalStudents - _enrolled;

            SetLabel("lblStudents", _totalStudents.ToString());
            SetLabel("lblSubjects", _totalSubjects.ToString());
            SetLabel("lblEnrollments", _totalEnrollments.ToString());
            SetLabel("lblPassed", _totalPassed.ToString());
            SetLabel("lblFailed", _totalFailed.ToString());
        }

        private void LoadProgressBars()
        {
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

            var pnlP = FindByName("pnlPassContent") as Panel;
            if (pnlP != null)
            {
                pnlP.Controls.Clear();
                int total = _totalPassed + _totalFailed;
                double pctPassed = total > 0 ? (double)_totalPassed / total : 0;
                double pctFailed = total > 0 ? (double)_totalFailed / total : 0;

                AddProgressRow(pnlP,
                    $"Passed: {_totalPassed}  ({(int)(pctPassed * 100)}%)",
                    pctPassed, Color.FromArgb(26, 188, 156), 8);
                AddProgressRow(pnlP,
                    $"Failed: {_totalFailed}  ({(int)(pctFailed * 100)}%)",
                    pctFailed, Color.FromArgb(231, 76, 60), 56);
            }
        }

        private void LoadRecentEvaluations()
        {
            DataTable dt = DbHelper.ExecuteQuery(@"
                SELECT TOP 8
                    s.FullName       AS Student,
                    sub.SubjectName  AS Subject,
                    CAST(ROUND(ISNULL(ev.Score,0)*0.7 + ISNULL(ev.AttendanceScore,0)*0.3, 1)
                         AS DECIMAL(5,1))  AS [Final],
                    CASE WHEN (ISNULL(ev.Score,0)*0.7 + ISNULL(ev.AttendanceScore,0)*0.3) >= 50
                         THEN 'PASSED' ELSE 'FAILED' END AS Result,
                    CONVERT(VARCHAR(10), ev.EvaluationDate, 103) AS [Date]
                FROM  Evaluations ev
                INNER JOIN Enrollments e   ON ev.EnrollmentID = e.EnrollmentID
                INNER JOIN Students    s   ON e.StudentID     = s.StudentID
                INNER JOIN Subjects    sub ON e.SubjectID     = sub.SubjectID
                ORDER BY ev.EvaluationDate DESC");

            var dgv = FindByName("dgvRecent") as DataGridView;
            if (dgv == null) return;

            dgv.Columns.Clear();
            dgv.AutoGenerateColumns = true;
            dgv.DataSource = dt;

            dgv.CellFormatting -= DgvRecent_CellFormatting;
            dgv.CellFormatting += DgvRecent_CellFormatting;

            // Format Final column header
            if (dgv.Columns.Contains("Final"))
                dgv.Columns["Final"].HeaderText = "Final (%)";
        }

        private void DgvRecent_CellFormatting(object sender,
            DataGridViewCellFormattingEventArgs e)
        {
            var dgv = sender as DataGridView;
            if (dgv == null || e.RowIndex < 0 || e.ColumnIndex < 0) return;

            string col = dgv.Columns[e.ColumnIndex].Name;

            if (col == "Final")
            {
                if (e.Value != null && e.Value != DBNull.Value)
                {
                    decimal val = Convert.ToDecimal(e.Value);
                    e.Value = $"{val}%";
                    e.FormattingApplied = true;
                    e.CellStyle.ForeColor = val >= 50 ? Color.DarkGreen : Color.DarkRed;
                    e.CellStyle.Font = new Font(dgv.Font, FontStyle.Bold);
                }
            }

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
        // UI BUILDER HELPERS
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
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = Color.White
            };
            RoundCorners(pnl, 8);

            // Title strip
            var strip = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(w, 30),
                BackColor = Color.FromArgb(52, 73, 94)
            };
            strip.Controls.Add(new Label
            {
                Text = title,
                Location = new Point(10, 6),
                Size = new Size(w - 20, 20),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.White
            });
            pnl.Controls.Add(strip);

            if (!string.IsNullOrEmpty(contentName))
            {
                var content = new Panel
                {
                    Name = contentName,
                    Location = new Point(10, 34),
                    Size = new Size(w - 20, h - 40),
                    BackColor = Color.White
                };
                pnl.Controls.Add(content);
            }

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

        // ── Round corners ──────────────────────────────────────────────────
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

        // ── Label factory ──────────────────────────────────────────────────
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

        // ── Set stat card value ────────────────────────────────────────────
        private void SetLabel(string name, string value)
        {
            var ctrl = FindByName(name);
            if (ctrl is Label lbl) lbl.Text = value;
        }

        // ── Recursive control finder ───────────────────────────────────────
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
    }
}
    

