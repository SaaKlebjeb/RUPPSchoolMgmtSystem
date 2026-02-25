using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using System.Data.SqlClient;
using SchoolManagementSystem.DataAccess;

namespace SchoolManagementSystem.Forms
{
    public partial class LoginForm : Form
    {
        public int LoggedInUserId { get; private set; }
        public string LoggedInUserRole { get; private set; }

        public LoginForm()
        {
            InitializeComponent();
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUsername.Text) ||
                string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                lblMessage.Text = "Please enter username and password.";
                lblMessage.ForeColor = Color.Red;
                return;
            }

            string query = @"
                SELECT UserID, Role 
                FROM Users 
                WHERE Username = @user 
                  AND Password = @pass 
                  AND IsActive = 1";

            SqlParameter[] param = new SqlParameter[]
            {
                new SqlParameter("@user", txtUsername.Text.Trim()),
                new SqlParameter("@pass", txtPassword.Text.Trim())
            };

            try
            {
                DataTable dt = DbHelper.ExecuteQuery(query, param);

                if (dt.Rows.Count == 1)
                {
                    LoggedInUserId = Convert.ToInt32(dt.Rows[0]["UserID"]);
                    LoggedInUserRole = dt.Rows[0]["Role"].ToString();

                    this.DialogResult = DialogResult.OK;
                    this.Close();   // Close login cleanly
                }
                else
                {
                    lblMessage.Text = "Invalid username or password.";
                    lblMessage.ForeColor = Color.Red;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database error: " + ex.Message,
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            using (var register = new SignUpForm())
            {
                register.ShowDialog();
            }
        }
    }
}      