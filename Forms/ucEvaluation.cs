using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using SchoolManagementSystem.DataAccess;

namespace SchoolManagementSystem.Forms
{
    public partial class ucEvaluation : UserControl
    {
        public string UserRole { get; set; } = "";

        // ── Scoring weights ────────────────────────────────────────────────
        private const decimal EXAM_WEIGHT = 0.7m;
        private const decimal ATTENDANCE_WEIGHT = 0.3m;
        private const decimal PASS_MARK = 50.0m;

        // ── Prevent filter events during setup ─────────────────────────────
        private bool _loading = false;

        public ucEvaluation()
        {
            InitializeComponent();
        }

        // ════════════════════════════════════════════════════════════════════
        // LOAD
        // ════════════════════════════════════════════════════════════════════
        private void ucEvaluation_Load(object sender, EventArgs e)
        {
            // ✅ Wire events ONCE here — not inside LoadEvaluations()
            dgvEvaluations.DataError += (s, ev) => ev.ThrowException = false;
            dgvEvaluations.CellFormatting += dgvEvaluations_CellFormatting;
            dgvEvaluations.SelectionChanged += dgvEvaluations_SelectionChanged;

            _loading = true;
            LoadFilters();
            _loading = false;

            LoadEvaluations();
            ApplyRoleSecurity();
        }

        // ════════════════════════════════════════════════════════════════════
        // ROLE SECURITY
        // ════════════════════════════════════════════════════════════════════
        private void ApplyRoleSecurity()
        {
            bool isAdmin = UserRole == "Admin";
            bool isTeacher = UserRole == "Teacher";

            btnAdd.Visible = isAdmin || isTeacher;
            btnEdit.Visible = isAdmin || isTeacher;
            btnDelete.Visible = true;              // ← always visible
            btnDelete.Enabled = isAdmin;           // ← only Admin can click
        }

        // ════════════════════════════════════════════════════════════════════
        // LOAD FILTERS
        // ════════════════════════════════════════════════════════════════════
        private void LoadFilters()
        {
            try
            {
                // Student combo
                DataTable dtS = DbHelper.ExecuteQuery(
                    "SELECT StudentID, FullName FROM Students ORDER BY FullName");
                DataRow bS = dtS.NewRow();
                bS["StudentID"] = 0;
                bS["FullName"] = "-- All Students --";
                dtS.Rows.InsertAt(bS, 0);

                cmbFilterStudent.DataSource = null;
                cmbFilterStudent.DataSource = dtS;
                cmbFilterStudent.DisplayMember = "FullName";
                cmbFilterStudent.ValueMember = "StudentID";
                cmbFilterStudent.SelectedIndex = 0;

                // Subject combo
                DataTable dtSub = DbHelper.ExecuteQuery(
                    "SELECT SubjectID, SubjectName FROM Subjects ORDER BY SubjectName");
                DataRow bSub = dtSub.NewRow();
                bSub["SubjectID"] = 0;
                bSub["SubjectName"] = "-- All Subjects --";
                dtSub.Rows.InsertAt(bSub, 0);

                cmbFilterSubject.DataSource = null;
                cmbFilterSubject.DataSource = dtSub;
                cmbFilterSubject.DisplayMember = "SubjectName";
                cmbFilterSubject.ValueMember = "SubjectID";
                cmbFilterSubject.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading filters: " + ex.Message,
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // SAFE COMBO READER — avoids DataRowView cast error
        // ════════════════════════════════════════════════════════════════════
        private int GetComboIntValue(ComboBox cmb, string columnName)
        {
            if (cmb.SelectedItem is DataRowView drv)
            {
                var raw = drv[columnName];
                if (raw != null && raw != DBNull.Value)
                    return Convert.ToInt32(raw);
            }
            return 0;
        }

        // ════════════════════════════════════════════════════════════════════
        // LOAD EVALUATIONS GRID
        // ════════════════════════════════════════════════════════════════════
        private void LoadEvaluations(int filterStudentId = -1, int filterSubjectId = -1)
        {
            try
            {
                string where = "WHERE 1=1";
                var paramList = new List<SqlParameter>();

                if (filterStudentId > 0)
                {
                    where += " AND s.StudentID = @StudentID";
                    paramList.Add(new SqlParameter("@StudentID", filterStudentId));
                }
                if (filterSubjectId > 0)
                {
                    where += " AND sub.SubjectID = @SubjectID";
                    paramList.Add(new SqlParameter("@SubjectID", filterSubjectId));
                }

                string query = $@"
            SELECT
                ev.EvaluationID,
                s.FullName                                        AS StudentName,
                sub.SubjectName                                   AS SubjectName,
                e.Term,
                ev.Score                                          AS ExamScore,
                ev.AttendanceScore,
                ROUND((ev.Score * 0.7) + (ev.AttendanceScore * 0.3), 2) AS FinalScore,
                ev.Status,
                ev.Comments,
                ev.EvaluationDate
            FROM  Evaluations ev
            INNER JOIN Enrollments e   ON ev.EnrollmentID = e.EnrollmentID
            INNER JOIN Students    s   ON e.StudentID     = s.StudentID
            INNER JOIN Subjects    sub ON e.SubjectID     = sub.SubjectID
            {where}
            ORDER BY s.FullName, sub.SubjectName";

                DataTable dt = DbHelper.ExecuteQuery(query, paramList.ToArray());

                // ✅ Step 1 — Add Remark to DataTable BEFORE binding
                dt.Columns.Add("Remark", typeof(string));
                foreach (DataRow row in dt.Rows)
                {
                    var finalVal = row["FinalScore"];
                    if (finalVal != null && finalVal != DBNull.Value)
                    {
                        decimal final = Convert.ToDecimal(finalVal);
                        row["Remark"] = final >= PASS_MARK ? "PASSED" : "FAILED";
                    }
                    else
                    {
                        row["Remark"] = "N/A";
                    }
                }

                // ✅ Step 2 — Bind data
                dgvEvaluations.DataSource = null;
                dgvEvaluations.Columns.Clear();
                dgvEvaluations.AutoGenerateColumns = true;
                dgvEvaluations.DataSource = dt;

                // ✅ Step 3 — Headers (columns now exist)
                dgvEvaluations.Columns["EvaluationID"].HeaderText = "ID";
                dgvEvaluations.Columns["StudentName"].HeaderText = "Student";
                dgvEvaluations.Columns["SubjectName"].HeaderText = "Subject";
                dgvEvaluations.Columns["Term"].HeaderText = "Term";
                dgvEvaluations.Columns["ExamScore"].HeaderText = "Exam (70%)";
                dgvEvaluations.Columns["AttendanceScore"].HeaderText = "Attendance (30%)";
                dgvEvaluations.Columns["FinalScore"].HeaderText = "Final Score";
                dgvEvaluations.Columns["Status"].HeaderText = "Status";
                dgvEvaluations.Columns["Comments"].HeaderText = "Comments";
                dgvEvaluations.Columns["EvaluationDate"].HeaderText = "Evaluated On";
                dgvEvaluations.Columns["Remark"].HeaderText = "Remark";

                // ✅ Step 4 — Column widths
                dgvEvaluations.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
                dgvEvaluations.Columns["EvaluationID"].MinimumWidth = 40;
                dgvEvaluations.Columns["StudentName"].MinimumWidth = 130;
                dgvEvaluations.Columns["SubjectName"].MinimumWidth = 120;
                dgvEvaluations.Columns["Term"].MinimumWidth = 80;
                dgvEvaluations.Columns["ExamScore"].MinimumWidth = 90;
                dgvEvaluations.Columns["AttendanceScore"].MinimumWidth = 110;
                dgvEvaluations.Columns["FinalScore"].MinimumWidth = 90;
                dgvEvaluations.Columns["Status"].MinimumWidth = 90;
                dgvEvaluations.Columns["Comments"].MinimumWidth = 140;
                dgvEvaluations.Columns["EvaluationDate"].MinimumWidth = 100;
                dgvEvaluations.Columns["Remark"].MinimumWidth = 80;

                // ✅ Step 5 — Column alignment
                dgvEvaluations.Columns["ExamScore"].DefaultCellStyle.Alignment =
                    DataGridViewContentAlignment.MiddleCenter;
                dgvEvaluations.Columns["AttendanceScore"].DefaultCellStyle.Alignment =
                    DataGridViewContentAlignment.MiddleCenter;
                dgvEvaluations.Columns["FinalScore"].DefaultCellStyle.Alignment =
                    DataGridViewContentAlignment.MiddleCenter;
                dgvEvaluations.Columns["Remark"].DefaultCellStyle.Alignment =
                    DataGridViewContentAlignment.MiddleCenter;
                dgvEvaluations.Columns["Remark"].DefaultCellStyle.Font =
                    new Font(dgvEvaluations.Font, FontStyle.Bold);

                // ✅ Step 6 — Header colors (safe inside foreach — no null risk)
                dgvEvaluations.EnableHeadersVisualStyles = false;
                dgvEvaluations.ColumnHeadersHeightSizeMode =
                    DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
                dgvEvaluations.ColumnHeadersHeight = 38;

                foreach (DataGridViewColumn col in dgvEvaluations.Columns)
                {
                    col.HeaderCell.Style.ForeColor = Color.White;
                    col.HeaderCell.Style.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                    col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;

                    switch (col.Name)
                    {
                        case "ExamScore":
                            col.HeaderCell.Style.BackColor = Color.FromArgb(41, 128, 185); break; // Blue
                        case "AttendanceScore":
                            col.HeaderCell.Style.BackColor = Color.FromArgb(39, 174, 96); break; // Green
                        case "FinalScore":
                            col.HeaderCell.Style.BackColor = Color.FromArgb(142, 68, 173); break; // Purple
                        case "Remark":
                            col.HeaderCell.Style.BackColor = Color.FromArgb(211, 84, 0); break; // Orange
                        default:
                            col.HeaderCell.Style.BackColor = Color.FromArgb(44, 62, 80); break; // Navy
                    }
                }

                // ✅ Step 7 — Row & grid styling
                dgvEvaluations.RowTemplate.Height = 30;
                dgvEvaluations.GridColor = Color.FromArgb(210, 215, 220);
                dgvEvaluations.BorderStyle = BorderStyle.None;
                dgvEvaluations.BackgroundColor = Color.White;

                dgvEvaluations.RowsDefaultCellStyle.BackColor = Color.White;
                dgvEvaluations.RowsDefaultCellStyle.ForeColor = Color.FromArgb(40, 40, 40);
                dgvEvaluations.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(235, 245, 255);
                dgvEvaluations.DefaultCellStyle.SelectionBackColor = Color.FromArgb(41, 128, 185);
                dgvEvaluations.DefaultCellStyle.SelectionForeColor = Color.White;
                dgvEvaluations.DefaultCellStyle.Font = new Font("Segoe UI", 9f);

                // ✅ Step 8 — Behaviour
                dgvEvaluations.ScrollBars = ScrollBars.Both;
                dgvEvaluations.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                dgvEvaluations.MultiSelect = false;
                dgvEvaluations.ReadOnly = true;
                dgvEvaluations.RowHeadersVisible = false;
                dgvEvaluations.AllowUserToAddRows = false;

                UpdateSummaryLabel();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading evaluations: " + ex.Message,
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // CELL FORMATTING
        // ════════════════════════════════════════════════════════════════════
        private void dgvEvaluations_CellFormatting(object sender,
            DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            string col = dgvEvaluations.Columns[e.ColumnIndex].Name;

            // ExamScore, AttendanceScore, FinalScore → show as "75.5%"
            if (col == "ExamScore" || col == "AttendanceScore" || col == "FinalScore")
            {
                if (e.Value == null || e.Value == DBNull.Value)
                {
                    e.Value = "N/A";
                    e.FormattingApplied = true;
                }
                else
                {
                    decimal val = Convert.ToDecimal(e.Value);
                    e.Value = $"{val:0.##}%";
                    e.FormattingApplied = true;

                    // Highlight FinalScore red if failing
                    if (col == "FinalScore")
                    {
                        e.CellStyle.ForeColor = val >= PASS_MARK
                            ? Color.DarkGreen : Color.DarkRed;
                        e.CellStyle.Font = new Font(dgvEvaluations.Font, FontStyle.Bold);
                    }
                }
                return;
            }

            // Remark → colored background
            if (col == "Remark")
            {
                string val = e.Value?.ToString();
                if (val == "PASSED")
                {
                    e.CellStyle.BackColor = Color.LightGreen;
                    e.CellStyle.ForeColor = Color.DarkGreen;
                }
                else if (val == "FAILED")
                {
                    e.CellStyle.BackColor = Color.FromArgb(255, 182, 193);
                    e.CellStyle.ForeColor = Color.DarkRed;
                }
                else
                {
                    e.CellStyle.BackColor = Color.LightGray;
                    e.CellStyle.ForeColor = Color.DimGray;
                }
                return;
            }

            // Status → colored text
            if (col == "Status")
            {
                string val = e.Value?.ToString();
                e.CellStyle.Font = new Font(dgvEvaluations.Font, FontStyle.Bold);
                e.CellStyle.ForeColor = val == "Completed"
                    ? Color.DarkGreen : Color.DarkOrange;
                return;
            }

            // EvaluationDate → dd/MM/yyyy
            if (col == "EvaluationDate")
            {
                if (e.Value == null || e.Value == DBNull.Value)
                {
                    e.Value = "";
                    e.FormattingApplied = true;
                }
                else if (e.Value is DateTime dt)
                {
                    e.Value = dt.ToString("dd/MM/yyyy");
                    e.FormattingApplied = true;
                }
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // SUMMARY LABEL
        // ════════════════════════════════════════════════════════════════════
        private void UpdateSummaryLabel()
        {
            int total = 0, passed = 0, failed = 0;

            foreach (DataGridViewRow row in dgvEvaluations.Rows)
            {
                if (row.IsNewRow) continue;
                total++;
                string remark = row.Cells["Remark"].Value?.ToString();
                if (remark == "PASSED") passed++;
                else if (remark == "FAILED") failed++;
            }

            lblSummary.Text = $"Total:{total} | Passed:{passed} | Failed:{failed}";
            lblSummary.ForeColor = Color.DarkBlue;
            lblSummary.Font = new Font(lblSummary.Font, FontStyle.Bold);
        }

        // ════════════════════════════════════════════════════════════════════
        // FILTER EVENTS
        // ════════════════════════════════════════════════════════════════════
        private void cmbFilterStudent_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            ApplyFilter();
        }

        private void cmbFilterSubject_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            int studentId = GetComboIntValue(cmbFilterStudent, "StudentID");
            int subjectId = GetComboIntValue(cmbFilterSubject, "SubjectID");

            LoadEvaluations(
                studentId > 0 ? studentId : -1,
                subjectId > 0 ? subjectId : -1
            );
        }

        // ════════════════════════════════════════════════════════════════════
        // GRID SELECTION
        // ════════════════════════════════════════════════════════════════════
        private void dgvEvaluations_SelectionChanged(object sender, EventArgs e)
        {

            bool has = dgvEvaluations.SelectedRows.Count > 0;
            bool isAdmin = UserRole == "Admin";
            bool isTeacher = UserRole == "Teacher";

            if (btnEdit != null) btnEdit.Enabled = has && (isAdmin || isTeacher);
            if (btnDelete != null) btnDelete.Enabled = has && isAdmin; // ← visible always, enabled only for Admin
        }

        // ════════════════════════════════════════════════════════════════════
        // ADD
        // ════════════════════════════════════════════════════════════════════
        private void btnAdd_Click(object sender, EventArgs e)
        {
            try
            {
                // ── In ucEvaluation.cs — replace btnAdd_Click's query only ──────────────
                string q = @"
                SELECT
                    e.EnrollmentID,
                    s.FullName      AS StudentName,
                    sub.SubjectName AS SubjectName,
                    e.Term,
                    ISNULL(e.Class, s.Class) AS Class,
                    SUBSTRING(e.Term, 1,
                        CASE WHEN CHARINDEX(' ', e.Term) > 0
                                THEN CHARINDEX(' ', e.Term) - 1
                                ELSE LEN(e.Term) END
                    ) AS AcademicYear
                FROM  Enrollments e
                INNER JOIN Students  s   ON e.StudentID = s.StudentID
                INNER JOIN Subjects  sub ON e.SubjectID = sub.SubjectID
                WHERE e.EnrollmentID NOT IN (SELECT EnrollmentID FROM Evaluations)
                ORDER BY s.FullName, sub.SubjectName";

                DataTable dt = DbHelper.ExecuteQuery(q);

                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show(
                        "All enrolled students already have evaluations.",
                        "No Pending Evaluations",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (var frm = new frmAddEvaluation(dt))
                {
                    if (frm.ShowDialog() != DialogResult.OK) return;

                    string insert = @"
                        INSERT INTO Evaluations
                            (EnrollmentID, Score, AttendanceScore, Status, Comments, EvaluationDate)
                        VALUES
                            (@EnrollmentID, @Score, @AttendanceScore, @Status, @Comments, @EvaluationDate)";

                    var param = new[]
                    {
                        new SqlParameter("@EnrollmentID",    frm.SelectedEnrollmentId),
                        new SqlParameter("@Score",           frm.ExamScore),
                        new SqlParameter("@AttendanceScore", frm.AttendanceScore),
                        new SqlParameter("@Status",          frm.Status),
                        new SqlParameter("@Comments",        string.IsNullOrEmpty(frm.Comments)
                                                             ? (object)DBNull.Value
                                                             : frm.Comments),
                        new SqlParameter("@EvaluationDate",  DateTime.Today)
                    };

                    DbHelper.ExecuteNonQuery(insert, param);
                    LoadEvaluations();
                    MessageBox.Show("Evaluation saved successfully.", "Success",
                                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message, "Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // EDIT
        // ════════════════════════════════════════════════════════════════════
        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (dgvEvaluations.SelectedRows.Count == 0) return;

            var row = dgvEvaluations.SelectedRows[0];
            int evalId = Convert.ToInt32(row.Cells["EvaluationID"].Value);
            string student = row.Cells["StudentName"].Value?.ToString() ?? "";
            string subject = row.Cells["SubjectName"].Value?.ToString() ?? "";

            decimal curExam = 0, curAttendance = 0;
            var examVal = row.Cells["ExamScore"].Value;
            var attVal = row.Cells["AttendanceScore"].Value;
            if (examVal != null && examVal != DBNull.Value)
                curExam = Convert.ToDecimal(examVal);
            if (attVal != null && attVal != DBNull.Value)
                curAttendance = Convert.ToDecimal(attVal);

            string curStatus = row.Cells["Status"].Value?.ToString() ?? "Completed";
            string curComments = row.Cells["Comments"].Value?.ToString() ?? "";

            using (var editFrm = new Form())
            {
                editFrm.Text = $"Edit — {student} / {subject}";
                editFrm.Size = new Size(460, 340);
                editFrm.StartPosition = FormStartPosition.CenterParent;
                editFrm.FormBorderStyle = FormBorderStyle.FixedDialog;
                editFrm.MaximizeBox = false;
                editFrm.BackColor = Color.White;

                const int LX = 20, IX = 170, LW = 145;
                int y = 20;

                void Lbl(string t) => editFrm.Controls.Add(new Label
                {
                    Text = t,
                    Location = new Point(LX, y + 5),
                    Size = new Size(LW, 20),
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold)
                });

                // Exam Score
                Lbl("Exam Score (70%) :");
                var nudExam = new NumericUpDown
                {
                    Location = new Point(IX, y),
                    Size = new Size(90, 26),
                    Minimum = 0,
                    Maximum = 100,
                    DecimalPlaces = 2,
                    Value = curExam
                };
                editFrm.Controls.Add(nudExam);
                y += 46;

                // Attendance
                Lbl("Attendance (30%) :");
                var nudAtt = new NumericUpDown
                {
                    Location = new Point(IX, y),
                    Size = new Size(90, 26),
                    Minimum = 0,
                    Maximum = 100,
                    DecimalPlaces = 2,
                    Value = curAttendance
                };
                editFrm.Controls.Add(nudAtt);
                y += 46;

                // Live final score preview
                var lblFinal = new Label
                {
                    Location = new Point(LX, y),
                    Size = new Size(400, 22),
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                    ForeColor = Color.DarkBlue
                };
                editFrm.Controls.Add(lblFinal);

                void UpdatePreview()
                {
                    decimal f = (nudExam.Value * EXAM_WEIGHT) +
                                (nudAtt.Value * ATTENDANCE_WEIGHT);
                    lblFinal.Text = $"Final Score: {f:0.##}%  →  " +
                                         (f >= PASS_MARK ? "✔ PASSED" : "✘ FAILED");
                    lblFinal.ForeColor = f >= PASS_MARK ? Color.DarkGreen : Color.DarkRed;
                }

                nudExam.ValueChanged += (s, ev) => UpdatePreview();
                nudAtt.ValueChanged += (s, ev) => UpdatePreview();
                UpdatePreview();
                y += 36;

                // Status
                Lbl("Status :");
                var cmbSt = new ComboBox
                {
                    Location = new Point(IX, y),
                    Size = new Size(150, 26),
                    DropDownStyle = ComboBoxStyle.DropDownList
                };
                cmbSt.Items.AddRange(new object[] { "Completed", "Incomplete" });
                cmbSt.Text = curStatus;
                editFrm.Controls.Add(cmbSt);
                y += 46;

                // Comments
                Lbl("Comments :");
                var txtC = new TextBox
                {
                    Location = new Point(IX, y),
                    Size = new Size(245, 26),
                    Text = curComments
                };
                editFrm.Controls.Add(txtC);
                y += 50;

                var btnUpd = new Button
                {
                    Text = "Update",
                    Location = new Point(IX, y),
                    Size = new Size(100, 32),
                    BackColor = Color.SteelBlue,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    DialogResult = DialogResult.OK
                };
                btnUpd.FlatAppearance.BorderSize = 0;

                var btnCnc = new Button
                {
                    Text = "Cancel",
                    Location = new Point(IX + 115, y),
                    Size = new Size(80, 32),
                    BackColor = Color.DimGray,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    DialogResult = DialogResult.Cancel
                };
                btnCnc.FlatAppearance.BorderSize = 0;

                editFrm.Controls.Add(btnUpd);
                editFrm.Controls.Add(btnCnc);
                editFrm.AcceptButton = btnUpd;
                editFrm.CancelButton = btnCnc;

                if (editFrm.ShowDialog() != DialogResult.OK) return;

                try
                {
                    string update = @"
                        UPDATE Evaluations SET
                            Score           = @Score,
                            AttendanceScore = @AttendanceScore,
                            Status          = @Status,
                            Comments        = @Comments
                        WHERE EvaluationID = @EvaluationID";

                    var param = new[]
                    {
                        new SqlParameter("@Score",           nudExam.Value),
                        new SqlParameter("@AttendanceScore", nudAtt.Value),
                        new SqlParameter("@Status",          cmbSt.Text),
                        new SqlParameter("@Comments",        string.IsNullOrEmpty(txtC.Text.Trim())
                                                             ? (object)DBNull.Value
                                                             : txtC.Text.Trim()),
                        new SqlParameter("@EvaluationID",    evalId)
                    };

                    DbHelper.ExecuteNonQuery(update, param);
                    LoadEvaluations();
                    MessageBox.Show("Evaluation updated successfully.", "Success",
                                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error updating: " + ex.Message, "Error",
                                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // DELETE
        // ════════════════════════════════════════════════════════════════════
        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (UserRole != "Admin")
            {
                MessageBox.Show("You do not have permission to delete records.",
                                "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var row = dgvEvaluations.SelectedRows[0];
            int evalId = Convert.ToInt32(row.Cells["EvaluationID"].Value);
            string student = row.Cells["StudentName"].Value?.ToString() ?? "";
            string subject = row.Cells["SubjectName"].Value?.ToString() ?? "";

            if (MessageBox.Show(
                $"Delete evaluation?\n\nStudent : {student}\nSubject : {subject}",
                "Confirm Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes) return;

            try
            {
                DbHelper.ExecuteNonQuery(
                    "DELETE FROM Evaluations WHERE EvaluationID = @id",
                    new[] { new SqlParameter("@id", evalId) });

                LoadEvaluations();
                MessageBox.Show("Evaluation deleted.", "Success",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message, "Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // REFRESH
        // ════════════════════════════════════════════════════════════════════
        private void btnRefresh_Click(object sender, EventArgs e)
        {
            _loading = true;
            cmbFilterStudent.SelectedIndex = 0;
            cmbFilterSubject.SelectedIndex = 0;
            _loading = false;
            LoadEvaluations();
        }
    }
}