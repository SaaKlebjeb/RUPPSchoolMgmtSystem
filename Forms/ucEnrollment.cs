using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using SchoolManagementSystem.DataAccess;

namespace SchoolManagementSystem.Forms
{
    public partial class ucEnrollment : UserControl
    {
        public string UserRole { get; set; } = "";
        private bool _loading = false;
        private int _currentStudentId = -1;
        private int _currentStudentMaxYear = 0;
        private int _studentRegisteredYear = 1;   // ← NEW: Starting year from Students.AcademicYear

        private ComboBox cmbStudents, cmbTerm, cmbClass, cmbDepartment;
        private ComboBox cmbFilterDepartment, cmbFilterClass;
        private CheckedListBox clbSubjects;
        private Button btnEnrollSelected, btnSelAll, btnClrAll;
        private Label lblSubjectHint, lblStudent, lblTerm, lblClass, lblDept;
        private DataGridView dgvEnrollments;
        private Button btnPrint, btnRefresh, btnRemove;

        public ucEnrollment()
        {
            this.Load += ucEnrollment_Load;
        }

        private void ucEnrollment_Load(object sender, EventArgs e)
        {
            this.BackColor = Color.FromArgb(245, 247, 250);
            this.Padding = new Padding(0);
            BuildUILayout();
            LoadTermCombo();
            LoadStudentsCombo();
            LoadDepartmentCombo();
            LoadGridFilterDepartmentCombo();
            LoadGridFilterClassCombo();
            LoadEnrollmentsGrid();
            ApplyRoleSecurity();
        }

        private void BuildUILayout()
        {
            this.Controls.Clear();

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = Color.FromArgb(245, 247, 250),
                Padding = new Padding(12, 10, 12, 10)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            this.Controls.Add(root);

            // Title Bar
            var pnlTitle = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(30, 60, 120),
                Margin = new Padding(0, 0, 0, 10)
            };
            var lblTitle = new Label
            {
                Text = "🎓  Student Enrollment Management",
                Location = new Point(14, 14),
                Size = new Size(400, 24),
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = Color.White
            };
            pnlTitle.Controls.Add(lblTitle);
            root.SetColumnSpan(pnlTitle, 2);
            root.Controls.Add(pnlTitle, 0, 0);

            // Left Input Panel
            var pnlLeft = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Margin = new Padding(0, 4, 10, 0),
                Padding = new Padding(14, 12, 14, 12)
            };
            RoundCorners(pnlLeft, 8);

            int y = 8;
            const int LBL_W = 82;
            const int CTRL_X = 90;
            const int CTRL_W = 140;

            Label MakeLbl(string text, int top)
            {
                return new Label
                {
                    Text = text,
                    Location = new Point(4, top + 3),
                    Size = new Size(LBL_W, 18),
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                    ForeColor = Color.FromArgb(50, 50, 50),
                    TextAlign = ContentAlignment.MiddleRight
                };
            }

            // Student
            pnlLeft.Controls.Add(MakeLbl("Student :", y));
            cmbStudents = new ComboBox
            {
                Location = new Point(CTRL_X, y),
                Size = new Size(CTRL_W, 24),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9f),
                BackColor = Color.White
            };
            cmbStudents.SelectedIndexChanged += cmbStudents_SelectedIndexChanged;
            pnlLeft.Controls.Add(cmbStudents);
            y += 36;

            // Term
            pnlLeft.Controls.Add(MakeLbl("Acad.Year :", y));
            cmbTerm = new ComboBox
            {
                Location = new Point(CTRL_X, y),
                Size = new Size(CTRL_W, 24),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9f),
                BackColor = Color.White
            };
            cmbTerm.SelectedIndexChanged += cmbTerm_SelectedIndexChanged;
            pnlLeft.Controls.Add(cmbTerm);
            y += 36;

            // Class
            pnlLeft.Controls.Add(MakeLbl("Class :", y));
            cmbClass = new ComboBox
            {
                Location = new Point(CTRL_X, y),
                Size = new Size(CTRL_W, 24),
                DropDownStyle = ComboBoxStyle.DropDown,
                Font = new Font("Segoe UI", 9f),
                BackColor = Color.White
            };
            cmbClass.Items.AddRange(new object[]
            {
                "Grade 7A","Grade 7B","Grade 8A","Grade 8B",
                "Grade 9A","Grade 9B","Grade 10A","Grade 10B",
                "Grade 11A","Grade 11B","Grade 12A","Grade 12B"
            });
            cmbClass.SelectedIndexChanged += cmbClass_FilterChanged;
            cmbClass.TextChanged += cmbClass_FilterChanged;
            pnlLeft.Controls.Add(cmbClass);
            y += 36;

            // Separator
            var sep = new Panel
            {
                Location = new Point(4, y),
                Size = new Size(226, 1),
                BackColor = Color.FromArgb(220, 220, 220)
            };
            pnlLeft.Controls.Add(sep);
            y += 12;

            // Department
            pnlLeft.Controls.Add(MakeLbl("Department :", y));
            cmbDepartment = new ComboBox
            {
                Location = new Point(CTRL_X, y),
                Size = new Size(CTRL_W, 24),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9f),
                BackColor = Color.White
            };
            cmbDepartment.SelectedIndexChanged += CmbDepartment_SelectedIndexChanged;
            pnlLeft.Controls.Add(cmbDepartment);
            y += 34;

            // Action buttons row
            var pnlActions = new Panel
            {
                Location = new Point(CTRL_X, y),
                Size = new Size(CTRL_W, 28),
                BackColor = Color.Transparent
            };

            btnSelAll = new Button
            {
                Text = "✔ All",
                Size = new Size(58, 26),
                Location = new Point(0, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(39, 174, 96),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnSelAll.FlatAppearance.BorderSize = 0;
            btnSelAll.Click += (s, e) =>
            {
                for (int i = 0; i < clbSubjects.Items.Count; i++)
                    if (clbSubjects.GetItemCheckState(i) != CheckState.Indeterminate)
                        clbSubjects.SetItemChecked(i, true);
            };

            btnClrAll = new Button
            {
                Text = "✕ Clear",
                Size = new Size(62, 26),
                Location = new Point(64, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(149, 165, 166),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnClrAll.FlatAppearance.BorderSize = 0;
            btnClrAll.Click += (s, e) =>
            {
                for (int i = 0; i < clbSubjects.Items.Count; i++)
                    if (clbSubjects.GetItemCheckState(i) != CheckState.Indeterminate)
                        clbSubjects.SetItemChecked(i, false);
            };

            pnlActions.Controls.Add(btnSelAll);
            pnlActions.Controls.Add(btnClrAll);
            pnlLeft.Controls.Add(pnlActions);
            y += 34;

            // Hint label
            lblSubjectHint = new Label
            {
                Text = "← Select a department to see subjects",
                Location = new Point(CTRL_X, y),
                Size = new Size(CTRL_W, 18),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Italic),
                ForeColor = Color.Gray
            };
            pnlLeft.Controls.Add(lblSubjectHint);
            y += 22;

            // CheckedListBox
            clbSubjects = new CheckedListBox
            {
                Location = new Point(CTRL_X, y),
                Size = new Size(CTRL_W, 120),
                Font = new Font("Segoe UI", 9f),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White,
                CheckOnClick = true,
                Visible = false
            };
            // CHANGE: Wire ItemCheck once here instead of inside RefreshSubjectChecklist
            clbSubjects.ItemCheck += ClbSubjects_ItemCheck;
            pnlLeft.Controls.Add(clbSubjects);
            y += 126;

            // Enroll Button
            btnEnrollSelected = new Button
            {
                Text = "🎓 Enroll Selected",
                Location = new Point(CTRL_X, y),
                Size = new Size(CTRL_W, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(41, 128, 185),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Enabled = false
            };
            btnEnrollSelected.FlatAppearance.BorderSize = 0;
            btnEnrollSelected.Click += BtnEnrollSelected_Click;
            pnlLeft.Controls.Add(btnEnrollSelected);

            root.Controls.Add(pnlLeft, 0, 1);

            // Right Panel
            var pnlRight = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 4, 0, 0)
            };

            var pnlGridFilters = new Panel
            {
                Dock = DockStyle.Top,
                Height = 42,
                BackColor = Color.White,
                Padding = new Padding(10, 8, 10, 8)
            };

            var lblFilterDept = new Label
            {
                Text = "Department:",
                Location = new Point(10, 11),
                Size = new Size(82, 18),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(50, 50, 50)
            };
            pnlGridFilters.Controls.Add(lblFilterDept);

            cmbFilterDepartment = new ComboBox
            {
                Location = new Point(94, 8),
                Size = new Size(170, 24),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9f),
                BackColor = Color.White
            };
            cmbFilterDepartment.SelectedIndexChanged += cmbFilterDepartment_SelectedIndexChanged;
            pnlGridFilters.Controls.Add(cmbFilterDepartment);

            var lblFilterClass = new Label
            {
                Text = "Class:",
                Location = new Point(280, 11),
                Size = new Size(40, 18),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(50, 50, 50)
            };
            pnlGridFilters.Controls.Add(lblFilterClass);

            cmbFilterClass = new ComboBox
            {
                Location = new Point(325, 8),
                Size = new Size(150, 24),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9f),
                BackColor = Color.White
            };
            cmbFilterClass.SelectedIndexChanged += cmbFilterClass_SelectedIndexChanged;
            pnlGridFilters.Controls.Add(cmbFilterClass);

            dgvEnrollments = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                AutoGenerateColumns = false,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                Font = new Font("Segoe UI", 9f),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                GridColor = Color.FromArgb(220, 220, 220),
                ColumnHeadersHeight = 36,
                Margin = new Padding(0, 0, 0, 8)
            };

            dgvEnrollments.EnableHeadersVisualStyles = false;
            dgvEnrollments.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(41, 128, 185);
            dgvEnrollments.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvEnrollments.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            dgvEnrollments.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvEnrollments.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 2, 4, 2);

            dgvEnrollments.RowTemplate.Height = 30;
            dgvEnrollments.RowsDefaultCellStyle.BackColor = Color.White;
            dgvEnrollments.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(235, 245, 255);
            dgvEnrollments.DefaultCellStyle.SelectionBackColor = Color.FromArgb(41, 128, 185);
            dgvEnrollments.DefaultCellStyle.SelectionForeColor = Color.White;

            dgvEnrollments.DataError += (s, ev) => ev.ThrowException = false;
            dgvEnrollments.DataBindingComplete += dgvEnrollments_DataBindingComplete;

            // Bottom button panel
            var pnlBottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 42,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 8, 0, 0)
            };

            btnPrint = new Button
            {
                Text = "🖨 Print",
                Size = new Size(80, 32),
                Location = new Point(0, 4),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(39, 174, 96),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnPrint.FlatAppearance.BorderSize = 0;
            btnPrint.Click += btnPrint_Click;

            btnRefresh = new Button
            {
                Text = "↻ Refresh",
                Size = new Size(85, 32),
                Location = new Point(pnlBottom.Width - 180, 4),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(41, 128, 185),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnRefresh.FlatAppearance.BorderSize = 0;
            btnRefresh.Click += btnRefresh_Click;

            btnRemove = new Button
            {
                Text = "✕ Remove",
                Size = new Size(85, 32),
                Location = new Point(pnlBottom.Width - 90, 4),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(231, 76, 60),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnRemove.FlatAppearance.BorderSize = 0;
            btnRemove.Click += btnRemoveEnrollment_Click;

            pnlBottom.Controls.Add(btnPrint);
            pnlBottom.Controls.Add(btnRefresh);
            pnlBottom.Controls.Add(btnRemove);

            pnlRight.Controls.Add(dgvEnrollments);
            pnlRight.Controls.Add(pnlGridFilters);
            pnlRight.Controls.Add(pnlBottom);

            root.Controls.Add(pnlRight, 1, 1);
        }

        // CHANGE: Extracted ItemCheck handler so it is only wired once
        private void ClbSubjects_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (e.Index >= 0 && e.Index < clbSubjects.Items.Count &&
                clbSubjects.Items[e.Index] is SubjectCheckItem it && it.AlreadyEnrolled)
            {
                e.NewValue = CheckState.Indeterminate;
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // DATA LOADING
        // ════════════════════════════════════════════════════════════════════
        private void LoadTermCombo()
        {
            cmbTerm.Items.Clear();
            cmbTerm.Items.Add("Y1 2024-2025");
            cmbTerm.Items.Add("Y2 2025-2026");
            cmbTerm.Items.Add("Y3 2026-2027");
            cmbTerm.Items.Add("Y4 2027-2028");
            cmbTerm.SelectedIndex = 0;
        }

        private void LoadStudentsCombo()
        {
            try
            {
                DataTable dt = DbHelper.ExecuteQuery(
                    "SELECT StudentID, FullName FROM Students ORDER BY FullName");

                DataRow blank = dt.NewRow();
                blank["StudentID"] = DBNull.Value;
                blank["FullName"] = "-- Select Student --";
                dt.Rows.InsertAt(blank, 0);

                cmbStudents.DataSource = null;
                cmbStudents.DataSource = dt;
                cmbStudents.DisplayMember = "FullName";
                cmbStudents.ValueMember = "StudentID";
                cmbStudents.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading students: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadDepartmentCombo()
        {
            try
            {
                DataTable dt = DbHelper.ExecuteQuery(
                    "SELECT DepartmentID, DepartmentName FROM Departments ORDER BY DepartmentName");

                DataRow blank = dt.NewRow();
                blank["DepartmentID"] = DBNull.Value;
                blank["DepartmentName"] = "-- Select Department --";
                dt.Rows.InsertAt(blank, 0);

                cmbDepartment.DataSource = null;
                cmbDepartment.DataSource = dt;
                cmbDepartment.DisplayMember = "DepartmentName";
                cmbDepartment.ValueMember = "DepartmentID";
                cmbDepartment.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading departments: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadGridFilterDepartmentCombo()
        {
            try
            {
                DataTable dt = DbHelper.ExecuteQuery(
                    "SELECT 0 AS DepartmentID, '-- All Departments --' AS DepartmentName " +
                    "UNION ALL " +
                    "SELECT DepartmentID, DepartmentName FROM Departments ORDER BY DepartmentName");

                cmbFilterDepartment.DataSource = null;
                cmbFilterDepartment.DataSource = dt;
                cmbFilterDepartment.DisplayMember = "DepartmentName";
                cmbFilterDepartment.ValueMember = "DepartmentID";
                cmbFilterDepartment.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading grid departments: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadGridFilterClassCombo()
        {
            try
            {
                DataTable dt = DbHelper.ExecuteQuery(@"
                    SELECT '' AS Class
                    UNION ALL
                    SELECT DISTINCT Class
                    FROM Enrollments
                    WHERE Class IS NOT NULL AND LTRIM(RTRIM(Class)) <> ''
                    ORDER BY Class");

                if (dt.Rows.Count > 0)
                {
                    dt.Rows[0]["Class"] = "-- All Classes --";
                }

                cmbFilterClass.DataSource = null;
                cmbFilterClass.DataSource = dt;
                cmbFilterClass.DisplayMember = "Class";
                cmbFilterClass.ValueMember = "Class";
                cmbFilterClass.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading grid classes: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // GRID LOADING
        // ════════════════════════════════════════════════════════════════════
        private void LoadEnrollmentsGrid(int filterStudentId = -1)
        {
            try
            {
                var conditions = new List<string>();
                var parameters = new List<SqlParameter>();

                if (filterStudentId > 0)
                {
                    conditions.Add("e.StudentID = @StudentID");
                    parameters.Add(new SqlParameter("@StudentID", filterStudentId));
                }

                int departmentId = GetComboIntValue(cmbFilterDepartment, "DepartmentID");
                if (departmentId > 0)
                {
                    conditions.Add("d.DepartmentID = @DepartmentID");
                    parameters.Add(new SqlParameter("@DepartmentID", departmentId));
                }

                string className = GetFilterClassValue();
                if (!string.IsNullOrWhiteSpace(className))
                {
                    conditions.Add("e.Class = @Class");
                    parameters.Add(new SqlParameter("@Class", className));
                }

                string whereClause = conditions.Count > 0
                    ? "WHERE " + string.Join(" AND ", conditions)
                    : string.Empty;

                string baseQ = @"
            SELECT e.EnrollmentID, d.DepartmentID,
                   s.FullName AS StudentName,
                   d.DepartmentName AS Department, sub.SubjectName AS SubjectName,
                   e.Class, e.EnrollmentDate, e.Term
            FROM Enrollments e
            INNER JOIN Students s ON e.StudentID = s.StudentID
            INNER JOIN Subjects sub ON e.SubjectID = sub.SubjectID
            LEFT JOIN Departments d ON sub.DepartmentID = d.DepartmentID
            {WHERE}
            ORDER BY d.DepartmentName, e.Class, s.FullName, sub.SubjectName";

                DataTable dt = DbHelper.ExecuteQuery(
                    baseQ.Replace("{WHERE}", whereClause),
                    parameters.ToArray());

                dgvEnrollments.DataSource = null;
                dgvEnrollments.Columns.Clear();
                dgvEnrollments.AutoGenerateColumns = false;
                dgvEnrollments.DataSource = dt;
                // ✅ Explicitly add EnrollmentID as a hidden bound column
                var colEnrollId = new DataGridViewTextBoxColumn
                {
                    Name = "EnrollmentID",
                    DataPropertyName = "EnrollmentID",
                    Visible = false
                };
                dgvEnrollments.Columns.Add(colEnrollId);

                var colDepartmentId = new DataGridViewTextBoxColumn
                {
                    Name = "DepartmentID",
                    DataPropertyName = "DepartmentID",
                    Visible = false
                };
                dgvEnrollments.Columns.Add(colDepartmentId);

                dgvEnrollments.Columns.Add("StudentName", "Student");
                dgvEnrollments.Columns.Add("Department", "Department");
                dgvEnrollments.Columns.Add("SubjectName", "Subject");
                dgvEnrollments.Columns.Add("Class", "Class");
                dgvEnrollments.Columns.Add("EnrollmentDate", "Enrolled On");
                dgvEnrollments.Columns.Add("Term", "Term");

                dgvEnrollments.Columns["StudentName"].DataPropertyName = "StudentName";
                dgvEnrollments.Columns["Department"].DataPropertyName = "Department";
                dgvEnrollments.Columns["SubjectName"].DataPropertyName = "SubjectName";
                dgvEnrollments.Columns["Class"].DataPropertyName = "Class";
                dgvEnrollments.Columns["EnrollmentDate"].DataPropertyName = "EnrollmentDate";
                dgvEnrollments.Columns["Term"].DataPropertyName = "Term";

                if (dgvEnrollments.Columns.Contains("EnrollmentID"))
                    dgvEnrollments.Columns["EnrollmentID"].Visible = false;

                if (dgvEnrollments.Columns.Contains("DepartmentID"))
                    dgvEnrollments.Columns["DepartmentID"].Visible = false;

                if (dgvEnrollments.Columns.Contains("EnrollmentDate"))
                    dgvEnrollments.Columns["EnrollmentDate"].DefaultCellStyle.Format = "dd/MM/yyyy";

                dgvEnrollments.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                void SetFill(string name, float weight, int min)
                {
                    if (!dgvEnrollments.Columns.Contains(name)) return;
                    dgvEnrollments.Columns[name].FillWeight = weight;
                    dgvEnrollments.Columns[name].MinimumWidth = min;
                }
                SetFill("StudentName", 170, 130);
                SetFill("Department", 120, 100);
                SetFill("SubjectName", 150, 110);
                SetFill("Class", 90, 80);
                SetFill("EnrollmentDate", 100, 85);
                SetFill("Term", 90, 80);

                var headerColors = new Dictionary<string, Color>
        {
            { "StudentName", Color.FromArgb(41, 128, 185) },
            { "Department", Color.FromArgb(22, 160, 133) },
            { "SubjectName", Color.FromArgb(39, 174, 96) },
            { "Class", Color.FromArgb(142, 68, 173) },
            { "EnrollmentDate", Color.FromArgb(211, 84, 0) },
            { "Term", Color.FromArgb(52, 73, 94) }
        };

                foreach (DataGridViewColumn col in dgvEnrollments.Columns)
                {
                    col.HeaderCell.Style.BackColor =
                        headerColors.TryGetValue(col.Name, out Color hc) ? hc : Color.FromArgb(44, 62, 80);
                }

                btnPrint.Enabled = dgvEnrollments.Rows.Count > 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading enrollments: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // SUBJECT CHECKLIST
        // ════════════════════════════════════════════════════════════════════
        private void CmbDepartment_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            RefreshSubjectChecklist();
        }

        private void dgvEnrollments_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            if (dgvEnrollments.Columns.Contains("EnrollmentID"))
                dgvEnrollments.Columns["EnrollmentID"].Visible = false;

            if (dgvEnrollments.Columns.Contains("DepartmentID"))
                dgvEnrollments.Columns["DepartmentID"].Visible = false;
        }

        private void cmbClass_FilterChanged(object sender, EventArgs e)
        {
            if (_loading) return;
        }

        private void cmbFilterDepartment_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            ApplyEnrollmentGridFilters();
        }

        private void cmbFilterClass_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            ApplyEnrollmentGridFilters();
        }

        private int GetComboIntValue(ComboBox cmb, string valueMember)
        {
            if (cmb.SelectedItem == null) return 0;
            if (cmb.SelectedItem is DataRowView drv)
            {
                object val = drv[valueMember];
                if (val == null || val == DBNull.Value) return 0;
                return Convert.ToInt32(val);
            }
            try { return Convert.ToInt32(cmb.SelectedValue); }
            catch { return 0; }
        }

        // CHANGE: Now filters by AcademicYear so only subjects for the selected term appear
        private void RefreshSubjectChecklist()
        {
            clbSubjects.Items.Clear();
            clbSubjects.Visible = false;
            lblSubjectHint.Visible = true;
            btnEnrollSelected.Enabled = false;

            if (cmbDepartment.SelectedValue == null || cmbDepartment.SelectedValue == DBNull.Value)
            {
                lblSubjectHint.Text = "← Select a department to see subjects";
                return;
            }

            int deptId = GetComboIntValue(cmbDepartment, "DepartmentID");
            bool hasStudent = cmbStudents.SelectedIndex > 0
                && cmbStudents.SelectedValue != null
                && cmbStudents.SelectedValue != DBNull.Value;

            string term = cmbTerm.SelectedItem?.ToString() ?? "";

            if (string.IsNullOrEmpty(term))
            {
                lblSubjectHint.Text = "← Select a term to see subjects";
                return;
            }

            try
            {
                DataTable dtAll = DbHelper.ExecuteQuery(
                    @"SELECT SubjectID, SubjectName, DepartmentID FROM Subjects
                      WHERE DepartmentID = @DeptID 
                        AND AcademicYear = @Year
                      ORDER BY SubjectName",
                    new[] {
                        new SqlParameter("@DeptID", deptId),
                        new SqlParameter("@Year", term)
                    });

                if (dtAll.Rows.Count == 0)
                {
                    lblSubjectHint.Text = "No subjects found for this department and academic year.";
                    return;
                }

                var enrolledIds = new HashSet<int>();
                if (hasStudent && !string.IsNullOrEmpty(term))
                {
                    int studentId = Convert.ToInt32(cmbStudents.SelectedValue);
                    DataTable dtEnrolled = DbHelper.ExecuteQuery(
                        @"SELECT SubjectID FROM Enrollments
                          WHERE StudentID = @SID AND Term = @Term",
                        new[] { new SqlParameter("@SID", studentId), new SqlParameter("@Term", term) });
                    foreach (DataRow r in dtEnrolled.Rows)
                        enrolledIds.Add(Convert.ToInt32(r["SubjectID"]));
                }

                int availableCount = 0;
                foreach (DataRow row in dtAll.Rows)
                {
                    int subId = Convert.ToInt32(row["SubjectID"]);
                    string subName = row["SubjectName"].ToString();
                    int departmentId = Convert.ToInt32(row["DepartmentID"]);
                    bool already = enrolledIds.Contains(subId);

                    var item = new SubjectCheckItem
                    {
                        SubjectId = subId,
                        DepartmentId = departmentId,
                        SubjectName = subName,
                        AlreadyEnrolled = already
                    };

                    clbSubjects.Items.Add(item, already ? CheckState.Indeterminate : CheckState.Unchecked);
                    if (!already) availableCount++;
                }

                lblSubjectHint.Visible = false;
                clbSubjects.Visible = true;
                btnEnrollSelected.Enabled = availableCount > 0;
                btnEnrollSelected.Text = $"🎓 Enroll Selected ({availableCount})";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading subjects: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // ENROLL BUTTON
        // ════════════════════════════════════════════════════════════════════
        private void BtnEnrollSelected_Click(object sender, EventArgs e)
        {
            if (cmbStudents.SelectedIndex <= 0 || cmbStudents.SelectedValue == null || cmbStudents.SelectedValue == DBNull.Value)
            {
                MessageBox.Show("Please select a Student.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning); return;
            }
            if (cmbTerm.SelectedIndex == -1)
            {
                MessageBox.Show("Please select a Term.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning); return;
            }
            if (string.IsNullOrWhiteSpace(cmbClass.Text))
            {
                MessageBox.Show("Please enter or select a Class.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbClass.Focus(); return;
            }

            // Year progression check
            string term = cmbTerm.SelectedItem.ToString();
            int selectedYear = ExtractYearNumber(term);

            if (_currentStudentMaxYear == 0)
            {
                // NEW: New student must match their registered academic year exactly
                if (selectedYear != _studentRegisteredYear)
                {
                    string msg = _studentRegisteredYear == 1
                        ? "New students can only enroll in Year 1."
                        : $"As a transfer student, you must enroll in Year {_studentRegisteredYear} based on your registered academic year.";
                    MessageBox.Show(msg, "Invalid Year", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            else
            {
                int allowedYear = _currentStudentMaxYear + 1;
                if (selectedYear > allowedYear)
                {
                    string msg = $"Must enroll in Year {allowedYear} before Year {selectedYear}.";
                    MessageBox.Show(msg, "Invalid Year", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }


            var toEnroll = new List<SubjectCheckItem>();
            for (int i = 0; i < clbSubjects.Items.Count; i++)
            {
                if (clbSubjects.GetItemCheckState(i) == CheckState.Checked &&
                    clbSubjects.Items[i] is SubjectCheckItem item && !item.AlreadyEnrolled)
                    toEnroll.Add(item);
            }

            if (toEnroll.Count == 0)
            {
                MessageBox.Show("No subjects selected.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning); return;
            }

            int studentId = Convert.ToInt32(cmbStudents.SelectedValue);
            string cls = cmbClass.Text.Trim();
            string studentName = cmbStudents.Text;

            if (MessageBox.Show(
                $"Enroll {studentName} in {toEnroll.Count} subject(s)?\n\nTerm: {term}\nClass: {cls}",
                "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                using (SqlConnection conn = DbHelper.GetOpenConnection())
                using (SqlTransaction tran = conn.BeginTransaction())
                {
                    try
                    {
                        const string sql = @"
                            INSERT INTO Enrollments (StudentID, SubjectID, DepartmentID, EnrollmentDate, Term, Class)
                            VALUES (@StudentID, @SubjectID, @DepartmentID, @Date, @Term, @Class)";

                        foreach (var item in toEnroll)
                        {
                            // CHANGE: Defensive duplicate check inside transaction
                            using (var checkCmd = new SqlCommand(
                                @"SELECT COUNT(*) FROM Enrollments 
                                  WHERE StudentID = @SID AND SubjectID = @SubID AND Term = @Term",
                                conn, tran))
                            {
                                checkCmd.Parameters.AddWithValue("@SID", studentId);
                                checkCmd.Parameters.AddWithValue("@SubID", item.SubjectId);
                                checkCmd.Parameters.AddWithValue("@Term", term);
                                int exists = (int)checkCmd.ExecuteScalar();
                                if (exists > 0) continue; // Skip redundant
                            }

                            using (var cmd = new SqlCommand(sql, conn, tran))
                            {
                                cmd.Parameters.AddWithValue("@StudentID", studentId);
                                cmd.Parameters.AddWithValue("@SubjectID", item.SubjectId);
                                cmd.Parameters.AddWithValue("@DepartmentID", item.DepartmentId);
                                cmd.Parameters.AddWithValue("@Date", DateTime.Today);
                                cmd.Parameters.AddWithValue("@Term", term);
                                cmd.Parameters.AddWithValue("@Class", cls);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        tran.Commit();
                    }
                    catch { tran.Rollback(); throw; }
                }

                LoadEnrollmentsGrid(studentId);
                RefreshSubjectChecklist();
                LoadGridFilterClassCombo();
                cmbDepartment.SelectedIndex = 0;
                MessageBox.Show($"✅ {studentName} enrolled successfully!", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error enrolling: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════════════
        private void cmbStudents_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_loading) return;

            bool hasStudent = cmbStudents.SelectedIndex > 0
                && cmbStudents.SelectedValue != null
                && cmbStudents.SelectedValue != DBNull.Value;

            if (hasStudent)
            {
                int studentId = Convert.ToInt32(cmbStudents.SelectedValue);
                _currentStudentId = studentId;
                _currentStudentMaxYear = GetMaxEnrolledYear(studentId);

                // NEW: Read student's registered academic year from Students table
                try
                {
                    object acadYearObj = DbHelper.ExecuteScalar(
                        "SELECT AcademicYear FROM Students WHERE StudentID = @id",
                        new[] { new SqlParameter("@id", studentId) });
                    _studentRegisteredYear = ExtractYearNumber(acadYearObj?.ToString() ?? "");
                    if (_studentRegisteredYear == 0) _studentRegisteredYear = 1;
                }
                catch { _studentRegisteredYear = 1; }

                int nextYear = _currentStudentMaxYear == 0
                    ? _studentRegisteredYear      // ← NEW: use registered year instead of hard-coded 1
                    : _currentStudentMaxYear + 1;

                _loading = true;
                SetTermByYear(nextYear);
                _loading = false;

                try
                {
                    object cls = DbHelper.ExecuteScalar(
                        "SELECT Class FROM Students WHERE StudentID = @id",
                        new[] { new SqlParameter("@id", studentId) });
                    cmbClass.Text = cls != null && cls != DBNull.Value ? cls.ToString() : "";
                }
                catch { }

                ApplyEnrollmentGridFilters();
            }
            else
            {
                _currentStudentId = -1;
                _currentStudentMaxYear = 0;
                _studentRegisteredYear = 1;   // ← NEW: reset
                cmbClass.Text = "";
                ApplyEnrollmentGridFilters();
            }

            RefreshSubjectChecklist();
        }

        private void cmbTerm_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_loading) return;

            if (_currentStudentId > 0 && cmbTerm.SelectedItem != null)
            {
                int selectedYear = ExtractYearNumber(cmbTerm.SelectedItem.ToString());

                if (_currentStudentMaxYear == 0)
                {
                    // NEW: New student must enroll in their registered academic year exactly
                    if (selectedYear != _studentRegisteredYear)
                    {
                        string msg = _studentRegisteredYear == 1
                            ? "New students can only enroll in Year 1."
                            : $"As a transfer student, you must enroll in Year {_studentRegisteredYear} based on your registered academic year.";
                        MessageBox.Show(msg, "Invalid Year", MessageBoxButtons.OK, MessageBoxIcon.Warning);

                        _loading = true;
                        SetTermByYear(_studentRegisteredYear);
                        _loading = false;
                    }
                }
                else
                {
                    int allowedYear = _currentStudentMaxYear + 1;
                    if (selectedYear > allowedYear)
                    {
                        string msg = $"Must enroll in Year {allowedYear} first.";
                        MessageBox.Show(msg, "Year Skip", MessageBoxButtons.OK, MessageBoxIcon.Warning);

                        _loading = true;
                        SetTermByYear(allowedYear);
                        _loading = false;
                    }
                }
            }

            RefreshSubjectChecklist();
        }

        private void btnRemoveEnrollment_Click(object sender, EventArgs e)
        {
            if (dgvEnrollments.SelectedRows.Count == 0)
            {
                MessageBox.Show("Select a row to remove.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning); return;
            }

            var row = dgvEnrollments.SelectedRows[0];
            // With:
            if (!dgvEnrollments.Columns.Contains("EnrollmentID") || row.Cells["EnrollmentID"].Value == null)
            {
                MessageBox.Show("Cannot read Enrollment ID.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            int enrollmentId = Convert.ToInt32(row.Cells["EnrollmentID"].Value);

            if (MessageBox.Show("Remove this enrollment?", "Confirm",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            try
            {
                using (SqlConnection conn = DbHelper.GetOpenConnection())
                using (SqlTransaction tran = conn.BeginTransaction())
                {
                    try
                    {
                        void Exec(string sql, object id)
                        {
                            using (var cmd = new SqlCommand(sql, conn, tran))
                            { cmd.Parameters.AddWithValue("@ID", id); cmd.ExecuteNonQuery(); }
                        }
                        Exec("DELETE FROM Evaluations WHERE EnrollmentID=@ID", enrollmentId);
                        Exec("DELETE FROM Enrollments WHERE EnrollmentID=@ID", enrollmentId);
                        tran.Commit();
                    }
                    catch { tran.Rollback(); throw; }
                }

                bool hasStudent = cmbStudents.SelectedIndex > 0 && cmbStudents.SelectedValue != null;
                LoadEnrollmentsGrid(hasStudent ? Convert.ToInt32(cmbStudents.SelectedValue) : -1);
                RefreshSubjectChecklist();
                LoadGridFilterClassCombo();
                MessageBox.Show("Enrollment removed.", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            _loading = true;
            _currentStudentId = -1;
            _currentStudentMaxYear = 0;
            _studentRegisteredYear = 1;   // ← NEW: reset
            LoadStudentsCombo();
            LoadDepartmentCombo();
            LoadGridFilterDepartmentCombo();
            LoadGridFilterClassCombo();
            cmbClass.Text = "";
            LoadEnrollmentsGrid();
            _loading = false;
            clbSubjects.Items.Clear();
            clbSubjects.Visible = false;
            lblSubjectHint.Visible = true;
            lblSubjectHint.Text = "← Select a department to see subjects";
        }

        private void btnPrint_Click(object sender, EventArgs e)
        {
            if (dgvEnrollments.Rows.Count == 0)
            {
                MessageBox.Show("No records to print.", "Print",
                    MessageBoxButtons.OK, MessageBoxIcon.Information); return;
            }
            try { new GridPrintHelper("Enrollment Report", dgvEnrollments).ShowPreview(); }
            catch (Exception ex)
            {
                MessageBox.Show("Print error: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // HELPERS
        // ════════════════════════════════════════════════════════════════════
        private int ExtractYearNumber(string term)
        {
            if (string.IsNullOrWhiteSpace(term)) return 0;
            var match = Regex.Match(term, @"Y(\d+)");
            return match.Success ? int.Parse(match.Groups[1].Value) : 0;
        }

        private int GetMaxEnrolledYear(int studentId)
        {
            try
            {
                DataTable dt = DbHelper.ExecuteQuery(
                    "SELECT DISTINCT Term FROM Enrollments WHERE StudentID = @SID",
                    new[] { new SqlParameter("@SID", studentId) });

                int maxYear = 0;
                foreach (DataRow row in dt.Rows)
                {
                    int year = ExtractYearNumber(row["Term"].ToString());
                    if (year > maxYear) maxYear = year;
                }
                return maxYear;
            }
            catch { return 0; }
        }

        private void SetTermByYear(int year)
        {
            string prefix = $"Y{year} ";
            for (int i = 0; i < cmbTerm.Items.Count; i++)
            {
                if (cmbTerm.Items[i].ToString().StartsWith(prefix))
                {
                    cmbTerm.SelectedIndex = i;
                    return;
                }
            }
        }

        private void ApplyRoleSecurity()
        {
            if (UserRole != "Admin")
            {
                btnRemove.Visible = false;
                btnRemove.Enabled = false;
            }
        }

        private void ApplyEnrollmentGridFilters()
        {
            bool hasStudent = cmbStudents != null
                && cmbStudents.SelectedIndex > 0
                && cmbStudents.SelectedValue != null
                && cmbStudents.SelectedValue != DBNull.Value;

            LoadEnrollmentsGrid(hasStudent ? Convert.ToInt32(cmbStudents.SelectedValue) : -1);
        }

        private string GetFilterClassValue()
        {
            if (cmbFilterClass == null || cmbFilterClass.SelectedIndex <= 0)
            {
                return string.Empty;
            }

            if (cmbFilterClass.SelectedItem is DataRowView drv)
            {
                object value = drv["Class"];
                return value == null || value == DBNull.Value
                    ? string.Empty
                    : value.ToString().Trim();
            }

            if (cmbFilterClass.SelectedValue != null && cmbFilterClass.SelectedValue != DBNull.Value)
            {
                return cmbFilterClass.SelectedValue.ToString().Trim();
            }

            return cmbFilterClass.Text?.Trim() ?? string.Empty;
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
                    using (var pen = new Pen(Color.FromArgb(200, 200, 200), 1))
                        e.Graphics.DrawPath(pen, path);
                }
            };
        }

        public void PreSelectStudent(int studentId)
        {
            try
            {
                _loading = true;
                LoadStudentsCombo();
                _loading = false;
                cmbStudents.SelectedValue = studentId;

                if (cmbStudents.SelectedValue == null ||
                    Convert.ToInt32(cmbStudents.SelectedValue) != studentId)
                {
                    MessageBox.Show("Student not found.", "Not Found",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                LoadEnrollmentsGrid(studentId);
                RefreshSubjectChecklist();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private class SubjectCheckItem
        {
            public int SubjectId { get; set; }
            public int DepartmentId { get; set; }
            public string SubjectName { get; set; }
            public bool AlreadyEnrolled { get; set; }
            public override string ToString() =>
                AlreadyEnrolled ? $"{SubjectName}  ✓ (enrolled)" : SubjectName;
        }
    }
}
