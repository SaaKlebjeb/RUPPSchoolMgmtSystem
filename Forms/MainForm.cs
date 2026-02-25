using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using SchoolManagementSystem.UserControls;

namespace SchoolManagementSystem.Forms
{
    public partial class MainForm : Form
    {

        // Add these two lines here
        public int CurrentUserId { get; private set; }
        public string CurrentUserRole { get; private set; }

        public MainForm(int userId, string role)
        {
            InitializeComponent();
            CurrentUserId = userId;
            CurrentUserRole = role;
        }

        private UserControl currentControl = null;
        private void MainForm_Load(object sender, EventArgs e)
        {
            // Auto load Students
            LoadStudentsSection();

            // Welcome
            if (!string.IsNullOrEmpty(CurrentUserRole))
            {
                lblWelcome.Text = $"Welcome, {CurrentUserRole}!";
            }
        }

        private void LoadStudentsSection()
        {
            var uc = new ucStudents();
            uc.UserRole = CurrentUserRole;
            ShowControl(uc);

            if (btnStudents != null)
            {
                HighlightButton(btnStudents);
            }
        }

        // Optional: you can call this method from other places too
        public void NavigateToStudents()
        {
            LoadStudentsSection();
        }
        private void ShowControl(UserControl uc)
        {
            if (currentControl != null)
            {
                pnlContent.Controls.Remove(currentControl);
                currentControl.Dispose();           // important to free resources
            }

            uc.Dock = DockStyle.Fill;
            pnlContent.Controls.Add(uc);
            currentControl = uc;

            // Optional: bring to front
            uc.BringToFront();
        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            HighlightButton(btnStudents);
            ShowControl(new ucDashboard());
        }

        private void btnStudents_Click(object sender, EventArgs e)
        {
            var uc = new ucStudents();
            uc.UserRole = CurrentUserRole;
            HighlightButton(btnStudents);
            ShowControl(new ucStudents());
        }
        private void btnSubjects_Click(object sender, EventArgs e)
        {
            HighlightButton(btnStudents);
            ShowControl(new ucSubjects());
        }

        private void btnEnrollment_Click(object sender, EventArgs e)
        {
            HighlightButton(btnStudents);
            ShowControl(new ucEnrollment());
        }

        private void btnEvaluation_Click(object sender, EventArgs e)
        {
            HighlightButton(btnStudents);
            ShowControl(new ucEvaluation());
        }
        private void HighlightButton(Button selectedBtn)
        {
            // Reset all buttons
            foreach (Control ctrl in pnlMenu.Controls)   // assuming pnlMenu is your left panel
            {
                if (ctrl is Button btn)
                {
                    btn.BackColor = Color.DodgerBlue;    // default color
                    btn.ForeColor = Color.White;
                }
            }

            // Highlight selected
            selectedBtn.BackColor = Color.Navy;
            selectedBtn.ForeColor = Color.Yellow;
        }

        public void NavigateTo(string section)
        {
            switch (section.ToLower())
            {
                case "students":
                    ShowControl(new ucStudents());
                    HighlightButton(btnStudents);
                    break;
                case "dashboard":
                    ShowControl(new ucDashboard());
                    HighlightButton(btnDashboard);
                    break;
                case "subjects":
                    ShowControl(new ucSubjects());
                    HighlightButton(btnSubjects);
                    break;
                case "enrollment":
                    ShowControl(new ucSubjects());
                    HighlightButton(btnEnrollment);
                    break;
                case "evaluation":
                    ShowControl(new ucSubjects());
                    HighlightButton(btnEvaluation);
                    break;
                // add others...
                default:
                    ShowControl(new ucDashboard());
                    break;
            }
        }
        
    }

}
