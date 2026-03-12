using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using SchoolManagementSystem.DataAccess;

namespace SchoolManagementSystem.Forms
{
    public partial class ucEnrollment : UserControl
    {
        public string UserRole { get; set; } = "";

        // Flag to prevent combo events firing during load
        private bool _loading = false;

        public ucEnrollment()
        {
          
            InitializeComponent();
        }

        // ════════════════════════════════════════════════
        // LOAD
        // ════════════════════════════════════════════════
        private void ucEnrollment_Load(object sender, EventArgs e)
        {
            _loading = true;

            LoadTermCombo();        // term first (needed by subject filter)
            LoadStudentsCombo();    // then students
            LoadSubjectsCombo();    // subjects (no filter yet - no student selected)
            LoadEnrollmentsGrid();  // show all enrollments

            _loading = false;

            // Role restriction
            if (UserRole != "Admin")
            {
                btnRemoveEnrollment.Visible = false;
                btnRemoveEnrollment.Enabled = false;
            }
        }

        // ════════════════════════════════════════════════
        // TERM COMBO
        // ════════════════════════════════════════════════
        private void LoadTermCombo()
        {
            cmbTerm.DataSource = null;
            cmbTerm.Items.Clear();
            cmbTerm.DropDownStyle = ComboBoxStyle.DropDownList;

            // ✅ Must match EXACTLY what is stored in your DB
            cmbTerm.Items.AddRange(new object[]
            {
                "2025-2026 T1",
                "2025-2026 T2",
                "2025-2026 T3",
                "2026-2027 T1",
                "2026-2027 T2",
                "2026-2027 T3"
            });

            cmbTerm.SelectedIndex = 0;
        }

        // ════════════════════════════════════════════════
        // STUDENT COMBO
        // ════════════════════════════════════════════════
        private void LoadStudentsCombo()
        {
            try
            {
                string q = "SELECT StudentID, FullName FROM Students ORDER BY FullName";
                DataTable dt = DbHelper.ExecuteQuery(q);

                // ✅ Add placeholder as first row
                DataRow blank = dt.NewRow();
                blank["StudentID"] = DBNull.Value;
                blank["FullName"] = "-- Select Student --";
                dt.Rows.InsertAt(blank, 0);

                // ✅ Fully detach before re-binding to avoid "nn" ghost
                cmbStudents.SelectedIndexChanged -= cmbStudents_SelectedIndexChanged;
                cmbStudents.DataSource = null;
                cmbStudents.Items.Clear();
                cmbStudents.DataSource = dt;
                cmbStudents.DisplayMember = "FullName";
                cmbStudents.ValueMember = "StudentID";
                cmbStudents.SelectedIndex = 0;
                cmbStudents.SelectedIndexChanged += cmbStudents_SelectedIndexChanged;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading students: " + ex.Message,
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ════════════════════════════════════════════════
        // SUBJECT COMBO — filters based on student + term
        // ════════════════════════════════════════════════
        private void LoadSubjectsCombo()
        {
            try
            {
                DataTable dt;

                // Check if a real student is selected (not placeholder)
                bool hasStudent = cmbStudents.SelectedIndex > 0
                                  && cmbStudents.SelectedValue != null
                                  && cmbStudents.SelectedValue != DBNull.Value;

                string term = cmbTerm.SelectedItem?.ToString() ?? "";
                      
                if (hasStudent && !string.IsNullOrEmpty(term))
                {
                    int studentId = Convert.ToInt32(cmbStudents.SelectedValue);

                    // ✅ ONLY show subjects NOT yet enrolled for this student + term
                    string q = @"
                        SELECT SubjectID, SubjectName
                        FROM   Subjects
                        WHERE  SubjectID NOT IN (
                            SELECT SubjectID 
                            FROM   Enrollments
                            WHERE  StudentID = @StudentID 
                              AND  Term      = @Term
                        )
                        ORDER BY SubjectName";

                    var param = new[]
                    {
                        new SqlParameter("@StudentID", studentId),
                        new SqlParameter("@Term",      term)
                    };

                    dt = DbHelper.ExecuteQuery(q, param);
                }
                else
                {
                    // No student selected — show all subjects
                    string q = "SELECT SubjectID, SubjectName FROM Subjects ORDER BY SubjectName";
                    dt = DbHelper.ExecuteQuery(q);
                }

                // Add placeholder row
                DataRow blank = dt.NewRow();
                blank["SubjectID"] = DBNull.Value;
                blank["SubjectName"] = dt.Rows.Count == 0
                                       ? "-- No available subjects --"
                                       : "-- Select Subject --";
                dt.Rows.InsertAt(blank, 0);

                cmbSubjects.SelectedIndexChanged -= cmbSubjects_SelectedIndexChanged;
                cmbSubjects.DataSource = null;
                cmbSubjects.Items.Clear();
                cmbSubjects.DataSource = dt;
                cmbSubjects.DisplayMember = "SubjectName";
                cmbSubjects.ValueMember = "SubjectID";
                cmbSubjects.SelectedIndex = 0;
                cmbSubjects.SelectedIndexChanged += cmbSubjects_SelectedIndexChanged;

                // Disable Enroll if no real subjects available
                btnEnroll.Enabled = dt.Rows.Count > 1;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading subjects: " + ex.Message,
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ════════════════════════════════════════════════
        // GRID — shows enrollments (optionally filtered)
        // ════════════════════════════════════════════════
        private void LoadEnrollmentsGrid(int filterStudentId = -1)
        {
            try
            {
                DataTable dt;

                if (filterStudentId > 0)
                {
                    string q = @"
                SELECT 
                    e.EnrollmentID,
                    s.FullName      AS StudentName,
                    sub.SubjectName AS SubjectName,
                    e.EnrollmentDate,
                    e.Term
                FROM  Enrollments e
                INNER JOIN Students s   ON e.StudentID = s.StudentID
                INNER JOIN Subjects sub ON e.SubjectID = sub.SubjectID
                WHERE e.StudentID = @StudentID
                ORDER BY sub.SubjectName";
                    dt = DbHelper.ExecuteQuery(q, new[] { new SqlParameter("@StudentID", filterStudentId) });
                }
                else
                {
                    string q = @"
                SELECT 
                    e.EnrollmentID,
                    s.FullName      AS StudentName,
                    sub.SubjectName AS SubjectName,
                    e.EnrollmentDate,
                    e.Term
                FROM  Enrollments e
                INNER JOIN Students s   ON e.StudentID = s.StudentID
                INNER JOIN Subjects sub ON e.SubjectID = sub.SubjectID
                ORDER BY s.FullName, sub.SubjectName";
                    dt = DbHelper.ExecuteQuery(q);
                }

                // ✅ Step 1 — Bind data first
                dgvEnrollments.DataSource = null;
                dgvEnrollments.Columns.Clear();
                dgvEnrollments.AutoGenerateColumns = true;
                dgvEnrollments.DataSource = dt;

                // ✅ Step 2 — Hide ID
                if (dgvEnrollments.Columns.Contains("EnrollmentID"))
                    dgvEnrollments.Columns["EnrollmentID"].Visible = false;

                // ✅ Step 3 — Friendly headers
                if (dgvEnrollments.Columns.Contains("StudentName"))
                    dgvEnrollments.Columns["StudentName"].HeaderText = "Student";
                if (dgvEnrollments.Columns.Contains("SubjectName"))
                    dgvEnrollments.Columns["SubjectName"].HeaderText = "Subject";
                if (dgvEnrollments.Columns.Contains("EnrollmentDate"))
                {
                    dgvEnrollments.Columns["EnrollmentDate"].HeaderText = "Enrolled On";
                    dgvEnrollments.Columns["EnrollmentDate"].DefaultCellStyle.Format = "dd/MM/yyyy";
                }
                if (dgvEnrollments.Columns.Contains("Term"))
                    dgvEnrollments.Columns["Term"].HeaderText = "Term";

                // ✅ Step 4 — Fill weights
                void SetFill(string name, float weight, int min)
                {
                    if (!dgvEnrollments.Columns.Contains(name)) return;
                    dgvEnrollments.Columns[name].FillWeight = weight;
                    dgvEnrollments.Columns[name].MinimumWidth = min;
                }

                dgvEnrollments.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                SetFill("StudentName", 200, 160);
                SetFill("SubjectName", 170, 130);
                SetFill("EnrollmentDate", 120, 100);
                SetFill("Term", 110, 90);

                // ✅ Step 5 — Header colors (safe foreach — no null risk)
                dgvEnrollments.EnableHeadersVisualStyles = false;
                dgvEnrollments.ColumnHeadersHeightSizeMode =
                    DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
                dgvEnrollments.ColumnHeadersHeight = 38;

                foreach (DataGridViewColumn col in dgvEnrollments.Columns)
                {
                    col.HeaderCell.Style.ForeColor = Color.White;
                    col.HeaderCell.Style.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                    col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;

                    switch (col.Name)
                    {
                        case "StudentName":
                            col.HeaderCell.Style.BackColor = Color.FromArgb(41, 128, 185); break; // Blue
                        case "SubjectName":
                            col.HeaderCell.Style.BackColor = Color.FromArgb(39, 174, 96); break; // Green
                        case "EnrollmentDate":
                            col.HeaderCell.Style.BackColor = Color.FromArgb(142, 68, 173); break; // Purple
                        case "Term":
                            col.HeaderCell.Style.BackColor = Color.FromArgb(211, 84, 0); break; // Orange
                        default:
                            col.HeaderCell.Style.BackColor = Color.FromArgb(44, 62, 80); break; // Navy
                    }
                }

                // ✅ Step 6 — Row & grid styling
                dgvEnrollments.RowTemplate.Height = 30;
                dgvEnrollments.GridColor = Color.FromArgb(210, 215, 220);
                dgvEnrollments.BorderStyle = BorderStyle.None;
                dgvEnrollments.BackgroundColor = Color.White;

                dgvEnrollments.RowsDefaultCellStyle.BackColor = Color.White;
                dgvEnrollments.RowsDefaultCellStyle.ForeColor = Color.FromArgb(40, 40, 40);
                dgvEnrollments.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(235, 245, 255);
                dgvEnrollments.DefaultCellStyle.SelectionBackColor = Color.FromArgb(41, 128, 185);
                dgvEnrollments.DefaultCellStyle.SelectionForeColor = Color.White;
                dgvEnrollments.DefaultCellStyle.Font = new Font("Segoe UI", 9f);

                // ✅ Step 7 — Behaviour
                dgvEnrollments.ScrollBars = ScrollBars.Both;
                dgvEnrollments.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
                dgvEnrollments.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
                dgvEnrollments.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                dgvEnrollments.MultiSelect = false;
                dgvEnrollments.ReadOnly = true;
                dgvEnrollments.RowHeadersVisible = false;
                dgvEnrollments.AllowUserToAddRows = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading enrollments: " + ex.Message,
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ════════════════════════════════════════════════
        // COMBO EVENTS
        // ════════════════════════════════════════════════
        private void cmbStudents_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_loading) return;

            bool hasStudent = cmbStudents.SelectedIndex > 0
                              && cmbStudents.SelectedValue != null
                              && cmbStudents.SelectedValue != DBNull.Value;

            if (hasStudent)
            {
                int studentId = Convert.ToInt32(cmbStudents.SelectedValue);
                LoadEnrollmentsGrid(studentId); // filter grid to this student
            }
            else
            {
                LoadEnrollmentsGrid(); // show all
            }

            // Re-filter subjects for new student
            LoadSubjectsCombo();
        }

        private void cmbTerm_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_loading) return;

            // Term changed — re-filter subjects
            LoadSubjectsCombo();
        }

        private void cmbSubjects_SelectedIndexChanged(object sender, EventArgs e)
        {
            // Reserved for future use (e.g. subject details preview)
        }

        // ════════════════════════════════════════════════
        // ENROLL BUTTON
        // ════════════════════════════════════════════════
        private void btnEnroll_Click(object sender, EventArgs e)
        {
            // Validate student
            if (cmbStudents.SelectedIndex <= 0
                || cmbStudents.SelectedValue == null
                || cmbStudents.SelectedValue == DBNull.Value)
            {
                MessageBox.Show("Please select a Student.", "Validation",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbStudents.Focus();
                return;
            }

            // Validate subject
            if (cmbSubjects.SelectedIndex <= 0
                || cmbSubjects.SelectedValue == null
                || cmbSubjects.SelectedValue == DBNull.Value)
            {
                MessageBox.Show("Please select a Subject.", "Validation",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbSubjects.Focus();
                return;
            }

            // Validate term
            if (cmbTerm.SelectedIndex == -1)
            {
                MessageBox.Show("Please select a Term.", "Validation",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbTerm.Focus();
                return;
            }

            int studentId = Convert.ToInt32(cmbStudents.SelectedValue);
            int subjectId = Convert.ToInt32(cmbSubjects.SelectedValue);
            string term = cmbTerm.SelectedItem.ToString();
            string studentName = cmbStudents.Text;
            string subjectName = cmbSubjects.Text;

            // Confirm
            if (MessageBox.Show(
                $"Confirm Enrollment?\n\n" +
                $"Student : {studentName}\n" +
                $"Subject : {subjectName}\n" +
                $"Term    : {term}",
                "Confirm",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            // Insert
            try
            {
                string insertQuery = @"
                    INSERT INTO Enrollments (StudentID, SubjectID, EnrollmentDate, Term)
                    VALUES (@StudentID, @SubjectID, @EnrollmentDate, @Term)";

                var insertParams = new[]
                {
                    new SqlParameter("@StudentID",      studentId),
                    new SqlParameter("@SubjectID",      subjectId),
                    new SqlParameter("@EnrollmentDate", DateTime.Today),
                    new SqlParameter("@Term",           term)
                };

                DbHelper.ExecuteNonQuery(insertQuery, insertParams);

                // Refresh grid and subject combo for this student
                LoadEnrollmentsGrid(studentId);
                LoadSubjectsCombo(); // removes the just-enrolled subject from list

                MessageBox.Show(
                    $"{studentName} enrolled in {subjectName} successfully!",
                    "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error enrolling: " + ex.Message,
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ════════════════════════════════════════════════
        // REMOVE BUTTON
        // ════════════════════════════════════════════════
        private void btnRemoveEnrollment_Click(object sender, EventArgs e)
        {
            if (dgvEnrollments.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select an enrollment row to remove.", "Validation",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var row = dgvEnrollments.SelectedRows[0];
            int enrollmentId = Convert.ToInt32(row.Cells["EnrollmentID"].Value);
            string student = row.Cells["StudentName"].Value?.ToString() ?? "";
            string subject = row.Cells["SubjectName"].Value?.ToString() ?? "";
            string term = row.Cells["Term"].Value?.ToString() ?? "";

            if (MessageBox.Show(
                $"Remove this enrollment?\n\n" +
                $"Student : {student}\n" +
                $"Subject : {subject}\n" +
                $"Term    : {term}",
                "Confirm Remove",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            try
            {
                string deleteQuery = "DELETE FROM Enrollments WHERE EnrollmentID = @id";
                var deleteParam = new[] { new SqlParameter("@id", enrollmentId) };
                DbHelper.ExecuteNonQuery(deleteQuery, deleteParam);

                // Reload — keep student filter if one is selected
                bool hasStudent = cmbStudents.SelectedIndex > 0
                                  && cmbStudents.SelectedValue != null
                                  && cmbStudents.SelectedValue != DBNull.Value;

                if (hasStudent)
                {
                    int studentId = Convert.ToInt32(cmbStudents.SelectedValue);
                    LoadEnrollmentsGrid(studentId);
                    LoadSubjectsCombo(); // restore removed subject back into list
                }
                else
                {
                    LoadEnrollmentsGrid();
                }

                MessageBox.Show("Enrollment removed successfully.", "Success",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error removing enrollment: " + ex.Message,
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ════════════════════════════════════════════════
        // REFRESH BUTTON
        // ════════════════════════════════════════════════
        private void btnRefresh_Click(object sender, EventArgs e)
        {
            _loading = true;
            LoadStudentsCombo();
            LoadSubjectsCombo();
            LoadEnrollmentsGrid();
            _loading = false;
        }

        // ════════════════════════════════════════════════
        // PRE-SELECT STUDENT (from ucStudents Enroll click)
        // ════════════════════════════════════════════════
        public void PreSelectStudent(int studentId)
        {
            _loading = true;
            LoadStudentsCombo();
            _loading = false;

            cmbStudents.SelectedValue = studentId;

            if (cmbStudents.SelectedValue == null
                || Convert.ToInt32(cmbStudents.SelectedValue) != studentId)
            {
                MessageBox.Show("Student not found. Please refresh.",
                                "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}