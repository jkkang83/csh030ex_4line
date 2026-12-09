using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace CSH030Ex
{
    //  CSH030Ex_Offline 전용 : 다중 BMP 마크 검출 결과의 프레임별 X/Y/Z/TX/TY/TZ 그래프
    //  휠 : X 확대/축소, Ctrl+휠 : Y 확대/축소, 더블클릭 : 원복
    class F_OfflineGraph : Form
    {
        static readonly string[] Names = { "X (um)", "Y (um)", "Z (um)", "TX (min)", "TY (min)", "TZ (min)" };
        const int SpikeWindow = 10;     //  로컬 노이즈 기준 구간 : 좌우 10 프레임
        const double SpikeK = 6.0;      //  앞뒤 보간 대비 잔차 > 6 x 로컬 σ 이면 Spike
        const double MinSigma = 0.01;   //  σ 하한 ( 표시 분해능 F2 )
        const int MedianHalf = 3;       //  중앙값 기준 : 좌우 3 프레임 ( 2~3 프레임 연속 Spike 까지 )
        const int MaxPass = 5;          //  찾은 프레임 빼고 재검사 횟수
        const double PeakRatio = 0.4;   //  묶음 안 최대 차이의 40% 미만은 오르내리는 중간 ( 표시 안 함 )
        const double EntryRatio = 0.5;  //  직전 흐름 예상값과의 차이 < 기준선 대비 차이 x 50% 이면 흐름이 이어진 것 ( Spike 아님 )
        const double NeighborRatio = 0.25;  //  양옆 잔차가 같은 방향으로 25% 이상이면 꺾임 ( Spike 아님 )
        const double KinkRatio = 2.0;       //  앞뒤 기울기 차이 >= 잔차 x 2 이면 꺾임 ( Spike 아님 )

        //  마지막 결과 보관 : 창을 닫아도 [6D Graph] 버튼으로 다시 보기
        static double[][] sValues;
        static int sCount;
        static string[] sFiles;
        static F_OfflineGraph sOpen;
        static string[] sCsv;           //  ActroRawData 형식 CSV ( SetLast 시점 스냅샷 )

        //  차트별 데이터 ( chart.Tag )
        class ChartInfo
        {
            public string Name;
            public double[] V;
            public bool[] Fail;
            public double[] Full;       //  확대/축소 한계 : X min, X max, Y min, Y max
            public StripLine Mark;      //  툴팁 대상 frame 표시선
        }

        readonly List<Chart> mCharts = new List<Chart>();
        readonly ToolTip mTip = new ToolTip();
        readonly string[] mFiles;
        int mTipIndex = -1;
        Chart mTipChart = null;

        public static void SetLast(double[][] values, int count, string[] files)
        {
            sValues = values;
            sCount = count;
            sFiles = files;
            sCsv = BuildActroRawData(count);
            if (sOpen != null && !sOpen.IsDisposed)
                sOpen.Close();                              //  이전 결과 창은 닫음
        }

        public static void ShowLast(IWin32Window owner)
        {
            if (sValues == null)
            {
                MessageBox.Show("표시할 결과가 없습니다.\r\nLoad BMP Find Marks 로 BMP 를 2장 이상 로드하세요.");
                return;
            }
            if (sOpen != null && !sOpen.IsDisposed)
            {
                if (sOpen.WindowState == FormWindowState.Minimized)
                    sOpen.WindowState = FormWindowState.Normal;
                sOpen.Activate();
                return;
            }
            sOpen = new F_OfflineGraph(sValues, sCount, sFiles);
            sOpen.Show(owner);
        }

        F_OfflineGraph(double[][] values, int count, string[] files)
        {
            Text = OfflineMode.TitleTag + "6D per Frame (" + count + " frames)";
            Size = new Size(1400, 900);
            StartPosition = FormStartPosition.CenterScreen;
            mFiles = files;

            //  검출 실패 프레임 : 6 축 모두 0
            bool[] fail = new bool[count];
            for (int i = 0; i < count; i++)
                fail[i] = Enumerable.Range(0, 6).All(k => values[k][i] == 0);

            TableLayoutPanel tlp = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3 };
            for (int c = 0; c < 2; c++) tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            for (int r = 0; r < 3; r++) tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));

            for (int k = 0; k < 6; k++)
            {
                Chart chart = MakeChart(Names[k], values[k], fail, count);
                mCharts.Add(chart);
                tlp.Controls.Add(chart, k / 3, k % 3);     //  왼쪽 열 : X/Y/Z, 오른쪽 열 : TX/TY/TZ
            }

            Panel top = new Panel { Dock = DockStyle.Top, Height = 32 };
            Button btnReset = new Button { Text = "전체 원복", Width = 100, Dock = DockStyle.Left };
            btnReset.Click += (o, e) => mCharts.ForEach(ResetZoom);
            Button btnCsv = new Button { Text = "ActroRawData 저장", Width = 140, Dock = DockStyle.Left };
            btnCsv.Click += (o, e) => SaveActroRawData(count);
            Label help = new Label { Text = "  휠 : X 확대/축소    Ctrl+휠 : Y 확대/축소    더블클릭 : 해당 그래프 원복    점에 마우스 : #인덱스 / 파일명 / 값    회색 띠 : 검출 실패",
                                     Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            top.Controls.Add(help);
            top.Controls.Add(btnCsv);       //  Dock Left : 나중에 추가한 것이 왼쪽 → [전체 원복] [ActroRawData 저장] 순
            top.Controls.Add(btnReset);

            Controls.Add(tlp);
            Controls.Add(top);
        }

        //  F_Main.MakeSaveResult 의 ActroRawData CSV 와 동일 형식
        //  ( OIS 옵션별 열 순서 / F2 / 0 → 99999 / COMP 는 0 유지 / OmmZ 부호 반전 없음 )
        static string[] BuildActroRawData(int count)
        {
            Global g = Global.GetInstance();
            S2System.Vision.MILlib cam = g.oCam[0];
            double umscale = 5.5 / Global.LensMag;
            double minscale = 180 / Math.PI * 60;
            Func<double, double> nz = v => v == 0 ? 99999 : v;
            Func<double, double, double, string> f3 = (a, b, c) => string.Format("{0:0.00},{1:0.00},{2:0.00}", a, b, c);

            List<string> lines = new List<string>();
            string head = g.m_bOISOption ? "X,Y,Z,COMP_TX,COMP_TY,COMP_TZ,TX,TY,TZ" : "X,Y,Z,TX,TY,TZ,COMP_TX,COMP_TY,COMP_TZ";
            if (g.m_bPseudoOMM) head += ",OmmX,OmmY,OmmZ,OmmTZ,OmmrX,OmmrY,OmmrZ,OmmrTZ";
            lines.Add(head);

            for (int i = 0; i < count; i++)
            {
                string xyz = f3(nz(cam.mC_pX[i] * umscale), nz(cam.mC_pY[i] * umscale), nz(cam.mC_pZ[i] * umscale));
                string t   = f3(nz(cam.mC_pTX[i] * minscale), nz(cam.mC_pTY[i] * minscale), nz(cam.mC_pTZ[i] * minscale));
                string c   = f3(cam.mPrism_pTX[i] * minscale, cam.mPrism_pTY[i] * minscale, cam.mPrism_pTZ[i] * minscale);
                string line = g.m_bOISOption ? xyz + "," + c + "," + t : xyz + "," + t + "," + c;
                if (g.m_bPseudoOMM)
                    line += "," + f3(nz(cam.mPOMM_X[i] * umscale), nz(cam.mPOMM_Y[i] * umscale), nz(cam.mPOMM_Z[i] * umscale))
                          + string.Format(",{0:0.00},", nz(cam.mPOMM_TZ[i] * minscale))
                          + f3(nz(cam.mPOMM_rX[i]), nz(cam.mPOMM_rY[i]), nz(cam.mPOMM_rZ[i]))
                          + string.Format(",{0:0.00}", nz(cam.mPOMM_rTZ[i] * minscale));
                lines.Add(line);
            }
            return lines.ToArray();
        }

        void SaveActroRawData(int count)
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "CSV(*.csv)|*.csv";
                dlg.FileName = string.Format("ActroRawData_{0}_{1}.csv", count, DateTime.Now.ToString("HHmmss"));
                if (mFiles != null && mFiles.Length > 0)
                    dlg.InitialDirectory = Path.GetDirectoryName(mFiles[0]);
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                File.WriteAllLines(dlg.FileName, sCsv);
            }
        }

        Chart MakeChart(string name, double[] v, bool[] fail, int count)
        {
            Chart chart = new Chart { Dock = DockStyle.Fill, BackColor = Color.White };
            ChartArea a = new ChartArea();
            a.AxisX.Title = "Frame";
            a.AxisX.LabelStyle.Format = "0";                        //  인덱스는 정수로만 표시
            a.AxisX.ScaleView.SmallScrollSize = 1;
            //  툴팁 대상 frame 표시선 : CursorX 는 Position 설정 시 스크롤 전 위치로 다시 그려져서 StripLine 사용
            StripLine mark = new StripLine { StripWidth = 0, BorderColor = Color.Transparent, BorderDashStyle = ChartDashStyle.Dash };
            a.AxisX.StripLines.Add(mark);
            a.AxisX.ScrollBar.ButtonStyle = ScrollBarButtonStyles.SmallScroll;     //  스크롤바 원복 버튼 제거 ( 화살표만 )
            a.AxisY.ScrollBar.ButtonStyle = ScrollBarButtonStyles.SmallScroll;
            a.AxisY.IsStartedFromZero = false;
            a.AxisY.LabelStyle.Format = "F2";
            a.AxisX.MajorGrid.LineColor = Color.Gainsboro;
            a.AxisY.MajorGrid.LineColor = Color.Gainsboro;
            chart.ChartAreas.Add(a);

            Series s = new Series { ChartType = SeriesChartType.Line, Color = Color.SteelBlue, BorderWidth = 1,
                                    MarkerStyle = MarkerStyle.Circle, MarkerSize = 3, MarkerColor = Color.SteelBlue };
            s.EmptyPointStyle.Color = Color.Transparent;            //  검출 실패 구간은 선을 끊음
            s.EmptyPointStyle.MarkerStyle = MarkerStyle.None;
            List<int> fails = new List<int>();
            for (int i = 0; i < count; i++)
            {
                int pi = s.Points.AddXY(i, fail[i] ? 0 : v[i]);
                if (fail[i])
                {
                    s.Points[pi].IsEmpty = true;
                    a.AxisX.StripLines.Add(new StripLine { IntervalOffset = i - 0.5, StripWidth = 1, BackColor = Color.FromArgb(70, Color.Gray) });
                    fails.Add(i);
                }
            }
            chart.Series.Add(s);

            chart.Titles.Add(new Title(name, Docking.Top, new Font("Arial", 10, FontStyle.Bold), Color.Black));
            if (fails.Count > 0)
                chart.Titles.Add(new Title("검출실패 " + fails.Count + " : " + IndexList(fails), Docking.Top, new Font("Arial", 8, FontStyle.Bold), Color.DimGray));

            //  전체 범위 ( 확대/축소 한계 ) : X, Y ( 검출 실패 제외 )
            double[] ok = Enumerable.Range(0, count).Where(i => !fail[i]).Select(i => v[i]).ToArray();
            chart.Tag = new ChartInfo
            {
                Name = name,
                Mark = mark,
                V = v,
                Fail = fail,
                Full = new double[] { 0, Math.Max(1, count - 1), ok.Length > 0 ? ok.Min() : 0, ok.Length > 0 ? ok.Max() : 0 }
            };

            chart.MouseEnter += (o, e) => chart.Focus();          //  휠 이벤트 수신용
            chart.MouseWheel += Chart_MouseWheel;
            chart.MouseDoubleClick += (o, e) => ResetZoom(chart);
            chart.MouseMove += Chart_MouseMove;
            chart.MouseLeave += (o, e) => HideTip(chart);
            return chart;
        }

        //  마우스 위치에서 가장 가까운 frame 의 #인덱스 / 파일명 / 값 툴팁
        void Chart_MouseMove(object sender, MouseEventArgs e)
        {
            Chart chart = (Chart)sender;
            ChartArea a = chart.ChartAreas[0];
            ChartInfo ci = (ChartInfo)chart.Tag;
            int i;
            double y;
            try
            {
                i = (int)Math.Round(a.AxisX.PixelPositionToValue(e.X));
                y = a.AxisY.PixelPositionToValue(e.Y);
            }
            catch { return; }

            bool inside = i >= 0 && i < ci.V.Length
                       && i >= a.AxisX.ScaleView.ViewMinimum && i <= a.AxisX.ScaleView.ViewMaximum
                       && y >= a.AxisY.ScaleView.ViewMinimum && y <= a.AxisY.ScaleView.ViewMaximum;
            if (!inside)
            {
                HideTip(chart);
                return;
            }
            if (i == mTipIndex && chart == mTipChart)       //  같은 frame : 다시 그리지 않음 ( 깜빡임 방지 )
                return;

            if (mTipChart != null && mTipChart != chart)
                HideTip(mTipChart);
            mTipIndex = i;
            mTipChart = chart;
            ci.Mark.IntervalOffset = i;
            ci.Mark.BorderColor = Color.OrangeRed;
            string text = ci.Fail[i] ? "#" + i + "  " + FileName(i) + "\n검출 실패" : Tip(i, ci.Name, ci.V[i]);
            mTip.Show(text, chart, e.X + 15, e.Y + 15);
        }

        void HideTip(Chart chart)
        {
            mTip.Hide(chart);
            ((ChartInfo)chart.Tag).Mark.BorderColor = Color.Transparent;
            if (chart == mTipChart)
            {
                mTipChart = null;
                mTipIndex = -1;
            }
        }

        static string IndexList(List<int> idx)
        {
            return string.Join(", ", idx.Take(10).Select(i => "#" + i)) + (idx.Count > 10 ? " ..." : "");
        }

        string FileName(int i)
        {
            return (mFiles != null && i < mFiles.Length) ? Path.GetFileName(mFiles[i]) : "";
        }

        string Tip(int i, string name, double v)
        {
            return "#" + i + "  " + FileName(i) + "\n" + name + " = " + v.ToString("F3");
        }

        void Chart_MouseWheel(object sender, MouseEventArgs e)
        {
            Chart chart = (Chart)sender;
            ChartArea a = chart.ChartAreas[0];
            double[] full = ((ChartInfo)chart.Tag).Full;
            bool isY = (ModifierKeys & Keys.Control) != 0;
            Axis ax = isY ? a.AxisY : a.AxisX;
            double fMin = isY ? full[2] : full[0];
            double fMax = isY ? full[3] : full[1];
            if (fMax <= fMin) return;

            double pos;
            try { pos = ax.PixelPositionToValue(isY ? e.Y : e.X); }
            catch { return; }

            double min = ax.ScaleView.ViewMinimum, max = ax.ScaleView.ViewMaximum;
            double f = e.Delta > 0 ? 0.8 : 1.25;
            pos = Math.Max(min, Math.Min(max, pos));
            double nMin = Math.Max(fMin, pos - (pos - min) * f);
            double nMax = Math.Min(fMax, pos + (max - pos) * f);
            if (!isY)                                   //  X 는 정수 frame 범위
            {
                nMin = Math.Floor(nMin);
                nMax = Math.Ceiling(nMax);
            }

            if (nMax - nMin >= (fMax - fMin) * 0.999)
            {
                ax.ScaleView.ZoomReset(0);
                if (!isY) ax.Interval = 0;              //  자동
            }
            else if (isY || nMax - nMin >= 5)           //  X 는 최소 5 프레임까지만 확대
            {
                ax.ScaleView.Zoom(nMin, nMax);
                if (!isY) ax.Interval = NiceInterval(nMax - nMin);
            }
        }

        //  약 8 칸이 되는 정수 눈금 간격 ( 1, 2, 5, 10, 20, 50 ... )
        static double NiceInterval(double span)
        {
            double raw = span / 8;
            if (raw <= 1) return 1;
            double p = Math.Pow(10, Math.Floor(Math.Log10(raw)));
            foreach (double m in new double[] { 1, 2, 5, 10 })
                if (m * p >= raw) return m * p;
            return 10 * p;
        }

        static void ResetZoom(Chart chart)
        {
            chart.ChartAreas[0].AxisX.ScaleView.ZoomReset(0);
            chart.ChartAreas[0].AxisY.ScaleView.ZoomReset(0);
            chart.ChartAreas[0].AxisX.Interval = 0;     //  자동
        }

        //  Spike : 1) 중앙값 기준 ( 연속 프레임 Spike ) → 2) 앞뒤 보간 기준 ( 이동 중 한 프레임 Spike )
        static List<int> FindSpikes(double[] v, bool[] fail, int n)
        {
            bool[] use = new bool[n];
            for (int i = 0; i < n; i++) use[i] = !fail[i];
            SortedSet<int> hit = new SortedSet<int>();

            //  1) 찾은 프레임은 빼고 다시 검사
            for (int p = 0; p < MaxPass; p++)
            {
                List<int> found = FindByMedian(v, use, n);
                if (found.Count == 0) break;
                foreach (int i in found) { hit.Add(i); use[i] = false; }
            }

            //  연속 프레임 묶음 ( 검출 실패 프레임은 건너서 이어짐 )
            List<int> valid = Enumerable.Range(0, n).Where(i => !fail[i]).ToList();
            List<int> clean = valid.Where(i => !hit.Contains(i)).ToList();
            List<List<int>> groups = new List<List<int>>();
            foreach (int i in hit)
            {
                List<int> last = groups.Count > 0 ? groups[groups.Count - 1] : null;
                if (last != null && valid.IndexOf(i) == valid.IndexOf(last[last.Count - 1]) + 1) last.Add(i);
                else groups.Add(new List<int> { i });
            }

            SortedSet<int> result = new SortedSet<int>();
            HashSet<int> spikeFrames = new HashSet<int>();
            foreach (List<int> g in groups)
            {
                //  기준선 : 묶음 양옆 정상 프레임을 잇는 직선 ( 양끝 프레임은 1단계에서 안 잡히므로 항상 있음 )
                int li = clean.FindLastIndex(i => i < g[0]);
                int ri = clean.FindIndex(i => i > g[g.Count - 1]);
                int L = clean[li], R = clean[ri];
                double[] dev = new double[g.Count];
                double mx = 0;
                for (int k = 0; k < g.Count; k++)
                {
                    dev[k] = v[g[k]] - (v[L] + (v[R] - v[L]) * (g[k] - L) / (double)(R - L));
                    mx = Math.Max(mx, Math.Abs(dev[k]));
                }

                //  양옆 프레임당 이동량
                //  왼쪽 : L 바로 앞 프레임 기준 ( 앞에서 Spike 로 확정된 프레임과 그 바로 다음 회복 프레임은 건너뜀 )
                int pi = valid.FindLastIndex(i => i < L && !spikeFrames.Contains(i) && !spikeFrames.Contains(i - 1));
                double vL = pi >= 0 ? (v[L] - v[valid[pi]]) / (L - valid[pi]) : 0;
                double speed = Math.Abs(vL);
                if (ri + 1 < clean.Count) speed = Math.Max(speed, Math.Abs(v[clean[ri + 1]] - v[R]) / (clean[ri + 1] - R));

                //  직전 흐름을 이어서 예상한 값과 비교 : Spike 는 갑자기 벗어남
                double jump = Math.Abs(v[g[0]] - (v[L] + vL * (g[0] - L)));
                bool smooth = jump < EntryRatio * Math.Abs(dev[0]);

                //  이동량 이하 또는 흐름이 이어짐 : 정지 시 오버슈트 / 흔들림 → Spike 아님 ( 2단계 검사로 돌려놓음 )
                if (mx <= speed || smooth)
                {
                    foreach (int i in g) use[i] = true;
                    continue;
                }

                //  최대 차이의 PeakRatio 이상만 표시 ( 오르내리는 중간 프레임 제외 )
                for (int k = 0; k < g.Count; k++)
                {
                    spikeFrames.Add(g[k]);
                    if (Math.Abs(dev[k]) >= PeakRatio * mx) result.Add(g[k]);
                }
            }

            //  2) Spike 묶음 옆은 제외 ( 빈 구간 보간 오차로 정상 프레임 오검출 방지 )
            foreach (int i in FindByInterp(v, use, n, spikeFrames)) result.Add(i);
            return result.ToList();
        }

        //  앞뒤 3 프레임 중앙값 대비 차이 > SpikeK x 로컬 노이즈 ( 2차 차분 MAD )
        //  일정한 이동 / 꺾임 구간은 중앙값 = 자기 값 → 오검출 없음
        static List<int> FindByMedian(double[] v, bool[] use, int n)
        {
            List<int> idx = new List<int>();
            List<int> ok = Enumerable.Range(0, n).Where(i => use[i]).ToList();
            int m = ok.Count;
            if (m < 3) return idx;
            double[] x = ok.Select(i => v[i]).ToArray();

            double[] d2 = new double[m];    //  |2차 차분|
            double[] ri = new double[m];    //  |앞뒤 보간 대비 차이|
            for (int j = 1; j < m - 1; j++)
            {
                d2[j] = Math.Abs(x[j - 1] - 2 * x[j] + x[j + 1]);
                ri[j] = Math.Abs(x[j] - (x[j - 1] + (x[j + 1] - x[j - 1]) * (ok[j] - ok[j - 1]) / (double)(ok[j + 1] - ok[j - 1])));
            }

            double[] score = new double[m];
            //  노이즈 하한 : 축 전체 2차 차분 MAD ( 국부 구간이 우연히 매끈할 때 과민 방지 )
            double floor = Math.Max(1.4826 * Median(d2, 1, m - 2) / Math.Sqrt(6), MinSigma);
            for (int j = 1; j < m - 1; j++)
            {
                int h = Math.Min(MedianHalf, Math.Min(j, m - 1 - j));   //  양끝은 창을 대칭으로 줄임
                double res = x[j] - Median(x, j - h, j + h);
                double sigma = Math.Max(1.4826 * Median(d2, Math.Max(1, j - SpikeWindow), Math.Min(m - 2, j + SpikeWindow)) / Math.Sqrt(6), floor);
                score[j] = Math.Abs(res) / sigma;
            }

            for (int j = 1; j < m - 1; j++)
            {
                if (score[j] <= SpikeK) continue;
                //  붙어 있는 후보 중 앞뒤 보간에서 더 크게 벗어난 쪽 먼저 ( 나머지는 다음 검사에서 )
                if (score[j - 1] > SpikeK && ri[j - 1] > ri[j]) continue;
                if (score[j + 1] > SpikeK && ri[j + 1] > ri[j]) continue;
                idx.Add(ok[j]);
            }
            return idx;
        }

        //  앞뒤 정상 프레임을 잇는 직선 대비 잔차가 로컬 노이즈의 SpikeK 배 초과 ( 기존 판정 )
        static List<int> FindByInterp(double[] v, bool[] use, int n, HashSet<int> skip)
        {
            List<int> idx = new List<int>();
            List<int> ok = Enumerable.Range(0, n).Where(i => use[i]).ToList();
            int m = ok.Count;
            if (m < 3) return idx;

            //  보간 잔차 ( 이동 구간의 기울기 영향 제거, 검출 실패 프레임은 건너뜀 )
            //  rs : 부호 있는 잔차, r : 절대값
            double[] rs = new double[m];
            double[] r = new double[m];
            for (int j = 1; j < m - 1; j++)
            {
                int x0 = ok[j - 1], x1 = ok[j], x2 = ok[j + 1];
                double expect = v[x0] + (v[x2] - v[x0]) * (x1 - x0) / (double)(x2 - x0);
                rs[j] = v[x1] - expect;
                r[j] = Math.Abs(rs[j]);
            }

            //  노이즈 하한 : 축 전체 보간 잔차 MAD ( 국부 구간이 우연히 매끈할 때 과민 방지 )
            double floor = Math.Max(1.4826 * Median(r, 1, m - 2), MinSigma);

            for (int j = 2; j < m - 2; j++)
            {
                //  1단계 Spike 가 앞뒤 2 프레임 안에 있으면 건너뜀 ( 기울기 계산에 쓰임 )
                if (skip.Any(s => s > ok[j - 2] && s < ok[j + 2])) continue;

                //  로컬 노이즈 σ = 1.4826 x MAD ( 좌우 SpikeWindow, 자신 제외 )
                List<double> nb = new List<double>();
                for (int q = Math.Max(1, j - SpikeWindow); q <= Math.Min(m - 2, j + SpikeWindow); q++)
                    if (q != j) nb.Add(r[q]);
                if (nb.Count == 0) continue;
                double sigma = Math.Max(1.4826 * Median(nb.ToArray(), 0, nb.Count - 1), floor);

                //  이웃보다 큰 점만 ( Spike 하나에 이웃까지 연쇄 검출 방지 )
                if (!(r[j] > SpikeK * sigma && r[j] >= r[j - 1] && r[j] >= r[j + 1]))
                    continue;

                //  꺾임 제외 : Spike 는 양옆이 반대 방향, 꺾이는 구간은 양옆도 같은 방향으로 벗어남
                double sg = Math.Sign(rs[j]);
                if (!(rs[j - 1] * sg < NeighborRatio * r[j] && rs[j + 1] * sg < NeighborRatio * r[j]))
                    continue;

                //  꺾임 제외 2 : 앞 2 프레임 기울기와 뒤 2 프레임 기울기 차이가 잔차의 2배 이상이면 속도 변화 ( Spike 아님 )
                double sb = (v[ok[j - 1]] - v[ok[j - 2]]) / (ok[j - 1] - ok[j - 2]);
                double sa = (v[ok[j + 2]] - v[ok[j + 1]]) / (ok[j + 2] - ok[j + 1]);
                if (Math.Abs(sa - sb) >= KinkRatio * r[j]) continue;

                idx.Add(ok[j]);
            }
            return idx;
        }

        static double Median(double[] v, int s, int e)
        {
            double[] t = new double[e - s + 1];
            Array.Copy(v, s, t, 0, t.Length);
            Array.Sort(t);
            int m = t.Length / 2;
            return t.Length % 2 == 1 ? t[m] : (t[m - 1] + t[m]) / 2;
        }
    }
}
