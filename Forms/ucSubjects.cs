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
        private bool _isNewRecord = false;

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
                AutoGenerateColumns = false,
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
            dgvSubjects.CellClick += dgvSubjects_CellClick;
            dgvSubjects.CellDoubleClick += dgvSubjects_CellDoubleClick;
            dgvSubjects.DataError += (s, ev) => ev.ThrowException = false;
            dgvSubjects.DataBindingComplete += dgvSubjects_DataBindingComplete;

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
                ResetInputFields();
            }

            ApplyRoleSecurity();
        }

        // ════════════════════════════════════════════════════════════════════
        // DATA LOADING — Filters
        // ════════════════════════════════════════════════════════════════════
        private void LoadFilterCombo()
        {
            if (_loading) return;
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
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading filter: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _loading = false;
            }
        }

        // NEW: Load Subject filter dropdown
        private void LoadFilterSubjectCombo()
        {
            if (_loading) return;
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
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading subject filter: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _loading = false;  // ← always resets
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
                _loading = true;
                int deptId = GetComboIntValue(cmbFilterDepartment, "DepartmentID");
                int subjectId = GetComboIntValue(cmbFilterSubject, "SubjectID");
                string year = cmbFilterYear.SelectedIndex > 0 ? cmbFilterYear.SelectedItem?.ToString() : "";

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

                string where = conditions.Count > 0 ? "WHERE " + string.Join(" AND ", conditions) : "";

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

                // === IMPORTANT: Add columns properly ===
                dgvSubjects.Columns.Add(new DataGridViewTextBoxColumn
                {
                    Name = "SubjectID",
                    DataPropertyName = "SubjectID",
                    Visible = false
                });

                dgvSubjects.Columns.Add(new DataGridViewTextBoxColumn
                {
                    Name = "Department",
                    DataPropertyName = "Department",
                    HeaderText = "Department",
                    FillWeight = 120,
                    MinimumWidth = 100
                });

                dgvSubjects.Columns.Add(new DataGridViewTextBoxColumn
                {
                    Name = "SubjectName",
                    DataPropertyName = "SubjectName",
                    HeaderText = "Subject Name",
                    FillWeight = 130,
                    MinimumWidth = 110
                });

                dgvSubjects.Columns.Add(new DataGridViewTextBoxColumn
                {
                    Name = "AcademicYear",
                    DataPropertyName = "AcademicYear",
                    HeaderText = "Academic Year",
                    FillWeight = 90,
                    MinimumWidth = 80
                });

                dgvSubjects.Columns.Add(new DataGridViewTextBoxColumn
                {
                    Name = "Description",
                    DataPropertyName = "Description",
                    HeaderText = "Description",
                    FillWeight = 160,
                    MinimumWidth = 120
                });

                if (dgvSubjects.Columns.Contains("SubjectID"))
                    dgvSubjects.Columns["SubjectID"].Visible = false;

                dgvSubjects.ClearSelection();
                _selectedSubjectId = 0;
                ResetInputFields();

                ApplyRoleSecurity();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading subjects: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _loading = false;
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
            if (_loading || _isEditMode) return;

            SyncSelectionFromGrid();
            ApplyRoleSecurity();
        }

        private void dgvSubjects_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            if (dgvSubjects.Columns.Contains("SubjectID"))
                dgvSubjects.Columns["SubjectID"].Visible = false;
        }

        private void dgvSubjects_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || _loading || _isEditMode) return;

            SelectGridRow(e.RowIndex);
            SyncSelectionFromGrid();
            ApplyRoleSecurity();
        }

        private void dgvSubjects_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || _loading || _isEditMode) return;

            SelectGridRow(e.RowIndex);
            SyncSelectionFromGrid();

            if (btnEdit.Enabled)
            {
                btnEdit_Click(sender, EventArgs.Empty);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // CRUD EVENTS
        // ════════════════════════════════════════════════════════════════════
        private void btnAdd_Click(object sender, EventArgs e)
        {
            _isNewRecord = true;
            ClearSelectionState();
            ResetInputFields();
            _selectedSubjectId = 0;
            SetEditMode(true);
            cmbDepartment.SelectedIndex = 0;
            cmbAcademicYear.SelectedIndex = 0;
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

            _isNewRecord = false;
            if (GetSelectedGridRow() == null)
            {
                MessageBox.Show("Please select a subject to edit.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            PopulateInputsFromSelectedRowForEdit();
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
                int deletedId = _selectedSubjectId;
                DbHelper.ExecuteNonQuery(
                    "DELETE FROM Subjects WHERE SubjectID = @ID",
                    new[] { new SqlParameter("@ID", deletedId) });

                LoadFilterSubjectCombo();
                LoadSubjectsGrid();
                ClearSelectionState();
                ResetInputFields();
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
            int subjectIdToSelect = _selectedSubjectId;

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

                if (_isNewRecord)
                {
                    string sql = @"
                        INSERT INTO Subjects (DepartmentID, SubjectName, Description, AcademicYear)
                        VALUES (@DeptID, @Name, @Desc, @Year);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);";
                    object result = DbHelper.ExecuteScalar(sql, new[]
                    {
                        new SqlParameter("@DeptID", deptId),
                        new SqlParameter("@Name", name),
                        new SqlParameter("@Desc", string.IsNullOrWhiteSpace(txtDescription.Text) ? (object)DBNull.Value : txtDescription.Text.Trim()),
                        new SqlParameter("@Year", year)
                    });
                    subjectIdToSelect = result == null || result == DBNull.Value ? 0 : Convert.ToInt32(result);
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
                    subjectIdToSelect = _selectedSubjectId;
                }

                MessageBox.Show("Subject saved successfully.", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                _isNewRecord = false;
                SetEditMode(false);
                LoadFilterSubjectCombo();
                LoadSubjectsGrid();
                SelectSubjectById(subjectIdToSelect);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving subject: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            _isNewRecord = false;
            SetEditMode(false);
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            _isNewRecord = false;
            ClearSelectionState();
            ResetInputFields();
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

        private void ResetInputFields()
        {
            txtSubjectName.Clear();
            txtDescription.Clear();

            if (cmbDepartment.Items.Count > 0)
            {
                cmbDepartment.SelectedIndex = 0;
            }

            if (cmbAcademicYear.Items.Count > 0)
            {
                cmbAcademicYear.SelectedIndex = 0;
            }
        }

        private void ApplyRoleSecurity()
        {
            bool isAdmin = UserRole?.Trim().Equals("Admin", StringComparison.OrdinalIgnoreCase) == true;
            btnAdd.Enabled = isAdmin && !_isEditMode;
            btnEdit.Enabled = isAdmin && !_isEditMode && _selectedSubjectId > 0;
            btnDelete.Enabled = isAdmin && !_isEditMode && _selectedSubjectId > 0;
        }

        private DataGridViewRow GetSelectedGridRow()
        {
            if (dgvSubjects == null || dgvSubjects.Rows.Count == 0)
            {
                return null;
            }

            if (dgvSubjects.SelectedRows.Count > 0)
            {
                return dgvSubjects.SelectedRows[0];
            }

            if (dgvSubjects.CurrentRow != null && !dgvSubjects.CurrentRow.IsNewRow)
            {
                return dgvSubjects.CurrentRow;
            }

            return null;
        }

        private void SyncSelectionFromGrid()
        {
            _selectedSubjectId = 0;

            DataGridViewRow row = GetSelectedGridRow();
            if (row == null)
            {
                return;
            }

            object idValue = row.Cells["SubjectID"].Value;
            if (idValue != null && idValue != DBNull.Value)
            {
                _selectedSubjectId = Convert.ToInt32(idValue);
            }
        }

        private void PopulateInputsFromSelectedRowForEdit()
        {
            DataGridViewRow row = GetSelectedGridRow();
            if (row == null)
            {
                ResetInputFields();
                return;
            }

            txtSubjectName.Text = row.Cells["SubjectName"].Value?.ToString() ?? string.Empty;
            txtDescription.Text = row.Cells["Description"].Value?.ToString() ?? string.Empty;
            SelectComboText(cmbDepartment, row.Cells["Department"].Value?.ToString());
            SelectComboText(cmbAcademicYear, row.Cells["AcademicYear"].Value?.ToString());
        }

        private void SelectComboText(ComboBox comboBox, string text)
        {
            if (comboBox == null || comboBox.Items.Count == 0)
            {
                return;
            }

            string target = text ?? string.Empty;
            for (int i = 0; i < comboBox.Items.Count; i++)
            {
                comboBox.SelectedIndex = i;
                if (string.Equals(comboBox.Text, target, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            comboBox.SelectedIndex = 0;
        }

        private void ClearSelectionState()
        {
            _selectedSubjectId = 0;

            if (dgvSubjects == null)
            {
                return;
            }

            dgvSubjects.ClearSelection();
            dgvSubjects.CurrentCell = null;
        }

        private void SelectGridRow(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= dgvSubjects.Rows.Count)
            {
                return;
            }

            dgvSubjects.ClearSelection();
            dgvSubjects.Rows[rowIndex].Selected = true;

            if (dgvSubjects.Rows[rowIndex].Cells.Count > 0)
            {
                dgvSubjects.CurrentCell = dgvSubjects.Rows[rowIndex].Cells[1];
            }
        }

        private void SelectSubjectById(int subjectId)
        {
            if (subjectId <= 0 || dgvSubjects == null)
            {
                ClearSelectionState();
                ApplyRoleSecurity();
                return;
            }

            foreach (DataGridViewRow row in dgvSubjects.Rows)
            {
                if (row.IsNewRow)
                {
                    continue;
                }

                object value = row.Cells["SubjectID"].Value;
                if (value != null && value != DBNull.Value && Convert.ToInt32(value) == subjectId)
                {
                    SelectGridRow(row.Index);
                    SyncSelectionFromGrid();
                    ApplyRoleSecurity();
                    return;
                }
            }

            ClearSelectionState();
            ResetInputFields();
            ApplyRoleSecurity();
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
