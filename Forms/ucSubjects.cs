using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using SchoolManagementSystem.DataAccess;
using System.Collections.Generic;

namespace SchoolManagementSystem.Forms
{
    public partial class ucSubject : UserControl
    {
        public string UserRole { get; set; } = "";

        private ComboBox cmbFilterDepartment;
        private ComboBox cmbFilterSubject;      // NEW: Filter by Subject
        private ComboBox cmbFilterYear;         // NEW: Filter by Academic Year
        private DataGridView dgvSubjects;
        private ComboBox cmbDepartment;
        private TextBox txtSubjectName;
        private TextBox txtDescription;
        private ComboBox cmbAcademicYear;
        private Button btnAdd, btnEdit, btnDelete, btnRefresh;
        private Button btnSave, btnCancel;
        private bool _isEditMode = false;

        private bool _loading = false;
        private int _selectedSubjectId = 0;

        public ucSubject()
        {
            this.Load += ucSubject_Load;
        }

        private void ucSubject_Load(object sender, EventArgs e)
        {
            this.BackColor = Color.FromArgb(245, 247, 250);
            BuildUILayout();
            LoadFilterCombo();
            LoadFilterSubjectCombo();   // NEW
            LoadFilterYearCombo();      // NEW
            LoadAcademicYearCombo();
            LoadDepartmentCombo();
            LoadSubjectsGrid();
            ApplyRoleSecurity();
        }

        // ════════════════════════════════════════════════════════════════════
        // BUILD UI — Added Subject and Year filters
        // ════════════════════════════════════════════════════════════════════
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
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 240));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            this.Controls.Add(root);

            // ── Filter Bar ──
            var pnlFilter = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(30, 40, 55),
                Margin = new Padding(0, 0, 0, 10)
            };

            int x = 12;
            const int lblH = 20;
            const int comboH = 24;
            const int gap = 8;

            // Department Filter
            var lblFilterDept = new Label
            {
                Text = "Department:",
                Location = new Point(x, 13),
                Size = new Size(75, lblH),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.White
            };
            pnlFilter.Controls.Add(lblFilterDept);
            x += 78;

            cmbFilterDepartment = new ComboBox
            {
                Location = new Point(x, 10),
                Size = new Size(160, comboH),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9f),
                BackColor = Color.White
            };
            cmbFilterDepartment.SelectedIndexChanged += CmbFilter_SelectedIndexChanged;
            pnlFilter.Controls.Add(cmbFilterDepartment);
            x += 168;

            // Subject Filter (NEW)
            var lblFilterSubj = new Label
            {
                Text = "Subject:",
                Location = new Point(x, 13),
                Size = new Size(52, lblH),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.White
            };
            pnlFilter.Controls.Add(lblFilterSubj);
            x += 55;

            cmbFilterSubject = new ComboBox
            {
                Location = new Point(x, 10),
                Size = new Size(140, comboH),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9f),
                BackColor = Color.White
            };
            cmbFilterSubject.SelectedIndexChanged += CmbFilter_SelectedIndexChanged;
            pnlFilter.Controls.Add(cmbFilterSubject);
            x += 148;

            // Academic Year Filter (NEW)
            var lblFilterYear = new Label
            {
                Text = "Year:",
                Location = new Point(x, 13),
                Size = new Size(35, lblH),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.White
            };
            pnlFilter.Controls.Add(lblFilterYear);
            x += 38;

            cmbFilterYear = new ComboBox
            {
                Location = new Point(x, 10),
                Size = new Size(130, comboH),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9f),
                BackColor = Color.White
            };
            cmbFilterYear.SelectedIndexChanged += CmbFilter_SelectedIndexChanged;
            pnlFilter.Controls.Add(cmbFilterYear);

            root.SetColumnSpan(pnlFilter, 2);
            root.Controls.Add(pnlFilter, 0, 0);

            // ── Left Input Panel ──
            var pnlInput = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Margin = new Padding(0, 4, 10, 0),
                Padding = new Padding(10)
            };
            RoundCorners(pnlInput, 8);

            int y = 16;
            const int lblW = 90;
            const int ctrlX = 100;
            const int ctrlW = 120;

            Label Lbl(string t, int top)
            {
                return new Label
                {
                    Text = t,
                    Location = new Point(10, top + 3),
                    Size = new Size(lblW, 18),
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                    ForeColor = Color.FromArgb(50, 50, 50)
                };
            }

            // Department
            pnlInput.Controls.Add(Lbl("Department :", y));
            cmbDepartment = new ComboBox
            {
                Location = new Point(ctrlX, y),
                Size = new Size(ctrlW, 24),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9f),
                Enabled = false
            };
            pnlInput.Controls.Add(cmbDepartment);
            y += 38;

            // Subject Name
            pnlInput.Controls.Add(Lbl("Subject :", y));
            txtSubjectName = new TextBox
            {
                Location = new Point(ctrlX, y),
                Size = new Size(ctrlW, 22),
                Font = new Font("Segoe UI", 9f),
                BorderStyle = BorderStyle.FixedSingle,
                Enabled = false
            };
            pnlInput.Controls.Add(txtSubjectName);
            y += 38;

            // Description
            pnlInput.Controls.Add(Lbl("Description :", y));
            txtDescription = new TextBox
            {
                Location = new Point(ctrlX, y),
                Size = new Size(ctrlW, 55),
                Font = new Font("Segoe UI", 9f),
                BorderStyle = BorderStyle.FixedSingle,
                Multiline = true,
                Enabled = false
            };
            pnlInput.Controls.Add(txtDescription);
            y += 66;

            // Academic Year
            pnlInput.Controls.Add(Lbl("Academic Year :", y));
            cmbAcademicYear = new ComboBox
            {
                Location = new Point(ctrlX, y),
                Size = new Size(ctrlW, 24),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9f),
                Enabled = false
            };
            pnlInput.Controls.Add(cmbAcademicYear);
            y += 46;

            // Buttons
            var pnlButtons = new Panel
            {
                Location = new Point(10, y),
                Size = new Size(210, 70),
                BackColor = Color.Transparent
            };

            btnAdd = MakeFlatButton("+ Add", Color.FromArgb(39, 174, 96), 0);
            btnEdit = MakeFlatButton("✎ Edit", Color.FromArgb(41, 128, 185), 54);
            btnDelete = MakeFlatButton("✕ Del", Color.FromArgb(231, 76, 60), 108);
            btnRefresh = MakeFlatButton("↻", Color.FromArgb(127, 140, 141), 162);

            btnSave = MakeFlatButton("✓ Save", Color.FromArgb(39, 174, 96), 0);
            btnSave.Location = new Point(0, 36);
            btnSave.Visible = false;

            btnCancel = MakeFlatButton("✕ Cancel", Color.FromArgb(149, 165, 166), 54);
            btnCancel.Location = new Point(54, 36);
            btnCancel.Visible = false;

            btnAdd.Click += btnAdd_Click;
            btnEdit.Click += btnEdit_Click;
            btnDelete.Click += btnDelete_Click;
            btnRefresh.Click += btnRefresh_Click;
            btnSave.Click += btnSave_Click;
            btnCancel.Click += btnCancel_Click;

            pnlButtons.Controls.AddRange(new Control[] { btnAdd, btnEdit, btnDelete, btnRefresh, btnSave, btnCancel });
            pnlInput.Controls.Add(pnlButtons);

            root.Controls.Add(pnlInput, 0, 1);

            // ── Grid Panel ──
            var pnlGrid = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Margin = new Padding(0, 4, 0, 0),
                Padding = new Padding(6, 6, 6, 6)
            };

            dgvSubjects = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                Font = new Font("Segoe UI", 9f),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                GridColor = Color.FromArgb(220, 220, 220),
                ColumnHeadersHeight = 38,
                Margin = new Padding(0)
            };

            dgvSubjects.EnableHeadersVisualStyles = false;
            dgvSubjects.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(41, 128, 185);
            dgvSubjects.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvSubjects.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            dgvSubjects.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvSubjects.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 2, 4, 2);

            dgvSubjects.RowTemplate.Height = 32;
            dgvSubjects.RowsDefaultCellStyle.BackColor = Color.White;
            dgvSubjects.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(235, 245, 255);
            dgvSubjects.DefaultCellStyle.SelectionBackColor = Color.FromArgb(41, 128, 185);
            dgvSubjects.DefaultCellStyle.SelectionForeColor = Color.White;

            dgvSubjects.SelectionChanged += dgvSubjects_SelectionChanged;
            dgvSubjects.DataError += (s, ev) => ev.ThrowException = false;

            pnlGrid.Controls.Add(dgvSubjects);
            root.Controls.Add(pnlGrid, 1, 1);
        }

        private Button MakeFlatButton(string text, Color backColor, int x)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, 2),
                Size = new Size(50, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = backColor,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        // ════════════════════════════════════════════════════════════════════
        // EDIT MODE HELPERS
        // ════════════════════════════════════════════════════════════════════
        private void SetEditMode(bool enable)
        {
            _isEditMode = enable;

            cmbDepartment.Enabled = enable;
            txtSubjectName.Enabled = enable;
            txtDescription.Enabled = enable;
            cmbAcademicYear.Enabled = enable;

            btnAdd.Visible = !enable;
            btnEdit.Visible = !enable;
            btnDelete.Visible = !enable;
            btnRefresh.Visible = !enable;

            btnSave.Visible = enable;
            btnCancel.Visible = enable;

            if (!enable)
            {
                ClearInputs();
                ApplyRoleSecurity();
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // DATA LOADING — Filters
        // ════════════════════════════════════════════════════════════════════
        private void LoadFilterCombo()
        {
            try
            {
                _loading = true;
                DataTable dt = DbHelper.ExecuteQuery(
                    "SELECT 0 AS DepartmentID, '-- All Departments --' AS DepartmentName " +
                    "UNION ALL " +
                    "SELECT DepartmentID, DepartmentName FROM Departments ORDER BY DepartmentName");

                cmbFilterDepartment.DataSource = null;
                cmbFilterDepartment.DataSource = dt;
                cmbFilterDepartment.DisplayMember = "DepartmentName";
                cmbFilterDepartment.ValueMember = "DepartmentID";
                cmbFilterDepartment.SelectedIndex = 0;
                _loading = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading filter: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // NEW: Load Subject filter dropdown
        private void LoadFilterSubjectCombo()
        {
            try
            {
                _loading = true;
                DataTable dt = DbHelper.ExecuteQuery(
                    "SELECT 0 AS SubjectID, '-- All Subjects --' AS SubjectName " +
                    "UNION ALL " +
                    "SELECT SubjectID, SubjectName FROM Subjects ORDER BY SubjectName");

                cmbFilterSubject.DataSource = null;
                cmbFilterSubject.DataSource = dt;
                cmbFilterSubject.DisplayMember = "SubjectName";
                cmbFilterSubject.ValueMember = "SubjectID";
                cmbFilterSubject.SelectedIndex = 0;
                _loading = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading subject filter: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // NEW: Load Academic Year filter dropdown
        private void LoadFilterYearCombo()
        {
            _loading = true;
            cmbFilterYear.Items.Clear();
            cmbFilterYear.Items.Add("-- All Years --");
            cmbFilterYear.Items.Add("Y1 2024-2025");
            cmbFilterYear.Items.Add("Y2 2025-2026");
            cmbFilterYear.Items.Add("Y3 2026-2027");
            cmbFilterYear.Items.Add("Y4 2027-2028");
            cmbFilterYear.SelectedIndex = 0;
            _loading = false;
        }

        private void LoadDepartmentCombo()
        {
            try
            {
                DataTable dt = DbHelper.ExecuteQuery(
                    "SELECT DepartmentID, DepartmentName FROM Departments ORDER BY DepartmentName");

                DataRow blank = dt.NewRow();
                blank["DepartmentID"] = DBNull.Value;
                blank["DepartmentName"] = "-- Select --";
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

        private void LoadAcademicYearCombo()
        {
            cmbAcademicYear.Items.Clear();
            cmbAcademicYear.Items.Add("-- Select --");
            cmbAcademicYear.Items.Add("Y1 2024-2025");
            cmbAcademicYear.Items.Add("Y2 2025-2026");
            cmbAcademicYear.Items.Add("Y3 2026-2027");
            cmbAcademicYear.Items.Add("Y4 2027-2028");
            cmbAcademicYear.SelectedIndex = 0;
        }

        // NEW: Unified filter event handler
        private void CmbFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            LoadSubjectsGrid();
        }

        // ════════════════════════════════════════════════════════════════════
        // GRID LOADING — Updated with 3 filters
        // ════════════════════════════════════════════════════════════════════
        private void LoadSubjectsGrid()
        {
            try
            {
                int deptId = GetComboIntValue(cmbFilterDepartment, "DepartmentID");
                int subjectId = GetComboIntValue(cmbFilterSubject, "SubjectID");  // NEW
                string year = cmbFilterYear.SelectedIndex > 0 ? cmbFilterYear.SelectedItem.ToString() : "";  // NEW

                var conditions = new List<string>();
                var parameters = new List<SqlParameter>();

                if (deptId > 0)
                {
                    conditions.Add("d.DepartmentID = @DeptID");
                    parameters.Add(new SqlParameter("@DeptID", deptId));
                }
                if (subjectId > 0)
                {
                    conditions.Add("s.SubjectID = @SubID");
                    parameters.Add(new SqlParameter("@SubID", subjectId));
                }
                if (!string.IsNullOrEmpty(year))
                {
                    conditions.Add("s.AcademicYear = @Year");
                    parameters.Add(new SqlParameter("@Year", year));
                }

                string where = conditions.Count > 0
                    ? "WHERE " + string.Join(" AND ", conditions)
                    : "";

                string query = $@"
                    SELECT 
                        s.SubjectID,
                        d.DepartmentName AS Department,
                        s.SubjectName,
                        s.AcademicYear,
                        ISNULL(s.Description, '') AS Description
                    FROM Subjects s
                    INNER JOIN Departments d ON s.DepartmentID = d.DepartmentID
                    {where}
                    ORDER BY d.DepartmentName, s.SubjectName";

                DataTable dt = DbHelper.ExecuteQuery(query, parameters.ToArray());

                dgvSubjects.DataSource = null;
                dgvSubjects.Columns.Clear();
                dgvSubjects.AutoGenerateColumns = false;
                dgvSubjects.DataSource = dt;

                if (dgvSubjects.Columns.Contains("SubjectID"))
                    dgvSubjects.Columns["SubjectID"].Visible = false;

                dgvSubjects.Columns.Add("Department", "Department");
                dgvSubjects.Columns.Add("SubjectName", "Subject Name");
                dgvSubjects.Columns.Add("AcademicYear", "Academic Year");
                dgvSubjects.Columns.Add("Description", "Description");

                dgvSubjects.Columns["Department"].DataPropertyName = "Department";
                dgvSubjects.Columns["SubjectName"].DataPropertyName = "SubjectName";
                dgvSubjects.Columns["AcademicYear"].DataPropertyName = "AcademicYear";
                dgvSubjects.Columns["Description"].DataPropertyName = "Description";

                dgvSubjects.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                if (dgvSubjects.Columns.Contains("Department"))
                {
                    dgvSubjects.Columns["Department"].FillWeight = 120;
                    dgvSubjects.Columns["Department"].MinimumWidth = 100;
                }
                if (dgvSubjects.Columns.Contains("SubjectName"))
                {
                    dgvSubjects.Columns["SubjectName"].FillWeight = 130;
                    dgvSubjects.Columns["SubjectName"].MinimumWidth = 110;
                }
                if (dgvSubjects.Columns.Contains("AcademicYear"))
                {
                    dgvSubjects.Columns["AcademicYear"].FillWeight = 90;
                    dgvSubjects.Columns["AcademicYear"].MinimumWidth = 80;
                }
                if (dgvSubjects.Columns.Contains("Description"))
                {
                    dgvSubjects.Columns["Description"].FillWeight = 160;
                    dgvSubjects.Columns["Description"].MinimumWidth = 120;
                }

                dgvSubjects.ClearSelection();
                _selectedSubjectId = 0;
                if (!_isEditMode)
                {
                    btnEdit.Enabled = false;
                    btnDelete.Enabled = false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading subjects: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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

        // ════════════════════════════════════════════════════════════════════
        // GRID SELECTION
        // ════════════════════════════════════════════════════════════════════
        private void dgvSubjects_SelectionChanged(object sender, EventArgs e)
        {
            if (_isEditMode) return;

            if (dgvSubjects.SelectedRows.Count > 0 &&
                dgvSubjects.SelectedRows[0].DataBoundItem is DataRowView drv)
            {
                _selectedSubjectId = Convert.ToInt32(drv["SubjectID"]);
            }
            else
            {
                _selectedSubjectId = 0;
            }

            bool isAdmin = UserRole == "Admin";
            btnEdit.Enabled = isAdmin && _selectedSubjectId > 0;
            btnDelete.Enabled = isAdmin && _selectedSubjectId > 0;
        }

        // ════════════════════════════════════════════════════════════════════
        // CRUD EVENTS
        // ════════════════════════════════════════════════════════════════════
        private void btnAdd_Click(object sender, EventArgs e)
        {
            ClearInputs();
            _selectedSubjectId = 0;
            SetEditMode(true);
            txtSubjectName.Focus();
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (_selectedSubjectId == 0)
            {
                MessageBox.Show("Please select a subject to edit.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (dgvSubjects.SelectedRows.Count > 0)
            {
                var row = dgvSubjects.SelectedRows[0];
                txtSubjectName.Text = row.Cells["SubjectName"].Value?.ToString() ?? "";
                txtDescription.Text = row.Cells["Description"].Value?.ToString() ?? "";

                string deptName = row.Cells["Department"].Value?.ToString() ?? "";
                for (int i = 0; i < cmbDepartment.Items.Count; i++)
                {
                    cmbDepartment.SelectedIndex = i;
                    if (cmbDepartment.Text == deptName) break;
                }

                string year = row.Cells["AcademicYear"].Value?.ToString() ?? "";
                cmbAcademicYear.Text = year;
            }

            SetEditMode(true);
            txtSubjectName.Focus();
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (_selectedSubjectId == 0)
            {
                MessageBox.Show("Please select a subject to delete.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show("Delete this subject?", "Confirm",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            try
            {
                DbHelper.ExecuteNonQuery(
                    "DELETE FROM Subjects WHERE SubjectID = @ID",
                    new[] { new SqlParameter("@ID", _selectedSubjectId) });

                ClearInputs();
                LoadSubjectsGrid();
                // NEW: Refresh subject filter since a subject was deleted
                LoadFilterSubjectCombo();
                MessageBox.Show("Subject deleted.", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error deleting subject: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (!ValidateInput()) return;

            int deptId = GetComboIntValue(cmbDepartment, "DepartmentID");
            string name = txtSubjectName.Text.Trim();
            string year = cmbAcademicYear.Text;

            try
            {
                // Duplicate Check
                string dupSql = @"
                    SELECT COUNT(*) FROM Subjects 
                    WHERE DepartmentID = @DeptID 
                      AND SubjectName = @Name 
                      AND AcademicYear = @Year
                      AND (@ID = 0 OR SubjectID <> @ID)";

                int dupCount = Convert.ToInt32(DbHelper.ExecuteScalar(dupSql, new[]
                {
                    new SqlParameter("@DeptID", deptId),
                    new SqlParameter("@Name", name),
                    new SqlParameter("@Year", year),
                    new SqlParameter("@ID", _selectedSubjectId)
                }));

                if (dupCount > 0)
                {
                    MessageBox.Show(
                        $"A subject with the same Department, Name, and Academic Year already exists.\n\n" +
                        $"Department: {cmbDepartment.Text}\n" +
                        $"Subject: {name}\n" +
                        $"Year: {year}",
                        "Duplicate Record",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                if (_selectedSubjectId == 0)
                {
                    string sql = @"
                        INSERT INTO Subjects (DepartmentID, SubjectName, Description, AcademicYear)
                        VALUES (@DeptID, @Name, @Desc, @Year)";
                    DbHelper.ExecuteNonQuery(sql, new[]
                    {
                        new SqlParameter("@DeptID", deptId),
                        new SqlParameter("@Name", name),
                        new SqlParameter("@Desc", string.IsNullOrWhiteSpace(txtDescription.Text) ? (object)DBNull.Value : txtDescription.Text.Trim()),
                        new SqlParameter("@Year", year)
                    });
                }
                else
                {
                    string sql = @"
                        UPDATE Subjects
                        SET DepartmentID = @DeptID,
                            SubjectName = @Name,
                            Description = @Desc,
                            AcademicYear = @Year
                        WHERE SubjectID = @ID";
                    DbHelper.ExecuteNonQuery(sql, new[]
                    {
                        new SqlParameter("@DeptID", deptId),
                        new SqlParameter("@Name", name),
                        new SqlParameter("@Desc", string.IsNullOrWhiteSpace(txtDescription.Text) ? (object)DBNull.Value : txtDescription.Text.Trim()),
                        new SqlParameter("@Year", year),
                        new SqlParameter("@ID", _selectedSubjectId)
                    });
                }

                MessageBox.Show("Subject saved successfully.", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                SetEditMode(false);
                LoadSubjectsGrid();
                // NEW: Refresh subject filter since a subject was added/updated
                LoadFilterSubjectCombo();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving subject: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            SetEditMode(false);
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            ClearInputs();
            LoadFilterCombo();
            LoadFilterSubjectCombo();   // NEW
            LoadFilterYearCombo();      // NEW
            LoadSubjectsGrid();
        }

        // ════════════════════════════════════════════════════════════════════
        // HELPERS
        // ════════════════════════════════════════════════════════════════════
        private bool ValidateInput()
        {
            if (GetComboIntValue(cmbDepartment, "DepartmentID") <= 0)
            {
                MessageBox.Show("Please select a Department.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning); return false;
            }
            if (string.IsNullOrWhiteSpace(txtSubjectName.Text))
            {
                MessageBox.Show("Please enter a Subject Name.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning); return false;
            }
            if (cmbAcademicYear.SelectedIndex <= 0)
            {
                MessageBox.Show("Please select an Academic Year.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning); return false;
            }
            return true;
        }

        private void ClearInputs()
        {
            _selectedSubjectId = 0;
            txtSubjectName.Clear();
            txtDescription.Clear();
            cmbDepartment.SelectedIndex = 0;
            cmbAcademicYear.SelectedIndex = 0;
            dgvSubjects.ClearSelection();
        }

        private void ApplyRoleSecurity()
        {
            bool isAdmin = UserRole == "Admin";
            btnAdd.Enabled = isAdmin && !_isEditMode;
            btnEdit.Enabled = isAdmin && !_isEditMode && _selectedSubjectId > 0;
            btnDelete.Enabled = isAdmin && !_isEditMode && _selectedSubjectId > 0;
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
    }
}