using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;
using SchoolManagementSystem.DataAccess;

namespace SchoolManagementSystem.UserControls
{
    public partial class ucStudents : UserControl
    {
        private bool isEditMode = false;
        private int currentStudentId = 0;
        public string UserRole { get; set; } = "";

        public ucStudents()
        {
            InitializeComponent();
            LoadStudents();
        }

        private void ucStudents_Load(object sender, EventArgs e)
        {
            SetupControls();
            //LoadStudents();
            // Restrict delete for non-admins
            if (UserRole != "admin")
            {
                btnDelete.Visible = false;
                btnDelete.Enabled = false;
            }
        }

        private void SetupControls()
        {
            // Populate Gender
            cmbGender.Items.AddRange(new string[] { "Male", "Female", "Other" });
            cmbGender.DropDownStyle = ComboBoxStyle.DropDownList;
            //
            dgvStudents.AutoGenerateColumns = true;
            dgvStudents.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvStudents.MultiSelect = false;
            dgvStudents.ReadOnly = true;
            dgvStudents.RowHeadersVisible = false;
            dgvStudents.AllowUserToAddRows = false;
            // Add Enroll button column
            var enrollColumn = new DataGridViewButtonColumn
            {
                Name = "Enroll",
                HeaderText = "Enroll",
                Text = "Enroll",
                UseColumnTextForButtonValue = true,
                Width = 80
            };
            dgvStudents.Columns.Add(enrollColumn);

            SetEditMode(false);
        }

        private void LoadStudents()
        {
            try
            {
                string query = @"
                    SELECT 
                        StudentID, 
                        FullName, 
                        Gender,
                        Class, 
                        DateOfBirth, 
                        Address, 
                        ContactInfo 
                    FROM Students 
                    ORDER BY FullName";

                DataTable dt = DbHelper.ExecuteQuery(query);

                dgvStudents.DataSource = dt;

                // Customize
                //if (dgvStudents.Columns["StudentID"] != null)
                //{
                //    dgvStudents.Columns["StudentID"].Visible = false;
                //}

                //dgvStudents.Columns["Name"].HeaderText = "Name";
                //dgvStudents.Columns["Class"].HeaderText = "Class";
                //dgvStudents.Columns["DateOfBirth"].HeaderText = "Date of Birth";
                //dgvStudents.Columns["Gender"].HeaderText = "Gender";
                //dgvStudents.Columns["Address"].HeaderText = "Address";
                //dgvStudents.Columns["ContactInfo"].HeaderText = "Contact Info";

                dgvStudents.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading students: " + ex.Message);
            }
        }

        private void SetEditMode(bool enable)
        {
            isEditMode = enable;
            grpInput.Enabled = enable;
            grpInput.Visible = enable; // optional
            btnSave.Visible = enable;
            btnCancel.Visible = enable;

            btnAdd.Enabled = !enable;
            btnEdit.Enabled = !enable && dgvStudents.SelectedRows.Count > 0;
            btnDelete.Enabled = !enable && dgvStudents.SelectedRows.Count > 0;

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
            txtClass.Clear();
            txtContact.Clear();
            txtAddress.Clear();
        }

        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(txtFullName.Text))
            {
                MessageBox.Show("Full Name is required.");
                return false;
            }
            if (cmbGender.SelectedIndex == -1)
            {
                MessageBox.Show("Please select Gender.");
                return false;
            }
            return true;
        }

        // Button events
        private void btnAdd_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Add button clicked!");   // ← test line
            ClearInputFields();
            SetEditMode(true);
            currentStudentId = 0;
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (dgvStudents.SelectedRows.Count == 0) return;

            var row = dgvStudents.SelectedRows[0];
            currentStudentId = Convert.ToInt32(row.Cells["StudentID"].Value);

            txtFullName.Text = row.Cells["FullName"].Value?.ToString() ?? "";
            dtpDateOfBirth.Value = row.Cells["DateOfBirth"].Value is DBNull
                ? DateTime.Today
                : Convert.ToDateTime(row.Cells["DateOfBirth"].Value);
            cmbGender.Text = row.Cells["Gender"].Value?.ToString() ?? "";
            txtClass.Text = row.Cells["Class"].Value?.ToString() ?? "";
            txtContact.Text = row.Cells["ContactInfo"].Value?.ToString() ?? "";
            txtAddress.Text = row.Cells["Address"].Value?.ToString() ?? "";

            SetEditMode(true);
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvStudents.SelectedRows.Count == 0) return;

            if (MessageBox.Show("Delete this student?", "Confirm",
                MessageBoxButtons.YesNo) != DialogResult.Yes)
                return;

            int id = Convert.ToInt32(
                dgvStudents.SelectedRows[0].Cells["StudentID"].Value);

            // 🔎 Step 1: Check if student has enrollments
            string checkQuery = "SELECT COUNT(*) FROM Enrollments WHERE StudentID = @id";
            var param = new[] { new SqlParameter("@id", id) };

            int enrollmentCount = Convert.ToInt32(
                DbHelper.ExecuteScalar(checkQuery, param));

            if (enrollmentCount > 0)
            {
                MessageBox.Show(
                    "Cannot delete this student because they have enrollment records.",
                    "Delete Blocked",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            // 🗑 Step 2: Delete if safe
            string deleteQuery = "DELETE FROM Students WHERE StudentID = @id";
            DbHelper.ExecuteNonQuery(deleteQuery, param);

            LoadStudents();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (!ValidateInput()) return;

            string query;
            SqlParameter[] param;

            if (currentStudentId == 0) // Add new
            {
                query = @"
                    INSERT INTO Students 
                    (FullName, DateOfBirth, Gender, Class, ContactInfo, Address)
                    VALUES 
                    (@FullName, @DateOfBirth, @Gender, @Class, @ContactInfo, @Address)";
                param = new[]
                {
                    new SqlParameter("@FullName", txtFullName.Text.Trim()),
                    new SqlParameter("@DateOfBirth", dtpDateOfBirth.Value),
                    new SqlParameter("@Gender", cmbGender.Text),
                    new SqlParameter("@Class", txtClass.Text.Trim()),
                    new SqlParameter("@ContactInfo", txtContact.Text.Trim()),
                    new SqlParameter("@Address", txtAddress.Text.Trim())
                };
            }
            else // Update
            {
                query = @"
                    UPDATE Students SET 
                        FullName = @FullName,
                        DateOfBirth = @DateOfBirth,
                        Gender = @Gender,
                        Class = @Class,
                        ContactInfo = @ContactInfo,
                        Address = @Address
                    WHERE StudentID = @StudentID";
                param = new[]
                {
                    new SqlParameter("@FullName", txtFullName.Text.Trim()),
                    new SqlParameter("@DateOfBirth", dtpDateOfBirth.Value),
                    new SqlParameter("@Gender", cmbGender.Text),
                    new SqlParameter("@Class", txtClass.Text.Trim()),
                    new SqlParameter("@ContactInfo", txtContact.Text.Trim()),
                    new SqlParameter("@Address", txtAddress.Text.Trim()),
                    new SqlParameter("@StudentID", currentStudentId)
                };
            }

            DbHelper.ExecuteNonQuery(query, param);
            LoadStudents();
            SetEditMode(false);
            MessageBox.Show("Saved!");
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            SetEditMode(false);
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            LoadStudents();
        }

        private void dgvStudents_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (dgvStudents.Columns[e.ColumnIndex].Name == "Enroll")
            {
                int id = Convert.ToInt32(dgvStudents.Rows[e.RowIndex].Cells["StudentID"].Value);
                MessageBox.Show("Enroll student ID: " + id);
                // → Add code here later to switch to Enrollment control
            }
        }

        private void dgvStudents_SelectionChanged(object sender, EventArgs e)
        {

            if (!isEditMode)
            {
                btnEdit.Enabled = dgvStudents.SelectedRows.Count > 0;
                btnDelete.Enabled = dgvStudents.SelectedRows.Count > 0;
            }
        }

        private void ucStudents_Load_1(object sender, EventArgs e)
        {

        }
    }
}