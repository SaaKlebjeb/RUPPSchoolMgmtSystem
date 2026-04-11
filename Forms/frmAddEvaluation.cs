using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace SchoolManagementSystem.Forms
{
    public class frmAddEvaluation : Form
    {
        // ── Output properties read by ucEvaluation after OK ────────────────
        public int SelectedEnrollmentId { get; private set; }
        public decimal ExamScore { get; private set; }
        public decimal AttendanceScore { get; private set; }
        public string Status { get; private set; }
        public string Comments { get; private set; }

        private const decimal EXAM_WEIGHT = 0.7m;
        private const decimal ATTENDANCE_WEIGHT = 0.3m;
        private const decimal PASS_MARK = 50.0m;

        private readonly DataTable _enrollments;

        // ── Controls ───────────────────────────────────────────────────────
        private ComboBox cmbEnrollment;
        private Label lblClass, lblYear;
        private NumericUpDown nudExam, nudAttendance;
        private Label lblPreview;
        private ComboBox cmbStatus;
        private TextBox txtComments;
        private Button btnSave, btnCancel;

        public frmAddEvaluation(DataTable enrollments)
        {
            _enrollments = enrollments;
            BuildForm();
        }

        private void BuildForm()
        {
            this.Text = "Add Evaluation";
            this.Size = new Size(520, 480);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.BackColor = Color.White;

            // ── Title ──────────────────────────────────────────────────────
            var pnlTitle = new Panel
            {
                Dock = DockStyle.Top,
                Height = 48,
                BackColor = Color.FromArgb(44, 62, 80)
            };
            pnlTitle.Controls.Add(new Label
            {
                Text = "Add Evaluation",
                Dock = DockStyle.Fill,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            });

            // ── Bottom buttons ─────────────────────────────────────────────
            var pnlBtn = new Panel { Dock = DockStyle.Bottom, Height = 55, BackColor = Color.FromArgb(236, 240, 241) };

            btnSave = new Button
            {
                Text = "Save",
                Size = new Size(120, 36),
                Location = new Point(140, 10),
                BackColor = Color.FromArgb(39, 174, 96),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                DialogResult = DialogResult.OK
            };
            btnSave.FlatAppearance.BorderSize = 0;

            btnCancel = new Button
            {
                Text = "Cancel",
                Size = new Size(100, 36),
                Location = new Point(278, 10),
                BackColor = Color.FromArgb(127, 140, 141),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f),
                DialogResult = DialogResult.Cancel
            };
            btnCancel.FlatAppearance.BorderSize = 0;

            pnlBtn.Controls.AddRange(new Control[] { btnSave, btnCancel });

            // ── Form body ──────────────────────────────────────────────────
            var tbl = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                Padding = new Padding(24, 16, 24, 8),
                AutoScroll = true
            };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            Label SectionLabel(string t) => new Label
            {
                Text = t,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(41, 128, 185),
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 12, 0, 4)
            };
            Label FieldLabel(string t) => new Label
            {
                Text = t,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(60, 60, 60),
                Margin = new Padding(0, 4, 8, 4)
            };

            void AddSection(string t)
            {
                var lbl = SectionLabel(t);
                tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                tbl.Controls.Add(lbl); tbl.SetColumnSpan(lbl, 2);
            }
            void AddRow(string label, Control ctrl)
            {
                tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                tbl.Controls.Add(FieldLabel(label));
                tbl.Controls.Add(ctrl);
            }

            // ── Section: Enrollment Info ───────────────────────────────────
            AddSection("📋  Enrollment Information");

            cmbEnrollment = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9f),
                Margin = new Padding(0, 4, 0, 4)
            };
            // Populate dropdown: "StudentName – SubjectName (Term)"
            foreach (DataRow row in _enrollments.Rows)
            {
                string display = $"{row["StudentName"]} – {row["SubjectName"]}  ({row["Term"]})";
                cmbEnrollment.Items.Add(new EnrollmentItem
                {
                    EnrollmentId = Convert.ToInt32(row["EnrollmentID"]),
                    Display = display,
                    Class = row["Class"]?.ToString() ?? "",
                    AcademicYear = row["AcademicYear"]?.ToString() ?? ""
                });
            }
            cmbEnrollment.DisplayMember = "Display";
            if (cmbEnrollment.Items.Count > 0) cmbEnrollment.SelectedIndex = 0;
            AddRow("Enrollment :", cmbEnrollment);

            // Read-only info labels
            lblClass = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(41, 128, 185),
                Margin = new Padding(0, 4, 0, 4)
            };
            lblYear = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(142, 68, 173),
                Margin = new Padding(0, 4, 0, 4)
            };
            AddRow("Class :", lblClass);
            AddRow("Academic Year :", lblYear);

            // ── Section: Score Details ─────────────────────────────────────
            AddSection("📊  Score Details");

            nudExam = new NumericUpDown
            {
                Dock = DockStyle.Fill,
                Minimum = 0,
                Maximum = 100,
                DecimalPlaces = 2,
                Font = new Font("Segoe UI", 9f),
                Margin = new Padding(0, 4, 0, 4)
            };
            nudAttendance = new NumericUpDown
            {
                Dock = DockStyle.Fill,
                Minimum = 0,
                Maximum = 100,
                DecimalPlaces = 2,
                Font = new Font("Segoe UI", 9f),
                Margin = new Padding(0, 4, 0, 4)
            };

            AddRow("Exam Score (70%) :", nudExam);
            AddRow("Attendance (30%) :", nudAttendance);

            // Live preview panel
            lblPreview = new Label
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.FromArgb(235, 245, 255),
                Padding = new Padding(8, 0, 0, 0),
                Margin = new Padding(0, 2, 0, 8),
                Height = 44
            };
            tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tbl.Controls.Add(lblPreview); tbl.SetColumnSpan(lblPreview, 2);

            // ── Section: Status ────────────────────────────────────────────
            AddSection("📌  Status & Notes");

            cmbStatus = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9f),
                Margin = new Padding(0, 4, 0, 4)
            };
            cmbStatus.Items.AddRange(new object[] { "Completed", "Incomplete" });
            cmbStatus.SelectedIndex = 0;
            AddRow("Status :", cmbStatus);

            txtComments = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                Height = 50,
                Font = new Font("Segoe UI", 9f),
                Margin = new Padding(0, 4, 0, 4)
            };
            AddRow("Comments :", txtComments);

            // ── Assemble ───────────────────────────────────────────────────
            this.Controls.Add(tbl);
            this.Controls.Add(pnlBtn);
            this.Controls.Add(pnlTitle);

            // ── Wire events ────────────────────────────────────────────────
            cmbEnrollment.SelectedIndexChanged += (s, e) => RefreshInfo();
            nudExam.ValueChanged += (s, e) => UpdatePreview();
            nudAttendance.ValueChanged += (s, e) => UpdatePreview();
            btnSave.Click += btnSave_Click;

            this.AcceptButton = btnSave;
            this.CancelButton = btnCancel;

            RefreshInfo();
            UpdatePreview();
        }

        private void RefreshInfo()
        {
            if (cmbEnrollment.SelectedItem is EnrollmentItem item)
            {
                lblClass.Text = item.Class;
                lblYear.Text = item.AcademicYear;
            }
        }

        private void UpdatePreview()
        {
            decimal final = (nudExam.Value * EXAM_WEIGHT) + (nudAttendance.Value * ATTENDANCE_WEIGHT);
            bool passed = final >= PASS_MARK;
            lblPreview.Text = $"Final Score:  {final:0.##}%    (Exam {nudExam.Value}×70% + Att {nudAttendance.Value}×30%)\n" +
                                   (passed ? "✔  PASSED" : "✘  FAILED") +
                                   $"   (Final = {final:0.##}%, need ≥ {PASS_MARK}%)";
            lblPreview.ForeColor = passed ? Color.DarkGreen : Color.DarkRed;
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            var selectedItem = cmbEnrollment.SelectedItem as EnrollmentItem;
            if (selectedItem == null)
            {
                MessageBox.Show("Please select an enrollment.", "Validation",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                this.DialogResult = DialogResult.None; return;
            }

            SelectedEnrollmentId = selectedItem.EnrollmentId;
            ExamScore = nudExam.Value;
            AttendanceScore = nudAttendance.Value;
            Status = cmbStatus.Text;
            Comments = txtComments.Text.Trim();
        }

        // ── Helper class for ComboBox items ───────────────────────────────
        private class EnrollmentItem
        {
            public int EnrollmentId { get; set; }
            public string Display { get; set; }
            public string Class { get; set; }
            public string AcademicYear { get; set; }
            public override string ToString() => Display;
        }
    }
}