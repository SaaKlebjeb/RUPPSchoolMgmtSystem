using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using SchoolManagementSystem.DataAccess;

namespace SchoolManagementSystem.Forms
{
    public partial class ucScore : UserControl
    {
        public string UserRole { get; set; } = "";
        private SplitContainer _splitter;
        private Label lblDuplicateWarning;

        public ucScore()
        {
            InitializeComponent();
            BuildUI();
        }
        // ══════════════════════════════════════════════════════════════════
        // CONSTANTS & STATIC DATA
        // ══════════════════════════════════════════════════════════════════

        private bool _loading = false;
        private bool _isEditMode = false;
        private int _currentScoreId = 0;

        private static readonly string[] AcademicYears =
        {
            "Y1 2024-2025",
            "Y2 2025-2026",
            "Y3 2026-2027",
            "Y4 2027-2028",
        };



        private static readonly string[] Terms =
            { "T1", "T2" };

        private static readonly string[] ScoreTypes =
            { "Midterm", "Final"};

        // Grade: score >= min → grade label
        private static readonly (decimal Min, string Grade, Color Colour)[] GradeScale =
        {
            (90m,"A+", Color.FromArgb(39,174,96)),
            (85m,"A",  Color.FromArgb(46,204,113)),
            (80m,"B+", Color.FromArgb(52,152,219)),
            (75m,"B",  Color.FromArgb(41,128,185)),
            (70m,"C+", Color.FromArgb(243,156,18)),
            (65m,"C",  Color.FromArgb(230,126,34)),
            (60m,"D+", Color.FromArgb(231,76,60)),
            (50m,"D",  Color.FromArgb(192,57,43)),
            (0m, "F",  Color.FromArgb(127,140,141))
        };

        // ══════════════════════════════════════════════════════════════════
        // PROGRAMMATIC CONTROLS
        // ══════════════════════════════════════════════════════════════════
        // Filter bar
        private ComboBox cmbFilterStudent, cmbFilterSubject, cmbFilterYear, cmbFilterTerm;

        // Input GroupBox fields
        private GroupBox grpInput;
        private ComboBox cmbStudent, cmbSubject, cmbScoreType, cmbTerm, cmbAcademicYear;
        private TextBox txtClass, txtGrade, txtRemarks;
        private NumericUpDown nudScore;
        private Label lblGradePreview;

        // Grid
        private DataGridView dgvScores;

        // Buttons
        private Button btnAdd, btnEdit, btnDelete, btnSave, btnCancel, btnRefresh, btnPrint;
        private Label lblSummary;

        // ══════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ══════════════════════════════════════════════════════════════════

        // ══════════════════════════════════════════════════════════════════
        // BUILD FULL UI PROGRAMMATICALLY
        // ══════════════════════════════════════════════════════════════════
        private void BuildUI()
        {
            this.SuspendLayout();
            this.BackColor = Color.FromArgb(245, 247, 250);

            // ── BOTTOM BUTTON BAR ─────────────────────────────────────────
            var pnlBottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                BackColor = Color.FromArgb(236, 240, 241),
                Padding = new Padding(8, 10, 8, 0)
            };

            Button MakeBtn(string text, Color back, int x)
            {
                var b = new Button
                {
                    Text = text,
                    Location = new Point(x, 0),
                    Size = new Size(95, 33),
                    BackColor = back,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                b.FlatAppearance.BorderSize = 0;
                return b;
            }

            btnAdd = MakeBtn("＋  Add", Color.FromArgb(39, 174, 96), 8);
            btnEdit = MakeBtn("✎  Edit", Color.FromArgb(41, 128, 185), 111);
            btnDelete = MakeBtn("✖  Delete", Color.FromArgb(192, 57, 43), 214);
            btnSave = MakeBtn("✔  Save", Color.FromArgb(22, 160, 133), 317);
            btnCancel = MakeBtn("✕  Cancel", Color.FromArgb(127, 140, 141), 420);
            btnPrint = MakeBtn("🖨  Print", Color.FromArgb(52, 73, 94), 523);

            lblSummary = new Label
            {
                Location = new Point(630, 6),
                Size = new Size(500, 22),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(44, 62, 80),
                Text = ""
            };

            pnlBottom.Controls.AddRange(new Control[]
                { btnAdd, btnEdit, btnDelete, btnSave, btnCancel, btnPrint, lblSummary });

            // ── TOP FILTER BAR ────────────────────────────────────────────
            var pnlTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = 50,
                BackColor = Color.FromArgb(44, 62, 80)
            };

            Label FLbl(string t, int x) => new Label
            {
                Text = t,
                Location = new Point(x, 15),
                Size = new Size(55, 20),
                ForeColor = Color.Silver,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            ComboBox FCmb(int x, int w)
            {
                var c = new ComboBox
                {
                    Location = new Point(x, 12),
                    Size = new Size(w, 26),
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Font = new Font("Segoe UI", 8.5f),
                    BackColor = Color.White
                };
                return c;
            }

            int fx = 10;
            pnlTop.Controls.Add(FLbl("Student:", fx)); fx += 58;
            cmbFilterStudent = FCmb(fx, 165); pnlTop.Controls.Add(cmbFilterStudent); fx += 173;
            pnlTop.Controls.Add(FLbl("Subject:", fx)); fx += 58;
            cmbFilterSubject = FCmb(fx, 150); pnlTop.Controls.Add(cmbFilterSubject); fx += 158;
            pnlTop.Controls.Add(FLbl("Year:", fx)); fx += 42;
            cmbFilterYear = FCmb(fx, 110); pnlTop.Controls.Add(cmbFilterYear); fx += 118;
            pnlTop.Controls.Add(FLbl("Term:", fx)); fx += 42;
            cmbFilterTerm = FCmb(fx, 72); pnlTop.Controls.Add(cmbFilterTerm); fx += 80;

            btnRefresh = new Button
            {
                Text = "🔄  Refresh",
                Location = new Point(fx, 10),
                Size = new Size(110, 30),
                BackColor = Color.FromArgb(52, 152, 219),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnRefresh.FlatAppearance.BorderSize = 0;
            pnlTop.Controls.Add(btnRefresh);

            // ── SPLIT CONTAINER ───────────────────────────────────────────
            _splitter = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Panel1MinSize = 1,   // ✅ MUST be 1 here — real size set in Load
                Panel2MinSize = 1,   // ✅ MUST be 1 here — real size set in Load
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(245, 247, 250)
                // ❌ No SplitterDistance here — Width is 0 at this point yet
            };

            // ── INPUT GROUP ───────────────────────────────────────────────
            grpInput = new GroupBox
            {
                Text = "Score Entry",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(41, 128, 185),
                BackColor = Color.White
            };

            var tbl = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                Padding = new Padding(10, 10, 10, 4),
                AutoScroll = true
            };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            // ✅ Duplicate warning label — spans both columns
            lblDuplicateWarning = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(192, 57, 43), // red
                Padding = new Padding(8, 0, 0, 0),
                Margin = new Padding(0, 2, 0, 4),
                Visible = false,  // hidden by default
                Text = ""
            };
            tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tbl.Controls.Add(lblDuplicateWarning);
            tbl.SetColumnSpan(lblDuplicateWarning, 2);

            Label IL(string t) => new Label
            {
                Text = t,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(70, 70, 70),
                Margin = new Padding(0, 3, 8, 3)
            };
            ComboBox IC() => new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9f),
                Margin = new Padding(0, 3, 0, 3)
            };

            cmbStudent = IC();
            cmbSubject = IC();
            cmbAcademicYear = IC(); cmbAcademicYear.Items.AddRange(AcademicYears);
            cmbTerm = IC(); cmbTerm.Items.AddRange(Terms);
            cmbScoreType = IC(); cmbScoreType.Items.AddRange(ScoreTypes);

            txtClass = new TextBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9f),
                Margin = new Padding(0, 3, 0, 3),
                ReadOnly = true,
                BackColor = Color.FromArgb(240, 242, 244)
            };

            nudScore = new NumericUpDown
            {
                Dock = DockStyle.Fill,
                Minimum = 0,
                Maximum = 100,
                DecimalPlaces = 2,
                Font = new Font("Segoe UI", 9f),
                Margin = new Padding(0, 3, 0, 3)
            };

            txtGrade = new TextBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ReadOnly = true,
                BackColor = Color.FromArgb(240, 242, 244),
                Margin = new Padding(0, 3, 0, 3)
            };

            lblGradePreview = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 6)
            };

            txtRemarks = new TextBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9f),
                Multiline = true,
                Height = 52,
                Margin = new Padding(0, 3, 0, 3)
            };

            void AddRow(string label, Control ctrl)
            {
                tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                tbl.Controls.Add(IL(label));
                tbl.Controls.Add(ctrl);
            }

            AddRow("Student :", cmbStudent);
            AddRow("Subject :", cmbSubject);
            AddRow("Class :", txtClass);
            AddRow("Acad. Year :", cmbAcademicYear);
            AddRow("Term :", cmbTerm);
            AddRow("Score Type :", cmbScoreType);
            AddRow("Score (0-100):", nudScore);
            AddRow("Grade :", txtGrade);

            // Grade preview spans both columns
            tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tbl.Controls.Add(lblGradePreview);
            tbl.SetColumnSpan(lblGradePreview, 2);

            AddRow("Remarks :", txtRemarks);

            grpInput.Controls.Add(tbl);
            _splitter.Panel1.Controls.Add(grpInput);
            _splitter.Panel1.Padding = new Padding(6, 6, 3, 6);

            // ── DATAGRIDVIEW ──────────────────────────────────────────────
            dgvScores = new DataGridView
            {
                Dock = DockStyle.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                BorderStyle = BorderStyle.None,
                BackgroundColor = Color.White,
                GridColor = Color.FromArgb(210, 215, 220),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ScrollBars = ScrollBars.Both,
                Font = new Font("Segoe UI", 9f)
            };
            dgvScores.EnableHeadersVisualStyles = false;
            dgvScores.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvScores.ColumnHeadersHeight = 38;
            dgvScores.RowTemplate.Height = 30;
            dgvScores.RowsDefaultCellStyle.BackColor = Color.White;
            dgvScores.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(235, 245, 255);
            dgvScores.DefaultCellStyle.SelectionBackColor = Color.FromArgb(41, 128, 185);
            dgvScores.DefaultCellStyle.SelectionForeColor = Color.White;

            _splitter.Panel2.Controls.Add(dgvScores);
            _splitter.Panel2.Padding = new Padding(3, 6, 6, 6);

            // ── ASSEMBLE ──────────────────────────────────────────────────
            this.Controls.Add(_splitter);
            this.Controls.Add(pnlBottom);
            this.Controls.Add(pnlTop);   // last added = docked top first

            this.ResumeLayout(false);

            // ── WIRE EVENTS ───────────────────────────────────────────────
            // ── WIRE EVENTS ───────────────────────────────────────────────────
            this.Load += ucScore_Load;

            btnAdd.Click += btnAdd_Click;
            btnEdit.Click += btnEdit_Click;
            btnDelete.Click += btnDelete_Click;
            btnSave.Click += btnSave_Click;
            btnCancel.Click += btnCancel_Click;
            btnRefresh.Click += btnRefresh_Click;
            btnPrint.Click += btnPrint_Click;

            nudScore.ValueChanged += (s, e) => UpdateGradePreview();

            // ✅ Wire CheckDuplicate to every field that forms the unique key
            cmbStudent.SelectedIndexChanged += cmbStudent_SelectedIndexChanged;
            cmbSubject.SelectedIndexChanged += (s, e) => CheckDuplicate();
            cmbAcademicYear.SelectedIndexChanged += (s, e) => CheckDuplicate();
            cmbTerm.SelectedIndexChanged += (s, e) => CheckDuplicate();
            cmbScoreType.SelectedIndexChanged += (s, e) => CheckDuplicate();  // ← most important trigger

            dgvScores.SelectionChanged += dgvScores_SelectionChanged;
            dgvScores.CellFormatting += dgvScores_CellFormatting;
            dgvScores.DataError += (s, ev) => ev.ThrowException = false;

            cmbFilterStudent.SelectedIndexChanged += (s, e) => { if (!_loading) ApplyFilter(); };
            cmbFilterSubject.SelectedIndexChanged += (s, e) => { if (!_loading) ApplyFilter(); };
            cmbFilterYear.SelectedIndexChanged += (s, e) => { if (!_loading) ApplyFilter(); };
            cmbFilterTerm.SelectedIndexChanged += (s, e) => { if (!_loading) ApplyFilter(); };
        }
        // ══════════════════════════════════════════════════════════════════
        // REAL-TIME DUPLICATE CHECK
        // ══════════════════════════════════════════════════════════════════
        private void CheckDuplicate()
        {
            // Only check when in add/edit mode and required fields are filled
            if (!_isEditMode) return;

            lblDuplicateWarning.Visible = false;
            lblDuplicateWarning.Text = "";

            // Need all key fields to be selected before we can check
            if (cmbStudent.SelectedValue == null ||
                cmbStudent.SelectedValue == DBNull.Value ||
                cmbSubject.SelectedValue == null ||
                cmbSubject.SelectedValue == DBNull.Value ||
                cmbAcademicYear.SelectedIndex < 0 ||
                cmbTerm.SelectedIndex < 0 ||
                cmbScoreType.SelectedIndex < 0)
                return;

            try
            {
                int studentId = Convert.ToInt32(cmbStudent.SelectedValue);
                int subjectId = Convert.ToInt32(cmbSubject.SelectedValue);
                string year = cmbAcademicYear.Text.Trim();
                string term = cmbTerm.Text.Trim();
                string scoreType = cmbScoreType.Text.Trim();

                // On EDIT mode — exclude the current record from duplicate check
                string excludeClause = _currentScoreId > 0
                    ? " AND ScoreID <> @CurrentID"
                    : "";

                var paramList = new List<SqlParameter>
        {
            new SqlParameter("@SID",   studentId),
            new SqlParameter("@SUBID", subjectId),
            new SqlParameter("@Year",  year),
            new SqlParameter("@Term",  term),
            new SqlParameter("@Type",  scoreType)
        };
                if (_currentScoreId > 0)
                    paramList.Add(new SqlParameter("@CurrentID", _currentScoreId));

                int count = Convert.ToInt32(DbHelper.ExecuteScalar(
                    $@"SELECT COUNT(*) FROM Scores
               WHERE StudentID    = @SID
                 AND SubjectID    = @SUBID
                 AND AcademicYear = @Year
                 AND Term         = @Term
                 AND ScoreType    = @Type
                 {excludeClause}",
                    paramList.ToArray()));

                if (count > 0)
                {
                    // ✅ Show real-time warning immediately
                    string student = cmbStudent.Text;
                    string subject = cmbSubject.Text;
                    lblDuplicateWarning.Text =
                        $"⚠  Score already exists for {student} / {subject} / {scoreType} ({term})." +
                        $"  Use Edit to update it.";
                    lblDuplicateWarning.Visible = true;

                    // Also disable Save to prevent accidental overwrite
                    btnSave.Enabled = false;
                }
                else
                {
                    // ✅ All clear — hide warning and re-enable Save
                    lblDuplicateWarning.Visible = false;
                    btnSave.Enabled = true;
                }
            }
            catch { /* non-critical — save button still guards */ }
        }

        // ══════════════════════════════════════════════════════════════════
        // LOAD
        // ══════════════════════════════════════════════════════════════════
        private void ucScore_Load(object sender, EventArgs e)
        {
            // ✅ CORRECT ORDER:
            // 1. MinSizes must be set BEFORE SplitterDistance
            // 2. SplitterDistance must be set AFTER control has real width
            // 3. Both must happen BEFORE data loading

            _splitter.Panel1MinSize = 260;
            _splitter.Panel2MinSize = 300;

            // ✅ Now safe — control is fully laid out with real Width
            int safeDistance = Math.Min(
                295,
                _splitter.Width - _splitter.Panel2MinSize - _splitter.SplitterWidth
            );
            _splitter.SplitterDistance = Math.Max(_splitter.Panel1MinSize, safeDistance);


            _loading = true;
            PopulateInputCombos();
            PopulateFilterCombos();
            _loading = false;

            SetEditMode(false);
            LoadScores();
            ApplyRoleSecurity();
        }

        private void ApplyRoleSecurity()
        {
            bool isAdmin = UserRole == "Admin";
            bool isTeacher = UserRole == "Teacher";
            btnAdd.Visible = isAdmin || isTeacher;
            btnEdit.Visible = isAdmin || isTeacher;
            btnDelete.Visible = true;
            btnDelete.Enabled = isAdmin;
            btnPrint.Visible = true;
            btnPrint.Enabled = GridPrintHelper.HasPrintableContent(dgvScores);
        }

        // ══════════════════════════════════════════════════════════════════
        // POPULATE COMBOS
        // ══════════════════════════════════════════════════════════════════
        private void PopulateInputCombos()
        {
            try
            {
                // ✅ BEFORE — loaded ALL students (wrong)
                // "SELECT StudentID, FullName FROM Students ORDER BY FullName"

                // ✅ AFTER — only students who have at least one enrollment
                DataTable dtS = DbHelper.ExecuteQuery(@"
            SELECT DISTINCT s.StudentID, s.FullName
            FROM   Students s
            INNER JOIN Enrollments e ON e.StudentID = s.StudentID
            ORDER  BY s.FullName");

                cmbStudent.DataSource = null;
                cmbStudent.DataSource = dtS;
                cmbStudent.DisplayMember = "FullName";
                cmbStudent.ValueMember = "StudentID";
                cmbStudent.SelectedIndex = -1;

                // Subjects — keep showing all subjects (filtered by student selection below)
                DataTable dtSub = DbHelper.ExecuteQuery(
                    "SELECT SubjectID, SubjectName FROM Subjects ORDER BY SubjectName");
                cmbSubject.DataSource = null;
                cmbSubject.DataSource = dtSub;
                cmbSubject.DisplayMember = "SubjectName";
                cmbSubject.ValueMember = "SubjectID";
                cmbSubject.SelectedIndex = -1;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading combos: " + ex.Message,
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PopulateFilterCombos()
        {
            try
            {
                // ── Student filter ─────────────────────────────────────────────
                DataTable dtS = DbHelper.ExecuteQuery(
                    "SELECT StudentID, FullName FROM Students ORDER BY FullName");

                // ✅ Use DBNull.Value for int column — no type mismatch
                DataRow blankS = dtS.NewRow();
                blankS["StudentID"] = DBNull.Value;
                blankS["FullName"] = "-- All Students --";
                dtS.Rows.InsertAt(blankS, 0);

                cmbFilterStudent.DataSource = null;
                cmbFilterStudent.DataSource = dtS;
                cmbFilterStudent.DisplayMember = "FullName";
                cmbFilterStudent.ValueMember = "StudentID";
                cmbFilterStudent.SelectedIndex = 0;

                // ── Subject filter ─────────────────────────────────────────────
                DataTable dtSub = DbHelper.ExecuteQuery(
                    "SELECT SubjectID, SubjectName FROM Subjects ORDER BY SubjectName");

                DataRow blankSub = dtSub.NewRow();
                blankSub["SubjectID"] = DBNull.Value;
                blankSub["SubjectName"] = "-- All Subjects --";
                dtSub.Rows.InsertAt(blankSub, 0);

                cmbFilterSubject.DataSource = null;
                cmbFilterSubject.DataSource = dtSub;
                cmbFilterSubject.DisplayMember = "SubjectName";
                cmbFilterSubject.ValueMember = "SubjectID";
                cmbFilterSubject.SelectedIndex = 0;

                // ── Year filter ────────────────────────────────────────────────
                cmbFilterYear.Items.Clear();
                cmbFilterYear.Items.Add("-- All Years --");
                cmbFilterYear.Items.AddRange(AcademicYears);
                cmbFilterYear.SelectedIndex = 0;

                // ── Term filter ────────────────────────────────────────────────
                cmbFilterTerm.Items.Clear();
                cmbFilterTerm.Items.Add("-- All Terms --");
                cmbFilterTerm.Items.AddRange(Terms);
                cmbFilterTerm.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading filters: " + ex.Message,
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ══════════════════════════════════════════════════════════════════
        // LOAD SCORES GRID
        // ══════════════════════════════════════════════════════════════════
        private void LoadScores(int filterStudentId = 0, int filterSubjectId = 0,
                                string filterYear = "", string filterTerm = "")
        {
            try
            {
                string where = "WHERE 1=1";
                var pList = new List<SqlParameter>();

                if (filterStudentId > 0)
                { where += " AND sc.StudentID = @StudentID"; pList.Add(new SqlParameter("@StudentID", filterStudentId)); }
                if (filterSubjectId > 0)
                { where += " AND sc.SubjectID = @SubjectID"; pList.Add(new SqlParameter("@SubjectID", filterSubjectId)); }
                if (!string.IsNullOrEmpty(filterYear))
                { where += " AND sc.AcademicYear = @Year"; pList.Add(new SqlParameter("@Year", filterYear)); }
                if (!string.IsNullOrEmpty(filterTerm))
                { where += " AND sc.Term = @Term"; pList.Add(new SqlParameter("@Term", filterTerm)); }

                string query = $@"
                    SELECT
                        sc.ScoreID,
                        s.FullName      AS StudentName,
                        sub.SubjectName AS SubjectName,
                        sc.Class,
                        sc.AcademicYear,
                        sc.Term,
                        sc.ScoreType,
                        sc.Score,
                        sc.Grade,
                        sc.Remarks,
                        sc.RecordedDate,
                        u.Username      AS RecordedBy
                    FROM  Scores sc
                    INNER JOIN Students s   ON sc.StudentID  = s.StudentID
                    INNER JOIN Subjects sub ON sc.SubjectID  = sub.SubjectID
                    LEFT  JOIN Users    u   ON sc.RecordedBy = u.UserID
                    {where}
                    ORDER BY sc.AcademicYear DESC, s.FullName, sub.SubjectName, sc.Term";

                DataTable dt = DbHelper.ExecuteQuery(query, pList.ToArray());

                dgvScores.DataSource = null;
                dgvScores.Columns.Clear();
                dgvScores.AutoGenerateColumns = true;
                dgvScores.DataSource = dt;

                // Headers
                dgvScores.Columns["ScoreID"].Visible = false;
                dgvScores.Columns["StudentName"].HeaderText = "Student";
                dgvScores.Columns["SubjectName"].HeaderText = "Subject";
                dgvScores.Columns["Class"].HeaderText = "Class";
                dgvScores.Columns["AcademicYear"].HeaderText = "Year";
                dgvScores.Columns["Term"].HeaderText = "Term";
                dgvScores.Columns["ScoreType"].HeaderText = "Type";
                dgvScores.Columns["Score"].HeaderText = "Score";
                dgvScores.Columns["Grade"].HeaderText = "Grade";
                dgvScores.Columns["Remarks"].HeaderText = "Remarks";
                dgvScores.Columns["RecordedDate"].HeaderText = "Date";
                dgvScores.Columns["RecordedBy"].HeaderText = "By";

                // Widths
                dgvScores.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                void FW(string n, float w, int m)
                { dgvScores.Columns[n].FillWeight = w; dgvScores.Columns[n].MinimumWidth = m; }
                FW("StudentName", 180, 140); FW("SubjectName", 150, 110);
                FW("Class", 90, 80); FW("AcademicYear", 90, 80);
                FW("Term", 60, 50); FW("ScoreType", 80, 70);
                FW("Score", 65, 60); FW("Grade", 55, 50);
                FW("Remarks", 150, 100); FW("RecordedDate", 90, 80);
                FW("RecordedBy", 80, 70);

                // Center numeric / grade columns
                foreach (string col in new[] { "Score", "Grade", "Term" })
                    dgvScores.Columns[col].DefaultCellStyle.Alignment =
                        DataGridViewContentAlignment.MiddleCenter;

                // ✅ CORRECT — Dictionary defined ONCE, outside the loop
                                var scoreHeaderColors = new Dictionary<string, Color>
                {
                    { "StudentName",  Color.FromArgb(41, 128, 185) },
                    { "SubjectName",  Color.FromArgb(39, 174, 96)  },
                    { "Score",        Color.FromArgb(142, 68, 173) },
                    { "Grade",        Color.FromArgb(211, 84, 0)   },
                    { "AcademicYear", Color.FromArgb(22, 160, 133) }
                };

                // ✅ ONE single loop — no nesting
                foreach (DataGridViewColumn col in dgvScores.Columns)
                {
                    if (!col.Visible) continue;

                    col.HeaderCell.Style.ForeColor = Color.White;
                    col.HeaderCell.Style.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                    col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;

                    Color headerColor;
                    col.HeaderCell.Style.BackColor = scoreHeaderColors.TryGetValue(col.Name, out headerColor)
                        ? headerColor
                        : Color.FromArgb(44, 62, 80); // default navy
                }

                UpdateSummaryLabel(); 
                btnPrint.Enabled = GridPrintHelper.HasPrintableContent(dgvScores);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading scores: " + ex.Message,
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ══════════════════════════════════════════════════════════════════
        // CELL FORMATTING
        // ══════════════════════════════════════════════════════════════════
        private void dgvScores_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            string col = dgvScores.Columns[e.ColumnIndex].Name;

            // ── Grade column ───────────────────────────────────────────────────
            if (col == "Grade")
            {
                string grade = e.Value?.ToString() ?? "";
                foreach (var (_, g, colour) in GradeScale)
                {
                    if (g == grade)
                    {
                        e.CellStyle.BackColor = colour;
                        e.CellStyle.ForeColor = Color.White;
                        e.CellStyle.Font = new Font(dgvScores.Font, FontStyle.Bold);
                        e.FormattingApplied = true;
                        break;
                    }
                }
                return;
            }

            // ── Score column ───────────────────────────────────────────────────
            if (col == "Score")
            {
                if (e.Value != null && e.Value != DBNull.Value)
                {
                    decimal score = Convert.ToDecimal(e.Value);

                    // ✅ KEY FIX — explicitly set e.Value to a string FIRST
                    // Without this, FormattingApplied=true leaves a raw decimal
                    // which the grid fails to render → blank cell
                    e.Value = score.ToString("0.##");
                    e.CellStyle.ForeColor = score >= 50
                        ? Color.DarkGreen
                        : Color.DarkRed;
                    e.CellStyle.Font = new Font(dgvScores.Font, FontStyle.Bold);
                    e.FormattingApplied = true;
                }
                return;
            }

            // ── RecordedDate column ────────────────────────────────────────────
            if (col == "RecordedDate")
            {
                if (e.Value is DateTime dt)
                {
                    e.Value = dt.ToString("dd/MM/yyyy");
                    e.FormattingApplied = true;
                }
            }
        }

        // ══════════════════════════════════════════════════════════════════
        // FILTER
        // ══════════════════════════════════════════════════════════════════
        private void ApplyFilter()
        {
            int studentId = 0, subjectId = 0;
            string year = "", term = "";

            if (cmbFilterStudent.SelectedItem is DataRowView drv1)
                int.TryParse(drv1["StudentID"]?.ToString(), out studentId);
            if (cmbFilterSubject.SelectedItem is DataRowView drv2)
                int.TryParse(drv2["SubjectID"]?.ToString(), out subjectId);

            string selYear = cmbFilterYear.SelectedItem?.ToString() ?? "";
            string selTerm = cmbFilterTerm.SelectedItem?.ToString() ?? "";

            if (!selYear.StartsWith("--")) year = selYear;
            if (!selTerm.StartsWith("--")) term = selTerm;

            LoadScores(studentId, subjectId, year, term);
        }

        // ══════════════════════════════════════════════════════════════════
        // EDIT MODE
        // ══════════════════════════════════════════════════════════════════
        private void SetEditMode(bool enable)
        {
            _isEditMode = enable;

            grpInput.Enabled = enable;
            btnSave.Visible = enable;
            btnCancel.Visible = enable;

            btnAdd.Enabled = !enable;
            btnEdit.Enabled = !enable && dgvScores.SelectedRows.Count > 0;
            btnDelete.Enabled = !enable && dgvScores.SelectedRows.Count > 0 && UserRole == "Admin";

            if (!enable)
            {
                ClearInputFields();
                _currentScoreId = 0;
            }
        }

        private void ClearInputFields()
        {
            cmbStudent.SelectedIndex = -1;
            cmbSubject.SelectedIndex = -1;
            cmbAcademicYear.SelectedIndex = -1;
            cmbTerm.SelectedIndex = -1;
            cmbScoreType.SelectedIndex = -1;
            txtClass.Clear();
            nudScore.Value = 0;
            txtGrade.Clear();
            txtRemarks.Clear();
            lblGradePreview.Text = "";
            // ✅ Always reset warning and re-enable Save on clear
            lblDuplicateWarning.Visible = false;
            lblDuplicateWarning.Text = "";
            btnSave.Enabled = true;
        }

        // ══════════════════════════════════════════════════════════════════
        // GRADE AUTO-CALCULATE
        // ══════════════════════════════════════════════════════════════════
        private string CalculateGrade(decimal score)
        {
            foreach (var (min, grade, _) in GradeScale)
                if (score >= min) return grade;
            return "F";
        }

        private void UpdateGradePreview()
        {
            decimal score = nudScore.Value;
            string grade = CalculateGrade(score);
            txtGrade.Text = grade;

            foreach (var (_, g, colour) in GradeScale)
            {
                if (g == grade)
                {
                    txtGrade.BackColor = colour;
                    txtGrade.ForeColor = Color.White;
                    lblGradePreview.Text = $"Grade  →  {grade}   ({score:0.##} / 100)";
                    lblGradePreview.ForeColor = colour;
                    break;
                }
            }
        }

        // ══════════════════════════════════════════════════════════════════
        // STUDENT SELECTION → pre-fill Class
        // ══════════════════════════════════════════════════════════════════
        private void cmbStudent_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!_isEditMode) return;
            if (cmbStudent.SelectedValue == null ||
                cmbStudent.SelectedValue == DBNull.Value) return;

            try
            {
                int sid = Convert.ToInt32(cmbStudent.SelectedValue);

                // ✅ Pre-fill Class from student record
                object cls = DbHelper.ExecuteScalar(
                    "SELECT Class FROM Students WHERE StudentID = @id",
                    new[] { new SqlParameter("@id", sid) });
                txtClass.Text = cls != null && cls != DBNull.Value
                    ? cls.ToString() : "";

                // ✅ Pre-fill AcademicYear from student record
                // ✅ Load Acad. Year directly from Enrollments so it always matches
                //    what ucEnrollment stored — prevents manual mismatch
                DataTable dtTerms = DbHelper.ExecuteQuery(@"
    SELECT DISTINCT Term
    FROM   Enrollments
    WHERE  StudentID = @sid
    ORDER  BY Term",
                    new[] { new SqlParameter("@sid", sid) });

                cmbAcademicYear.Items.Clear();
                foreach (DataRow termRow in dtTerms.Rows)
                    cmbAcademicYear.Items.Add(termRow["Term"].ToString().Trim());

                // Auto-select when student belongs to exactly one term
                if (cmbAcademicYear.Items.Count == 1)
                    cmbAcademicYear.SelectedIndex = 0;
                else
                    cmbAcademicYear.SelectedIndex = -1;

                // ✅ NEW — filter Subject combo to only enrolled subjects for this student
                DataTable dtSub = DbHelper.ExecuteQuery(@"
            SELECT DISTINCT sub.SubjectID, sub.SubjectName
            FROM   Subjects sub
            INNER JOIN Enrollments e ON e.SubjectID = sub.SubjectID
            WHERE  e.StudentID = @sid
            ORDER  BY sub.SubjectName",
                    new[] { new SqlParameter("@sid", sid) });

                cmbSubject.DataSource = null;
                cmbSubject.DataSource = dtSub;
                cmbSubject.DisplayMember = "SubjectName";
                cmbSubject.ValueMember = "SubjectID";
                cmbSubject.SelectedIndex = -1;
            }
            catch { /* non-critical */ }
            // ✅ Always check duplicate after student changes
            CheckDuplicate();
        }

        // ══════════════════════════════════════════════════════════════════
        // SELECTION CHANGED
        // ══════════════════════════════════════════════════════════════════
        private void dgvScores_SelectionChanged(object sender, EventArgs e)
        {
            bool has = dgvScores.SelectedRows.Count > 0;
            btnEdit.Enabled = has && !_isEditMode;
            btnDelete.Enabled = has && !_isEditMode && UserRole == "Admin";
            btnPrint.Enabled = GridPrintHelper.HasPrintableContent(dgvScores);
        }

        // ══════════════════════════════════════════════════════════════════
        // SUMMARY LABEL
        // ══════════════════════════════════════════════════════════════════
        private void UpdateSummaryLabel()
        {
            int total = 0; decimal scoreSum = 0;
            foreach (DataGridViewRow row in dgvScores.Rows)
            {
                if (row.IsNewRow) continue;
                total++;
                if (row.Cells["Score"].Value != null && row.Cells["Score"].Value != DBNull.Value)
                    scoreSum += Convert.ToDecimal(row.Cells["Score"].Value);
            }
            decimal avg = total > 0 ? scoreSum / total : 0;
            lblSummary.Text = $"Total Records: {total}  |  Average Score: {avg:0.##}";
        }

        // ══════════════════════════════════════════════════════════════════
        // VALIDATE
        // ══════════════════════════════════════════════════════════════════
        private bool ValidateInput()
        {
            if (cmbStudent.SelectedIndex < 0 || cmbStudent.SelectedValue == null)
            { MessageBox.Show("Please select a Student.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); cmbStudent.Focus(); return false; }
            if (cmbSubject.SelectedIndex < 0 || cmbSubject.SelectedValue == null)
            { MessageBox.Show("Please select a Subject.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); cmbSubject.Focus(); return false; }
            if (cmbAcademicYear.SelectedIndex < 0)
            { MessageBox.Show("Please select an Academic Year.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); cmbAcademicYear.Focus(); return false; }
            if (cmbTerm.SelectedIndex < 0)
            { MessageBox.Show("Please select a Term.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); cmbTerm.Focus(); return false; }
            if (cmbScoreType.SelectedIndex < 0)
            { MessageBox.Show("Please select a Score Type.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); cmbScoreType.Focus(); return false; }
            return true;
        }

        // ══════════════════════════════════════════════════════════════════
        // BUTTON EVENTS
        // ══════════════════════════════════════════════════════════════════
        private void btnAdd_Click(object sender, EventArgs e)
        {
            ClearInputFields();
            SetEditMode(true);
            _currentScoreId = 0;
            grpInput.Text = "Score Entry  [NEW]";
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (dgvScores.SelectedRows.Count == 0) return;
            var row = dgvScores.SelectedRows[0];
            _currentScoreId = Convert.ToInt32(row.Cells["ScoreID"].Value);

            // Populate input fields from selected row
            string studentName = row.Cells["StudentName"].Value?.ToString() ?? "";
            string subjectName = row.Cells["SubjectName"].Value?.ToString() ?? "";

            // Match combo by display text
            for (int i = 0; i < cmbStudent.Items.Count; i++)
                if (cmbStudent.GetItemText(cmbStudent.Items[i]) == studentName)
                { cmbStudent.SelectedIndex = i; break; }

            for (int i = 0; i < cmbSubject.Items.Count; i++)
                if (cmbSubject.GetItemText(cmbSubject.Items[i]) == subjectName)
                { cmbSubject.SelectedIndex = i; break; }

            txtClass.Text = row.Cells["Class"].Value?.ToString() ?? "";
            cmbAcademicYear.Text = row.Cells["AcademicYear"].Value?.ToString() ?? "";
            cmbTerm.Text = row.Cells["Term"].Value?.ToString() ?? "";
            cmbScoreType.Text = row.Cells["ScoreType"].Value?.ToString() ?? "";
            txtRemarks.Text = row.Cells["Remarks"].Value?.ToString() ?? "";

            if (row.Cells["Score"].Value != null && row.Cells["Score"].Value != DBNull.Value)
                nudScore.Value = Convert.ToDecimal(row.Cells["Score"].Value);

            SetEditMode(true);
            grpInput.Text = "Score Entry  [EDIT]";
            UpdateGradePreview();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (!ValidateInput()) return;
            try
            {
                int studentId = Convert.ToInt32(cmbStudent.SelectedValue);
                int subjectId = Convert.ToInt32(cmbSubject.SelectedValue);
                string cls = txtClass.Text.Trim();
                string year = cmbAcademicYear.Text;
                string term = cmbTerm.Text;
                string scoreType = cmbScoreType.Text;
                decimal score = nudScore.Value;
                string grade = CalculateGrade(score); // always auto-calculate on save
                string remarks = txtRemarks.Text.Trim();

                // Duplicate check (same student + subject + year + term + type)
                if (_currentScoreId == 0)
                {
                    int dup = Convert.ToInt32(DbHelper.ExecuteScalar(@"
                        SELECT COUNT(*) FROM Scores
                        WHERE StudentID   = @SID AND SubjectID  = @SUBID
                          AND AcademicYear = @Year AND Term      = @Term
                          AND ScoreType   = @Type",
                        new[]
                        {
                            new SqlParameter("@SID",   studentId),
                            new SqlParameter("@SUBID", subjectId),
                            new SqlParameter("@Year",  year),
                            new SqlParameter("@Term",  term),
                            new SqlParameter("@Type",  scoreType)
                        }));

                    if (dup > 0)
                    {
                        MessageBox.Show(
                            "A score already exists for this Student / Subject / Year / Term / Type.\n" +
                            "Please use Edit to update it.",
                            "Duplicate Detected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }

                string query;
                SqlParameter[] param;

                if (_currentScoreId == 0) // INSERT
                {
                    query = @"
                        INSERT INTO Scores
                            (StudentID, SubjectID, Class, AcademicYear, Term, ScoreType, Score, Grade, Remarks, RecordedDate, RecordedBy)
                        VALUES
                            (@StudentID, @SubjectID, @Class, @Year, @Term, @ScoreType, @Score, @Grade, @Remarks, @Date, @By)";
                    param = new[]
                    {
                        new SqlParameter("@StudentID", studentId),
                        new SqlParameter("@SubjectID", subjectId),
                        new SqlParameter("@Class",     cls),
                        new SqlParameter("@Year",      year),
                        new SqlParameter("@Term",      term),
                        new SqlParameter("@ScoreType", scoreType),
                        new SqlParameter("@Score",     score),
                        new SqlParameter("@Grade",     grade),
                        new SqlParameter("@Remarks",   string.IsNullOrEmpty(remarks) ? (object)DBNull.Value : remarks),
                        new SqlParameter("@Date",      DateTime.Today),
                        new SqlParameter("@By",        DBNull.Value)  // pass logged-in UserID if available
                    };
                }
                else // UPDATE
                {
                    query = @"
                        UPDATE Scores SET
                            StudentID    = @StudentID,
                            SubjectID    = @SubjectID,
                            Class        = @Class,
                            AcademicYear = @Year,
                            Term         = @Term,
                            ScoreType    = @ScoreType,
                            Score        = @Score,
                            Grade        = @Grade,
                            Remarks      = @Remarks
                        WHERE ScoreID = @ScoreID";
                    param = new[]
                    {
                        new SqlParameter("@StudentID", studentId),
                        new SqlParameter("@SubjectID", subjectId),
                        new SqlParameter("@Class",     cls),
                        new SqlParameter("@Year",      year),
                        new SqlParameter("@Term",      term),
                        new SqlParameter("@ScoreType", scoreType),
                        new SqlParameter("@Score",     score),
                        new SqlParameter("@Grade",     grade),
                        new SqlParameter("@Remarks",   string.IsNullOrEmpty(remarks) ? (object)DBNull.Value : remarks),
                        new SqlParameter("@ScoreID",   _currentScoreId)
                    };
                }

                DbHelper.ExecuteNonQuery(query, param);
                LoadScores();
                SetEditMode(false);
                grpInput.Text = "Score Entry";
                MessageBox.Show("Score saved successfully.", "Success",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving score: " + ex.Message,
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (UserRole != "Admin")
            {
                MessageBox.Show("You do not have permission to delete scores.",
                                "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (dgvScores.SelectedRows.Count == 0) return;

            var row = dgvScores.SelectedRows[0];
            int scoreId = Convert.ToInt32(row.Cells["ScoreID"].Value);
            string name = row.Cells["StudentName"].Value?.ToString() ?? "";
            string subj = row.Cells["SubjectName"].Value?.ToString() ?? "";

            if (MessageBox.Show(
                $"Delete score for:\n\nStudent : {name}\nSubject : {subj}?",
                "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning)
                != DialogResult.Yes) return;

            try
            {
                // ✅ Check if an evaluation already exists for this student+term
                // If yes — warn teacher the evaluation's exam score will become stale
                // until next Edit+Save in ucEvaluation (which auto-recalculates from Scores)
                string term = row.Cells["AcademicYear"].Value?.ToString() ?? "";
                int studentIdForCheck = Convert.ToInt32(row.Cells["ScoreID"].Value); // just for block scope

                // Re-read studentId from the actual Scores record
                object evalCheck = DbHelper.ExecuteScalar(@"
        SELECT COUNT(*)
        FROM   Evaluations ev
        INNER JOIN Enrollments e ON ev.EnrollmentID = e.EnrollmentID
        INNER JOIN Scores sc
               ON sc.StudentID = e.StudentID
              AND sc.SubjectID = e.SubjectID
        WHERE  sc.ScoreID = @id",
                    new[] { new SqlParameter("@id", scoreId) });

                int evalCount = evalCheck != null && evalCheck != DBNull.Value
                                ? Convert.ToInt32(evalCheck) : 0;

                if (evalCount > 0)
                {
                    var warnResult = MessageBox.Show(
                        $"⚠  An evaluation already exists for {name} in this term.\n\n" +
                        $"Deleting this score will make the evaluation's Exam Score stale\n" +
                        $"until a teacher re-opens and saves the evaluation in ucEvaluation\n" +
                        $"(it will auto-recalculate from remaining scores).\n\n" +
                        $"Delete this score anyway?",
                        "Evaluation Exists — Confirm",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                    if (warnResult != DialogResult.Yes) return;
                }

                DbHelper.ExecuteNonQuery(
                    "DELETE FROM Scores WHERE ScoreID = @id",
                    new[] { new SqlParameter("@id", scoreId) });
                LoadScores();
                MessageBox.Show("Score deleted." +
                                (evalCount > 0 ? "\n\nReminder: Open ucEvaluation and re-save\nthis student's evaluation to refresh the exam score." : ""),
                                "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error deleting: " + ex.Message,
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            SetEditMode(false);
            grpInput.Text = "Score Entry";
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            _loading = true;
            PopulateFilterCombos();
            _loading = false;
            LoadScores();
        }

        private void btnPrint_Click(object sender, EventArgs e)
        {
            if (!GridPrintHelper.HasPrintableContent(dgvScores))
            {
                MessageBox.Show("There are no score records to print.",
                    "Print", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                new GridPrintHelper("Score Report", dgvScores).ShowPreview();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error preparing print preview: " + ex.Message,
                    "Print Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

}
