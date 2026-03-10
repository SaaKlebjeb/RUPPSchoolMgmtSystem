using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace SchoolManagementSystem.Forms
{
    /// <summary>
    /// Popup form for adding a new evaluation.
    /// Final Score = (ExamScore × 70%) + (AttendanceScore × 30%)
    /// PASSED if FinalScore >= 50
    /// </summary>
    public class frmAddEvaluation : Form  // ✅ No 'partial' — no Designer file needed
    {
        // ── Output properties (read by ucEvaluation after ShowDialog) ──────
        public int SelectedEnrollmentId { get; private set; }
        public decimal ExamScore { get; private set; }
        public decimal AttendanceScore { get; private set; }
        public decimal FinalScore { get; private set; }
        public string Status { get; private set; }
        public string Comments { get; private set; }

        // ── Controls ───────────────────────────────────────────────────────
        private ComboBox cmbEnrollment;
        private NumericUpDown nudExamScore;
        private NumericUpDown nudAttendance;
        private Label lblFinalScore;
        private Label lblRemarkPreview;
        private ComboBox cmbStatus;
        private TextBox txtComments;
        private Button btnSave;
        private Button btnCancel;

        // ── Weights ────────────────────────────────────────────────────────
        private const decimal EXAM_WEIGHT = 0.7m;  // 70%
        private const decimal ATTENDANCE_WEIGHT = 0.3m;  // 30%
        private const decimal PASS_MARK = 50.0m;

        // ── Constructor ────────────────────────────────────────────────────
        public frmAddEvaluation(DataTable enrollments)
        {
            BuildUI();
            LoadEnrollments(enrollments);
            RecalcFinal(); // show initial calculation
        }

        // ── Build UI ───────────────────────────────────────────────────────
        private void BuildUI()
        {
            Text = "Add Evaluation";
            Size = new Size(500, 500);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;

            const int LX = 20;
            const int IX = 170;
            const int ROW = 46;
            const int LW = 145;
            const int IW = 270;
            int y = 20;

            // ── Section header ─────────────────────────────────────────────
            Controls.Add(new Label
            {
                Text = "Enrollment Information",
                Location = new Point(LX, y),
                Size = new Size(440, 22),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.DarkBlue
            });
            y += 30;

            // ── Row 1: Enrollment ──────────────────────────────────────────
            AddBoldLabel("Enrollment :", LX, y, LW);
            cmbEnrollment = new ComboBox
            {
                Location = new Point(IX, y),
                Size = new Size(IW, 26),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            Controls.Add(cmbEnrollment);
            y += ROW;

            // ── Section header ─────────────────────────────────────────────
            Controls.Add(new Label
            {
                Text = "Score Details",
                Location = new Point(LX, y),
                Size = new Size(440, 22),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.DarkBlue
            });
            y += 30;

            // ── Row 2: Exam Score ──────────────────────────────────────────
            AddBoldLabel("Exam Score (70%) :", LX, y, LW);
            nudExamScore = new NumericUpDown
            {
                Location = new Point(IX, y),
                Size = new Size(90, 26),
                Minimum = 0,
                Maximum = 100,
                DecimalPlaces = 2,
                Value = 0
            };
            nudExamScore.ValueChanged += (s, e) => RecalcFinal();
            Controls.Add(nudExamScore);

            Controls.Add(new Label
            {
                Text = "out of 100",
                Location = new Point(IX + 98, y + 4),
                Size = new Size(80, 20),
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 8.5f)
            });
            y += ROW;

            // ── Row 3: Attendance Score ────────────────────────────────────
            AddBoldLabel("Attendance (30%) :", LX, y, LW);
            nudAttendance = new NumericUpDown
            {
                Location = new Point(IX, y),
                Size = new Size(90, 26),
                Minimum = 0,
                Maximum = 100,
                DecimalPlaces = 2,
                Value = 0
            };
            nudAttendance.ValueChanged += (s, e) => RecalcFinal();
            Controls.Add(nudAttendance);

            Controls.Add(new Label
            {
                Text = "out of 100",
                Location = new Point(IX + 98, y + 4),
                Size = new Size(80, 20),
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 8.5f)
            });
            y += ROW;

            // ── Row 4: Final Score (calculated, read-only) ─────────────────
            // Box to display final score
            var finalBox = new Panel
            {
                Location = new Point(LX, y),
                Size = new Size(440, 46),
                BackColor = Color.FromArgb(240, 248, 255),
                BorderStyle = BorderStyle.FixedSingle
            };

            lblFinalScore = new Label
            {
                Location = new Point(10, 5),
                Size = new Size(200, 20),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Text = "Final Score:  0.00%",
                ForeColor = Color.DarkBlue
            };

            lblRemarkPreview = new Label
            {
                Location = new Point(10, 24),
                Size = new Size(400, 18),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Text = "✘  FAILED  (Exam×70% + Attendance×30% = 0.00)",
                ForeColor = Color.DarkRed
            };

            finalBox.Controls.Add(lblFinalScore);
            finalBox.Controls.Add(lblRemarkPreview);
            Controls.Add(finalBox);
            y += 56;

            // ── Row 5: Status ──────────────────────────────────────────────
            AddBoldLabel("Status :", LX, y, LW);
            cmbStatus = new ComboBox
            {
                Location = new Point(IX, y),
                Size = new Size(150, 26),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbStatus.Items.AddRange(new object[] { "Completed", "Incomplete" });
            cmbStatus.SelectedIndex = 0;
            Controls.Add(cmbStatus);
            y += ROW;

            // ── Row 6: Comments ────────────────────────────────────────────
            AddBoldLabel("Comments :", LX, y, LW);
            txtComments = new TextBox
            {
                Location = new Point(IX, y),
                Size = new Size(IW, 26)
            };
            Controls.Add(txtComments);
            y += ROW;

            // ── Divider ────────────────────────────────────────────────────
            Controls.Add(new Label
            {
                BorderStyle = BorderStyle.Fixed3D,
                Location = new Point(LX, y),
                Size = new Size(448, 2)
            });
            y += 12;

            // ── Buttons ────────────────────────────────────────────────────
            btnSave = new Button
            {
                Text = "Save",
                Location = new Point(IX, y),
                Size = new Size(100, 34),
                BackColor = Color.SeaGreen,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += BtnSave_Click;
            Controls.Add(btnSave);

            btnCancel = new Button
            {
                Text = "Cancel",
                Location = new Point(IX + 115, y),
                Size = new Size(90, 34),
                BackColor = Color.DimGray,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.Cancel,
                Font = new Font("Segoe UI", 9.5f)
            };
            btnCancel.FlatAppearance.BorderSize = 0;
            Controls.Add(btnCancel);

            AcceptButton = btnSave;
            CancelButton = btnCancel;
        }

        private void AddBoldLabel(string text, int x, int y, int width)
        {
            Controls.Add(new Label
            {
                Text = text,
                Location = new Point(x, y + 5),
                Size = new Size(width, 20),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            });
        }

        // ── Load enrollments ───────────────────────────────────────────────
        private void LoadEnrollments(DataTable dt)
        {
            DataTable display = new DataTable();
            display.Columns.Add("EnrollmentID", typeof(int));
            display.Columns.Add("Display", typeof(string));

            foreach (DataRow row in dt.Rows)
            {
                display.Rows.Add(
                    Convert.ToInt32(row["EnrollmentID"]),
                    $"{row["StudentName"]}  —  {row["SubjectName"]}  ({row["Term"]})"
                );
            }

            cmbEnrollment.DataSource = display;
            cmbEnrollment.DisplayMember = "Display";
            cmbEnrollment.ValueMember = "EnrollmentID";

            if (cmbEnrollment.Items.Count > 0)
                cmbEnrollment.SelectedIndex = 0;
        }

        // ── Recalculate final score whenever exam or attendance changes ─────
        private void RecalcFinal()
        {
            decimal exam = nudExamScore.Value;
            decimal attendance = nudAttendance.Value;
            decimal final = (exam * EXAM_WEIGHT) + (attendance * ATTENDANCE_WEIGHT);
            bool passed = final >= PASS_MARK;

            // Update final score label
            lblFinalScore.Text =
                $"Final Score:  {final:0.##}%   " +
                $"(Exam {exam:0.#}×70% + Attendance {attendance:0.#}×30%)";

            // Update remark
            if (passed)
            {
                lblRemarkPreview.Text = $"✔  PASSED   (Final = {final:0.##}%)";
                lblRemarkPreview.ForeColor = Color.DarkGreen;
                lblFinalScore.ForeColor = Color.DarkGreen;
            }
            else
            {
                lblRemarkPreview.Text = $"✘  FAILED   (Final = {final:0.##}%,  need ≥ {PASS_MARK}%)";
                lblRemarkPreview.ForeColor = Color.DarkRed;
                lblFinalScore.ForeColor = Color.DarkRed;
            }
        }

        // ── Save ───────────────────────────────────────────────────────────
        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (cmbEnrollment.SelectedItem == null)
            {
                MessageBox.Show("Please select an enrollment.", "Validation",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbEnrollment.Focus();
                return;
            }

            // ✅ Read from DataRowView — no cast error
            if (!(cmbEnrollment.SelectedItem is DataRowView drv))
            {
                MessageBox.Show("Invalid selection. Please try again.", "Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            decimal exam = nudExamScore.Value;
            decimal attendance = nudAttendance.Value;
            decimal final = (exam * EXAM_WEIGHT) + (attendance * ATTENDANCE_WEIGHT);

            SelectedEnrollmentId = Convert.ToInt32(drv["EnrollmentID"]);
            ExamScore = exam;
            AttendanceScore = attendance;
            FinalScore = Math.Round(final, 2);
            Status = cmbStatus.Text;
            Comments = txtComments.Text.Trim();

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}