using System;
using System.Collections.Generic;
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

            // Populate class suggestions (editable combo — teacher can type custom)
            cmbClass.Items.Clear();
            cmbClass.Items.AddRange(new object[]
            {
        "Grade 7A","Grade 7B","Grade 8A","Grade 8B",
        "Grade 9A","Grade 9B","Grade 10A","Grade 10B",
        "Grade 11A","Grade 11B","Grade 12A","Grade 12B"
            });
            cmbClass.DropDownStyle = ComboBoxStyle.DropDown;

            LoadTermCombo();
            LoadStudentsCombo();
            LoadSubjectsCombo();
            LoadEnrollmentsGrid();

            _loading = false;

            if (UserRole != "Admin")
            {
                btnRemoveEnrollment.Visible = false;
                btnRemoveEnrollment.Enabled = false;
            }

            btnPrint.Enabled = GridPrintHelper.HasPrintableContent(dgvEnrollments);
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
                "Y1 2024-2025",
                "Y2 2025-2026",
                "Y3 2026-2027",
                "Y4 2027-2028"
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
                string baseQ = @"
            SELECT
                e.EnrollmentID,
                s.FullName      AS StudentName,
                sub.SubjectName AS SubjectName,
                e.Class,
                e.EnrollmentDate,
                e.Term
            FROM  Enrollments e
            INNER JOIN Students s   ON e.StudentID = s.StudentID
            INNER JOIN Subjects sub ON e.SubjectID = sub.SubjectID
            {WHERE}
            ORDER BY s.FullName, sub.SubjectName";

                if (filterStudentId > 0)
                {
                    dt = DbHelper.ExecuteQuery(
                        baseQ.Replace("{WHERE}", "WHERE e.StudentID = @StudentID"),
                        new[] { new SqlParameter("@StudentID", filterStudentId) });
                }
                else
                {
                    dt = DbHelper.ExecuteQuery(baseQ.Replace("{WHERE}", ""));
                }

                dgvEnrollments.DataSource = null;
                dgvEnrollments.Columns.Clear();
                dgvEnrollments.AutoGenerateColumns = true;
                dgvEnrollments.DataSource = dt;

                if (dgvEnrollments.Columns.Contains("EnrollmentID"))
                    dgvEnrollments.Columns["EnrollmentID"].Visible = false;

                if (dgvEnrollments.Columns.Contains("StudentName"))
                    dgvEnrollments.Columns["StudentName"].HeaderText = "Student";
                if (dgvEnrollments.Columns.Contains("SubjectName"))
                    dgvEnrollments.Columns["SubjectName"].HeaderText = "Subject";
                if (dgvEnrollments.Columns.Contains("Class"))
                    dgvEnrollments.Columns["Class"].HeaderText = "Class";
                if (dgvEnrollments.Columns.Contains("EnrollmentDate"))
                {
                    dgvEnrollments.Columns["EnrollmentDate"].HeaderText = "Enrolled On";
                    dgvEnrollments.Columns["EnrollmentDate"].DefaultCellStyle.Format = "dd/MM/yyyy";
                }
                if (dgvEnrollments.Columns.Contains("Term"))
                    dgvEnrollments.Columns["Term"].HeaderText = "Term";

                dgvEnrollments.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                void SetFill(string name, float weight, int min)
                {
                    if (!dgvEnrollments.Columns.Contains(name)) return;
                    dgvEnrollments.Columns[name].FillWeight = weight;
                    dgvEnrollments.Columns[name].MinimumWidth = min;
                }
                SetFill("StudentName", 190, 150);
                SetFill("SubjectName", 160, 120);
                SetFill("Class", 100, 90);
                SetFill("EnrollmentDate", 110, 90);
                SetFill("Term", 100, 80);

                // ✅ CORRECT — Dictionary defined ONCE, outside the loop
                var enrollHeaderColors = new Dictionary<string, Color>
                {
                    { "StudentName",    Color.FromArgb(41, 128, 185) },
                    { "SubjectName",    Color.FromArgb(39, 174, 96)  },
                    { "Class",          Color.FromArgb(142, 68, 173) },
                    { "EnrollmentDate", Color.FromArgb(211, 84, 0)   },
                    { "Term",           Color.FromArgb(22, 160, 133) }
                };

                dgvEnrollments.EnableHeadersVisualStyles = false;
                dgvEnrollments.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
                dgvEnrollments.ColumnHeadersHeight = 38;

                // ✅ ONE single loop — no nesting
                foreach (DataGridViewColumn col in dgvEnrollments.Columns)
                {
                    col.HeaderCell.Style.ForeColor = Color.White;
                    col.HeaderCell.Style.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                    col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;

                    Color headerColor;
                    col.HeaderCell.Style.BackColor = enrollHeaderColors.TryGetValue(col.Name, out headerColor)
                        ? headerColor
                        : Color.FromArgb(44, 62, 80); // default navy
                }

                dgvEnrollments.RowTemplate.Height = 30;
                dgvEnrollments.GridColor = Color.FromArgb(210, 215, 220);
                dgvEnrollments.BorderStyle = BorderStyle.None;
                dgvEnrollments.BackgroundColor = Color.White;
                dgvEnrollments.RowsDefaultCellStyle.BackColor = Color.White;
                dgvEnrollments.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(235, 245, 255);
                dgvEnrollments.DefaultCellStyle.SelectionBackColor = Color.FromArgb(41, 128, 185);
                dgvEnrollments.DefaultCellStyle.SelectionForeColor = Color.White;
                dgvEnrollments.DefaultCellStyle.Font = new Font("Segoe UI", 9f);
                dgvEnrollments.ScrollBars = ScrollBars.Both;
                dgvEnrollments.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                dgvEnrollments.MultiSelect = false;
                dgvEnrollments.ReadOnly = true;
                dgvEnrollments.RowHeadersVisible = false;
                dgvEnrollments.AllowUserToAddRows = false;
                btnPrint.Enabled = GridPrintHelper.HasPrintableContent(dgvEnrollments);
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

                // Pre-fill class from the student's own Class field
                try
                {
                    object cls = DbHelper.ExecuteScalar(
                        "SELECT Class FROM Students WHERE StudentID = @id",
                        new[] { new SqlParameter("@id", studentId) });
                    cmbClass.Text = cls != null && cls != DBNull.Value ? cls.ToString() : "";
                }
                catch { /* non-critical */ }

                LoadEnrollmentsGrid(studentId);
            }
            else
            {
                cmbClass.Text = "";
                LoadEnrollmentsGrid();
            }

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
            if (cmbStudents.SelectedIndex <= 0 || cmbStudents.SelectedValue == null
        || cmbStudents.SelectedValue == DBNull.Value)
            {
                MessageBox.Show("Please select a Student.", "Validation",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbStudents.Focus(); return;
            }
            if (cmbSubjects.SelectedIndex <= 0 || cmbSubjects.SelectedValue == null
                || cmbSubjects.SelectedValue == DBNull.Value)
            {
                MessageBox.Show("Please select a Subject.", "Validation",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbSubjects.Focus(); return;
            }
            if (cmbTerm.SelectedIndex == -1)
            {
                MessageBox.Show("Please select a Term.", "Validation",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbTerm.Focus(); return;
            }
            if (string.IsNullOrWhiteSpace(cmbClass.Text))
            {
                MessageBox.Show("Please enter or select a Class.", "Validation",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbClass.Focus(); return;
            }

            int studentId = Convert.ToInt32(cmbStudents.SelectedValue);
            int subjectId = Convert.ToInt32(cmbSubjects.SelectedValue);
            string term = cmbTerm.SelectedItem.ToString();
            string cls = cmbClass.Text.Trim();
            string studentName = cmbStudents.Text;
            string subjectName = cmbSubjects.Text;

            if (MessageBox.Show(
                $"Confirm Enrollment?\n\n" +
                $"Student : {studentName}\n" +
                $"Subject : {subjectName}\n" +
                $"Class   : {cls}\n" +
                $"Term    : {term}",
                "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                DbHelper.ExecuteNonQuery(@"
            INSERT INTO Enrollments (StudentID, SubjectID, EnrollmentDate, Term, Class)
            VALUES (@StudentID, @SubjectID, @EnrollmentDate, @Term, @Class)",
                    new[]
                    {
                new SqlParameter("@StudentID",      studentId),
                new SqlParameter("@SubjectID",      subjectId),
                new SqlParameter("@EnrollmentDate", DateTime.Today),
                new SqlParameter("@Term",           term),
                new SqlParameter("@Class",          cls)
                    });

                LoadEnrollmentsGrid(studentId);
                LoadSubjectsCombo();

                MessageBox.Show($"{studentName} enrolled in {subjectName} successfully!",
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

        private void btnPrint_Click(object sender, EventArgs e)
        {
            if (!GridPrintHelper.HasPrintableContent(dgvEnrollments))
            {
                MessageBox.Show("There are no enrollment records to print.",
                    "Print", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                new GridPrintHelper("Enrollment Report", dgvEnrollments).ShowPreview();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error preparing print preview: " + ex.Message,
                    "Print Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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
