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
        private static readonly string[] _years =
    { "2024-2025", "2025-2026", "2026-2027", "2027-2028" };

        private bool isEditMode = false;
        private int currentSubjectId = 0;
        public ucSubjects()
        {
            InitializeComponent();
            
        }
        private void ucSubjects_Load(object sender, EventArgs e)
        {

            dgvSubjects.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            grpInput.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;

            cmbAcademicYear.Items.Clear();
            cmbAcademicYear.Items.AddRange(_years);
            cmbAcademicYear.DropDownStyle = ComboBoxStyle.DropDownList;

            btnDelete.Visible = true;
            btnDelete.Enabled = UserRole == "Admin";

            SetEditMode(false);
            LoadSubjects();
        }

        private void LoadSubjects()
        {
            try
            {
                string query = @"
            SELECT SubjectID, SubjectName, AcademicYear, Description
            FROM   Subjects
            ORDER  BY AcademicYear DESC, SubjectName";

                DataTable dt = DbHelper.ExecuteQuery(query);

                dgvSubjects.DataSource = null;
                dgvSubjects.Columns.Clear();
                dgvSubjects.AutoGenerateColumns = true;
                dgvSubjects.DataSource = dt;

                dgvSubjects.Columns["SubjectID"].HeaderText = "ID";
                dgvSubjects.Columns["SubjectName"].HeaderText = "Subject Name";
                dgvSubjects.Columns["AcademicYear"].HeaderText = "Acad. Year";
                dgvSubjects.Columns["Description"].HeaderText = "Description";

                dgvSubjects.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                dgvSubjects.Columns["SubjectID"].FillWeight = 50; dgvSubjects.Columns["SubjectID"].MinimumWidth = 45;
                dgvSubjects.Columns["SubjectName"].FillWeight = 200; dgvSubjects.Columns["SubjectName"].MinimumWidth = 120;
                dgvSubjects.Columns["AcademicYear"].FillWeight = 100; dgvSubjects.Columns["AcademicYear"].MinimumWidth = 90;
                dgvSubjects.Columns["Description"].FillWeight = 380; dgvSubjects.Columns["Description"].MinimumWidth = 150;

                dgvSubjects.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                dgvSubjects.MultiSelect = false;
                dgvSubjects.ReadOnly = true;
                dgvSubjects.RowHeadersVisible = false;
                dgvSubjects.AllowUserToAddRows = false;
                dgvSubjects.ScrollBars = ScrollBars.Both;
                dgvSubjects.BorderStyle = BorderStyle.None;
                dgvSubjects.RowTemplate.Height = 32;

                dgvSubjects.EnableHeadersVisualStyles = false;
                dgvSubjects.ColumnHeadersHeight = 36;
                dgvSubjects.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
                dgvSubjects.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(52, 73, 94);
                dgvSubjects.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
                dgvSubjects.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

                dgvSubjects.RowsDefaultCellStyle.BackColor = Color.White;
                dgvSubjects.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(235, 245, 255);
                dgvSubjects.DefaultCellStyle.SelectionBackColor = Color.FromArgb(41, 128, 185);
                dgvSubjects.DefaultCellStyle.SelectionForeColor = Color.White;
                dgvSubjects.GridColor = Color.FromArgb(210, 210, 210);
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

            grpInput.Visible = true;    // ✅ ALWAYS visible — never hide it
            grpInput.Enabled = enable;  // just grey out fields when not editing

            btnSave.Visible = enable;
            btnCancel.Visible = enable;

            btnAdd.Enabled = !enable;
            btnEdit.Enabled = !enable && dgvSubjects.SelectedRows.Count > 0;
            btnDelete.Enabled = !enable && dgvSubjects.SelectedRows.Count > 0
                                && UserRole == "Admin";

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
            cmbAcademicYear.SelectedIndex = -1;
        }
        //validate
        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(txtSubjectName.Text))
            {
                MessageBox.Show("Subject Name is required.", "Validation",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtSubjectName.Focus(); return false;
            }
            if (cmbAcademicYear.SelectedIndex == -1)
            {
                MessageBox.Show("Please select an Academic Year.", "Validation",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbAcademicYear.Focus(); return false;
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
            cmbAcademicYear.Text = row.Cells["AcademicYear"].Value?.ToString() ?? "";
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

                if (currentSubjectId == 0)
                {
                    query = @"INSERT INTO Subjects (SubjectName, AcademicYear, Description)
                      VALUES (@Name, @Year, @Desc)";
                    param = new[]
                    {
                new SqlParameter("@Name", txtSubjectName.Text.Trim()),
                new SqlParameter("@Year", cmbAcademicYear.Text),
                new SqlParameter("@Desc", txtDescription.Text.Trim())
            };
                }
                else
                {
                    query = @"UPDATE Subjects
                      SET SubjectName = @Name, AcademicYear = @Year, Description = @Desc
                      WHERE SubjectID = @ID";
                    param = new[]
                    {
                new SqlParameter("@Name", txtSubjectName.Text.Trim()),
                new SqlParameter("@Year", cmbAcademicYear.Text),
                new SqlParameter("@Desc", txtDescription.Text.Trim()),
                new SqlParameter("@ID",   currentSubjectId)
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
