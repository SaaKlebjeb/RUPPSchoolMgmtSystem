using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using SchoolManagementSystem.DataAccess;
using SchoolManagementSystem.Forms;

namespace SchoolManagementSystem.UserControls
{
    public partial class ucStudents : UserControl
    {
        private bool isEditMode = false;
        private int currentStudentId = 0;
        public string UserRole { get; set; } = "";
        private static readonly string[] _years =
    { "Y1 2024-2025", "Y2 2025-2026", "Y3 2026-2027", "Y4 2027-2028" };


        private static readonly Color EnrollBtnBack = Color.FromArgb(34, 139, 34);  // Forest Green
        private static readonly Color EnrollBtnFore = Color.White;
        private static readonly Color EnrolledBack = Color.FromArgb(70, 130, 180); // Steel Blue
        private static readonly Color EnrolledFore = Color.White;

        // ────────────────────────────────────────────────────────────────────
        // Constructor — ONLY InitializeComponent(). Nothing else.
        //
        // ❌ NEVER do this in constructor:
        //       this.dgvStudents.CellContentClick += ...   ← dgvStudents is NULL here
        //       LoadStudents();                             ← grid not built yet
        //
        // ✅ Do everything in ucStudents_Load instead.
        // ────────────────────────────────────────────────────────────────────
        public ucStudents()
        {
            InitializeComponent();
            // Ensure visibility after designer init
            btnAdd.Visible = true;
            btnEdit.Visible = true;
            btnDelete.Visible = true;
        }

        // ────────────────────────────────────────────────────────────────────
        // ucStudents_Load — wire events, setup, then load data
        //
        // ⚠️ ACTION REQUIRED — open ucStudents.Designer.cs and DELETE any lines like:
        //     this.dgvStudents.CellContentClick += ...
        //     this.dgvStudents.CellFormatting   += ...
        //     this.dgvStudents.SelectionChanged  += ...
        //     this.dgvStudents.DataError         += ...
        // Those same events are wired below. Having them in BOTH files causes
        // double-firing and unpredictable behaviour.
        //
        // Also confirm the Load event IS wired in the designer:
        //     this.Load += new System.EventHandler(this.ucStudents_Load);
        // ────────────────────────────────────────────────────────────────────
        private void ucStudents_Load(object sender, EventArgs e)
        {
            WireGridEvents();   // 1. wire events
            SetupControls();    // 2. configure grid + combo properties
            ApplyRoleSecurity();// 3. hide/show based on role
            LoadStudents();     // 4. fetch data and populate grid

            
        }

        private void WireGridEvents()
        {
            // Unsubscribe first — prevents double-firing if Load is somehow called twice
            dgvStudents.CellContentClick -= dgvStudents_CellContentClick;
            dgvStudents.CellFormatting -= dgvStudents_CellFormatting;
            dgvStudents.SelectionChanged -= dgvStudents_SelectionChanged;
            dgvStudents.DataError -= dgvStudents_DataError;

            dgvStudents.CellContentClick += dgvStudents_CellContentClick;
            dgvStudents.CellFormatting += dgvStudents_CellFormatting;
            dgvStudents.SelectionChanged += dgvStudents_SelectionChanged;
            dgvStudents.DataError += dgvStudents_DataError;
        }

        private void ApplyRoleSecurity()
        {
            // Delete is always visible — Teachers can see it but not use it
            btnDelete.Visible = true;
            btnDelete.Enabled = UserRole == "Admin";
            btnPrint.Visible = true;
            btnPrint.Enabled = GridPrintHelper.HasPrintableContent(dgvStudents);
        }

        private void SetupControls()
        {
            cmbGender.Items.Clear();
            cmbGender.Items.AddRange(new string[] { "Male", "Female", "Other" });
            cmbGender.DropDownStyle = ComboBoxStyle.DropDownList;

            cmbAcademicYear.Items.Clear();
            cmbAcademicYear.Items.AddRange(_years);
            cmbAcademicYear.DropDownStyle = ComboBoxStyle.DropDownList;

            dgvStudents.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvStudents.MultiSelect = false;
            dgvStudents.RowHeadersVisible = false;
            dgvStudents.AllowUserToAddRows = false;
            dgvStudents.DataError += (s, e) => e.Cancel = true;

            grpInput.Visible = true;
            grpInput.Enabled = false;
            btnSave.Visible = false;
            btnCancel.Visible = false;
            btnAdd.Enabled = true;
            btnEdit.Enabled = false;
            btnDelete.Enabled = false;

            ClearInputFields();
            isEditMode = false;
            currentStudentId = 0;
        }

        private void LoadStudents()
        {
            try
            {
                string query = @"
            SELECT
                s.StudentID,
                s.FullName,
                s.Gender,
                s.Class,
                s.AcademicYear,
                s.DateOfBirth,
                s.ContactInfo,
                s.Address,
                CASE
                    WHEN EXISTS (SELECT 1 FROM Enrollments e WHERE e.StudentID = s.StudentID)
                    THEN 'Enrolled' ELSE 'Not Enrolled'
                END AS Status
            FROM Students s
            ORDER BY s.FullName";

                DataTable dt = DbHelper.ExecuteQuery(query);

                dgvStudents.DataSource = null;
                dgvStudents.Columns.Clear();
                dgvStudents.AutoGenerateColumns = false;
                dgvStudents.DataSource = dt;

                

                // FIX: Add hidden StudentID column so Enroll button can read it
                dgvStudents.Columns.Add(new DataGridViewTextBoxColumn
                {
                    Name = "StudentID",
                    DataPropertyName = "StudentID",
                    HeaderText = "StudentID",
                    Visible = false
                });
                if (dgvStudents.Columns.Contains("StudentID"))
                    dgvStudents.Columns["StudentID"].Visible = false;

                // Visible columns
                dgvStudents.Columns.Add("FullName", "Full Name");
                dgvStudents.Columns.Add("Gender", "Gender");
                dgvStudents.Columns.Add("Class", "Class");
                dgvStudents.Columns.Add("AcademicYear", "Acad. Year");
                dgvStudents.Columns.Add("DateOfBirth", "Date of Birth");
                dgvStudents.Columns.Add("ContactInfo", "Contact Info");
                dgvStudents.Columns.Add("Address", "Address");
                dgvStudents.Columns.Add("Status", "Status");

                dgvStudents.Columns["FullName"].DataPropertyName = "FullName";
                dgvStudents.Columns["Gender"].DataPropertyName = "Gender";
                dgvStudents.Columns["Class"].DataPropertyName = "Class";
                dgvStudents.Columns["AcademicYear"].DataPropertyName = "AcademicYear";
                dgvStudents.Columns["DateOfBirth"].DataPropertyName = "DateOfBirth";
                dgvStudents.Columns["ContactInfo"].DataPropertyName = "ContactInfo";
                dgvStudents.Columns["Address"].DataPropertyName = "Address";
                dgvStudents.Columns["Status"].DataPropertyName = "Status";

                dgvStudents.Columns["DateOfBirth"].DefaultCellStyle.Format = "dd/MM/yyyy";

                dgvStudents.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                dgvStudents.Columns["FullName"].FillWeight = 170; dgvStudents.Columns["FullName"].MinimumWidth = 150;
                dgvStudents.Columns["Gender"].FillWeight = 65; dgvStudents.Columns["Gender"].MinimumWidth = 60;
                dgvStudents.Columns["Class"].FillWeight = 90; dgvStudents.Columns["Class"].MinimumWidth = 80;
                dgvStudents.Columns["AcademicYear"].FillWeight = 100; dgvStudents.Columns["AcademicYear"].MinimumWidth = 90;
                dgvStudents.Columns["DateOfBirth"].FillWeight = 110; dgvStudents.Columns["DateOfBirth"].MinimumWidth = 100;
                dgvStudents.Columns["ContactInfo"].FillWeight = 130; dgvStudents.Columns["ContactInfo"].MinimumWidth = 120;
                dgvStudents.Columns["Address"].FillWeight = 150; dgvStudents.Columns["Address"].MinimumWidth = 120;
                dgvStudents.Columns["Status"].FillWeight = 90; dgvStudents.Columns["Status"].MinimumWidth = 80;

                foreach (DataGridViewColumn col in dgvStudents.Columns)
                    col.ReadOnly = true;

                // Enroll button column
                if (!dgvStudents.Columns.Contains("Enroll"))
                {
                    dgvStudents.Columns.Add(new DataGridViewButtonColumn
                    {
                        Name = "Enroll",
                        HeaderText = "Action",
                        Text = "Enroll",
                        UseColumnTextForButtonValue = true,
                        Width = 100,
                        MinimumWidth = 90,
                        AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                        FlatStyle = FlatStyle.Flat,
                        ReadOnly = false
                    });
                }

                dgvStudents.ScrollBars = ScrollBars.Both;
                dgvStudents.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
                dgvStudents.RowsDefaultCellStyle.BackColor = Color.White;
                dgvStudents.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(235, 245, 255);
                btnPrint.Enabled = GridPrintHelper.HasPrintableContent(dgvStudents);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading students: " + ex.Message,
                                "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

        }

        // ────────────────────────────────────────────────────────────────────
        // Edit mode helpers
        // ────────────────────────────────────────────────────────────────────
        private void SetEditMode(bool enable)
        {
            isEditMode = enable;

            grpInput.Enabled = enable;
            btnSave.Visible = enable;
            btnCancel.Visible = enable;

            // ✅ Only ENABLE/DISABLE, never hide Add/Edit/Delete
            btnAdd.Enabled = !enable;
            btnEdit.Enabled = !enable && dgvStudents.SelectedRows.Count > 0;
            btnDelete.Enabled = !enable && dgvStudents.SelectedRows.Count > 0 && UserRole == "Admin";

            if (!enable)
            {
                ClearInputFields();
                currentStudentId = 0;
            }
        }

        private void ClearInputFields()
        {
            txtFullName.Clear();
            dtpDateOfBirth.Value = DateTime.Today;
            cmbGender.SelectedIndex = -1;
            cmbAcademicYear.SelectedIndex = -1;
            txtClass.Clear();
            txtContact.Clear();
            txtAddress.Clear();
        }

        private void LoadSelectedStudentIntoForm()
        {
            if (dgvStudents.SelectedRows.Count == 0) return;
            var row = dgvStudents.SelectedRows[0];

            // FIX: Read StudentID from the hidden column (now exists)
            var rawId = row.Cells["StudentID"].Value;
            if (rawId == null || rawId == DBNull.Value) return;

            currentStudentId = Convert.ToInt32(rawId);
            txtFullName.Text = row.Cells["FullName"].Value?.ToString() ?? "";
            cmbGender.Text = row.Cells["Gender"].Value?.ToString() ?? "";
            txtClass.Text = row.Cells["Class"].Value?.ToString() ?? "";
            cmbAcademicYear.Text = row.Cells["AcademicYear"].Value?.ToString() ?? "";
            txtContact.Text = row.Cells["ContactInfo"].Value?.ToString() ?? "";
            txtAddress.Text = row.Cells["Address"].Value?.ToString() ?? "";
            dtpDateOfBirth.Value = row.Cells["DateOfBirth"].Value is DBNull
                                            ? DateTime.Today
                                            : Convert.ToDateTime(row.Cells["DateOfBirth"].Value);
        }

        // ────────────────────────────────────────────────────────────────────
        // Validation
        // ────────────────────────────────────────────────────────────────────
        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(txtFullName.Text))
            {
                MessageBox.Show("Full Name is required.", "Validation",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtFullName.Focus(); return false;
            }
            if (cmbGender.SelectedIndex == -1)
            {
                MessageBox.Show("Please select a Gender.", "Validation",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbGender.Focus(); return false;
            }
            if (cmbAcademicYear.SelectedIndex == -1)
            {
                MessageBox.Show("Please select an Academic Year.", "Validation",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbAcademicYear.Focus(); return false;
            }
            return true;
        }

        // ────────────────────────────────────────────────────────────────────
        // Button events
        // ────────────────────────────────────────────────────────────────────
        private void btnAdd_Click(object sender, EventArgs e)
        {
            ClearInputFields();
            SetEditMode(true);
            currentStudentId = 0;
            txtFullName.Focus();
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (dgvStudents.SelectedRows.Count == 0) return;
            LoadSelectedStudentIntoForm();
            SetEditMode(true);
            txtFullName.Focus();
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvStudents.SelectedRows.Count == 0) return;

            int id = Convert.ToInt32(dgvStudents.SelectedRows[0].Cells["StudentID"].Value);
            string name = dgvStudents.SelectedRows[0].Cells["FullName"].Value?.ToString() ?? "";

            int enrollCount = Convert.ToInt32(DbHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM Enrollments WHERE StudentID = @id",
                new[] { new SqlParameter("@id", id) }));

            if (enrollCount > 0)
            {
                MessageBox.Show(
                    $"Cannot delete \"{name}\".\n" +
                    "This student has existing enrollment records.\n" +
                    "Please remove their enrollments first.",
                    "Delete Blocked", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"Are you sure you want to delete \"{name}\"?",
                    "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                != DialogResult.Yes) return;

            try
            {
                DbHelper.ExecuteNonQuery(
                    "DELETE FROM Students WHERE StudentID = @id",
                    new[] { new SqlParameter("@id", id) });
                LoadStudents();
                MessageBox.Show("Student deleted successfully.", "Success",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error deleting student: " + ex.Message,
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (!ValidateInput()) return;
            try
            {
                string query;
                SqlParameter[] param;

                if (currentStudentId == 0)
                {
                    query = @"INSERT INTO Students
                          (FullName, DateOfBirth, Gender, Class, AcademicYear, ContactInfo, Address)
                      VALUES
                          (@FullName, @DateOfBirth, @Gender, @Class, @AcademicYear, @ContactInfo, @Address)";
                    param = new[]
                    {
                new SqlParameter("@FullName",      txtFullName.Text.Trim()),
                new SqlParameter("@DateOfBirth",   dtpDateOfBirth.Value.Date),
                new SqlParameter("@Gender",        cmbGender.Text),
                new SqlParameter("@Class",         txtClass.Text.Trim()),
                new SqlParameter("@AcademicYear",  cmbAcademicYear.Text),
                new SqlParameter("@ContactInfo",   txtContact.Text.Trim()),
                new SqlParameter("@Address",       txtAddress.Text.Trim())
            };
                }
                else
                {
                    query = @"UPDATE Students SET
                          FullName     = @FullName,
                          DateOfBirth  = @DateOfBirth,
                          Gender       = @Gender,
                          Class        = @Class,
                          AcademicYear = @AcademicYear,
                          ContactInfo  = @ContactInfo,
                          Address      = @Address
                      WHERE StudentID = @StudentID";
                    param = new[]
                    {
                new SqlParameter("@FullName",      txtFullName.Text.Trim()),
                new SqlParameter("@DateOfBirth",   dtpDateOfBirth.Value.Date),
                new SqlParameter("@Gender",        cmbGender.Text),
                new SqlParameter("@Class",         txtClass.Text.Trim()),
                new SqlParameter("@AcademicYear",  cmbAcademicYear.Text),
                new SqlParameter("@ContactInfo",   txtContact.Text.Trim()),
                new SqlParameter("@Address",       txtAddress.Text.Trim()),
                new SqlParameter("@StudentID",     currentStudentId)
            };
                }

                DbHelper.ExecuteNonQuery(query, param);
                LoadStudents();
                SetEditMode(false);
                MessageBox.Show("Student saved successfully.", "Success",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving student: " + ex.Message,
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e) => SetEditMode(false);
        private void btnRefresh_Click(object sender, EventArgs e) => LoadStudents();
        private void btnPrint_Click(object sender, EventArgs e)
        {
            if (!GridPrintHelper.HasPrintableContent(dgvStudents))
            {
                MessageBox.Show("There are no student records to print.",
                    "Print", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                new GridPrintHelper("Student Report", dgvStudents).ShowPreview();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error preparing print preview: " + ex.Message,
                    "Print Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ────────────────────────────────────────────────────────────────────
        // Grid events
        // ────────────────────────────────────────────────────────────────────
        private void dgvStudents_SelectionChanged(object sender, EventArgs e)
        {
            bool has = dgvStudents.SelectedRows.Count > 0;
            btnEdit.Enabled = has && !isEditMode;
            btnDelete.Enabled = has && !isEditMode && UserRole == "Admin"; // ← visible always, enabled only for Admin
            btnPrint.Enabled = GridPrintHelper.HasPrintableContent(dgvStudents);
        }

        private void dgvStudents_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;

            string colName = dgvStudents.Columns[e.ColumnIndex].Name;

            // ✅ Format date safely — skip null values
            if (colName == "DateOfBirth")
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
                return;
            }

            // ✅ Status column color
            if (colName == "Status")
            {
                string val = e.Value?.ToString();
                if (val == "Enrolled")
                {
                    e.CellStyle.BackColor = Color.LightGreen;
                    e.CellStyle.ForeColor = Color.DarkGreen;
                    e.CellStyle.Font = new Font(dgvStudents.Font, FontStyle.Bold);
                }
                else
                {
                    e.CellStyle.BackColor = Color.LightYellow;
                    e.CellStyle.ForeColor = Color.DarkOrange;
                    e.CellStyle.Font = new Font(dgvStudents.Font, FontStyle.Bold);
                }
            }
        }

        private void dgvStudents_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            // Suppress the noisy default error dialog for all grid errors
            e.ThrowException = false;
            if (!(e.Exception is FormatException))
                System.Diagnostics.Debug.WriteLine(
                    $"[dgvStudents DataError] row={e.RowIndex} col={e.ColumnIndex}: {e.Exception?.Message}");
        }

        private void dgvStudents_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (dgvStudents.Columns[e.ColumnIndex].Name != "Enroll") return;

            var row = dgvStudents.Rows[e.RowIndex];
            int studentId = Convert.ToInt32(row.Cells["StudentID"].Value);
            string name = row.Cells["FullName"].Value?.ToString() ?? "this student";
            string status = row.Cells["Status"].Value?.ToString() ?? "";

            if (status == "Enrolled")
            {
                MessageBox.Show(
                    $"✔  \"{name}\" is already enrolled.\n\n" +
                    "To manage or add more subjects, please use the Enrollments section.",
                    "Already Enrolled",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            var mainForm = this.FindForm() as MainForm;
            if (mainForm != null)
                mainForm.NavigateToEnrollment(studentId);
            else
                MessageBox.Show("Cannot find the main window. Please try again.",
                                "Navigation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
