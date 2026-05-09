using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using SchoolManagementSystem.DataAccess;

namespace SchoolManagementSystem.Forms
{
    public partial class ucSubject : UserControl
    {
        public string UserRole { get; set; } = "";

        private ComboBox cmbFilterDepartment;
        private DataGridView dgvSubjects;
        private ComboBox cmbDepartment;
        private TextBox txtSubjectName;
        private TextBox txtDescription;
        private ComboBox cmbAcademicYear;
        private Button btnAdd, btnEdit, btnDelete, btnRefresh;

        private bool _loading = false;
        private int _selectedSubjectId = 0;

        public ucSubject()
        {
            //InitializeComponent();
            this.Load += ucSubject_Load;
        }

        private void ucSubject_Load(object sender, EventArgs e)
        {
            this.BackColor = Color.FromArgb(245, 247, 250);
            BuildUILayout();
            LoadFilterCombo();
            LoadAcademicYearCombo();
            LoadDepartmentCombo();
            LoadSubjectsGrid();
            ApplyRoleSecurity();
        }

        // ════════════════════════════════════════════════════════════════════
        // BUILD UI — Fixed: No rounded corners on grid panel (prevents clipping)
        //           Fixed: Proper margins so header is fully visible
        // ════════════════════════════════════════════════════════════════════
        private void BuildUILayout()
        {
            this.Controls.Clear();

            // ── Root TableLayout ─────────────────────────────────────────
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

            // ═════════════════════════════════════════════════════════════
            // ROW 0: Top Filter Bar
            // ═════════════════════════════════════════════════════════════
            var pnlFilter = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(30, 40, 55),
                Margin = new Padding(0, 0, 0, 10)
            };

            var lblFilter = new Label
            {
                Text = "Filter by Department:",
                Location = new Point(12, 13),
                Size = new Size(130, 20),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.White
            };

            cmbFilterDepartment = new ComboBox
            {
                Location = new Point(148, 10),
                Size = new Size(200, 24),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9f),
                BackColor = Color.White
            };
            cmbFilterDepartment.SelectedIndexChanged += CmbFilterDepartment_SelectedIndexChanged;

            pnlFilter.Controls.Add(lblFilter);
            pnlFilter.Controls.Add(cmbFilterDepartment);
            root.SetColumnSpan(pnlFilter, 2);
            root.Controls.Add(pnlFilter, 0, 0);

            // ═════════════════════════════════════════════════════════════
            // ROW 1, COL 0: Left Input Panel
            // ═════════════════════════════════════════════════════════════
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
                Font = new Font("Segoe UI", 9f)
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
                BorderStyle = BorderStyle.FixedSingle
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
                Multiline = true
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
                Font = new Font("Segoe UI", 9f)
            };
            pnlInput.Controls.Add(cmbAcademicYear);
            y += 46;

            // Buttons
            var pnlButtons = new Panel
            {
                Location = new Point(10, y),
                Size = new Size(210, 34),
                BackColor = Color.Transparent
            };

            btnAdd = MakeFlatButton("+ Add", Color.FromArgb(39, 174, 96), 0);
            btnEdit = MakeFlatButton("✎ Edit", Color.FromArgb(41, 128, 185), 54);
            btnDelete = MakeFlatButton("✕ Del", Color.FromArgb(231, 76, 60), 108);
            btnRefresh = MakeFlatButton("↻", Color.FromArgb(127, 140, 141), 162);

            btnAdd.Click += btnAdd_Click;
            btnEdit.Click += btnEdit_Click;
            btnDelete.Click += btnDelete_Click;
            btnRefresh.Click += btnRefresh_Click;

            pnlButtons.Controls.AddRange(new Control[] { btnAdd, btnEdit, btnDelete, btnRefresh });
            pnlInput.Controls.Add(pnlButtons);

            root.Controls.Add(pnlInput, 0, 1);

            // ═════════════════════════════════════════════════════════════
            // ROW 1, COL 1: Grid Panel — KEY FIXES HERE
            // ═════════════════════════════════════════════════════════════
            // FIX 1: No rounded corners on grid panel (Region was clipping top)
            // FIX 2: Margin top = 4px gives breathing room
            // FIX 3: Padding inside panel = 6px top for header visibility
            var pnlGrid = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Margin = new Padding(0, 4, 0, 0),
                Padding = new Padding(6, 6, 6, 6)   // ← 6px padding all sides
            };

            dgvSubjects = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,  // ← visible border instead of none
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

            // Header styling
            dgvSubjects.EnableHeadersVisualStyles = false;
            dgvSubjects.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(41, 128, 185);
            dgvSubjects.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvSubjects.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            dgvSubjects.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvSubjects.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 2, 4, 2);

            // Row styling
            dgvSubjects.RowTemplate.Height = 32;
            dgvSubjects.RowsDefaultCellStyle.BackColor = Color.White;
            dgvSubjects.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(235, 245, 255);
            dgvSubjects.DefaultCellStyle.SelectionBackColor = Color.FromArgb(41, 128, 185);
            dgvSubjects.DefaultCellStyle.SelectionForeColor = Color.White;

            dgvSubjects.CellClick += dgvSubjects_CellClick;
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
        // DATA LOADING — FIXED: Proper SelectedValue handling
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
            cmbAcademicYear.Items.Add("2024-2025");
            cmbAcademicYear.Items.Add("2025-2026");
            cmbAcademicYear.Items.Add("2026-2027");
            cmbAcademicYear.Items.Add("2027-2028");
            cmbAcademicYear.SelectedIndex = 0;
        }

        // ════════════════════════════════════════════════════════════════════
        // FIXED: Safe SelectedValue extraction — handles DataRowView properly
        // ════════════════════════════════════════════════════════════════════
        private void CmbFilterDepartment_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            LoadSubjectsGrid();
        }

        private void LoadSubjectsGrid()
        {
            try
            {
                // FIX: Extract int safely from DataRowView
                int deptId = GetComboIntValue(cmbFilterDepartment, "DepartmentID");

                string where = deptId > 0 ? "WHERE d.DepartmentID = @DeptID" : "";
                var parameters = deptId > 0
                    ? new[] { new SqlParameter("@DeptID", deptId) }
                    : new SqlParameter[0];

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

                DataTable dt = DbHelper.ExecuteQuery(query, parameters);

                dgvSubjects.DataSource = null;
                dgvSubjects.Columns.Clear();
                dgvSubjects.AutoGenerateColumns = true;
                dgvSubjects.DataSource = dt;

                if (dgvSubjects.Columns.Contains("SubjectID"))
                    dgvSubjects.Columns["SubjectID"].Visible = false;

                // Headers
                if (dgvSubjects.Columns.Contains("Department"))
                    dgvSubjects.Columns["Department"].HeaderText = "Department";
                if (dgvSubjects.Columns.Contains("SubjectName"))
                    dgvSubjects.Columns["SubjectName"].HeaderText = "Subject Name";
                if (dgvSubjects.Columns.Contains("AcademicYear"))
                    dgvSubjects.Columns["AcademicYear"].HeaderText = "Academic Year";
                if (dgvSubjects.Columns.Contains("Description"))
                    dgvSubjects.Columns["Description"].HeaderText = "Description";

                // Column widths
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
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading subjects: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Safely extracts int from combo bound to DataTable.
        /// Handles DataRowView without casting errors.
        /// </summary>
        private int GetComboIntValue(ComboBox cmb, string valueMember)
        {
            if (cmb.SelectedItem == null) return 0;

            // Handle DataRowView from DataTable binding
            if (cmb.SelectedItem is DataRowView drv)
            {
                object val = drv[valueMember];
                if (val == null || val == DBNull.Value) return 0;
                return Convert.ToInt32(val);
            }

            // Fallback for other types
            try
            {
                return Convert.ToInt32(cmb.SelectedValue);
            }
            catch
            {
                return 0;
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // CRUD EVENTS
        // ════════════════════════════════════════════════════════════════════
        private void dgvSubjects_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dgvSubjects.Rows[e.RowIndex];
            _selectedSubjectId = Convert.ToInt32(row.Cells["SubjectID"].Value);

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

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (!ValidateInput()) return;

            try
            {
                string sql = @"
                    INSERT INTO Subjects (DepartmentID, SubjectName, Description, AcademicYear)
                    VALUES (@DeptID, @Name, @Desc, @Year)";

                DbHelper.ExecuteNonQuery(sql, new[]
                {
                    new SqlParameter("@DeptID", GetComboIntValue(cmbDepartment, "DepartmentID")),
                    new SqlParameter("@Name", txtSubjectName.Text.Trim()),
                    new SqlParameter("@Desc", string.IsNullOrWhiteSpace(txtDescription.Text) ? (object)DBNull.Value : txtDescription.Text.Trim()),
                    new SqlParameter("@Year", cmbAcademicYear.Text)
                });

                ClearInputs();
                LoadSubjectsGrid();
                MessageBox.Show("Subject added successfully.", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error adding subject: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (_selectedSubjectId == 0)
            {
                MessageBox.Show("Please select a subject to edit.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!ValidateInput()) return;

            try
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
                    new SqlParameter("@DeptID", GetComboIntValue(cmbDepartment, "DepartmentID")),
                    new SqlParameter("@Name", txtSubjectName.Text.Trim()),
                    new SqlParameter("@Desc", string.IsNullOrWhiteSpace(txtDescription.Text) ? (object)DBNull.Value : txtDescription.Text.Trim()),
                    new SqlParameter("@Year", cmbAcademicYear.Text),
                    new SqlParameter("@ID", _selectedSubjectId)
                });

                ClearInputs();
                LoadSubjectsGrid();
                MessageBox.Show("Subject updated successfully.", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error updating subject: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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
                MessageBox.Show("Subject deleted.", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error deleting subject: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            ClearInputs();
            LoadFilterCombo();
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
            btnAdd.Enabled = isAdmin;
            btnEdit.Enabled = isAdmin;
            btnDelete.Enabled = isAdmin;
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