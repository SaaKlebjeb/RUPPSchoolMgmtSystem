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
    public partial class ucSubjects : UserControl
    {
        public string UserRole { get; set; } = "";

        private bool isEditMode = false;
        private int currentSubjectId = 0;
        public ucSubjects()
        {
            InitializeComponent();
            LoadSubjects();
        }
        private void ucSubjects_Load(object sender, EventArgs e)
        {

            // Role restriction - same pattern as ucStudents
            if (UserRole != "Admin")
            {
                btnDelete.Visible = false;
                btnDelete.Enabled = false;
            }

            SetEditMode(false);
        }

        private void LoadSubjects()
        {
            try
            {
                string query = "SELECT SubjectID, SubjectName, Description FROM Subjects ORDER BY SubjectName";
                DataTable dt = DbHelper.ExecuteQuery(query);
                dgvSubjects.DataSource = dt;

                dgvSubjects.Columns["SubjectID"].Visible = true;
                dgvSubjects.Columns["SubjectName"].HeaderText = "Subject Name";
                dgvSubjects.Columns["Description"].HeaderText = "Description";
                // ✅ REPLACE with this
                dgvSubjects.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                dgvSubjects.Columns["SubjectID"].FillWeight = 60;
                dgvSubjects.Columns["SubjectName"].FillWeight = 150;
                dgvSubjects.Columns["Description"].FillWeight = 290;
                dgvSubjects.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                dgvSubjects.MultiSelect = false;
                dgvSubjects.ReadOnly = true;
                dgvSubjects.RowHeadersVisible = false;
                dgvSubjects.AllowUserToAddRows = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading subjects: " + ex.Message,
                                "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ────────────────────────────────────────────────
        // Edit mode control - same pattern as ucStudents
        // ────────────────────────────────────────────────
        private void SetEditMode(bool enable)
        {
            isEditMode = enable;

            // Enable/disable input fields (assume they are inside a GroupBox called grpInput)
            grpInput.Enabled = enable;
            grpInput.Visible = enable; // optional - hide when not editing

            btnSave.Visible = enable;
            btnCancel.Visible = enable;

            btnAdd.Enabled = !enable;
            btnEdit.Enabled = !enable && dgvSubjects.SelectedRows.Count > 0;
            btnDelete.Enabled = !enable && dgvSubjects.SelectedRows.Count > 0;

            if (!enable)
            {
                ClearFields();
                currentSubjectId = 0;
            }
        }

        private void ClearFields()
        {

            txtSubjectName.Clear();
            txtDescription.Clear();
        }
        //validate
        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(txtSubjectName.Text))
            {
                MessageBox.Show("Subject Name is required.", "Validation",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtSubjectName.Focus();
                return false;
            }

            return true;
        }
        private void btnAdd_Click(object sender, EventArgs e)
        {
            ClearFields();
            SetEditMode(true);
            currentSubjectId = 0; // new record
            txtSubjectName.Focus();
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (dgvSubjects.SelectedRows.Count == 0) return;

            var row = dgvSubjects.SelectedRows[0];
            currentSubjectId = Convert.ToInt32(row.Cells["SubjectID"].Value);

          
            txtSubjectName.Text = row.Cells["SubjectName"].Value?.ToString() ?? "";
            txtDescription.Text = row.Cells["Description"].Value?.ToString() ?? "";

            SetEditMode(true);
            txtSubjectName.Focus();
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvSubjects.SelectedRows.Count == 0) return;

            int subjectId = Convert.ToInt32(dgvSubjects.SelectedRows[0].Cells["SubjectID"].Value);
            string subjectName = dgvSubjects.SelectedRows[0].Cells["SubjectName"].Value?.ToString() ?? "";

            // ✅ First parameter for the CHECK query
            string check = "SELECT COUNT(*) FROM Enrollments WHERE SubjectID = @id";
            var checkParam = new[] { new SqlParameter("@id", subjectId) };
            int count = Convert.ToInt32(DbHelper.ExecuteScalar(check, checkParam));

            if (count > 0)
            {
                MessageBox.Show($"Cannot delete \"{subjectName}\".\n" +
                                "This subject is currently enrolled by some students.\n" +
                                "Please remove related enrollments first.",
                                "Delete Blocked", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"Delete subject \"{subjectName}\"?", "Confirm Delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                string query = "DELETE FROM Subjects WHERE SubjectID = @id";
                // ✅ NEW separate parameter for the DELETE query
                var deleteParam = new[] { new SqlParameter("@id", subjectId) };
                DbHelper.ExecuteNonQuery(query, deleteParam);
                LoadSubjects();
                MessageBox.Show("Subject deleted successfully.", "Success");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error deleting subject: " + ex.Message, "Error");
            }
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            LoadSubjects();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            SetEditMode(false);
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (!ValidateInput()) return;

            try
            {
                string query;
                SqlParameter[] param;

                if (currentSubjectId == 0) // INSERT
                {
                    query = @"
                        INSERT INTO Subjects (SubjectName, Description)
                        VALUES (@Name, @Desc)";
                    param = new[]
                    {
                        new SqlParameter("@Name", txtSubjectName.Text.Trim()),
                        new SqlParameter("@Desc", txtDescription.Text.Trim())
                    };
                }
                else // UPDATE
                {
                    query = @"
                        UPDATE Subjects 
                        SET SubjectName = @Name, Description = @Desc
                        WHERE SubjectID = @ID";
                    param = new[]
                    {
                        new SqlParameter("@Name", txtSubjectName.Text.Trim()),
                        new SqlParameter("@Desc", txtDescription.Text.Trim()),
                        new SqlParameter("@ID", currentSubjectId)
                    };
                }

                DbHelper.ExecuteNonQuery(query, param);
                LoadSubjects();
                SetEditMode(false);
                MessageBox.Show("Subject saved successfully.", "Success");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving subject: " + ex.Message, "Error");
            }
        }

        private void dgvSubjects_SelectionChanged(object sender, EventArgs e)
        {
            btnEdit.Enabled = dgvSubjects.SelectedRows.Count > 0 && !isEditMode;
            btnDelete.Enabled = dgvSubjects.SelectedRows.Count > 0 && !isEditMode;

            // ✅ NEW: if already in edit mode, switch info to selected row
            if (isEditMode && dgvSubjects.SelectedRows.Count > 0)
            {
                var row = dgvSubjects.SelectedRows[0];
                currentSubjectId = Convert.ToInt32(row.Cells["SubjectID"].Value);
                txtSubjectName.Text = row.Cells["SubjectName"].Value?.ToString() ?? "";
                txtDescription.Text = row.Cells["Description"].Value?.ToString() ?? "";
            }
        }
    }
}
