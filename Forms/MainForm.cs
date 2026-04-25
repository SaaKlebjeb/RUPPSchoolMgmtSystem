using System;
using System.Drawing;
using System.Windows.Forms;
using SchoolManagementSystem.UserControls;

namespace SchoolManagementSystem.Forms
{
    public partial class MainForm : Form
    {
        
        public int CurrentUserId { get; private set; }
        public string CurrentUserRole { get; private set; }

        private UserControl currentControl = null;

        public MainForm(int userId, string role)
        {
            InitializeComponent();
            CurrentUserId = userId;
            CurrentUserRole = role;
        }

        // ════════════════════════════════════════════════
        // FORM LOAD
        // ════════════════════════════════════════════════
        private void MainForm_Load(object sender, EventArgs e)
        {
            pnlContent.Dock = DockStyle.Fill;
            lblWelcome.Text = $"Welcome, {CurrentUserRole}!";
            LoadDashboardSection(); // default section on open
        }

        // ════════════════════════════════════════════════
        // SECTION LOADERS — each creates ONE instance with role set
        // ════════════════════════════════════════════════
        private void LoadDashboardSection()
        {
            var uc = new ucDashboard();
            // ucDashboard can also receive role if needed:
            // uc.UserRole = CurrentUserRole;
            ShowControl(uc);
            HighlightButton(btnDashboard);
        }

        private void LoadStudentsSection()
        {
            var uc = new ucStudents();
            uc.UserRole = CurrentUserRole; // ✅ role passed to ONE instance
            ShowControl(uc);
            HighlightButton(btnStudents);
        }

        private void LoadSubjectsSection()
        {
            var uc = new ucSubjects();
            uc.UserRole = CurrentUserRole; // ✅ role passed
            ShowControl(uc);
            HighlightButton(btnSubjects);
        }

        private void LoadEnrollmentSection()
        {
            var uc = new ucEnrollment();
            uc.UserRole = CurrentUserRole; // ✅ role passed — Remove button visibility depends on this
            ShowControl(uc);
            HighlightButton(btnEnrollment);
        }

        private void LoadEvaluationSection()
        {
            var uc = new ucEvaluation();
            uc.UserRole = CurrentUserRole; // uncomment if ucEvaluation has UserRole
            ShowControl(uc);
            HighlightButton(btnEvaluation);
        }

        private void LoadScoreSection()
        {
            var uc = new ucScore();
            uc.UserRole = CurrentUserRole; // uncomment if ucEvaluation has UserRole
            ShowControl(uc);
            HighlightButton(btnScore);
        }

        // ════════════════════════════════════════════════
        // SHOW CONTROL — single method, handles cleanup
        // ════════════════════════════════════════════════
        private void ShowControl(UserControl uc)
        {
            // Dispose previous control to free memory
            if(currentControl != null)
            {
                pnlContent.Controls.Remove(currentControl);
                currentControl.Dispose();
            }

            uc.Dock = DockStyle.Fill; // ✅ always fills pnlContent
            pnlContent.Controls.Add(uc);
            uc.BringToFront();
            currentControl = uc;
        }

        // ════════════════════════════════════════════════
        // BUTTON CLICKS — each calls its loader
        // ════════════════════════════════════════════════
        private void btnDashboard_Click(object sender, EventArgs e)
        {
            LoadDashboardSection();
        }

        private void btnStudents_Click(object sender, EventArgs e)
        {
            LoadStudentsSection();
        }

        private void btnSubjects_Click(object sender, EventArgs e)
        {
            LoadSubjectsSection();
        }

        private void btnEnrollment_Click(object sender, EventArgs e)
        {
            LoadEnrollmentSection();
        }

        private void btnEvaluation_Click(object sender, EventArgs e)
        {
            LoadEvaluationSection();
        }

        // ════════════════════════════════════════════════
        // NAVIGATE TO ENROLLMENT (called from ucStudents)
        // Pre-selects a student in the Enrollment panel
        // ════════════════════════════════════════════════
        public void NavigateToEnrollment(int studentId = -1)
        {
            // ✅ Always create a fresh instance — never reuse a potentially
            // disposed control. ShowControl handles disposal of the old one.
            var uc = new ucEnrollment();
            uc.UserRole = CurrentUserRole;

            // ✅ Use ShowControl — keeps currentControl tracking correct
            // and properly disposes the previous control
            ShowControl(uc);
            HighlightButton(btnEnrollment);

            // ✅ PreSelectStudent AFTER ShowControl — by this point the
            // control is added to the panel and its Load event has fired,
            // so LoadStudentsCombo() has already populated the list
            if (studentId > 0)
            {
                uc.PreSelectStudent(studentId);
            }
        }

        // ════════════════════════════════════════════════
        // PUBLIC NAVIGATE HELPERS (optional, for cross-navigation)
        // ════════════════════════════════════════════════
        public void NavigateToStudents() => LoadStudentsSection();
        public void NavigateToSubjects() => LoadSubjectsSection();
        public void NavigateToDashboard() => LoadDashboardSection();
        public void NavigateToEvaluation() => LoadEvaluationSection();

        // ════════════════════════════════════════════════
        // HIGHLIGHT ACTIVE BUTTON
        // ════════════════════════════════════════════════
        private void HighlightButton(Button selectedBtn)
        {
            foreach (Control ctrl in pnlMenu.Controls)
            {
                if (ctrl is Button btn)
                {
                    btn.BackColor = Color.DodgerBlue; // default
                    btn.ForeColor = Color.White;
                }
            }

            selectedBtn.BackColor = Color.Navy;  // active
            selectedBtn.ForeColor = Color.Yellow;
        }

        private void btnScore_Click(object sender, EventArgs e)
        {
            LoadScoreSection();
        }
    }
}