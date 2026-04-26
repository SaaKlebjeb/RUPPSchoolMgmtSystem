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

        private bool _passwordVisible = false;
        private Button _btnTogglePass;

        public LoginForm()
        {
            InitializeComponent();
            SetupPasswordField();
            this.AcceptButton = btnLogin;   // ✅ Enter key anywhere on the form triggers Login
        }

        // ────────────────────────────────────────────────────────────────────
        // Setup — mask password + inject eye toggle button
        // ────────────────────────────────────────────────────────────────────
        private void SetupPasswordField()
        {
            // Mask the password
            txtPassword.PasswordChar = '●';
            txtPassword.UseSystemPasswordChar = false;

            // ── Eye toggle button — sits inside the password TextBox ────────
            _btnTogglePass = new Button
            {
                Text = "👁",
                Font = new Font("Segoe UI", 9f),
                Size = new Size(28, txtPassword.Height - 2),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.Gray,
                TabStop = false,          // don't steal Tab focus from the form
            };
            _btnTogglePass.FlatAppearance.BorderSize = 0;
            _btnTogglePass.FlatAppearance.MouseOverBackColor = Color.FromArgb(230, 230, 230);
            _btnTogglePass.Click += BtnTogglePass_Click;

            // Position it on the right edge of the TextBox
            PositionEyeButton();

            // Re-position if the form or TextBox moves/resizes
            txtPassword.LocationChanged += (s, e) => PositionEyeButton();
            txtPassword.SizeChanged += (s, e) => PositionEyeButton();

            // Add to the same parent as txtPassword (usually the Form itself or a Panel)
            txtPassword.Parent.Controls.Add(_btnTogglePass);
            _btnTogglePass.BringToFront();
            // ── Style the error label ──────────────────────────────────────────
            lblMessage.Text = "";
            lblMessage.Visible = false;
            lblMessage.AutoSize = false;
            lblMessage.TextAlign = ContentAlignment.MiddleLeft;
            lblMessage.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblMessage.ForeColor = Color.White;
            lblMessage.BackColor = Color.FromArgb(192, 0, 0);   // dark red bg
            lblMessage.Padding = new Padding(8, 0, 0, 0);
            lblMessage.Height = 30;
            // Match width and X to the password TextBox
            lblMessage.Width = txtPassword.Width;
            lblMessage.Left = txtPassword.Left;
            // Position it just below the password TextBox
            lblMessage.Top = txtPassword.Bottom + 6;
            // Push the login button below the message
            btnLogin.Top = lblMessage.Bottom + 8;
        }

        private void PositionEyeButton()
        {
            // Place it flush against the right inner edge of the TextBox
            _btnTogglePass.Location = new Point(
                txtPassword.Right - _btnTogglePass.Width - 2,
                txtPassword.Top + 1
            );
        }

        private void BtnTogglePass_Click(object sender, EventArgs e)
        {
            _passwordVisible = !_passwordVisible;

            txtPassword.PasswordChar = _passwordVisible ? '\0' : '●';
            _btnTogglePass.Text = _passwordVisible ? "🙈" : "👁";
            _btnTogglePass.ForeColor = _passwordVisible ? Color.FromArgb(41, 128, 185)
                                                               : Color.Gray;

            // Keep cursor at end of text after toggle
            txtPassword.SelectionStart = txtPassword.Text.Length;
            txtPassword.SelectionLength = 0;
            txtPassword.Focus();
        }

        // ────────────────────────────────────────────────────────────────────
        // Login
        // ────────────────────────────────────────────────────────────────────
        private void btnLogin_Click(object sender, EventArgs e)
        {
            HideMessage();   // ✅ clear any previous error first
            lblMessage.Text = "";
           

            if (string.IsNullOrWhiteSpace(txtUsername.Text) ||
                string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                ShowMessage("Please enter username and password.", Color.Red);
                return;
            }

            // Disable button while querying to prevent double-clicks
            btnLogin.Enabled = false;
            btnLogin.Text = "Logging in…";

            string query = @"
                SELECT UserID, Role 
                FROM Users 
                WHERE Username = @user 
                  AND Password = @pass 
                  AND IsActive = 1";

            SqlParameter[] param =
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
                    this.Close();
                }
                else
                {
                    ShowMessage("❌  Invalid username or password.", Color.Red);
                    txtPassword.Clear();
                    txtPassword.Focus();

                    // Brief shake animation to signal wrong credentials
                    ShakeForm();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database error: " + ex.Message,
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnLogin.Enabled = true;
                btnLogin.Text = "Login";
            }
        }

        // ────────────────────────────────────────────────────────────────────
        // Helpers
        // ────────────────────────────────────────────────────────────────────
        private void ShowMessage(string msg, Color color)
        {
            lblMessage.Text = "  ❌  " + msg.Replace("❌", "").TrimStart();
            lblMessage.Visible = true;
            btnLogin.Top = lblMessage.Bottom + 8;   // button moves down
        }
        private void HideMessage()
        {
            lblMessage.Visible = false;
            btnLogin.Top = lblMessage.Top;           // button slides back up
        }

        /// <summary>Horizontal shake — visual cue for wrong password.</summary>
        private async void ShakeForm()
        {
            int originX = this.Left;
            int shake = 8;
            int steps = 6;

            for (int i = 0; i < steps; i++)
            {
                this.Left = originX + (i % 2 == 0 ? shake : -shake);
                await System.Threading.Tasks.Task.Delay(40);
            }
            this.Left = originX;
        }

        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            using (var register = new SignUpForm())
                register.ShowDialog();
        }
    }
}