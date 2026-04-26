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

namespace SchoolManagementSystem.Forms
{
    public partial class SignUpForm : Form
    {
        // Add a public property to expose the username
        public string RegisteredUsername { get; private set; } = "";
        public SignUpForm()
        {
            InitializeComponent();
            // Populate role combo (optional - can do in designer)
            cmbRole.Items.Add("Teacher");
            cmbRole.Items.Add("Admin");
            cmbRole.SelectedIndex = 0; // default to Teacher
            this.AcceptButton = btnSignUp;  // ✅ Enter key anywhere on the form triggers Sign Up
        }

        private void btnSignUp_Click(object sender, EventArgs e)
        {
            // Step 1: Basic validation
            if (string.IsNullOrWhiteSpace(txtUsername.Text))
            {
                MessageBox.Show("Username is required.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtUsername.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                MessageBox.Show("Password is required.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPassword.Focus();
                return;
            }

            if (txtPassword.Text != txtConfirmPassword.Text)
            {
                MessageBox.Show("Passwords do not match.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtConfirmPassword.Focus();
                return;
            }

            if (cmbRole.SelectedItem == null)
            {
                MessageBox.Show("Please select a role.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
           

            // Step 2: Check if username already exists
            string checkQuery = "SELECT COUNT(*) FROM Users WHERE Username = @username";
            var checkParams = new SqlParameter[] { new SqlParameter("@username", txtUsername.Text.Trim()) };

            int count = Convert.ToInt32(DataAccess.DbHelper.ExecuteScalar(checkQuery, checkParams));

            if (count > 0)
            {
                MessageBox.Show("Username already exists. Please choose another.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtUsername.Focus();
                return;
            }

            // Step 3: Insert new user
            string insertQuery = @"
            INSERT INTO Users (Username, Password, Role, IsActive)
            VALUES (@username, @password, @role, 1)";

            var parameters = new SqlParameter[]
            {
            new SqlParameter("@username", txtUsername.Text.Trim()),
            new SqlParameter("@password", txtPassword.Text.Trim()),   // plain text – learning only!
            new SqlParameter("@role", cmbRole.SelectedItem.ToString())
            };

            try
            {
                int rowsAffected = DataAccess.DbHelper.ExecuteNonQuery(insertQuery, parameters);

                if (rowsAffected > 0)
                {
                    RegisteredUsername = txtUsername.Text.Trim();   // save it here
                    MessageBox.Show("Registration successful! You can now log in.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // Optional: auto-login or just go back
                    this.DialogResult = DialogResult.OK;   // can be used by caller
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error during registration: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Close();   // or show LoginForm again
        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {

        }
    }
 
}
