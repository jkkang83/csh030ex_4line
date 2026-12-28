using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using Detail = FAutoLearn.FZMath.FiducialProfileDetail;

namespace CSH030Ex
{
    // These objects are published after measurement and never mutated by the viewer.
    public sealed class FiducialMarkSnapshot
    {
        public Detail Detail;
        public byte[] Pixels;
        public int Width, Height;
    }

    public sealed class FiducialFrameSnapshot
    {
        public int Frame;
        public double Score;
        public string ScoreLog;
        public long Sequence;
        public Rectangle[] HitRegions = new Rectangle[5];
        public FiducialMarkSnapshot[][] Views = { new FiducialMarkSnapshot[5], new FiducialMarkSnapshot[5] };
    }

    public sealed class F_FiducialProfileView : Form
    {
        readonly ComboBox markBox = new ComboBox(), viewBox = new ComboBox();
        readonly Label frameLabel = new Label(), stateLabel = new Label();
        readonly TextBox scoreText = new TextBox();
        readonly PictureBox picture = new PictureBox();
        readonly Chart chart = new Chart(), zoom = new Chart();
        readonly DataGridView edges = NewGrid(), intervals = NewGrid(), lines = NewGrid();
        FiducialFrameSnapshot frame;
        FiducialMarkSnapshot item;
        Detail detail;
        bool loading;
        double selectedStart = double.NaN, selectedEnd = double.NaN;
        readonly Color blue = Color.FromArgb(0, 85, 165), red = Color.FromArgb(196, 60, 50);
        readonly List<int> peaks = new List<int>();
        readonly HashSet<int> additionalPeakCandidates = new HashSet<int>();
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public F_FiducialProfileView()
        {
            Text = "FidScore Profile Inspector";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(1280, 860); MinimumSize = new Size(1000, 720);
            Font = new Font("Malgun Gothic", 9F);
            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(8) };
            frameLabel.AutoSize = true; frameLabel.Padding = new Padding(0, 4, 12, 0);
            markBox.DropDownStyle = viewBox.DropDownStyle = ComboBoxStyle.DropDownList;
            markBox.Width = 90; viewBox.Width = 150;
            for (int i = 1; i <= 5; i++) markBox.Items.Add("M" + i);
            viewBox.Items.AddRange(new object[] { "Main / 주", "Auxiliary / 보조" });
            var save = new Button { Text = "CSV 저장", AutoSize = true };
            var reset = new Button { Text = "전체 프로파일", AutoSize = true };
            toolbar.Controls.AddRange(new Control[] { frameLabel, markBox, viewBox, save, reset });
            scoreText.Dock = DockStyle.Top; scoreText.Height = 64; scoreText.Multiline = true;
            scoreText.ReadOnly = true; scoreText.ScrollBars = ScrollBars.Vertical;
            scoreText.BackColor = Color.White; scoreText.ForeColor = blue;
            var bottom = new TabControl { Dock = DockStyle.Bottom, Height = 230 };
            foreach (var pair in new[] { Tuple.Create("에지 강도 / Index 1", edges), Tuple.Create("줄 폭·간격 / Index 2", intervals), Tuple.Create("줄별 조건 / 중복 확인", lines) })
            { var tab = new TabPage(pair.Item1); tab.Controls.Add(pair.Item2); bottom.TabPages.Add(tab); }
            var main = new SplitContainer { Dock = DockStyle.Fill, Size = new Size(1200, 500), SplitterDistance = 290, FixedPanel = FixedPanel.Panel1 };
            picture.Dock = DockStyle.Fill; picture.SizeMode = PictureBoxSizeMode.Zoom; picture.BackColor = Color.Black;
            stateLabel.Dock = DockStyle.Bottom; stateLabel.Height = 165; stateLabel.Padding = new Padding(8); stateLabel.BackColor = Color.White;
            main.Panel1.Controls.Add(picture); main.Panel1.Controls.Add(stateLabel);
            var graphs = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            graphs.RowStyles.Add(new RowStyle(SizeType.Percent, 68)); graphs.RowStyles.Add(new RowStyle(SizeType.Percent, 32));
            SetupChart(chart, "실제 미분 프로파일"); SetupChart(zoom, "선택 구간 확대 / 피크 하한 확인");
            graphs.Controls.Add(chart, 0, 0); graphs.Controls.Add(zoom, 0, 1); main.Panel2.Controls.Add(graphs);
            Controls.Add(main); Controls.Add(bottom); Controls.Add(scoreText); Controls.Add(toolbar);
            edges.Columns.Add("edge", "Edge"); edges.Columns.Add("line", "Line"); edges.Columns.Add("y", "Image Y (px)");
            edges.Columns.Add("strength", "미분 강도"); edges.Columns.Add("ratio", "평균 대비 비율"); edges.Columns.Add("limit", "기준"); edges.Columns.Add("ng", "Index 1");
            intervals.Columns.Add("interval", "구간"); intervals.Columns.Add("type", "종류 / 위치"); intervals.Columns.Add("start", "시작 Y");
            intervals.Columns.Add("end", "끝 Y"); intervals.Columns.Add("distance", "거리 (px)"); intervals.Columns.Add("ratio", "평균 대비 비율");
            intervals.Columns.Add("limit", "미달 경계 (px)"); intervals.Columns.Add("ng", "Index 2");
            foreach (string header in new[] { "Line", "현재 뷰 Index 1", "현재 뷰 Index 2", "주·보조 합집합", "줄 감점 (중복 제외)" }) lines.Columns.Add(header, header);
            markBox.SelectedIndexChanged += (s, e) => { if (!loading) { loading = true; viewBox.SelectedIndex = 0; loading = false; RefreshView(); } };
            viewBox.SelectedIndexChanged += (s, e) => { if (!loading) RefreshView(); };
            intervals.SelectionChanged += (s, e) => SelectInterval();
            edges.SelectionChanged += (s, e) => SelectEdge();
            picture.Paint += PaintOverlay;
            save.Click += (s, e) => SaveCsv(); reset.Click += (s, e) => { selectedStart = selectedEnd = double.NaN; DrawCharts(); picture.Invalidate(); };
            FormClosed += (s, e) => { frame = null; item = null; detail = null; var old = picture.Image; picture.Image = null; if (old != null) old.Dispose(); };
        }

        static DataGridView NewGrid()
        {
            return new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
                AllowUserToDeleteRows = false, RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, BackgroundColor = Color.White };
        }

        void SetupChart(Chart target, string title)
        {
            target.Dock = DockStyle.Fill; target.BackColor = Color.White;
            target.Titles.Add(title); var area = new ChartArea("Profile"); target.ChartAreas.Add(area);
            area.AxisX.Title = "영상 Y 좌표 (px)"; area.AxisY.Title = "미분 프로파일 (×1,000)";
            area.AxisX.LabelStyle.Format = "0.##"; area.AxisY.LabelStyle.Format = "0.###";
            area.AxisX.MajorGrid.LineColor = area.AxisY.MajorGrid.LineColor = Color.FromArgb(235, 239, 244);
            target.GetToolTipText += (s, e) => { if (e.HitTestResult.ChartElementType == ChartElementType.DataPoint && e.HitTestResult.Series != null)
            { var p = e.HitTestResult.Series.Points[e.HitTestResult.PointIndex]; e.Text = string.Format(Inv, "Image Y={0:F3} px\nProfile={1:F3}", p.XValue, p.YValues[0] * 1000); } };
        }

        public int SelectedMark { get { return Math.Max(0, markBox.SelectedIndex); } }

        public void ClearFrame()
        {
            loading = true;
            try
            {
                frame = null; item = null; detail = null;
                peaks.Clear(); additionalPeakCandidates.Clear();
                selectedStart = selectedEnd = double.NaN;
                edges.Rows.Clear(); intervals.Rows.Clear(); lines.Rows.Clear();
                var old = picture.Image; picture.Image = null; if (old != null) old.Dispose();
                frameLabel.Text = "현재 영상 기록 없음";
                scoreText.Text = "화면 영상이 변경되었습니다. 해당 한 장을 검사한 뒤 마크 ROI를 더블클릭해 주세요.";
                stateLabel.Text = "이전 영상의 프로파일을 보관하거나 대신 표시하지 않습니다.";
                DrawCharts(); picture.Invalidate();
            }
            finally { loading = false; }
        }

        public void SetFrame(FiducialFrameSnapshot value, int mark)
        {
            frame = value; loading = true; markBox.SelectedIndex = mark; viewBox.SelectedIndex = 0; loading = false;
            frameLabel.Text = "Frame " + value.Frame;
            scoreText.Text = string.IsNullOrEmpty(value.ScoreLog) ? "이 영상의 프로파일 기록이 없습니다. FidScore 평가를 포함하여 영상을 다시 측정해 주세요." : value.ScoreLog;
            RefreshView();
        }

        static bool Finite(double value) { return !double.IsNaN(value) && !double.IsInfinity(value); }
        static string F(double value) { return Finite(value) ? value.ToString("F4", Inv) : "N/A"; }
        bool ValidEdges { get { return detail != null && string.IsNullOrEmpty(detail.Failure) && detail.TraceEdgeCount == 8
            && detail.TraceEdges != null && detail.TraceEdges.Length >= 8 && detail.TraceStrengths != null && detail.TraceStrengths.Length == 8; } }
        double ImageY(int sample) { return detail.TraceRoiY + detail.TraceOrigin + sample; }
        double EdgeY(int index) { return detail.TraceRoiY + detail.TraceEdges[index]; }

        void RefreshView()
        {
            if (frame == null || markBox.SelectedIndex < 0 || viewBox.SelectedIndex < 0) return;
            loading = true;
            try
            {
                int mark = markBox.SelectedIndex, view = viewBox.SelectedIndex;
                item = frame.Views[view][mark]; detail = item == null ? null : item.Detail;
                selectedStart = selectedEnd = double.NaN; peaks.Clear(); additionalPeakCandidates.Clear();
                edges.Rows.Clear(); intervals.Rows.Clear(); lines.Rows.Clear();
                var old = picture.Image; picture.Image = null; if (old != null) old.Dispose();
                if (item != null && item.Pixels != null && item.Width > 0 && item.Height > 0)
                {
                    using (var mat = new OpenCvSharp.Mat(item.Height, item.Width, OpenCvSharp.MatType.CV_8UC1))
                    { mat.SetArray(item.Pixels); picture.Image = OpenCvSharp.Extensions.BitmapConverter.ToBitmap(mat); }
                }
                if (detail == null || detail.TraceProfile == null)
                {
                    stateLabel.Text = (view == 1 && mark >= 3 ? "보조 평가 대상이 아닌 마크입니다." : "프로파일 기록 없음 / " + (detail == null ? "NotCaptured" : detail.Failure))
                        + "\r\n기록 없는 값을 0 또는 정상으로 표시하지 않습니다.\r\n현재 표시한 영상 한 장만 확인합니다. 기록이 없으면 한 장을 다시 검사해 주세요.";
                    DrawCharts(); return;
                }
                for (int i = 2; i < detail.TraceProfile.Length - 2; i++) if (IsPeak(detail.TraceProfile, i)) peaks.Add(i);
                stateLabel.Text = string.Format(Inv, "{0} M{1} / ROI ({2},{3}) {4}×{5}\r\nState: {6}\r\n실제 극값 {7}개 / 기준 8개\r\n빨강: 감점 조건 / 표 행 선택: 측정 구간 확대",
                    view == 0 ? "Main" : "Auxiliary", mark + 1, detail.TraceRoiX, detail.TraceRoiY, detail.TraceRoiWidth, detail.TraceRoiHeight,
                    string.IsNullOrEmpty(detail.Failure) ? "Evaluated" : detail.Failure, peaks.Count);
                if (ValidEdges)
                {
                    double avg = detail.TraceStrengths.Sum() / 8, mean = (detail.TraceEdges[7] - detail.TraceEdges[0]) / 7;
                    for (int i = 0; i < 8; i++)
                    {
                        double ratio = detail.TraceStrengths[i] / avg; bool bad = detail.TraceStrengths[i] == 0 || ratio < .6;
                        int row = edges.Rows.Add(i + 1, "L" + (i / 2 + 1), F(EdgeY(i)), F(detail.TraceStrengths[i]), F(ratio), "< 0.6000", bad ? "NG" : "OK");
                        if (bad) edges.Rows[row].DefaultCellStyle.ForeColor = red;
                    }
                    for (int i = 0; i < 7; i++)
                    {
                        double distance = detail.TraceEdges[i + 1] - detail.TraceEdges[i]; bool bad = distance / mean < .86;
                        string type = i % 2 == 0 ? "L" + (i / 2 + 1) + " 줄 폭" : "L" + (i / 2 + 1) + "–L" + (i / 2 + 2) + " 어두운 간격";
                        int row = intervals.Rows.Add(i + 1, type, F(EdgeY(i)), F(EdgeY(i + 1)), F(distance), F(distance / mean), F(mean * .86), bad ? "NG" : "OK");
                        if (bad) intervals.Rows[row].DefaultCellStyle.ForeColor = red;
                    }
                    var main = frame.Views[0][mark]; var aux = frame.Views[1][mark];
                    int union = 0;
                    foreach (var v in new[] { main, aux }) if (v != null && v.Detail != null) union |= v.Detail.StrengthMask | v.Detail.SpacingMask;
                    for (int line = 0; line < 4; line++)
                    {
                        int bit = 1 << line;
                        int row = lines.Rows.Add("L" + (line + 1), (detail.StrengthMask & bit) != 0 ? "NG" : "OK",
                            (detail.SpacingMask & bit) != 0 ? "NG" : "OK", (union & bit) != 0 ? "NG" : "OK", (union & bit) != 0 ? "-10" : "0");
                        if ((union & bit) != 0) lines.Rows[row].DefaultCellStyle.ForeColor = red;
                    }
                }
                else stateLabel.Text += "\r\n에지 평가 미완료: 강도·간격 수치는 표시하지 않음";
                // Peak count alone does not locate the extra feature. Match the strongest peak
                // in each of the original eight edge windows, and label remaining extrema as candidates.
                if (ValidEdges)
                {
                    var assigned = new HashSet<int>();
                    for (int edge = 0; edge < 8; edge++)
                    {
                        double center = detail.TraceEdges[edge] - detail.TraceOrigin;
                        double left = edge == 0 ? center - (detail.TraceEdges[1] - detail.TraceEdges[0]) / 2
                            : (detail.TraceEdges[edge - 1] + detail.TraceEdges[edge]) / 2 - detail.TraceOrigin;
                        double right = edge == 7 ? center + (detail.TraceEdges[7] - detail.TraceEdges[6]) / 2
                            : (detail.TraceEdges[edge] + detail.TraceEdges[edge + 1]) / 2 - detail.TraceOrigin;
                        int first = (int)Math.Ceiling(Math.Max(2, left)), end = (int)Math.Ceiling(Math.Min(detail.TraceLength - 2, right));
                        int sign = edge % 2 == 0 ? 1 : -1;
                        int match = peaks.FindIndex(i => i >= first && i < end && sign * detail.TraceProfile[i] == detail.TraceStrengths[edge]);
                        if (match >= 0) assigned.Add(peaks[match]);
                    }
                    foreach (int i in peaks) if (!assigned.Contains(i)) additionalPeakCandidates.Add(i);
                    if (additionalPeakCandidates.Count > 0) stateLabel.Text += "\r\n빨간 피크: 8에지 대표값 외 추가 후보";
                }
                stateLabel.Text += "\r\n줄별 표: Index 1·2만 표시 (최종 점수는 상단 로그)";
                edges.ClearSelection(); intervals.ClearSelection(); lines.ClearSelection();
                if (ValidEdges)
                {
                    for (int i = 0; i < intervals.Rows.Count; i++)
                        if (Convert.ToString(intervals.Rows[i].Cells[7].Value, Inv) == "NG")
                        {
                            selectedStart = EdgeY(i); selectedEnd = EdgeY(i + 1);
                            stateLabel.Text += "\r\n강조 구간: " + intervals.Rows[i].Cells[1].Value + " / " + F(selectedEnd - selectedStart) + " px";
                            break;
                        }
                }
                DrawCharts();
            }
            finally { loading = false; picture.Invalidate(); }
        }

        // Diagnostic count scans the whole copied profile. The scoring counter itself remains unchanged.
        static bool IsPeak(double[] p, int i)
        {
            double v = p[i];
            if (v > 15000 && v != p[i + 1]) return v >= p[i - 2] && v >= p[i - 1] && v >= p[i + 1] && v >= p[i + 2];
            if (v < -15000 && v != p[i + 1]) return v <= p[i - 2] && v <= p[i - 1] && v <= p[i + 1] && v <= p[i + 2];
            return false;
        }

        void DrawCharts()
        {
            foreach (var target in new[] { chart, zoom })
            {
                target.Series.Clear(); var area = target.ChartAreas[0]; area.AxisX.StripLines.Clear(); area.AxisY.StripLines.Clear();
                area.AxisX.Minimum = area.AxisX.Maximum = area.AxisY.Minimum = area.AxisY.Maximum = double.NaN;
                if (detail == null || detail.TraceProfile == null) continue;
                var curve = new Series("Profile") { ChartType = SeriesChartType.Line, Color = blue, BorderWidth = 2 };
                for (int i = 0; i < detail.TraceProfile.Length; i++)
                    if (Finite(detail.TraceProfile[i])) curve.Points.AddXY(ImageY(i), detail.TraceProfile[i] / 1000);
                target.Series.Add(curve);
                foreach (double floor in new[] { -15.0, 15.0 }) area.AxisY.StripLines.Add(new StripLine { IntervalOffset = floor, StripWidth = 0, BorderWidth = 1, BorderDashStyle = ChartDashStyle.Dash, BorderColor = Color.Gray });
                if (ValidEdges)
                {
                    for (int line = 0; line < 4; line++)
                        area.AxisX.StripLines.Add(new StripLine { IntervalOffset = EdgeY(2 * line), StripWidth = EdgeY(2 * line + 1) - EdgeY(2 * line),
                            BackColor = Color.FromArgb(20, blue), Text = "L" + (line + 1), TextAlignment = StringAlignment.Center });
                }
                var marked = new Series("Extrema") { ChartType = SeriesChartType.Point, MarkerSize = 6, Color = blue };
                for (int i = 0; i < peaks.Count; i++)
                {
                    int n = marked.Points.AddXY(ImageY(peaks[i]), detail.TraceProfile[peaks[i]] / 1000);
                    marked.Points[n].Label = (i + 1).ToString(Inv); marked.Points[n].Color = additionalPeakCandidates.Contains(peaks[i]) ? red : blue;
                }
                target.Series.Add(marked);
                if (Finite(selectedStart) && Finite(selectedEnd))
                {
                    area.AxisX.StripLines.Add(new StripLine { IntervalOffset = selectedStart, StripWidth = Math.Max(.05, selectedEnd - selectedStart), BackColor = Color.FromArgb(55, red) });
                    if (target == zoom) { area.AxisX.Minimum = selectedStart - 3; area.AxisX.Maximum = selectedEnd + 3; }
                }
                else if (target == zoom && additionalPeakCandidates.Count > 0)
                {
                    int extra = additionalPeakCandidates.Min(); double value = detail.TraceProfile[extra] / 1000;
                    area.AxisX.Minimum = ImageY(extra) - 4; area.AxisX.Maximum = ImageY(extra) + 4;
                    area.AxisY.Minimum = Math.Min(value, Math.Sign(value) * 15) - 2;
                    area.AxisY.Maximum = Math.Max(value, Math.Sign(value) * 15) + 2;
                }
                area.RecalculateAxesScale();
            }
        }

        void SelectInterval()
        {
            if (loading || !ValidEdges || intervals.SelectedRows.Count == 0) return;
            int i = intervals.SelectedRows[0].Index; if (i < 0 || i >= 7) return;
            selectedStart = EdgeY(i); selectedEnd = EdgeY(i + 1); DrawCharts(); picture.Invalidate();
        }

        void SelectEdge()
        {
            if (loading || !ValidEdges || edges.SelectedRows.Count == 0) return;
            int i = edges.SelectedRows[0].Index; if (i < 0 || i >= 8) return;
            selectedStart = EdgeY(i); selectedEnd = selectedStart; DrawCharts(); picture.Invalidate();
        }

        void PaintOverlay(object sender, PaintEventArgs e)
        {
            if (picture.Image == null || detail == null) return;
            double scale = Math.Min((double)picture.ClientSize.Width / picture.Image.Width, (double)picture.ClientSize.Height / picture.Image.Height);
            float ox = (float)((picture.ClientSize.Width - picture.Image.Width * scale) / 2), oy = (float)((picture.ClientSize.Height - picture.Image.Height * scale) / 2);
            double lo = selectedStart, hi = selectedEnd;
            if (!Finite(lo) && additionalPeakCandidates.Count > 0) lo = hi = ImageY(additionalPeakCandidates.Min());
            if (!Finite(lo)) return;
            float x1 = ox + (float)(detail.TraceBandStart * scale), x2 = x1 + (float)(detail.TraceBandSize * scale);
            using (var pen = new Pen(red, 2))
            {
                float y1 = oy + (float)((lo - detail.TraceRoiY) * scale), y2 = oy + (float)((hi - detail.TraceRoiY) * scale);
                e.Graphics.DrawLine(pen, x1, y1, x2, y1); e.Graphics.DrawLine(pen, x1, y2, x2, y2);
            }
        }

        void SaveCsv()
        {
            if (detail == null || detail.TraceProfile == null) { MessageBox.Show(this, "저장할 프로파일이 없습니다."); return; }
            using (var dialog = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "Profile_Frame" + frame.Frame + "_M" + (markBox.SelectedIndex + 1) + "_" + (viewBox.SelectedIndex == 0 ? "Main" : "Aux") + ".csv" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    using (var writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true)))
                    {
                        writer.WriteLine("Record,Frame,Mark,View,SampleIndex,ImageY,DerivativeProfile,PeakOrdinal,WithinEvaluatedLength");
                        for (int i = 0; i < detail.TraceProfile.Length; i++) writer.WriteLine(string.Join(",", new[] { "Sample", frame.Frame.ToString(Inv), (markBox.SelectedIndex + 1).ToString(Inv), viewBox.SelectedIndex == 0 ? "Main" : "Auxiliary", i.ToString(Inv), ImageY(i).ToString("R", Inv), detail.TraceProfile[i].ToString("R", Inv), peaks.Contains(i) ? (peaks.IndexOf(i) + 1).ToString(Inv) : "", (i < detail.TraceLength).ToString() }));
                        foreach (var pair in new[] { Tuple.Create("Edges", edges), Tuple.Create("Intervals", intervals), Tuple.Create("Lines", lines) })
                        {
                            writer.WriteLine(); writer.WriteLine(pair.Item1);
                            writer.WriteLine(string.Join(",", pair.Item2.Columns.Cast<DataGridViewColumn>().Select(c => Csv(c.HeaderText))));
                            foreach (DataGridViewRow row in pair.Item2.Rows) writer.WriteLine(string.Join(",", row.Cells.Cast<DataGridViewCell>().Select(c => Csv(Convert.ToString(c.Value, Inv)))));
                        }
                        writer.WriteLine(); writer.WriteLine("FinalScoreLog," + Csv(frame.ScoreLog));
                    }
                }
                catch (Exception ex) { MessageBox.Show(this, "CSV 저장 실패: " + ex.Message); }
            }
        }
        static string Csv(string value) { return "\"" + (value ?? "").Replace("\"", "\"\"") + "\""; }
    }
}
