using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using SchoolManagementSystem.DataAccess;

namespace SchoolManagementSystem.Forms
{
    public partial class ucEvaluation : UserControl
    {
        private DataTable _evaluationData;
        public string UserRole { get; set; } = "";

        private const decimal EXAM_WEIGHT = 0.7m;
        private const decimal ATTENDANCE_WEIGHT = 0.3m;
        private const decimal MAX_ATTENDANCE_SCORE = 10.0m;
        private const decimal PASS_MARK = 50.0m;

        private bool _loading = false;

        public ucEvaluation()
        {
            InitializeComponent();
        }

        private void ucEvaluation_Load(object sender, EventArgs e)
        {
            dgvEvaluations.DataError += (s, ev) => ev.ThrowException = false;
            dgvEvaluations.CellFormatting += dgvEvaluations_CellFormatting;
            dgvEvaluations.SelectionChanged += dgvEvaluations_SelectionChanged;

            _loading = true;
            LoadFilters();
            _loading = false;

            LoadEvaluations();
            ApplyRoleSecurity();
        }

        private void ApplyRoleSecurity()
        {
            bool isAdmin = UserRole == "Admin";
            bool isTeacher = UserRole == "Teacher";

            btnAdd.Visible = isAdmin || isTeacher;
            btnEdit.Visible = isAdmin || isTeacher;
            btnDelete.Visible = true;
            btnDelete.Enabled = isAdmin;
            btnPrint.Visible = true;
            btnPrint.Enabled = dgvEvaluations.SelectedRows.Count > 0 &&
                               GridPrintHelper.HasPrintableContent(dgvEvaluations);
        }

        private void LoadFilters()
        {
            try
            {
                DataTable dtS = DbHelper.ExecuteQuery(
                    "SELECT StudentID, FullName FROM Students ORDER BY FullName");
                DataRow bS = dtS.NewRow();
                bS["StudentID"] = 0;
                bS["FullName"] = "-- All Students --";
                dtS.Rows.InsertAt(bS, 0);

                cmbFilterStudent.DataSource = null;
                cmbFilterStudent.DataSource = dtS;
                cmbFilterStudent.DisplayMember = "FullName";
                cmbFilterStudent.ValueMember = "StudentID";
                cmbFilterStudent.SelectedIndex = 0;

                DataTable dtSub = DbHelper.ExecuteQuery(
                    "SELECT SubjectID, SubjectName FROM Subjects ORDER BY SubjectName");
                DataRow bSub = dtSub.NewRow();
                bSub["SubjectID"] = 0;
                bSub["SubjectName"] = "-- All Subjects --";
                dtSub.Rows.InsertAt(bSub, 0);

                cmbFilterSubject.DataSource = null;
                cmbFilterSubject.DataSource = dtSub;
                cmbFilterSubject.DisplayMember = "SubjectName";
                cmbFilterSubject.ValueMember = "SubjectID";
                cmbFilterSubject.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading filters: " + ex.Message,
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private int GetComboIntValue(ComboBox cmb, string columnName)
        {
            if (cmb.SelectedItem is DataRowView drv)
            {
                object raw = drv[columnName];
                if (raw != null && raw != DBNull.Value)
                    return Convert.ToInt32(raw);
            }
            return 0;
        }

        private void LoadEvaluations(int filterStudentId = -1, int filterSubjectId = -1)
        {
            try
            {
                string where = "WHERE 1=1";
                var parameters = new List<SqlParameter>();

                if (filterStudentId > 0)
                {
                    where += " AND s.StudentID = @StudentID";
                    parameters.Add(new SqlParameter("@StudentID", filterStudentId));
                }

                if (filterSubjectId > 0)
                {
                    where += @"
 AND EXISTS (
        SELECT 1
        FROM Enrollments ef
        WHERE ef.StudentID = s.StudentID
          AND ef.Term = e.Term
          AND ef.SubjectID = @SubjectID
    )";
                    parameters.Add(new SqlParameter("@SubjectID", filterSubjectId));
                }

                string query = $@"SELECT
    MIN(ev.EvaluationID) AS EvaluationID,
    s.StudentID,
    s.FullName AS StudentName,
    MAX(ISNULL(e.Class, s.Class)) AS Class,
    e.Term,
    COUNT(*) AS SubjectCount,
    CAST(ROUND(
        ISNULL(scoreData.FreshExamScore, 0), 2
    ) AS decimal(10,2)) AS ExamScore,
    CAST(ROUND(AVG(CAST(
        CASE
            WHEN ev.AttendanceScore > {MAX_ATTENDANCE_SCORE} THEN {MAX_ATTENDANCE_SCORE}
            WHEN ev.AttendanceScore < 0 THEN 0
            ELSE ev.AttendanceScore
        END
    AS decimal(10,2))), 2) AS decimal(10,2)) AS AttendanceScore,
    CAST(ROUND(AVG(CAST(
        (ISNULL(scoreData.FreshExamScore, 0) * {EXAM_WEIGHT}) +
        ((CASE
            WHEN ev.AttendanceScore > {MAX_ATTENDANCE_SCORE} THEN {MAX_ATTENDANCE_SCORE}
            WHEN ev.AttendanceScore < 0 THEN 0
            ELSE ev.AttendanceScore
        END * 10) * {ATTENDANCE_WEIGHT})
    AS decimal(10,2))), 2) AS decimal(10,2)) AS FinalScore,
    CASE
        WHEN CAST(ROUND(AVG(CAST(
            (ISNULL(scoreData.FreshExamScore, 0) * {EXAM_WEIGHT}) +
            ((CASE
                WHEN ev.AttendanceScore > {MAX_ATTENDANCE_SCORE} THEN {MAX_ATTENDANCE_SCORE}
                WHEN ev.AttendanceScore < 0 THEN 0
                ELSE ev.AttendanceScore
            END * 10) * {ATTENDANCE_WEIGHT})
        AS decimal(10,2))), 2) AS decimal(10,2)) >= {PASS_MARK}
            THEN 'Completed'
        ELSE 'Incomplete'
    END AS Status,
    MAX(NULLIF(LTRIM(RTRIM(ISNULL(ev.Comments, ''))), '')) AS Comments,
    MAX(ev.EvaluationDate) AS EvaluationDate
FROM Evaluations ev
INNER JOIN Enrollments e ON ev.EnrollmentID = e.EnrollmentID
INNER JOIN Students s ON e.StudentID = s.StudentID
CROSS APPLY (
    SELECT CAST(ROUND(
        ISNULL(AVG(CAST(sc.Score AS decimal(10,2))), 0)
    , 2) AS decimal(10,2)) AS FreshExamScore
    FROM Scores sc
    WHERE sc.StudentID = e.StudentID
      AND sc.SubjectID = e.SubjectID
      AND sc.AcademicYear = e.Term
) scoreData
{where}
GROUP BY s.StudentID, s.FullName, e.Term, scoreData.FreshExamScore
ORDER BY s.FullName, e.Term";

                DataTable dt = DbHelper.ExecuteQuery(query, parameters.ToArray());
                _evaluationData = dt;
                dt.Columns.Add("Remark", typeof(string));

                foreach (DataRow row in dt.Rows)
                {
                    decimal final = row["FinalScore"] != DBNull.Value
                        ? Convert.ToDecimal(row["FinalScore"])
                        : 0m;
                    row["Remark"] = final >= PASS_MARK ? "PASSED" : "FAILED";
                }

                dgvEvaluations.DataSource = null;
                dgvEvaluations.Columns.Clear();
                dgvEvaluations.AutoGenerateColumns = true;
                dgvEvaluations.DataSource = dt;

                if (dgvEvaluations.Columns.Contains("EvaluationID"))
                    dgvEvaluations.Columns["EvaluationID"].Visible = false;
                if (dgvEvaluations.Columns.Contains("StudentID"))
                    dgvEvaluations.Columns["StudentID"].Visible = false;

                dgvEvaluations.Columns["StudentName"].HeaderText = "Student";
                dgvEvaluations.Columns["Class"].HeaderText = "Class";
                dgvEvaluations.Columns["Term"].HeaderText = "Term";
                dgvEvaluations.Columns["SubjectCount"].HeaderText = "Subjects";
                dgvEvaluations.Columns["ExamScore"].HeaderText = "Avg Exam Score";
                dgvEvaluations.Columns["AttendanceScore"].HeaderText = "Attendance Score (/10)";
                dgvEvaluations.Columns["FinalScore"].HeaderText = "Final Score (%)";
                dgvEvaluations.Columns["Status"].HeaderText = "Status";
                dgvEvaluations.Columns["Comments"].HeaderText = "Comments";
                dgvEvaluations.Columns["EvaluationDate"].HeaderText = "Evaluated On";
                dgvEvaluations.Columns["Remark"].HeaderText = "Remark";

                dgvEvaluations.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                void FW(string n, float w, int m)
                { dgvEvaluations.Columns[n].FillWeight = w; dgvEvaluations.Columns[n].MinimumWidth = m; }
                FW("StudentName", 140, 140);
                FW("Class", 90, 90);
                FW("Term", 95, 95);
                FW("SubjectCount", 80, 80);
                FW("ExamScore", 110, 110);
                FW("AttendanceScore", 115, 115);
                FW("FinalScore", 95, 95);
                FW("Status", 95, 95);
                FW("Comments", 150, 150);
                FW("EvaluationDate", 105, 105);
                FW("Remark", 85, 85);

                dgvEvaluations.Columns["SubjectCount"].DefaultCellStyle.Alignment =
                    DataGridViewContentAlignment.MiddleCenter;
                dgvEvaluations.Columns["ExamScore"].DefaultCellStyle.Alignment =
                    DataGridViewContentAlignment.MiddleCenter;
                dgvEvaluations.Columns["AttendanceScore"].DefaultCellStyle.Alignment =
                    DataGridViewContentAlignment.MiddleCenter;
                dgvEvaluations.Columns["FinalScore"].DefaultCellStyle.Alignment =
                    DataGridViewContentAlignment.MiddleCenter;
                dgvEvaluations.Columns["Remark"].DefaultCellStyle.Alignment =
                    DataGridViewContentAlignment.MiddleCenter;
                dgvEvaluations.Columns["Remark"].DefaultCellStyle.Font =
                    new Font(dgvEvaluations.Font, FontStyle.Bold);

                dgvEvaluations.EnableHeadersVisualStyles = false;
                dgvEvaluations.ColumnHeadersHeightSizeMode =
                    DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
                dgvEvaluations.ColumnHeadersHeight = 38;

                foreach (DataGridViewColumn col in dgvEvaluations.Columns)
                {
                    col.HeaderCell.Style.ForeColor = Color.White;
                    col.HeaderCell.Style.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                    col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;

                    switch (col.Name)
                    {
                        case "ExamScore":
                            col.HeaderCell.Style.BackColor = Color.FromArgb(41, 128, 185);
                            break;
                        case "AttendanceScore":
                            col.HeaderCell.Style.BackColor = Color.FromArgb(39, 174, 96);
                            break;
                        case "FinalScore":
                            col.HeaderCell.Style.BackColor = Color.FromArgb(142, 68, 173);
                            break;
                        case "Remark":
                            col.HeaderCell.Style.BackColor = Color.FromArgb(211, 84, 0);
                            break;
                        default:
                            col.HeaderCell.Style.BackColor = Color.FromArgb(44, 62, 80);
                            break;
                    }
                }

                dgvEvaluations.RowTemplate.Height = 30;
                dgvEvaluations.GridColor = Color.FromArgb(210, 215, 220);
                dgvEvaluations.BorderStyle = BorderStyle.None;
                dgvEvaluations.BackgroundColor = Color.White;
                dgvEvaluations.RowsDefaultCellStyle.BackColor = Color.White;
                dgvEvaluations.RowsDefaultCellStyle.ForeColor = Color.FromArgb(40, 40, 40);
                dgvEvaluations.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(235, 245, 255);
                dgvEvaluations.DefaultCellStyle.SelectionBackColor = Color.FromArgb(41, 128, 185);
                dgvEvaluations.DefaultCellStyle.SelectionForeColor = Color.White;
                dgvEvaluations.DefaultCellStyle.Font = new Font("Segoe UI", 9f);
                dgvEvaluations.ScrollBars = ScrollBars.Both;
                dgvEvaluations.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                dgvEvaluations.MultiSelect = false;
                dgvEvaluations.ReadOnly = true;
                dgvEvaluations.RowHeadersVisible = false;
                dgvEvaluations.AllowUserToAddRows = false;

                UpdateSummaryLabel();
                ClearGridSelection();
                dgvEvaluations_SelectionChanged(null, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading evaluations: " + ex.Message,
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void dgvEvaluations_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            string col = dgvEvaluations.Columns[e.ColumnIndex].Name;

            if (col == "ExamScore" || col == "AttendanceScore" || col == "FinalScore")
            {
                if (e.Value == null || e.Value == DBNull.Value)
                {
                    e.Value = "N/A";
                    e.FormattingApplied = true;
                }
                else
                {
                    decimal val = Convert.ToDecimal(e.Value);

                    if (col == "FinalScore")
                    {
                        e.Value = $"{val:0.##}%";
                        e.CellStyle.ForeColor = val >= PASS_MARK ? Color.DarkGreen : Color.DarkRed;
                        e.CellStyle.Font = new Font(dgvEvaluations.Font, FontStyle.Bold);
                    }
                    else
                    {
                        e.Value = $"{val:0.##}";
                        e.CellStyle.ForeColor = Color.FromArgb(40, 40, 40);
                    }
                    e.FormattingApplied = true;
                }
                return;
            }

            if (col == "Remark")
            {
                string val = e.Value?.ToString();
                if (val == "PASSED")
                {
                    e.CellStyle.BackColor = Color.LightGreen;
                    e.CellStyle.ForeColor = Color.DarkGreen;
                }
                else if (val == "FAILED")
                {
                    e.CellStyle.BackColor = Color.FromArgb(255, 182, 193);
                    e.CellStyle.ForeColor = Color.DarkRed;
                }
                else
                {
                    e.CellStyle.BackColor = Color.LightGray;
                    e.CellStyle.ForeColor = Color.DimGray;
                }
                return;
            }

            if (col == "Status")
            {
                string val = e.Value?.ToString();
                e.CellStyle.Font = new Font(dgvEvaluations.Font, FontStyle.Bold);
                e.CellStyle.ForeColor = val == "Completed" ? Color.DarkGreen : Color.DarkOrange;
                return;
            }

            if (col == "EvaluationDate")
            {
                if (e.Value == null || e.Value == DBNull.Value)
                {
                    e.Value = "";
                    e.FormattingApplied = true;
                }
                else if (e.Value is DateTime dt)
                {
                    e.Value = dt.ToString("dd/MM/yyyy");
                    e.FormattingApplied = true;
                }
            }
        }

        private void UpdateSummaryLabel()
        {
            int total = 0;
            int passed = 0;
            int failed = 0;

            foreach (DataGridViewRow row in dgvEvaluations.Rows)
            {
                if (row.IsNewRow) continue;
                total++;
                string remark = row.Cells["Remark"].Value?.ToString();
                if (remark == "PASSED") passed++;
                else if (remark == "FAILED") failed++;
            }

            lblSummary.Text = $"Total:{total} | Passed:{passed} | Failed:{failed}";
            lblSummary.ForeColor = Color.DarkBlue;
            lblSummary.Font = new Font(lblSummary.Font, FontStyle.Bold);
        }

        private void cmbFilterStudent_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            ApplyFilter();
        }

        private void cmbFilterSubject_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            int studentId = GetComboIntValue(cmbFilterStudent, "StudentID");
            int subjectId = GetComboIntValue(cmbFilterSubject, "SubjectID");
            LoadEvaluations(studentId > 0 ? studentId : -1, subjectId > 0 ? subjectId : -1);
        }

        private void dgvEvaluations_SelectionChanged(object sender, EventArgs e)
        {
            bool has = dgvEvaluations.SelectedRows.Count > 0;
            bool isAdmin = UserRole == "Admin";
            bool isTeacher = UserRole == "Teacher";

            if (btnEdit != null) btnEdit.Enabled = has && (isAdmin || isTeacher);
            if (btnDelete != null) btnDelete.Enabled = has && isAdmin;
            if (btnPrint != null) btnPrint.Enabled = has && GridPrintHelper.HasPrintableContent(dgvEvaluations);
        }

        private void ClearGridSelection()
        {
            BeginInvoke(new Action(() =>
            {
                try
                {
                    dgvEvaluations.ClearSelection();
                    if (dgvEvaluations.Rows.Count > 0)
                        dgvEvaluations.CurrentCell = null;
                }
                catch { }
            }));
        }

        private DataTable LoadReadyEvaluationCandidates()
        {
            const string query = @"
WITH EnrollmentScoreStatus AS
(
    SELECT
        e.EnrollmentID,
        e.StudentID,
        s.FullName AS StudentName,
        e.Term,
        ISNULL(e.Class, s.Class) AS Class,
        sub.SubjectName,
        CAST(ROUND(ISNULL(AVG(CAST(sc.Score AS decimal(10,2))), 0), 2) AS decimal(10,2)) AS CalculatedExamScore,
        COUNT(sc.ScoreID) AS ScoreCount
    FROM Enrollments e
    INNER JOIN Students s ON e.StudentID = s.StudentID
    INNER JOIN Subjects sub ON e.SubjectID = sub.SubjectID
    LEFT JOIN Scores sc
           ON sc.StudentID = e.StudentID
          AND sc.SubjectID = e.SubjectID
    GROUP BY e.EnrollmentID, e.StudentID, s.FullName, e.Term, ISNULL(e.Class, s.Class), sub.SubjectName
)
SELECT
    es.StudentID,
    es.StudentName,
    es.Term,
    MAX(es.Class) AS Class,
    COUNT(*) AS SubjectCount,
    SUM(CASE WHEN es.ScoreCount > 0 THEN 1 ELSE 0 END) AS CompletedSubjectCount,
    CAST(ROUND(AVG(CAST(es.CalculatedExamScore AS decimal(10,2))), 2) AS decimal(10,2)) AS CalculatedExamScore,
    STUFF((
        SELECT ', ' + es2.SubjectName
        FROM EnrollmentScoreStatus es2
        WHERE es2.StudentID = es.StudentID
          AND es2.Term = es.Term
        ORDER BY es2.SubjectName
        FOR XML PATH(''), TYPE
    ).value('.', 'nvarchar(max)'), 1, 2, '') AS SubjectsList
FROM EnrollmentScoreStatus es
WHERE NOT EXISTS
(
    SELECT 1
    FROM Evaluations ev
    INNER JOIN Enrollments ee ON ev.EnrollmentID = ee.EnrollmentID
    WHERE ee.StudentID = es.StudentID
      AND ee.Term = es.Term
)
GROUP BY es.StudentID, es.StudentName, es.Term
HAVING COUNT(*) = SUM(CASE WHEN es.ScoreCount > 0 THEN 1 ELSE 0 END)
ORDER BY es.StudentName, es.Term";

            return DbHelper.ExecuteQuery(query);
        }

        private int CountStudentsBlockedByMissingScores()
        {
            const string query = @"
WITH EnrollmentScoreStatus AS
(
    SELECT
        e.StudentID,
        e.Term,
        COUNT(sc.ScoreID) AS ScoreCount
    FROM Enrollments e
    LEFT JOIN Scores sc
           ON sc.StudentID = e.StudentID
          AND sc.SubjectID = e.SubjectID
    GROUP BY e.EnrollmentID, e.StudentID, e.Term
)
SELECT COUNT(*)
FROM
(
    SELECT es.StudentID, es.Term
    FROM EnrollmentScoreStatus es
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM Evaluations ev
        INNER JOIN Enrollments ee ON ev.EnrollmentID = ee.EnrollmentID
        WHERE ee.StudentID = es.StudentID
          AND ee.Term = es.Term
    )
    GROUP BY es.StudentID, es.Term
    HAVING COUNT(*) <> SUM(CASE WHEN es.ScoreCount > 0 THEN 1 ELSE 0 END)
) x";

            object result = DbHelper.ExecuteScalar(query);
            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            try
            {
                DataTable dt = LoadReadyEvaluationCandidates();
                int blockedByScores = CountStudentsBlockedByMissingScores();

                if (dt.Rows.Count == 0)
                {
                    string message = blockedByScores > 0
                        ? $"No student is ready for evaluation yet.\n\n{blockedByScores} student record(s) are blocked because not all enrolled subjects have scores."
                        : "All eligible students already have evaluations.";

                    MessageBox.Show(message, "No Pending Evaluations",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (var frm = new frmAddEvaluation(dt))
                {
                    if (frm.ShowDialog() != DialogResult.OK) return;
                    if (frm.EvaluationItems == null || frm.EvaluationItems.Count == 0)
                    {
                        MessageBox.Show("No evaluation items were generated for saving.",
                            "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    using (SqlConnection conn = DbHelper.GetOpenConnection())
                    using (SqlTransaction tran = conn.BeginTransaction())
                    {
                        try
                        {
                            const string insert = @"
INSERT INTO Evaluations
    (EnrollmentID, Score, AttendanceScore, Status, Comments, EvaluationDate)
VALUES
    (@EnrollmentID, @Score, @AttendanceScore, @Status, @Comments, @EvaluationDate)";

                            foreach (frmAddEvaluation.EvaluationBatchItem item in frm.EvaluationItems)
                            {
                                using (var cmd = new SqlCommand(insert, conn, tran))
                                {
                                    cmd.Parameters.AddWithValue("@EnrollmentID", item.EnrollmentId);
                                    cmd.Parameters.AddWithValue("@Score", item.ExamScore);
                                    cmd.Parameters.AddWithValue("@AttendanceScore", frm.AttendanceScore);
                                    decimal attendanceComponent = ConvertAttendanceToWeightedPercent(frm.AttendanceScore);
                                    decimal autoFinal = (item.ExamScore * EXAM_WEIGHT) + attendanceComponent;
                                    string autoStatus = autoFinal >= PASS_MARK ? "Completed" : "Incomplete";
                                    cmd.Parameters.AddWithValue("@Status", autoStatus);
                                    cmd.Parameters.AddWithValue("@Comments",
                                        string.IsNullOrWhiteSpace(frm.Comments) ? (object)DBNull.Value : frm.Comments);
                                    cmd.Parameters.AddWithValue("@EvaluationDate", DateTime.Today);
                                    cmd.ExecuteNonQuery();
                                }
                            }

                            tran.Commit();
                        }
                        catch
                        {
                            tran.Rollback();
                            throw;
                        }
                    }

                    LoadEvaluations();
                    ClearGridSelection();
                    MessageBox.Show(
                        $"{frm.SelectedStudentName} was evaluated successfully for all enrolled subjects in {frm.SelectedTerm}.",
                        "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private int GetSelectedStudentId()
        {
            if (dgvEvaluations.SelectedRows.Count == 0) return 0;
            object value = dgvEvaluations.SelectedRows[0].Cells["StudentID"].Value;
            return value != null && value != DBNull.Value ? Convert.ToInt32(value) : 0;
        }

        private string GetSelectedTerm()
        {
            if (dgvEvaluations.SelectedRows.Count == 0) return "";
            return dgvEvaluations.SelectedRows[0].Cells["Term"].Value?.ToString() ?? "";
        }

        private DataTable LoadSelectedStudentEvaluationDetails(int studentId, string term)
        {
            const string query = @"
SELECT
    sub.SubjectName,
    ev.Score AS ExamScore,
    CAST(ROUND(CAST(
        CASE
            WHEN ev.AttendanceScore > 10 THEN 10
            WHEN ev.AttendanceScore < 0 THEN 0
            ELSE ev.AttendanceScore
        END
    AS decimal(10,2)), 2) AS decimal(10,2)) AS AttendanceScore,
    CAST(ROUND(
        (ev.Score * 0.7) +
        ((CASE
            WHEN ev.AttendanceScore > 10 THEN 10
            WHEN ev.AttendanceScore < 0 THEN 0
            ELSE ev.AttendanceScore
        END * 10) * 0.3)
    , 2) AS decimal(10,2)) AS FinalScore,
    CASE
        WHEN ((ev.Score * 0.7) + ((CASE
            WHEN ev.AttendanceScore > 10 THEN 10
            WHEN ev.AttendanceScore < 0 THEN 0
            ELSE ev.AttendanceScore
        END * 10) * 0.3)) >= 50 THEN 'PASSED'
        ELSE 'FAILED'
    END AS Remark,
    ev.Status,
    ev.Comments
FROM Evaluations ev
INNER JOIN Enrollments e ON ev.EnrollmentID = e.EnrollmentID
INNER JOIN Subjects sub ON e.SubjectID = sub.SubjectID
WHERE e.StudentID = @StudentID
  AND e.Term = @Term
ORDER BY sub.SubjectName";

            return DbHelper.ExecuteQuery(query, new[]
            {
                new SqlParameter("@StudentID", studentId),
                new SqlParameter("@Term", term)
            });
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {

            if (dgvEvaluations.SelectedRows.Count == 0) return;

            DataGridViewRow row = dgvEvaluations.SelectedRows[0];
            int studentId = GetSelectedStudentId();
            string term = GetSelectedTerm();
            string student = row.Cells["StudentName"].Value?.ToString() ?? "";
            string currentClass = row.Cells["Class"].Value?.ToString() ?? "";

            decimal curExam = 0m;
            decimal curAttendance = 0m;
            string curComments = "";

            if (_evaluationData != null)
            {
                string filter = $"StudentID = {studentId} AND Term = '{term.Replace("'", "''")}'";
                DataRow[] found = _evaluationData.Select(filter);

                if (found.Length > 0)
                {
                    DataRow dr = found[0];
                    curExam = dr["ExamScore"] != DBNull.Value
                                    ? Convert.ToDecimal(dr["ExamScore"]) : 0m;
                    curAttendance = dr["AttendanceScore"] != DBNull.Value
                                    ? ClampAttendanceScore(Convert.ToDecimal(dr["AttendanceScore"])) : 0m;
                    curComments = dr["Comments"]?.ToString() ?? "";
                }
            }

            // Declare freshExam here so it's accessible inside lambda AND after ShowDialog
            decimal freshExam = 0m;

            using (var editFrm = new Form())
            {
                editFrm.Text = $"Edit — {student}  ({term})";
                editFrm.Size = new Size(490, 400);
                editFrm.StartPosition = FormStartPosition.CenterParent;
                editFrm.FormBorderStyle = FormBorderStyle.FixedDialog;
                editFrm.MaximizeBox = false;
                editFrm.BackColor = Color.White;

                const int LX = 20, IX = 195, LW = 165;
                int y = 20;

                void AddLbl(string text) => editFrm.Controls.Add(new Label
                {
                    Text = text,
                    Location = new Point(LX, y + 4),
                    Size = new Size(LW, 20),
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold)
                });

                AddLbl("Student :");
                editFrm.Controls.Add(new Label
                {
                    Text = $"{student}   |   {currentClass}   |   {term}",
                    Location = new Point(IX, y + 4),
                    Size = new Size(270, 20),
                    Font = new Font("Segoe UI", 9f)
                });
                y += 42;

                AddLbl("Avg Exam (70%) :");
                editFrm.Controls.Add(new Label
                {
                    Text = $"{curExam:0.##}%  (auto-calculated from ucScore)",
                    Location = new Point(IX, y + 4),
                    Size = new Size(260, 20),
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                    ForeColor = Color.SteelBlue
                });
                y += 42;

                AddLbl("Attendance (0 - 10) :");
                var nudAtt = new NumericUpDown
                {
                    Location = new Point(IX, y),
                    Size = new Size(110, 26),
                    Minimum = 0,
                    Maximum = MAX_ATTENDANCE_SCORE,
                    DecimalPlaces = 2,
                    Value = curAttendance
                };
                editFrm.Controls.Add(nudAtt);
                y += 46;

                var lblAutoStatus = new Label
                {
                    Location = new Point(IX, y + 4),
                    Size = new Size(150, 20),
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold)
                };
                editFrm.Controls.Add(lblAutoStatus);
                y += 46;

                var lblFinal = new Label
                {
                    Location = new Point(LX, y),
                    Size = new Size(440, 26),
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
                };
                editFrm.Controls.Add(lblFinal);

                void UpdatePreview()
                {
                    decimal attendanceComponent = ConvertAttendanceToWeightedPercent(nudAtt.Value);
                    decimal final = (curExam * EXAM_WEIGHT) + attendanceComponent;
                    bool passed = final >= PASS_MARK;

                    lblAutoStatus.Text = passed ? "Completed" : "Incomplete";
                    lblAutoStatus.ForeColor = passed ? Color.DarkGreen : Color.DarkRed;

                    lblFinal.Text =
                        $"Exam {curExam:0.##} × 70%  +  Att {nudAtt.Value:0.##} × 30%  =  " +
                        $"Final Score: {final:0.##}%     |     " +
                        (passed ? "PASSED" : "FAILED") +
                        $"   |   Auto Status: {(passed ? "Completed" : "Incomplete")}";
                    lblFinal.ForeColor = passed ? Color.DarkGreen : Color.DarkRed;
                }

                nudAtt.ValueChanged += (s, ev) => UpdatePreview();
                UpdatePreview();
                y += 40;

                AddLbl("Status :");

                AddLbl("Comments :");
                var txtC = new TextBox
                {
                    Location = new Point(IX, y),
                    Size = new Size(255, 55),
                    Multiline = true,
                    Text = curComments
                };
                editFrm.Controls.Add(txtC);
                y += 68;

                editFrm.Controls.Add(new Label
                {
                    Text = "Exam score is always refreshed from ucScore on save.",
                    Location = new Point(LX, y),
                    Size = new Size(440, 18),
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Italic),
                    ForeColor = Color.DimGray
                });
                y += 32;

                var btnUpd = new Button
                {
                    Text = "Save",
                    Location = new Point(IX, y),
                    Size = new Size(100, 32),
                    BackColor = Color.SteelBlue,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat
                };
                btnUpd.FlatAppearance.BorderSize = 0;

                var btnCnc = new Button
                {
                    Text = "Cancel",
                    Location = new Point(IX + 115, y),
                    Size = new Size(85, 32),
                    BackColor = Color.DimGray,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    DialogResult = DialogResult.Cancel
                };
                btnCnc.FlatAppearance.BorderSize = 0;

                editFrm.Controls.Add(btnUpd);
                editFrm.Controls.Add(btnCnc);
                editFrm.CancelButton = btnCnc;

                bool saved = false;
                btnUpd.Click += (s, ev) =>
                {
                    try
                    {
                        // RECALCULATE fresh exam score from Scores table BEFORE computing Status
                        object freshExamObj = DbHelper.ExecuteScalar(@"
                            SELECT CAST(ROUND(
                                ISNULL(AVG(CAST(sc.Score AS decimal(10,2))), 0)
                            , 2) AS decimal(10,2))
                            FROM Scores sc
                            WHERE sc.StudentID = @sid
                              AND sc.SubjectID IN (
                                  SELECT SubjectID FROM Enrollments
                                  WHERE StudentID = @sid AND Term = @term
                              )",
                            new[] {
                                new SqlParameter("@sid", studentId),
                                new SqlParameter("@term", term)
                            });

                        // Assign to outer-scope variable so it's available after ShowDialog
                        freshExam = freshExamObj != null && freshExamObj != DBNull.Value
                            ? Convert.ToDecimal(freshExamObj) : 0m;

                        const string updateSql = @"
                            UPDATE ev
                            SET
                                Score           = scoreData.CalculatedExamScore,
                                AttendanceScore = @AttendanceScore,
                                Status          = @Status,
                                Comments        = @Comments,
                                EvaluationDate  = @EvaluationDate
                            FROM Evaluations ev
                            INNER JOIN Enrollments e ON ev.EnrollmentID = e.EnrollmentID
                            CROSS APPLY
                            (
                                SELECT CAST(ROUND(
                                    ISNULL(AVG(CAST(sc.Score AS decimal(10,2))), 0)
                                , 2) AS decimal(10,2)) AS CalculatedExamScore
                                FROM Scores sc
                                WHERE sc.StudentID = e.StudentID
                                  AND sc.SubjectID = e.SubjectID
                            ) scoreData
                            WHERE e.StudentID = @StudentID
                              AND e.Term      = @Term";

                        DbHelper.ExecuteNonQuery(updateSql, new[]
                        {
                            new SqlParameter("@AttendanceScore", nudAtt.Value),
                            new SqlParameter("@Status", ((freshExam * EXAM_WEIGHT) + ConvertAttendanceToWeightedPercent(nudAtt.Value)) >= PASS_MARK
                                        ? "Completed"
                                        : "Incomplete"),
                            new SqlParameter("@Comments",
                                string.IsNullOrWhiteSpace(txtC.Text)
                                ? (object)DBNull.Value
                                : txtC.Text.Trim()),
                            new SqlParameter("@EvaluationDate",  DateTime.Today),
                            new SqlParameter("@StudentID",       studentId),
                            new SqlParameter("@Term",            term)
                        });

                        saved = true;
                        editFrm.DialogResult = DialogResult.OK;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error updating: " + ex.Message,
                            "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };

                if (editFrm.ShowDialog() != DialogResult.OK || !saved) return;

                LoadEvaluations();
                ClearGridSelection();

                // NOW freshExam is in scope — declared before the using block
                decimal savedFinal = (freshExam * EXAM_WEIGHT) + ConvertAttendanceToWeightedPercent(nudAtt.Value);
                bool savedPassed = savedFinal >= PASS_MARK;
                MessageBox.Show(
                    $"Evaluation updated successfully.\n\n" +
                    $"Student       : {student}\n" +
                    $"Term          : {term}\n" +
                    $"═══════════════════════════════\n" +
                    $"Avg Exam Score    : {freshExam:0.##}  x 70% = {freshExam * EXAM_WEIGHT:0.##}\n" +
                    $"Attendance Score  : {nudAtt.Value:0.##}/10 x 30% = {ConvertAttendanceToWeightedPercent(nudAtt.Value):0.##}\n" +
                    $"═══════════════════════════════\n" +
                    $"Final Score   : {savedFinal:0.##}%\n" +
                    $"Result        : {(savedPassed ? "PASSED" : "FAILED")}",
                    "Evaluation Saved",
                    MessageBoxButtons.OK,
                    savedPassed ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            }
        }

        private static decimal ClampAttendanceScore(decimal attendanceScore)
        {
            if (attendanceScore < 0m) return 0m;
            if (attendanceScore > MAX_ATTENDANCE_SCORE) return MAX_ATTENDANCE_SCORE;
            return attendanceScore;
        }

        private static decimal ConvertAttendanceToWeightedPercent(decimal attendanceScore)
        {
            decimal normalizedAttendance = ClampAttendanceScore(attendanceScore) * 10m;
            return normalizedAttendance * ATTENDANCE_WEIGHT;
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (UserRole != "Admin")
            {
                MessageBox.Show("You do not have permission to delete records.",
                    "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (dgvEvaluations.SelectedRows.Count == 0) return;

            DataGridViewRow row = dgvEvaluations.SelectedRows[0];
            int studentId = GetSelectedStudentId();
            string term = GetSelectedTerm();
            string student = row.Cells["StudentName"].Value?.ToString() ?? "";

            if (MessageBox.Show(
                $"Delete evaluation batch?\n\nStudent : {student}\nTerm : {term}",
                "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            try
            {
                const string delete = @"
DELETE ev
FROM Evaluations ev
INNER JOIN Enrollments e ON ev.EnrollmentID = e.EnrollmentID
WHERE e.StudentID = @StudentID
  AND e.Term = @Term";

                DbHelper.ExecuteNonQuery(delete, new[]
                {
                    new SqlParameter("@StudentID", studentId),
                    new SqlParameter("@Term", term)
                });

                LoadEvaluations();
                ClearGridSelection();
                MessageBox.Show("Evaluation batch deleted.", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            _loading = true;
            cmbFilterStudent.SelectedIndex = 0;
            cmbFilterSubject.SelectedIndex = 0;
            _loading = false;
            LoadEvaluations();
            ClearGridSelection();
        }

        private void btnPrint_Click(object sender, EventArgs e)
        {
            if (dgvEvaluations.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select an evaluation record to print.",
                    "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                DataGridViewRow row = dgvEvaluations.SelectedRows[0];
                int studentId = GetSelectedStudentId();
                string term = GetSelectedTerm();
                DataTable details = LoadSelectedStudentEvaluationDetails(studentId, term);
                if (details.Rows.Count == 0)
                {
                    MessageBox.Show("No evaluation details were found for printing.",
                        "Print", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (var tempGrid = new DataGridView())
                {
                    tempGrid.AutoGenerateColumns = true;
                    tempGrid.DataSource = details;
                    if (tempGrid.Columns.Contains("Status")) tempGrid.Columns["Status"].Visible = false;
                    if (tempGrid.Columns.Contains("Comments")) tempGrid.Columns["Comments"].Visible = false;

                    if (!GridPrintHelper.HasPrintableContent(tempGrid))
                    {
                        MessageBox.Show("No printable evaluation details were found.",
                            "Print", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    string title = $"Evaluation Report - {row.Cells["StudentName"].Value} - {term}";
                    new GridPrintHelper(title, tempGrid).ShowPreview();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error preparing print preview: " + ex.Message,
                    "Print Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}