using Basler.Pylon;
using Dln;
using FAutoLearn;
using Matrox.MatroxImagingLibrary;
using MotorizedStage_SK_PI;
using OpenCvSharp;
using OpenCvSharp.Extensions;
using OpenCvSharp.Features2D;
using OpenCvSharp.Flann;
//using OpenCvSharp;
using S2System.Vision;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime.Remoting.Contexts;
using System.Security.AccessControl;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
//using static alglib;
//using static alglib.apserv;
using static CSH030Ex.FManage;
using static CSH030Ex.FVision;
using static FAutoLearn.FAutoLearn;
using static FAutoLearn.FZMath;
using static MotorizedStage_SK_PI.F_Motion_SK_PI;
using static S2System.Vision.MILlib;
using Axis = MotorizedStage_SK_PI.Axis;
using Microsoft.Win32;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using Button = System.Windows.Forms.Button;
using TextBox = System.Windows.Forms.TextBox;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ProgressBar;
//using MyEmailer;
using OpenCvSharp.Dnn;
using System.Runtime.InteropServices;
using Dln.Led;
using System.Security.Cryptography;
using System.Runtime.InteropServices.ComTypes;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.Distributions;
using System.Management;
using System.Globalization;
using OpenCvSharp.XFeatures2D;
using MathNet.Numerics.RootFinding;
using static System.Net.Mime.MediaTypeNames;
using System.Web.UI.WebControls;
using System.Windows.Markup;
using System.Diagnostics.Eventing.Reader;
using Dln.Gpio;

namespace CSH030Ex
{
    public partial class FVision : Form
    {

        private Global m__G;
        private Camera[] BaslerCam = new Camera[2];
        public F_Main MyOwner = null;

        public int mTmpCount = 0;

        //public int m_TiltLUTcount = 100; //  Default Value
        //public double[] m_AFYawLUTL   = new double[100];
        //public double[] m_ZMYawLUTL   = new double[100];
        //public double[] m_AFPitchLUTL = new double[100];
        //public double[] m_ZMPitchLUTL = new double[100];
        //public double[] m_AFYawLUTR   = new double[100];
        //public double[] m_ZMYawLUTR   = new double[100];
        //public double[] m_AFPitchLUTR = new double[100];
        //public double[] m_ZMPitchLUTR = new double[100];

        private const int CAM1 = 0;
        private const int CAM2 = 1;
        private const int MODEL0 = 0;
        private const int MODEL1 = 1;
        private const int MODEL2 = 2;
        private const int MODEL3 = 3;
        private const int MODEL4 = 4;
        private const int MODEL5 = 5;
        private const int MODEL6 = 6;
        private const int MODEL7 = 7;
        private const int MODEL8 = 8;
        public string MarkPatternFile = "C90_140.bmp";
        //int m_replayIndex = 0;

        // 마크 위치 저장 변수
        //public Point[] m_iCam1_Mark_BoxP1 = new Point[6];
        //public Point[] m_iCam1_Mark_BoxP2 = new Point[6];

        //public Point m_iCam2_Mark1_BoxP1;
        //public Point m_iCam2_Mark1_BoxP2;
        //public Point m_iCam2_Mark2_BoxP1;
        //public Point m_iCam2_Mark2_BoxP2;
        int[] ROIVerticalRange = new int[6];
        //public double ZoomFactor = 1.8; //  960 x 360 => 1.8 배로 표시, 860 x 342 => 1.895 배 표시 
        public double ZoomFactor = 0.795;
        public bool bRefresh = false;
        public double[] mLEDcurrent = new double[4] { 0, 0, 0, 0 };   //  4.56 for 220usec exposure
        public bool[] m_bSettlingROI = new bool[2] { false, false };
        public int mOptThresh = 23;
        public int mStepResponseThresh = 29;    //  mStepResponseThresh = mOptThresh - 16;ㄹ
        bool[] m_IdleSearchROI = new bool[2];
        public int m_FocusedLED = 0;
        public bool m_bSaveOrgROI = false;
        public bool m_bAllLEDOn = false;

        public int m_TopViewThresh = 10;
        public int m_TopViewMarkMax = 30;
        public int m_SideViewThresh = 5;
        public int m_SideViewMarkMin = 8;
        public int m_BlobAreaMin = 100;
        public int m_BlobAreaMax = 800;

        public double m_FakeMark = 0.38;
        public int m_FovStep = 10;

        int mTriggerGrabbedFrame = 0;
        double mTriggerGrabbedFPS = 0;
        double mHowLongItTook = 0;
        public bool m_bPrismCoordinateSystem = false;
        public struct VROI
        {
            public int top;
            public int bottom;
        };
        public struct AREA
        {
            public int top;
            public int bottom;
            public int left;
            public int right;
        };

        public VROI[] mOrgROI = new VROI[2];
        public AREA[] mAbsMark = new AREA[24];
        public AREA[] mCurMark = new AREA[24];

        public const int mHROI = 1800; // hor-ROI
        public const int mVROI = 342; // hor-ROI

        public int[] m_curBoxYmin = new int[24];        //  current Box Y min of Model,2 found
        public int[] m_curBoxYmax = new int[24];        //  current Box Y max of Model,2 found
        public int[] v_OrgROIH_min = new int[2] { 600, 600 };  //  800 => 8.8mm
        public int[] v_OrgROIH_width = new int[2] { mHROI - 1, mHROI - 1 };    //hor-ROI
        public int[] v_OrgROIV_min = new int[2] { mVROI, mVROI };  //  280 => 3.08mm
        public int[] v_OrgROIV_height = new int[2] { mVROI - 1, mVROI - 1 };
        //public int[] v_OrgROIV_min       = new int[2] { 380 , 380 };  //  280 => 3.08mm
        //public int[] v_OrgROIV_height       = new int[2] { 380 - 1 , 380 - 1  };

        public const int ABSEXPOSURE = 73;
        public int[] v_OrgExposure = new int[2] { ABSEXPOSURE, ABSEXPOSURE };     //  1000 FPS 달성을 위한 최대 노출시간 
        public int[] v_OrgStlExposure = new int[2] { ABSEXPOSURE, ABSEXPOSURE };
        public int[] v_OrgGain = new int[2] { 66, 66 };          //  40mm 1, 68mm 12
        public int[] v_OrgStlGain = new int[2] { 66, 66 };       //  40mm 20, 68mm 46
        public double[] m_Yscale = new double[4] { 1, 1, 1, 1 };
        public bool m_bPrepareCLAFCal = false;
        public bool mLoaded = false;
        public bool[] mSocketLoaded = new bool[2] { false, false };
        public bool m_bLEDMarkCheck = false;
        public bool mbSaveFailImage = false;

        public delegate void DelegateMotorSetHome6D();
        public delegate void DelegateMotorMoveHome6D();

        public delegate void DelegateMotorMoveOrigin6D();
        public delegate void DelegateMotorMoveOriginHexapod();

        public delegate void DelegateMotorMoveAbsAxis(Axis axis, double pos);
        public delegate void DelegateMotorMoveAbs6D(double x, double y, double z, double tx, double ty, double tz);

        public delegate void DelegateMotorMoveRelAxis(Axis axis, double pos);
        public delegate void DelegateMotorMoveRel6D(double x, double y, double z, double tx, double ty, double tz);

        public delegate void DelegateMotorJogRun(Axis axis, bool dir, SpeedLevel speedLevel);
        public delegate void DelegateMotorJogStop(Axis axis);

        public delegate void DelegateMotorSetSpeedAxis(Axis axis, SpeedLevel speedlevel);
        public delegate void DelegateMotorSetSpeed6D(SpeedLevel speedlevel);


        public delegate void DelegateMotorSetPivot(double x, double y, double z);
        public delegate void DelegateMotorSetHCS(double tx, double ty, double tz);

        public delegate double DelegateMotorCurPosAxis(Axis axis);
        public delegate double[] DelegateMotorCurPos6D();
        public delegate double[] DelegateMotorCurPosHexpod();

        public delegate void DelegateHexapodRotate(double tx, double ty, double tz);
        public delegate void DelegateMotorXYZ(double x, double y, double z);

        public delegate void DelegateHexPordMotorMoveAbsAxis(Axis axis, double pos);
        public delegate void DelegateMoveHexapodAbs6D(double x, double y, double z, double tx, double ty, double tz);


        DelegateMotorSetHome6D MotorSetHome6D;
        DelegateMotorMoveHome6D MotorMoveHome6D;

        DelegateMotorMoveOrigin6D MotorMoveOrigin6D;
        DelegateMotorMoveOriginHexapod MotorMoveOriginHexapod;

        DelegateMotorMoveAbsAxis MotorMoveAbsAxis;
        DelegateMotorMoveAbs6D MotorMoveAbs6D;  //  mm, arcmin

        DelegateMotorMoveRelAxis MotorMoveRelAxis;
        DelegateMotorMoveRel6D MotorMoveRel6D;  //  mm, arcmin

        DelegateMotorJogRun MotorJogRun;
        DelegateMotorJogStop MotorJogStop;

        DelegateMotorSetSpeedAxis MotorSetSpeedAxis;
        DelegateMotorSetSpeed6D MotorSetSpeed6D;

        DelegateMotorSetPivot MotorSetPivot;
        DelegateMotorSetHCS MotorSetHCS;

        DelegateMotorCurPosAxis MotorCurPosAxis;
        DelegateMotorCurPos6D MotorCurPos6D;
        DelegateMotorCurPosHexpod MotorCurPosHexapod;

        DelegateHexapodRotate HexapodRotate;
        DelegateMotorXYZ MotorXYZ;

        DelegateHexPordMotorMoveAbsAxis HexPordMotorMoveAbsAxis;
        DelegateMoveHexapodAbs6D MoveHexapodAbs6D;

        List<Button> CalBtnGroup;

        //  public void PrepareRemoteCalibration()
        //  public void SingleFindMark()
        //  public void RemoteCalibration(string strAxis, int skipCount)
        //  MotorHome
        //  MotorMove6D
        //  MotorMoveAxisAbs

        public void RegisterMotorDelegates(
            DelegateMotorSetHome6D fmotorSetHome6D,
            DelegateMotorMoveHome6D fmotorMoveHome6D,

            DelegateMotorMoveOrigin6D fmotorMoveOrigin6D,
            DelegateMotorMoveOriginHexapod fmotorMoveOrigin6Hexapod,

            DelegateMotorMoveAbsAxis fmotorMoveAbsAxis,
            DelegateMotorMoveAbs6D fmotorMoveAbs6D,

            DelegateMotorMoveRelAxis fmotorMoveRelAxis,
            DelegateMotorMoveRel6D fmotorMoveRel6D,

            DelegateMotorJogRun fmotorJogRun,
            DelegateMotorJogStop fmotorJogStop,

            DelegateMotorSetSpeedAxis fmotorSetSpeedAxis,
            DelegateMotorSetSpeed6D fmotorSetSpeed6D,

            DelegateMotorSetPivot fmotorSetPivot,
            DelegateMotorSetHCS fmotorSetHCS,

            DelegateMotorCurPosAxis fmotorCurPosAxis,
            DelegateMotorCurPos6D fmotorCurPos6D,
            DelegateMotorCurPosHexpod fmotorCurPosHexapod,

            DelegateHexapodRotate fhexapodRotate,
            DelegateMotorXYZ fmotorXYZ,
            DelegateHexPordMotorMoveAbsAxis fHexmotorMoveAbsAxis,

            DelegateMoveHexapodAbs6D fMoveHexapodAbs6D


            )
        {
            MotorSetHome6D = fmotorSetHome6D;
            MotorMoveHome6D = fmotorMoveHome6D;

            MotorMoveOrigin6D = fmotorMoveOrigin6D;
            MotorMoveOriginHexapod = fmotorMoveOrigin6Hexapod;

            MotorMoveAbsAxis = fmotorMoveAbsAxis;
            MotorMoveAbs6D = fmotorMoveAbs6D;

            MotorMoveRelAxis = fmotorMoveRelAxis;
            MotorMoveRel6D = fmotorMoveRel6D;

            MotorJogRun = fmotorJogRun;
            MotorJogStop = fmotorJogStop;

            MotorSetSpeedAxis = fmotorSetSpeedAxis;
            MotorSetSpeed6D = fmotorSetSpeed6D;

            MotorSetPivot = fmotorSetPivot;
            MotorSetHCS = fmotorSetHCS;

            MotorCurPosAxis = fmotorCurPosAxis;
            MotorCurPos6D = fmotorCurPos6D;
            MotorCurPosHexapod = fmotorCurPosHexapod;

            HexapodRotate = fhexapodRotate;
            MotorXYZ = fmotorXYZ;
            HexPordMotorMoveAbsAxis = fHexmotorMoveAbsAxis;

            MoveHexapodAbs6D = fMoveHexapodAbs6D;

        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public FVision()
        {
            InitializeComponent();
            //ReadVisionParam();

            //  상단/우측 Panel 더블클릭 시 보조마크 확인 팝업
            pictureBox2.MouseDoubleClick += VisionProfileDoubleClick;
            panelCam0.DoubleClick += ShowSubMarkView;
            pictureBox2.Paint += (sender, args) => ClearMismatchedProfileDisplay();
        }

        F_FiducialProfileView mFiducialProfileView;
        FiducialFrameSnapshot mDisplayedProfileFrame;
        System.Drawing.Image mDisplayedProfileImage;

        void BindProfileViewerFrame(int frame)
        {
            var camForProfile = m__G.oCam[0];
            var next = camForProfile.TakeProfileViewerFrame(frame);
            // Repainting the same stored image may reuse its one existing snapshot.
            // A new measurement gets a new sequence even when its frame number is again 0.
            if (next == null && mDisplayedProfileFrame != null && mDisplayedProfileFrame.Frame == frame
                && mDisplayedProfileFrame.Sequence == camForProfile.ProfileViewerSequence)
                next = mDisplayedProfileFrame;
            mDisplayedProfileImage = pictureBox2.Image;
            mDisplayedProfileFrame = next;
            if (mDisplayedProfileFrame == null && frame >= 0)
            {
                // Missing data must open an explicit no-data view, never another image's profile.
                var fallback = new FiducialFrameSnapshot { Frame = frame, Sequence = camForProfile.ProfileViewerSequence, Score = double.NaN };
                var cam = m__G.oCam[0];
                var positions = frame < cam.mDetectedMarkPts.Length ? cam.mDetectedMarkPts[frame] : null;
                if (positions != null && MILlib.mFAL.mFidMarkTop.Count > 0 && MILlib.mFAL.mFidMarkSide.Count > 0)
                {
                    int scale = MILlib.mFAL.mFidMarkTop[0].MScale;
                    for (int i = 0; i < Math.Min(5, positions.Length); i++)
                    {
                        if (positions[i].X == 0 && positions[i].Y == 0) continue;
                        var size = i < 3 ? MILlib.mFAL.mFidMarkSide[0].modelSize : MILlib.mFAL.mFidMarkTop[0].modelSize;
                        fallback.HitRegions[i] = new System.Drawing.Rectangle(positions[i].X * scale, positions[i].Y * scale, size.Width * scale, size.Height * scale);
                    }
                }
                mDisplayedProfileFrame = fallback;
            }
            RefreshOpenProfileViewer();
        }

        void RefreshOpenProfileViewer()
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired)
            { BeginInvoke((MethodInvoker)RefreshOpenProfileViewer); return; }
            if (mFiducialProfileView == null || mFiducialProfileView.IsDisposed) return;
            try
            {
                if (mDisplayedProfileFrame == null || pictureBox2.Image != mDisplayedProfileImage)
                    mFiducialProfileView.ClearFrame();
                else mFiducialProfileView.SetFrame(mDisplayedProfileFrame, mFiducialProfileView.SelectedMark);
            }
            catch (Exception ex) { AddVsnLog("Profile viewer refresh: " + ex.Message); }
        }

        void ClearMismatchedProfileDisplay()
        {
            if (mDisplayedProfileFrame == null || pictureBox2.Image == mDisplayedProfileImage) return;
            mDisplayedProfileFrame = null; mDisplayedProfileImage = null;
            RefreshOpenProfileViewer();
        }

        // Coordinates must follow the PictureBox's actual rendering mode, including Zoom margins.
        static bool TryProfileImagePoint(PictureBox box, System.Drawing.Point mouse, out System.Drawing.PointF imagePoint)
        {
            imagePoint = System.Drawing.PointF.Empty;
            if (box.Image == null || box.ClientSize.Width <= 0 || box.ClientSize.Height <= 0) return false;
            double sx = 1, sy = 1, ox = 0, oy = 0;
            double iw = box.Image.Width, ih = box.Image.Height;
            if (box.SizeMode == PictureBoxSizeMode.StretchImage)
            { sx = box.ClientSize.Width / iw; sy = box.ClientSize.Height / ih; }
            else if (box.SizeMode == PictureBoxSizeMode.Zoom)
            {
                sx = sy = Math.Min(box.ClientSize.Width / iw, box.ClientSize.Height / ih);
                ox = (box.ClientSize.Width - iw * sx) / 2; oy = (box.ClientSize.Height - ih * sy) / 2;
            }
            else if (box.SizeMode == PictureBoxSizeMode.CenterImage)
            { ox = (box.ClientSize.Width - iw) / 2; oy = (box.ClientSize.Height - ih) / 2; }
            double x = (mouse.X - ox) / sx, y = (mouse.Y - oy) / sy;
            if (x < 0 || y < 0 || x >= iw || y >= ih) return false;
            imagePoint = new System.Drawing.PointF((float)x, (float)y); return true;
        }

        void VisionProfileDoubleClick(object sender, MouseEventArgs e)
        {
            if (!PanelAdmin0.Visible || e.Button != MouseButtons.Left) return;
            ClearMismatchedProfileDisplay();
            System.Drawing.PointF point;
            var snapshot = mDisplayedProfileFrame;
            if (pictureBox2.Image == mDisplayedProfileImage && snapshot != null
                && TryProfileImagePoint(pictureBox2, e.Location, out point))
            {
                for (int mark = 0; mark < 5; mark++)
                {
                    if (!snapshot.HitRegions[mark].Contains((int)point.X, (int)point.Y)) continue;
                    if (mFiducialProfileView == null || mFiducialProfileView.IsDisposed)
                    { mFiducialProfileView = new F_FiducialProfileView(); mFiducialProfileView.Show(this); }
                    try { mFiducialProfileView.SetFrame(snapshot, mark); mFiducialProfileView.Activate(); }
                    catch (Exception ex) { AddVsnLog("Profile viewer: " + ex.Message); MessageBox.Show(this, "프로파일 표시 실패: " + ex.Message); }
                    return;
                }
            }
            // Preserve the existing action everywhere outside the five measured mark ROIs.
            ShowSubMarkView(sender, e);
        }

        F_SubMarkView mSubMarkView = null;

        private void ShowSubMarkView(object sender, EventArgs e)
        {
            if (!PanelAdmin0.Visible)   //  Admin Mode 에서만 사용
                return;

            if (mSubMarkView == null || mSubMarkView.IsDisposed)
            {
                mSubMarkView = new F_SubMarkView();
                mSubMarkView.FrameRequested = ShowFrameView;
                mSubMarkView.Show(this);
            }
            mSubMarkView.Activate();

            //  메인 화면이 아직 ShowFrameView 로 그린 영상이면 팝업도 같은 frame 으로 맞춘다.
            if (mFrameViewFrame >= 0 && pictureBox2.Image != null && pictureBox2.Image == mFrameViewImage)
                ShowFrameView(mFrameViewFrame);
            else
                UpdateSubMarkView();
        }

        int mFrameViewFrame = -1;       //  ShowFrameView 로 마지막에 표시한 frame
        System.Drawing.Image mFrameViewImage = null;   //  그때 pictureBox2 에 넣은 영상 ( 다른 곳에서 pictureBox2 를 갱신했는지 판단용 )

        //  mSourceImg2[0] 와 같은 버퍼(iBuf 0)에서 마지막으로 처리된 frame 의 보조마크 결과를 팝업에 표시한다.
        public void UpdateSubMarkView()
        {
            if (mSubMarkView == null || mSubMarkView.IsDisposed)
                return;

            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate { UpdateSubMarkView(); });
                return;
            }
            mSubMarkView.SetFrameRange(MILlib.mFAL.mCommonImgFile.Count);

            try
            {
                Mat src = MILlib.mFAL.mSourceImg2[0];
                OpenCvSharp.Point2d[] sub = m__G.oCam[0].mSubMarkPos[0];
                if (src == null || src.Empty() || sub == null)
                {
                    mSubMarkView.SetView(null, "보조마크 결과 없음. 마크 검사(Grab Initial Mark, Load BMP, +N'th 등) 후 갱신됩니다.");
                    return;
                }
                SetSubMarkView(src, sub, m__G.oCam[0].mSubMarkFrame[0]);
            }
            catch (Exception ex)
            {
                AddVsnLog("UpdateSubMarkView:" + ex.Message);
            }
        }

        private void SetSubMarkView(Mat src, OpenCvSharp.Point2d[] sub, int frame)
        {
            Mat img = new Mat();
            Cv2.CvtColor(src, img, ColorConversionCodes.GRAY2BGR);

            string[] name = { "N", "S", "E" };
            Scalar[] color = { Scalar.DodgerBlue, Scalar.OrangeRed, Scalar.Lime };
            string info = string.Format("Frame {0}\r\n", frame);

            for (int i = 0; i < 3; i++)
            {
                bool valid = sub[i].X > 0 && sub[i].Y > 0;
                info += string.Format("Sub {0} : ({1,8:F3}, {2,8:F3})  {3}\r\n", name[i], sub[i].X, sub[i].Y, valid ? "OK" : "FAIL");
                if (!valid)
                    continue;

                int x = (int)Math.Round(sub[i].X);
                int y = (int)Math.Round(sub[i].Y);
                Cv2.Line(img, x - 10, y, x + 10, y, color[i], 1);
                Cv2.Line(img, x, y - 10, x, y + 10, color[i], 1);
                Cv2.PutText(img, name[i], new OpenCvSharp.Point(x + 6, y - 6), HersheyFonts.HersheySimplex, 0.4, color[i], 1, LineTypes.AntiAlias);
            }

            double[] d = Get6D(frame);
            info += string.Format("Result  : X  = {0,9:F3}, Y  = {1,9:F3}, Z  = {2,9:F3} um\r\n", d[0], d[1], d[2]);
            info += string.Format("          TX = {0,9:F3}, TY = {1,9:F3}, TZ = {2,9:F3} min", d[3], d[4], d[5]);

            Bitmap bmp = BitmapConverter.ToBitmap(img);
            img.Dispose();
            mSubMarkView.SetView(bmp, info);
        }

        //  frame 의 X/Y/Z (um), TX/TY/TZ (min) : tbVsnLog 출력과 동일 단위/변환 ( Prism 모델은 Prism 좌표 )
        double[] Get6D(int frame)
        {
            double umscale = 5.5 / Global.LensMag;
            double minscale = 180 / Math.PI * 60;
            double tx = minscale * m__G.oCam[0].mC_pTX[frame];
            double ty = minscale * m__G.oCam[0].mC_pTY[frame];
            double tz = minscale * m__G.oCam[0].mC_pTZ[frame];
            if (m__G.m_bPrismCS)
            {
                double orgTY = ty, orgTZ = tz;
                double[] p = MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(tx, orgTY, orgTZ, true);
                double compPTYforT45 = 0;
                double compPTYforPTX = 0;
                tz = MILlib.mFAL.CompensateP45TZ(p[2], orgTY, orgTZ, ref compPTYforT45);
                tx = MILlib.mFAL.CompensateP45TX(p[0], orgTY, orgTZ, ref compPTYforPTX);
                ty = p[1] - compPTYforT45 - compPTYforPTX;
            }
            return new double[] { umscale * m__G.oCam[0].mC_pX[frame], umscale * m__G.oCam[0].mC_pY[frame], umscale * m__G.oCam[0].mC_pZ[frame],
                                  tx, ty, tz };
        }

        private void btnOfflineGraph_Click(object sender, EventArgs e)
        {
#if OFFLINE
            F_OfflineGraph.ShowLast(this);
#endif
        }

        //  Load BMP 로 불러온 영상 중 frame 번째 영상을 메인(pictureBox2)과 보조마크 팝업에 함께 표시한다.
        //  재검출 없이 이미 저장된 결과(mAzimuthPts, mSubMarkPts)를 그린다.
        public void ShowFrameView(int frame)
        {
            if (mSubMarkView == null || mSubMarkView.IsDisposed)
                return;

            try
            {
                List<byte[]> mainFiles = MILlib.mFAL.mCommonImgFile;
                List<byte[]> subFiles = MILlib.mFAL.mCommonImgFile2;
                mSubMarkView.SetFrameRange(mainFiles.Count);
                if (frame >= mainFiles.Count)
                {
                    MessageBox.Show(string.Format("불러온 영상은 0 ~ {0} 입니다. (Load BMP 영상만 지원)", mainFiles.Count - 1));
                    return;
                }

                //  메인 : DrawMarkDetected 와 동일한 검출 사각형 + 상세측정 마크 위치 (mAzimuthPts)
                Mat mainSrc = new Mat(Global.mMergeImgHeight, Global.mMergeImgWidth, MatType.CV_8UC1);
                mainSrc.SetArray(mainFiles[frame]);
                Mat mainImg = new Mat();
                Cv2.CvtColor(mainSrc, mainImg, ColorConversionCodes.GRAY2RGB);
                mainSrc.Dispose();

                OpenCvSharp.Point[] fMarkPos = m__G.oCam[0].mDetectedMarkPts[frame];
                if (fMarkPos != null)
                {
                    int lModelScale = MILlib.mFAL.mFidMarkTop[0].MScale;
                    OpenCvSharp.Rect lrc = new OpenCvSharp.Rect();
                    for (int i = 0; i < fMarkPos.Length; i++)
                    {
                        if (fMarkPos[i].X == 0 && fMarkPos[i].Y == 0)
                            continue;

                        OpenCvSharp.Size msize = i < 3 ? MILlib.mFAL.mFidMarkSide[0].modelSize : MILlib.mFAL.mFidMarkTop[0].modelSize;
                        lrc.X = fMarkPos[i].X * lModelScale;
                        lrc.Y = fMarkPos[i].Y * lModelScale;
                        lrc.Width = lModelScale * msize.Width;
                        lrc.Height = lModelScale * msize.Height;
                        mainImg.Rectangle(lrc, Scalar.Cyan, 1);

                        if (m__G.oCam[0].mbDrawReference)
                        {
                            int x = (int)MILlib.mFAL.mMarkPosOnPanel[i].X;
                            int y = (int)MILlib.mFAL.mMarkPosOnPanel[i].Y;
                            Cv2.Line(mainImg, x - 10, y, x + 10, y, Scalar.OrangeRed, 1, LineTypes.Link4);
                            Cv2.Line(mainImg, x, y - 10, x, y + 10, Scalar.OrangeRed, 1, LineTypes.Link4);
                        }
                    }
                }

                OpenCvSharp.Point2d[] pts = m__G.oCam[0].mAzimuthPts[frame];
                for (int i = 0; i < pts.Length; i++)
                {
                    if (pts[i].X < 1) continue;
                    int x = (int)Math.Round(pts[i].X);
                    int y = (int)Math.Round(pts[i].Y);
                    Cv2.Line(mainImg, x - 10, y, x + 10, y, Scalar.Yellow, 1);
                    Cv2.Line(mainImg, x, y - 10, x, y + 10, Scalar.Yellow, 1);
                }
                //  PseudoOMM 검출 위치 ( Side / Top ) : 분석 시 프레임별로 저장된 값 ( 검출 실패 시 0 → 표시 안 함 )
                if (m__G.m_bPseudoOMM)
                {
                    OpenCvSharp.Point2d[] ommPts = {
                        new OpenCvSharp.Point2d(m__G.oCam[0].mPOMM_sX[frame], m__G.oCam[0].mPOMM_sY[frame]),     //  Side
                        new OpenCvSharp.Point2d(m__G.oCam[0].mPOMM_tX[frame], m__G.oCam[0].mPOMM_tY[frame]) };   //  Top
                    foreach (OpenCvSharp.Point2d p in ommPts)
                    {
                        if (p.X == 0 && p.Y == 0) continue;
                        int x = (int)Math.Round(p.X);
                        int y = (int)Math.Round(p.Y);
                        Cv2.Line(mainImg, x - 10, y, x + 10, y, Scalar.Magenta, 1);
                        Cv2.Line(mainImg, x, y - 10, x, y + 10, Scalar.Magenta, 1);
                    }
                }
                Cv2.PutText(mainImg, "Frame " + frame.ToString(), new OpenCvSharp.Point(5, 15), HersheyFonts.HersheySimplex, 0.5, Scalar.Yellow, 1, LineTypes.AntiAlias);
                pictureBox2.Image = BitmapConverter.ToBitmap(mainImg);
                mainImg.Dispose();
                mFrameViewFrame = frame;
                mFrameViewImage = pictureBox2.Image;
                BindProfileViewerFrame(frame);
                mSubMarkView.SetFrame(frame);

                //  보조마크
                if (frame >= subFiles.Count)
                {
                    mSubMarkView.SetView(null, string.Format("Frame {0} : 보조마크 영상 없음", frame));
                    return;
                }
                Mat subSrc = new Mat(420, 550, MatType.CV_8UC1);
                subSrc.SetArray(subFiles[frame]);
                SetSubMarkView(subSrc, m__G.oCam[0].mSubMarkPts[frame], frame);
                subSrc.Dispose();
            }
            catch (Exception ex)
            {
                AddVsnLog("ShowFrameView:" + ex.Message);
            }
        }
        private void BtnAdminMode_Click(object sender, EventArgs e)
        {
            Button bt = (Button)sender;
            if (bt.Text == "Operate Mode")
            {
                F_VisionPassForm dg = new F_VisionPassForm();
                if (dg.ShowDialog() == DialogResult.OK)
                {
                    VisibleAdmin(true);
                }
                else
                {
                    VisibleAdmin(false);
                    return;
                }

            }
            else
            {
                VisibleAdmin(false);
            }
        }
        private void VisibleAdmin(bool isOn)
        {
            if (!isOn)
                ResetMasterTiltPanel();

            if (isOn)
            {
                btnMasterTilt.Visible = false;
                pnlMasterTilt.Visible = true;
                pnlMasterTilt.BringToFront();
                BtnAdminMode.Text = "Amdin Mode";
                tbInfo.Location = new System.Drawing.Point(724, 736);
                tbInfo.Size = new System.Drawing.Size(1192, 185);
                tbInfo.Font = new Font("Malgun Gothic", 8, FontStyle.Bold);
                //pictureBox2.Size = new System.Drawing.Size(780, 460);
                //pictureBox2.Location = new System.Drawing.Point(1133, 275);
            }
            else
            {
                BtnAdminMode.Text = "Operate Mode";
                tbInfo.BringToFront();
                tbInfo.Location = new System.Drawing.Point(5, 736);
                tbInfo.Size = new System.Drawing.Size(1920, 300);
                tbInfo.Font = new Font("Malgun Gothic", 16, FontStyle.Bold);
                //pictureBox2.Size = new System.Drawing.Size(1330, 460);
                //pictureBox2.Location = new System.Drawing.Point(1133 - 550, 275);
            }
            PanelAdmin0.Visible = isOn;
            PanelAdmin1.Visible = isOn;
            PanelAdmin2.Visible = isOn;
            grpAdjust.Visible = isOn;
            groupBox4.Visible = isOn;
            btnChangeCrop.Visible = isOn;
            //Can_Reopen.Visible = isOn;
            cbLiveWithMarks.Visible = isOn;

            if (!isOn && mSubMarkView != null && !mSubMarkView.IsDisposed)
                mSubMarkView.Close();
            if (!isOn && mFiducialProfileView != null && !mFiducialProfileView.IsDisposed)
                mFiducialProfileView.Close();
        }
        public int GetTriggerGrabbedFrame()
        {
            return mTriggerGrabbedFrame;
        }
        public double GetTriggerGrabbedFPS()
        {
            return mTriggerGrabbedFPS;
        }
        public double GetHowLongItTook()
        {
            return mHowLongItTook;
        }
        public void SetTriggerGrabbedFrame(int fn)
        {
            mTriggerGrabbedFrame = fn;
        }
        public void SetTriggerGrabbedFPS(double fps)
        {
            mTriggerGrabbedFPS = fps;
        }
        public void SetHowLongItTook(double time)
        {
            mHowLongItTook = time;
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        private bool IsVisionDesigner => DesignMode || System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime;

        private void FVision_Load(object sender, EventArgs e)
        {
            if (IsVisionDesigner)
                return;

            try
            {
                m__G = Global.GetInstance();
                cbContinuosMode.Enabled = true;
                //string which = "true";
                //int i = 0;

                //Thread threadInitBalser = new Thread(() => InitBaslerCam());
                //threadInitBalser.Start();
                InitBaslerCam();

                System.Drawing.Point[] pts =  {
                                new System.Drawing.Point( 2,  2),
                                new System.Drawing.Point(69,  2),
                                new System.Drawing.Point(69,  25),
                                new System.Drawing.Point(35,  48),
                                new System.Drawing.Point(35,  48),
                                new System.Drawing.Point(2, 25),
                          };
                // Make the GraphicsPath.
                GraphicsPath polygon_path = new GraphicsPath(FillMode.Winding);
                polygon_path.AddPolygon(pts);
                Region polygon_region = new Region(polygon_path);
                btnFOVDown.Region = polygon_region;
                btnFOVDown.SetBounds(
                    btnFOVDown.Location.X,
                    btnFOVDown.Location.Y, pts[2].X + 4, pts[3].Y + 4);

                System.Drawing.Point[] ptsU =  {
                                new System.Drawing.Point(2,  48),
                                new System.Drawing.Point(2,  24),
                                new System.Drawing.Point(35,  2),
                                new System.Drawing.Point(35,  2),
                                new System.Drawing.Point(69,  25),
                                new System.Drawing.Point(69, 48),
                          };
                // Make the GraphicsPath.
                polygon_path = new GraphicsPath(FillMode.Winding);
                polygon_path.AddPolygon(ptsU);
                polygon_region = new Region(polygon_path);
                btnFOVUp.Region = polygon_region;
                btnFOVUp.SetBounds(
                    btnFOVUp.Location.X,
                    btnFOVUp.Location.Y, ptsU[4].X + 4, ptsU[5].Y + 4);

                System.Drawing.Point[] ptsL =  {
                                new System.Drawing.Point(2,  35),
                                new System.Drawing.Point(24,  2),
                                new System.Drawing.Point(48,  2),
                                new System.Drawing.Point(48,  69),
                                new System.Drawing.Point(24,  69),
                                new System.Drawing.Point(2, 35),
                          };
                // Make the GraphicsPath.
                polygon_path = new GraphicsPath(FillMode.Winding);
                polygon_path.AddPolygon(ptsL);
                polygon_region = new Region(polygon_path);
                btnFOVLeft.Region = polygon_region;
                btnFOVLeft.SetBounds(
                    btnFOVLeft.Location.X,
                    btnFOVLeft.Location.Y, ptsL[2].X + 4, ptsL[4].Y + 4);

                System.Drawing.Point[] ptsR =  {
                                new System.Drawing.Point(2,  2),
                                new System.Drawing.Point(24,  2),
                                new System.Drawing.Point(48,  35),
                                new System.Drawing.Point(48,  35),
                                new System.Drawing.Point(24,  69),
                                new System.Drawing.Point(2, 69),
                          };
                // Make the GraphicsPath.
                polygon_path = new GraphicsPath(FillMode.Winding);
                polygon_path.AddPolygon(ptsR);
                polygon_region = new Region(polygon_path);
                btnFOVRight.Region = polygon_region;
                btnFOVRight.SetBounds(
                    btnFOVRight.Location.X,
                    btnFOVRight.Location.Y, ptsR[2].X + 4, ptsR[5].Y + 4);


            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }
            radioButton10Step.Checked = true;
            cbLiveWithMarks.Checked = false;
            rb1step.Checked = true;
#if OFFLINE
            this.BackColor = OfflineMode.BackColor;
#else
            this.BackColor = Color.FromArgb(96, 96, 100);
#endif
            //MessageBox.Show("aaa");
            //if (m__G!=null)
            SetEdgeBand(m__G.sRecipe.iEdgeBand);

            //else
            //    SetEdgeBand();

            //MessageBox.Show("bbb");
            tbInfo.BringToFront();
            tbVsnLog.BringToFront();

            //ChartMTF.Hide();
            //LoadscaleNTheta();
            if (MILlib.mFAL != null)
                if (MILlib.mFAL.mFZM != null)
                {
                    MILlib.mFAL.mFZM.SetSignTXTY(m__G.m_bXTiltReverse, m__G.m_bYTiltReverse);
                }

            groupBox4.Hide();
            btnChangeCrop.Show();
            cbZaxis.Hide();
            cbTiltAxis.Hide();
            btnSaveOrgPosition.Hide();
            CalBtnGroup = new List<Button> { btnFindCSHorg, btnRangeTest, btnScan, btnRepeatTest, btnEastScale, btnAutoCal };
            cboAxis.DataSource = Enum.GetValues(typeof(Axis));
            rbFromOrg.Checked = true;
            cbBench.Checked = true;
            cbBench.Checked = false;
            cbMicroYcal.Checked = false;

            tbXrange.Text = "0";
            tbYrange.Text = "0";
            tbZrange.Text = "0";
            tbTXrange.Text = "0";
            tbTYrange.Text = "0";
            tbTZrange.Text = "0";

            tbXstep.Text = "3";
            tbYstep.Text = "3";
            tbZstep.Text = "3";
            tbTXstep.Text = "3";
            tbTYstep.Text = "3";
            tbTZstep.Text = "3";

            //cbSkipFindFidOrg.Checked = false;
            InitializeHexpodPivot();
            if (m__G.m_bCalibrationModel)
            {
#if !OFFLINE
                m__G.mGageCounter?.OpenAllport();
#endif
                MAX_TRGGRAB_COUNT = 2000;
            }
            else
            {
                grbCalibration.Visible = false;
                grbVolumetric.Visible = false;
            }

            //if (!mHybridStageAvailable)
            //{
            //    grbCalibration.Visible = false;
            //    grbVolumetric.Visible = false;
            //}
            VisibleAdmin(false);
#if OFFLINE
            //  OFFLINE : 카메라 / LED / 모션 / 소켓 / Calibration 관련 버튼 비활성화
            OfflineMode.Disable(
                btnLive2, btnHalt2, button11, btnRepeatTriggerGrab, btnFindMarks, button7,
                btnOISXReplay, btnOISXStepReplay, button1, button8, btnUptoNthMeasure, button4, button3, btnSetMasterTilt,
                btnLEDUP, btnLEDDOWN, btnAllLEDOn,
                btnFOVRight, btnFOVUp, btnFOVLeft, btnFOVDown, btnFitFOV, btnCheckFovBalance, button10, button12,
                btnGobackOrg, btnSaveOrgPosition, btnMoveTo, button14, button15, button16, MotionStageBtn, cbMotorized,
                BaseUpBtn, BaseDownBtn, SidePushloadBtn, SidePushUnloadBtn, PogoPinloadBtn, PogoPinUnloadBtn, cbBench,
                btnPivotTest, btnTest, btn45Test, btnPTX, btnRangeTest, btnFindCSHorg, btnRepeatTest, btnScan, btnAutoCal, btnEastScale, btnAutoCrop);

            btnOfflineGraph.Visible = true;     //  OFFLINE : Clear 우측 6D 그래프 버튼 ( Designer 에서는 Visible = false )
#endif
        }

        public string camID0 = "";
        public string camID1 = "";
        public bool mHybridStageAvailable = true;
        public void InitBaslerCam()
        {
            //string which = "true";
            int i = 0;

            int[] lMarkGap = new int[4] { 11000, 11000, 11000, 11000 };
            if (!mLoaded)
            {
                if (m__G == null)
                    m__G = Global.GetInstance();

                if (InvokeRequired)
                    BeginInvoke((MethodInvoker)delegate
                    {
                        btnLive2.Enabled = false;
                        btnAllLEDOn.Enabled = false;
                        btnLEDDOWN.Enabled = false;
                        btnLEDUP.Enabled = false;
                        btnHalt2.Enabled = false;
                        button11.Enabled = false;
                    });

                int camCount = 2;


                if (!File.Exists(m__G.m_RootDirectory + "\\DoNotTouch\\CameraID.txt"))
                {
                    MessageBox.Show("Camera ID not exists.");
                    return;
                }
#if OFFLINE
                //  OFFLINE : 카메라를 열지 않고 CameraID.txt 첫 줄 ID 사용 (ID 별 보정파일 로드용)
                string[] offlineIDs = File.ReadAllText(m__G.m_RootDirectory + "\\DoNotTouch\\CameraID.txt").Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                if (offlineIDs.Length == 0)
                {
                    MessageBox.Show("Camera ID is empty. Check CameraID.txt.");
                    return;
                }
                camID0 = offlineIDs[0];
                m__G.SetTesterID(camID0);
                ReadOrgROI(camCount);
                m__G.mCamCount = 1;
                m_FocusedLED = 0;
#else
                StreamReader sr = new StreamReader(m__G.m_RootDirectory + "\\DoNotTouch\\CameraID.txt");
                string fullText = sr.ReadToEnd();
                sr.Close();
                string[] camIDs = fullText.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                camID0 = "";
                foreach (string lstr in camIDs)
                {
                    try
                    {
                        BaslerCam[0] = new Camera(lstr);  //"22727087"
                                                          //BaslerCam[0].CameraOpened += Configuration.AcquireSingleFrame;
                        BaslerCam[0].Open();
                        camID0 = lstr;
                        break;
                    }
                    catch
                    {
                        ;
                    }
                }
                if (camID0 == "")
                {
                    MessageBox.Show("Camera ID is not found. Check Camera ID and Restart Application.");
                    return;
                }
                else
                {
                    StreamWriter wr = new StreamWriter(m__G.m_RootDirectory + "\\DoNotTouch\\CameraID.txt");
                    wr.WriteLine(camID0);
                    foreach (string lstr in camIDs)
                    {
                        if (lstr != camID0)
                            wr.WriteLine(lstr);
                    }
                    wr.Close();
                }
                //StreamReader sr = new StreamReader("CameraID.txt");
                //camID0 = sr.ReadLine();
                //sr.Close();
                //try
                //{
                //    BaslerCam[0] = new Camera(camID0);  //"22727087"
                //                                        //BaslerCam[0].CameraOpened += Configuration.AcquireSingleFrame;
                //    BaslerCam[0].Open();
                //}
                //catch
                //{
                //    MessageBox.Show("Camera ID is not correct. Check Camera ID and Restart Application.");
                //    return;
                //}
                m__G.SetTesterID(camID0);
                ReadOrgROI(camCount);

                BaslerCam[0].Parameters[PLCamera.TriggerMode].SetValue("On");

                //BaslerCam[1] = null;
                m__G.mCamCount = 1;
                //tbVsnLog.Text += "\t m__G.mCamCount  = " + m__G.mCamCount;
                //BaslerCam[0].Parameters[PLCamera.UserSetLoad].Execute();
                //BaslerCam[0].Parameters[PLCamera.UserSetSave].Execute();

                if (rbLED1.InvokeRequired)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        rbLED1.Checked = true;
                    });
                }


                m_FocusedLED = 0;


                for (i = 0; i < m__G.mCamCount; i++)
                    SetNewROIXY(i, v_OrgROIH_min[i], v_OrgROIH_min[i] + v_OrgROIH_width[i], v_OrgROIV_min[i], v_OrgROIV_min[i] + v_OrgROIV_height[i]);

                //ReadZeroGap(m__G.mCamCount);
                //ReadCalibrationTiltData();

                if (InvokeRequired)
                    BeginInvoke((MethodInvoker)delegate
                    {
                        m__G.oCam[0].SelectWindow(panelCam0.Handle);
                        //panelCam0.Size = new Size((int)(mHROI*1.833), 627);
                        //panelCam0.Location = new Point(1940 - (int)(mHROI * 1.833), 4);
                    });
                else
                {
                    m__G.oCam[0].SelectWindow(panelCam0.Handle);
                    //panelCam0.Size = new Size((int)(mHROI * 1.833), 627);
                    //panelCam0.Location = new Point(1940 - (int)(mHROI * 1.833), 4);
                }

                m__G.oCam[0].DisplayZoom(ZoomFactor, ZoomFactor);

                BaslerCam[0].Parameters[PLCamera.ClTapGeometry].SetValue("Geometry1X10_1Y");

                if(m__G.m_bReverseCamera == false)
                {
                    BaslerCam[0].Parameters[PLCamera.ReverseX].SetValue(true);
                    BaslerCam[0].Parameters[PLCamera.ReverseY].SetValue(false);
                }
                else
                {
                    BaslerCam[0].Parameters[PLCamera.ReverseX].SetValue(false);
                    BaslerCam[0].Parameters[PLCamera.ReverseY].SetValue(true);
                }
                
                BaslerCam[0].Parameters[PLCamera.GainRaw].SetValue(v_OrgGain[0]);
                BaslerCam[0].Parameters[PLCamera.GammaEnable].SetValue(true);
#endif

                m__G.oCam[0].SetBlobAreaMinMax(m_BlobAreaMin, m_BlobAreaMax);
                string strScaleRotation = m__G.m_RootDirectory + "\\DoNotTouch\\ScaleNOpticalR.txt";
                double stop = 0;
                double sside = 0;
                double rtop = 0;
                double rside = 0;

                m__G.oCam[0].LoadScaleNOpticalRotation(strScaleRotation, ref stop, ref sside, ref rtop, ref rside);

                if (InvokeRequired)
                    BeginInvoke((MethodInvoker)delegate
                    {
                        btnLive2.Enabled = true;
                        btnAllLEDOn.Enabled = true;
                        btnLEDDOWN.Enabled = true;
                        btnLEDUP.Enabled = true;
                        btnHalt2.Enabled = true;
                        button11.Enabled = true;

                        radioButton10Step.Checked = true;
                        rb1step.Checked = true;
                        cbContinuosMode.Enabled = true;
                    });
            }
            TransferModelFileList();
            SetRawGainNGamma(m__G.sRecipe.iRawGain, m__G.sRecipe.iGamma);
            SetExposure(0, m__G.sRecipe.iExposure);
            LoadBackbroundNoise();
            m__G.oCam[0].LoadAuxTXTY = LoadAuxTXTY;
            m__G.oCam[0].ApplyAuxTXTY = ApplyAuxTXTY;
            LoadScaleNTheta();
            LoadAuxTXTY();
            //LoadTXTYZeroOffset();
            SetDefaultMarkConfig();
            //string ZLUTfile = m__G.m_RootDirectory + "\\DoNotTouch\\ZLUT_" + camID0 + ".txt";
            //GetZLUT(ZLUTfile);
            string strTXTYTZoffset = LoadTXTYZeroOffset();
            m__G.fManage.AddViewLog("CSH ID " + camID0 + "\t" + strTXTYTZoffset);
            MyOwner.Text += "\tID " + camID0.ToString();
            //Regstry Write ====
            Registry.LocalMachine.CreateSubKey("SOFTWARE").CreateSubKey("CSHTest");
            RegistryKey reg = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\CSHTest", true);

            if (reg.GetValue(camID0) == null)
                reg.SetValue(camID0, DateTime.Now.ToString("yyyy/MM/dd/HH:mm:ss"));
            reg.Close();
            //==================

            // 241206   // YLUT 적용안함
            //m__G.mFAL.GetYLUT(m__G.mCamID0, v_OrgROIV_min[0]);
            mLoaded = true;

            //m__G.oCam[0].RegisterDelegates(m__G.fGraph.mDriverIC.AckSignal);


            // Crop Pos File Load & Init
            bool isLoad = m__G.oCam[0].LoadCropPosFromXml(camID0);
            m__G.oCam[0].InitCrop(!isLoad);
            CropCgap = m__G.oCam[0].CropCgap;

            string motorHomeFilePath = m__G.m_RootDirectory + $"\\DoNotTouch\\StageHomePos{camID0}.txt";
            string motorCSFilePath = m__G.m_RootDirectory + $"\\DoNotTouch\\StageCSPos{camID0}.txt";
            string motorSppedFilePath = m__G.m_RootDirectory + $"\\DoNotTouch\\StageSpeed{camID0}.txt";
            // 모션
            //
            // SK 스테이지
            //m__G.mMotion = new F_Motion(motorFilePath);
            //RegisterMotorDelegates(m__G.mMotion.LogicalOrg, m__G.mMotion.SetLogicalOrg, m__G.mMotion.MoveABS6D, m__G.mMotion.MoveABS,m__G.mMotion.GetCurPos, m__G.mMotion.GetCurPos6D,m__G.mMotion.JogMove, m__G.mMotion.JogStop, m__G.mMotion.SetSpeed6D);
            //
            // PI 스테이지
            //m__G.f_PIMotion = new F_PIMotion(motorFilePath);
            //RegisterMotorDelegates(F_PIMotion._pi.SetLogicHome6D,
            //                        F_PIMotion._pi.MoveLogicHome6D,
            //                        F_PIMotion._pi.MoveAbsAxis,
            //                        F_PIMotion._pi.MoveAbs6D,
            //                        F_PIMotion._pi.GetCurMechaPosAxis,
            //                        F_PIMotion._pi.GetCurMechaPos6D,
            //                        F_PIMotion._pi.GetCurLogicPosAxis,
            //                        F_PIMotion._pi.GetCurLogicPos6D,
            //                        F_PIMotion._pi.JogRun,
            //                        F_PIMotion._pi.JogStop,
            //                        F_PIMotion._pi.SetPivot3D,
            //                        null);
            //LoadHexpodPivots();
            // SK + PI 스테이지
            if (this.InvokeRequired)
            {
                this.Invoke((MethodInvoker)(() =>
                {
                    m__G.fMotion = new F_Motion_SK_PI(motorHomeFilePath, motorCSFilePath, motorSppedFilePath);
                }));
            }
            else
            {
                m__G.fMotion = new F_Motion_SK_PI(motorHomeFilePath, motorCSFilePath, motorSppedFilePath);
            }

            RegisterMotorDelegates(m__G.fMotion.SetHome6DFormCurPos,
                                    m__G.fMotion.MoveHome6D,

                                    m__G.fMotion.MoveOrigin6D,
                                    m__G.fMotion.MoveOriginHexapod,

                                    m__G.fMotion.MoveAbsAxis,
                                    m__G.fMotion.MoveAbs6D,

                                    m__G.fMotion.MoveRelAxis,
                                    m__G.fMotion.MoveRel6D,

                                    m__G.fMotion.JogRun,
                                    m__G.fMotion.JogStop,

                                    m__G.fMotion.SetSpeedAxis,
                                    m__G.fMotion.SetSpeed6D,

                                    m__G.fMotion.SetPivot,
                                    m__G.fMotion.SetCoordinateSystem,

                                    m__G.fMotion.GetCurPosAxis,
                                    m__G.fMotion.GetCurPos6D,
                                    m__G.fMotion.GetCurPosHexapod,

                                    m__G.fMotion.MoveHexapodRotation,
                                    m__G.fMotion.MoveSkXYZ,
                                    m__G.fMotion.MoveHexapodAxis,
                                    m__G.fMotion.MoveHexapodAbs6D


                                    );
#if !OFFLINE
            if (m__G.m_bCalibrationModel)
            {
                if (m__G.fMotion.ConnectSKPI())
                {
                    m__G.fMotion.mInitialMsg = "Connection completed.";
                    if (InvokeRequired)
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            tbVsnLog.Text = "Hybrid Stage connection complete.";
                        });
                    }
                    else
                        tbVsnLog.Text = "Hybrid Stage connection complete.";
                }
                //else
                //mHybridStageAvailable = false;
            }
#endif
            // JH 스테이지
            //RegisterMotorDelegates(m__G.fManage.M_C,
            //            m__G.fManage.M_H,
            //            m__G.fManage.M_M,
            //            m__G.fManage.M_A,
            //            m__G.fManage.M_G,
            //            m__G.fManage.M_P,
            //            null,
            //            null,
            //            m__G.fManage.M_J,
            //            m__G.fManage.M_E,
            //            null,
            //            null);

        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        //private void FVision_FormClosing(object sender, FormClosingEventArgs e)
        //{
        //}
        public int GetMasterZeroCount()
        {
            string cPath = m__G.m_RootDirectory + "\\DoNotTouch\\OffsetZero";
            return Directory.GetFiles(cPath).Length;
        }
        public int GetMasterZeroIndex()
        {
            int curIndex;
            string cPath = m__G.m_RootDirectory + "\\DoNotTouch\\PreviousOffsetIndex.txt";
            StreamReader rd = new StreamReader(cPath);
            curIndex = int.Parse(rd.ReadLine());
            rd.Close();
            return curIndex;
        }
        public void SetMasterZeroIndex(int index)
        {
            string cPath = m__G.m_RootDirectory + "\\DoNotTouch\\PreviousOffsetIndex.txt";
            StreamWriter sw = new StreamWriter(cPath);
            sw.WriteLine(index);
            sw.Close();
        }
        public void InitMasterZeroList()
        {

            string[] files = Directory.GetFiles(m__G.m_RootDirectory + "\\DoNotTouch\\OffsetZero");

            if (InvokeRequired)
                BeginInvoke((MethodInvoker)delegate
                {
                    MasterList.Items.Clear();
                    for (int j = 0; j < files.Length; j++)
                    {
                        MasterList.Items.Add(Path.GetFileName(files[j]));
                    }

                });
            else
            {
                MasterList.Items.Clear();
                for (int j = 0; j < files.Length; j++)
                {
                    MasterList.Items.Add(Path.GetFileName(files[j]));
                }
            }
        }
        public void SetEdgeBand(int nband = 7)
        {
            if (m__G == null) return;
            if (m__G.oCam[0] == null) return;
            if (MILlib.mFAL == null) return;
            MILlib.mFAL.mCalcEffBand = nband;
        }
        public void SetRawGainNGamma(int lGain, double lGamma)
        {
            if (BaslerCam[0] == null) return;
            BaslerCam[0].Parameters[PLCamera.GainRaw].SetValue(lGain);
            BaslerCam[0].Parameters[PLCamera.Gamma].SetValue(lGamma);
            BaslerCam[0].Parameters[PLCamera.GammaEnable].SetValue(true);
        }
        public void SetReverseCamera(bool bReverse)
        {
            if (BaslerCam[0] == null) return;
            try
            {
                //  InitBaslerCam 과 동일한 조합
                BaslerCam[0].Parameters[PLCamera.ReverseX].SetValue(!bReverse);
                BaslerCam[0].Parameters[PLCamera.ReverseY].SetValue(bReverse);
            }
            catch (Exception ex)
            {
                m__G.fManage.AddViewLog("Reverse Camera 설정 실패 : " + ex.Message + "\r\n");
            }
        }
        public void EnableBtns(bool bEnable)
        {
            if (bEnable)
            {
                //btnSetAbsZero.Enabled = false;
            }
            else
            {
                //btnSetAbsZero.Enabled = true;
            }

            //SlowlyChk.Checked = false; //2021.08.31 added
            rbLED2.Checked = true; //2021.08.31 added
            rb1step.Checked = true;
            cbSetTXTYwithMaster.Checked = false;

            MasterList.Enabled = false;
            btnDeleteMaster.Enabled = false;
            btnAddMaster.Enabled = false;
            btnInitialTilt.Enabled = false;
            btnSetMasterTilt.Enabled = false;
            tbMasterTX.Enabled = false;
            tbMasterTY.Enabled = false;

            m_FocusedLED = 0;
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        private void panelCam1_MouseDown(object sender, MouseEventArgs e)
        {
            //if (e.Button == MouseButtons.Left)
            //{
            //    m__G.oCam[0].DrawClear();
            //    m__G.oCam[0].nBoxP1.X = (int)(e.X / ZoomFactor);
            //    m__G.oCam[0].nBoxP1.Y = (int)(e.Y / ZoomFactor);
            //}
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        private void panelCam1_MouseMove(object sender, MouseEventArgs e)
        {
            //if (e.Button == MouseButtons.Left)
            //{
            //    m__G.oCam[0].nBoxP2.X = (int)(e.X / ZoomFactor);
            //    m__G.oCam[0].nBoxP2.Y = (int)(e.Y / ZoomFactor);

            //    m__G.oCam[0].DrawClear();
            //    m__G.oCam[0].DrawDCCross(Brushes.Red);
            //    m__G.oCam[0].DrawDCBox(m__G.oCam[0].nBoxP1, m__G.oCam[0].nBoxP2, Brushes.Yellow);
            //}
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        private void panelCam2_MouseDown(object sender, MouseEventArgs e)
        {
            //if (m__G.mCamCount < 2) return;
            //if (e.Button == MouseButtons.Left)
            //{
            //    m__G.oCam[1].DrawClear();
            //    m__G.oCam[1].nBoxP1.X = (int)(e.X / ZoomFactor);
            //    m__G.oCam[1].nBoxP1.Y = (int)(e.Y / ZoomFactor);
            //}
        }

        //public void ClearImgBuf()
        //{
        //    m__G.oCam[0].DrawClear();
        //    m__G.oCam[CAM2].DrawClear();
        //}


        //------------------------------------------------------------------------------------------------------------------------------------------------
        private void panelCam2_MouseMove(object sender, MouseEventArgs e)
        {
            //if (m__G.mCamCount < 2) return;
            //if (e.Button == MouseButtons.Left)
            //{
            //    m__G.oCam[1].nBoxP2.X = (int)(e.X / ZoomFactor);
            //    m__G.oCam[1].nBoxP2.Y = (int)(e.Y / ZoomFactor);
            //    m__G.oCam[1].DrawClear();
            //    m__G.oCam[1].DrawDCCross(Brushes.Red);
            //    m__G.oCam[1].DrawDCBox(m__G.oCam[1].nBoxP1, m__G.oCam[1].nBoxP2, Brushes.Yellow);
            //}
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        private void btnLive2_Click(object sender, EventArgs e)
        {
            //label1.Text = "Number of Camera : " + m__G.mCamCount.ToString();
            //cbContinuosMode.Checked = true;
            //Thread.Sleep(200);

            StartLive();

            //m__G.oCam[1].DrawDC_Circle(Brushes.Red, 200);    // DrawCircle khkim_170920
            //Imae Crop === 
            //Task.Factory.StartNew(() => 
            //{
            //});

            //m__G.oCam[0].CropImage(0);

        }

        public void StartLive()
        {
            if(BaslerCam[0].Parameters[PLCamera.TriggerMode].GetValue() == "On") CameraReset(2, true);
            if (cbContinuosMode.InvokeRequired)
            {
                cbContinuosMode.BeginInvoke(new Action(() =>
                {
                    cbContinuosMode.Checked = true;
                }));
            }
            else
            {
                cbContinuosMode.Checked = true;
            }
            Thread.Sleep(200);

            bHaltLive = false;
            m__G.mbSuddenStop[0] = true;
            m__G.mDoingStatus = "Checking Vision";

            //m__G.fGraph.mDriverIC.SetLEDpowers((int)((mLEDcurrent[0] - 0.07) * 5000), (int)((mLEDcurrent[1] - 0.07) * 5000), m__G.mCamCount);
            m__G.fGraph.Drive_LEDs(mLEDcurrent[0], mLEDcurrent[1]);
            btnAllLEDOn.ForeColor = Color.White;

            m_bAllLEDOn = true;
            //label6.Location = new Point(10, 140);
            //label6.Text = "Live On";
            //m__G.oCam[0].DrawDC_Circle(Brushes.Red, 200);    // DrawCircle khkim_170920
            m__G.oCam[0].DrawAllRectangles();

            if(BtnAdminMode.Text == "Operate Mode")
            {
                tbInfo.Font = new Font("Malgun Gothic", 16, FontStyle.Bold);
            }
            else
            {
                tbInfo.Font = new Font("Malgun Gothic", 8, FontStyle.Regular);
            }
            if (cbLiveWithMarks.Checked && bLiveFindMark == false)
            {
                Task.Run(() => LiveFindMark());
            }
            else
            {
                if (m__G.mCamCount > 1)
                {
                    m__G.oCam[1].ClearDisp();
                    m__G.oCam[1].LiveA();
                }
                else
                {
                    m__G.oCam[0].ClearDisp();
                    m__G.oCam[0].LiveA();

                }
            }
        }

        bool bLiveFindMark = false;

        public void LiveFindMark()
        {
            //if (!bLiveFindMark)
            //    return;

            // 250326 이미 LiveFindMark 중 이라면 return 으로 조건 변경
            if (bLiveFindMark)
                return;

            m__G.mDoingStatus = "LiveFindMark";

            // 데이터 mCalibrationFullData에 저장해서 SetMasterTilt할때 마지막 데이터 사용
            mCalibrationFullData.Clear();
            double[] lCalibrationData = new double[23];

            m__G.fGraph.Drive_LEDs(m__G.sRecipe.iLEDcurrentLR, m__G.sRecipe.iLEDcurrentLL);
            Thread.Sleep(10);

            bLiveFindMark = true;
            int fcnt = 0;

            int orgmTargetTriggerCount = m__G.oCam[0].mTargetTriggerCount;
            m__G.oCam[0].mTargetTriggerCount = 3000;
            int frmCnt = 3000;
            //for (int i = 0; i < m__G.oCam[0].mTargetTriggerCount; i++)
            //    m__G.oCam[0].GrabB(i);

            for (int mi = 0; mi < 5; mi++)
                m__G.oCam[0].mMarkPosRes[mi] = new FAutoLearn.FZMath.Point2D[frmCnt + 1];


            m__G.oCam[0].SetTriggeredframeCount(frmCnt);

            MILlib.mFAL.LoadFMICandidate();
            m__G.oCam[0].PrepareFineCOG();
            MILlib.mFAL.BackupFMI();
            MILlib.mFAL.RecoverFromBackupFMI();
            m__G.oCam[0].ForceTriggerTime();
            m__G.oCam[0].mTrgBufLength = 3000;

            ChangeFiducialMark(m__G.mFAL.mCandidateIndex);
            SetDefaultMarkConfig(true);

            m__G.oCam[0].PointTo6DMotion(-1, mStdMarkPos);  //  초기 세팅한 절대좌표 기준으로 좌표값이 추출되도록 한다.

            //m__G.fVision.ProcessVisionData(frmCnt, m__G.mMaxThread);
            m__G.mbSuddenStop[0] = false;
            m__G.oCam[0].mTargetTriggerCount = orgmTargetTriggerCount;


            while (!bHaltLive)
            {
                m__G.oCam[0].DrawClear();
                DrawMarkPositions();
                m__G.oCam[0].DrawAllRectangles();

                MILlib.mFAL.LoadFMICandidate();
                MILlib.mFAL.BackupFMI();
                m__G.oCam[0].GrabB(fcnt);
                FindMarks(fcnt++);
                if (fcnt == 10000)
                    fcnt = 0;

                MILlib.mFAL.RecoverFromBackupFMI();


                if (tbInfo.InvokeRequired)
                {
                    tbInfo.BeginInvoke(new Action(() =>
                    {
                        string lstr = tbInfo.Text;
                        string[] lineStr = lstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);

                        if (lineStr.Length > 6)
                        {
                            lstr = "";
                            for (int i = 0; i < 6; i++)
                                lstr += lineStr[lineStr.Length - 6 + i] + "\r\n";


                            tbInfo.Text = lstr;
                            tbInfo.SelectionStart = tbInfo.Text.Length;
                            tbInfo.ScrollToCaret();
                        }
                    }));
                }
                else
                {
                    string lstr = tbInfo.Text;
                    string[] lineStr = lstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);

                    if (lineStr.Length > 6)
                    {
                        lstr = "";
                        for (int i = 0; i < 6; i++)
                            lstr += lineStr[lineStr.Length - 6 + i] + "\r\n";


                        tbInfo.Text = lstr;
                        tbInfo.SelectionStart = tbInfo.Text.Length;
                        tbInfo.ScrollToCaret();
                    }
                }

                Thread.Sleep(180);
                if (!cbLiveWithMarks.Checked)
                    break;
            }
            // bHaltLive = false;
            bLiveFindMark = false;

        }
        public double mExpectedYfromSideNStpTopNS = 0;
        //------------------------------------------------------------------------------------------------------------------------------------------------
        private void btnGrab2_Click(object sender, EventArgs e)
        {


            //SetDefaultMarkConfig(true);
            //DrawMarkPositions();
        }

        public void DrawMarkPositions()
        {
            //  Default Mark Position

            m__G.mbSuddenStop[0] = true;        //  왜 ?
            //MessageBox.Show("m__G.mbSuddenStop[0] = true in DrawMarkPositions()");
            System.Drawing.Point[] markPos = new System.Drawing.Point[6] {
                new System.Drawing.Point( 730, 78 ),
                new System.Drawing.Point( 234, 93 ),
                new System.Drawing.Point( 730, 255 ),
                new System.Drawing.Point( 234, 275 ),
                new System.Drawing.Point( 439, 294 ),
                new System.Drawing.Point( 532, 294 ) };

            mExpectedYfromSideNStpTopNS = markPos[5].Y - markPos[0].Y;
            //m__G.oCam[0].DrawCSHCross(Brushes.OrangeRed);

            if (m__G.mFAL != null)
            {

                //string markPosFile = m__G.mFAL.GetFileNameOfMarkPosOnPanel();
                //if (File.Exists(markPosFile))
                //{
                //    StreamReader sr = new StreamReader(markPosFile);
                //    string allLines = sr.ReadToEnd();
                //    sr.Close();
                //    List<Point> mPos = new List<Point>();
                //    string[] eachLine = allLines.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                //    for (int i = 0; i < eachLine.Length; i++)
                //    {
                //        if (eachLine[i].Length < 3)
                //            continue;
                //        string[] xypos = eachLine[i].Split(',');
                //        if (xypos.Length < 2)
                //            continue;
                //        Point lp = new Point();
                //        lp.X = int.Parse(xypos[0]);
                //        lp.Y = int.Parse(xypos[1]);
                //        mPos.Add(lp);
                //    }
                //    mExpectedYfromSideNStpTopNS = Math.Abs(mPos[0].Y - mPos[mPos.Count - 1].Y);
                //    if (mPos.Count > 0)
                //    {
                //        markPos = mPos.ToArray();
                //    }
                //}
                //m__G.mFAL.GetDefaultMarkPosOnPanel(out markPos);
                m__G.oCam[0].SetStdMarkPos(ref mStdMarkPos, Global.mMergeImgWidth, Global.mMergeImgHeight);
            }
            //m__G.oCam[0].DrawMarkPos(Brushes.Lime, markPos);
        }
        public System.Drawing.Point[] mStdMarkPos = new System.Drawing.Point[6];


        public void Wait1ms(int ms = 1)
        {
            double res = 0;
            for (int i = 0; i < 4000000 * ms; i++)
            {
                res = Math.Abs(Math.Sin(i));
                res = Math.Sqrt(Math.Sin(Math.Log10(res)));
            }

        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        // 처음 시작할때 Live 상태 아니므로 bHaltLive는 true
        //bool bHaltLive = false;
        public bool bHaltLive = true;
        public void GrabHalt()
        {
            //label6.Text = "";
            m__G.mbSuddenStop[0] = false;
            m__G.oCam[0].HaltA();
            bHaltLive = true;
            btnAllLEDOn.ForeColor = Color.SlateGray;
            m__G.mDoingStatus = "IDLE";
            m__G.mIDLEcount = 0;
            Thread.Sleep(100);
            m__G.fGraph.Drive_LEDs(0, 0);

            //m__G.oCam[0].ClearDisp();
            bThreadManualFindMarks = false;
        }
        private void btnHalt2_Click(object sender, EventArgs e)
        {
            GrabHalt();
        }

        //------------------------------------------------------------------------------------------------------------------------------------------------

        //Graphics gr;
        private void btnClear1_Click(object sender, EventArgs e)
        {
            tbVsnLog.Text = "";
            tbInfo.Text = "";
            m__G.oCam[0].DrawClear();
            if (m__G.mCamCount > 1)
            {
                m__G.oCam[1].DrawClear();
            }
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public bool RestoreROI()
        {
            for (int i = 0; i < 2; i++)
            {
                SetNewROIY(i, v_OrgROIV_min[i], (v_OrgROIV_min[i] + v_OrgROIV_height[i]), v_OrgExposure[i]);   //  재시도??
            }
            return true;
        }

        public bool AdjustROI(int Cam)
        {
            if (mAbsMark[Cam].top - mAbsMark[Cam].bottom < m__G.mVROI[Cam])
                return SetNewROIY(Cam, mAbsMark[Cam].bottom, mAbsMark[Cam].top, v_OrgExposure[Cam]);
            else
                return SetNewROIY(Cam, mAbsMark[Cam].bottom, mAbsMark[Cam].bottom + m__G.mVROI[Cam], v_OrgExposure[Cam]);
        }

        //------------------------------------------------------------------------------------------------------------------------------------------------
        //------------------------------------------------------------------------------------------------------------------------------------------------

        private void btnOISXReplay_Click(object sender, EventArgs e)
        {
            m__G.oCam[0].ClearDisp();
            m__G.oCam[0].DrawClear();
            if (m__G.mCamCount > 1)
            {
                m__G.oCam[1].ClearDisp();
                m__G.oCam[1].DrawClear();
            }

            btnOISXReplay.Enabled = false;
            btnOISXStepReplay.Enabled = false;

            Thread ThreadReplayL = new Thread(() => Process_OISXReplay(0, 0));
            ThreadReplayL.Start();
            //m_replayIndex = 0;

        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        private void Process_OISXReplay(int port, int interval = 10)
        {
            //for (int n = 0; n < m__G.m_AFPeakTimeIndex+1; n += 1)

            int nOldinterval = interval;///2021.08.31 Slowlychk added

            if (m__G.oCam[0].dAFZM_FrameCount > 0)
            {
                for (int n = 0; n < m__G.oCam[0].dAFZM_FrameCount; n++)
                {
                    m__G.oCam[0].BufCopy2Disp_OISX(n);
                    if (m__G.mCamCount > 1)
                        m__G.oCam[1].BufCopy2Disp_OISX(n);

                    Thread.Sleep(interval);
                }
            }
            else
            {
                for (int n = 0; n < m__G.fGraph.mAF_FrameCount; n++)
                {
                    m__G.oCam[0].BufCopy2Disp_OISX(n);

                    Thread.Sleep(interval);
                }
            }

            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    btnOISXReplay.Enabled = true;
                    btnOISXStepReplay.Enabled = true;
                });
            }
            else
            {
                btnOISXReplay.Enabled = true;
                btnOISXStepReplay.Enabled = true;
            }
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        //------------------------------------------------------------------------------------------------------------------------------------------------
        //------------------------------------------------------------------------------------------------------------------------------------------------

        private void btnOISYReplay_Click(object sender, EventArgs e)
        {
            m__G.oCam[0].ClearDisp();
            m__G.oCam[0].DrawClear();
            if (m__G.mCamCount > 1)
            {
                m__G.oCam[1].ClearDisp();
                m__G.oCam[1].DrawClear();
            }
            tbVsnLog.Text += "AF Step Total : " + m__G.oCam[0].dAFStep_FrameCount.ToString() + "frame \r\n";
            //btnOISYReplay.Enabled = false;

            int stepInterval = 20;
            if (m__G.oCam[0].dAFStep_FrameCount < 50)
                stepInterval = 200;

            //if (SlowlyChk.Checked) stepInterval *= 10;

            Thread ThreadReplayL = new Thread(() => Process_AFStepReplay(stepInterval));
            ThreadReplayL.Start();
            //m_replayIndex = 0;

            //Thread ThreadReplayL = new Thread(() => Process_OISYReplay(0));
            //ThreadReplayL.Start();
            //if (m__G.mCamCount > 1)
            //{
            //    Thread ThreadReplayR = new Thread(() => Process_OISYReplay(1));
            //    ThreadReplayR.Start();
            //}
            //m_replayIndex = 0;
        }

        //------------------------------------------------------------------------------------------------------------------------------------------------
        private void Process_AFStepReplay(int delay)
        {

            for (int n = 0; n < m__G.oCam[0].dAFStep_FrameCount; n++)
            {
                if (InvokeRequired)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        tbVsnLog.Text += "AF Step : " + n.ToString() + "frame Show \r\n";
                    });
                }
                else
                    tbVsnLog.Text += "AF Step : " + n.ToString() + "frame Show \r\n";

                m__G.oCam[0].BufCopy2Disp_XStep(n);
                if (m__G.mCamCount > 1)
                    m__G.oCam[1].BufCopy2Disp_XStep(n);
                Thread.Sleep(1 + delay);
            }

        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void GetCurrentROIY(int Cam, ref int ROImin, ref int ROImax, ref int exposureTime)
        {
            long tmp = 0;
            tmp = BaslerCam[Cam].Parameters[PLCamera.Width].GetValue();
            ROImin = (int)tmp;


            tmp = BaslerCam[Cam].Parameters[PLCamera.Height].GetValue();
            ROImax = (int)tmp;


            double tmpb = BaslerCam[Cam].Parameters[PLCamera.ExposureTimeAbs].GetValue();
            exposureTime = (int)tmpb;
        }



        public bool RefreshBasler(int port)
        {
            BaslerCam[port].Close();
            Thread.Sleep(100);
            BaslerCam[port].Open();
            Thread.Sleep(200);

            BaslerCam[port].Parameters[PLCamera.ClTapGeometry].SetValue("Geometry1X10_1Y");
            //if (m__G.mCamCount < 2)
            //    BaslerCam[port].Parameters[PLCamera.ReverseX].SetValue(true);
            //else
            //    BaslerCam[port].Parameters[PLCamera.ReverseX].SetValue(false);

            //BaslerCam[0].Parameters[PLCamera.ReverseY].SetValue(false);
            return true;
        }
        public bool RefreshBasler()
        {
            BaslerCam[0].Close();
            if (m__G.mCamCount > 1)
                BaslerCam[1].Close();

            Thread.Sleep(100);
            BaslerCam[0].Open();
            if (m__G.mCamCount > 1)
                BaslerCam[1].Open();
            Thread.Sleep(200);

            BaslerCam[0].Parameters[PLCamera.ClTapGeometry].SetValue("Geometry1X10_1Y");
            if (m__G.mCamCount > 1)
                BaslerCam[1].Parameters[PLCamera.ClTapGeometry].SetValue("Geometry1X10_1Y");

            //BaslerCam[0].Parameters[PLCamera.ReverseX].SetValue(true);
            //BaslerCam[0].Parameters[PLCamera.ReverseY].SetValue(false);
            //if (m__G.mCamCount > 1)
            //{
            //    BaslerCam[1].Parameters[PLCamera.ReverseX].SetValue(true);
            //    BaslerCam[1].Parameters[PLCamera.ReverseY].SetValue(false);
            //}
            //else
            //{
            //    BaslerCam[0].Parameters[PLCamera.ReverseX].SetValue(false);
            //}

            return true;
        }

        public bool ShiftROI(int Cam, int dx, int dy)
        {
            v_OrgROIH_min[Cam] = ((v_OrgROIH_min[Cam] + dx) / 8) * 8;

            if (v_OrgROIH_min[Cam] < 1)
            {
                v_OrgROIH_min[Cam] = 0;
            }
            int lROIHmax = v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam];
            if (lROIHmax > 2078)
            {
                v_OrgROIH_min[Cam] = 2079 - v_OrgROIH_width[Cam];
            }

            v_OrgROIV_min[Cam] = v_OrgROIV_min[Cam] + dy;
            if (v_OrgROIV_min[Cam] < 1)
            {
                v_OrgROIV_min[Cam] = 1;
            }
            int lROIVmax = v_OrgROIV_min[Cam] + v_OrgROIV_height[Cam];
            if (lROIVmax > 1078)
            {
                v_OrgROIV_min[Cam] = 1024 - v_OrgROIV_height[Cam];
            }

            SetNewROIXY(Cam, v_OrgROIH_min[Cam], v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam], v_OrgROIV_min[Cam], v_OrgROIV_min[Cam] + v_OrgROIV_height[Cam]);
            SaveOrgROI(1);

            return true;
        }

        public bool SetNewROIXY(int Cam)
        {
            SetNewROIXY(Cam, v_OrgROIH_min[Cam], v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam], v_OrgROIV_min[Cam], v_OrgROIV_min[Cam] + v_OrgROIV_height[Cam]);
            return true;
        }

        public int GetROIY(int Cam)
        {
            long res = BaslerCam[Cam].Parameters[PLCamera.OffsetY].GetValue();           // 사이즈 width 조절
            return (int)res;
        }
        public bool SetNewROIXY(int Cam, int fovL, int fovR, int fovU, int fovD /* L < R , U < D */)
        {
            int height = fovD - fovU + 1;
            int width = fovR - fovL + 1;
            int top = fovU;
            int left = fovL;

            if (width + left > 2040)
                left = 2040 - width;
            if (height + fovU > 1079)
                top = 1079 - height;

            BaslerCam[Cam].Parameters[PLCamera.OffsetX].SetValue(0);           // 사이즈 width 조절
            BaslerCam[Cam].Parameters[PLCamera.OffsetY].SetValue(0);       // 사이즈 Height 조절
            BaslerCam[Cam].Parameters[PLCamera.Width].SetValue(width);           // 사이즈 width 조절      
            BaslerCam[Cam].Parameters[PLCamera.Height].SetValue(height);         // 사이즈 Height 조절       
            BaslerCam[Cam].Parameters[PLCamera.OffsetX].SetValue(left);           // 사이즈 width 조절
            BaslerCam[Cam].Parameters[PLCamera.OffsetY].SetValue(top);       // 사이즈 Height 조절

            //BaslerCam[Cam].Parameters[PLCamera.ExposureTimeAbs].SetValue(v_OrgExposure[Cam]);            // 노출시간 조절, usec
            return true;
        }
        public void ChangeROIHeight(int Cam, int newHeight)
        {
            long oldOffsetY = BaslerCam[Cam].Parameters[PLCamera.OffsetY].GetValue();           // 사이즈 width 조절
            if (oldOffsetY + newHeight >= 1080)
                oldOffsetY -= (oldOffsetY + newHeight - 1080);

            BaslerCam[Cam].Parameters[PLCamera.OffsetY].SetValue(oldOffsetY);       // 사이즈 Height 조절
            BaslerCam[Cam].Parameters[PLCamera.Height].SetValue(newHeight);           // 사이즈 width 조절      khkim191106
        }
        public void ChangeROIYOffsetY(int Cam, int offsetY)
        {
            long oldHeight = BaslerCam[Cam].Parameters[PLCamera.Height].GetValue();           // 사이즈 width 조절
            if (offsetY + oldHeight >= 1080)
                offsetY = (int)(1080 - oldHeight);

            BaslerCam[Cam].Parameters[PLCamera.OffsetY].SetValue(offsetY);       // 사이즈 Height 조절
        }
        public void ChangeROIYOffsetDeltaY(int Cam, int offsetDeltaY)
        {
            long oldHeight = BaslerCam[Cam].Parameters[PLCamera.Height].GetValue();           // 사이즈 width 조절
            long oldOffsetY = BaslerCam[Cam].Parameters[PLCamera.OffsetY].GetValue();           // 사이즈 width 조절
            if (oldOffsetY + offsetDeltaY + oldHeight >= 1080)
                oldOffsetY = (int)(1080 - oldHeight);
            else
                oldOffsetY += offsetDeltaY;

            BaslerCam[Cam].Parameters[PLCamera.OffsetY].SetValue(oldOffsetY);       // 사이즈 Height 조절
        }


        public void SetExposure(int Cam, int expTime, int gainRaw = -1)
        {
            if (BaslerCam[Cam] == null) return;
            BaslerCam[Cam].Parameters[PLCamera.ExposureTimeAbs].SetValue(expTime);            // 노출시간 조절
            //if (gainRaw > 33 && gainRaw < 61)
            //    BaslerCam[Cam].Parameters[PLCamera.GainRaw].SetValue(gainRaw);
        }

        public void SetOrgExposure(int Cam)
        {
            BaslerCam[Cam].Parameters[PLCamera.ExposureTimeAbs].SetValue(v_OrgExposure[Cam]);            // 노출시간 조절, usec
            //BaslerCam[Cam].Parameters[PLCamera.GainRaw].SetValue(v_OrgGain[Cam]);           // 사이즈 Height 조절
        }

        public void SetExpGain(int Cam, int expTime/*, int analog_gain = 29*/)
        {
            BaslerCam[Cam].Parameters[PLCamera.ExposureTimeAbs].SetValue(expTime);            // 노출시간 조절, usec
            //BaslerCam[Cam].Parameters[PLCamera.GainRaw].SetValue(v_OrgGain[Cam]);           // 사이즈 Height 조절
        }

        public bool SetNewROIY(int Cam, int ROImin, int ROImax, int expTime/*, int analog_gain = 29*/)
        {
            BaslerCam[Cam].Parameters[PLCamera.Width].SetValue(40);           // 사이즈 width 조절      khkim191106
            BaslerCam[Cam].Parameters[PLCamera.Height].SetValue(10);         // 사이즈 Height 조절       khkim191106

            //BaslerCam[Cam].Parameters[PLCamera.GainRaw].SetValue(v_OrgGain[Cam]);           // 사이즈 Height 조절
            BaslerCam[Cam].Parameters[PLCamera.Width].SetValue(v_OrgROIH_width[Cam] + 1);           // 사이즈 width 조절
            BaslerCam[Cam].Parameters[PLCamera.Height].SetValue(v_OrgROIV_height[Cam] + 1);         // 사이즈 Height 조절
            BaslerCam[Cam].Parameters[PLCamera.OffsetX].SetValue(v_OrgROIH_min[Cam]);           // 사이즈 width 조절
            BaslerCam[Cam].Parameters[PLCamera.OffsetY].SetValue(ROImin);       // 사이즈 Height 조절
            BaslerCam[Cam].Parameters[PLCamera.ExposureTimeAbs].SetValue(expTime);            // 노출시간 조절, usec

            return true;
        }

        public void ShowCalParam()
        {
            //tb_AutoCalPXX1.Text = m__G.Cal_xx[0].ToString("F4");
            //tb_AutoCalPYX1.Text = m__G.Cal_yx[0].ToString("F4");
            //tb_AutoCalPXY1.Text = m__G.Cal_xy[0].ToString("F4");
            //tb_AutoCalPYY1.Text = m__G.Cal_yy[0].ToString("F4");

        }

        public void ClearCam(int numCam = 1) // 17년 1월 6일 이전버전
        {
            m__G.oCam[0].ClearDisp();
            if (m__G.mCamCount > 1)
                m__G.oCam[1].ClearDisp();
        }

        private void btnOISXStepReplay_Click(object sender, EventArgs e)
        {
            m__G.oCam[0].ClearDisp();
            m__G.oCam[0].DrawClear();
            if (m__G.mCamCount > 1)
            {
                m__G.oCam[1].ClearDisp();
                m__G.oCam[1].DrawClear();
            }
            btnOISXReplay.Enabled = false;
            btnOISXStepReplay.Enabled = false;


            Thread ThreadReplayL = new Thread(() => Process_OISXReplay(0, 1));
            ThreadReplayL.Start();
            //m_replayIndex = 0;

        }

        ////private void btnOISYStepReplay_Click(object sender, EventArgs e)
        ////{
        ////    m__G.oCam[0].ClearDisp();
        ////    m__G.oCam[0].DrawClear();
        ////    if (m__G.mCamCount > 1)
        ////    {
        ////        m__G.oCam[1].ClearDisp();
        ////        m__G.oCam[1].DrawClear();
        ////    }
        ////    tbVsnLog.Text += "Zoom Step : " + m__G.oCam[0].dAFStep_FrameCount.ToString() + "frame \r\n";

        ////    Thread ThreadReplayL = new Thread(() => Process_ZMStepReplay(20));
        ////    ThreadReplayL.Start();
        ////    m_replayIndex = 0;

        ////}
        //private void Process_ZMStepReplay(int delay)
        //{

        //    for (int n = 0; n < m__G.oCam[0].dZoomStep_FrameCount; n++)
        //    {
        //        m__G.oCam[0].BufCopy2Disp_ZMStep(n);
        //        if (m__G.mCamCount > 1)
        //            m__G.oCam[1].BufCopy2Disp_ZMStep(n);
        //        Thread.Sleep(1 + delay);
        //    }
        //}

        private void vScrollBar1_Scroll(object sender, ScrollEventArgs e)
        {

        }

        public void LEDOn(int port)
        {
            m__G.fGraph.Drive_LED(0, mLEDcurrent[0]);
            m__G.fGraph.Drive_LED(1, mLEDcurrent[1]);
        }

        public void LEDOff(int port)
        {
            m__G.fGraph.Drive_LED(0, 0);
            m__G.fGraph.Drive_LED(1, 0);
        }
        private void btnLEDUP_Click(object sender, EventArgs e)
        {
            //m_FocusedLED = 0;
            //MessageBox.Show("Focus Led : " + m_FocusedLED.ToString());
            m__G.mDoingStatus = "Checking Vision";

            int ch = m_FocusedLED;

            if (ch == 1)
            {
                if (tbLedLeft.Text.Length > 0)
                    mLEDcurrent[ch] = double.Parse(tbLedLeft.Text);
            }
            else
            {
                if (tbLedRight.Text.Length > 0)
                    mLEDcurrent[ch] = double.Parse(tbLedRight.Text);
            }

            if (mLEDcurrent[ch] > 0)
                mLEDcurrent[ch] -= 0.01;

            //m__G.oCam[0].HaltA();
            //if (m__G.mCamCount > 1)
            //    m__G.oCam[1].HaltA();

            //m__G.fGraph.mDriverIC.SetLEDpowers((int)((mLEDcurrent[0] - 0.07) * 5000), (int)((mLEDcurrent[1] - 0.07) * 5000), m__G.mCamCount);
            m__G.fGraph.Drive_LED(ch, mLEDcurrent[ch]);

            tbLedLeft.Text = mLEDcurrent[1].ToString("F3");
            tbLedRight.Text = mLEDcurrent[0].ToString("F3");

            //StartLive();

        }

        private void btnLEDDOWN_Click(object sender, EventArgs e)
        {

            //m_FocusedLED = 0;
            //MessageBox.Show("Focus Led : " + m_FocusedLED.ToString());
            m__G.mDoingStatus = "Checking Vision";

            int ch = m_FocusedLED;

            if (ch == 1)
            {
                if (tbLedLeft.Text.Length > 0)
                    mLEDcurrent[ch] = double.Parse(tbLedLeft.Text);
            }
            else
            {
                if (tbLedRight.Text.Length > 0)
                    mLEDcurrent[ch] = double.Parse(tbLedRight.Text);
            }


            if (mLEDcurrent[ch] < 5)
                mLEDcurrent[ch] += 0.01;

            //m__G.oCam[0].HaltA();
            //if (m__G.mCamCount > 1)
            //    m__G.oCam[1].HaltA();

            //m__G.fGraph.mDriverIC.SetLEDpowers((int)((mLEDcurrent[0] - 0.07) * 5000), (int)((mLEDcurrent[1] - 0.07) * 5000), m__G.mCamCount);
            m__G.fGraph.Drive_LED(ch, mLEDcurrent[ch]);

            tbLedLeft.Text = mLEDcurrent[1].ToString("F3");   //  Left
            tbLedRight.Text = mLEDcurrent[0].ToString("F3");   //  Right

            //StartLive();
        }

        private void btnFOVUp_Click(object sender, EventArgs e)
        {
            if (cbMotorized.Checked) return;    // Motor JOG Move

            int Cam = m_FocusedLED;
            if (m__G.mCamCount == 1)
                Cam = 0;

            //label6.Text = "Live On";
            m__G.oCam[0].LiveA();

            if (m__G.mCamCount > 1)
                m__G.oCam[1].LiveA();


            if (v_OrgROIV_min[Cam] > m_FovStep)
            {
                v_OrgROIV_min[Cam] -= m_FovStep;
            }
            tbVsnLog.Text = "X " + v_OrgROIH_min[Cam] + "-" + (v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam]) + ": Y " + v_OrgROIV_min[Cam] + "-" + (v_OrgROIV_min[Cam] + v_OrgROIV_height[Cam]) + "\r\n";
            SetNewROIXY(Cam, v_OrgROIH_min[Cam], (v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam]), v_OrgROIV_min[Cam], (v_OrgROIV_min[Cam] + v_OrgROIV_height[Cam]));
            SaveOrgROI(1);
        }

        private void btnFOVDown_Click(object sender, EventArgs e)
        {
            if (cbMotorized.Checked) return;    // Motor JOG Move

            int Cam = m_FocusedLED;
            if (m__G.mCamCount == 1)
                Cam = 0;

            //label6.Text = "Live On";
            m__G.oCam[0].LiveA();

            if (m__G.mCamCount > 1)
                m__G.oCam[1].LiveA();

            int lROIVmax = v_OrgROIV_min[Cam] + v_OrgROIV_height[Cam];
            if (lROIVmax < (1088 - m_FovStep))
            {
                v_OrgROIV_min[Cam] += m_FovStep;
            }
            tbVsnLog.Text = "X " + v_OrgROIH_min[Cam] + "-" + (v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam]) + ": Y " + v_OrgROIV_min[Cam] + "-" + (v_OrgROIV_min[Cam] + v_OrgROIV_height[Cam]) + "\r\n";
            SetNewROIXY(Cam, v_OrgROIH_min[Cam], (v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam]), v_OrgROIV_min[Cam], (v_OrgROIV_min[Cam] + v_OrgROIV_height[Cam]));
            SaveOrgROI(1);
        }

        private void btnFOVLeft_Click(object sender, EventArgs e)
        {
            if (cbMotorized.Checked) return;    // Motor JOG Move

            int Cam = m_FocusedLED;
            if (m__G.mCamCount == 1)
                Cam = 0;

            //label6.Text = "Live On";
            m__G.oCam[0].LiveA();

            if (m__G.mCamCount > 1)
                m__G.oCam[1].LiveA();

            if (v_OrgROIH_min[Cam] > m_FovStep)
            {
                v_OrgROIH_min[Cam] -= m_FovStep;
            }
            tbVsnLog.Text = "X " + v_OrgROIH_min[Cam] + "-" + (v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam]) + ": Y " + v_OrgROIV_min[Cam] + "-" + (v_OrgROIV_min[Cam] + v_OrgROIV_height[Cam]) + "\r\n";
            SetNewROIXY(Cam, v_OrgROIH_min[Cam], (v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam]), v_OrgROIV_min[Cam], (v_OrgROIV_min[Cam] + v_OrgROIV_height[Cam]));
            SaveOrgROI(1);
        }

        private void btnFOVRight_Click(object sender, EventArgs e)
        {
            if (cbMotorized.Checked) return;    // Motor JOG Move

            int Cam = m_FocusedLED;
            if (m__G.mCamCount == 1)
                Cam = 0;

            //label6.Text = "Live On";
            m__G.oCam[0].LiveA();

            if (m__G.mCamCount > 1)
                m__G.oCam[1].LiveA();

            int lROIHmax = v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam];
            if (lROIHmax < (2088 - m_FovStep))
            {
                v_OrgROIH_min[Cam] += m_FovStep;
            }
            tbVsnLog.Text = "X " + v_OrgROIH_min[Cam] + "-" + (v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam]) + ": Y " + v_OrgROIV_min[Cam] + "-" + (v_OrgROIV_min[Cam] + v_OrgROIV_height[Cam]) + "\r\n";
            SetNewROIXY(Cam, v_OrgROIH_min[Cam], (v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam]), v_OrgROIV_min[Cam], (v_OrgROIV_min[Cam] + v_OrgROIV_height[Cam]));
            SaveOrgROI(1);
        }
        public void SaveOrgROI(int camCount = 2)
        {
            while (m_bSaveOrgROI)
                Thread.Sleep(10);

            m_bSaveOrgROI = true;

            string filename = m__G.m_RootDirectory + "\\DoNotTouch\\LastOrgROI" + camID0 + ".txt";
            StreamWriter wr = new StreamWriter(filename);
            for (int i = 0; i < camCount; i++)
            {
                wr.WriteLine(v_OrgROIH_min[i].ToString());
                wr.WriteLine((v_OrgROIH_min[i] + v_OrgROIH_width[i]).ToString());
                wr.WriteLine(v_OrgROIV_min[i].ToString());
                wr.WriteLine((v_OrgROIV_min[i] + v_OrgROIV_height[i]).ToString());
            }
            wr.Close();
            // YLUT 적용안함.
            //m__G.mFAL.GetYLUT(m__G.mCamID0, v_OrgROIV_min[0]);
            m_bSaveOrgROI = false;
        }

        //public void ReadVisionParam()
        //{
        //    string filename = "VisionParam.txt";
        //    if (!File.Exists(filename)) return;
        //    StreamReader sr = new StreamReader(filename);
        //    string allData = sr.ReadToEnd();
        //    sr.Close();
        //    string[] mylines = allData.Split("\n".ToCharArray());

        //    string[] figures = mylines[0].Split('\t');
        //    m_TopViewThresh = Convert.ToInt32(figures[0]);
        //    figures = mylines[1].Split('\t');
        //    m_TopViewMarkMax = Convert.ToInt32(figures[0]);
        //    figures = mylines[2].Split('\t');
        //    m_SideViewThresh = Convert.ToInt32(figures[0]);
        //    figures = mylines[3].Split('\t');
        //    m_SideViewMarkMin = Convert.ToInt32(figures[0]);
        //    figures = mylines[4].Split('\t');
        //    m_BlobAreaMin = Convert.ToInt32(figures[0]);
        //    figures = mylines[5].Split('\t');
        //    m_BlobAreaMax = Convert.ToInt32(figures[0]);
        //    figures = mylines[6].Split('\t');
        //    m_FakeMark = Convert.ToDouble(figures[0]);
        //}

        public void ReadOrgROI(int camCount = 2)
        {
            string filename = m__G.m_RootDirectory + "\\DoNotTouch\\LastOrgROI" + camID0 + ".txt";
            if (!File.Exists(filename)) return;
            StreamReader sr = new StreamReader(filename);
            int tmp = 0;
            for (int i = 0; i < camCount; i++)
            {
                v_OrgROIH_min[i] = Convert.ToInt32(sr.ReadLine());
                tmp = Convert.ToInt32(sr.ReadLine());
                v_OrgROIV_min[i] = Convert.ToInt32(sr.ReadLine());
                tmp = Convert.ToInt32(sr.ReadLine());
            }
            sr.Close();
        }
        //public void SaveZeroGap(int camCount = 2)
        //{
        //    string filename = m__G.m_RootDirectory + "\\DoNotTouch\\LastGap.txt";
        //    StreamWriter wr = new StreamWriter(filename);

        //    for (int i = 0; i < camCount; i++)
        //    {
        //        //m__G.mZeroXgap[0, 0] = mxL1gap[0] = LcamL2xgap;    //  Left Cam Lens 2, X gap between Mark
        //        //m__G.mZeroXgap[0, 1] = mxL2gap[0] = LcamL3xgap;    //  Left Cam Lens 3, X gap between Mark
        //        //m__G.mZeroXgap[1, 0] = mxL1gap[1] = RcamL2xgap;    //  Right Cam Lens 2, X gap between Mark
        //        //m__G.mZeroXgap[1, 1] = mxL2gap[1] = RcamL3xgap;    //  Right Cam Lens 3, X gap between Mark

        //        wr.WriteLine(m__G.mZeroXgap[i, 0].ToString("F4"));
        //        wr.WriteLine(m__G.mZeroYgap[i, 0].ToString("F4"));
        //        wr.WriteLine(m__G.mZeroXgap[i, 1].ToString("F4"));
        //        wr.WriteLine(m__G.mZeroYgap[i, 1].ToString("F4"));
        //    }
        //    wr.Close();
        //}
        //public void ReadZeroGap(int camCount = 2)
        //{
        //    string filename = "LastGap.txt";
        //    if (!File.Exists(filename)) return;
        //    StreamReader sr = new StreamReader(filename, System.Text.Encoding.Default);
        //    for (int i = 0; i < camCount; i++)
        //    {
        //        //m__G.mZeroXgap[0, 0] = mxL1gap[0] = LcamL2xgap;    //  Left Cam Lens 2, X gap between Mark
        //        //m__G.mZeroXgap[0, 1] = mxL2gap[0] = LcamL3xgap;    //  Left Cam Lens 3, X gap between Mark
        //        //m__G.mZeroXgap[1, 0] = mxL1gap[1] = RcamL2xgap;    //  Right Cam Lens 2, X gap between Mark
        //        //m__G.mZeroXgap[1, 1] = mxL2gap[1] = RcamL3xgap;    //  Right Cam Lens 3, X gap between Mark

        //        m__G.mZeroXgap[i, 0] = Convert.ToDouble(sr.ReadLine()); //  Lens 2  dx
        //        m__G.mZeroYgap[i, 0] = Convert.ToDouble(sr.ReadLine()); //  Lens 2  dy
        //        m__G.mZeroXgap[i, 1] = Convert.ToDouble(sr.ReadLine()); //  Lens 3  dx
        //        m__G.mZeroYgap[i, 1] = Convert.ToDouble(sr.ReadLine()); //  Lens 3  dy
        //    }
        //    sr.Close();

        //}

        private void btnLoadUnloadR_Click(object sender, EventArgs e)
        {

        }

        public List<double[]> mCalibrationFullData = new List<double[]>();  //  (um, min)
        public List<double[]> mGageFullData = new List<double[]>();         //  (um)
        public List<double[]> mPrismTXTYTZ = new List<double[]>();         //  (um)
        public List<double[]> mStdevTXTYTZ = new List<double[]>();  //  (um, min)
        public List<double[]> mProbe_raw_Data = new List<double[]>();
        public List<double[]> mProbe_glass_compensation_Data = new List<double[]>();
        //public List<double[]> mProbeTZ = new List<double[]>();

        //public void JHMotorizedFindMarks(int Nth, bool IsOrg, bool IsSave = true)
        //{
        //    m__G.mDoingStatus = "Checking Vision";

        //    int mavNum = 4;

        //    m__G.oCam[0].mTargetTriggerCount = 3000;
        //    m__G.oCam[0].dAFZM_FrameCount = 9;
        //    m__G.oCam[0].mTrgBufLength = MILlib.MAX_TRGGRAB_COUNT;
        //    double[] gageData = null;

        //    for (int mi = 0; mi < 5; mi++)
        //        m__G.oCam[0].mMarkPosRes[mi] = new FAutoLearn.FZMath.Point2D[mavNum + 1];

        //    /////////////////////////////////////////////////////////////////////////
        //    // 자화로 대체
        //    // gageData = 현재 값 읽어오기;
        //    ///////////////////////////////////////////////////////////////////////////////

        //    for (int i = 0; i < mavNum; i++)
        //        m__G.oCam[0].GrabB(i + 1, true);    //  1 ~ mavNum 영상이 바뀜, 0번 영상은 그대로 유지

        //    if (IsOrg)
        //    {
        //        MILlib.mFAL.LoadFMICandidate();
        //        MILlib.mFAL.BackupFMI();
        //        SetDefaultMarkConfig(true);
        //    }

        //    double minscale = (180 / Math.PI * 60) / mavNum;                           //  rad to min
        //    double umscale = (5.5 / Global.LensMag) / mavNum;                           //  rad to min

        //    m__G.oCam[0].SetTriggeredframeCount(mavNum + 1);

        //    //int numFMIcandidate = m__G.mFAL.GetNumFMICandidate();
        //    string[] strtmp = new string[2] { "", "" };
        //    m__G.mbSuddenStop[0] = false;
        //    TextBox[] ltextBox = new TextBox[2] { tbInfo, tbVsnLog };

        //    double[] lCalibrationData = new double[23];

        //    int ci = 0;
        //    strtmp[ci] = "";
        //    m__G.mFAL.mCandidateIndex = ci;

        //    if (IsOrg)
        //        ChangeFiducialMark(ci);

        //    if (IsOrg)
        //    {

        //        m__G.oCam[0].PrepareFineCOG();
        //        m__G.oCam[0].PointTo6DMotion(-1, mStdMarkPos);  //  초기 세팅한 절대좌표 기준으로 좌표값이 추출되도록 한다.
        //        m__G.oCam[0].FineCOG(true, 0, 0);    // 마크찾기
        //    }
        //    m__G.oCam[0].FineCOG(false, 1, 0);    // 마크찾기
        //    m__G.oCam[0].FineCOG(false, 2, 0);    // 마크찾기
        //    m__G.oCam[0].FineCOG(false, 3, 0);    // 마크찾기
        //    m__G.oCam[0].FineCOG(false, 4, 0);    // 마크찾기

        //    if (ci != 0)
        //        m__G.mFAL.mFZM.mbCompY = ci;
        //    else
        //        m__G.mFAL.mFZM.mbCompY = 0;
        //    double sx = 0;
        //    double sy = 0;
        //    double sz = 0;
        //    double tx = 0;
        //    double ty = 0;
        //    double tz = 0;

        //    for (int findex = 1; findex < mavNum + 1; findex++)
        //    {
        //        //NthMeasure(findex, true);

        //        //strtmp += "\r\n" + findex.ToString() + "\t" + m__G.oCam[0].mAvgLED[findex].ToString("F3") + "\t";

        //        sx += m__G.oCam[0].mC_pX[findex] * umscale;
        //        sy += m__G.oCam[0].mC_pY[findex] * umscale;
        //        sz += m__G.oCam[0].mC_pZ[findex] * umscale;
        //        tx += m__G.oCam[0].mC_pTX[findex] * minscale;   //  radian to minute
        //        ty += m__G.oCam[0].mC_pTY[findex] * minscale;   //  radian to minute
        //        tz += m__G.oCam[0].mC_pTZ[findex] * minscale;   //  radian to minute
        //    }
        //    lCalibrationData[0] = sx;
        //    lCalibrationData[1] = sy;
        //    lCalibrationData[2] = sz;
        //    lCalibrationData[3] = tx;
        //    lCalibrationData[4] = ty;
        //    lCalibrationData[5] = tz;

        //    strtmp[ci] = Nth.ToString() + "\t"
        //           + lCalibrationData[0].ToString("F2") + "\t"
        //           + lCalibrationData[1].ToString("F2") + "\t"
        //           + lCalibrationData[2].ToString("F2") + "\t"
        //           + lCalibrationData[3].ToString("F2") + "\t"
        //           + lCalibrationData[4].ToString("F2") + "\t"
        //           + lCalibrationData[5].ToString("F2") + "\t";

        //    double[] xavg = new double[12];
        //    double[] yavg = new double[12];
        //    for (int findex = 1; findex < mavNum + 1; findex++)
        //    {
        //        for (int i = 0; i < 12; i++)
        //        {
        //            if (m__G.oCam[0].mAzimuthPts[findex][i].X == 0) continue;
        //            xavg[i] += m__G.oCam[0].mAzimuthPts[findex][i].X / mavNum;
        //            yavg[i] += m__G.oCam[0].mAzimuthPts[findex][i].Y / mavNum;
        //        }
        //    }
        //    int kk = 0;
        //    for (int i = 0; i < 12; i++)
        //    {
        //        if (xavg[i] == 0) continue;
        //        strtmp[ci] += xavg[i].ToString("F3") + "\t" + yavg[i].ToString("F3") + "\t";

        //        lCalibrationData[6 + 2 * kk] = xavg[i];
        //        lCalibrationData[6 + 2 * kk + 1] = yavg[i];
        //        kk++;
        //    }
        //    if (gageData != null)
        //    {
        //        if (gageData.Length == 6)
        //        {
        //            // 자화 부호 맞춰야함.
        //            lCalibrationData[16] = gageData[0];   // um
        //            lCalibrationData[17] = gageData[1];   // um
        //            lCalibrationData[18] = gageData[2];   // um
        //            lCalibrationData[19] = gageData[3]; // min          // TX   acr min
        //            lCalibrationData[20] = gageData[4]; // min          // TY   acr min
        //            lCalibrationData[21] = gageData[5]; // min          // TZ   acr min

        //            //  출력은 um, arcmin
        //            strtmp[ci] += lCalibrationData[16].ToString("F1") + "\t" + lCalibrationData[17].ToString("F1") + "\t" + lCalibrationData[18].ToString("F1")
        //                 + "\t" + lCalibrationData[19].ToString("F1") + "\t" + lCalibrationData[20].ToString("F1") + "\t" + lCalibrationData[21].ToString("F1");
        //        }
        //    }
        //    if (ci == 0 && IsSave)
        //    {
        //        mCalibrationFullData.Add(lCalibrationData);
        //        mGageFullData.Add(gageData);
        //    }


        //    if (InvokeRequired)
        //    {
        //        BeginInvoke((MethodInvoker)delegate
        //        {
        //            DrawMarkDetected();
        //            //pictureBox2.Image = BitmapConverter.ToBitmap(MILlib.mFAL.mSourceImg[0]);
        //            if (ltextBox[0].Text.Length > 7000)
        //                ltextBox[0].Text = strtmp[0] + "\r\n";
        //            else
        //                ltextBox[0].Text += strtmp[0] + "\r\n";

        //            ltextBox[0].SelectionStart = ltextBox[0].Text.Length;
        //            ltextBox[0].ScrollToCaret();
        //        });
        //    }
        //    else
        //    {
        //        DrawMarkDetected();
        //        //pictureBox2.Image = BitmapConverter.ToBitmap(MILlib.mFAL.mSourceImg[0]);

        //        if (ltextBox[0].Text.Length > 7000)
        //            ltextBox[0].Text = strtmp[0] + "\r\n";
        //        else
        //            ltextBox[0].Text += strtmp[0] + "\r\n";

        //        ltextBox[0].SelectionStart = ltextBox[0].Text.Length;
        //        ltextBox[0].ScrollToCaret();
        //    }
        //    //if (InvokeRequired)
        //    //{
        //    //    BeginInvoke((MethodInvoker)delegate
        //    //    {
        //    //        if (ltextBox[1].Text.Length > 7000)
        //    //            ltextBox[1].Text = strtmp[1] + "\r\n";
        //    //        else
        //    //            ltextBox[1].Text += strtmp[1] + "\r\n";

        //    //        ltextBox[1].SelectionStart = ltextBox[1].Text.Length;
        //    //        ltextBox[1].ScrollToCaret();
        //    //    });
        //    //}
        //    //else
        //    //{
        //    //    if (ltextBox[1].Text.Length > 2000)
        //    //        ltextBox[1].Text = strtmp[1] + "\r\n";
        //    //    else
        //    //        ltextBox[1].Text += strtmp[1] + "\r\n";

        //    //    ltextBox[1].SelectionStart = ltextBox[1].Text.Length;
        //    //    ltextBox[1].ScrollToCaret();
        //    //}

        //    MILlib.mFAL.RecoverFromBackupFMI();
        //    m__G.mDoingStatus = "IDLE";
        //    m__G.mIDLEcount = 0;
        //}

        public double GetStdevOfArray(double[] x, int startIndex, int count)
        {
            double res = 0;
            double mean = 0;
            for (int i = startIndex; i < startIndex + count; i++)
            {
                mean += x[i];
            }
            mean /= count;
            double SumOfSquare = 0;
            for (int i = startIndex; i < startIndex + count; i++)
            {
                SumOfSquare += Math.Pow(x[i] - mean, 2);
            }
            res = Math.Sqrt(SumOfSquare / count);
            return res;
        }
        public void MotorizedFindMarks(int Nth, bool IsOrg, bool IsSave = true)
        {
            m__G.mDoingStatus = "Checking Vision";

            int mavNum = 4;  //16   4Line => 4 으로 충분, 임시로 1
            bool bAvg = true;
            if (m__G.m_bPrismCS || lgTest)
                mavNum = 4;  //4
            if (mNumRepeatInSweep > 1)
            {
                mavNum = mNumRepeatInSweep;
                bAvg = false;
            }

            m__G.oCam[0].mTargetTriggerCount = 3000;
            m__G.oCam[0].dAFZM_FrameCount = 9;
            m__G.oCam[0].mTrgBufLength = MILlib.MAX_TRGGRAB_COUNT;
            double[] gageData = null;
            //double[] gageData2 = null;

            for (int mi = 0; mi < 5; mi++)
                m__G.oCam[0].mMarkPosRes[mi] = new FAutoLearn.FZMath.Point2D[mavNum + 1];

            ///////////////////////////////////////////////////////////////////////////////
            ///////////////////////////////////////////////////////////////////////////////
            //double[] lProbeTZ = new double[2];
            //  Grab 과 가장 가까운 시점에 gage 를 읽어들인다.
            if (m__G.mGageCounter != null)
            {
                m__G.mGageCounter.m__G = m__G;

                if (m__G.m_bCalibrationModel)
                {
                    if (!mbReadProbeTZ1TZ2)
                        gageData = m__G.mGageCounter.ReadPortAll(false, false, true, true, false, false, false);
                    else
                        gageData = m__G.mGageCounter.ReadPortAll();

                    //int x = (int)(gageData[0] + 1500) / 2;
                    //if (x >= 0 && x <= 1500)
                    //    gageData[0] += ProbeCompX[x];
                    //else if (x < 0)
                    //    gageData[0] += ProbeCompX[0];
                    //else if (x > 1500)
                    //    gageData[0] += ProbeCompX[1500];

                    //int y = (int)(gageData[1] + 1500) / 2;
                    //if (y >= 0 && x <= 1500)
                    //    gageData[1] += ProbeCompY[y];
                    //else if (y < 0)
                    //    gageData[1] += ProbeCompY[0];
                    //else if (y > 1500)
                    //    gageData[1] += ProbeCompY[1500];
                }
            }
            ///////////////////////////////////////////////////////////////////////////////
            ///////////////////////////////////////////////////////////////////////////////

            for (int i = 0; i < mavNum; i++)
                m__G.oCam[0].GrabB(i + 1, true);    //  1 ~ mavNum 영상이 바뀜, 0번 영상은 그대로 유지

            if (IsOrg)
            {
                MILlib.mFAL.LoadFMICandidate();
                MILlib.mFAL.BackupFMI();
                SetDefaultMarkConfig(true);
            }

            double minscale = (180 / Math.PI * 60) / mavNum;                           //  rad to min
            double umscale = (5.5 / Global.LensMag) / mavNum;                           //  pixel to um
            if (!bAvg)
            {
                minscale = (180 / Math.PI * 60);                           //  rad to min
                umscale = (5.5 / Global.LensMag);                           //  pixel to um
            }
            m__G.oCam[0].SetTriggeredframeCount(mavNum + 1);

            //int numFMIcandidate = m__G.mFAL.GetNumFMICandidate();
            string[] strtmp = new string[2] { "", "" };
            m__G.mbSuddenStop[0] = false;
            TextBox[] ltextBox = new TextBox[2] { tbInfo, tbVsnLog };

            double[] lCalibrationData = new double[22]; // 33
            double[] lStdevTXTYTZ = new double[6];
            double[] lPrismTXTYTZ = new double[3];

            double[] lProbeData = new double[7];
            double[] lProbeeGlassCompensationData = new double[7];
            //* 250404 Probe Z(TY1, TY2) 디버깅 *//
            // [0. Probe TY1, TY2 평균] , [1. X거리, Y거리에 따른 Z 보정 (최종)]
            //double[] probeZ = new double[2];
            //***********************************//


            int ci = 0;
            strtmp[ci] = "";
            m__G.mFAL.mCandidateIndex = ci;

            if (IsOrg)
                ChangeFiducialMark(ci);

            if (IsOrg)
            {

                m__G.oCam[0].PrepareFineCOG();
                m__G.oCam[0].PointTo6DMotion(-1, mStdMarkPos);  //  초기 세팅한 절대좌표 기준으로 좌표값이 추출되도록 한다.
                //m__G.oCam[0].FineCOG(true, 0, 0);    // 마크찾기
            }

            //if (m__G.m_bPrismCS)
            //{
            //    Task[] taskArray = new Task[5];

            //    m__G.fManage.AddViewLog(string.Format("FineCOG Parallel\r\n"));
            //    int count = mavNum + 1;
            //    Task task1 = Task.Run(() => {
            //        for (int findex = 1; findex < mavNum + 1; findex+=5)
            //            m__G.oCam[0].FineCOG(false, findex, 0);    // 마크찾기
            //    });
            //    taskArray[0] = task1;
            //    Task task2 = Task.Run(() => {
            //        for (int findex = 2; findex < mavNum + 1; findex += 5)
            //            m__G.oCam[0].FineCOG(false, findex, 1);    // 마크찾기
            //    });
            //    taskArray[1] = task2;
            //    Task task3 = Task.Run(() => {
            //        for (int findex = 3; findex < mavNum + 1; findex += 5)
            //            m__G.oCam[0].FineCOG(false, findex, 2);    // 마크찾기
            //    });
            //    taskArray[2] = task3;
            //    Task task4 = Task.Run(() => {
            //        for (int findex = 4; findex < mavNum + 1; findex += 5)
            //            m__G.oCam[0].FineCOG(false, findex, 3);    // 마크찾기
            //    });
            //    taskArray[3] = task4;
            //    Task task5 = Task.Run(() => {
            //        for (int findex = 5; findex < mavNum + 1; findex += 5)
            //            m__G.oCam[0].FineCOG(false, findex, 4);    // 마크찾기
            //    });
            //    taskArray[4] = task5;
            //    Task.WaitAll(taskArray);
            //}
            //else
            //{
            int HowManyThread = 20;
            List<int> taskIndices = new List<int>();
            for (int i = 0; i < HowManyThread; i++)
            {
                mb_FinishCalcVision[i] = false;
                mDebugCalcVisionCount[i] = 0;
                taskIndices.Add(i);
            }
            Parallel.ForEach(taskIndices, taskIndex =>
            {
                CalcVisionData(0, taskIndex, mavNum, HowManyThread, taskIndex, false);
            });

            if (ci != 0)
                m__G.mFAL.mFZM.mbCompY = ci;
            else
                m__G.mFAL.mFZM.mbCompY = 0;

            double sx = 0;
            double sy = 0;
            double sz = 0;
            double tx = 0;
            double ty = 0;
            double tz = 0;
            double newtx = 0;

            //double[] lPrismTXTYTZ = new double[3];
            double[] lProbePrismTXTYTZ = new double[3];
            //double[] lErrorPrismTXTYTZ = new double[3];
            bool bGageOn = false;

            double[] xavg = new double[12];
            double[] yavg = new double[12];
            int kk = 0;

            if (bAvg)
            {

                for (int findex = 1; findex < mavNum + 1; findex++)
                {
                    //NthMeasure(findex, true);

                    //strtmp += "\r\n" + findex.ToString() + "\t" + m__G.oCam[0].mAvgLED[findex].ToString("F3") + "\t";
                    sx += m__G.oCam[0].mC_pX[findex] * umscale;
                    sy += m__G.oCam[0].mC_pY[findex] * umscale;
                    sz += m__G.oCam[0].mC_pZ[findex] * umscale;
                    tx += m__G.oCam[0].mC_pTX[findex] * minscale;   //  Radian to minute / mavNum
                    ty += m__G.oCam[0].mC_pTY[findex] * minscale;   //  Radian to minute / mavNum
                    tz += m__G.oCam[0].mC_pTZ[findex] * minscale;   //  Radian to minute / mavNum
                    newtx += m__G.oCam[0].mC_pNewTX[findex];
                }

                newtx = newtx / mavNum;

                if (m__G.m_bPrismCS)
                {
                    lStdevTXTYTZ[0] = GetStdevOfArray(m__G.oCam[0].mC_pTX, 1, mavNum) * RAD_To_MIN; //  Radian to Arcminute
                    lStdevTXTYTZ[1] = GetStdevOfArray(m__G.oCam[0].mC_pTY, 1, mavNum) * RAD_To_MIN;
                    lStdevTXTYTZ[2] = GetStdevOfArray(m__G.oCam[0].mC_pTZ, 1, mavNum) * RAD_To_MIN;

                    //  CSHead 좌표계 기준으로 계산된 평균치만 Prism 좌표계로 변환해서 lPrismTXTYTZ 에 저장
                    lPrismTXTYTZ = MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(tx, ty, tz, true);
                    double compPTYforT45 = 0;
                    double compPTYforPTX = 0;
                    lPrismTXTYTZ[2] = MILlib.mFAL.CompensateP45TZ(lPrismTXTYTZ[2], ty, tz, ref compPTYforT45);
                    lPrismTXTYTZ[0] = MILlib.mFAL.CompensateP45TX(lPrismTXTYTZ[0], ty, tz, ref compPTYforPTX);
                    lPrismTXTYTZ[1] = lPrismTXTYTZ[1] - compPTYforT45 - compPTYforPTX;
                    tx = lPrismTXTYTZ[1];
                }

                lCalibrationData[0] = sx;//-sx;
                lCalibrationData[1] = sy;//sy;
                lCalibrationData[2] = sz;//-sz;
                lCalibrationData[3] = tx;//tx;
                lCalibrationData[4] = ty;//-ty;
                lCalibrationData[5] = tz;//-tz;
                strtmp[ci] = Nth.ToString() + "\t"
                       + lCalibrationData[0].ToString("F2") + "\t"
                       + lCalibrationData[1].ToString("F2") + "\t"
                       + lCalibrationData[2].ToString("F2") + "\t"
                       + lCalibrationData[3].ToString("F2") + "\t"
                       + lCalibrationData[4].ToString("F2") + "\t"
                       + lCalibrationData[5].ToString("F2") + "\t";

                xavg = new double[12];
                yavg = new double[12];
                for (int findex = 1; findex < mavNum + 1; findex++)
                {
                    for (int i = 0; i < 12; i++)
                    {
                        if (m__G.oCam[0].mAzimuthPts[findex][i].X == 0) continue;
                        xavg[i] += m__G.oCam[0].mAzimuthPts[findex][i].X / mavNum;  //mFAL.FineCOG 에서 얻어진 좌표값이 mAzimuthPts 에 저장되어있다.
                        yavg[i] += m__G.oCam[0].mAzimuthPts[findex][i].Y / mavNum;  //mFAL.FineCOG 에서 얻어진 좌표값이 mAzimuthPts 에 저장되어있다.
                    }
                }
                kk = 0;
                for (int i = 0; i < 12; i++)
                {
                    if (xavg[i] == 0) continue;
                    strtmp[ci] += xavg[i].ToString("F3") + "\t" + yavg[i].ToString("F3") + "\t";

                    lCalibrationData[6 + 2 * kk] = xavg[i];         //mFAL.FineCOG 에서 얻어진 좌표값이 lCalibrationData 에 저장된다.
                    lCalibrationData[6 + 2 * kk + 1] = yavg[i];     //mFAL.FineCOG 에서 얻어진 좌표값이 lCalibrationData 에 저장된다.
                    kk++;
                }
                if (gageData != null)
                {
                    if (gageData.Length == 7)
                    {
                        bGageOn = true;

                        double[] XYTz = new double[3];
                        XYTz[0] = gageData[0];
                        XYTz[1] = gageData[1];
                        XYTz[2] = Math.Atan((gageData[2] - gageData[3]) / 45000);  //  45mm
                        double[] TxTyZ = new double[3];
                        TxTyZ[0] = Math.Atan((gageData[4] - (gageData[5] + gageData[6]) / 2) / 83000);  //  83mm
                        TxTyZ[1] = Math.Atan((gageData[5] - gageData[6]) / 120000);  //  120mm
                        TxTyZ[2] = (gageData[5] + gageData[6]) / 2;  //  120mm

                        //mbFigorgLoaded = false; // fixed stage
                        double compZ = ProbeZcompensationForTXTY(XYTz[0], XYTz[1], TxTyZ[2], TxTyZ[0] /*- mPorg.TX * MIN_To_RAD*/, TxTyZ[1] /*- mPorg.TY * MIN_To_RAD*/);

                        lCalibrationData[16] = XYTz[0]; // um
                        lCalibrationData[17] = XYTz[1]; // um
                        lCalibrationData[18] = compZ;// TxTyZ[2]; // um
                        lCalibrationData[19] = TxTyZ[0] * RAD_To_MIN;       // TX   radian -> min으로 통일
                        lCalibrationData[20] = TxTyZ[1] * RAD_To_MIN;       // TY   radian -> min으로 통일
                        lCalibrationData[21] = -XYTz[2] * RAD_To_MIN;       // TZ   radian -> min으로 통일  241216 부호 변경

                        strtmp[ci] += lCalibrationData[16].ToString("F1") + "\t" + lCalibrationData[17].ToString("F1") + "\t" + lCalibrationData[18].ToString("F1") + "\t" + lCalibrationData[19].ToString("F1") + "\t"
                            + lCalibrationData[20].ToString("F1") + "\t" + lCalibrationData[21].ToString("F1");// + "\t" + lCalibrationData[22].ToString("F1");

                    }

                    if (m__G.m_bPrismCS)
                    {
                        if (bGageOn)
                        {
                            lProbePrismTXTYTZ = MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(lCalibrationData[19], lCalibrationData[20], lCalibrationData[21], true, true);
                            lProbePrismTXTYTZ[1] = lCalibrationData[19];

                            strtmp[ci] += "\t" + lPrismTXTYTZ[0].ToString("F5") + "\t" + lPrismTXTYTZ[1].ToString("F5") + "\t" + lPrismTXTYTZ[2].ToString("F5") + "\t" +
                                            lProbePrismTXTYTZ[0].ToString("F5") + "\t" + lProbePrismTXTYTZ[1].ToString("F5") + "\t" + lProbePrismTXTYTZ[2].ToString("F5");
                        }
                        else
                        {
                            strtmp[ci] += "\t" + lPrismTXTYTZ[0].ToString("F5") + "\t" + lPrismTXTYTZ[1].ToString("F5") + "\t" + lPrismTXTYTZ[2].ToString("F5");
                        }
                    }
                }
            }
            else
            {
                for (int findex = 1; findex < mavNum + 1; findex++)
                {
                    lCalibrationData = new double[22]; // 33
                    lCalibrationData[0] = m__G.oCam[0].mC_pX[findex] * umscale;
                    lCalibrationData[1] = m__G.oCam[0].mC_pY[findex] * umscale;
                    lCalibrationData[2] = m__G.oCam[0].mC_pZ[findex] * umscale;
                    lCalibrationData[3] = m__G.oCam[0].mC_pTX[findex] * minscale;   //  Radian to minute / mavNum
                    lCalibrationData[4] = m__G.oCam[0].mC_pTY[findex] * minscale;   //  Radian to minute / mavNum
                    lCalibrationData[5] = m__G.oCam[0].mC_pTZ[findex] * minscale;   //  Radian to minute / mavNum

                    if (findex == 1)
                    {
                        lStdevTXTYTZ[0] = GetStdevOfArray(m__G.oCam[0].mC_pTX, 1, mavNum) * RAD_To_MIN; //  Radian to Arcminute
                        lStdevTXTYTZ[1] = GetStdevOfArray(m__G.oCam[0].mC_pTY, 1, mavNum) * RAD_To_MIN;
                        lStdevTXTYTZ[2] = GetStdevOfArray(m__G.oCam[0].mC_pTZ, 1, mavNum) * RAD_To_MIN;
                    }
                    kk = 0;
                    for (int i = 0; i < 12; i++)
                    {
                        if (m__G.oCam[0].mAzimuthPts[findex][i].X == 0) continue;

                        lCalibrationData[6 + 2 * kk] = m__G.oCam[0].mAzimuthPts[findex][i].X;  //mFAL.FineCOG 에서 얻어진 좌표값이 mAzimuthPts 에 저장되어있다.
                        lCalibrationData[6 + 2 * kk + 1] = m__G.oCam[0].mAzimuthPts[findex][i].Y;  //mFAL.FineCOG 에서 얻어진 좌표값이 mAzimuthPts 에 저장되어있다.
                        kk++;
                    }


                    if (m__G.m_bPrismCS)
                    {
                        //  CSHead 좌표계 기준으로 계산된 평균치만 Prism 좌표계로 변환해서 lPrismTXTYTZ 에 저장
                        lPrismTXTYTZ = MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(lCalibrationData[3], lCalibrationData[4], lCalibrationData[5], true);
                        double compPTYforT45 = 0;
                        double compPTYforPTX = 0;
                        lPrismTXTYTZ[2] = MILlib.mFAL.CompensateP45TZ(lPrismTXTYTZ[2], lCalibrationData[4], lCalibrationData[5], ref compPTYforT45);
                        lPrismTXTYTZ[0] = MILlib.mFAL.CompensateP45TX(lPrismTXTYTZ[0], lCalibrationData[4], lCalibrationData[5], ref compPTYforPTX);
                        lPrismTXTYTZ[1] = lPrismTXTYTZ[1] - compPTYforT45 - compPTYforPTX;
                        tx = lPrismTXTYTZ[1];
                    }
                    if (gageData != null)
                    {
                        if (gageData.Length == 7)
                        {
                            bGageOn = true;

                            double[] XYTz = new double[3];
                            XYTz[0] = gageData[0];
                            XYTz[1] = gageData[1];
                            XYTz[2] = Math.Atan((gageData[2] - gageData[3]) / 45000);  //  45mm
                            double[] TxTyZ = new double[3];
                            TxTyZ[0] = Math.Atan((gageData[4] - (gageData[5] + gageData[6]) / 2) / 83000);  //  83mm
                            TxTyZ[1] = Math.Atan((gageData[5] - gageData[6]) / 120000);  //  120mm
                            TxTyZ[2] = (gageData[5] + gageData[6]) / 2;  //  120mm

                            //mbFigorgLoaded = false; // fixed stage
                            double compZ = ProbeZcompensationForTXTY(XYTz[0], XYTz[1], TxTyZ[2], TxTyZ[0] /*- mPorg.TX * MIN_To_RAD*/, TxTyZ[1] /*- mPorg.TY * MIN_To_RAD*/);

                            lCalibrationData[16] = XYTz[0]; // um
                            lCalibrationData[17] = XYTz[1]; // um
                            lCalibrationData[18] = compZ;// TxTyZ[2]; // um
                            lCalibrationData[19] = TxTyZ[0] * RAD_To_MIN;       // TX   radian -> min으로 통일
                            lCalibrationData[20] = TxTyZ[1] * RAD_To_MIN;       // TY   radian -> min으로 통일
                            lCalibrationData[21] = -XYTz[2] * RAD_To_MIN;       // TZ   radian -> min으로 통일  241216 부호 변경

                            if (findex == 1)
                                strtmp[ci] += lCalibrationData[16].ToString("F1") + "\t" + lCalibrationData[17].ToString("F1") + "\t" + lCalibrationData[18].ToString("F1") + "\t" + lCalibrationData[19].ToString("F1") + "\t"
                                    + lCalibrationData[20].ToString("F1") + "\t" + lCalibrationData[21].ToString("F1");// + "\t" + lCalibrationData[22].ToString("F1");

                        }

                        if (m__G.m_bPrismCS)
                        {
                            if (bGageOn)
                            {
                                lProbePrismTXTYTZ = MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(lCalibrationData[19], lCalibrationData[20], lCalibrationData[21], true, true);
                                lProbePrismTXTYTZ[1] = lCalibrationData[19];

                                if (findex == 1)
                                    strtmp[ci] += "\t" + lPrismTXTYTZ[0].ToString("F5") + "\t" + lPrismTXTYTZ[1].ToString("F5") + "\t" + lPrismTXTYTZ[2].ToString("F5") + "\t" +
                                                lProbePrismTXTYTZ[0].ToString("F5") + "\t" + lProbePrismTXTYTZ[1].ToString("F5") + "\t" + lProbePrismTXTYTZ[2].ToString("F5");
                            }
                            else
                            {
                                if (findex == 1)
                                    strtmp[ci] += "\t" + lPrismTXTYTZ[0].ToString("F5") + "\t" + lPrismTXTYTZ[1].ToString("F5") + "\t" + lPrismTXTYTZ[2].ToString("F5");
                            }
                        }
                    }
                    mCalibrationFullData.Add(lCalibrationData);
                    mGageFullData.Add(gageData);
                    mStdevTXTYTZ.Add(lStdevTXTYTZ);
                    mPrismTXTYTZ.Add(lPrismTXTYTZ);
                }
            }
            if (ci == 0 && IsSave)
            {
                if (bAvg)
                {
                    //lCalibrationData[6] = newtx;
                    mCalibrationFullData.Add(lCalibrationData);
                    mGageFullData.Add(gageData);
                    mStdevTXTYTZ.Add(lStdevTXTYTZ);
                    mPrismTXTYTZ.Add(lPrismTXTYTZ);
                }

                lProbeData = new double[7];
                lProbeData[0] = m__G.mGageCounter.probe_raw_values[0];
                lProbeData[1] = m__G.mGageCounter.probe_raw_values[1];
                lProbeData[2] = m__G.mGageCounter.probe_raw_values[2];
                lProbeData[3] = m__G.mGageCounter.probe_raw_values[3];
                lProbeData[4] = m__G.mGageCounter.probe_raw_values[4];
                lProbeData[5] = m__G.mGageCounter.probe_raw_values[5];
                lProbeData[6] = m__G.mGageCounter.probe_raw_values[6];
                mProbe_raw_Data.Add(lProbeData);

                lProbeeGlassCompensationData[0] = m__G.mGageCounter.probe_glass_compensation_value[0];
                lProbeeGlassCompensationData[1] = m__G.mGageCounter.probe_glass_compensation_value[1];
                lProbeeGlassCompensationData[2] = m__G.mGageCounter.probe_glass_compensation_value[2];
                lProbeeGlassCompensationData[3] = m__G.mGageCounter.probe_glass_compensation_value[3];
                lProbeeGlassCompensationData[4] = m__G.mGageCounter.probe_glass_compensation_value[4];
                lProbeeGlassCompensationData[5] = m__G.mGageCounter.probe_glass_compensation_value[5];
                lProbeeGlassCompensationData[6] = m__G.mGageCounter.probe_glass_compensation_value[6];
                mProbe_glass_compensation_Data.Add(lProbeeGlassCompensationData);
                // 디버깅
                //mProbeTZ.Add(lProbeTZ);
            }


            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    DrawMarkDetected();
                    //pictureBox2.Image = BitmapConverter.ToBitmap(MILlib.mFAL.mSourceImg[0]);
                    if (ltextBox[0].Text.Length > 10000)
                        ltextBox[0].Text = strtmp[0] + "\r\n";
                    else
                        ltextBox[0].Text += strtmp[0] + "\r\n";

                    ltextBox[0].SelectionStart = ltextBox[0].Text.Length;
                    ltextBox[0].ScrollToCaret();
                });
            }
            else
            {
                DrawMarkDetected();
                //pictureBox2.Image = BitmapConverter.ToBitmap(MILlib.mFAL.mSourceImg[0]);

                if (ltextBox[0].Text.Length > 10000)
                    ltextBox[0].Text = strtmp[0] + "\r\n";
                else
                    ltextBox[0].Text += strtmp[0] + "\r\n";

                ltextBox[0].SelectionStart = ltextBox[0].Text.Length;
                ltextBox[0].ScrollToCaret();
            }
            //if (InvokeRequired)
            //{
            //    BeginInvoke((MethodInvoker)delegate
            //    {
            //        if (ltextBox[1].Text.Length > 7000)
            //            ltextBox[1].Text = strtmp[1] + "\r\n";
            //        else
            //            ltextBox[1].Text += strtmp[1] + "\r\n";

            //        ltextBox[1].SelectionStart = ltextBox[1].Text.Length;
            //        ltextBox[1].ScrollToCaret();
            //    });
            //}
            //else
            //{
            //    if (ltextBox[1].Text.Length > 2000)
            //        ltextBox[1].Text = strtmp[1] + "\r\n";
            //    else
            //        ltextBox[1].Text += strtmp[1] + "\r\n";

            //    ltextBox[1].SelectionStart = ltextBox[1].Text.Length;
            //    ltextBox[1].ScrollToCaret();
            //}

            MILlib.mFAL.RecoverFromBackupFMI();
            m__G.mDoingStatus = "IDLE";
            m__G.mIDLEcount = 0;
        }

        public void MotorizedFindMarksWithoutProbe(int Nth, bool IsOrg, bool IsSave = true, int axis = -1)
        {
            m__G.mDoingStatus = "Checking Vision";

            int mavNum = 4;  //16   4Line => 4 으로 충분, 임시로 1
            if (m__G.m_bPrismCS || lgTest)
                mavNum = 4;  //4

            m__G.oCam[0].mTargetTriggerCount = 3000;
            m__G.oCam[0].dAFZM_FrameCount = 9;
            m__G.oCam[0].mTrgBufLength = MILlib.MAX_TRGGRAB_COUNT;
            double[] gageData = new double[7];
            //double[] gageData2 = null;

            for (int mi = 0; mi < 5; mi++)
                m__G.oCam[0].mMarkPosRes[mi] = new FAutoLearn.FZMath.Point2D[mavNum + 1];

            ///////////////////////////////////////////////////////////////////////////////
            ///////////////////////////////////////////////////////////////////////////////
            //double[] lProbeTZ = new double[2];
            //  Grab 과 가장 가까운 시점에 gage 를 읽어들인다.
            if (axis >= 0)
            {
                if (m__G.mGageCounter != null)
                {
                    m__G.mGageCounter.m__G = m__G;

                    if (m__G.m_bCalibrationModel)
                    {
                        if (axis == 0)
                            gageData = m__G.mGageCounter.ReadPortAll(false, true, true, true, true, true, true);
                        else if (axis == 1)
                            gageData = m__G.mGageCounter.ReadPortAll(true, false, true, true, true, true, true);
                        else if (axis == 2)
                            gageData = m__G.mGageCounter.ReadPortAll(true, true, true, true, false, false, false);

                        //int x = (int)(gageData[0] + 1500) / 2;
                        //if (x >= 0 && x <= 1500)
                        //    gageData[0] += ProbeCompX[x];
                        //else if (x < 0)
                        //    gageData[0] += ProbeCompX[0];
                        //else if (x > 1500)
                        //    gageData[0] += ProbeCompX[1500];

                        //int y = (int)(gageData[1] + 1500) / 2;
                        //if (y >= 0 && x <= 1500)
                        //    gageData[1] += ProbeCompY[y];
                        //else if (y < 0)
                        //    gageData[1] += ProbeCompY[0];
                        //else if (y > 1500)
                        //    gageData[1] += ProbeCompY[1500];
                    }
                }
            }

            ///////////////////////////////////////////////////////////////////////////////
            ///////////////////////////////////////////////////////////////////////////////

            for (int i = 0; i < mavNum; i++)
                m__G.oCam[0].GrabB(i + 1, true);    //  1 ~ mavNum 영상이 바뀜, 0번 영상은 그대로 유지

            if (IsOrg)
            {
                MILlib.mFAL.LoadFMICandidate();
                MILlib.mFAL.BackupFMI();
                SetDefaultMarkConfig(true);
            }

            double minscale = (180 / Math.PI * 60) / mavNum;                           //  rad to min
            double umscale = (5.5 / Global.LensMag) / mavNum;                           //  pixel to um

            m__G.oCam[0].SetTriggeredframeCount(mavNum + 1);

            //int numFMIcandidate = m__G.mFAL.GetNumFMICandidate();
            string[] strtmp = new string[2] { "", "" };
            m__G.mbSuddenStop[0] = false;
            TextBox[] ltextBox = new TextBox[2] { tbInfo, tbVsnLog };

            double[] lCalibrationData = new double[22]; // 33
            double[] lStdevTXTYTZ = new double[6];
            double[] lPrismTXTYTZ = new double[3];

            double[] lProbeData = new double[7];
            double[] lProbeeGlassCompensationData = new double[7];
            //* 250404 Probe Z(TY1, TY2) 디버깅 *//
            // [0. Probe TY1, TY2 평균] , [1. X거리, Y거리에 따른 Z 보정 (최종)]
            //double[] probeZ = new double[2];
            //***********************************//


            //int ci = 0;
            //strtmp[ci] = "";
            //m__G.mFAL.mCandidateIndex = ci;

            //if (IsOrg)
            //    ChangeFiducialMark(ci);

            if (IsOrg)
            {

                m__G.oCam[0].PrepareFineCOG();
                m__G.oCam[0].PointTo6DMotion(-1, mStdMarkPos);  //  초기 세팅한 절대좌표 기준으로 좌표값이 추출되도록 한다.
                MILlib.mFAL.ResizeSourceImg(0, 0);
                MILlib.mFAL.ResizeSourceImg2(0, 0);
                m__G.oCam[0].StaticFineCOG(true, 0, 0);    // 마크찾기
            }


            for (int findex = 1; findex < mavNum + 1; findex++)
            {
                MILlib.mFAL.ResizeSourceImg(findex, findex);
                MILlib.mFAL.ResizeSourceImg2(0, 0);
                m__G.oCam[0].StaticFineCOG(false, findex, findex);    // 마크찾기
            }


            //if (ci != 0)
            //    m__G.mFAL.mFZM.mbCompY = ci;
            //else
                m__G.mFAL.mFZM.mbCompY = 0;

            double sx = 0;
            double sy = 0;
            double sz = 0;
            double tx = 0;
            double ty = 0;
            double tz = 0;

            //double[] lPrismTXTYTZ = new double[3];
            double[] lProbePrismTXTYTZ = new double[3];
            //double[] lErrorPrismTXTYTZ = new double[3];
            bool bGageOn = false;

            for (int findex = 1; findex < mavNum + 1; findex++)
            {
                //NthMeasure(findex, true);

                //strtmp += "\r\n" + findex.ToString() + "\t" + m__G.oCam[0].mAvgLED[findex].ToString("F3") + "\t";
                sx += m__G.oCam[0].mC_pX[findex] * umscale;
                sy += m__G.oCam[0].mC_pY[findex] * umscale;
                sz += m__G.oCam[0].mC_pZ[findex] * umscale;
                tx += m__G.oCam[0].mC_pTX[findex] * minscale;   //  Radian to minute / mavNum
                ty += m__G.oCam[0].mC_pTY[findex] * minscale;   //  Radian to minute / mavNum
                tz += m__G.oCam[0].mC_pTZ[findex] * minscale;   //  Radian to minute / mavNum
            }
            if (m__G.m_bPrismCS)
            {
                lStdevTXTYTZ[0] = GetStdevOfArray(m__G.oCam[0].mC_pTX, 1, mavNum) * RAD_To_MIN; //  Radian to Arcminute
                lStdevTXTYTZ[1] = GetStdevOfArray(m__G.oCam[0].mC_pTY, 1, mavNum) * RAD_To_MIN;
                lStdevTXTYTZ[2] = GetStdevOfArray(m__G.oCam[0].mC_pTZ, 1, mavNum) * RAD_To_MIN;

                //  CSHead 좌표계 기준으로 계산된 평균치만 Prism 좌표계로 변환해서 lPrismTXTYTZ 에 저장
                lPrismTXTYTZ = MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(tx, ty, tz, true);
                double compPTYforT45 = 0;
                double compPTYforPTX = 0;
                lPrismTXTYTZ[2] = MILlib.mFAL.CompensateP45TZ(lPrismTXTYTZ[2], ty, tz, ref compPTYforT45);
                lPrismTXTYTZ[0] = MILlib.mFAL.CompensateP45TX(lPrismTXTYTZ[0], ty, tz, ref compPTYforPTX);
                lPrismTXTYTZ[1] = lPrismTXTYTZ[1] - compPTYforT45 - compPTYforPTX;
                tx = lPrismTXTYTZ[1];
            }

            lCalibrationData[0] = sx;//-sx;
            lCalibrationData[1] = sy;//sy;
            lCalibrationData[2] = sz;//-sz;
            lCalibrationData[3] = tx;//tx;
            lCalibrationData[4] = ty;//-ty;
            lCalibrationData[5] = tz;//-tz;

            //strtmp[ci] = Nth.ToString() + "\t" + sx.ToString("F2") + "\t" + sy.ToString("F2") + "\t" + sz.ToString("F2") + "\t" + tx.ToString("F2") + "\t" + ty.ToString("F2") + "\t" + tz.ToString("F2") + "\t";
            strtmp[0] = Nth.ToString() + "\t"
                   + lCalibrationData[0].ToString("F2") + "\t"
                   + lCalibrationData[1].ToString("F2") + "\t"
                   + lCalibrationData[2].ToString("F2") + "\t"
                   + lCalibrationData[3].ToString("F2") + "\t"
                   + lCalibrationData[4].ToString("F2") + "\t"
                   + lCalibrationData[5].ToString("F2") + "\t";

            double[] xavg = new double[12];
            double[] yavg = new double[12];
            for (int findex = 1; findex < mavNum + 1; findex++)
            {
                for (int i = 0; i < 12; i++)
                {
                    if (m__G.oCam[0].mAzimuthPts[findex][i].X == 0) continue;
                    xavg[i] += m__G.oCam[0].mAzimuthPts[findex][i].X / mavNum;  //mFAL.FineCOG 에서 얻어진 좌표값이 mAzimuthPts 에 저장되어있다.
                    yavg[i] += m__G.oCam[0].mAzimuthPts[findex][i].Y / mavNum;  //mFAL.FineCOG 에서 얻어진 좌표값이 mAzimuthPts 에 저장되어있다.
                }
            }
            int kk = 0;
            for (int i = 0; i < 12; i++)
            {
                if (xavg[i] == 0) continue;
                strtmp[0] += xavg[i].ToString("F3") + "\t" + yavg[i].ToString("F3") + "\t";

                lCalibrationData[6 + 2 * kk] = xavg[i];         //mFAL.FineCOG 에서 얻어진 좌표값이 lCalibrationData 에 저장된다.
                lCalibrationData[6 + 2 * kk + 1] = yavg[i];     //mFAL.FineCOG 에서 얻어진 좌표값이 lCalibrationData 에 저장된다.
                kk++;
            }
            if (gageData != null)
            {
                if (gageData.Length == 7)
                {

                    lCalibrationData[16] = 0;
                    lCalibrationData[17] = 0;
                    lCalibrationData[18] = 0;
                    lCalibrationData[19] = 0;
                    lCalibrationData[20] = 0;
                    lCalibrationData[21] = 0;

                    strtmp[0] += lCalibrationData[16].ToString("F1") + "\t" + lCalibrationData[17].ToString("F1") + "\t" + lCalibrationData[18].ToString("F1") + "\t" + lCalibrationData[19].ToString("F1") + "\t"
                        + lCalibrationData[20].ToString("F1") + "\t" + lCalibrationData[21].ToString("F1");// + "\t" + lCalibrationData[22].ToString("F1");

                }

                if (m__G.m_bPrismCS)
                {
                    if (bGageOn)
                    {
                        lProbePrismTXTYTZ = MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(lCalibrationData[19], lCalibrationData[20], lCalibrationData[21], true, true);
                        lProbePrismTXTYTZ[1] = lCalibrationData[19];

                        strtmp[0] += "\t" + lPrismTXTYTZ[0].ToString("F5") + "\t" + lPrismTXTYTZ[1].ToString("F5") + "\t" + lPrismTXTYTZ[2].ToString("F5") + "\t" +
                                        lProbePrismTXTYTZ[0].ToString("F5") + "\t" + lProbePrismTXTYTZ[1].ToString("F5") + "\t" + lProbePrismTXTYTZ[2].ToString("F5");
                    }
                    else
                    {
                        strtmp[0] += "\t" + lPrismTXTYTZ[0].ToString("F5") + "\t" + lPrismTXTYTZ[1].ToString("F5") + "\t" + lPrismTXTYTZ[2].ToString("F5");
                    }
                }
            }
            if (IsSave)
            {
                mCalibrationFullData.Add(lCalibrationData);
                mGageFullData.Add(gageData);
                mStdevTXTYTZ.Add(lStdevTXTYTZ);
                mPrismTXTYTZ.Add(lPrismTXTYTZ);

                mProbe_glass_compensation_Data.Add(lProbeeGlassCompensationData);
            }


            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    DrawMarkDetected();
                    if (ltextBox[0].Text.Length > 10000)
                        ltextBox[0].Text = strtmp[0] + "\r\n";//  tbInfo
                    else
                        ltextBox[0].Text += strtmp[0] + "\r\n";

                    ltextBox[0].SelectionStart = ltextBox[0].Text.Length;
                    ltextBox[0].ScrollToCaret();
                });
            }
            else
            {
                DrawMarkDetected();

                if (ltextBox[0].Text.Length > 10000)
                    ltextBox[0].Text = strtmp[0] + "\r\n";  //  tbInfo
                else
                    ltextBox[0].Text += strtmp[0] + "\r\n";

                ltextBox[0].SelectionStart = ltextBox[0].Text.Length;
                ltextBox[0].ScrollToCaret();
            }

            MILlib.mFAL.RecoverFromBackupFMI();
            m__G.mDoingStatus = "IDLE";
            m__G.mIDLEcount = 0;
        }


        public void RemoteManualFindMark()
        {
            m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
            m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
            Thread.Sleep(50);
            ManualFindMarks(0, false, false);

            m__G.fGraph.Drive_LEDs(0, 0);
        }

        public void JHManualFindMarks(int Nth, bool IsShowResult = true)
        {
            m__G.mDoingStatus = "Checking Vision";

            int mavNum = 4;

            m__G.oCam[0].mTargetTriggerCount = 3000;
            m__G.oCam[0].dAFZM_FrameCount = 9;
            m__G.oCam[0].mTrgBufLength = MILlib.MAX_TRGGRAB_COUNT;
            double[] gageData = null;

            for (int mi = 0; mi < 5; mi++)
                m__G.oCam[0].mMarkPosRes[mi] = new FAutoLearn.FZMath.Point2D[mavNum + 1];

            ///////////////////////////////////////////////////////////////////////////////
            /// 다음 자화로 대체 필요
            // gageData = 현재 값 읽어오기;
            ///////////////////////////////////////////////////////////////////////////////

            for (int i = 0; i < mavNum; i++)
                m__G.oCam[0].GrabB(i + 1, true);    //  1 ~ mavNum 영상이 바뀜, 0번 영상은 그대로 유지

            MILlib.mFAL.LoadFMICandidate();
            MILlib.mFAL.BackupFMI();
            SetDefaultMarkConfig(true);

            double minscale = (180 / Math.PI * 60) / mavNum;                           //  rad to min
            double umscale = (5.5 / Global.LensMag) / mavNum;                           //  rad to min

            m__G.oCam[0].SetTriggeredframeCount(mavNum + 1);
            m__G.oCam[0].SetSaveLostMarkFrame(false);

            int numFMIcandidate = m__G.mFAL.GetNumFMICandidate();
            string[] strtmp = new string[2] { "", "" };
            m__G.mbSuddenStop[0] = false;
            TextBox[] ltextBox = new TextBox[2] { tbInfo, tbVsnLog };

            double[] lCalibrationData = new double[23];

            for (int ci = 0; ci < numFMIcandidate; ci++)
            {
                //////////////////////////////////////////////////////////////
                /////   모델 2개 추적하기위한 모델 변경 관련 코드
                //////////////////////////////////////////////////////////////
                strtmp[ci] = "";
                m__G.mFAL.mCandidateIndex = ci;
                ChangeFiducialMark(ci);
                ProcessVisionData(mavNum + 1, 2);

                if (ci != 0)
                    m__G.mFAL.mFZM.mbCompY = ci;
                else
                    m__G.mFAL.mFZM.mbCompY = 0;
                double sx = 0;
                double sy = 0;
                double sz = 0;
                double tx = 0;
                double ty = 0;
                double tz = 0;

                for (int findex = 1; findex < mavNum + 1; findex++)
                {

                    sx += m__G.oCam[0].mC_pX[findex] * umscale;
                    sy += m__G.oCam[0].mC_pY[findex] * umscale;
                    sz += m__G.oCam[0].mC_pZ[findex] * umscale;
                    tx += m__G.oCam[0].mC_pTX[findex] * minscale;
                    ty += m__G.oCam[0].mC_pTY[findex] * minscale;
                    tz += m__G.oCam[0].mC_pTZ[findex] * minscale;
                }
                m__G.oCam[0].mC_pX[0] = sx;
                m__G.oCam[0].mC_pY[0] = sy;
                m__G.oCam[0].mC_pZ[0] = sz;
                m__G.oCam[0].mC_pTX[0] = tx;
                m__G.oCam[0].mC_pTY[0] = ty;
                m__G.oCam[0].mC_pTZ[0] = tz;

                //  부호 원상복귀
                lCalibrationData[0] = sx;//-sx;
                lCalibrationData[1] = sy;//sy;
                lCalibrationData[2] = sz;//-sz;
                lCalibrationData[3] = tx;//tx;
                lCalibrationData[4] = ty;//-ty;
                lCalibrationData[5] = tz;//-tz;
                if (IsShowResult)
                    strtmp[ci] = Nth.ToString() + "\t"
                                + lCalibrationData[0].ToString("F2") + "\t"
                                + lCalibrationData[1].ToString("F2") + "\t"
                                + lCalibrationData[2].ToString("F2") + "\t"
                                + lCalibrationData[3].ToString("F2") + "\t"
                                + lCalibrationData[4].ToString("F2") + "\t"
                                + lCalibrationData[5].ToString("F2") + "\t";
                double[] xavg = new double[12];
                double[] yavg = new double[12];
                for (int findex = 1; findex < mavNum + 1; findex++)
                {
                    for (int i = 0; i < 12; i++)
                    {
                        if (m__G.oCam[0].mAzimuthPts[findex][i].X == 0) continue;
                        xavg[i] += m__G.oCam[0].mAzimuthPts[findex][i].X / mavNum;
                        yavg[i] += m__G.oCam[0].mAzimuthPts[findex][i].Y / mavNum;
                    }
                }
                int kk = 0;
                for (int i = 0; i < 12; i++)
                {
                    if (xavg[i] == 0) continue;
                    if (IsShowResult)
                        strtmp[ci] += xavg[i].ToString("F3") + "\t" + yavg[i].ToString("F3") + "\t";

                    lCalibrationData[6 + 2 * kk] = xavg[i];
                    lCalibrationData[6 + 2 * kk + 1] = yavg[i];
                    kk++;
                }
                if (gageData != null && gageData.Length > 0)
                {
                    if (gageData.Length == 6)
                    {
                        // 자화 부호, 단위 맞춰야함.
                        lCalibrationData[16] = gageData[0];     // um
                        lCalibrationData[17] = -gageData[1];    // um
                        lCalibrationData[18] = -gageData[2];   // um
                        lCalibrationData[19] = -gageData[3];    // * Math.PI / 180; //xTyZ[0];           // TX   radian
                        lCalibrationData[20] = gageData[4]; // * Math.PI / 180; //TxTyZ[1];          // TY   radian
                        lCalibrationData[21] = -gageData[5];    // * Math.PI / 180; //XYTz[2];           // TZ   radian

                        if (IsShowResult)
                            strtmp[ci] += lCalibrationData[16].ToString("F1") + "\t" + lCalibrationData[17].ToString("F1") + "\t" + lCalibrationData[18].ToString("F1") + "\t" + (3437.7 * lCalibrationData[19]).ToString("F1") + "\t"
                                + (3437.7 * lCalibrationData[20]).ToString("F1") + "\t" + (3437.7 * lCalibrationData[21]).ToString("F1");
                    }
                }

                if (ci == 0)
                {
                    mCalibrationFullData.Add(lCalibrationData);
                    mGageFullData.Add(lCalibrationData);
                }
            }


            if (IsShowResult)
            {
                if (InvokeRequired)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        DrawMarkDetected();

                        ltextBox[0].Text += strtmp[0] + "\r\n";
                        ltextBox[0].SelectionStart = ltextBox[0].Text.Length;
                        ltextBox[0].ScrollToCaret();
                    });
                }
                else
                {
                    DrawMarkDetected();

                    ltextBox[0].Text += strtmp[0] + "\r\n";
                    ltextBox[0].SelectionStart = ltextBox[0].Text.Length;
                    ltextBox[0].ScrollToCaret();
                }
                //if (InvokeRequired)
                //{
                //    BeginInvoke((MethodInvoker)delegate
                //    {
                //        ltextBox[1].Text += strtmp[1] + "\r\n";
                //        ltextBox[1].SelectionStart = ltextBox[1].Text.Length;
                //        ltextBox[1].ScrollToCaret();
                //    });
                //}
                //else
                //{
                //    ltextBox[1].Text += strtmp[1] + "\r\n";
                //    ltextBox[1].SelectionStart = ltextBox[1].Text.Length;
                //    ltextBox[1].ScrollToCaret();
                //}
            }

            MILlib.mFAL.RecoverFromBackupFMI();
            m__G.mDoingStatus = "IDLE";
            m__G.mIDLEcount = 0;
        }
        public void ManualFindMarks(int Nth, bool IsShowResult = true, bool fromFirst = false, bool isOperate = false)
        {
            m__G.mDoingStatus = "Checking Vision";

            int mavNum = 2;

            m__G.oCam[0].mTargetTriggerCount = 3000;
            m__G.oCam[0].dAFZM_FrameCount = 9;
            m__G.oCam[0].mTrgBufLength = MILlib.MAX_TRGGRAB_COUNT;
            double[] gageData = null;

            for (int mi = 0; mi < 5; mi++)
                m__G.oCam[0].mMarkPosRes[mi] = new FAutoLearn.FZMath.Point2D[mavNum + 1];

            ///////////////////////////////////////////////////////////////////////////////
            ///////////////////////////////////////////////////////////////////////////////
            /// 다음 HEXAPOD 로 대체 필요
            /// 
            //gageData = MotorCurLogicPos6D();

            if (m__G.mGageCounter != null)
            {
                m__G.mGageCounter.m__G = m__G;
                if (m__G.m_bCalibrationModel)
                {
                    gageData = m__G.mGageCounter.ReadPortAll(); //  gageData[6] = { X1,X2,Y1,Y2,TX,TY1,TY2 }

                    //int x = (int)(gageData[0]+1500)/2;
                    //if (x >= 0 && x <= 1500)
                    //    gageData[0] += ProbeCompX[x];
                    //else if (x < 0)
                    //    gageData[0] += ProbeCompX[0];
                    //else if (x>1500)
                    //    gageData[0] += ProbeCompX[1500];

                    //int y = (int)(gageData[1] + 1500) / 2;
                    //if (y >= 0 && x <= 1500)
                    //    gageData[1] += ProbeCompY[y];
                    //else if (y < 0)
                    //    gageData[1] += ProbeCompY[0];
                    //else if (y > 1500)
                    //    gageData[1] += ProbeCompY[1500];
                }
            }
            ///////////////////////////////////////////////////////////////////////////////
            ///////////////////////////////////////////////////////////////////////////////

            if (fromFirst)
            {
                for (int i = 0; i < mavNum + 1; i++)
                    m__G.oCam[0].GrabB(i, true);    //  1 ~ mavNum 영상이 바뀜, 0번 영상은 그대로 유지
            }
            else
            {
                for (int i = 0; i < mavNum; i++)
                    m__G.oCam[0].GrabB(i + 1, true);    //  1 ~ mavNum 영상이 바뀜, 0번 영상은 그대로 유지
            }

            //string fname = m__G.m_RootDirectory + "\\Result\\RawData\\Image\\LastGrab.bmp";
            //m__G.oCam[0].SaveImageBuf(fname, -1);
            MILlib.mFAL.LoadFMICandidate();
            MILlib.mFAL.BackupFMI();
            SetDefaultMarkConfig(true);

            double minscale = (180 / Math.PI * 60) / mavNum;                           //  rad to min
            double umscale = (5.5 / Global.LensMag) / mavNum;                           //  rad to min

            m__G.oCam[0].SetTriggeredframeCount(mavNum + 1);
            m__G.oCam[0].SetSaveLostMarkFrame(false);

            int numFMIcandidate = m__G.mFAL.GetNumFMICandidate();
            string[] strtmp = new string[2] { "", "" };
            m__G.mbSuddenStop[0] = false;
            TextBox[] ltextBox = new TextBox[2] { tbInfo, tbVsnLog };

            double[] lCalibrationData = new double[23];
            double[] lPrismTXTYTZ = new double[3];
            double[] lProbePrismTXTYTZ = new double[3];
            double[] lErrorPrismTXTYTZ = new double[3];
            bool bGageOn = false;

            for (int ci = 0; ci < numFMIcandidate; ci++)
            {
                //////////////////////////////////////////////////////////////
                /////   모델 2개 추적하기위한 모델 변경 관련 코드
                //////////////////////////////////////////////////////////////
                strtmp[ci] = "";
                m__G.mFAL.mCandidateIndex = ci;
                ChangeFiducialMark(ci);
                ProcessVisionData(mavNum + 1, 2, evalFidScore: true);    //  로그의 FidScore 표시용

                if (ci != 0)
                    m__G.mFAL.mFZM.mbCompY = ci;
                else
                    m__G.mFAL.mFZM.mbCompY = 0;
                double sx = 0;
                double sy = 0;
                double sz = 0;
                double tx = 0;
                double ty = 0;
                double tz = 0;

                for (int findex = 1; findex < mavNum + 1; findex++)
                {
                    //NthMeasure(findex, true);

                    //strtmp += "\r\n" + findex.ToString() + "\t" + m__G.oCam[0].mAvgLED[findex].ToString("F3") + "\t";

                    sx += m__G.oCam[0].mC_pX[findex] * umscale;
                    sy += m__G.oCam[0].mC_pY[findex] * umscale;
                    sz += m__G.oCam[0].mC_pZ[findex] * umscale;
                    tx += m__G.oCam[0].mC_pTX[findex] * minscale;
                    ty += m__G.oCam[0].mC_pTY[findex] * minscale;
                    tz += m__G.oCam[0].mC_pTZ[findex] * minscale;
                }
                m__G.oCam[0].mC_pX[0] = sx;
                m__G.oCam[0].mC_pY[0] = sy;
                m__G.oCam[0].mC_pZ[0] = sz;
                m__G.oCam[0].mC_pTX[0] = tx;
                m__G.oCam[0].mC_pTY[0] = ty;
                m__G.oCam[0].mC_pTZ[0] = tz;

                //  부호 원상복귀
                lCalibrationData[0] = sx;//-sx;
                lCalibrationData[1] = sy;//sy;
                lCalibrationData[2] = sz;//-sz;
                lCalibrationData[3] = tx;//tx;
                lCalibrationData[4] = ty;//-ty;
                lCalibrationData[5] = tz;//-tz;


                if (IsShowResult)
                    //strtmp[ci] = Nth.ToString() + "\t" + sx.ToString("F2") + "\t" + sy.ToString("F2") + "\t" + sz.ToString("F2") + "\t" + tx.ToString("F2") + "\t" + ty.ToString("F2") + "\t" + tz.ToString("F2") + "\t";
                    strtmp[ci] = DateTime.Now.ToString("MM-dd HH:mm:ss") + "\t"
                                + lCalibrationData[0].ToString("F3") + "\t"
                                + lCalibrationData[1].ToString("F3") + "\t"
                                + lCalibrationData[2].ToString("F3") + "\t"
                                + lCalibrationData[3].ToString("F3") + "\t"
                                + lCalibrationData[4].ToString("F3") + "\t"
                                + lCalibrationData[5].ToString("F3") + "\t";



                double[] xavg = new double[12];
                double[] yavg = new double[12];
                for (int findex = 1; findex < mavNum + 1; findex++)
                {
                    for (int i = 0; i < 12; i++)
                    {
                        if (m__G.oCam[0].mAzimuthPts[findex][i].X == 0) continue;
                        xavg[i] += m__G.oCam[0].mAzimuthPts[findex][i].X / mavNum;
                        yavg[i] += m__G.oCam[0].mAzimuthPts[findex][i].Y / mavNum;
                    }
                }
                int kk = 0;
                for (int i = 0; i < 12; i++)
                {
                    if (xavg[i] == 0) continue;
                    if (IsShowResult && !isOperate)
                        strtmp[ci] += xavg[i].ToString("F3") + "\t" + yavg[i].ToString("F3") + "\t";

                    lCalibrationData[6 + 2 * kk] = xavg[i];
                    lCalibrationData[6 + 2 * kk + 1] = yavg[i];
                    kk++;
                }
                if (gageData != null && gageData.Length > 0)
                {
                    if (gageData.Length == 7)
                    {
                        bGageOn = true;
                        //
                        //  Old Formula
                        //
                        //lCalibrationData[16] = -gageData[0]; //  X
                        //lCalibrationData[17] = gageData[2]; //  Y
                        //if (mbUseZ123)
                        //    lCalibrationData[18] = -(gageData[4] + gageData[5] + gageData[6]) / 3; //  Z
                        //else
                        //    lCalibrationData[18] = -(gageData[5] + gageData[6]) / 2; //  Z

                        //lCalibrationData[19] = -(gageData[4] - (gageData[5] + gageData[6]) / 2) / 55000; //  TX, gageData[3] is inversed, radian
                        //lCalibrationData[20] = -(gageData[5] - gageData[6]) / 110000; //  TY, radian
                        //lCalibrationData[21] = -(gageData[1] - gageData[0] - (gageData[3] - gageData[2])) / (80000 * 0.999325049); //  TZ, radian
                        //lCalibrationData[22] = gageData[3]; //  Y

                        //
                        //  New Formula
                        //
                        //  32mm : X probe offset from center along X axis
                        //  47mm : Y probe offset from center along Y axis
                        //double[] XYTz = MILlib.mFAL.CalcXYTZfromProbes(-MILlib.mFAL.mFZM.mProbeXRx + gageData[0] / 1000, -MILlib.mFAL.mFZM.mProbeXRx + gageData[1] / 1000, gageData[2] / 1000 + MILlib.mFAL.mFZM.mProbeYRy, gageData[3] / 1000 + MILlib.mFAL.mFZM.mProbeYRy, 40, MILlib.mFAL.mFZM.mProbeXRx, MILlib.mFAL.mFZM.mProbeYRy);    // 32.3 //32.306);
                        //double[] TxTyZ = MILlib.mFAL.CalcTXTYZfromProbes(gageData[5] / 1000, gageData[6] / 1000, gageData[4] / 1000, XYTz[0], XYTz[1], XYTz[2]);
                        double[] XYTz = new double[3];
                        XYTz[0] = gageData[0];
                        XYTz[1] = gageData[1];
                        XYTz[2] = Math.Atan((gageData[2] - gageData[3]) / 45000);  //  45mm
                        double[] TxTyZ = new double[3];
                        TxTyZ[0] = Math.Atan((gageData[4] - (gageData[5] + gageData[6]) / 2) / 83000);  //  83mm
                        TxTyZ[1] = Math.Atan((gageData[5] - gageData[6]) / 120000);  //  120mm
                        TxTyZ[2] = (gageData[5] + gageData[6]) / 2;  //  120mm

                        //double ofx = MILlib.mFAL.mFZM.mProbeYRy - 32;   //  Fiducial Mark Position relative to Probe Position
                        //double ofy = MILlib.mFAL.mFZM.mProbeXRx - 32;   //  Fiducial Mark Position relative to Probe Position


                        //lCalibrationData[16] = (ofx - XYTz[0]) * 1000; // um
                        //lCalibrationData[17] = (ofy + XYTz[1]) * 1000; // um
                        //lCalibrationData[18] = -TxTyZ[2] * 1000; // um
                        //lCalibrationData[19] = TxTyZ[0];       // TX   radian
                        //lCalibrationData[20] = -TxTyZ[1];       // TY   radian
                        //lCalibrationData[21] = XYTz[2];       // TZ   radian

                        //double compZ = ProbeZcompensationForTXTY(XYTz[0], XYTz[1], TxTyZ[2], TxTyZ[0], TxTyZ[1]);
                        double compZ = ProbeZcompensationForTXTY(XYTz[0], XYTz[1], TxTyZ[2], TxTyZ[0] /*- mPorg.TX * MIN_To_RAD*/, TxTyZ[1] /*- mPorg.TY * MIN_To_RAD*/);
                        lCalibrationData[16] = XYTz[0]; // um
                        lCalibrationData[17] = XYTz[1]; // um
                        lCalibrationData[18] = compZ;// TxTyZ[2]; // um
                        //Point3d compRes = XYZcompensationAboutZPivots(new Point3d(XYTz[0], XYTz[1], TxTyZ[2]), TxTyZ[0], TxTyZ[1]);
                        //lCalibrationData[16] = compRes.X;//XYTz[0]; // um
                        //lCalibrationData[17] = compRes.Y;//XYTz[1]; // um
                        //lCalibrationData[18] = compRes.Z;// compZ;// TxTyZ[2]; // um
                        lCalibrationData[19] = TxTyZ[0] * RAD_To_MIN;       // TX   radian
                        lCalibrationData[20] = TxTyZ[1] * RAD_To_MIN;       // TY   radian
                        lCalibrationData[21] = -XYTz[2] * RAD_To_MIN;       // TZ   radian  // 241216 TZ 부호변경
                    }

                    if (IsShowResult)
                        strtmp[ci] += lCalibrationData[16].ToString("F2") + "\t" + lCalibrationData[17].ToString("F2") + "\t" + lCalibrationData[18].ToString("F2") + "\t" + (lCalibrationData[19]).ToString("F2") + "\t"
                            + (lCalibrationData[20]).ToString("F2") + "\t" + (lCalibrationData[21]).ToString("F2");
                }


                if (IsShowResult && m__G.m_bPrismCS)
                {
                    if (bGageOn)
                    {
                        lProbePrismTXTYTZ = MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(lCalibrationData[19], lCalibrationData[20], lCalibrationData[21], true, true);
                        lProbePrismTXTYTZ[1] = lCalibrationData[19];

                        strtmp[ci] += "\t" + lPrismTXTYTZ[0].ToString("F5") + "\t" + lPrismTXTYTZ[1].ToString("F5") + "\t" + lPrismTXTYTZ[2].ToString("F5") + "\t" +
                                        lProbePrismTXTYTZ[0].ToString("F5") + "\t" + lProbePrismTXTYTZ[1].ToString("F5") + "\t" + lProbePrismTXTYTZ[2].ToString("F5");
                    }
                    else
                    {
                        strtmp[ci] += "\t" + lPrismTXTYTZ[0].ToString("F5") + "\t" + lPrismTXTYTZ[1].ToString("F5") + "\t" + lPrismTXTYTZ[2].ToString("F5");
                    }
                }

                //
                //HexaPod Data
                //
                //
                //
                //lCalibrationData[16] = gageData[0] * 1000; //ofx - XYTz[0]) * 1000;     // um
                //lCalibrationData[17] = -gageData[1] * 1000; //ofy + XYTz[1]) * 1000;     // um
                //lCalibrationData[18] = -gageData[2] * 1000; //TxTyZ[2] * 1000;   // um
                //lCalibrationData[19] = -gageData[3] * Math.PI / 180; //xTyZ[0];           // TX   radian
                //lCalibrationData[20] = gageData[4] * Math.PI / 180; //TxTyZ[1];          // TY   radian
                //lCalibrationData[21] = -gageData[5] * Math.PI / 180; //XYTz[2];           // TZ   radian
                //
                //
                //if (IsShowResult)
                //        strtmp[ci] += lCalibrationData[16].ToString("F1") + "\t" + lCalibrationData[17].ToString("F1") + "\t" + lCalibrationData[18].ToString("F1") + "\t" + (3437.7 * lCalibrationData[19]).ToString("F1") + "\t"
                //            + (3437.7 * lCalibrationData[20]).ToString("F1") + "\t" + (3437.7 * lCalibrationData[21]).ToString("F1");
                double FiducialSuitabilityRecord = mFidScoreFrame0;

                strtmp[ci] += "T-B = " + m__G.oCam[0].mTgradientRatio[0].ToString("F2") + " - " + m__G.oCam[0].mBgradientRatio[0].ToString("F2");
                // 평가 플래그는 0번 프레임 처리 후 해제되므로, 보관한 점수로 표시.
                strtmp[ci] += "\tMean = " + m__G.oCam[0].mCurMeanBin.ToString("F2") + "\t" + mFidScoreFrame0Log;

                strtmp[ci] += "\t";

                if (ci == 0)
                {
                    mCalibrationFullData.Add(lCalibrationData);
                    mGageFullData.Add(lCalibrationData);
                    mPrismTXTYTZ.Add(lPrismTXTYTZ);

                }
            }

            //strtmp[0] += "\tSharpness\t" + m__G.oCam[0].m_sMR[0].mMTF.ToString("F0") + " " + m__G.oCam[0].m_sMR[1].mMTF.ToString("F0") + " " + m__G.oCam[0].m_sMR[2].mMTF.ToString("F0") + " "
            //+ m__G.oCam[0].m_sMR[3].mMTF.ToString("F0") + " " + m__G.oCam[0].m_sMR[4].mMTF.ToString("F0");

            if (IsShowResult)
            {
                if (InvokeRequired)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        DrawMarkDetected();
                        //pictureBox2.Image = BitmapConverter.ToBitmap(MILlib.mFAL.mSourceImg[0]);
                        if (BtnAdminMode.Text == "Operate Mode")
                        {
                            tbInfo.Font = new Font("Malgun Gothic", 16, FontStyle.Bold);
                        }
                        else
                        {
                            tbInfo.Font = new Font("Malgun Gothic", 8, FontStyle.Regular);
                        }
                        ltextBox[0].Text += strtmp[0] + "\r\n";
                        ltextBox[0].SelectionStart = ltextBox[0].Text.Length;
                        ltextBox[0].ScrollToCaret();
                    });
                }
                else
                {
                    DrawMarkDetected();
                    //pictureBox2.Image = BitmapConverter.ToBitmap(MILlib.mFAL.mSourceImg[0]);
                    if (BtnAdminMode.Text == "Operate Mode")
                    {
                        tbInfo.Font = new Font("Malgun Gothic", 16, FontStyle.Bold);
                    }
                    else
                    {
                        tbInfo.Font = new Font("Malgun Gothic", 8, FontStyle.Regular);
                    }
                    ltextBox[0].Text += strtmp[0] + "\r\n";
                    ltextBox[0].SelectionStart = ltextBox[0].Text.Length;
                    ltextBox[0].ScrollToCaret();
                }
                //if (InvokeRequired)
                //{
                //    BeginInvoke((MethodInvoker)delegate
                //    {
                //        ltextBox[1].Text += strtmp[1] + "\r\n";
                //        ltextBox[1].SelectionStart = ltextBox[1].Text.Length;
                //        ltextBox[1].ScrollToCaret();
                //    });
                //}
                //else
                //{
                //    ltextBox[1].Text += strtmp[1] + "\r\n";
                //    ltextBox[1].SelectionStart = ltextBox[1].Text.Length;
                //    ltextBox[1].ScrollToCaret();
                //}
            }

            //File.AppendAllLines("D:\\PIE Repeatability\\TimeStability.txt", new[] { strtmp[0] });

            MILlib.mFAL.RecoverFromBackupFMI();
            m__G.mDoingStatus = "IDLE";
            m__G.mIDLEcount = 0;
        }

        public void DrawMarkDetected(bool withID = false)
        {
            try
            {
                Mat tmpImg = new Mat();
                Mat lOverlayedImg = new Mat();
                Cv2.CvtColor(MILlib.mFAL.mSourceImg[0], lOverlayedImg, ColorConversionCodes.GRAY2RGB);

                sFiducialMark lfMark = null;
                ref OpenCvSharp.Point[] fMarkPos = ref m__G.oCam[0].mDetectedMarkPos[0];
                int lMarkCount = fMarkPos.Length;
                int lModelScale = MILlib.mFAL.mFidMarkTop[0].MScale;
                int lwidth = 0;
                int lheight = 0;
                OpenCvSharp.Rect lrc = new OpenCvSharp.Rect();

                for (int i = 0; i < lMarkCount; i++)
                {
                    if (fMarkPos[i].X == 0 && fMarkPos[i].Y == 0)
                        continue;

                    if (i < 3)
                    {
                        lwidth = MILlib.mFAL.mFidMarkSide[0].modelSize.Width;
                        lheight = MILlib.mFAL.mFidMarkSide[0].modelSize.Height;
                    }
                    else
                    {
                        lwidth = MILlib.mFAL.mFidMarkTop[0].modelSize.Width;
                        lheight = MILlib.mFAL.mFidMarkTop[0].modelSize.Height;
                    }

                    lrc.X = fMarkPos[i].X * lModelScale;
                    lrc.Y = fMarkPos[i].Y * lModelScale;
                    lrc.Width = lModelScale * lwidth;
                    lrc.Height = lModelScale * lheight;

                    lOverlayedImg.Rectangle(lrc, Scalar.Cyan, 1);

                    if (m__G.oCam[0].mbDrawReference)
                    {
                        int x = (int)MILlib.mFAL.mMarkPosOnPanel[i].X;
                        int y = (int)MILlib.mFAL.mMarkPosOnPanel[i].Y;
                        Cv2.Line(lOverlayedImg, x - 10, y, x + 10, y, Scalar.OrangeRed, 1, LineTypes.Link4);
                        Cv2.Line(lOverlayedImg, x, y - 10, x, y + 10, Scalar.OrangeRed, 1, LineTypes.Link4);
                    }
                }
#if OFFLINE
                //  OFFLINE + PseudoOMM : 검출 위치 마킹 (Side=[0], Top=[3])
                if (m__G.m_bPseudoOMM && m__G.oCam[0].mPseudoPtsOrg != null)
                {
                    foreach (int pi in new int[] { 0, 3 })
                    {
                        OpenCvSharp.Point2d p = m__G.oCam[0].mPseudoPtsOrg[pi];
                        if (p.X == 0 && p.Y == 0) continue;
                        int x = (int)Math.Round(p.X);
                        int y = (int)Math.Round(p.Y);
                        Cv2.Line(lOverlayedImg, x - 10, y, x + 10, y, Scalar.Yellow, 1, LineTypes.Link4);
                        Cv2.Line(lOverlayedImg, x, y - 10, x, y + 10, Scalar.Yellow, 1, LineTypes.Link4);
                    }
                }
#endif
                if (withID)
                {
                    // ID Mark Position
                    lrc.X = (int)(m__G.oCam[0].mDetectedMarkPos[0][1].X * MILlib.mFAL.mModelScale + 38 + 13);
                    lrc.Y = (int)(m__G.oCam[0].mDetectedMarkPos[0][1].Y * MILlib.mFAL.mModelScale + 3);
                    lrc.Width = 39;
                    lrc.Height = 36;// (int)(180 - (m__G.oCam[0].mDetectedMarkPos[0][0].Y + m__G.oCam[0].mDetectedMarkPos[0][1].Y) * MILlib.mFAL.mModelScale / 2 - 10);
                    lOverlayedImg.Rectangle(lrc, Scalar.Magenta, 1);
                    lrc.X += 49;
                    lOverlayedImg.Rectangle(lrc, Scalar.Magenta, 1);
                    lrc.X += 49;
                    lOverlayedImg.Rectangle(lrc, Scalar.Magenta, 1);
                    lrc.X += 49;
                    lOverlayedImg.Rectangle(lrc, Scalar.Magenta, 1);
                }


                Bitmap myImage = OpenCvSharp.Extensions.BitmapConverter.ToBitmap(lOverlayedImg);
                pictureBox2.Image = myImage;
                BindProfileViewerFrame(m__G.oCam[0].GetProfileViewerBufferFrame(0));
            }
            catch (Exception ex)
            {
                AddVsnLog("DrawMarkDected:" + ex.Message);
            }

            UpdateSubMarkView();

        }

        public void DrawMarkDetectedWithDummyShift(int dummyX, int dummyY, bool withID = false)
        {
            Mat tmpImg = new Mat();
            Mat lOverlayedImg = new Mat();
            Cv2.CvtColor(MILlib.mFAL.mSourceImg[0], lOverlayedImg, ColorConversionCodes.GRAY2RGB);

            sFiducialMark lfMark = null;
            ref OpenCvSharp.Point[] fMarkPos = ref m__G.oCam[0].mDetectedMarkPos[0];
            int lMarkCount = fMarkPos.Length;
            int lModelScale = MILlib.mFAL.mFidMarkTop[0].MScale;
            int lwidth = 0;
            int lheight = 0;
            OpenCvSharp.Rect lrc = new OpenCvSharp.Rect();

            for (int i = 0; i < lMarkCount; i++)
            {
                if (fMarkPos[i].X == 0 && fMarkPos[i].Y == 0)
                    continue;

                if (i < 3)
                {
                    lwidth = MILlib.mFAL.mFidMarkSide[0].modelSize.Width;
                    lheight = MILlib.mFAL.mFidMarkSide[0].modelSize.Height;
                }
                else
                {
                    lwidth = MILlib.mFAL.mFidMarkTop[0].modelSize.Width;
                    lheight = MILlib.mFAL.mFidMarkTop[0].modelSize.Height;
                }

                lrc.X = fMarkPos[i].X * lModelScale;
                lrc.Y = fMarkPos[i].Y * lModelScale;
                lrc.Width = lModelScale * lwidth;
                lrc.Height = lModelScale * lheight;

                //lOverlayedImg.Rectangle(lrc, Scalar.Cyan, 1);

                if (m__G.oCam[0].mbDrawReference)
                {
                    int x = (int)MILlib.mFAL.mMarkPosOnPanel[i].X;
                    int y = (int)MILlib.mFAL.mMarkPosOnPanel[i].Y;
                    Cv2.Line(lOverlayedImg, x - 10, y, x + 10, y, Scalar.OrangeRed, 1, LineTypes.Link4);
                    Cv2.Line(lOverlayedImg, x, y - 10, x, y + 10, Scalar.OrangeRed, 1, LineTypes.Link4);
                }
                Cv2.Line(lOverlayedImg, dummyX - 8, dummyY, dummyX + 8, dummyY, Scalar.Lime, 1, LineTypes.Link4);
                Cv2.Line(lOverlayedImg, dummyX, dummyY - 8, dummyX, dummyY + 8, Scalar.Lime, 1, LineTypes.Link4);
            }
            if (withID)
            {
                // ID Mark Position
                lrc.X = (int)(m__G.oCam[0].mDetectedMarkPos[0][1].X * MILlib.mFAL.mModelScale + 39 + 13);
                lrc.Y = (int)(m__G.oCam[0].mDetectedMarkPos[0][1].Y * MILlib.mFAL.mModelScale + 5);
                lrc.Width = 39;
                lrc.Height = (int)(180 - (m__G.oCam[0].mDetectedMarkPos[0][0].Y + m__G.oCam[0].mDetectedMarkPos[0][1].Y) * MILlib.mFAL.mModelScale / 2 - 10);
                lOverlayedImg.Rectangle(lrc, Scalar.Magenta, 1);
                lrc.X += 49;
                lOverlayedImg.Rectangle(lrc, Scalar.Magenta, 1);
                lrc.X += 49;
                lOverlayedImg.Rectangle(lrc, Scalar.Magenta, 1);
                lrc.X += 49;
                lOverlayedImg.Rectangle(lrc, Scalar.Magenta, 1);
            }


            Bitmap myImage = OpenCvSharp.Extensions.BitmapConverter.ToBitmap(lOverlayedImg);
            pictureBox2.Image = myImage;
        }

        bool bThreadManualFindMarks = false;
        bool bFinishThreadManualFindMarks = true;

        private void btnFindMarks_Click(object sender, EventArgs e)
        {
            if (BaslerCam[0].Parameters[PLCamera.TriggerMode].GetValue() == "On")
                CameraReset(2, true);
            GrabToFindMark();
        }

        public void GrabToFindMark(bool isContinue = true)
        {
            if (isContinue)
            {
                if (!bThreadManualFindMarks)
                {
                    if (InvokeRequired)
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            btnLive2.Enabled = false;
                            button10.Enabled = false;
                        });
                    }
                    else
                    {
                        btnLive2.Enabled = false;
                        button10.Enabled = false;
                    }
                    m__G.oCam[0].HaltA();
                    bHaltLive = true;
                    IsLiveCropStop = true;
                    bThreadManualFindMarks = true;
                    mCalibrationFullData = new List<double[]>();

                    //if (m__G.mGageCounter != null)
                    //    m__G.mGageCounter.OpenAllport();  // 250210 주석처리

                    MILlib.mFAL.mFZM.mFiducialSuitabilityCheck = true;
                    Task.Run(() => ThreadManualFindMarks(9000));
                }
                else
                {
                    if (InvokeRequired)
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            btnLive2.Enabled = true;
                            button10.Enabled = true;
                        });
                    }
                    else
                    {
                        btnLive2.Enabled = true;
                        button10.Enabled = true;
                    }

                    bThreadManualFindMarks = false;
                    MILlib.mFAL.mFZM.mFiducialSuitabilityCheck = false;

                    while (!bFinishThreadManualFindMarks)
                        Thread.Sleep(100);

                    //if (m__G.mGageCounter != null)
                    //    m__G.mGageCounter.CloseAllport();// 250210 주석처리

                    btnFindMarks.Text = "Grab to Find Marks";
                }
            }
            else
            {
                if (InvokeRequired)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        btnLive2.Enabled = false;
                        button10.Enabled = false;
                    });
                }
                else
                {
                    btnLive2.Enabled = false;
                    button10.Enabled = false;
                }


                m__G.oCam[0].HaltA();
                bHaltLive = true;
                IsLiveCropStop = true;
                bThreadManualFindMarks = true;
                mCalibrationFullData = new List<double[]>();
                //if (m__G.mGageCounter != null)
                //    m__G.mGageCounter.OpenAllport(); // 250210 주석처리

                m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
                m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
                ManualFindMarks(0, true, false);

                m__G.fGraph.Drive_LEDs(0, 0);
                Thread.Sleep(500);

                if (InvokeRequired)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        btnLive2.Enabled = true;
                        button10.Enabled = true;
                    });
                }
                else
                {
                    btnLive2.Enabled = true;
                    button10.Enabled = true;
                }

                bThreadManualFindMarks = false;

                //if (m__G.mGageCounter != null)
                //    m__G.mGageCounter.CloseAllport(); // 250210 주석처리

                btnFindMarks.Text = "Grab to Find Marks";
            }
        }
        public int mAutoCalibrationIndex = 0;
        public void PrepareRemoteCalibration()
        {
            //  TCP/IP 를 통한 원격 Calibration 또는 모션제어를 통한 자동 Calibration 시에 활용할 함수
            //  mAutoCalibrationIndex 에 data index 가 들어감.
            //  원격 Calibration 하려는 경우 본 함수 가장 먼저 호출 한 뒤, 매 이동 직후 SingleFindMark() 호출.
            //  마지막 SingleFindMark() 호출 뒤 RemoteCalibration() 호출
            mCalibrationFullData = new List<double[]>();
            mAutoCalibrationIndex = 0;
        }

        //public void RemoteCalibration(string strAxis, int skipCount)
        //{
        //    //  strAxis 은 "Z", "Y', "X", "TX", "TY" 를 넣을 수 있다.
        //    //  Calibraition 순서는 "Z" -> "Z"  -> "Y" -> "Y" -> "X" -> "X" -> "TX" -> "TY"
        //    //  각 보정결과를 확인해야 하므로 보전 전 - 후 로 실시한다.

        //    //  ORG 위치에서 한쪽 끝으로 이동하면서 얻어진 데이터( skipCount )는 삭제한다.
        //    for (int i = 0; i < skipCount; i++)
        //        mCalibrationFullData.RemoveAt(0);

        //    //JH_SK_CreateLUTfromMeasuredData(mCalibrationFullData.ToArray(), strAxis, m__G.mCamID0, true);
        //    CreateLUTfromMeasuredData(mCalibrationFullData.ToArray(), strAxis, m__G.mCamID0, true);
        //}

        public void SingleFindMark(bool IsSave = true)
        {
            //  TCP/IP 를 통한 원격 Calibration 또는 모션제어를 통한 자동 Calibration 시에 활용할 함수
            //  SingleFindMark is used for External Calibration
            if (manualLED == false)
            {
                m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
                m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
                Thread.Sleep(50);   //  Wait LED Power Up.
            }
            if (mAutoCalibrationIndex == 0)
                MotorizedFindMarks(mAutoCalibrationIndex, true, IsSave);
            else
                MotorizedFindMarks(mAutoCalibrationIndex, false, IsSave);

            mAutoCalibrationIndex++;
            if (manualLED == false)
            {
                m__G.fGraph.Drive_LEDs(0, 0);
            }
        }
        public void SingleFindMarkWithoutProbe(bool IsSave = true, int axis = -1)
        {
            //  TCP/IP 를 통한 원격 Calibration 또는 모션제어를 통한 자동 Calibration 시에 활용할 함수
            //  SingleFindMark is used for External Calibration
            if (manualLED == false)
            {
                m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
                m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
                Thread.Sleep(50);   //  Wait LED Power Up.
            }
            if (mAutoCalibrationIndex == 0)
                MotorizedFindMarksWithoutProbe(mAutoCalibrationIndex, true, IsSave, axis);
            else
                MotorizedFindMarksWithoutProbe(mAutoCalibrationIndex, false, IsSave, axis);

            mAutoCalibrationIndex++;
            if (manualLED == false)
            {
                m__G.fGraph.Drive_LEDs(0, 0);
            }
        }
        public double[] AnosisCalData = new double[22]; // 33
        //public void SingleFindMarkAnosis(bool IsSave = true)
        //{
        //    //  TCP/IP 를 통한 원격 Calibration 또는 모션제어를 통한 자동 Calibration 시에 활용할 함수
        //    //  SingleFindMark is used for External Calibration
        //    m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
        //    m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
        //    Thread.Sleep(100);   //  Wait LED Power Up.

        //    if (mAutoCalibrationIndex == 0)
        //        MotorizedFindMarksAnosis(ref AnosisCalData, mAutoCalibrationIndex, true, IsSave);
        //    else
        //        MotorizedFindMarksAnosis(ref AnosisCalData, mAutoCalibrationIndex, false, IsSave);

        //    mAutoCalibrationIndex++;
        //    m__G.fGraph.Drive_LEDs(0, 0);
        //}

        public void ThreadManualFindMarks(int maxCnt = 500)
        {
            bFinishThreadManualFindMarks = false;
            for (int i = 0; i < maxCnt; i++)
            {
                m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
                m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
                bool isOperate = true;
                if (BtnAdminMode.Text == "Amdin Mode") isOperate = false;
                ManualFindMarks(i, true, true, isOperate);

                ////////////////////////////////////////////////////////////////////////////////////////////////////////////////
                ////////////////////////////////////////////////////////////////////////////////////////////////////////////////
                /////   임시
                //string fileName = m__G.m_RootDirectory + "\\Result\\RawData\\Image\\LastGrab" + i.ToString() + "_1.bmp";
                //m__G.oCam[0].SaveGrabbedImage(1, fileName);
                //fileName = m__G.m_RootDirectory + "\\Result\\RawData\\Image\\LastGrab" + i.ToString() + "_2.bmp";
                //m__G.oCam[0].SaveGrabbedImage(2, fileName);
                ////////////////////////////////////////////////////////////////////////////////////////////////////////////////
                ////////////////////////////////////////////////////////////////////////////////////////////////////////////////

                m__G.fGraph.Drive_LEDs(0, 0);
                Thread.Sleep(900);
                if (!bThreadManualFindMarks)
                    break;
            }

            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    btnFindMarks.Text = "Grab to Find Marks";
                });
            }
            else
            {
                btnFindMarks.Text = "Grab to Find Marks";
            }

            bThreadManualFindMarks = false;
            bFinishThreadManualFindMarks = true;
        }
        public string RemoteGrab()
        {
            DrawMarkPositions();

            m__G.oCam[0].GrabB(0);

            string fname = m__G.m_RootDirectory + "\\Result\\RawData\\Image\\LastGrab.bmp";
            m__G.oCam[0].SaveGrabbedImage(0, fname);
            //string fname = m__G.m_RootDirectory + "\\Result\\RawData\\Image\\LastGrab.bmp";
            //m__G.oCam[0].SaveImageBuf(fname);
            return fname;
        }
        public void FindMarks(int index = 1)
        {
            string strtmp = "";
            m__G.oCam[0].PrepareFineCOG();

            m__G.oCam[0].PointTo6DMotion(-1, mStdMarkPos);  //  초기 세팅한 절대좌표 기준으로 좌표값이 추출되도록 한다.

            MILlib.mFAL.ResizeSourceImg(index, index);
            MILlib.mFAL.ResizeSourceImg2(index, index);
            m__G.oCam[0].StaticFineCOG(true, index, index, true);

            if (index == 0)
                return;

            FAutoLearn.FZMath.Point2D[] mpts = new FAutoLearn.FZMath.Point2D[5];

            mpts[0] = new FAutoLearn.FZMath.Point2D(m__G.oCam[0].mAzimuthPts[index][0].X, m__G.oCam[0].mAzimuthPts[index][0].Y);

            mpts[1] = new FAutoLearn.FZMath.Point2D(m__G.oCam[0].mAzimuthPts[index][4].X, m__G.oCam[0].mAzimuthPts[index][4].Y);

            mpts[2] = new FAutoLearn.FZMath.Point2D(m__G.oCam[0].mAzimuthPts[index][6].X, m__G.oCam[0].mAzimuthPts[index][6].Y);

            mpts[3] = new FAutoLearn.FZMath.Point2D(m__G.oCam[0].mAzimuthPts[index][8].X, m__G.oCam[0].mAzimuthPts[index][8].Y);

            mpts[4] = new FAutoLearn.FZMath.Point2D(m__G.oCam[0].mAzimuthPts[index][10].X, m__G.oCam[0].mAzimuthPts[index][10].Y);

            m__G.oCam[0].PointTo6DMotion(index, mpts);

            double lx, ly, lz;
            double ltx, lty, ltz;
            lx = m__G.oCam[0].mC_pX[index] * 5.5 / Global.LensMag;    //  Pixel to um
            ly = m__G.oCam[0].mC_pY[index] * 5.5 / Global.LensMag;    //  Pixel to um
            lz = m__G.oCam[0].mC_pZ[index] * 5.5 / Global.LensMag;    //  Pixel to um ////////////////////////////////////////// ZLUT 적용 검토

            ltx = m__G.oCam[0].mC_pTX[index] * 180 * 60 / Math.PI;    //  radian to min
            lty = m__G.oCam[0].mC_pTY[index] * 180 * 60 / Math.PI;    //  radian to min
            ltz = m__G.oCam[0].mC_pTZ[index] * 180 * 60 / Math.PI;    //  radian to min

            strtmp += lx.ToString("F2") + "\t" + ly.ToString("F2") + "\t" + lz.ToString("F2") + "\t| " + ltx.ToString("F2") + "\t" + lty.ToString("F2") + "\t" + ltz.ToString("F2") + "\t| ";


            double[] lCalibrationData = new double[23];

            lCalibrationData[0] = lx;
            lCalibrationData[1] = ly;
            lCalibrationData[2] = lz;
            lCalibrationData[3] = ltx;
            lCalibrationData[4] = lty;
            lCalibrationData[5] = ltz;

            mCalibrationFullData.Add(lCalibrationData);



            //for (int i = 0; i < 12; i++)
            //{
            //    if (m__G.oCam[0].mAzimuthPts[1][i].X == 0) continue;
            //    strtmp += m__G.oCam[0].mAzimuthPts[1][i].X.ToString("F3") + "\t" + m__G.oCam[0].mAzimuthPts[1][i].Y.ToString("F3") + "\t";
            //}
            double XfromNtoS = Math.Abs(m__G.oCam[0].mAzimuthPts[index][8].X - m__G.oCam[0].mAzimuthPts[index][10].X);
            double YfromNStoE = Math.Abs((m__G.oCam[0].mAzimuthPts[index][0].Y + m__G.oCam[0].mAzimuthPts[index][4].Y) / 2 - m__G.oCam[0].mAzimuthPts[index][6].Y);
            double YfromSideNStoTopNS = Math.Abs((m__G.oCam[0].mAzimuthPts[index][0].Y + m__G.oCam[0].mAzimuthPts[index][4].Y) / 2 - (m__G.oCam[0].mAzimuthPts[index][8].Y + m__G.oCam[0].mAzimuthPts[index][10].Y) / 2);

            if (lz > 0)
                strtmp += "X N-S\t" + XfromNtoS.ToString("F3") + "\tY NS-E\t" + YfromNStoE.ToString("F3") + "\tMove close by " + lz.ToString("F0") + "um\r\n";
            else
                strtmp += "X N-S\t" + XfromNtoS.ToString("F3") + "\tY NS-E\t" + YfromNStoE.ToString("F3") + "\tMove away by " + (-lz).ToString("F0") + "um\r\n";

            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    tbInfo.Text += strtmp;
                    tbInfo.SelectionStart = tbInfo.Text.Length;
                    tbInfo.ScrollToCaret();
                });
            }
            else
            {
                tbInfo.Text += strtmp;
                tbInfo.SelectionStart = tbInfo.Text.Length;
                tbInfo.ScrollToCaret();
            }
        }

        public void SetDefaultMarkConfig(bool IsDraw = false)
        {
            System.Drawing.Point[] markPos = null;

            //m__G.mFAL.GetDefaultMarkPosOnPanel(out markPos);        //  CropGap 이 적용되지 않은 상태의 결과를 반환한다.
            m__G.oCam[0].SetStdMarkPos(ref mStdMarkPos, Global.mMergeImgWidth, Global.mMergeImgHeight);   //  CropGap 이 적용되지 않은 상태의 데이터
            m__G.mFAL.SetMarkNorm();                                //  CropGap 이 적용되지 않은 상태의 데이터
            //if (IsDraw)
            //{
            //    m__G.oCam[0].DrawMarkPos(Brushes.Lime, markPos);
            //    m__G.oCam[0].DrawCSHCross(Brushes.Red);
            //}
        }

        private void btnLoadBmpFindMark_Click(object sender, EventArgs e)
        {
            m__G.mFAL.mCandidateIndex = 0;
            m__G.oCam[0].DrawClear();
            string sFilePath = Path.GetFullPath(m__G.m_RootDirectory + "\\Result\\RawData");
            OpenFileDialog openFile = new OpenFileDialog();
            openFile.DefaultExt = "bmp";
            openFile.Multiselect = true;

            openFile.Filter = "BMP(*.bmp)|*.bmp";
            if (openFile.ShowDialog() != DialogResult.OK)
                return;

            //  OmmRef_*.bmp ( R_T 기준 영상 ) 는 측정 프레임이 아니므로 PseudoOMM 설정과 관계없이 항상 제외
            string[] selFiles = openFile.FileNames.Where(f => !MILlib.IsOmmRefFile(f)).ToArray();
            if (selFiles.Length == 0)
                return;

            MILlib.mFAL.ClearCommonImgFile();
#if OFFLINE
            //  재로드 시 이전 영상( 15000장 기준 약 9GB )이 GC 전까지 남아 있는 상태에서 새 영상을 디코딩하면
            //  메모리 부족 → 페이지 파일 사용으로 매우 느려진다. 디코딩 전에 이전 영상을 확실히 해제한다.
            //  프레임별 버퍼( 15000장 기준 약 12GB )도 프로그램 시작 직후와 같은 상태( null )로 되돌린다.
            //  0 ~ 29 는 분석 스레드 작업 버퍼이므로 유지, 30 이상은 StoreBMPtoBufN 이 null 이면 새로 만든다.
            {
                FAutoLearn.FAutoLearn fal = MILlib.mFAL;
                for (int n = 30; n < fal.mSourceImg.Length; n++)
                {
                    fal.mSourceImg[n]?.Dispose();   fal.mSourceImg[n] = null;
                    fal.mSourceImg2[n]?.Dispose();  fal.mSourceImg2[n] = null;
                    fal.mOMMSImg[n]?.Dispose();     fal.mOMMSImg[n] = null;
                    fal.mOMMTImg[n]?.Dispose();     fal.mOMMTImg[n] = null;
                }
                for (int n = 30; n < fal.q_Value.Length; n++)
                {
                    fal.q_Value[n] = null;
                    fal.q_Value2[n] = null;
                    fal.qOMMS_Value[n] = null;
                    fal.qOMMT_Value[n] = null;
                }
            }
            System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
#endif
            //  영상들의 처리에 앞서서 반드시 들어가야 한다.
            //  Mark 가 업데이트 되면 반드시 수행, 영상크기가 확정되어야 한다.
            int findex = 0;
            System.Drawing.Point[] markPos = new System.Drawing.Point[6] {
                new System.Drawing.Point( 730, 78 ),
                new System.Drawing.Point( 234, 93 ),
                new System.Drawing.Point( 730, 255 ),
                new System.Drawing.Point( 234, 275 ),
                new System.Drawing.Point( 439, 294 ),
                new System.Drawing.Point( 532, 294 ) };

            MILlib.mFAL.LoadFMICandidate();
            m__G.oCam[0].PrepareFineCOG();
            MILlib.mFAL.BackupFMI();
            m__G.oCam[0].ForceTriggerTime();

            //m__G.mFAL.GetDefaultMarkPosOnPanel(out markPos);
            m__G.oCam[0].SetStdMarkPos(ref mStdMarkPos, Global.mMergeImgWidth, Global.mMergeImgHeight);
            m__G.mFAL.SetMarkNorm();
            m__G.oCam[0].PointTo6DMotion(-1, mStdMarkPos);  //  초기 세팅한 절대좌표 기준으로 좌표값이 추출되도록 한다.

            if (tbMaxThread.Text.Length > 0)
                m__G.mMaxThread = int.Parse(tbMaxThread.Text);

            if (tbBreakIndex.Text.Length > 0)
                MILlib.mFAL.mBreakIndex = int.Parse(tbBreakIndex.Text);

            for (int mi = 0; mi < 5; mi++)
                m__G.oCam[0].mMarkPosRes[mi] = new FAutoLearn.FZMath.Point2D[15000];

            //  프레임별 PseudoOMM 검출 위치 초기화 ( OMM 끈 상태로 불러온 경우 이전 분석값이 ShowFrameView 에 표시되지 않도록 )
            Array.Clear(m__G.oCam[0].mPOMM_sX, 0, m__G.oCam[0].mPOMM_sX.Length);
            Array.Clear(m__G.oCam[0].mPOMM_sY, 0, m__G.oCam[0].mPOMM_sY.Length);
            Array.Clear(m__G.oCam[0].mPOMM_tX, 0, m__G.oCam[0].mPOMM_tX.Length);
            Array.Clear(m__G.oCam[0].mPOMM_tY, 0, m__G.oCam[0].mPOMM_tY.Length);

            //  PseudoOMM : 선택한 영상 폴더의 OmmRef 3장으로 기준 계산 ( 없거나 검출 실패 시 기준 없음 → OMM 결과 0 )
            m__G.oCam[0].mOmmRefPts = null;
            if (m__G.m_bPseudoOMM)
                tbVsnLog.Text += "OmmRef : " + LoadOmmReference(Path.GetDirectoryName(selFiles[0])) + "\r\n";

            if (selFiles.Length == 1)
            {
                MILlib.mFAL.LoadBMPtoBufN(selFiles[0], 0);
                m__G.oCam[0].DrawCSHCross(Brushes.OrangeRed);

                int numFMIcandidate = m__G.mFAL.GetNumFMICandidate();
                for (int ci = 0; ci < numFMIcandidate; ci++)
                {
                    m__G.mFAL.mCandidateIndex = ci;
                    ChangeFiducialMark(ci);

                    MILlib.mFAL.mbGetHistogram = true;
                    MILlib.mFAL.mFZM.mFiducialSuitabilityCheck = true;
                    bool auxRef = m__G.oCam[0].mUseSubMarkOffset && !LoadAuxTXTY();   //  AUXTXTY 파일이 없으면 이 이미지 기준 ( 저장 안함 )
                    m__G.oCam[0].mbGrabInitial = auxRef;
                    m__G.oCam[0].FineCOG(true, 0, 0, false, true, false, true);
                    m__G.oCam[0].mbGrabInitial = false;
                    if (auxRef && !ApplyAuxTXTY(false))
                        m__G.oCam[0].FineCOG(true, 0, 0, false, true, false, true);
                    MILlib.mFAL.mbGetHistogram = false;
                    MILlib.mFAL.mFZM.mFiducialSuitabilityCheck = false;

                    string strtmp = selFiles[0] + ">> \r\n";

                    for (int i = 0; i < 12; i++)
                    {
                        if (m__G.oCam[0].mAzimuthPts[0][i].X == 0) continue;
                        strtmp += m__G.oCam[0].mAzimuthPts[0][i].X.ToString("F3") + "\t" + m__G.oCam[0].mAzimuthPts[0][i].Y.ToString("F3") + "\t";
                    }
                    strtmp += "\r\nContrast(>20)\t";
                    for (int i = 0; i < 5; i++)
                        strtmp += MILlib.mFAL.mEffectiveContrast[i].ToString() + "\t";

                    strtmp += "T-B = " + m__G.oCam[0].mTgradientRatio[0].ToString("F2") + " - " + m__G.oCam[0].mBgradientRatio[0].ToString("F2")
                        + "\t" + m__G.oCam[0].GetFiducialScoreLog(0);
                    tbVsnLog.Text += strtmp + "\r\n";
                }
                // ScaleNOpticalRotation();
            }
            else
            {
                long startTime = 0;
                long endTime = 0;
                SupremeTimer.QueryPerformanceFrequency(ref m__G.TimerFrequency);
                int i = 0;
                m__G.oCam[0].mTrgBufLength = selFiles.Length;
                //  파일 디코딩만 병렬 처리, 버퍼 저장은 기존처럼 파일 순서대로 순차 처리
                string[] files = selFiles;
                DecodedBMP[] decoded = new DecodedBMP[files.Length];
                try
                {
                    Parallel.For(0, files.Length, k => decoded[k] = DecodeBMP(files[k]));
                }
                catch (AggregateException ae)
                {
                    MessageBox.Show(ae.InnerExceptions[0].Message);
                    return;
                }
                for (int k = 0; k < decoded.Length; k++)
                {
                    MILlib.mFAL.StoreBMPtoBufN(decoded[k], i++);
                    decoded[k] = default(DecodedBMP);
                }
                m__G.oCam[0].DrawCSHCross(Brushes.OrangeRed);

                int numFile = i;

                SupremeTimer.QueryPerformanceCounter(ref startTime);
                //  결과 로그는 StringBuilder 에 모은다 ( string += 누적은 프레임 수가 많으면 매번 전체 복사되어 느림 )
                //  strtmp 는 한 프레임 줄만 담는다.
                StringBuilder sbLog = new StringBuilder();
                string strtmp = "";

                int maxThread = m__G.mMaxThread;
                if (numFile < 20)
                    maxThread = 1;
                //else if (numFile < 26)
                //    maxThread = numFile/2;

                //  보조마크 영상이 일부 파일에만 있으면 FineCOG 의 mIsFile 값이 프레임마다 달라지므로 기존처럼 1 스레드
                int numSubImg = MILlib.mFAL.mCommonImgFile2.Count;
                if (numSubImg != 0 && numSubImg != numFile)
                    maxThread = 1;

                int numFMIcandidate = m__G.mFAL.GetNumFMICandidate();
                strtmp = "";
                for (int ci = 0; ci < numFMIcandidate; ci++)
                {
                    //////////////////////////////////////////////////////////////
                    /////   모델 2개 추적하기위한 모델 변경 관련 코드
                    //////////////////////////////////////////////////////////////
                    m__G.mFAL.mCandidateIndex = ci;
                    m__G.mFAL.SetDefaultMarkNorm();

                    //////////////////////////////////////////////////////////////
                    /////   아래로는 공통
                    //////////////////////////////////////////////////////////////
                    m__G.mbSuddenStop[0] = false;
                    int orgmTargetTriggerCount = m__G.oCam[0].mTargetTriggerCount;
                    m__G.oCam[0].mTargetTriggerCount = numFile;
                    //m__G.oCam[0].mTrgBufLength = 3000;
                    m__G.oCam[0].SetTriggeredframeCount(numFile);



                    //  기존 : 1 스레드 고정 ( 병렬 시 FineCOG 의 mIsFile 공유 변수 경합으로 보조마크 분석이 건너뛰어졌음 → FineCOG 에서 수정 )
                    //m__G.fVision.ProcessVisionData(numFile, 1, true);
                    for (int frame = 0; frame < numFile; frame++)
                    {
                        m__G.oCam[0].mFiducialScores[frame] = -100;
                        m__G.oCam[0].mFiducialScoreLogs[frame] = null;
                    }
                    m__G.fVision.ProcessVisionData(numFile, maxThread, true);

                    m__G.mbSuddenStop[0] = false;
                    m__G.oCam[0].mTargetTriggerCount = orgmTargetTriggerCount;

                    double umscale = 5.5 / Global.LensMag;                           //  rad to min
                    double minscale = 180 / Math.PI * 60;                           //  rad to min

                    if (!m__G.m_bPrismCS)
                    {
                        for (int fileCnt = 0; fileCnt < numFile; fileCnt++)
                        {
                            strtmp = fileCnt.ToString() + "\t" +
                                (umscale * m__G.oCam[0].mC_pX[fileCnt]).ToString("F2") + "\t" +
                                (umscale * m__G.oCam[0].mC_pY[fileCnt]).ToString("F2") + "\t" +
                                (umscale * m__G.oCam[0].mC_pZ[fileCnt]).ToString("F2") + "\t" +
                                (minscale * m__G.oCam[0].mC_pTX[fileCnt]).ToString("F2") + "\t" +
                                (minscale * m__G.oCam[0].mC_pTY[fileCnt]).ToString("F2") + "\t" +
                                (minscale * m__G.oCam[0].mC_pTZ[fileCnt]).ToString("F2") + "\t";

                            if (!m__G.m_bPseudoOMM)
                            {
                                for (i = 0; i < 12; i++)
                                {
                                    if (m__G.oCam[0].mAzimuthPts[fileCnt][i].X == 0) continue;
                                    strtmp += m__G.oCam[0].mAzimuthPts[fileCnt][i].X.ToString("F3") + "\t" + m__G.oCam[0].mAzimuthPts[fileCnt][i].Y.ToString("F3") + "\t";
                                }
                                //  보조마크 N, S, E ( 검출 실패값도 그대로 기록 )
                                for (i = 0; i < 3; i++)
                                    strtmp += m__G.oCam[0].mSubMarkPts[fileCnt][i].X.ToString("F3") + "\t" + m__G.oCam[0].mSubMarkPts[fileCnt][i].Y.ToString("F3") + "\t";
                            }
                            else
                            {
                                strtmp += (umscale * m__G.oCam[0].mPOMM_X[fileCnt]).ToString("F2") + "\t" + (umscale * m__G.oCam[0].mPOMM_Y[fileCnt]).ToString("F2") + "\t" + (umscale * m__G.oCam[0].mPOMM_Z[fileCnt]).ToString("F2")
                                         + "\t" + (minscale * m__G.oCam[0].mPOMM_TX[fileCnt]).ToString("F2") + "\t" + (minscale * m__G.oCam[0].mPOMM_TY[fileCnt]).ToString("F2") + "\t" + (minscale * m__G.oCam[0].mPOMM_TZ[fileCnt]).ToString("F2")
                                         + "\t" + (m__G.oCam[0].mPOMM_sX[fileCnt]).ToString("F3") + "\t" + (m__G.oCam[0].mPOMM_sY[fileCnt]).ToString("F3") + "\t" + (m__G.oCam[0].mPOMM_tX[fileCnt]).ToString("F3") + "\t" + (m__G.oCam[0].mPOMM_tY[fileCnt]).ToString("F3")
                                         + "\t";

                            }
                            strtmp += m__G.oCam[0].GetFiducialScoreLog(fileCnt);
                            sbLog.Append(strtmp).Append("\r\n");
                        }
                    }
                    else
                    {
                        for (int fileCnt = 0; fileCnt < numFile; fileCnt++)
                        {
                            double orgTY = m__G.oCam[0].mC_pTY[fileCnt] * minscale;
                            double orgTZ = m__G.oCam[0].mC_pTZ[fileCnt] * minscale;
                            double[] lPrismTXTYTZ = MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(m__G.oCam[0].mC_pTX[fileCnt] * minscale, orgTY, orgTZ, true);
                            double compPTYforT45 = 0;
                            double compPTYforPTX = 0;
                            lPrismTXTYTZ[2] = MILlib.mFAL.CompensateP45TZ(lPrismTXTYTZ[2], orgTY, orgTZ, ref compPTYforT45);
                            lPrismTXTYTZ[0] = MILlib.mFAL.CompensateP45TX(lPrismTXTYTZ[0], orgTY, orgTZ, ref compPTYforPTX);
                            lPrismTXTYTZ[1] = lPrismTXTYTZ[1] - compPTYforT45 - compPTYforPTX;


                            strtmp = fileCnt.ToString() + "\t" +
                                (umscale * m__G.oCam[0].mC_pX[fileCnt]).ToString("F2") + "\t" +
                                (umscale * m__G.oCam[0].mC_pY[fileCnt]).ToString("F2") + "\t" +
                                (umscale * m__G.oCam[0].mC_pZ[fileCnt]).ToString("F2") + "\t" +
                                (lPrismTXTYTZ[0]).ToString("F2") + "\t" +
                                (lPrismTXTYTZ[1]).ToString("F2") + "\t" +
                                (lPrismTXTYTZ[2]).ToString("F2") + "\t";

                            if (!m__G.m_bPseudoOMM)
                            {
                                for (i = 0; i < 12; i++)
                                {
                                    if (m__G.oCam[0].mAzimuthPts[fileCnt][i].X == 0) continue;
                                    strtmp += m__G.oCam[0].mAzimuthPts[fileCnt][i].X.ToString("F3") + "\t" + m__G.oCam[0].mAzimuthPts[fileCnt][i].Y.ToString("F3") + "\t";
                                }
                                //  보조마크 N, S, E ( 검출 실패값도 그대로 기록 )
                                for (i = 0; i < 3; i++)
                                    strtmp += m__G.oCam[0].mSubMarkPts[fileCnt][i].X.ToString("F3") + "\t" + m__G.oCam[0].mSubMarkPts[fileCnt][i].Y.ToString("F3") + "\t";
                            }
                            else
                            {
                                strtmp += (umscale * m__G.oCam[0].mPOMM_X[fileCnt]).ToString("F2") + "\t" + (umscale * m__G.oCam[0].mPOMM_Y[fileCnt]).ToString("F2") + "\t" + (umscale * m__G.oCam[0].mPOMM_Z[fileCnt]).ToString("F2")
                                         + "\t" + (minscale * m__G.oCam[0].mPOMM_TX[fileCnt]).ToString("F2") + "\t" + (minscale * m__G.oCam[0].mPOMM_TY[fileCnt]).ToString("F2") + "\t" + (minscale * m__G.oCam[0].mPOMM_TZ[fileCnt]).ToString("F2")
                                         + "\t" + (m__G.oCam[0].mPOMM_sX[fileCnt]).ToString("F3") + "\t" + (m__G.oCam[0].mPOMM_sY[fileCnt]).ToString("F3") + "\t" + (m__G.oCam[0].mPOMM_tX[fileCnt]).ToString("F3") + "\t" + (m__G.oCam[0].mPOMM_tY[fileCnt]).ToString("F3")
                                         + "\t";

                            }
                            strtmp += m__G.oCam[0].GetFiducialScoreLog(fileCnt);
                            sbLog.Append(strtmp).Append("\r\n");
                        }
                    }

                    sbLog.Append("\r\n");
                    //////////////////////////////////////////////////////////////
                    //////////////////////////////////////////////////////////////

                }
#if OFFLINE
                //  OFFLINE : 마지막 후보의 프레임별 X/Y/Z/TX/TY/TZ 그래프 ( tbVsnLog 출력과 동일 단위/변환 )
                {
                    double[][] g6 = new double[6][];
                    for (int k = 0; k < 6; k++)
                        g6[k] = new double[numFile];

                    for (int f = 0; f < numFile; f++)
                    {
                        double[] d6 = Get6D(f);
                        for (int k = 0; k < 6; k++)
                            g6[k][f] = d6[k];
                    }
                    F_OfflineGraph.SetLast(g6, numFile, selFiles);     //  표시는 [6D Graph] 버튼
                }
#endif
                //MyOwner.MakeSaveResult();
                m__G.mFAL.SetDefaultMarkNorm();
                MILlib.mFAL.RecoverFromBackupFMI();


                SupremeTimer.QueryPerformanceCounter(ref endTime);
                double ellapse = 1000 * (endTime - startTime) / (double)(m__G.TimerFrequency);
                //  TextBox 갱신은 한 번만 ( 출력 내용은 기존과 동일 )
                tbVsnLog.Text += sbLog.ToString() + "\r\nEllapsed Time : " + ellapse.ToString("F3") + " msec for processing " + numFile.ToString() + " Frames, LED : " + mLEDcurrent[0].ToString("F2") + " " + mLEDcurrent[1].ToString("F2") + "\r\n";

                mTriggerGrabbedFrame = numFile;
                MyOwner.WriteResultBin();
                //MyOwner.WriteResult();

                if (m__G.m_bPseudoOMM)
                    m__G.fManage.SaveSweepImages(0, numFile, "File", "File");
            }

            //  Default Mark Position
            DrawMarkDetected();
            m__G.oCam[0].DrawMarkPos(Brushes.Lime, markPos);
            tbVsnLog.Text += "Finish\r\n";
            tbVsnLog.SelectionStart = tbVsnLog.Text.Length;
            tbVsnLog.ScrollToCaret();
        }

        //private string ParallelFindMark(int istart, int iend, int iBuf)
        //{
        //    //for (int findex = istart; findex < iend; findex++)
        //    //    m__G.oCam[0].FineCOG(findex, iBuf);

        //    m__G.oCam[0].FineCOG(true, istart, iBuf);
        //    for (int findex = istart + 1; findex < iend; findex++)
        //        m__G.oCam[0].FineCOG(false, findex, iBuf);

        //    return iend.ToString();
        //}


        public void CalcVisionData(int cam, int ci, int ce, int cstep, int iBuf, bool IsFile = false)
        {
            int i = 0;
            mb_FinishCalcVision[iBuf] = false;
            try
            {
                bool res = false;
                int si = ci;
                int se = ce;
                int sstep = cstep;
                if (ci > ce)
                {
                    for (i = ci; i >= ce; i -= cstep)    //  Skip 0 ~ 59
                    {
                        if (m__G.mbSuddenStop[0])   //  연산도 중단함.
                            break;
                        try
                        {
                            if (IsFile)     //  파일 분석 : FineCOG 내부에서 영상 로딩 → OMM 설정 → 축소 순서로 처리 ( main 방식 )
                                res = m__G.oCam[cam].FineCOG(false, i, iBuf, false, true, false, IsFile, evaluateFidScore: IsFile);    // 마크찾기
                            else
                            {
                                mFAL.ResizeSourceImg(i, i);
                                mFAL.ResizeSourceImg2(i, i);
                                res = m__G.oCam[cam].StaticFineCOG(false, i, i, false, true, false, IsFile);    // 마크찾기
                            }
                        }
                        catch (Exception ex)
                        {
                            ;
                        }
                        if (res)
                            mDebugCalcVisionCount[iBuf]++;
                    }
                }
                else
                {
                    for (i = ci; i < ce; i += cstep)    //  Skip 0 ~ 59
                    {
                        if (i == 0)
                            continue;

                        if (m__G.mbSuddenStop[0])   //  연산도 중단함.
                            break;

                        if (IsFile)     //  파일 분석 : FineCOG 내부에서 영상 로딩 → OMM 설정 → 축소 순서로 처리 ( main 방식 )
                            res = m__G.oCam[cam].FineCOG(false, i, iBuf, false, true, false, IsFile, evaluateFidScore: IsFile);    // 마크찾기
                        else
                        {
                            mFAL.ResizeSourceImg(i, i);
                            mFAL.ResizeSourceImg2(i, i);
                            res = m__G.oCam[cam].StaticFineCOG(false, i, i, false, true, false, IsFile);    // 마크찾기
                        }
                        if (res)
                            mDebugCalcVisionCount[iBuf]++;
                    }
                }
            }
            catch (Exception ex)
            {
                //MessageBox.Show(ex.ToString());
                m__G.fManage.AddViewLog(ex.ToString() + "\r\n");
            }
            mb_FinishCalcVision[iBuf] = true;
        }


        private void ScanFOV()
        {
            int Cam = m_FocusedLED;
            int l_OrgROIV_min = v_OrgROIV_min[Cam];

            //label6.Text = "Live On";
            m__G.oCam[0].LiveA();

            if (m__G.mCamCount > 1)
                m__G.oCam[1].LiveA();

            int i = 1;
            for (; i < 1069 - v_OrgROIV_height[Cam]; i += 10)
            {
                v_OrgROIV_min[Cam] = i;
                tbVsnLog.Text = "X " + v_OrgROIH_min[Cam] + "-" + (v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam]) + ": Y " + v_OrgROIV_min[Cam] + "-" + (v_OrgROIV_min[Cam] + v_OrgROIV_height[Cam]) + "\r\n";
                SetNewROIXY(Cam, v_OrgROIH_min[Cam], (v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam]), v_OrgROIV_min[Cam], (v_OrgROIV_min[Cam] + v_OrgROIV_height[Cam]));
                Thread.Sleep(30);
            }
            for (; i > 10; i -= 10)
            {
                v_OrgROIV_min[Cam] = i;
                tbVsnLog.Text = "X " + v_OrgROIH_min[Cam] + "-" + (v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam]) + ": Y " + v_OrgROIV_min[Cam] + "-" + (v_OrgROIV_min[Cam] + v_OrgROIV_height[Cam]) + "\r\n";
                SetNewROIXY(Cam, v_OrgROIH_min[Cam], (v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam]), v_OrgROIV_min[Cam], (v_OrgROIV_min[Cam] + v_OrgROIV_height[Cam]));
                Thread.Sleep(30);
            }
            v_OrgROIV_min[Cam] = l_OrgROIV_min;
            tbVsnLog.Text = "X " + v_OrgROIH_min[Cam] + "-" + (v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam]) + ": Y " + v_OrgROIV_min[Cam] + "-" + (v_OrgROIV_min[Cam] + v_OrgROIV_height[Cam]) + "\r\n";
            SetNewROIXY(Cam, v_OrgROIH_min[Cam], (v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam]), v_OrgROIV_min[Cam], (v_OrgROIV_min[Cam] + v_OrgROIV_height[Cam]));
        }

        private void btnLEDDOWN_R_Click(object sender, EventArgs e)
        {
        }

        private void btnLEDUP_R_Click(object sender, EventArgs e)
        {
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            ResetMasterTiltPanel();
            //m__G.fManage.ManualToPlot();
            if (!bHaltLive)
                GrabHalt();

            cbContinuosMode.Checked = false;
            cbSaveNthImg.Checked = false;
            IsLiveCropStop = true;
            bThreadManualFindMarks = false;
            VisibleAdmin(false);

            this.Hide();
            if (MyOwner.m_bAdmin)
            {
                MyOwner.ShowAdminMode();
            }
            else
            {
                MyOwner.ShowOperatorMode();
            }
        }

        private void rbLED1_CheckedChanged(object sender, EventArgs e)
        {
            if (rbLED1.Checked)
            {
                m_FocusedLED = 1;
            }
        }

        private void rbLED2_CheckedChanged(object sender, EventArgs e)
        {
            if (rbLED2.Checked)
            {
                m_FocusedLED = 0;

            }

        }

        private void rbLED3_CheckedChanged(object sender, EventArgs e)
        {
        }

        private void rbLED4_CheckedChanged(object sender, EventArgs e)
        {
        }

        private void btnLoadUnloadAll_Click(object sender, EventArgs e)
        {
            if (!mSocketLoaded[0])
            {
                if (F_Main.MachineType == (int)MachineType.Master)
                {
                    string tmpstr = "01LD";
                    m__G.fManage.PC2SendData("VBC", tmpstr, tmpstr.Length, 2);
                }
                m__G.fGraph.socket_IN(0);
                mSocketLoaded[0] = true;
                if (m__G.mCamCount > 1)
                {
                    m__G.fGraph.socket_IN(1);
                    mSocketLoaded[1] = true;
                }
            }
            else
            {
                if (F_Main.MachineType == (int)MachineType.Master)
                {
                    string tmpstr = "01UD";
                    m__G.fManage.PC2SendData("VBC", tmpstr, tmpstr.Length, 2);
                }
                m__G.fGraph.socket_OUT(0);
                mSocketLoaded[0] = false;
                if (m__G.mCamCount > 1)
                {
                    m__G.fGraph.socket_OUT(1);
                    mSocketLoaded[1] = false;
                }
            }
        }

        private void btnFailLED1_Click(object sender, EventArgs e)
        {
            if (m__G.mChannelCount < 2)
                return;
            m__G.fGraph.mDriverIC.SetFailLED(0, true);
            Thread.Sleep(1000);
            m__G.fGraph.mDriverIC.SetFailLED(0, false);
        }

        private void btnFailLED2_Click(object sender, EventArgs e)
        {
            if (m__G.mChannelCount < 2)
                return;
            m__G.fGraph.mDriverIC.SetFailLED(1, true);
            Thread.Sleep(1000);
            m__G.fGraph.mDriverIC.SetFailLED(1, false);
        }

        private void btnFailLED3_Click(object sender, EventArgs e)
        {

        }

        private void btnFailLED4_Click(object sender, EventArgs e)
        {

        }

        public void LEDMarkCheck()
        {
            m_bLEDMarkCheck = true;

            int i = 0;
            while (m_bLEDMarkCheck)
            {
                if ((i % 2) == 0)
                    m__G.fGraph.Drive_LED(0, mLEDcurrent[0]);
                else
                    m__G.fGraph.Drive_LED(0, 0);
                if (m__G.mChannelCount > 1)
                {
                    if (((i / 2) % 2) == 0)
                        m__G.fGraph.Drive_LED(1, mLEDcurrent[1]);
                    else
                        m__G.fGraph.Drive_LED(1, 0);
                }

                if (m__G.mCamCount > 1)
                {
                    if (((i / 4) % 2) == 0)
                        m__G.fGraph.Drive_LED(2, mLEDcurrent[2]);
                    else
                        m__G.fGraph.Drive_LED(2, 0);

                    if (((i / 8) % 2) == 0)
                        m__G.fGraph.Drive_LED(3, mLEDcurrent[3]);
                    else
                        m__G.fGraph.Drive_LED(3, 0);
                }

                Thread.Sleep(100);
                i++;
            }
            m__G.fGraph.Drive_LED(0, 0);
            if (m__G.mChannelCount > 1)
                m__G.fGraph.Drive_LED(1, 0);
            if (m__G.mCamCount > 1)
            {
                m__G.fGraph.Drive_LED(2, 0);
                m__G.fGraph.Drive_LED(3, 0);
            }
        }

        private void btnLoadUnloadL_Click(object sender, EventArgs e)
        {
            if (m_FocusedLED > 1)
            {
                m_FocusedLED = 0;
            }

            int port = m_FocusedLED / 2;
            if (!mSocketLoaded[port])
            {
                m__G.fGraph.socket_IN(port);
                mSocketLoaded[port] = true;
                mDoneWriteRun = false;
            }
            else
            {
                m__G.fGraph.socket_OUT(port);
                mSocketLoaded[port] = false;
                mDoneWriteRun = false;
            }

        }
        public int saveCount = 0;
        private void btnReadRom_Click(object sender, EventArgs e)
        {
            CalibrationRomReadForm.Open(this, m__G, camID0, () => F_Main.isTesting || motorizedMeasurementRun);
        }

        private void btnAllLEDOn_Click(object sender, EventArgs e)
        {
            if (!m_bAllLEDOn)
            {
                if (F_Main.MachineType == (int)MachineType.Master)
                {
                    string tmpstr = "02ON";
                    m__G.fManage.PC2SendData("VBC", tmpstr, tmpstr.Length, 2);
                }
                m__G.mDoingStatus = "Checking Vision";

                //  CSH035 적용 시 
                m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
                m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));

                m_bAllLEDOn = true;

                btnAllLEDOn.ForeColor = Color.White;
            }
            else
            {
                if (F_Main.MachineType == (int)MachineType.Master)
                {
                    string tmpstr = "02OF";
                    m__G.fManage.PC2SendData("VBC", tmpstr, tmpstr.Length, 2);
                }
                //m__G.oCam[0].GrabA();
                //if (m__G.mCamCount > 1)
                //    m__G.oCam[1].GrabA();

                //  TZAF 검사기 적용 시
                //m__G.fGraph.mDriverIC.SetLEDpowers(0, 0, m__G.mCamCount);

                //  CSH035 적용 시 
                m__G.fGraph.Drive_LEDs(0, 0);

                //m__G.fVision.SetOrgExposure(0);
                //if (m__G.mCamCount > 1)
                //    m__G.fVision.SetOrgExposure(1);
                m_bAllLEDOn = false;
                btnAllLEDOn.ForeColor = Color.SlateGray;
                m__G.mDoingStatus = "IDLE";
                m__G.mIDLEcount = 0;
            }
        }
        public int MeasureTXTY(ref double[] l_StrokeL, ref double[] l_StrokeR, ref double[] l_YawL, ref double[] l_YawR, ref double[] l_PitchL, ref double[] l_PitchR)
        {
            double[] sYaw = new double[4];
            double[] sPitch = new double[4];
            double[] cx = new double[8];
            double[] cy = new double[8];
            double[] sYaw2 = new double[4];
            double[] sPitch2 = new double[4];
            double[] cx2 = new double[8];
            double[] cy2 = new double[8];
            int res0 = 0;

            m__G.oCam[0].GrabA();

            MILlib.mFAL.ResizeSourceImg(0, 0);
            MILlib.mFAL.ResizeSourceImg2(0, 0);
            m__G.oCam[0].StaticFineCOG(true, 0, 0);

            return res0;
        }

        public void ToViet(bool IsToViet = true)
        {
            if (IsToViet)
            {
                btnBack.Text = "lùi lại sau";
                btnLive2.Text = "Video trực tiếp";
                btnHalt2.Text = "tạm dừng lại";
                btnClear1.Text = "khởi tạo";
                btnOISXReplay.Text = "phát lại X";
                btnOISXStepReplay.Text = "phát lại Step X";
                btnAllLEDOn.Text = "All LED OnOff";
                btnFOVUp.Text = "lên FOV";
                btnFOVLeft.Text = "Bên trái FOV";
                btnFOVRight.Text = "bên phải FOV";
                btnFOVDown.Text = "phía dưới FOV";
                btnFindMarks.Text = "tìm kiếm Marks";
                //btnSetAbsZero.Text = "đặt số không with Master Spl";

                rbLED1.Text = "Bên trái LED";
                rbLED2.Text = "bên phải LED";
            }
            else
            {
                btnBack.Text = "Back";
                btnLive2.Text = "Live";
                btnHalt2.Text = "Halt";
                btnClear1.Text = "Clear";
                btnOISXReplay.Text = "X Replay";
                btnOISXStepReplay.Text = "AF Step Replay	";
                btnAllLEDOn.Text = "All LED OnOff";
                btnFOVUp.Text = "FOV Up";
                btnFOVLeft.Text = "FOV Right";
                btnFOVRight.Text = "FOV Left";
                btnFOVDown.Text = "FOV Down";
                btnFindMarks.Text = "Find Marks";
                //btnSetAbsZero.Text = "Set Zero with Master Spl";

                rbLED1.Text = "LED Left";
                rbLED2.Text = "LED Right";
            }
        }


        private void button1_Click(object sender, EventArgs e)
        {
            if (tbImgNumber.Text == "")
            {
                MessageBox.Show("Please input the image number!");
                return;
            }

            MILlib.mFAL.LoadFMICandidate();

            int imgIndex = Convert.ToInt16(tbImgNumber.Text);

            if (imgIndex == 0)
            {
                MILlib.mFAL.RecoverFromBackupFMI();
                MILlib.mFAL.BackupFMI();
            }
            m__G.mFAL.mCandidateIndex = 0;
            ChangeFiducialMark(0);


            string strtmp = NthMeasure(imgIndex);

            strtmp += "\r\n" + imgIndex.ToString() + "\t";
            for (int i = 0; i < 12; i++)
            {
                if (m__G.oCam[0].mAzimuthPts[imgIndex][i].X == 0) continue;
                strtmp += m__G.oCam[0].mAzimuthPts[imgIndex][i].X.ToString("F3") + "\t" + m__G.oCam[0].mAzimuthPts[imgIndex][i].Y.ToString("F3") + "\t";
            }
            strtmp += ">\t";
            for (int i = 0; i < 5; i++)
                strtmp += m__G.oCam[0].m_sMRinstant[i].mMTF.ToString("F0") + "\t";

            tbInfo.Text += strtmp + "\r\n";/*+ m__G.oCam[0].mGrabAbsTiming[imgIndex].ToString("F5")*/

            tbInfo.SelectionStart = tbInfo.Text.Length;
            tbInfo.ScrollToCaret();

            int nextFrame = 0;
            if (rb1step.Checked)
                nextFrame = imgIndex + 1;
            else
                nextFrame = imgIndex + 5;
            //if (nextFrame < 0)
            //    nextFrame = 0;

            tbImgNumber.Text = nextFrame.ToString();
        }

        public string NthMeasure(int imgIndex, bool bAccu = false)
        {
            //if ((m__G.fGraph.mAF_FrameCount-1) < imgIndex) return;

            double[] sYaw = new double[4];
            double[] sPitch = new double[4];
            double[] cx = new double[8];
            double[] cy = new double[8];

            double[] strokeL = new double[2];
            double[] yawL = new double[2];
            double[] pitchL = new double[2];

            double[] strokeR = new double[2];
            double[] yawR = new double[2];
            double[] pitchR = new double[2];
            System.Drawing.Point lptLT = new System.Drawing.Point(0, 0);
            System.Drawing.Point lptRB = new System.Drawing.Point(0, 0);

            //long nFound = 0;

            if (!bAccu)
            {
                m__G.oCam[0].DrawClear();
            }

            m__G.oCam[0].mTrgBufLength = m__G.oCam[0].mTargetTriggerCount;
            //tbVsnLog.Text += "Target Length = " + m__G.oCam[0].mTrgBufLength.ToString();
            m__G.oCam[0].DispCommonImage(imgIndex);

            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    if (!bAccu)
                        tbVsnLog.Text = "";
                });
            }
            else
            {
                if (!bAccu)
                    tbVsnLog.Text = "";
            }

            //tbVsnLog.Text += "Target Length = " + m__G.oCam[0].mTrgBufLength.ToString();
            bool IsShow = cbSaveNthImg.Checked;

            m__G.oCam[0].mMatroxMsg = "";
            //m__G.oCam[0].DispCommonImage(imgIndex);


            //m__G.oCam[0].ResizeGrab(imgIndex);

            if (IsShow)
            {
                string fileName = m__G.m_RootDirectory + "\\Result\\RawData\\ImgAna\\";
                if (!Directory.Exists(fileName))
                    Directory.CreateDirectory(fileName);

                //string compressedFileName = fileName + "c" + imgIndex.ToString() + ".bmp";
                fileName += "Ana" + imgIndex.ToString() + ".bmp";
                m__G.oCam[0].SaveGrabbedImage(imgIndex, fileName);
                //m__G.oCam[0].SaveCompressedImage(imgIndex, compressedFileName);
            }

            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    if (tbBreakIndex.Text.Length > 0)
                        MILlib.mFAL.mBreakIndex = int.Parse(tbBreakIndex.Text);
                });
            }
            else
            {
                if (tbBreakIndex.Text.Length > 0)
                    MILlib.mFAL.mBreakIndex = int.Parse(tbBreakIndex.Text);
            }

            if (MILlib.mFAL.mBreakIndex == imgIndex)
                IsShow = cbSaveNthImg.Checked;

            mFAL.ResizeSourceImg(imgIndex, imgIndex);
            mFAL.ResizeSourceImg2(imgIndex, imgIndex);

            if (imgIndex == 0)
                m__G.oCam[0].StaticFineCOG(true, imgIndex, imgIndex, IsShow, true, true);// ref sYaw, ref sPitch, ref cx, ref cy, ref nFound, cbSaveNthImg.Checked , 0, m__G.sModelName);   // 마크찾기
            else
                m__G.oCam[0].StaticFineCOG(false, imgIndex, imgIndex, IsShow, true, true);// ref sYaw, ref sPitch, ref cx, ref cy, ref nFound, cbSaveNthImg.Checked , 0, m__G.sModelName);   // 마크찾기

            //for (int p = 0; p < 12; p++)
            //{
            //    //if (p == 4) strtmp += "\r\n";
            //    //strtmp += cx[p].ToString("F3") + "\t" + cy[p].ToString("F3") + " \t";
            //    if (m__G.oCam[0].mAzimuthPts[imgIndex][p].X < 1) continue;

            //    lptLT.X = (int)(m__G.oCam[0].mAzimuthPts[imgIndex][p].X - 5);
            //    lptLT.Y = (int)(m__G.oCam[0].mAzimuthPts[imgIndex][p].Y - 5);
            //    lptRB.X = (int)(m__G.oCam[0].mAzimuthPts[imgIndex][p].X + 5);
            //    lptRB.Y = (int)(m__G.oCam[0].mAzimuthPts[imgIndex][p].Y + 5);
            //    m__G.oCam[0].DrawDCBox(lptLT, lptRB, Brushes.Red);
            //}
            string strtmp = m__G.oCam[0].mMatroxMsg;

            UpdateSubMarkView();

            return strtmp;
        }

        private void radioButton10Step_CheckedChanged(object sender, EventArgs e)
        {
            if (radioButton10Step.Checked)
                m_FovStep = 10;

        }

        private void radioButton1Step_CheckedChanged(object sender, EventArgs e)
        {
            if (radioButton1Step.Checked)
                m_FovStep = 1;

        }

        private void cbSaveNthImg_CheckedChanged(object sender, EventArgs e)
        {

        }

        public void Process_AutoLED(bool IsFlipped = false)
        {

            double[] sPitch = new double[4];
            double[] sYaw = new double[4];
            double[] cx = new double[4];
            double[] cy = new double[4];

            double[] strokeL = new double[4];
            double[] yawL = new double[4];
            double[] pitchL = new double[4];
            double[] refBin = new double[4];
            double leftBin = 0;
            double rightBin = 0;

            //long nFound = 0;

            double Lpower = 2.63;
            double Rpower = 2.63;
            int limit = 16;
            while (limit-- > 0)
            {
                m__G.oCam[0].DrawClear();
                if (m__G.mCamCount > 1)
                {
                    m__G.oCam[1].DrawClear();
                }

                m__G.fGraph.Drive_LED(0, Lpower);
                if (m__G.mCamCount > 1)
                    m__G.fGraph.Drive_LED(1, Rpower);

                Thread.Sleep(20);

                if (m__G.mCamCount > 1)
                    m__G.oCam[1].GrabA(1);

                m__G.oCam[0].GrabA(1);
                m__G.fGraph.Drive_LEDs(0, 0);

                refBin = new double[4];
                m__G.oCam[0].GetRefBrightness(cx, cy, ref refBin);

                leftBin = (refBin[0] + refBin[1]) / 2.0;
                rightBin = (refBin[2] + refBin[3]) / 2.0;
                tbVsnLog.Text += Lpower.ToString("F2") + " - " + leftBin.ToString("F3") + " : " + Rpower.ToString("F2") + " - " + rightBin.ToString("F3") + "\r\n";
                if (!IsFlipped)
                {
                    if (leftBin < 23 && Lpower < 2.78)
                        Lpower += 0.01;
                    if (rightBin < 23 && Rpower < 2.78)
                        Rpower += 0.01;
                }
                else
                {
                    if (leftBin < 23 && Rpower < 2.78)
                        Rpower += 0.01;
                    if (rightBin < 23 && Lpower < 2.78)
                        Lpower += 0.01;
                }

                if (leftBin > 23 && rightBin > 23)
                    break;

                if (Lpower > 2.74 && Rpower > 2.74)
                    break;
            }
            tbVsnLog.Text += "Auto LED Power : " + Lpower.ToString("F2") + "\t" + Rpower.ToString("F2") + "\r\n";
        }

        private void button4_Click(object sender, EventArgs e)
        {

        }


        private void btnUptoNthMeasure_Click(object sender, EventArgs e)
        {
            UptoNthMeasure();
        }

        public void ChangeFiducialMark(int mID)
        {
            System.Drawing.Point[] markPos = null;

            if (mID != 0)
            {
                //m__G.mFAL.GetDefaultMarkPosOnPanel(out markPos);
                m__G.oCam[0].SetStdMarkPos(ref mStdMarkPos, Global.mMergeImgWidth, Global.mMergeImgHeight);
                m__G.mFAL.SetMarkNorm();
            }
            else
            {
                m__G.mFAL.SetDefaultMarkNorm();
            }
        }
        public void UptoNthMeasure(int extfrmCnt = 0)
        {
            int imgIndex = 0;
            try
            {
                if (extfrmCnt == 0)
                    imgIndex = Convert.ToInt16(tbImgNumber.Text);
            }
            catch
            {
                MessageBox.Show("Input Correct Image Number, Then Retry.");
                return;
            }

            string strtmp = "";
            tbInfo.Text = "";
            if (tbMaxThread.Text.Length > 0)
                m__G.mMaxThread = int.Parse(tbMaxThread.Text);

            if (tbBreakIndex.Text.Length > 0)
                MILlib.mFAL.mBreakIndex = int.Parse(tbBreakIndex.Text);

            if (cbCompatibility.Checked == true)
                MILlib.mFAL.mCheckCompatibility = true;
            else
                MILlib.mFAL.mCheckCompatibility = false;

            MILlib.mFAL.LoadFMICandidate();

            MILlib.mFAL.BackupFMI();
            //MILlib.mFAL.mFastMode = m__G.m_bEulerRotation;   //  FastMode 에서는 계단(튐)현상이 나타나므로 사용하지 않기로 함. 2023.2.23

            long beginTime = 0;
            long endTime = 0;
            long lTimerFrequency = 0;
            SupremeTimer.QueryPerformanceFrequency(ref lTimerFrequency);

            double sx = 0;
            double sy = 0;
            double sz = 0;
            double tx = 0;
            double ty = 0;
            double tz = 0;
            
            double pommx = 0;
            double pommy = 0;
            double pommz = 0;
            double pommtx = 0;
            double pommty = 0;
            double pommtz = 0;

            double pscsX = 0;
            double pscsY = 0;
            double psctX = 0;
            double psctY = 0;
            
            double minscale = 180 / Math.PI * 60;                           //  rad to min
            double umscale = 5.5 / Global.LensMag;                           //  rad to min

            SetDefaultMarkConfig(false);

            int lmaxThread = 20;// m__G.mMaxThread;
            int frmCnt = m__G.oCam[0].mTargetTriggerCount;

            //tbVsnLog.Text += "Target Trigger Count = " + frmCnt.ToString() + "\r\n";

            m__G.mbSuddenStop[0] = false;
            m__G.oCam[0].SetTriggeredframeCount(frmCnt);
            m__G.oCam[0].SetSaveLostMarkFrame(false);
            if (extfrmCnt == 0)
            {
                if (imgIndex > m__G.oCam[0].mTargetTriggerCount)
                    imgIndex = m__G.oCam[0].mTargetTriggerCount;
            }
            else
                imgIndex = frmCnt;


            bool IsShow = cbSaveNthImg.Checked;

            int numFMIcandidate = m__G.mFAL.GetNumFMICandidate();
            //System.Drawing.Point[] markPos = null;
            strtmp = "";
            string[] strGrp = new string[2] { "conc", "Std" };
            for (int ci = 0; ci < numFMIcandidate; ci++)
            //for (int ci = 0; ci < 1; ci++)
            {
                //////////////////////////////////////////////////////////////
                /////   모델 2개 추적하기위한 모델 변경 관련 코드
                //////////////////////////////////////////////////////////////
                ///

                //Save 위치 변경

                for (int findex = 0; findex < imgIndex; findex++)
                {
                    if (IsShow)
                    {
                        string fileName = m__G.m_RootDirectory + "\\Result\\RawData\\ImgAna\\";
                        if (!Directory.Exists(fileName))
                            Directory.CreateDirectory(fileName);

                        fileName += "Ana" + findex.ToString() + ".bmp";
                        m__G.oCam[0].SaveGrabbedImage(findex, fileName);
                    }
                }

                m__G.mFAL.mCandidateIndex = ci;
                ChangeFiducialMark(ci);

                if (ci != 0)
                    m__G.mFAL.mFZM.mbCompY = ci;
                else
                    m__G.mFAL.mFZM.mbCompY = 0;

                SupremeTimer.QueryPerformanceCounter(ref beginTime);
                m__G.fVision.ProcessVisionData(imgIndex, lmaxThread);
                SupremeTimer.QueryPerformanceCounter(ref endTime);
                double ellapsedTime = (endTime - beginTime) / (double)(lTimerFrequency);

                strtmp = strGrp[ci % 2] + "#\tLed\tX\tY\tZ\tTX\tTY\tTZ\tX1\tY1\tX2\tY2\tX3\tY3\tX4\tY4\tX5\tY5";
                if (!m__G.m_bPseudoOMM)
                    strtmp += "\tSubNX\tSubNY\tSubSX\tSubSY\tSubEX\tSubEY";
                for (int findex = 0; findex < imgIndex; findex++)
                {
                    //if (IsShow)
                    //{
                    //    string fileName = m__G.m_RootDirectory + "\\Result\\RawData\\ImgAna\\";
                    //    if (!Directory.Exists(fileName))
                    //        Directory.CreateDirectory(fileName);

                    //    fileName += "Ana" + findex.ToString() + ".bmp";
                    //    m__G.oCam[0].SaveGrabbedImage(findex, fileName);
                    //}

                    //strtmp += "\r\n" + findex.ToString() + "\t" + m__G.oCam[0].mAvgLED[findex].ToString("F3") + "\t";
                    strtmp += "\r\n" + findex.ToString() + "\t" + m__G.oCam[0].mGrabAbsTiming[findex].ToString("F5") + "\t";

                    sx = m__G.oCam[0].mC_pX[findex] * umscale;
                    sy = m__G.oCam[0].mC_pY[findex] * umscale;
                    sz = m__G.oCam[0].mC_pZ[findex] * umscale;
                    tx = m__G.oCam[0].mC_pTX[findex] * minscale;
                    ty = m__G.oCam[0].mC_pTY[findex] * minscale;
                    tz = m__G.oCam[0].mC_pTZ[findex] * minscale;

                    pommx = m__G.oCam[0].mPOMM_X[findex] * umscale;
                    pommy = m__G.oCam[0].mPOMM_Y[findex] * umscale;
                    pommz = m__G.oCam[0].mPOMM_Z[findex] * umscale;
                    pommtx = m__G.oCam[0].mPOMM_TX[findex] * minscale;
                    pommty = m__G.oCam[0].mPOMM_TY[findex] * minscale;
                    pommtz = m__G.oCam[0].mPOMM_TZ[findex] * minscale;

                    pscsX = m__G.oCam[0].mPOMM_sX[findex];
                    pscsY = m__G.oCam[0].mPOMM_sY[findex];
                    psctX = m__G.oCam[0].mPOMM_tX[findex];
                    psctY = m__G.oCam[0].mPOMM_tY[findex];

                    strtmp += sx.ToString("F2") + "\t" + sy.ToString("F2") + "\t" + sz.ToString("F2") + "\t" + tx.ToString("F2") + "\t" + ty.ToString("F2") + "\t" + tz.ToString("F2") + "\t";
                    if (!m__G.m_bPseudoOMM)
                    {
                        for (int i = 0; i < 12; i++)
                        {
                            if (m__G.oCam[0].mAzimuthPts[findex][i].X == 0) continue;
                            strtmp += m__G.oCam[0].mAzimuthPts[findex][i].X.ToString("F3") + "\t" + m__G.oCam[0].mAzimuthPts[findex][i].Y.ToString("F3") + "\t";
                        }
                        //  보조마크 N, S, E ( 검출 실패값도 그대로 기록 )
                        for (int i = 0; i < 3; i++)
                            strtmp += m__G.oCam[0].mSubMarkPts[findex][i].X.ToString("F3") + "\t" + m__G.oCam[0].mSubMarkPts[findex][i].Y.ToString("F3") + "\t";
                    }
                    else
                    {
                        strtmp += pommx.ToString("F2") + "\t" + pommy.ToString("F2") + "\t" + pommz.ToString("F2") + "\t" + pommtx.ToString("F2") + "\t" + pommty.ToString("F2") + "\t" + pommtz.ToString("F2") + "\t";
                        strtmp += pscsX.ToString("F3") + "\t" + pscsY.ToString("F3") + "\t" + psctX.ToString("F3") + "\t" + psctY.ToString("F3") + "\t";
                    }
                    if (findex % 100 == 99)
                    {
                        if (ci == 0)
                        {
                            tbInfo.Text += strtmp;
                        }
                        else
                        {
                            tbVsnLog.Text += strtmp;
                        }
                        strtmp = "";
                    }
                }
                tbInfo.Text += strtmp + "\r\n" + ellapsedTime.ToString("F3") + "sec";
            }

            m__G.mFAL.mCandidateIndex = 0;
            ChangeFiducialMark(0);
            MILlib.mFAL.RecoverFromBackupFMI();

            tbInfo.SelectionStart = tbInfo.Text.Length;
            tbInfo.ScrollToCaret();
            //tbImgNumber.Text = (imgIndex + 1).ToString();
        }

        public bool mDoneWriteRun = false;


        private void btnFOVUp_MouseDown(object sender, MouseEventArgs e)
        {
            btnFOVUp.BackgroundImage = global::CSH030Ex.Properties.Resources.ArrU2;

            SpeedLevel speedLevel;

            if (radioButton10Step.Checked)
            {
                speedLevel = SpeedLevel.Fast; // Fast
            }
            else if (radioButton1Step.Checked)
            {
                speedLevel = SpeedLevel.Normal; // Normal
            }
            else if (radioButtonSlowStep.Checked)
            {
                speedLevel = SpeedLevel.Slow;   // Slow
            }
            else
            {
                return;
            }

            if (mbMotorizedStage)
            {
                if (cbZaxis.Checked)
                {
                    MotorJogRun(Axis.Z, false, speedLevel);   // Z
                }
                else if (cbTiltAxis.Checked)
                {
                    MotorJogRun(Axis.TX, true, speedLevel);   // TX
                }
                else if (cbRaxis.Checked)
                {
                    MotorJogRun(Axis.TZ, true, speedLevel);   // TZ
                }
                else
                {
                    MotorJogRun(Axis.Y, true, speedLevel);   // Y
                }
            }
        }

        private void btnFOVUp_MouseUp(object sender, MouseEventArgs e)
        {
            btnFOVUp.BackgroundImage = global::CSH030Ex.Properties.Resources.ArrU;
            if (mbMotorizedStage)
            {
                //MotorJogStop();

                if (cbZaxis.Checked)
                {
                    MotorJogStop(Axis.Z);
                }
                else if (cbTiltAxis.Checked)
                {
                    MotorJogStop(Axis.TX);
                }
                else if (cbRaxis.Checked)
                {
                    MotorJogStop(Axis.TZ);
                }
                else
                {
                    MotorJogStop(Axis.Y);
                }
            }
        }

        private void btnFOVLeft_MouseDown(object sender, MouseEventArgs e)
        {
            btnFOVLeft.BackgroundImage = global::CSH030Ex.Properties.Resources.ArrL2;
            SpeedLevel speedLevel;

            if (radioButton10Step.Checked)
            {
                speedLevel = SpeedLevel.Fast; // Fast
            }
            else if (radioButton1Step.Checked)
            {
                speedLevel = SpeedLevel.Normal; // Normal
            }
            else if (radioButtonSlowStep.Checked)
            {
                speedLevel = SpeedLevel.Slow;   // Slow
            }
            else
            {
                return;
            }


            if (mbMotorizedStage)
            {
                if (cbTiltAxis.Checked)
                {
                    MotorJogRun(Axis.TY, false, speedLevel);   // TY
                }
                else if (cbRaxis.Checked)
                {
                    MotorJogRun(Axis.TZ, false, speedLevel);  // TZ
                }
                else
                {
                    MotorJogRun(Axis.X, true, speedLevel);   // X
                }
            }
        }

        private void btnFOVLeft_MouseUp(object sender, MouseEventArgs e)
        {
            btnFOVLeft.BackgroundImage = global::CSH030Ex.Properties.Resources.ArrL;
            if (mbMotorizedStage)
            {
                //MotorJogStop();

                if (cbTiltAxis.Checked)
                {
                    MotorJogStop(Axis.TY);
                }
                else if (cbRaxis.Checked)
                {
                    MotorJogStop(Axis.TZ);
                }
                else
                {
                    MotorJogStop(Axis.X);
                }
            }
        }

        private void btnFOVDown_MouseDown(object sender, MouseEventArgs e)
        {
            btnFOVDown.BackgroundImage = global::CSH030Ex.Properties.Resources.ArrD2;

            SpeedLevel speedLevel;

            if (radioButton10Step.Checked)
            {
                speedLevel = SpeedLevel.Fast; // Fast
            }
            else if (radioButton1Step.Checked)
            {
                speedLevel = SpeedLevel.Normal; // Normal
            }
            else if (radioButtonSlowStep.Checked)
            {
                speedLevel = SpeedLevel.Slow;   // Slow
            }
            else
            {
                return;
            }


            if (mbMotorizedStage)
            {

                if (cbZaxis.Checked)
                {
                    MotorJogRun(Axis.Z, true, speedLevel);  // Z
                }
                else if (cbTiltAxis.Checked)
                {
                    MotorJogRun(Axis.TX, false, speedLevel);  // TX
                }
                else if (cbRaxis.Checked)
                {
                    MotorJogRun(Axis.TZ, false, speedLevel);  // TZ
                }
                else
                {
                    MotorJogRun(Axis.Y, false, speedLevel);  // Y
                }

            }
        }

        private void btnFOVDown_MouseUp(object sender, MouseEventArgs e)
        {
            btnFOVDown.BackgroundImage = global::CSH030Ex.Properties.Resources.ArrD;
            if (mbMotorizedStage)
            {
                // MotorJogStop();

                if (cbZaxis.Checked)
                {
                    MotorJogStop(Axis.Z);
                }
                else if (cbTiltAxis.Checked)
                {
                    MotorJogStop(Axis.TX);
                }
                else if (cbRaxis.Checked)
                {
                    MotorJogStop(Axis.TZ);
                }
                else
                {
                    MotorJogStop(Axis.Y);
                }
            }
        }

        private void btnFOVRight_MouseDown(object sender, MouseEventArgs e)
        {

            btnFOVRight.BackgroundImage = global::CSH030Ex.Properties.Resources.ArrR2;

            SpeedLevel speedLevel;

            if (radioButton10Step.Checked)
            {
                speedLevel = SpeedLevel.Fast; // Fast
            }
            else if (radioButton1Step.Checked)
            {
                speedLevel = SpeedLevel.Normal; // Normal
            }
            else if (radioButtonSlowStep.Checked)
            {
                speedLevel = SpeedLevel.Slow;   // Slow
            }
            else
            {
                return;
            }


            if (mbMotorizedStage)
            {
                if (cbTiltAxis.Checked)
                {
                    MotorJogRun(Axis.TY, true, speedLevel);   // TY
                }
                else if (cbRaxis.Checked)
                {
                    MotorJogRun(Axis.TZ, true, speedLevel);   // TZ
                }
                else
                {
                    MotorJogRun(Axis.X, false, speedLevel);   // X
                }
            }
        }

        private void btnFOVRight_MouseUp(object sender, MouseEventArgs e)
        {
            btnFOVRight.BackgroundImage = global::CSH030Ex.Properties.Resources.ArrR;
            if (mbMotorizedStage)
            {
                if (cbTiltAxis.Checked)
                {
                    MotorJogStop(Axis.TY);
                }
                else if (cbRaxis.Checked)
                {
                    MotorJogStop(Axis.TZ);
                }
                else
                {
                    MotorJogStop(Axis.X);
                }
            }
        }

        private void button9_Click(object sender, EventArgs e)
        {

        }

        private void button10_Click(object sender, EventArgs e)
        {

        }

        private void button8_Click(object sender, EventArgs e)
        {
            if (tbImgNumber.Text == "")
            {
                MessageBox.Show("Please input the image number!");
                return;
            }

            MILlib.mFAL.LoadFMICandidate();

            int imgIndex = Convert.ToInt16(tbImgNumber.Text);

            if (imgIndex == 0)
            {
                MILlib.mFAL.RecoverFromBackupFMI();
                MILlib.mFAL.BackupFMI();
            }

            string strtmp = NthMeasure(imgIndex);
            strtmp += "\r\n" + imgIndex.ToString() + "\t";
            for (int i = 0; i < 12; i++)
            {
                if (m__G.oCam[0].mAzimuthPts[imgIndex][i].X == 0) continue;
                strtmp += m__G.oCam[0].mAzimuthPts[imgIndex][i].X.ToString("F3") + "\t" + m__G.oCam[0].mAzimuthPts[imgIndex][i].Y.ToString("F3") + "\t";
            }

            tbInfo.Text += strtmp;

            tbInfo.SelectionStart = tbVsnLog.Text.Length;
            tbInfo.ScrollToCaret();

            int nextFrame = 0;
            if (rb1step.Checked)
                nextFrame = imgIndex - 1;
            else
                nextFrame = imgIndex - 5;
            if (nextFrame < 0)
                nextFrame = 0;

            tbImgNumber.Text = nextFrame.ToString();
        }
        private void btnMouseEnter(object sender, EventArgs e)
        {
            Button lbtn = (Button)sender;
            if (lbtn.Text.Contains("Replay"))
                lbtn.BackgroundImage = Properties.Resources.BtnLightBlueP;
            else if (lbtn.TabIndex == 139 || lbtn.TabIndex == 442 || lbtn.TabIndex == 339 || lbtn.TabIndex == 123 || lbtn.TabIndex == 131 || lbtn.TabIndex == 132 || lbtn.TabIndex == 137 || lbtn.TabIndex == 238 || lbtn.TabIndex == 279 || lbtn.TabIndex == 280 || lbtn.TabIndex == 345 || lbtn.TabIndex == 348 || lbtn.TabIndex / 2 == 210 || lbtn.TabIndex == 346 || lbtn.TabIndex == 422 || lbtn.Text.Contains("Scale"))
                lbtn.BackgroundImage = Properties.Resources.BtnLightBlueP;
            else if (lbtn.Text.Contains("N'th") || lbtn.Text.Contains("Mark") || lbtn.Text.Contains("Meas") || lbtn.Text.Contains("Noise"))
                lbtn.BackgroundImage = Properties.Resources.BtnMP;
            else if (lbtn.TabIndex == 440 || lbtn.TabIndex == 456)
                lbtn.BackgroundImage = Properties.Resources.BtnGP;
            else
                lbtn.BackgroundImage = Properties.Resources.BtnKP;
        }
        private void btnMouseHover(object sender, EventArgs e)
        {
            Button lbtn = (Button)sender;
            if (lbtn.Text.Contains("Replay"))
                lbtn.BackgroundImage = Properties.Resources.BtnLightBlueN;
            else if (lbtn.TabIndex == 139 || lbtn.TabIndex == 442 || lbtn.TabIndex == 339 || lbtn.TabIndex == 123 || lbtn.TabIndex == 131 || lbtn.TabIndex == 132 || lbtn.TabIndex == 137 || lbtn.TabIndex == 238 || lbtn.TabIndex == 279 || lbtn.TabIndex == 280 || lbtn.TabIndex == 345 || lbtn.TabIndex == 348 || lbtn.TabIndex / 2 == 210 || lbtn.TabIndex == 346 || lbtn.TabIndex == 422 || lbtn.Text.Contains("Scale"))
                lbtn.BackgroundImage = Properties.Resources.BtnLightBlueN;
            else if (lbtn.Text.Contains("N'th") || lbtn.Text.Contains("Mark") || lbtn.Text.Contains("Meas") || lbtn.Text.Contains("Noise"))
                lbtn.BackgroundImage = Properties.Resources.BtnMN;
            else if (lbtn.TabIndex == 440 || lbtn.TabIndex == 456)
                lbtn.BackgroundImage = Properties.Resources.BtnGN;
            else
                lbtn.BackgroundImage = Properties.Resources.BtnKN;
        }
        private void btnMouseEnter(object sender, MouseEventArgs e)
        {
            Button lbtn = (Button)sender;
            if (lbtn.Text.Contains("Replay"))
                lbtn.BackgroundImage = Properties.Resources.BtnLightBlueP;
            else if (lbtn.TabIndex == 139 || lbtn.TabIndex == 442 || lbtn.TabIndex == 339 || lbtn.TabIndex == 123 || lbtn.TabIndex == 131 || lbtn.TabIndex == 132 || lbtn.TabIndex == 137 || lbtn.TabIndex == 238 || lbtn.TabIndex == 279 || lbtn.TabIndex == 280 || lbtn.TabIndex == 345 || lbtn.TabIndex == 348 || lbtn.TabIndex / 2 == 210 || lbtn.TabIndex == 346 || lbtn.TabIndex == 422 || lbtn.Text.Contains("Scale"))
                lbtn.BackgroundImage = Properties.Resources.BtnLightBlueP;
            else if (lbtn.Text.Contains("N'th") || lbtn.Text.Contains("Mark") || lbtn.Text.Contains("Meas") || lbtn.Text.Contains("Noise"))
                lbtn.BackgroundImage = Properties.Resources.BtnMP;
            else if (lbtn.TabIndex == 440 || lbtn.TabIndex == 456)
                lbtn.BackgroundImage = Properties.Resources.BtnGP;
            else
                lbtn.BackgroundImage = Properties.Resources.BtnKP;
        }
        private void btnMouseHover(object sender, MouseEventArgs e)
        {
            Button lbtn = (Button)sender;
            if (lbtn.Text.Contains("Replay"))
                lbtn.BackgroundImage = Properties.Resources.BtnLightBlueN;
            else if (lbtn.TabIndex == 139 || lbtn.TabIndex == 442 || lbtn.TabIndex == 339 || lbtn.TabIndex == 123 || lbtn.TabIndex == 131 || lbtn.TabIndex == 132 || lbtn.TabIndex == 137 || lbtn.TabIndex == 238 || lbtn.TabIndex == 279 || lbtn.TabIndex == 280 || lbtn.TabIndex == 345 || lbtn.TabIndex == 348 || lbtn.TabIndex / 2 == 210 || lbtn.TabIndex == 346 || lbtn.TabIndex == 422 || lbtn.Text.Contains("Scale"))
                lbtn.BackgroundImage = Properties.Resources.BtnLightBlueN;
            else if (lbtn.Text.Contains("N'th") || lbtn.Text.Contains("Mark") || lbtn.Text.Contains("Meas") || lbtn.Text.Contains("Noise"))
                lbtn.BackgroundImage = Properties.Resources.BtnMN;
            else if (lbtn.TabIndex == 440 || lbtn.TabIndex == 456)
                lbtn.BackgroundImage = Properties.Resources.BtnGN;
            else
                lbtn.BackgroundImage = Properties.Resources.BtnKN;
        }

        private void btnAutoLearn_Click(object sender, EventArgs e)
        {
            if (m__G.mFAL == null)
            {
                return;
            }
            m__G.mFAL.Show();
            m__G.mFAL.BringToFront();
            m__G.mFAL.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            //mFAL.Size = new Size(1920, 1045);
            m__G.mFAL.Location = new System.Drawing.Point(0, 0);

            Thread ThreadWaitFALConfirmed = new Thread(() => WaitFALConfirmed());
            ThreadWaitFALConfirmed.Start();

        }
        private void WaitFALConfirmed()
        {
            m__G.mDoingStatus = "Model Configuration";

            while (true)
            {
                Thread.Sleep(50);
                if (m__G.mFAL.mbConfirmed)
                    break;
            }
            m__G.mFAL.mbConfirmed = false;

            m__G.oCam[0].ResetModelScale(1.0 / m__G.mFAL.mModelScale);
            m__G.mDoingStatus = "Checking Vision";
        }
        private void button11_Click(object sender, EventArgs e)
        {
            m__G.oCam[0].HaltA();
            m__G.mDoingStatus = "Checking Vision";

            m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
            m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
            //cbContinuosMode.Checked = true;
            Thread.Sleep(100);

            if (tbFrameToGrab.Text.Length > 0)
                m__G.oCam[0].mTargetTriggerCount = Convert.ToInt32(tbFrameToGrab.Text);
            else
                m__G.oCam[0].mTargetTriggerCount = 1000;

            if (m__G.oCam[0].mTargetTriggerCount > 15000)
                m__G.oCam[0].mTargetTriggerCount = 15000;

            m__G.oCam[0].mRequestedTriggerCount = m__G.oCam[0].mTargetTriggerCount;
            m__G.oCam[0].dAFZM_FrameCount = m__G.oCam[0].mTargetTriggerCount;
            m__G.oCam[0].mTrgBufLength = m__G.oCam[0].mTargetTriggerCount;

            for (int mi = 0; mi < 5; mi++)
                m__G.oCam[0].mMarkPosRes[mi] = new FAutoLearn.FZMath.Point2D[15000];

            m__G.mbSuddenStop[0] = true;
            //MessageBox.Show("m__G.mbSuddenStop[0] = true in button11()");
            int lgrabbedFrame = 0;
            double frameRate = 0;

            //SetOrgExposure(0);

            if (cbContinuosMode.Checked)
            {
                tbVsnLog.Text += "Target Trigger Count = " + m__G.oCam[0].mTargetTriggerCount.ToString();
                for (int i = 0; i < m__G.oCam[0].mTargetTriggerCount; i++)
                    m__G.oCam[0].GrabB(i, true);
                
                m__G.fGraph.Drive_LEDs(0, 0);

                tbGrabbedFrame.Text = m__G.oCam[0].mTargetTriggerCount.ToString();
                label10.Text = " ~ frame/sec";
                //m__G.fVision.SetOrgExposure(0);
                m__G.mDoingStatus = "IDLE";
                m__G.mIDLEcount = 0;

                tbVsnLog.Text = "Continuous Mode Grab.\r\n";
                tbVsnLog.SelectionStart = tbVsnLog.Text.Length;
                tbVsnLog.ScrollToCaret();
                return;
            }


            //m__G.oCam[0].mFinishVisionData = true;
            m__G.oCam[0].mFinishVisionData = false;
            m__G.oCam[0].ResetDataBuffer();
            m__G.fVision.SetDefaultMarkConfig(false);
            m__G.oCam[0].PrepareFineCOG();
            m__G.oCam[0].PointTo6DMotion(-1, m__G.fVision.mStdMarkPos);  //  초기 세팅한 절대좌표 기준으로 좌표값이 추출되도록 한다.

            m__G.oCam[0].ExternalTriggerOrg(ref frameRate, ref lgrabbedFrame);
            m__G.oCam[0].mFinishVisionData = false;

            m__G.fGraph.Drive_LEDs(0, 0);

            tbGrabbedFrame.Text = lgrabbedFrame.ToString();
            tbImgNumber.Text = m__G.oCam[0].mTargetTriggerCount.ToString();
            label10.Text = frameRate.ToString("F1") + " frame/sec";

            //m__G.fVision.SetOrgExposure(0);
            m__G.mDoingStatus = "IDLE";
            m__G.mIDLEcount = 0;

            //string lstr = "";
            //for (int i = 0; i < lgrabbedFrame; i++)
            //    lstr += m__G.oCam[0].mGrabAbsTiming[i].ToString("F4") + "\r\n";

            //tbVsnLog.Text = lstr;

            string strtmp = "";
            double umscale = 5.5 / Global.LensMag;                           //  rad to min
            double minscale = 180 / Math.PI * 60;                           //  rad to min

            for (int findex = 0; findex < m__G.oCam[0].mTargetTriggerCount; findex++)
            {
                //if (IsShow)
                //{
                //    string fileName = m__G.m_RootDirectory + "\\Result\\RawData\\ImgAna\\";
                //    if (!Directory.Exists(fileName))
                //        Directory.CreateDirectory(fileName);

                //    fileName += "Ana" + findex.ToString() + ".bmp";
                //    m__G.oCam[0].SaveGrabbedImage(findex, fileName);
                //}

                //strtmp += "\r\n" + findex.ToString() + "\t" + m__G.oCam[0].mAvgLED[findex].ToString("F3") + "\t";
                strtmp += "\r\n" + findex.ToString() + "\t";

                double sx = m__G.oCam[0].mC_pX[findex] * umscale;
                double sy = m__G.oCam[0].mC_pY[findex] * umscale;
                double sz = m__G.oCam[0].mC_pZ[findex] * umscale;
                double tx = m__G.oCam[0].mC_pTX[findex] * minscale;
                double ty = m__G.oCam[0].mC_pTY[findex] * minscale;
                double tz = m__G.oCam[0].mC_pTZ[findex] * minscale;

                double pommx = m__G.oCam[0].mPOMM_X[findex] * umscale;
                double pommy = m__G.oCam[0].mPOMM_Y[findex] * umscale;
                double pommz = m__G.oCam[0].mPOMM_Z[findex] * umscale;
                double pommtx = m__G.oCam[0].mPOMM_TX[findex] * minscale;
                double pommty = m__G.oCam[0].mPOMM_TY[findex] * minscale;
                double pommtz = m__G.oCam[0].mPOMM_TZ[findex] * minscale;

                double pscsX = m__G.oCam[0].mPOMM_sX[findex];
                double pscsY = m__G.oCam[0].mPOMM_sY[findex];
                double psctX = m__G.oCam[0].mPOMM_tX[findex];
                double psctY = m__G.oCam[0].mPOMM_tY[findex];

                strtmp += sx.ToString("F2") + "\t" + sy.ToString("F2") + "\t" + sz.ToString("F2") + "\t" + tx.ToString("F2") + "\t" + ty.ToString("F2") + "\t" + tz.ToString("F2") + "\t";
                if (!m__G.m_bPseudoOMM)
                {
                    for (int i = 0; i < 12; i++)
                    {
                        if (m__G.oCam[0].mAzimuthPts[findex][i].X == 0) continue;
                        strtmp += m__G.oCam[0].mAzimuthPts[findex][i].X.ToString("F3") + "\t" + m__G.oCam[0].mAzimuthPts[findex][i].Y.ToString("F3") + "\t";
                    }
                    //  보조마크 N, S, E ( 검출 실패값도 그대로 기록 )
                    for (int i = 0; i < 3; i++)
                        strtmp += m__G.oCam[0].mSubMarkPts[findex][i].X.ToString("F3") + "\t" + m__G.oCam[0].mSubMarkPts[findex][i].Y.ToString("F3") + "\t";
                }
                else
                {
                    strtmp += pommx.ToString("F2") + "\t" + pommy.ToString("F2") + "\t" + pommz.ToString("F2") + "\t" + pommtx.ToString("F2") + "\t" + pommty.ToString("F2") + "\t" + pommtz.ToString("F2") + "\t";
                    strtmp += pscsX.ToString("F3") + "\t" + pscsY.ToString("F3") + "\t" + psctX.ToString("F3") + "\t" + psctY.ToString("F3") + "\t";
                }
            }
            tbVsnLog.Text += strtmp;
            tbVsnLog.SelectionStart = tbInfo.Text.Length;
            tbVsnLog.ScrollToCaret();

        }


        //private void button13_Click(object sender, EventArgs e)
        //{
        //    m__G.oCam[0].ClearDisp();
        //    m__G.oCam[0].DrawClear();
        //    if (m__G.mCamCount > 1)
        //    {
        //        m__G.oCam[1].ClearDisp();
        //        m__G.oCam[1].DrawClear();
        //    }

        //    //button13.Enabled = false;

        //    Thread ThreadReplayL = new Thread(() => Process_TriggerReplay(0));
        //    ThreadReplayL.Start();
        //    //m_replayIndex = 0;
        //}
        //public void Process_TriggerReplay(int num)
        //{
        //    int max = m__G.oCam[0].dAFZM_FrameCount;
        //    for (int n = 0; n < max; n++)
        //    {
        //        m__G.oCam[0].BufCopy2Disp_TRG(n);
        //    }
        //    //button13.Enabled = true;
        //}

        private void tbVsnLog_TextChanged(object sender, EventArgs e)
        {

        }

        //private void button2_Click(object sender, EventArgs e)
        //{
        //    m__G.fGraph.Drive_LEDs(mLEDcurrent[0], mLEDcurrent[1]);
        //    m__G.fVision.SetOrgExposure(0);

        //    SupremeTimer.QueryPerformanceFrequency(ref m__G.TimerFrequency);

        //    long startTime = 0;
        //    long endTime = 0;
        //    double Ellapsed = 0;

        //    SupremeTimer.QueryPerformanceCounter(ref startTime);
        //    double[] avgBin = new double[1000];
        //    for (int i = 0; i < 1000; i++)
        //    {
        //        m__G.oCam[0].GrabA(i);
        //        m__G.oCam[0].GetAvgBin(i, ref avgBin[i]);
        //    }

        //    m__G.fGraph.Drive_LEDs(0, 0);
        //    SupremeTimer.QueryPerformanceCounter(ref endTime);
        //    Ellapsed = 1000000 * (endTime - startTime) / (double)(m__G.TimerFrequency);
        //    string lstr = "";
        //    for (int i = 0; i < 1000; i++)
        //        lstr += avgBin[i].ToString("F3") + "\r\n";

        //    tbVsnLog.Text = lstr;
        //    tbVsnLog.Text += "Ellapsed " + Ellapsed.ToString("F0") + "usec " + mLEDcurrent[0].ToString("F2") + " " + mLEDcurrent[1].ToString("F2") + "\r\n";
        //    tbVsnLog.SelectionStart = tbVsnLog.Text.Length;
        //    tbVsnLog.ScrollToCaret();
        //}

        bool mStopMonitorMTF = false;
        //private void btnMonitorMTF_Click(object sender, EventArgs e)
        //{
        //    if (btnMonitorMTF.Text == "Stop Monitor MTF")
        //    {
        //        mStopMonitorMTF = true;
        //        btnMonitorMTF.Text = "Monitor MTF";
        //        ChartMTF.Hide();
        //        m__G.mDoingStatus = "IDLE";
        //        m__G.mIDLEcount = 0;

        //    }
        //    else
        //    {
        //        mStopMonitorMTF = false;
        //        btnMonitorMTF.Text = "Stop Monitor MTF";
        //        ChartMTF.Show();
        //        Thread threadMonitorMTF = new Thread(() => MonitorMTF());
        //        threadMonitorMTF.Start();
        //        m__G.mDoingStatus = "Checking Vision";
        //    }
        //}
        double[][] mSeriesMTF = new double[12][];

        //public void MonitorMTF()
        //{
        //    for (int i = 0; i < 12; i++)
        //        mSeriesMTF[i] = new double[1000];

        //    int waitTime = 0;
        //    while (true)
        //    {
        //        if (m__G.fVision.mLoaded)
        //            break;
        //        Thread.Sleep(200);
        //        if (waitTime++ > 50)
        //        {
        //            if (InvokeRequired)
        //            {
        //                BeginInvoke((MethodInvoker)delegate
        //                {
        //                    mStopMonitorMTF = true;
        //                    btnMonitorMTF.Text = "Monitor MTF";
        //                });
        //            }
        //            return;
        //        }
        //    }
        //    waitTime = 0;
        //    while (true)
        //    {
        //        if (MILlib.mFAL.mFAutoLearnLoaded)
        //            break;
        //        Thread.Sleep(200);
        //        if (waitTime++ > 50)
        //        {
        //            if (InvokeRequired)
        //            {
        //                BeginInvoke((MethodInvoker)delegate
        //                {
        //                    mStopMonitorMTF = true;
        //                    btnMonitorMTF.Text = "Monitor MTF";
        //                });
        //            }
        //            return;
        //        }
        //    }
        //    //m__G.fVision.SetOrgExposure(0);

        //    int index = 0;
        //    //int cindex = 0;
        //    int effFrameCount = 0;
        //    bool[] res = new bool[12] { true, true, true, true, true, true, true, true, true, true, true, true };
        //    Thread[] threadRealTimeVisionData = new Thread[12];

        //    m__G.oCam[0].GrabA_User(0);
        //    m__G.oCam[0].FineCOG(true, 0, 0);
        //    index++;
        //    //int oldindex = 0;
        //    //int indexThread = 0;
        //    int updatePlot = 0;
        //    long lTimerFrequency = 0;
        //    SupremeTimer.QueryPerformanceFrequency(ref lTimerFrequency);

        //    //double lRealTimeUnit = 8.0 / 500.0;    //  Default Value
        //    double[] maMTF = new double[7];
        //    while (!mStopMonitorMTF)
        //    {
        //        int indexNow = index % 12;
        //        int index9999 = index % 1000 + 1;

        //        m__G.oCam[0].GrabB(3000);

        //        if (mStopMonitorMTF)
        //            break;

        //        m__G.oCam[0].FineMTF(false, index9999, 0);

        //        updatePlot++;
        //        //    //  MTF 그래프를 그리기 위해 측정된 데이터를 그래프 버퍼에 복사해준다.
        //        //if (index < 1000)
        //        //{
        //        //    for (int i = 0; i < 12; i++)
        //        //        Array.Copy(m__G.oCam[0].mBufMTF[i], 0, mSeriesMTF[i], 0, index);
        //        //}
        //        //else
        //        //{
        //        //    //Array.Copy(m__G.oCam[0].mC_pX, index9999, mStroke[0], 0, 1000 - (index9999));
        //        //    for (int i = 0; i < 12; i++)
        //        //        Array.Copy(m__G.oCam[0].mBufMTF[i], index9999, mSeriesMTF[i], 0, 1000 - (index9999));

        //        //}

        //        for (int i = 0; i < 6; i++)
        //            maMTF[i] += m__G.oCam[0].mBufMTF[i][index9999];

        //        if (mStopMonitorMTF)
        //            break;

        //        if (updatePlot % 20 == 1)
        //        {
        //            if (InvokeRequired)
        //            {
        //                BeginInvoke((MethodInvoker)delegate
        //                {
        //                    //PlotChartMTF(effFrameCount);
        //                    string lstr = "";
        //                    for (int i = 0; i < 6; i++)
        //                    {
        //                        lstr += maMTF[i].ToString("F0") + "\t";
        //                        maMTF[6] += maMTF[i];
        //                    }

        //                    tbVsnLog.Text += lstr + "\t" + maMTF[6].ToString("F0") + "\r\n";
        //                    tbVsnLog.SelectionStart = tbVsnLog.Text.Length;
        //                    tbVsnLog.ScrollToCaret();
        //                    for (int i = 0; i < 7; i++)
        //                        maMTF[i] = 0;

        //                });
        //            }
        //        }
        //        Thread.Sleep(1);
        //        if (mStopMonitorMTF)
        //            break;

        //        index++;
        //        if (effFrameCount < 1000)
        //            effFrameCount++;
        //        else
        //            effFrameCount = 1000;

        //    }
        //    m__G.fGraph.Drive_LEDs(0, 0);
        //    MILlib.mFAL.RecoverFromBackupFMI();
        //    m__G.oCam[0].dAFZM_FrameCount = index % 1000;
        //    m__G.mbSuddenStop[0] = false;
        //}

        //public void PlotChartMTF(int frameCnt)
        //{
        //    if (ChartMTF.InvokeRequired)
        //    {
        //        ChartMTF.Invoke(new MethodInvoker(delegate ()
        //        {
        //            _PlotChartMTF(frameCnt);
        //        }));
        //    }
        //    else
        //        _PlotChartMTF(frameCnt);
        //    //ChartMTF
        //}
        //public void _PlotChartMTF(int frameCnt)
        //{
        //    ChartMTF.Series.Clear();


        //    if (frameCnt == 0)
        //    {
        //        ChartMTF.Series.Add("Default");
        //        ChartMTF.Series[0].Points.AddXY(1, 0);
        //        return;
        //    }
        //    for (int i = 0; i < frameCnt; i++)
        //    {
        //        for (int which = 0; which < 12; which++)
        //        {
        //            if (mSeriesMTF[which][i] == 0) continue;
        //            ChartMTF.Series[0].Points.AddXY(i / 1000.0, mSeriesMTF[which][i]); //  FWD
        //        }
        //    }
        //    ChartMTF.ChartAreas[0].AxisX.Minimum = 0;
        //    ChartMTF.ChartAreas[0].AxisX.Maximum = (frameCnt / 1000.0);
        //    ChartMTF.ChartAreas[0].AxisX.Interval = 0.1;
        //    ChartMTF.ChartAreas[0].AxisY.Minimum = 0;
        //    ChartMTF.ChartAreas[0].AxisY.Maximum = 1;
        //    ChartMTF.ChartAreas[0].AxisY.Interval = 0.1;

        //    ChartMTF.Titles.Clear();
        //    ChartMTF.Titles.Add("MTF");


        //}
        private void button4_Click_1(object sender, EventArgs e)
        {

            ScaleNOpticalRotation();

        }
        public void ScaleNOpticalRotation()
        {

            double scaleTop = 0;
            double scaleSide = 0;
            double rotTop = 0;
            double rotSide = 0;

            if (!m__G.oCam[0].FineCOG(true, 0, 0))
            {
                tbVsnLog.Text += "fail to detect marks.\r\n";
            }
            else
            {
                //  획득된 마크 좌표와, 마크모델에 저장되어있는 실측마크좌표를 이용해 Scale 을 구하고 \\DoNotTouch\\ScaleNOpticalR.txt 에 저장한다.
                m__G.oCam[0].FindScaleNOpticalRotation(0, m__G.m_RootDirectory + "\\DoNotTouch\\ScaleNOpticalR.txt");
                m__G.oCam[0].GetScaleNOpticalR(ref scaleTop, ref scaleSide, ref rotTop, ref rotSide);
                //  Master Mockup 의 설계치 기준으로 Scale 및 광학계 회전각도를 계산한다.

                string lstr = "";
                lstr += "Scale Top\t" + scaleTop.ToString("F4") + "\r\n";
                lstr += "Scale Side\t" + scaleSide.ToString("F4") + "\r\n";
                lstr += "Rotation Top\t" + rotTop.ToString("F4") + "\r\n";
                lstr += "Rotation Side\t" + rotSide.ToString("F4") + "\r\n";

                tbVsnLog.Text += lstr;
            }
            tbVsnLog.SelectionStart = tbVsnLog.Text.Length;
            tbVsnLog.ScrollToCaret();
        }

        bool[] mb_FinishCalcVision = new bool[30];
        public int[] mDebugCalcVisionCount = new int[30];
        public string mFidScoreFrame0Log = "FidScore(4) = -100.000 [State=NotEvaluated]";
        public double mFidScoreFrame0 = -100; // 0번 프레임 평가 완료 전 기본값.
        //  saveAuxTXTY : R_C 에서만 true ( AUXTXTY 파일이 없으면 0번 프레임으로 생성 ), 그 외에는 파일이 없으면 0번 프레임 기준으로 임시 적용
        //  evalFidScore : Grab to Find Marks 로그 표시용으로만 0번 프레임 FidScore 평가 ( R_C 등 측정에서는 평가하지 않음, R_O 는 별도로 Grab 하여 평가 )
        public double ProcessVisionData(int count, int HowManyThread = 10 /* Max 16 */, bool IsFile = false, bool saveAuxTXTY = false, bool evalFidScore = false)
        {
            if (m__G.mbSuddenStop[0])   //  연산 시작도 안함.
            {
                m__G.oCam[0].mFinishVisionData = true;  //  맞다
                return 0;
            }

            m__G.oCam[0].mFinishVisionData = false;
            double ltime = 0;
            long lTimerFrequency = 1000;
            long startTime = 0;
            long endTime = 0;
            SupremeTimer.QueryPerformanceCounter(ref startTime);

            m__G.oCam[0].PrepareFineCOG();
            m__G.oCam[0].PointTo6DMotion(-1, mStdMarkPos);  //  초기 세팅한 절대좌표 기준으로 좌표값이 추출되도록 한다.

            // evalFidScore 인 경우 0번 프레임(보조 기준 재계산 포함)만 FidScore 평가.
            if (evalFidScore)
            {
                mFidScoreFrame0Log = "FidScore(4) = -100.000 [State=NotEvaluated]";
                mFidScoreFrame0 = -100;    // 평가 완료 전에는 이전 검사 점수를 사용하지 않음.
                MILlib.mFAL.mFiducialSuitabilityRecord = -100;
            }
            MILlib.mFAL.mFZM.mFiducialSuitabilityCheck = evalFidScore;
            try
            {
                bool auxRef = m__G.oCam[0].mUseSubMarkOffset && !LoadAuxTXTY();
                m__G.oCam[0].mbGrabInitial = auxRef;
                if (IsFile)     //  파일 분석 : FineCOG 내부에서 영상 로딩 → OMM 설정 → 축소 순서로 처리 ( main 방식 )
                    m__G.oCam[0].FineCOG(true, 0, 0, false, true, false, IsFile, evaluateFidScore: IsFile);    // 마크찾기
                else
                {
                    mFAL.ResizeSourceImg(0, 0);
                    mFAL.ResizeSourceImg2(0, 0);
                    m__G.oCam[0].StaticFineCOG(true, 0, 0, false, true, false, IsFile);    // 마크찾기
                }
                m__G.oCam[0].mbGrabInitial = false;
                if (auxRef && !ApplyAuxTXTY(saveAuxTXTY))
                {
                    //  0번 프레임 검출 실패 시 Default 로 다시 계산
                    if (IsFile)
                        m__G.oCam[0].FineCOG(true, 0, 0, false, true, false, IsFile, evaluateFidScore: IsFile);
                    else
                        m__G.oCam[0].StaticFineCOG(true, 0, 0, false, true, false, IsFile);
                }
                if (evalFidScore)
                {
                    mFidScoreFrame0 = MILlib.mFAL.mFiducialSuitabilityRecord;
                    mFidScoreFrame0Log = m__G.oCam[0].GetFiducialScoreLog(0);
                }
            }
            finally
            {
                // 후속 프레임의 단일/병렬 처리 전에 평가 해제. 예외 발생 시에도 복구.
                MILlib.mFAL.mFZM.mFiducialSuitabilityCheck = false;
                m__G.oCam[0].mbGrabInitial = false;
            }
            if(!m__G.m_bHideAllGraph) m__G.fManage.AddViewLog(string.Format("FineCOG 0\r\n"));
            if (count < HowManyThread)
            {
                mb_FinishCalcVision[0] = false;
                mDebugCalcVisionCount[0] = 0;
                if (count > 1)
                {
                    CalcVisionData(0, 0, count, 1, 0, IsFile);
                }
                mb_FinishCalcVision[0] = true;
                m__G.oCam[0].mFinishVisionData = true;    //  맞다
                SupremeTimer.QueryPerformanceFrequency(ref lTimerFrequency);
                SupremeTimer.QueryPerformanceCounter(ref endTime);
                ltime = (endTime - startTime) / (double)(lTimerFrequency);
                return ltime;
            }


            Task[] Task_CalcVisionData = new Task[HowManyThread];

            //int halfCnt = count / 2;
            //int lastIndx = count - 1;
            //int halfThread = HowManyThread / 2;
            //HowManyThread = halfThread * 2;

            List<int> taskIndices = new List<int>();
            List<int> lastImgIndex = new List<int>();
            for (int i = 0; i < HowManyThread; i++)
            {
                mb_FinishCalcVision[i] = false;
                mDebugCalcVisionCount[i] = 0;
                //mb_FinishCalcVision[halfThread + i] = false;
                //mDebugCalcVisionCount[halfThread + i] = 0;

                taskIndices.Add(i);
                //lastImgIndex.Add(lastIndx - i);
            }

            if (HowManyThread <= 1)
                CalcVisionData(0, 0, count, 1, 1, IsFile);
            else
            {
                if (!m__G.m_bHideAllGraph) m__G.fManage.AddViewLog(string.Format("FineCOG Parallel\r\n"));

                Parallel.ForEach(taskIndices, taskIndex =>
                {
                    CalcVisionData(0, taskIndex, count, HowManyThread, taskIndex, IsFile);
                });
            }
            //m__G.oCam[0].StaticFineCOG(false, count-1, 0, false, true, false, IsFile);    // 마크찾기


            m__G.oCam[0].mFinishVisionData = true;   //  맞다

            SupremeTimer.QueryPerformanceFrequency(ref lTimerFrequency);
            SupremeTimer.QueryPerformanceCounter(ref endTime);
            ltime = (endTime - startTime) / (double)(lTimerFrequency);

            return ltime;
        }


        //public void CalcVisionData(int cam, int ci, int ce, int iBuf, out double[] dPosX, out double[] dPosY, out double[] dPosZ, out double[] dTX, out double[] dTY, out double[] dTZ)
        //{
        //    dPosX = new double[ce - ci];
        //    dPosY = new double[ce - ci];
        //    dPosZ = new double[ce - ci];
        //    dTX = new double[ce - ci];
        //    dTY = new double[ce - ci];
        //    dTZ = new double[ce - ci];
        //    int i = 0;
        //    mb_FinishCalcVision[iBuf] = false;
        //    try
        //    {
        //        for (i = ci; i < ce; i++)    //  Skip 0 ~ 59
        //            m__G.oCam[cam].FineCOG(i, iBuf, ref dPosX[i], ref dPosY[i], ref dPosZ[i], ref dTX[i], ref dTX[i], ref dTX[i]);    // 마크찾기

        //    }
        //    catch (Exception ex)
        //    {
        //        MessageBox.Show(ex.ToString());
        //    }
        //    mb_FinishCalcVision[iBuf] = true;
        //}

        private void cbContinuosMode_CheckedChanged(object sender, EventArgs e)
        {
            m__G.oCam[0].HaltA();

            btnLive2.Enabled = false;
            btnAllLEDOn.Enabled = false;
            btnLEDDOWN.Enabled = false;
            btnLEDUP.Enabled = false;
            btnHalt2.Enabled = false;
            button11.Enabled = false;
            cbContinuosMode.Enabled = false;

            if (cbContinuosMode.Checked)
                CameraReset(2, true);
            else
                CameraReset(2, false);

            btnLive2.Enabled = true;
            btnAllLEDOn.Enabled = true;
            btnLEDDOWN.Enabled = true;
            btnLEDUP.Enabled = true;
            btnHalt2.Enabled = true;
            button11.Enabled = true;
            cbContinuosMode.Enabled = true;

            ShowMemoryUsed();
        }

        public void ShowMemoryUsed()
        {
            Process currentProc = Process.GetCurrentProcess();
            long memoryUsed = currentProc.PrivateMemorySize64;
            tbVsnLog.Text += "Memory\t" + (memoryUsed / 1000000.0).ToString("F3") + "\tMB is used by the Application\r\n";
        }
        public void CameraReset(int grabgerType = 1, bool IsContinuous = true)
        {
            String[] strFileName = new string[2] { "", "" };
            //if (m__G.oCam[0].IsInit == true)
            //    m__G.oCam[0].Free();

            //m__G.oCam[0] = new MILlib(1.0);

            //Thread.Sleep(100);

            string strPath = m__G.m_RootDirectory + "\\RunData\\";
            int lHroi = (m__G.mHROI / 10) * 10;

            strFileName[0] = strPath + "Continuous_10tap_" + m__G.mVROI[1].ToString() + "_" + lHroi.ToString() + "R.dcf";
            strFileName[1] = strPath + "ExtTrg_10tap_" + m__G.mVROI[1].ToString() + "_" + lHroi.ToString() + "R.dcf";

            if (!File.Exists(strFileName[0]))
            {
                tbVsnLog.Text += strFileName[0] + " not found. Fail to change mode.";
                return;
            }


            string lSystemName = "M_SYSTEM_SOLIOS";
            if (grabgerType == 2)
                lSystemName = "M_SYSTEM_RADIENTEVCL";

            if (!m__G.m_bSwap)
            {
                //MessageBox.Show("Camera Normal");
                if (IsContinuous)
                {
                    BaslerCam[0].Parameters[PLCamera.TriggerMode].SetValue("Off");


                    m__G.oCam[0].ChangeDataFormat(0, strFileName[0]);
                    //m__G.oCam[0].Init(m__G.mVROI[0], m__G.mHROI, m__G.mVROIstep, 0, lSystemName, 0, 0, strFileName[0]);  //  COM4  
                    ChangeROIHeight(0, m__G.mVROI[0]);
                }
                else
                {
                    BaslerCam[0].Parameters[PLCamera.TriggerMode].SetValue("On");

                    m__G.oCam[0].ChangeDataFormat(0, strFileName[1]);
                    //m__G.oCam[0].Init(m__G.mVROI[0], m__G.mHROI, m__G.mVROIstep, 0, lSystemName, 0, 0, strFileName[1]);  //  COM4  
                    ChangeROIHeight(0, m__G.mVROI[0]);
                }
            }
            else
            {
                //MessageBox.Show("Camera Swapped");
                if (IsContinuous)
                {
                    BaslerCam[0].Parameters[PLCamera.TriggerMode].SetValue("Off");
                    m__G.oCam[0].ChangeDataFormat(0, strFileName[0]);
                    //m__G.oCam[0].Init(m__G.mVROI[0], m__G.mHROI, m__G.mVROIstep, 0, lSystemName, 1, 0, strFileName[0]);
                    ChangeROIHeight(0, m__G.mVROI[0]);
                }
                else
                {
                    BaslerCam[0].Parameters[PLCamera.TriggerMode].SetValue("On");

                    m__G.oCam[0].ChangeDataFormat(0, strFileName[1]);
                    //m__G.oCam[0].Init(m__G.mVROI[0], m__G.mHROI, m__G.mVROIstep, 0, lSystemName, 0, 0, strFileName[1]);  //  COM4  
                    ChangeROIHeight(0, m__G.mVROI[0]);
                }
            }
            //m__G.oCam[0].SelectWindow(panelCam0.Handle);

            //m__G.mFAL.Show();
            //m__G.mFAL.ShowMarkDGV();
            //m__G.mFAL.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            //m__G.mFAL.Location = new Point(0, 0);
            //m__G.mFAL.Hide();
        }

        private void btnFitFOV_Click(object sender, EventArgs e)
        {
            /////////////////////////////////////////////////////
            /////////////////////////////////////////////////////
            //  To Check Memory Leakage 
            //for ( int i=0; i< 100; i++)
            //{
            //    cbContinuosMode.Checked = true;
            //    Thread.Sleep(1000);
            //    while (btnGrab2.Enabled != true)
            //        Thread.Sleep(100);

            //    Thread.Sleep(500);

            //    cbContinuosMode.Checked = false;
            //    Thread.Sleep(1000);
            //    while (btnGrab2.Enabled != true)
            //        Thread.Sleep(100);

            //    Thread.Sleep(500);

            //}
            //return;
            /////////////////////////////////////////////////////
            /////////////////////////////////////////////////////


            //  960 - 360 continuous 모드로 변경한다
            //  여기서 각 마크의 위치를 찾는다. 
            //  마크 위치만 찾 Extract6D() 는 수행하지 않는다.
            //  마크 위치에 따라 FOV 위치가 342 pixel 상/하단에서 마진을 동일하게 가지도록 미세 조정한다.
            //  FOV DYOffet = YOffsetCur - YOffsetOld
            //  960 - 342 trigger mode 로 변경한다.
            Thread threadFitFOV = new Thread(() => FitFOV());
            threadFitFOV.Start();

        }

        public void FitFOV()
        {
            //  960 - 360 continuous 모드로 변경한다
            //  여기서 각 마크의 위치를 찾는다. 
            //  마크 위치만 찾 Extract6D() 는 수행하지 않는다.
            //  마크 위치에 따라 FOV 위치가 342 pixel 상/하단에서 마진을 동일하게 가지도록 미세 조정한다.
            //  FOV DYOffet = YOffsetCur - YOffsetOld
            //  960 - 342 trigger mode 로 변경한다.
            //  영상 획득해서 보여준다.

            if (InvokeRequired)
                BeginInvoke((MethodInvoker)delegate
                {
                    cbContinuosMode.Checked = true;
                    panelCam0.Size = new System.Drawing.Size(panelCam0.Size.Width, 627);
                });
            else
            {
                cbContinuosMode.Checked = true;
                panelCam0.Size = new System.Drawing.Size(panelCam0.Size.Width, 627);
            }

            Thread.Sleep(1000);

            m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
            m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
            Thread.Sleep(50);
            m__G.oCam[0].GrabB(0);

            MILlib.mFAL.ResizeSourceImg(0, 0);
            MILlib.mFAL.ResizeSourceImg2(0, 0);
            m__G.oCam[0].StaticFineCOG(true, 0, 0, true, false);

            string strtmp = "";

            List<double> markYtop = new List<double>();
            List<double> markYbtm = new List<double>();

            for (int i = 0; i < 12; i++)
            {
                if (m__G.oCam[0].mAzimuthPts[0][i].X == 0) continue;
                strtmp += m__G.oCam[0].mAzimuthPts[0][i].X.ToString("F3") + "\t" + m__G.oCam[0].mAzimuthPts[0][i].Y.ToString("F3") + "\t";


            }
            for (int i = 0; i < 12; i++)
            {
                for (int j = 0; j < MILlib.mFAL.mFidMarkSide.Count; j++)
                {
                    if (m__G.oCam[0].m_sMR[i].Azimuth == MILlib.mFAL.mFidMarkSide[j].Azimuth)
                    {
                        double ltop = m__G.oCam[0].m_sMR[i].pos.Y - MILlib.mFAL.mFidMarkSide[j].modelSize.Height / 2;
                        markYtop.Add(ltop);
                        double lbtm = m__G.oCam[0].m_sMR[i].pos.Y + MILlib.mFAL.mFidMarkSide[j].modelSize.Height / 2;
                        markYbtm.Add(lbtm);
                    }
                }

                for (int j = 0; j < MILlib.mFAL.mFidMarkTop.Count; j++)
                {
                    if (m__G.oCam[0].m_sMR[i].Azimuth == (MILlib.mFAL.mFidMarkTop[j].Azimuth + 8))
                    {
                        double lbtm = m__G.oCam[0].m_sMR[i].pos.Y + MILlib.mFAL.mFidMarkTop[j].modelSize.Height / 2;
                        markYbtm.Add(lbtm);
                    }
                }
            }
            double[] lmarkYtop = markYtop.ToArray();
            double[] lmarkYbtm = markYbtm.ToArray();
            Array.Sort(lmarkYtop);
            Array.Sort(lmarkYbtm);
            double ytop = lmarkYtop[0];
            double ybtm = lmarkYbtm[lmarkYbtm.Length - 1];

            //  영상 획득은 YROI = 360 pixel 으로 획득한 뒤 mVROI 에 맞춰서 FOV 를 이동한다.
            int fovShiftY = (int)((ytop - 10) / Math.Sin(40 / 180.0 * Math.PI) - (mVROI - ybtm - 10)) / 2;
            v_OrgROIV_min[0] += fovShiftY;
            ChangeROIYOffsetDeltaY(0, fovShiftY);
            SaveOrgROI(1);

            if (InvokeRequired)
                BeginInvoke((MethodInvoker)delegate
                {
                    tbInfo.Text += "FOV Shift Delta Y = " + fovShiftY.ToString() + "\r\n";
                    tbInfo.SelectionStart = tbInfo.Text.Length;
                    tbInfo.ScrollToCaret();
                    cbContinuosMode.Checked = false;
                    panelCam0.Size = new System.Drawing.Size(panelCam0.Size.Width, (int)(panelCam0.Size.Height * mVROI / 360.0));
                });
            else
            {
                tbInfo.Text += "FOV Shift Delta Y = " + fovShiftY.ToString() + "\r\n";
                tbInfo.SelectionStart = tbInfo.Text.Length;
                tbInfo.ScrollToCaret();
                cbContinuosMode.Checked = false;
                panelCam0.Size = new System.Drawing.Size(panelCam0.Size.Width, (int)(panelCam0.Size.Height * mVROI / 360.0));
            }

            Thread.Sleep(1000);

            m__G.oCam[0].GrabB(0);
            SaveOrgROI(1);
        }

        private void button5_Click(object sender, EventArgs e)
        {
            m__G.mDoingStatus = "Checking Vision";
            for (int i = 0; i < 50; i++)
                m__G.oCam[0].GrabB(i);



            m__G.oCam[0].CalcBackgroundNoise(0, 50, 0);

            StreamWriter wr = new StreamWriter(m__G.m_RootDirectory + "\\DoNotTouch\\BgNoise.csv");
            for (int i = 0; i < MILlib.nSizeX; i++)
                wr.WriteLine(m__G.oCam[0].mBackgroundNoise[i].ToString());
            wr.Close();

            wr = new StreamWriter(m__G.m_RootDirectory + "\\DoNotTouch\\BgNoiseY.csv");
            for (int i = 0; i < MILlib.nSizeY; i++)
                wr.WriteLine(m__G.oCam[0].mBackgroundNoiseY[i].ToString());
            wr.Close();
            m__G.mDoingStatus = "IDLE";
            m__G.mIDLEcount = 0;
        }
        public void LoadBackbroundNoise()
        {
            if (!File.Exists(m__G.m_RootDirectory + "\\DoNotTouch\\BgNoise.csv")) return;

            try
            {
                StreamReader rd = new StreamReader(m__G.m_RootDirectory + "\\DoNotTouch\\BgNoise.csv");
                string fullstr = rd.ReadToEnd();
                rd.Close();
                string[] eachLine = fullstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);

                m__G.oCam[0].mBackgroundNoise = new int[eachLine.Length];
                for (int i = 0; i < eachLine.Length; i++)
                    m__G.oCam[0].mBackgroundNoise[i] = byte.Parse(eachLine[i]);

            }
            catch (Exception e)
            {
                return;
            }
            if (!File.Exists(m__G.m_RootDirectory + "\\DoNotTouch\\BgNoiseY.csv")) return;

            try
            {
                StreamReader rd = new StreamReader(m__G.m_RootDirectory + "\\DoNotTouch\\BgNoiseY.csv");
                string fullstr = rd.ReadToEnd();
                rd.Close();
                string[] eachLine = fullstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);

                m__G.oCam[0].mBackgroundNoiseY = new int[eachLine.Length];
                for (int i = 0; i < eachLine.Length; i++)
                    m__G.oCam[0].mBackgroundNoiseY[i] = byte.Parse(eachLine[i]);

            }
            catch (Exception e)
            {
                return;
            }
            MILlib.mFAL.SetBackgroundNoise(m__G.oCam[0].mBackgroundNoise, m__G.oCam[0].mBackgroundNoiseY);
        }

        string[] mModelFileList = null;
        public void SetModelFileList(string[] flist)
        {
            mModelFileList = new string[flist.Length];
            for (int i = 0; i < flist.Length; i++)
            {
                mModelFileList[i] = flist[i];
            }
        }
        public void TransferModelFileList()
        {
            if (m__G == null)
                return;

            if (m__G.oCam[0] == null)
                return;

            if (MILlib.mFAL == null)
                return;

            MILlib.mFAL.SetFMICandidates(mModelFileList);
        }

        //private void button6_Click(object sender, EventArgs e)
        //{
        //    //  Default Mark Position
        //    System.Drawing.Point[] markPos = new System.Drawing.Point[6] {
        //        new System.Drawing.Point( 730, 78 ),
        //        new System.Drawing.Point( 234, 93 ),
        //        new System.Drawing.Point( 730, 255 ),
        //        new System.Drawing.Point( 234, 275 ),
        //        new System.Drawing.Point( 439, 294 ),
        //        new System.Drawing.Point( 532, 294 ) };

        //    m__G.oCam[0].DrawCSHCross(Brushes.OrangeRed);

        //    if (m__G.mFAL != null)
        //    {
        //        string markPosFile = m__G.mFAL.GetFileNameOfMarkPosOnPanel();
        //        if (File.Exists(markPosFile))
        //        {
        //            StreamReader sr = new StreamReader(markPosFile);
        //            string allLines = sr.ReadToEnd();
        //            sr.Close();
        //            List<System.Drawing.Point> mPos = new List<System.Drawing.Point>();
        //            string[] eachLine = allLines.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //            for (int i = 0; i < eachLine.Length; i++)
        //            {
        //                if (eachLine[i].Length < 3)
        //                    continue;
        //                string[] xypos = eachLine[i].Split(',');
        //                if (xypos.Length < 2)
        //                    continue;
        //                System.Drawing.Point lp = new System.Drawing.Point();
        //                lp.X = int.Parse(xypos[0]);
        //                lp.Y = int.Parse(xypos[1]);
        //                mPos.Add(lp);
        //            }
        //            if (mPos.Count > 0)
        //            {
        //                markPos = mPos.ToArray();
        //            }
        //        }
        //    }

        //    m__G.oCam[0].DrawMarkPos(Brushes.Lime, markPos);
        //}

        private void cbEnhancedLED_CheckedChanged(object sender, EventArgs e)
        {

        }

        public double ms_sinTheta = 0.64278761;    //  sin(40deg)
        public double[] ms_scaleX = new double[3] { 0, 1, 0 };
        public double[] ms_scaleY = new double[3] { 0, 1, 0 };
        public double[] ms_scaleZ = new double[3] { 0, 1, 0 };
        public double[] ms_scaleTX = new double[3] { 0, 1, 0 };
        public double[] ms_scaleTY = new double[3] { 0, 1, 0 };
        public double[] ms_scaleTZ = new double[3] { 0, 1, 0 };
        public double ms_EastViewYPscale = 1.0;
        public double[] ms_XtoYst = new double[3];
        public double[] ms_XtoZst = new double[3];
        public double[] ms_XtoTXst = new double[3];
        public double[] ms_XtoTYst = new double[3];
        public double[] ms_XtoTZst = new double[3];
        public double[] ms_YtoXst = new double[3];
        public double[] ms_YtoZst = new double[3];
        public double[] ms_YtoTXst = new double[3];
        public double[] ms_YtoTYst = new double[3];
        public double[] ms_YtoTZst = new double[3];
        public double[] ms_ZtoXst = new double[3];
        public double[] ms_ZtoYst = new double[3];
        public double[] ms_ZtoTXst = new double[3];
        public double[] ms_ZtoTYst = new double[3];
        public double[] ms_ZtoTZst = new double[3];
        public double[] ms_TXtoTYst = new double[3];
        public double[] ms_TXtoTZst = new double[3];
        public double[] ms_TYtoTXst = new double[3];
        public double[] ms_TYtoTZst = new double[3];
        public double[] ms_TZtoTXst = new double[3];
        public double[] ms_TZtoTYst = new double[3];
        public double[] ms_XJtoXst = new double[2];
        public double[] ms_YJtoYst = new double[2];
        public double[] ms_ZJtoZst = new double[2];
        public double[] ms_TZtoZst = new double[3];

        public double[] ms_Y1LUT = new double[14];
        public double[] ms_Y2LUT = new double[14];
        public double[] ms_Y3LUT = new double[14];

        public double[] ms_TXtoXst = new double[3];
        public double[] ms_TXtoYst = new double[3];
        public double[] ms_TXtoZst = new double[3];
        public double[] ms_TYtoXst = new double[3];
        public double[] ms_TYtoYst = new double[3];
        public double[] ms_TYtoZst = new double[3];

        public double[] ms_TZtoXst = new double[3];
        public double[] ms_TZtoYst = new double[3];

        public double[] ms_txSin = new double[1] { -2.0E-05 };
        public double[] ms_tySin = new double[1] {  4.0E-05 };
        public double[] ms_tzSin = new double[1] {  1.0E-05 };

        public double[] ms_txCos = new double[1] { 0 };
        public double[] ms_tyCos = new double[1] { 0 };
        public double[] ms_tzCos = new double[1] { 0 };

        public double[] ms_p45 = new double[4] { 0, 0, 0, 1 };
        public double[] ms_pTX = new double[4] { 0, 0, 0, 1 };
        //private void btnCalcScales_Click(object sender, EventArgs e)
        //{
        //    double rX_NtoS = 0;
        //    //double rY_NStoE = 0;
        //    double rY_dY = 0;
        //    double rZ_dZ = 0;

        //    double mX_NtoS = 0;
        //    double mYside_dY = 0;
        //    double mY_dY = 0;
        //    double mYside_dZ = 0;


        //    try
        //    {
        //        if (tb_rX_NtoS.Text.Length > 0)
        //            rX_NtoS = double.Parse(tb_rX_NtoS.Text);
        //        if (tb_rY_dY.Text.Length > 0)
        //            rY_dY = double.Parse(tb_rY_dY.Text);
        //        if (tb_rZ_dZ.Text.Length > 0)
        //            rZ_dZ = double.Parse(tb_rZ_dZ.Text);

        //        if (tb_mX_NtoS.Text.Length > 0)
        //            mX_NtoS = double.Parse(tb_mX_NtoS.Text);        //  Top View 에서 N 과 S 마크간 X 거리 입력할 것, scaleX 무시하고 pixel 단위로 입력할 것
        //        if (tb_mYside_dY.Text.Length > 0)
        //            mYside_dY = double.Parse(tb_mYside_dY.Text);  //  Side View 에서 N-S 와 E 마크간 Y 거리 입력할 것, scaleY 무시하고 pixel 단위로 입력할 것
        //        if (tb_mY_dY.Text.Length > 0)
        //            mY_dY = double.Parse(tb_mY_dY.Text);            //  Y 이동에 따른 Top View 에서의 Y 변동량 입력할 것, scaleY 무시하고 pixel 단위로 입력할 것
        //        if (tb_mYside_dZ.Text.Length > 0)
        //            mYside_dZ = double.Parse(tb_mYside_dZ.Text);        //  Z 이동에 따른 Side View 에서의 Y 변동량 입력할 것, scaleY 무시하고 pixel 단위로 입력할 것

        //        mX_NtoS = mX_NtoS * 0.0055 / Global.LensMag;
        //        mYside_dY = mYside_dY * 0.0055 / Global.LensMag;
        //        mY_dY = mY_dY * 0.0055 / Global.LensMag;
        //        mYside_dZ = mYside_dZ * 0.0055 / Global.LensMag;

        //        ms_scaleX = rX_NtoS / mX_NtoS;
        //        ms_scaleY = rY_dY / mY_dY;
        //        ms_sinTheta = mYside_dY / rY_dY;
        //        double cosTheta = Math.Sqrt(1 - ms_sinTheta * ms_sinTheta);
        //        ms_scaleZ = rZ_dZ / (mYside_dZ * ms_scaleY / cosTheta);

        //        tbScaleX.ForeColor = Color.Black;
        //        tbScaleY.ForeColor = Color.Black;
        //        tbScaleZ.ForeColor = Color.Black;
        //        tbSinTheta.ForeColor = Color.Black;

        //        tbScaleX.Text = ms_scaleX.ToString("F4");
        //        tbScaleY.Text = ms_scaleY.ToString("F4");
        //        tbScaleZ.Text = ms_scaleZ.ToString("F4");
        //        tbSinTheta.Text = ms_sinTheta.ToString("F4");
        //    }
        //    catch (Exception exc)
        //    {
        //        ;
        //    }

        //}

        //private void btnUpdateScales_Click(object sender, EventArgs e)
        //{
        //    MILlib.mFAL.mFZM.SetScales(ms_scaleX, ms_scaleY, ms_scaleZ, ms_scaleTX, ms_scaleTY, ms_scaleTZ, ms_EastViewYPscale,
        //                                         ms_XtoYst, ms_XtoZst, ms_XtoTXst, ms_XtoTYst, ms_XtoTZst,
        //                                         ms_YtoXst, ms_YtoZst, ms_YtoTXst, ms_YtoTYst, ms_YtoTZst,
        //                                         ms_ZtoXst, ms_ZtoYst, ms_ZtoTXst, ms_ZtoTYst, ms_ZtoTZst,
        //                                         ms_TXtoTYst, ms_TXtoTZst,
        //                                         ms_TYtoTXst, ms_TYtoTZst,
        //                                         ms_TZtoTXst, ms_TZtoTYst,
        //                                         ms_XJtoXst, ms_YJtoYst, ms_ZJtoZst,
        //                                         ms_TZtoZst
        //                                         );
        //    if (ms_sinTheta > 0)
        //        m__G.oCam[0].SetSideviewTheta(Math.Asin(ms_sinTheta));
        //    else
        //        m__G.oCam[0].SetSideviewTheta(40.0 / 180 * Math.PI);

        //    SaveScaleNTheta();

        //    tbInfo.Size = new System.Drawing.Size(tbInfo.Size.Width + 400, tbInfo.Size.Height);
        //    tbInfo.Location = new System.Drawing.Point(tbInfo.Location.X - 400, tbInfo.Location.Y);
        //    tbVsnLog.Size = new System.Drawing.Size(tbVsnLog.Size.Width + 400, tbVsnLog.Size.Height);
        //    tbVsnLog.Location = new System.Drawing.Point(tbVsnLog.Location.X - 400, tbVsnLog.Location.Y);
        //    bScaleUpdating = false;

        //    m__G.oCam[0].DrawClear();
        //    DrawMarkPositions();
        //}

        public void SaveScaleNTheta(int nBackup = 0, int axis = -1)
        {
            string filename = m__G.m_RootDirectory + "\\DoNotTouch\\ScaleNTheta" + camID0 + ".txt";
            string[] strAxis = new string[7] { "", "X,", "Y", "Z", "TX", "TY", "TZ" };
            string curAxis = strAxis[axis + 1];

            try
            {
                if (nBackup > 0)
                {
                    if (File.Exists(filename))
                    {
                        string OldscaleFile = "D:\\data\\DoNotTouch\\ScaleNTheta" + camID0 + "_" + curAxis + nBackup.ToString() + ".txt";
                        if (!File.Exists(filename))
                            File.Copy(filename, OldscaleFile);
                        else
                        {
                            OldscaleFile = "D:\\data\\DoNotTouch\\ScaleNTheta" + camID0 + "_" + curAxis + nBackup.ToString() + "_" + DateTime.Now.ToString("fff") + ".txt";
                            File.Copy(filename, OldscaleFile);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                AddVsnLog("Fail to copy backup");
            }


            StreamWriter wr = new StreamWriter(filename);

            wr.WriteLine($"{ms_sinTheta}");

            wr.WriteLine($"{ms_scaleX[0]:E5}\t{ms_scaleX[1]:E5}\t{ms_scaleX[2]:E5}\t// Tab 분리, X scale : aX^2 + bX + c");
            wr.WriteLine($"{ms_scaleY[0]:E5}\t{ms_scaleY[1]:E5}\t{ms_scaleY[2]:E5}\t// Tab 분리. Y scale");
            wr.WriteLine($"{ms_scaleZ[0]:E5}\t{ms_scaleZ[1]:E5}\t{ms_scaleZ[2]:E5}\t// Tab 분리, Z scale");
            wr.WriteLine($"{ms_scaleTX[0]:E5}\t{ms_scaleTX[1]:E5}\t{ms_scaleTX[2]:E5}\t// Tab 분리, TX scale");
            wr.WriteLine($"{ms_scaleTY[0]:E5}\t{ms_scaleTY[1]:E5}\t{ms_scaleTY[2]:E5}\t// Tab 분리, TY scale");
            wr.WriteLine($"{ms_scaleTZ[0]:E5}\t{ms_scaleTZ[1]:E5}\t{ms_scaleTZ[2]:E5}\t// Tab 분리, TZ scale");

            wr.WriteLine($"{ms_EastViewYPscale:E5}\t// Tab 분리, EastView Y pixel Scale");

            wr.WriteLine($"{ms_XtoYst[0]:E5}\t{ms_XtoYst[1]:E5}\t{ms_XtoYst[2]:E5}\t// Tab 분리, X to Y coef");
            wr.WriteLine($"{ms_XtoZst[0]:E5}\t{ms_XtoZst[1]:E5}\t{ms_XtoZst[2]:E5}\t// Tab 분리, X to Z coef");
            wr.WriteLine($"{ms_XtoTXst[0]:E5}\t{ms_XtoTXst[1]:E5}\t{ms_XtoTXst[2]:E5}\t// Tab 분리, X to TX coef");
            wr.WriteLine($"{ms_XtoTYst[0]:E5}\t{ms_XtoTYst[1]:E5}\t{ms_XtoTYst[2]:E5}\t// Tab 분리, X to TY coef");
            wr.WriteLine($"{ms_XtoTZst[0]:E5}\t{ms_XtoTZst[1]:E5}\t{ms_XtoTZst[2]:E5}\t// Tab 분리, X to TZ coef");

            wr.WriteLine($"{ms_YtoXst[0]:E5}\t{ms_YtoXst[1]:E5}\t{ms_YtoXst[2]:E5}\t// Tab 분리, Y to X coef");
            wr.WriteLine($"{ms_YtoZst[0]:E5}\t{ms_YtoZst[1]:E5}\t{ms_YtoZst[2]:E5}\t// Tab 분리, Y to Z coef");
            wr.WriteLine($"{ms_YtoTXst[0]:E5}\t{ms_YtoTXst[1]:E5}\t{ms_YtoTXst[2]:E5}\t// Tab 분리, Y to TX coef");
            wr.WriteLine($"{ms_YtoTYst[0]:E5}\t{ms_YtoTYst[1]:E5}\t{ms_YtoTYst[2]:E5}\t// Tab 분리, Y to TY coef");
            wr.WriteLine($"{ms_YtoTZst[0]:E5}\t{ms_YtoTZst[1]:E5}\t{ms_YtoTZst[2]:E5}\t// Tab 분리, Y to TZ coef");

            wr.WriteLine($"{ms_ZtoXst[0]:E5}\t{ms_ZtoXst[1]:E5}\t{ms_ZtoXst[2]:E5}\t// Tab 분리, Z to X coef");
            wr.WriteLine($"{ms_ZtoYst[0]:E5}\t{ms_ZtoYst[1]:E5}\t{ms_ZtoYst[2]:E5}\t// Tab 분리, Z to Y coef");
            wr.WriteLine($"{ms_ZtoTXst[0]:E5}\t{ms_ZtoTXst[1]:E5}\t{ms_ZtoTXst[2]:E5}\t// Tab 분리, Z to TX coef");
            wr.WriteLine($"{ms_ZtoTYst[0]:E5}\t{ms_ZtoTYst[1]:E5}\t{ms_ZtoTYst[2]:E5}\t// Tab 분리, Z to TY coef");
            wr.WriteLine($"{ms_ZtoTZst[0]:E5}\t{ms_ZtoTZst[1]:E5}\t{ms_ZtoTZst[2]:E5}\t// Tab 분리, Z to TZ coef");

            wr.WriteLine($"{ms_TXtoTYst[0]:E5}\t{ms_TXtoTYst[1]:E5}\t{ms_TXtoTYst[2]:E5}\t// Tab 분리, TX to TY coef");
            wr.WriteLine($"{ms_TXtoTZst[0]:E5}\t{ms_TXtoTZst[1]:E5}\t{ms_TXtoTZst[2]:E5}\t// Tab 분리, TX to TZ coef");
            wr.WriteLine($"{ms_TYtoTXst[0]:E5}\t{ms_TYtoTXst[1]:E5}\t{ms_TYtoTXst[2]:E5}\t// Tab 분리, TY to TX coef");
            wr.WriteLine($"{ms_TYtoTZst[0]:E5}\t{ms_TYtoTZst[1]:E5}\t{ms_TYtoTZst[2]:E5}\t// Tab 분리, TY to TZ coef");
            wr.WriteLine($"{ms_TZtoTXst[0]:E5}\t{ms_TZtoTXst[1]:E5}\t{ms_TZtoTXst[2]:E5}\t// Tab 분리, TZ to TX coef");
            wr.WriteLine($"{ms_TZtoTYst[0]:E5}\t{ms_TZtoTYst[1]:E5}\t{ms_TZtoTYst[2]:E5}\t// Tab 분리, TZ to TY coef");

            wr.WriteLine($"{ms_XJtoXst[0]:E5}\t{ms_XJtoXst[1]:E5}\t// Tab 분리, XY XZ to X coef");
            wr.WriteLine($"{ms_YJtoYst[0]:E5}\t{ms_YJtoYst[1]:E5}\t// Tab 분리, YX Y to X coef");
            wr.WriteLine($"{ms_ZJtoZst[0]:E5}\t{ms_ZJtoZst[1]:E5}\t// Tab 분리, ZX ZY to X coef");
            wr.WriteLine($"{ms_TZtoZst[0]:E5}\t{ms_TZtoZst[1]:E5}\t{ms_TZtoZst[2]:E5}\t// Tab 분리, TZ to Z coef");

            wr.WriteLine($"{ms_TXtoXst[0]:E5}\t{ms_TXtoXst[1]:E5}\t{ms_TXtoXst[2]:E5}\t// Tab 분리, TX to X coef");
            wr.WriteLine($"{ms_TXtoYst[0]:E5}\t{ms_TXtoYst[1]:E5}\t{ms_TXtoYst[2]:E5}\t// Tab 분리, TX to Y coef");
            wr.WriteLine($"{ms_TXtoZst[0]:E5}\t{ms_TXtoZst[1]:E5}\t{ms_TXtoZst[2]:E5}\t// Tab 분리, TX to Z coef");

            wr.WriteLine($"{ms_TYtoXst[0]:E5}\t{ms_TYtoXst[1]:E5}\t{ms_TYtoXst[2]:E5}\t// Tab 분리, TY to X coef");
            wr.WriteLine($"{ms_TYtoYst[0]:E5}\t{ms_TYtoYst[1]:E5}\t{ms_TYtoYst[2]:E5}\t// Tab 분리, TY to Y coef");
            wr.WriteLine($"{ms_TYtoZst[0]:E5}\t{ms_TYtoZst[1]:E5}\t{ms_TYtoZst[2]:E5}\t// Tab 분리, TY to Z coef");

            wr.WriteLine($"{ms_TZtoXst[0]:E5}\t{ms_TZtoXst[1]:E5}\t{ms_TZtoXst[2]:E5}\t// Tab 분리, TZ to X coef");
            wr.WriteLine($"{ms_TZtoYst[0]:E5}\t{ms_TZtoYst[1]:E5}\t{ms_TZtoYst[2]:E5}\t// Tab 분리, TZ to Y coef");

            wr.WriteLine($"{ms_txSin[0]:E5}\t// Tab 분리, sCoef");
            wr.WriteLine($"{ms_tySin[0]:E5}\t// Tab 분리, sCoef");
            wr.WriteLine($"{ms_tzSin[0]:E5}\t// Tab 분리, sCoef");

            wr.WriteLine($"{ms_txCos[0]:E5}\t// Tab 분리, cCoef");
            wr.WriteLine($"{ms_tyCos[0]:E5}\t// Tab 분리, cCoef");
            wr.WriteLine($"{ms_tzCos[0]:E5}\t// Tab 분리, cCoef");

            wr.WriteLine($"{ms_p45[0]:E5}\t{ms_p45[1]:E5}\t{ms_p45[2]:E5}\t{ms_p45[3]:E5}\t// Tab 분리, p45 to TZ CS21");
            wr.WriteLine($"{ms_pTX[0]:E5}\t{ms_pTX[1]:E5}\t{ms_pTX[2]:E5}\t{ms_pTX[3]:E5}\t// Tab 분리, pTX to TZ CS21 Cos, Sin, X^2, X");
            wr.Close();

            AddVsnLog("Saved scales");
        }
        // 옛날 스테이지 Scale
        public bool SKLoadScaleNTheta()
        {
            string scaleFile = m__G.m_RootDirectory + "\\DoNotTouch\\ScaleNTheta" + camID0 + ".txt";
            if (!File.Exists(scaleFile))
            {
                //  파일이 없으면 기본값을 저장한 기본 파일을 생성해준다.
                StreamWriter orgwr = new StreamWriter(scaleFile);
                string istr = "1.00\t// Tab 분리, X scale : aX^2 + bX + c\r\n" +
                              "1.00\t// Tab 분리, Y scalea : aY^2 + bY + c\r\n" +
                              "1.00\t// Tab 분리, Z scale\r\n" +
                              "0.64278761\r\n" +
                              "1.00\t// Tab 분리, TX scale\r\n" +
                              "1.00\t// Tab 분리, TY scale\r\n" +
                              "0.00\t// Tab 분리, Z to X coef\r\n" +
                              "0.00\t// Tab 분리, Z to Y coef\r\n" +
                              "0.00\t// Tab 분리, Y to X coef\r\n" +
                              "0.00\t// Tab 분리, Y to Z coef : aY^2 + bY + c\r\n" +
                              "0.00\t// Tab 분리, X to Y coef\r\n" +
                              "0.00\t// Tab 분리, X to Z coef\r\n" +
                              "1.00\t// Tab 분리, EastView Y pixel Scale\r\n" +
                              "0.00\t// Tab 분리, X to TX coef\r\n" +
                              "0,00\t// Tab 분리, Y to TY coef\r\n" +
                              "0.00\t// Tab 분리, FX0 of 6 axis stage, default value = 0, X Offset of the center of Fiducial Mark\r\n" +
                              "0.00\t// Tab 분리, FY0 of 6 axis stage, default value = 0, Y Offset of the center of Fiducial Mark\r\n" +
                              "55.00\t// / Tab 분리, L1 of 6 axis stage TY\r\n" +
                              "55.00\t// / Tab 분리, L2 of 6 axis stage TY\r\n" +
                              "0.00\t// / Tab 분리, Y Offset of Probe TY\r\n" +
                              "55.00\t// / Tab 분리, Y Offset of Probe TX\r\n" +
                              "32.30\t// / Tab 분리, Probe X Rx\r\n" +
                              "32.30\t// / Tab 분리, Probe Y Ry\r\n";
                orgwr.Write(istr);
                orgwr.Close();
            }

            try
            {
                StreamReader rd = new StreamReader(scaleFile);
                string fullstr = rd.ReadToEnd();
                rd.Close();
                string[] eachLine = fullstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                if (eachLine.Length < 4)
                    return false;

                double[][] dScales = new double[][]
                {
                    ms_scaleX, ms_scaleY, ms_scaleZ, new double[3], ms_scaleTX, ms_scaleTY,
                    ms_ZtoXst, ms_ZtoYst,
                    ms_YtoXst, ms_YtoZst,
                    ms_XtoYst, ms_XtoZst, new double[3], ms_XtoTXst, ms_YtoTXst,
                };

                double[] dCenterOfFiducialMarkOffset = new double[8]
                {
                    0.0, 0.0, 55.0, 55.0, 0.0, 55.0, 32.0, 32.0
                };

                for (int i = 0; i < eachLine.Length; i++)
                {
                    string[] strdata = eachLine[i].Split("\t".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);

                    if (i == 3)
                    {
                        ms_sinTheta = double.Parse(strdata[0]);
                    }
                    else if (i == 12)
                    {
                        ms_EastViewYPscale = double.Parse(strdata[0]);
                    }
                    else if (i < 15)
                    {
                        if (strdata.Length >= 3 && !strdata[1].Contains("//"))
                        {
                            dScales[i][0] = double.Parse(strdata[0]);
                            dScales[i][1] = double.Parse(strdata[1]);
                            dScales[i][2] = double.Parse(strdata[2]);
                        }
                        else
                        {
                            dScales[i][0] = 0.0;
                            dScales[i][1] = double.Parse(strdata[0]);
                            dScales[i][2] = 0.0;
                        }
                    }
                    else if (i < 23)
                    {

                        dCenterOfFiducialMarkOffset[i - 15] = double.Parse(strdata[0]);
                    }
                }
                MILlib.mFAL.mFZM.SetScales(ms_scaleX, ms_scaleY, ms_scaleZ, ms_scaleTX, ms_scaleTY, ms_scaleTZ, ms_EastViewYPscale,
                                                ms_XtoYst, ms_XtoZst, ms_XtoTXst, ms_XtoTYst, ms_XtoTZst,
                                                ms_YtoXst, ms_YtoZst, ms_YtoTXst, ms_YtoTYst, ms_YtoTZst,
                                                ms_ZtoXst, ms_ZtoYst, ms_ZtoTXst, ms_ZtoTYst, ms_ZtoTZst,
                                                ms_TXtoTYst, ms_TXtoTZst,
                                                ms_TYtoTXst, ms_TYtoTZst,
                                                 ms_TZtoTXst, ms_TZtoTYst,
                                                 ms_XJtoXst, ms_YJtoYst, ms_ZJtoZst,
                                                 ms_TZtoZst,
                                                ms_TXtoXst, ms_TXtoYst, ms_TXtoZst,
                                                ms_TYtoXst, ms_TYtoYst, ms_TYtoZst,
                                                ms_TZtoXst, ms_TZtoYst, ms_txSin[0], ms_tySin[0], ms_tzSin[0]
                                                 );

                double Fx = dCenterOfFiducialMarkOffset[0];
                double Fy = dCenterOfFiducialMarkOffset[1];
                double L1 = dCenterOfFiducialMarkOffset[2];
                double L2 = dCenterOfFiducialMarkOffset[3];
                double txL1 = dCenterOfFiducialMarkOffset[4];
                double txL2 = dCenterOfFiducialMarkOffset[5];
                double Rx = dCenterOfFiducialMarkOffset[6];
                double Ry = dCenterOfFiducialMarkOffset[7];

                MILlib.mFAL.SetCenterOfFiducialMarkOffset(Fx, Fy, L1, L2, txL1, txL2, Rx, Ry);

                if (ms_sinTheta > 0)
                    m__G.oCam[0].SetSideviewTheta(Math.Asin(ms_sinTheta));
                else
                    m__G.oCam[0].SetSideviewTheta(40.0 / 180 * Math.PI);

                m__G.fManage.AddViewLog("Scale Z : " + ms_scaleZ[1].ToString("F5") + "\r\n");

            }
            catch (Exception e)
            {
                return false;
            }
            return true;
        }
        // 자화 스테이지 Scale
        public bool JHLoadScaleNtheta()
        {
            string scaleFile = m__G.m_RootDirectory + "\\DoNotTouch\\ScaleNTheta" + camID0 + ".txt";
            if (!File.Exists(scaleFile))
            {
                //  파일이 없으면 기본값을 저장한 기본 파일을 생성해준다.
                StreamWriter orgwr = new StreamWriter(scaleFile);
                string istr = "1.00\t// Tab 분리, X scale : aX^2 + bX + c\r\n" +
                                "1.00\t// Tab 분리, Y scalea : aY^2 + bY + c\r\n" +
                                "1.00\t// Tab 분리, Z scale\r\n" +
                                "0.64278761\r\n" +
                                "1.00\t// Tab 분리, TX scale: aTX^2 + bTX + c\r\n" +
                                "1.00\t// Tab 분리, TY scale\r\n" +
                                "0.00\t// Tab 분리, Z to X coef\r\n" +
                                "0.00\t// Tab 분리, Z to Y coef\r\n" +
                                "0.00\t// Tab 분리, Y to X coef\r\n" +
                                "0.00\t// Tab 분리, Y to Z coef : aY^2 + bY + c\r\n" +
                                "0.00\t// Tab 분리, X to Y coef\r\n" +
                                "0.00\t// Tab 분리, X to Z coef: aX^2 + bX + c\r\n" +
                                "1.00\t// Tab 분리, EastView Y pixel Scale\r\n" +
                                "0.00\t// Tab 분리, X to TX coef\r\n" +
                                "0.00\t// Tab 분리, Y to TX coef\r\n";
                orgwr.Write(istr);
                orgwr.Close();
            }

            try
            {
                StreamReader rd = new StreamReader(scaleFile);
                string fullstr = rd.ReadToEnd();
                rd.Close();
                string[] eachLine = fullstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                if (eachLine.Length < 4)
                    return false;

                double[][] dScales = new double[][]
                {
                    ms_scaleX, ms_scaleY, ms_scaleZ, new double[3], ms_scaleTX, ms_scaleTY,
                    ms_ZtoXst, ms_ZtoYst,
                    ms_YtoXst, ms_YtoZst,
                    ms_XtoYst, ms_XtoZst, new double[3], ms_XtoTXst, ms_YtoTXst
                };

                for (int i = 0; i < dScales.Length; i++)
                {
                    string[] strdata = eachLine[i].Split("\t".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);

                    if (i == 3)
                    {
                        ms_sinTheta = double.Parse(strdata[0]);
                    }
                    else if (i == 12)
                    {
                        ms_EastViewYPscale = double.Parse(strdata[0]);
                    }
                    else
                    {
                        if (strdata.Length >= 3 && !strdata[1].Contains("//"))
                        {
                            dScales[i][0] = double.Parse(strdata[0]);
                            dScales[i][1] = double.Parse(strdata[1]);
                            dScales[i][2] = double.Parse(strdata[2]);
                        }
                        else
                        {
                            dScales[i][0] = 0.0;
                            dScales[i][1] = double.Parse(strdata[0]);
                            dScales[i][2] = 0.0;
                        }
                    }
                }
                MILlib.mFAL.mFZM.SetScales(ms_scaleX, ms_scaleY, ms_scaleZ, ms_scaleTX, ms_scaleTY, ms_scaleTZ, ms_EastViewYPscale,
                                                ms_XtoYst, ms_XtoZst, ms_XtoTXst, ms_XtoTYst, ms_XtoTZst,
                                                ms_YtoXst, ms_YtoZst, ms_YtoTXst, ms_YtoTYst, ms_YtoTZst,
                                                ms_ZtoXst, ms_ZtoYst, ms_ZtoTXst, ms_ZtoTYst, ms_ZtoTZst,
                                                ms_TXtoTYst, ms_TXtoTZst,
                                                ms_TYtoTXst, ms_TYtoTZst,
                                                 ms_TZtoTXst, ms_TZtoTYst,
                                                 ms_XJtoXst, ms_YJtoYst, ms_ZJtoZst,
                                                 ms_TZtoZst,
                                                ms_TXtoXst, ms_TXtoYst, ms_TXtoZst,
                                                ms_TYtoXst, ms_TYtoYst, ms_TYtoZst,
                                                ms_TZtoXst, ms_TZtoYst
                                                 );
                if (ms_sinTheta > 0)
                    m__G.oCam[0].SetSideviewTheta(Math.Asin(ms_sinTheta));
                else
                    m__G.oCam[0].SetSideviewTheta(40.0 / 180 * Math.PI);

                m__G.fManage.AddViewLog("Scale Z : " + ms_scaleZ[1].ToString("F5") + "\r\n");
            }
            catch (Exception e)
            {
                return false;
            }
            return true;
        }

        public void AnosisInitial(bool isRemote = false)
        {
            //if (InvokeRequired)
            //{
            //    BeginInvoke((MethodInvoker)delegate
            //    {
            //        AnosisIndex.Text = "0";
            //        mAutoCalibrationIndex = 0;
            //    });

            //}
            //else
            //{
            //    AnosisIndex.Text = "0";
            //    mAutoCalibrationIndex = 0;
            //}
            mAutoCalibrationIndex = 0;
            AnosisisStop = false;
            AnosisisResume = false;

            //MotorMoveHome6D();
            m__G.fManage.M_H();

            StartLive();
            GrabInitalMark();
            GrabToFindMark(false);

            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    tbVsnLog.Text = "";
                    tbInfo.Text = "";
                });

            }
            else
            {
                tbVsnLog.Text = "";
                tbInfo.Text = "";
            }

            if (isRemote) m__G.fManage.A_I();
        }
        public class Anosismeasure
        {
            public double[] X;
            public double[] Y;
            public double[] Z;
            public double[] TX;
            public double[] TY;
            public double[] TZ;
            public int count;

            public Anosismeasure(int cnt)
            {
                count = cnt;
                X = new double[cnt];
                Y = new double[cnt];
                Z = new double[cnt];
                TX = new double[cnt];
                TY = new double[cnt];
                TZ = new double[cnt];
            }
        }
        public bool AnosisisStop = false;
        public bool AnosisisResume = false;
        public Anosismeasure Mval;
        // 하이드리드 스테이지 Scale
        public bool LoadScaleNTheta()
        {
            //MessageBox.Show("LoadscaleNTheta called ");
            string scaleFile = m__G.m_RootDirectory + "\\DoNotTouch\\ScaleNTheta" + camID0 + ".txt";
            if (!File.Exists(scaleFile))
            {
                InitializeScaleNTheta();
                MILlib.mFAL.SetPrismCalfactors(ms_p45, ms_pTX);
                SaveScaleNTheta();  //  초기화목적
            }

            try
            {
                StreamReader rd = new StreamReader(scaleFile);
                string fullstr = rd.ReadToEnd();
                rd.Close();
                string[] eachLine = fullstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                if (eachLine.Length < 29)
                    return false;
                string[] eachData = new string[eachLine.Length];
                double[][] dScales = new double[33][];
                bool bRecalibratedHead = false;     //  pTX 줄이 없으면 재보정 전 헤드
                if (eachLine.Length < 35)
                {
                    //  When there is no Y1Y2Y3LUT in ScaleNTheta
                    dScales = new double[33][]
                    {
                        new double[3] ,ms_scaleX, ms_scaleY, ms_scaleZ, ms_scaleTX, ms_scaleTY, ms_scaleTZ, new double[3],
                        ms_XtoYst, ms_XtoZst, ms_XtoTXst, ms_XtoTYst, ms_XtoTZst,
                        ms_YtoXst, ms_YtoZst, ms_YtoTXst, ms_YtoTYst, ms_YtoTZst,
                        ms_ZtoXst, ms_ZtoYst, ms_ZtoTXst, ms_ZtoTYst, ms_ZtoTZst,
                        ms_TXtoTYst, ms_TXtoTZst,
                        ms_TYtoTXst, ms_TYtoTZst,
                        ms_TZtoTXst, ms_TZtoTYst,
                        ms_XJtoXst, ms_YJtoYst, ms_ZJtoZst,
                        ms_TZtoZst
                    };

                    for (int i = 0; i < eachLine.Length; i++)
                    {
                        string[] strdata = eachLine[i].Split("\t".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                        if (i == 0)
                        {
                            ms_sinTheta = double.Parse(strdata[0]);
                        }
                        else if (i == 7)
                        {
                            ms_EastViewYPscale = double.Parse(strdata[0]);

                        }
                        else if (i < 32 && i > 28)
                        {
                            dScales[i][0] = double.Parse(strdata[0]);
                            dScales[i][1] = double.Parse(strdata[1]);
                        }
                        else
                        {
                            if (strdata.Length > 3)
                            {
                                dScales[i][0] = double.Parse(strdata[0]);
                                dScales[i][1] = double.Parse(strdata[1]);
                                dScales[i][2] = double.Parse(strdata[2]);
                            }
                            else
                            {
                                dScales[i][0] = 0.0;
                                dScales[i][1] = double.Parse(strdata[0]);
                                dScales[i][2] = 0.0;
                            }
                        }
                    }
                }
                else if (eachLine.Length < 42)
                {
                    //  When there are Y1Y2Y3LUT in ScaleNTheta
                    dScales = new double[41][]
                    {
                        new double[3] ,ms_scaleX, ms_scaleY, ms_scaleZ, ms_scaleTX, ms_scaleTY, ms_scaleTZ, new double[3],
                        ms_XtoYst, ms_XtoZst, ms_XtoTXst, ms_XtoTYst, ms_XtoTZst,
                        ms_YtoXst, ms_YtoZst, ms_YtoTXst, ms_YtoTYst, ms_YtoTZst,
                        ms_ZtoXst, ms_ZtoYst, ms_ZtoTXst, ms_ZtoTYst, ms_ZtoTZst,
                        ms_TXtoTYst, ms_TXtoTZst,
                        ms_TYtoTXst, ms_TYtoTZst,
                        ms_TZtoTXst, ms_TZtoTYst,
                        ms_XJtoXst, ms_YJtoYst, ms_ZJtoZst,
                        ms_TZtoZst,
                        ms_TXtoXst, ms_TXtoYst, ms_TXtoZst,
                        ms_TYtoXst, ms_TYtoYst, ms_TYtoZst,
                        ms_TZtoXst, ms_TZtoYst
                    };
                    for (int i = 0; i < eachLine.Length; i++)
                    {
                        string[] strdata = eachLine[i].Split("\t".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                        if (i == 0)
                        {
                            ms_sinTheta = double.Parse(strdata[0]);
                        }
                        else if (i == 7)
                        {
                            ms_EastViewYPscale = double.Parse(strdata[0]);

                        }
                        else if (i < 32 && i > 28)
                        {
                            dScales[i][0] = double.Parse(strdata[0]);
                            dScales[i][1] = double.Parse(strdata[1]);
                        }
                        else if (i < 33)
                        {
                            if (strdata.Length > 3)
                            {
                                dScales[i][0] = double.Parse(strdata[0]);
                                dScales[i][1] = double.Parse(strdata[1]);
                                dScales[i][2] = double.Parse(strdata[2]);
                            }
                            else
                            {
                                dScales[i][0] = 0.0;
                                dScales[i][1] = double.Parse(strdata[0]);
                                dScales[i][2] = 0.0;
                            }
                        }
                        else
                        {
                            dScales[i][0] = double.Parse(strdata[0]);
                            dScales[i][1] = double.Parse(strdata[1]);
                            dScales[i][2] = double.Parse(strdata[2]);

                        }
                    }
                }
                else
                {
                    //  When there are Y1Y2Y3LUT in ScaleNTheta
                    dScales = new double[47][]
                    {
                        new double[3] ,ms_scaleX, ms_scaleY, ms_scaleZ, ms_scaleTX, ms_scaleTY, ms_scaleTZ, new double[3],
                        ms_XtoYst, ms_XtoZst, ms_XtoTXst, ms_XtoTYst, ms_XtoTZst,
                        ms_YtoXst, ms_YtoZst, ms_YtoTXst, ms_YtoTYst, ms_YtoTZst,
                        ms_ZtoXst, ms_ZtoYst, ms_ZtoTXst, ms_ZtoTYst, ms_ZtoTZst,
                        ms_TXtoTYst, ms_TXtoTZst,
                        ms_TYtoTXst, ms_TYtoTZst,
                        ms_TZtoTXst, ms_TZtoTYst,
                        ms_XJtoXst, ms_YJtoYst, ms_ZJtoZst,
                        ms_TZtoZst,
                        ms_TXtoXst, ms_TXtoYst, ms_TXtoZst,
                        ms_TYtoXst, ms_TYtoYst, ms_TYtoZst,
                        ms_TZtoXst, ms_TZtoYst, ms_txSin, ms_tySin, ms_tzSin, ms_txCos, ms_tyCos, ms_tzCos
                    };
                    for (int i = 0; i < eachLine.Length; i++)
                    {
                        string[] strdata = eachLine[i].Split("\t".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                        if (i == 0)
                        {
                            ms_sinTheta = double.Parse(strdata[0]);
                        }
                        else if (i == 7)
                        {
                            ms_EastViewYPscale = double.Parse(strdata[0]);

                        }
                        else if (i < 32 && i > 28)
                        {
                            dScales[i][0] = double.Parse(strdata[0]);
                            dScales[i][1] = double.Parse(strdata[1]);
                        }
                        else if (i < 33)
                        {
                            if (strdata.Length > 3)
                            {
                                dScales[i][0] = double.Parse(strdata[0]);
                                dScales[i][1] = double.Parse(strdata[1]);
                                dScales[i][2] = double.Parse(strdata[2]);
                            }
                            else
                            {
                                dScales[i][0] = 0.0;
                                dScales[i][1] = double.Parse(strdata[0]);
                                dScales[i][2] = 0.0;
                            }
                        }
                        else if (i < 41)
                        {
                            dScales[i][0] = double.Parse(strdata[0]);
                            dScales[i][1] = double.Parse(strdata[1]);
                            dScales[i][2] = double.Parse(strdata[2]);

                        }
                        else if (i < 47)
                        {
                            dScales[i][0] = double.Parse(strdata[0]);
                        }
                        else if (i < 48)
                        {
                            if (strdata.Length > 3)
                            {
                                ms_p45[0] = double.Parse(strdata[0]);
                                ms_p45[1] = double.Parse(strdata[1]);
                                ms_p45[2] = double.Parse(strdata[2]);
                                ms_p45[3] = double.Parse(strdata[3]);
                            }
                        }
                        else
                        {
                            if (strdata.Length > 3)
                            {
                                ms_pTX[0] = double.Parse(strdata[0]);
                                ms_pTX[1] = double.Parse(strdata[1]);
                                ms_pTX[2] = double.Parse(strdata[2]);
                                ms_pTX[3] = double.Parse(strdata[3]);
                                //  pTX 가 기본값( 0 0 0 1 )이 아니면 재보정 헤드
                                bRecalibratedHead = !(ms_pTX[0] == 0 && ms_pTX[1] == 0 && ms_pTX[2] == 0 && ms_pTX[3] == 1);
                            }
                        }
                    }
                }
                MILlib.mFAL.SetPrismCalfactors(ms_p45, ms_pTX);
                //  재보정 헤드( pTX 보정값 있음 )만 보조마크 기준 보정 적용 ( 하나의 프로그램으로 두 헤드 모두 사용 )
                m__G.oCam[0].mUseSubMarkOffset = bRecalibratedHead;
                m__G.fManage.AddViewLog("Head type : " + (bRecalibratedHead ? "Recalibrated" : "Not Recalibrated") + "\r\n");
                MILlib.mFAL.mFZM.SetScales(ms_scaleX, ms_scaleY, ms_scaleZ, ms_scaleTX, ms_scaleTY, ms_scaleTZ, ms_EastViewYPscale,
                                                 ms_XtoYst, ms_XtoZst, ms_XtoTXst, ms_XtoTYst, ms_XtoTZst,
                                                 ms_YtoXst, ms_YtoZst, ms_YtoTXst, ms_YtoTYst, ms_YtoTZst,
                                                 ms_ZtoXst, ms_ZtoYst, ms_ZtoTXst, ms_ZtoTYst, ms_ZtoTZst,
                                                 ms_TXtoTYst, ms_TXtoTZst,
                                                 ms_TYtoTXst, ms_TYtoTZst,
                                                 ms_TZtoTXst, ms_TZtoTYst,
                                                 ms_XJtoXst, ms_YJtoYst, ms_ZJtoZst,
                                                 ms_TZtoZst,
                                                ms_TXtoXst, ms_TXtoYst, ms_TXtoZst,
                                                ms_TYtoXst, ms_TYtoYst, ms_TYtoZst,
                                                ms_TZtoXst, ms_TZtoYst, ms_txSin[0], ms_tySin[0], ms_tzSin[0], ms_txCos[0], ms_tyCos[0], ms_tzCos[0]
                                                 );
                AddVsnLog("Loaded scales");

                //  Default Y1Y2Y3 LUT
                string lutFullPath = m__G.m_RootDirectory + "\\DoNotTouch\\CSH" + m__G.mCamID0 + "Raw.bin";
                MILlib.mFAL.LoadY1Y2Y3LUT(lutFullPath);
                if (MILlib.mFAL.mClearY1Y2Y3LUT)
                    m__G.fManage.AddViewLog("Camera Nonelinear Factor not Loaded.\r\n");
                else
                    m__G.fManage.AddViewLog("Camera Nonelinear Factor Loaded.\r\n");



                if (ms_sinTheta > 0)
                    m__G.oCam[0].SetSideviewTheta(Math.Asin(ms_sinTheta));
                else
                    m__G.oCam[0].SetSideviewTheta(40.0 / 180 * Math.PI);

                long compressedCalV = (long)(Math.Pow(10, 15) * (1 - 7.0 / (dScales.SelectMany(arr => arr).Sum() + ms_sinTheta + ms_EastViewYPscale)));

                m__G.fManage.AddViewLog("Scale Z : " + ms_scaleZ[1].ToString("F5") + "\t" + "CompressedCalibrationValue : " + compressedCalV + "\r\n");
                //m__G.fManage.AddViewLog("Scale Z : " + ms_scaleZ[1].ToString("F5") + "\r\n");

                bool isUncalibrated = false;
                // default scaleNtheta
                //if ((ms_scaleX[0] == 0 && ms_scaleX[1] == 1 && ms_scaleX[0] == 0) ||
                //    ms_EastViewYPscale == 1 || ms_TZtoZst[1] == 0)
                if ((ms_scaleX[0] == 0 && ms_scaleX[1] == 1 && ms_scaleX[0] == 0) ||
                    ms_EastViewYPscale == 1)
                {
                    isUncalibrated = true;
                }

                SettbUnCalibratedInfoVisible(isUncalibrated);
                m__G.fManage.SettbUncalibratedInfoVisible(isUncalibrated);


            }
            catch (Exception e)
            {
                return false;
            }
            return true;
        }

        bool bScaleUpdateValid = false;
        bool bDedicatedScaleUpdateValid = false;
        bool bScaleUpdating = false;
        private void tbInfo_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.ShiftKey)
                bScaleUpdateValid = true;

            if (e.KeyCode == Keys.D)
                bDedicatedScaleUpdateValid = true;
        }

        //private void tbInfo_MouseDoubleClick(object sender, MouseEventArgs e)
        //{
        //    if (bScaleUpdateValid)
        //    {
        //        if (!bScaleUpdating)
        //        {
        //            tbInfo.BringToFront();
        //            tbVsnLog.BringToFront();
        //            tbInfo.Size = new Size(tbInfo.Size.Width - 410, tbInfo.Size.Height);
        //            tbInfo.Location = new Point(tbInfo.Location.X + 410, tbInfo.Location.Y);
        //            tbVsnLog.Size = new Size(tbVsnLog.Size.Width - 410, tbVsnLog.Size.Height);
        //            tbVsnLog.Location = new Point(tbVsnLog.Location.X + 410, tbVsnLog.Location.Y);
        //            bScaleUpdating = true;

        //            //tbScaleX.ForeColor = Color.LightGray;
        //            //tbScaleY.ForeColor = Color.LightGray;
        //            //tbScaleZ.ForeColor = Color.LightGray;
        //            //tbSinTheta.ForeColor = Color.LightGray;
        //            //tbScaleX.Text = ms_scaleX.ToString("F4");
        //            //tbScaleY.Text = ms_scaleY.ToString("F4");
        //            //tbScaleZ.Text = ms_scaleZ.ToString("F4");
        //            //tbSinTheta.Text = ms_sinTheta.ToString("F4");

        //            //tbPairedMarkScaleX.Text = ms_scaleX.ToString("F4");
        //            //tbPairedMarkScaleY.Text = ms_scaleY.ToString("F4");
        //            //tbPairedMarkScaleZ.Text = ms_scaleZ.ToString("F4");
        //            //tbPairedMarkSinTheta.Text = ms_sinTheta.ToString("F4");
        //        }
        //        else
        //        {
        //            tbInfo.Size = new Size(tbInfo.Size.Width + 410, tbInfo.Size.Height);
        //            tbInfo.Location = new Point(tbInfo.Location.X - 410, tbInfo.Location.Y);
        //            tbVsnLog.Size = new Size(tbVsnLog.Size.Width + 410, tbVsnLog.Size.Height);
        //            tbVsnLog.Location = new Point(tbVsnLog.Location.X - 410, tbVsnLog.Location.Y);
        //            bScaleUpdating = false;
        //        }
        //    }else if (bDedicatedScaleUpdateValid)
        //    {
        //        if (!bScaleUpdating)
        //        {
        //            tbInfo.BringToFront();
        //            tbVsnLog.BringToFront();
        //            tbInfo.Size = new Size(tbInfo.Size.Width - 410, tbInfo.Size.Height);
        //            tbVsnLog.Size = new Size(tbVsnLog.Size.Width - 410, tbVsnLog.Size.Height);
        //            bScaleUpdating = true;

        //            //tbScaleX.ForeColor = Color.LightGray;
        //            //tbScaleY.ForeColor = Color.LightGray;
        //            //tbScaleZ.ForeColor = Color.LightGray;
        //            //tbSinTheta.ForeColor = Color.LightGray;
        //            //tbScaleX.Text = ms_scaleX.ToString("F4");
        //            //tbScaleY.Text = ms_scaleY.ToString("F4");
        //            //tbScaleZ.Text = ms_scaleZ.ToString("F4");
        //            //tbSinTheta.Text = ms_sinTheta.ToString("F4");

        //            //tbPairedMarkScaleX.Text = ms_scaleX.ToString("F4");
        //            //tbPairedMarkScaleY.Text = ms_scaleY.ToString("F4");
        //            //tbPairedMarkScaleZ.Text = ms_scaleZ.ToString("F4");
        //            //tbPairedMarkSinTheta.Text = ms_sinTheta.ToString("F4");
        //        }
        //        else
        //        {
        //            tbInfo.Size = new Size(tbInfo.Size.Width + 410, tbInfo.Size.Height);
        //            tbVsnLog.Size = new Size(tbVsnLog.Size.Width + 410, tbVsnLog.Size.Height);
        //            bScaleUpdating = false;
        //        }
        //    }
        //}

        private void tbVsnLog_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.ShiftKey)
                bScaleUpdateValid = true;
        }

        //private void tbVsnLog_MouseDoubleClick(object sender, MouseEventArgs e)
        //{
        //    if (bScaleUpdateValid)
        //    {
        //        if (!bScaleUpdating)
        //        {
        //            tbInfo.BringToFront();
        //            tbVsnLog.BringToFront();
        //            tbInfo.Size = new Size(tbInfo.Size.Width - 400, tbInfo.Size.Height);
        //            tbInfo.Location = new Point(tbInfo.Location.X + 400, tbInfo.Location.Y);
        //            tbVsnLog.Size = new Size(tbVsnLog.Size.Width - 400, tbVsnLog.Size.Height);
        //            tbVsnLog.Location = new Point(tbVsnLog.Location.X + 400, tbVsnLog.Location.Y);
        //            bScaleUpdating = true;

        //            //tbScaleX.ForeColor = Color.LightGray;
        //            //tbScaleY.ForeColor = Color.LightGray;
        //            //tbScaleZ.ForeColor = Color.LightGray;
        //            //tbSinTheta.ForeColor = Color.LightGray;
        //            //tbScaleX.Text = ms_scaleX.ToString("F4");
        //            //tbScaleY.Text = ms_scaleY.ToString("F4");
        //            //tbScaleZ.Text = ms_scaleZ.ToString("F4");
        //            //tbSinTheta.Text = ms_sinTheta.ToString("F4");
        //        }
        //        else
        //        {
        //            tbInfo.Size = new Size(tbInfo.Size.Width + 400, tbInfo.Size.Height);
        //            tbInfo.Location = new Point(tbInfo.Location.X - 400, tbInfo.Location.Y);
        //            tbVsnLog.Size = new Size(tbVsnLog.Size.Width + 400, tbVsnLog.Size.Height);
        //            tbVsnLog.Location = new Point(tbVsnLog.Location.X - 400, tbVsnLog.Location.Y);
        //            bScaleUpdating = false;
        //        }
        //    }
        //    else if (bDedicatedScaleUpdateValid)
        //    {
        //        if (!bScaleUpdating)
        //        {
        //            tbInfo.BringToFront();
        //            tbVsnLog.BringToFront();
        //            tbInfo.Size = new Size(tbInfo.Size.Width - 410, tbInfo.Size.Height);
        //            tbVsnLog.Size = new Size(tbVsnLog.Size.Width - 410, tbVsnLog.Size.Height);
        //            bScaleUpdating = true;

        //            //tbScaleX.ForeColor = Color.LightGray;
        //            //tbScaleY.ForeColor = Color.LightGray;
        //            //tbScaleZ.ForeColor = Color.LightGray;
        //            //tbSinTheta.ForeColor = Color.LightGray;
        //            //tbScaleX.Text = ms_scaleX.ToString("F4");
        //            //tbScaleY.Text = ms_scaleY.ToString("F4");
        //            //tbScaleZ.Text = ms_scaleZ.ToString("F4");
        //            //tbSinTheta.Text = ms_sinTheta.ToString("F4");

        //        }
        //        else
        //        {
        //            tbInfo.Size = new Size(tbInfo.Size.Width + 410, tbInfo.Size.Height);
        //            tbVsnLog.Size = new Size(tbVsnLog.Size.Width + 410, tbVsnLog.Size.Height);
        //            bScaleUpdating = false;
        //        }
        //    }
        //}

        private void tbInfo_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.ShiftKey)
                bScaleUpdateValid = false;

        }

        private void tbVsnLog_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.ShiftKey)
                bScaleUpdateValid = false;

        }

        private void cbLiveWithMarks_CheckedChanged(object sender, EventArgs e)
        {
            if (cbLiveWithMarks.Checked)
            {

                // 250326 Live with Mark 타이밍 수정
                // tbInfo.Font = new Font("Calibri", 14, FontStyle.Bold);
                // bLiveFindMark = true;
                //Task.Run(() => LiveFindMark());              
            }
            else
            {
                // 250326 Live with Mark 타이밍 수정
                // bLiveFindMark = false;
                if (BtnAdminMode.Text == "Operate Mode")
                {
                    tbInfo.Font = new Font("Malgun Gothic", 16, FontStyle.Bold);
                }
                else
                {
                    tbInfo.Font = new Font("Malgun Gothic", 8, FontStyle.Regular);
                }
                m__G.mDoingStatus = "IDLE";
                m__G.mIDLEcount = 0;
            }

            // 250326 Live with Mark 타이밍 수정
            // 이미 Live 중 cbLiveWithMarks를 변경했을 때
            if (!bHaltLive)
            {
                StartLive();
            }

        }

        public double[] mDYforScale = new double[10];
        //private void btnYNmeasure_Click(object sender, EventArgs e)
        //{
        //    //  Y 축으로 - value 만큼 이동한 상태에 대한 측정치로서 Top View N/S 마크의 Y 좌표 평균을 저장한다.
        //    //  Y 축으로 - value 만큼 이동한 상태에 대한 측정치로서 Side View N/S 마크의 Y 좌표 평균을 저장한다.

        //    DrawMarkPositions();

        //    MILlib.mFAL.LoadFMICandidate();
        //    MILlib.mFAL.BackupFMI();

        //    double tY = 0;
        //    double sY = 0;
        //    double tX = 0;
        //    m__G.oCam[0].GrabB(1);
        //    FindMarks();
        //    m__G.oCam[0].DrawClear();
        //    for ( int i=0; i<5; i++)
        //    {
        //        m__G.oCam[0].GrabB(1);
        //        FindMarks();
        //        tY += m__G.oCam[0].mAzimuthPts[1][8].Y + m__G.oCam[0].mAzimuthPts[1][10].Y;
        //        sY += m__G.oCam[0].mAzimuthPts[1][0].Y + m__G.oCam[0].mAzimuthPts[1][4].Y;
        //        tX += m__G.oCam[0].mAzimuthPts[1][8].X - m__G.oCam[0].mAzimuthPts[1][10].X;
        //    }
        //    mDYforScale[0] = tY / 10;
        //    mDYforScale[1] = sY / 10;

        //    MILlib.mFAL.RecoverFromBackupFMI();

        //    tb_mX_NtoS.Text = (tX / 5).ToString("F3");

        //    StartLive();

        //}

        //private void btnYPmeasure_Click(object sender, EventArgs e)
        //{
        //    //  Y 축으로 + value 만큼 이동한 상태에 대한 측정치로서 Top View N/S 마크의 Y 좌표 평균을 저장한다.
        //    //  Y 축으로 + value 만큼 이동한 상태에 대한 측정치로서 Side View N/S 마크의 Y 좌표 평균을 저장한다.

        //    DrawMarkPositions();

        //    MILlib.mFAL.LoadFMICandidate();
        //    MILlib.mFAL.BackupFMI();

        //    double tY = 0;
        //    double sY = 0;
        //    double tX = 0;
        //    m__G.oCam[0].GrabB(1);
        //    FindMarks();
        //    for (int i = 0; i < 5; i++)
        //    {
        //        m__G.oCam[0].GrabB(1);
        //        FindMarks();
        //        tY += m__G.oCam[0].mAzimuthPts[1][8].Y + m__G.oCam[0].mAzimuthPts[1][10].Y;
        //        sY += m__G.oCam[0].mAzimuthPts[1][0].Y + m__G.oCam[0].mAzimuthPts[1][4].Y;
        //        tX += m__G.oCam[0].mAzimuthPts[1][8].X - m__G.oCam[0].mAzimuthPts[1][10].X;
        //    }
        //    mDYforScale[2] = tY / 10;
        //    mDYforScale[3] = sY / 10;

        //    MILlib.mFAL.RecoverFromBackupFMI();

        //    double dYonTop = Math.Abs(mDYforScale[2] - mDYforScale[0]);
        //    double dYonSide = Math.Abs(mDYforScale[3] - mDYforScale[1]);

        //    double ntX = double.Parse(tb_mX_NtoS.Text);
        //    tX = (ntX + tX / 5) / 2;
        //    tb_mX_NtoS.Text = tX.ToString("F3");
        //    tb_mYside_dY.Text = dYonSide.ToString("F3");
        //    tb_mY_dY.Text = dYonTop.ToString("F3");

        //    StartLive();

        //}

        //private void btnZNmeasure_Click(object sender, EventArgs e)
        //{
        //    //  Z 축으로 - value 만큼 이동한 상태에 대한 측정치로서 Top View N/S 마크의 Y 좌표 평균을 저장한다.
        //    //  Z 축으로 - value 만큼 이동한 상태에 대한 측정치로서 Side View N/S/E 마크의 Y 좌표 평균을 저장한다.
        //    DrawMarkPositions();

        //    MILlib.mFAL.LoadFMICandidate();
        //    MILlib.mFAL.BackupFMI();

        //    double tY = 0;
        //    double sY = 0;
        //    m__G.oCam[0].GrabB(1);
        //    FindMarks();
        //    m__G.oCam[0].DrawClear();
        //    for (int i = 0; i < 5; i++)
        //    {
        //        m__G.oCam[0].GrabB(1);
        //        FindMarks();
        //        tY += m__G.oCam[0].mAzimuthPts[1][8].Y + m__G.oCam[0].mAzimuthPts[1][10].Y;
        //        sY += m__G.oCam[0].mAzimuthPts[1][0].Y + m__G.oCam[0].mAzimuthPts[1][4].Y;
        //    }
        //    mDYforScale[4] = tY / 10;
        //    mDYforScale[5] = sY / 10;

        //    MILlib.mFAL.RecoverFromBackupFMI();

        //    StartLive();

        //}

        //private void btnZPmeasure_Click(object sender, EventArgs e)
        //{
        //    //  Z 축으로 + value 만큼 이동한 상태에 대한 측정치로서 Top View N/S 마크의 Y 좌표 평균을 저장한다.
        //    //  Z 축으로 + value 만큼 이동한 상태에 대한 측정치로서 Side View N/S/E 마크의 Y 좌표 평균을 저장한다.
        //    DrawMarkPositions();

        //    MILlib.mFAL.LoadFMICandidate();
        //    MILlib.mFAL.BackupFMI();

        //    double tY = 0;
        //    double sY = 0;
        //    m__G.oCam[0].GrabB(1);
        //    FindMarks();
        //    for (int i = 0; i < 5; i++)
        //    {
        //        m__G.oCam[0].GrabB(1);
        //        FindMarks();
        //        tY += m__G.oCam[0].mAzimuthPts[1][8].Y + m__G.oCam[0].mAzimuthPts[1][10].Y;
        //        sY += m__G.oCam[0].mAzimuthPts[1][0].Y + m__G.oCam[0].mAzimuthPts[1][4].Y;
        //    }
        //    mDYforScale[6] = tY / 10;
        //    mDYforScale[7] = sY / 10;

        //    MILlib.mFAL.RecoverFromBackupFMI();

        //    double dYforDZonTop = Math.Abs(mDYforScale[6] - mDYforScale[4]);
        //    double dYforDZonSide = Math.Abs(mDYforScale[7] - mDYforScale[5]);

        //    dYforDZonSide = dYforDZonSide - dYforDZonTop * Math.Sin(40 / 180.0 * Math.PI);
        //    tb_mYside_dZ.Text = dYforDZonSide.ToString("F3");

        //    StartLive();

        //}

        //private void btnPairedMarkUpdateScale_Click(object sender, EventArgs e)
        //{
        //    ms_scaleX = double.Parse(tbPairedMarkScaleX.Text);
        //    ms_scaleY = double.Parse(tbPairedMarkScaleY.Text);
        //    ms_scaleZ = double.Parse(tbPairedMarkScaleZ.Text);
        //    ms_sinTheta = double.Parse(tbPairedMarkSinTheta.Text);

        //    MILlib.mFAL.mFZM.SetScales(ms_scaleX, ms_scaleY, ms_scaleZ);
        //    if (ms_sinTheta > 0)
        //        m__G.oCam[0].SetSideviewTheta(Math.Asin(ms_sinTheta));
        //    else
        //        m__G.oCam[0].SetSideviewTheta(40.0 / 180 * Math.PI);

        //    SaveScaleNTheta();

        //    tbInfo.Size = new Size(tbInfo.Size.Width + 410, tbInfo.Size.Height);
        //    tbVsnLog.Size = new Size(tbVsnLog.Size.Width + 410, tbVsnLog.Size.Height);
        //    bScaleUpdating = false;
        //    m__G.oCam[0].DrawClear();
        //    DrawMarkPositions();
        //}

        //private void btnMeasurePairedMark_Click(object sender, EventArgs e)
        //{
        //    //  1차 각 ROI 를 상측으로 50% 이동해서 5회 측정 평균 구한다.
        //    //  2차 각 ROI 를 하측으로 50% 이동해서 5회 측정 평균 구한다.
        //    //   ROI 를 원상복귀 시킨다.
        //    //   Top View 에서 N-S 마크들 간 X 거리의 평균치를 계산한다.
        //    //   Top View 에서 Paired 마크들 간 Y 거리의 평균치를 계산한다.
        //    //   Side View 에서 Paired 마크들 간 Y 거리의 평균치를 계산한다.
        //    //   결과치를 tbAvgXfromNtoSTop, tbAvgYbetweenPairTop, tbAvgYbetweenPairSide 에 표시한다.

        //    m__G.mDoingStatus = "Checking Vision";
        //    DrawMarkPositions();

        //    MILlib.mFAL.LoadFMICandidate();
        //    MILlib.mFAL.BackupFMI();

        //    double[] tY = new double[2];
        //    double[] sY = new double[2];
        //    double[] tX = new double[2];
        //    m__G.oCam[0].GrabB(1);
        //    FindMarks();
        //    m__G.oCam[0].DrawClear();
        //    //  상측으로 ROI 이동한 상태에서 상측 mark 만 측정
        //    for (int i = 0; i < 5; i++)
        //    {
        //        m__G.oCam[0].GrabB(1);
        //        //foreach (FAutoLearn.FAutoLearn.sFiducialMark lFmark in MILlib.mFAL.mFidMarkSide)
        //        //{
        //        //    OpenCvSharp.Rect rc = lFmark.searchRoi;
        //        //    rc.Y = rc.Y - rc.Height / 5;
        //        //    lFmark.searchRoi.Y = rc.Y;
        //        //}
        //        //foreach (FAutoLearn.FAutoLearn.sFiducialMark lFmark in MILlib.mFAL.mFidMarkTop)
        //        //{
        //        //    OpenCvSharp.Rect rc = lFmark.searchRoi;
        //        //    rc.Y = rc.Y - rc.Height / 5;
        //        //    lFmark.searchRoi.Y = rc.Y;
        //        //}
        //        FindMarks();
        //        tY[0] += m__G.oCam[0].mAzimuthPts[1][8].Y + m__G.oCam[0].mAzimuthPts[1][10].Y;
        //        sY[0] += m__G.oCam[0].mAzimuthPts[1][0].Y + m__G.oCam[0].mAzimuthPts[1][4].Y;
        //        tX[0] += m__G.oCam[0].mAzimuthPts[1][8].X - m__G.oCam[0].mAzimuthPts[1][10].X;

        //        //  하측으로 ROI 이동한 상태에서 상측 mark 만 측정

        //        OpenCvSharp.Rect[] rc = new OpenCvSharp.Rect[12];
        //        foreach (FAutoLearn.FAutoLearn.sFiducialMark lFmark in MILlib.mFAL.mFidMarkSide)
        //        {
        //            rc[lFmark.Azimuth] = new OpenCvSharp.Rect();
        //            rc[lFmark.Azimuth] = lFmark.searchRoi;
        //            lFmark.searchRoi.Y = (int)(m__G.oCam[0].mAzimuthPts[1][lFmark.Azimuth].Y  + 3);
        //        }
        //        foreach (FAutoLearn.FAutoLearn.sFiducialMark lFmark in MILlib.mFAL.mFidMarkTop)
        //        {
        //            rc[lFmark.Azimuth + 8] = new OpenCvSharp.Rect();
        //            rc[lFmark.Azimuth + 8] = lFmark.searchRoi;
        //            lFmark.searchRoi.Y = (int)(m__G.oCam[0].mAzimuthPts[1][lFmark.Azimuth + 8].Y  + 3);
        //        }
        //        FindMarks();
        //        tY[1] += m__G.oCam[0].mAzimuthPts[1][8].Y + m__G.oCam[0].mAzimuthPts[1][10].Y;  
        //        sY[1] += m__G.oCam[0].mAzimuthPts[1][0].Y + m__G.oCam[0].mAzimuthPts[1][4].Y;
        //        tX[1] += m__G.oCam[0].mAzimuthPts[1][8].X - m__G.oCam[0].mAzimuthPts[1][10].X;
        //                //  ROI 복구
        //        foreach (FAutoLearn.FAutoLearn.sFiducialMark lFmark in MILlib.mFAL.mFidMarkSide)
        //        {
        //            lFmark.searchRoi.Y = rc[lFmark.Azimuth].Y;
        //        }
        //        foreach (FAutoLearn.FAutoLearn.sFiducialMark lFmark in MILlib.mFAL.mFidMarkTop)
        //        {
        //            lFmark.searchRoi.Y = rc[lFmark.Azimuth + 8].Y;
        //        }
        //    }

        //    MILlib.mFAL.RecoverFromBackupFMI();

        //    double avgXfromXtoS = (tX[0] + tX[1]) / 10;
        //    double avgYbetweenPairTop = Math.Abs((tY[0] - tY[1]) / 10);
        //    double avgYbetweenPairSide = Math.Abs((sY[0] - sY[1]) / 10);

        //    tbAvgXfromNtoSTop.Text = avgXfromXtoS.ToString("F4");
        //    tbAvgYbetweenPairTop.Text = avgYbetweenPairTop.ToString("F4");
        //    tbAvgYbetweenPairSide.Text = avgYbetweenPairSide.ToString("F4");

        //    m__G.mDoingStatus = "IDLE";

        //    StartLive();
        //}

        //private void btnPairedMarkCalcScale_Click(object sender, EventArgs e)
        //{
        //    double rAvgX_NtoS = 0;
        //    double rAvgY_betweenPair = 0;

        //    double mX_NtoS = 0;
        //    double mY_betweenPairTop = 0;
        //    double mY_betweenPairSide = 0;

        //    try
        //    {
        //        if (tbRealAvgXfromNtoS.Text.Length > 0)
        //            rAvgX_NtoS = double.Parse(tbRealAvgXfromNtoS.Text);
        //        if (tbRealAvgYbetweenPair.Text.Length > 0)
        //            rAvgY_betweenPair = double.Parse(tbRealAvgYbetweenPair.Text);

        //        if (tbAvgXfromNtoSTop.Text.Length > 0)
        //            mX_NtoS = double.Parse(tbAvgXfromNtoSTop.Text);        //  Top View 에서 N 과 S 마크간 X 거리 입력할 것, scaleX 무시하고 pixel 단위로 입력할 것
        //        if (tbAvgYbetweenPairTop.Text.Length > 0)
        //            mY_betweenPairTop = double.Parse(tbAvgYbetweenPairTop.Text);  //  Side View 에서 N-S 와 E 마크간 Y 거리 입력할 것, scaleY 무시하고 pixel 단위로 입력할 것
        //        if (tbAvgYbetweenPairSide.Text.Length > 0)
        //            mY_betweenPairSide = double.Parse(tbAvgYbetweenPairSide.Text);            //  Y 이동에 따른 Top View 에서의 Y 변동량 입력할 것, scaleY 무시하고 pixel 단위로 입력할 것

        //        mX_NtoS = mX_NtoS * 0.0055 / Global.LensMag;
        //        mY_betweenPairTop = mY_betweenPairTop * 0.0055 / Global.LensMag;
        //        mY_betweenPairSide = mY_betweenPairSide * 0.0055 / Global.LensMag;

        //        ms_scaleX = rAvgX_NtoS / mX_NtoS;
        //        ms_scaleY = rAvgY_betweenPair / mY_betweenPairTop;
        //        ms_sinTheta = mY_betweenPairSide / mY_betweenPairTop;
        //        double cosTheta = Math.Sqrt(1 - ms_sinTheta * ms_sinTheta);
        //        double cos40 = Math.Cos(40 / 180.0 * Math.PI);
        //        ms_scaleZ = ms_scaleY;  // = cos40 / cosTheta ;   //  ( 1/cosTheta ) / ( 1/cos40 ) = cos40 / cosTheta
        //                                                    // ms_sinTheta 를 Update 하고나면 Zscale 이 별도 없다.
        //                                                    // 이론적으로보면 Theta 와 Y scale 로 결정된다.
        //                                                    // 이후 발생하는 오차는 영상의 Z 축과 제품의 Z 축이 서로 달라서 발생하는 오차뿐이다.

        //        tbPairedMarkScaleX.ForeColor = Color.Black;
        //        tbPairedMarkScaleY.ForeColor = Color.Black;
        //        tbPairedMarkScaleZ.ForeColor = Color.Black;
        //        tbPairedMarkSinTheta.ForeColor = Color.Black;

        //        tbPairedMarkScaleX.Text = ms_scaleX.ToString("F4");
        //        tbPairedMarkScaleY.Text = ms_scaleY.ToString("F4");
        //        tbPairedMarkScaleZ.Text = ms_scaleZ.ToString("F4");
        //        tbPairedMarkSinTheta.Text = ms_sinTheta.ToString("F4");
        //    }
        //    catch (Exception exc)
        //    {
        //        ;
        //    }
        //}
        public string SaveScreenShot(string strHost)
        {
            if (m__G == null)
                return "";  //  초기화이전

            DateTime dtNow = DateTime.Now;   // 현재 날짜, 시간 얻기
            string pngname = strHost + dtNow.ToString("yyMMddhhmmss") + ".png";
            string sScreenCapturePath = m__G.m_RootDirectory + "\\User_ScreenShot\\" + pngname;
            string sDir = m__G.m_RootDirectory + "\\User_ScreenShot";
            Bitmap memoryImage;
            memoryImage = new Bitmap(1920, 1080);
            System.Drawing.Size s = new System.Drawing.Size(memoryImage.Width, memoryImage.Height);
            Graphics memoryGraphics = Graphics.FromImage(memoryImage);


            if (!Directory.Exists(sDir))
                Directory.CreateDirectory(sDir);

            memoryGraphics.CopyFromScreen(0, 0, 0, 0, s);
            memoryImage.Save(sScreenCapturePath);
            return sScreenCapturePath;
        }


        private void btnSetMasterTilt_Click(object sender, EventArgs e)
        {
            //  Live with Marks 는 첫 장 기준(δ)을 잡지 않으므로 제외 ( Grab to Find Marks 에서만 )
            if (!bThreadManualFindMarks)
            {
                MessageBox.Show("This button is only available in 'Grab to Find Marks'", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            m__G.mDoingStatus = "Checking Vision";
            m__G.mDoingStatus = "IDLE";

            // 250326 Live with Mark에서만 가능 -> Grab to Find Mark에서도 가능으로 변경
            // 모두 SetOffSet, SignTXTY 리셋하고 GrabToFindMark나 LivewithMark를 다시 찍고 그결과로 OFFSET 값을 구하기. 로 변경

            double orgMasterX = double.Parse(tbMasterX.Text);   // um
            double orgMasterY = double.Parse(tbMasterY.Text);   // um
            double orgMasterZ = double.Parse(tbMasterZ.Text);   // um
            double orgMasterTx = double.Parse(tbMasterTX.Text); // min
            double orgMasterTy = double.Parse(tbMasterTY.Text); // min
            double orgMasterTz = double.Parse(tbMasterTZ.Text); // min

            // 현재 SetSignTXTY의 부호 고려. SignTX가 - 일때 사용자가 tbMasterTX.Text에 n을 입력하면 singn 초기화 값 기준인 orgMasterX -n으로 적용해야함.
            if (m__G.m_bXTiltReverse)
            {
                orgMasterTx *= -1;
            }

            if (m__G.m_bYTiltReverse)
            {
                orgMasterTy *= -1;
            }

            // offset, sign 초기화
            MILlib.mFAL.mFZM.SetTXTYOffset(0, 0, 0, 0, 0, 0);
            MILlib.mFAL.mFZM.SetSignTXTY(false, false);


            int cntData = mCalibrationFullData.Count;

            while (mCalibrationFullData.Count <= cntData)
            {
                Thread.Sleep(200);
            }

            int lastIdx = mCalibrationFullData.Count - 1;
            double[] lastData = mCalibrationFullData[lastIdx];

            double lx = lastData[0];
            double ly = lastData[1];
            double lz = lastData[2];
            double ltx = lastData[3];
            double lty = lastData[4];
            double ltz = lastData[5];

            ////  ltx, lty, ltz 는 측정값 (min)
            ////  masterTx, masterTy, masterTz  는 부호반전을 고려한 희망하는 값    (min)
            ////  orgMasterTx, orgMasterTy, orgMasterTz 는 희망하는 값  (min)
            SaveTXTYZeroOffset(lx, ly, lz, ltx, lty, ltz, orgMasterX, orgMasterY, orgMasterZ, orgMasterTx, orgMasterTy, orgMasterTz, true);
            MILlib.mFAL.mFZM.SetSignTXTY(m__G.m_bXTiltReverse, m__G.m_bYTiltReverse);



            //DrawMarkPositions();

            //m__G.oCam[0].GrabB(1);

            //string fname = m__G.m_RootDirectory + "\\Result\\RawData\\Image\\SetZeroGrab.bmp";
            //m__G.oCam[0].SaveImageBuf(fname);

            //m__G.oCam[0].GrabB(2);
            //m__G.oCam[0].GrabB(3);
            //m__G.oCam[0].GrabB(4);
            //m__G.oCam[0].GrabB(5);

            //MILlib.mFAL.LoadFMICandidate();
            //MILlib.mFAL.BackupFMI();

            // X, Y, Z 추가 25.03.25
            //double lx = 0;
            //double ly = 0;
            //double lz = 0;  
            //double ltx = 0;
            //double lty = 0;
            //double ltz = 0;

            //MessageBox.Show("Call SetTXTYOffset 1");
            // MILlib.mFAL.mFZM.SetTXTYOffset(0, 0, 0, 0, 0, 0);
            // MILlib.mFAL.mFZM.SetSignTXTY(false, false);

            //for (int i = 1; i < 6; i++)
            //{
            //    FindMarks(i);

            //    lx += m__G.oCam[0].mC_pX[i]; /** 5.5 / Global.LensMag;    //  Pixel to um*/
            //    ly += m__G.oCam[0].mC_pY[i]; /** 5.5 / Global.LensMag;    //  Pixel to um*/
            //    lz += m__G.oCam[0].mC_pZ[i]; /** 5.5 / Global.LensMag;    //  Pixel to um*/
            //    ltx += m__G.oCam[0].mC_pTX[i];// radian  // * 180 * 60 / Math.PI;    //  radian to min
            //    lty += m__G.oCam[0].mC_pTY[i];// radian  // * 180 * 60 / Math.PI;    //  radian to min
            //    ltz += m__G.oCam[0].mC_pTZ[i];// radian  // * 180 * 60 / Math.PI;    //  radian to min
            //}

            //lx = lx / 5;
            //ly = ly / 5;
            //lz = lz / 5;
            //ltx = ltx / 5;
            //lty = lty / 5;
            //ltz = ltz / 5;

            //double masterTx = 0;
            //double masterTy = 0;
            //double masterTz = 0;

            //double orgMasterX = double.Parse(tbMasterX.Text);
            //double orgMasterY = double.Parse(tbMasterY.Text);
            //double orgMasterZ = double.Parse(tbMasterZ.Text);
            //double orgMasterTx = double.Parse(tbMasterTX.Text);
            //double orgMasterTy = double.Parse(tbMasterTY.Text);
            //double orgMasterTz = double.Parse(tbMasterTZ.Text);

            //masterTz = orgMasterTz;
            //try
            //{
            //    if (m__G.m_bXTiltReverse)
            //        masterTx = -orgMasterTx;
            //    else
            //        masterTx = orgMasterTx;
            //}
            //catch (Exception err)
            //{
            //    tbMasterTX.Text = "0";
            //}
            //try
            //{
            //    if (m__G.m_bYTiltReverse)
            //        masterTy = -orgMasterTy;
            //    else
            //        masterTy = orgMasterTy;
            //}
            //catch (Exception err)
            //{
            //    tbMasterTY.Text = "0";
            //}

            ////if (m__G.m_bXTiltReverse)
            ////    masterTx = -masterTx;
            ////if (m__G.m_bXTiltReverse)
            ////    masterTy = -masterTy;

            ////  ltx, lty, ltz 는 측정값 (radian)
            ////  masterTx, masterTy, masterTz  는 부호반전을 고려한 희망하는 값    (min)  
            ////  orgMasterTx, orgMasterTy, orgMasterTz 는 희망하는 값  (min)
            //SaveTXTYZeroOffset(lx, ly, lz, ltx, lty, ltz, masterTx, masterTy, masterTz, orgMasterX, orgMasterY, orgMasterZ, orgMasterTx, orgMasterTy, orgMasterTz);
            //MILlib.mFAL.mFZM.SetSignTXTY(m__G.m_bXTiltReverse, m__G.m_bYTiltReverse);

            //MILlib.mFAL.RecoverFromBackupFMI();

        }
        // offset X, Y, Z 추가 25.03.25
        public void SaveTXTYZeroOffset(double x, double y, double z, double tx, double ty, double tz, double orgMasterX, double orgMasterY, double orgMasterZ, double orgMasterTx, double orgMasterTy, double orgMasterTz, bool isNew = false)
        {

            //MessageBox.Show("Call SetTXTYOffset 2");
            MILlib.mFAL.mFZM.SetTXTYOffset((x - orgMasterX) * Um_To_Pixel, (y - orgMasterY) * Um_To_Pixel, (z - orgMasterZ) * Um_To_Pixel, (tx - orgMasterTx) * MIN_To_RAD, (ty - orgMasterTy) * MIN_To_RAD, (tz - orgMasterTz) * MIN_To_RAD);

            string filename = "";
            int Index = GetMasterZeroIndex();
            filename = m__G.m_RootDirectory + "\\DoNotTouch\\OffsetZero\\" + Index.ToString() + "_" + camID0 + ".txt";



            //string filename = sFileDir + "\\DoNotTouch\\TXTYTZoffset_" + camID0 + ".txt";

            StreamWriter wr = new StreamWriter(filename);
            wr.WriteLine(x.ToString());
            wr.WriteLine(y.ToString());
            wr.WriteLine(z.ToString());
            wr.WriteLine(tx.ToString());
            wr.WriteLine(ty.ToString());
            wr.WriteLine(tz.ToString());

            wr.WriteLine(orgMasterX.ToString());
            wr.WriteLine(orgMasterY.ToString());
            wr.WriteLine(orgMasterZ.ToString());
            wr.WriteLine(orgMasterTx.ToString());
            wr.WriteLine(orgMasterTy.ToString());
            wr.WriteLine(orgMasterTz.ToString());
            wr.Close();
        }

        // offset X, Y, Z 추가 25.03.25
        public string LoadTXTYZeroOffset()
        {
            try
            {
                string sPath = m__G.m_RootDirectory + "\\DoNotTouch";
                if (!Directory.Exists(sPath)) Directory.CreateDirectory(sPath);
                string cPath = sPath + "\\PreviousOffsetIndex.txt";

                if (!File.Exists(cPath))
                {
                    StreamWriter sw = new StreamWriter(cPath);
                    sw.WriteLine("0");
                    sw.Close();
                }

                int curIndex = GetMasterZeroIndex();

                string sFile = m__G.m_RootDirectory + "\\DoNotTouch\\OffsetZero";
                if (!Directory.Exists(sFile)) Directory.CreateDirectory(sFile);
                int count = GetMasterZeroCount();
                if (count < 1)
                {
                    MILlib.mFAL.mFZM.SetTXTYOffset(0, 0, 0, 0, 0, 0);
                    SaveTXTYZeroOffset(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, true);
                    return "X Y Z TX TY TZ offset = 0, 0, 0, 0, 0, 0";
                }

                sFile += "\\" + curIndex.ToString() + "_" + camID0.ToString() + ".txt";
                StreamReader rd = new StreamReader(sFile);
                string fullstr = rd.ReadToEnd();
                rd.Close();
                string[] eachLine = fullstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);

                double x = double.Parse(eachLine[0]);   // um
                double y = double.Parse(eachLine[1]);   // um
                double z = double.Parse(eachLine[2]);   // um
                double tx = double.Parse(eachLine[3]);  // min
                double ty = double.Parse(eachLine[4]);  // min
                double tz = double.Parse(eachLine[5]);  // min

                double orgMasterX = double.Parse(eachLine[6]);  // um
                double orgMasterY = double.Parse(eachLine[7]);  // um
                double orgMasterZ = double.Parse(eachLine[8]);  // um
                double orgMasterTx = double.Parse(eachLine[9]); // min
                double orgMasterTy = double.Parse(eachLine[10]);    // min
                double orgMasterTz = double.Parse(eachLine[11]);    // min

                MILlib.mFAL.mFZM.SetTXTYOffset((x - orgMasterX) * Um_To_Pixel, (y - orgMasterY) * Um_To_Pixel, (z - orgMasterZ) * Um_To_Pixel, (tx - orgMasterTx) * MIN_To_RAD, (ty - orgMasterTy) * MIN_To_RAD, (tz - orgMasterTz) * MIN_To_RAD);

                tbMasterX.Text = orgMasterX.ToString("F2");
                tbMasterY.Text = orgMasterY.ToString("F2");
                tbMasterZ.Text = orgMasterZ.ToString("F2");
                tbMasterTX.Text = (m__G.m_bXTiltReverse ? -orgMasterTx : orgMasterTx).ToString("F2");
                tbMasterTY.Text = (m__G.m_bYTiltReverse ? -orgMasterTy : orgMasterTy).ToString("F2");
                tbMasterTZ.Text = orgMasterTz.ToString("F2");

                return $"X Y Z TX TY TZ offset = {orgMasterX:F2}, {orgMasterY:F2}, {orgMasterZ:F2}, {orgMasterTx:F2}, {orgMasterTy:F2}, {orgMasterTz:F2}";
            }
            catch
            {
                MILlib.mFAL.mFZM.SetTXTYOffset(0, 0, 0, 0, 0, 0);

                return "X Y Z TX TY TZ offset = 0, 0, 0, 0, 0, 0";
            }
        }
        public bool GetTXTYZeroOffset(
    out double x, out double y, out double z,
    out double tx, out double ty, out double tz)
        {
            x = y = z = tx = ty = tz = 0;

            try
            {
                int curIndex = GetMasterZeroIndex();

                string sFile = m__G.m_RootDirectory +
                    "\\DoNotTouch\\OffsetZero\\" +
                    curIndex.ToString() + "_" +
                    camID0.ToString() + ".txt";

                if (!File.Exists(sFile))
                    return false;

                string[] eachLine = File.ReadAllLines(sFile);

                if (eachLine.Length < 12)
                    return false;

                x = double.Parse(eachLine[6]);
                y = double.Parse(eachLine[7]);
                z = double.Parse(eachLine[8]);
                tx = double.Parse(eachLine[9]);
                ty = double.Parse(eachLine[10]);
                tz = double.Parse(eachLine[11]);

                return true;
            }
            catch
            {
                x = y = z = tx = ty = tz = 0;
                return false;
            }
        }
        ////public OpenCvSharp.Point2d[] mZLUT = null;

        ////public double ApplyZLUT(double Z)
        ////{
        ////    return Z;

        ////    //  Obsolete since 231024
        ////    //if (mZLUT == null)
        ////    //    return Z;

        ////    //int len = mZLUT.Length;
        ////    //for (int i = 0; i < len - 1; i++)
        ////    //{
        ////    //    //  Linear Interpolation
        ////    //    if ( (mZLUT[i].X - Z) * (mZLUT[i + 1].X - Z) < 0)
        ////    //    {
        ////    //        double delta = mZLUT[i].Y + (Z - mZLUT[i].X) * (mZLUT[i + 1].Y - mZLUT[i].Y) / (mZLUT[i + 1].X - mZLUT[i].X);
        ////    //        //MessageBox.Show(mZLUT[i].X.ToString("F3") + " " + Z.ToString() + " " + mZLUT[i + 1].X.ToString("F3") + " " + delta.ToString("F3"));
        ////    //        return Z - delta;
        ////    //    }
        ////    //}

        ////    //if (Z < mZLUT[0].X)
        ////    //    return Z - mZLUT[0].Y;

        ////    //if (Z > mZLUT[len - 1].X)
        ////    //    return Z - mZLUT[len - 1].Y;

        ////    //return Z;
        ////}

        ////public bool GetZLUT(string filename)
        ////{
        ////    mZLUT = null;

        ////    //MessageBox.Show("ZLUTfile = " + filename);    //  파일명 제대로 들어오는지 디버깅
        ////    if (!File.Exists(filename))
        ////        return false;

        ////    List<OpenCvSharp.Point2d> lp = new List<OpenCvSharp.Point2d>();
        ////    StreamReader sr = new StreamReader(filename);
        ////    string allstr = sr.ReadToEnd();
        ////    sr.Close();
        ////    string[] eachLine = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        ////    string debuglstr = "";
        ////    foreach (string lstr in eachLine)
        ////    {
        ////        string[] strElements = lstr.Split('\t');
        ////        double x = double.Parse(strElements[0]);
        ////        double y = double.Parse(strElements[1]);
        ////        OpenCvSharp.Point2d pt = new OpenCvSharp.Point2d(x, y);
        ////        lp.Add(pt);
        ////        debuglstr += pt.X.ToString("F3") + "," + pt.Y.ToString("F3") + "\r\n";
        ////    }
        ////    mZLUT = lp.ToArray();
        ////    //MessageBox.Show(debuglstr);   //  제대로 읽었는지 디버깅


        ////    //double res = ApplyZLUT(700);


        ////    DateTime datetime = DateTime.Now;
        ////    DateTimeOffset datetimeOffset = new DateTimeOffset(datetime);
        ////    long unixTime = datetimeOffset.ToUnixTimeSeconds();

        ////    return true;

        ////}

        private void button6_Click_1(object sender, EventArgs e)
        {
            SaveTXTYZeroOffset(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, true);
        }

        string mBinPath = "";
        private void btnOpenResultBin_Click(object sender, EventArgs e)
        {
            string sFilePath = m__G.m_RootDirectory + "\\Data\\";
            OpenFileDialog openFile = new OpenFileDialog();
            openFile.DefaultExt = "dat";
            openFile.Multiselect = true;
            if (mBinPath == "")
                openFile.InitialDirectory = sFilePath;
            else
                openFile.InitialDirectory = mBinPath;

            openFile.Filter = "Dat(*.dat)|*.dat";
            TextBox[] lTBX = new TextBox[2];
            lTBX[0] = tbInfo;
            lTBX[1] = tbVsnLog;
            if (openFile.ShowDialog() == DialogResult.OK)
            {
                if (openFile.FileNames.Length == 0)
                    return;

                tbVsnLog.Text = "";
                string[] sFileName = new string[openFile.FileNames.Length];
                for (int i = 0; i < openFile.FileNames.Length; i++)
                {
                    sFileName[i] = openFile.FileNames[i];
                    if (!File.Exists(sFileName[i]))
                        return;
                    string lstr = MyOwner.ReadResultBin(sFileName[i]);
                    if (sFileName[i].Contains("_0_"))
                        lTBX[0].Text += lstr + "\r\n";
                    else
                        lTBX[1].Text += lstr + "\r\n";
                }
                mBinPath = sFileName[0].Substring(0, sFileName[0].LastIndexOf("\\"));
            }
        }

        private void btnMasterTilt_Click(object sender, EventArgs e)
        {
            ResetMasterTiltPanel();
            m__G = m__G ?? Global.GetInstance();
            if (m__G.m_bPasswordOn)
            {
                using (PassFailInfromation dialog = new PassFailInfromation(false, true))
                {
                    dialog.m__G = m__G;
                    if (dialog.ShowDialog(this) != DialogResult.OK)
                        return;
                }
            }

            btnMasterTilt.Visible = false;
            pnlMasterTilt.Visible = true;
            pnlMasterTilt.BringToFront();
        }

        private void ResetMasterTiltPanel()
        {
            bool passwordOn = (m__G ?? Global.GetInstance()).m_bPasswordOn;
            pnlMasterTilt.Visible = !passwordOn;
            btnMasterTilt.Visible = passwordOn;
            if (!passwordOn)
                pnlMasterTilt.BringToFront();
            cbSetTXTYwithMaster.Checked = false;
            SetMasterTiltControlsEnabled(false);
        }

        private void SetMasterTiltControlsEnabled(bool enabled)
        {
            MasterList.Enabled = enabled;
            btnDeleteMaster.Enabled = enabled;
            btnAddMaster.Enabled = enabled;
            btnInitialTilt.Enabled = enabled;
            btnSetMasterTilt.Enabled = enabled;
            tbMasterX.Enabled = enabled;
            tbMasterY.Enabled = enabled;
            tbMasterZ.Enabled = enabled;
            tbMasterTX.Enabled = enabled;
            tbMasterTY.Enabled = enabled;
            tbMasterTZ.Enabled = enabled;
        }

        private void cbSetTXTYwithMaster_CheckedChanged(object sender, EventArgs e)
        {
            if (cbSetTXTYwithMaster.Checked && !pnlMasterTilt.Visible)
            {
                cbSetTXTYwithMaster.Checked = false;
                return;
            }

            SetMasterTiltControlsEnabled(cbSetTXTYwithMaster.Checked);
        }

        private void tbInfo_TextChanged(object sender, EventArgs e)
        {

        }

        private void button2_Click(object sender, EventArgs e)
        {
            string sFilePath = m__G.m_RootDirectory + "\\Data\\";
            OpenFileDialog openFile = new OpenFileDialog();
            openFile.DefaultExt = "dat";
            openFile.Multiselect = true;
            openFile.InitialDirectory = sFilePath;

            openFile.Filter = "Dat(*.dat)|*.dat";
            TextBox[] lTBX = new TextBox[2];
            lTBX[0] = tbInfo;
            lTBX[1] = tbVsnLog;
            if (openFile.ShowDialog() == DialogResult.OK)
            {
                if (openFile.FileNames.Length == 0)
                    return;

                tbVsnLog.Text = "";
                string[] sFileName = new string[openFile.FileNames.Length];
                for (int i = 0; i < openFile.FileNames.Length; i++)
                {
                    sFileName[i] = openFile.FileNames[i];
                    if (!File.Exists(sFileName[i]))
                        return;
                    string lstr = MyOwner.ReadResultPos(sFileName[i]);
                    if (sFileName[i].Contains("_1_"))
                        lTBX[1].Text += lstr + "\r\n";
                    else
                        lTBX[0].Text += lstr + "\r\n";
                }
            }
        }
        //  보조마크 옵셋 파일 ( 1줄 : TX, 2줄 : TY, 단위 pixel ), 재보정 헤드에서만 사용
        string AuxTXTYFile { get { return m__G.m_RootDirectory + "\\DoNotTouch\\AUXTXTY_" + camID0 + ".txt"; } }

        //  파일이 없거나 읽을 수 없으면 Default( 0, 0 ) 로 두고 false
        public bool LoadAuxTXTY()
        {
            m__G.oCam[0].mInitialNewTX = 0;
            m__G.oCam[0].mInitialNewTY = 0;
            if (!File.Exists(AuxTXTYFile)) return false;
            try
            {
                string[] lines = File.ReadAllLines(AuxTXTYFile);
                double tx = double.Parse(lines[0]);
                double ty = double.Parse(lines[1]);
                m__G.oCam[0].mInitialNewTX = tx;
                m__G.oCam[0].mInitialNewTY = ty;
                return true;
            }
            catch (Exception ex)
            {
                m__G.fManage.AddViewLog("AUXTXTY load failed : " + ex.Message + "\r\n");
                return false;
            }
        }

        //  0번 프레임으로 구한 옵셋은 메인마크 5개, 보조마크 3개가 모두 정상 검출됐을 때만 사용, 아니면 Default( 0, 0 ) 로 두고 false
        //  save : true 면 파일로 저장 ( 파일 쓰기만 실패하면 구한 옵셋은 그대로 사용 )
        bool ApplyAuxTXTY(bool save)
        {
            bool ok = true;
            foreach (int az in new int[] { 0, 4, 6, 8, 10 })
                ok &= m__G.oCam[0].mAzimuthPts[0][az].X > 0 && m__G.oCam[0].mAzimuthPts[0][az].Y > 0;
            foreach (Point2d pt in m__G.oCam[0].mSubMarkPts[0])
                ok &= pt.X > 0 && pt.Y > 0;

            if (!ok)
            {
                m__G.oCam[0].mInitialNewTX = 0;
                m__G.oCam[0].mInitialNewTY = 0;
                m__G.fManage.AddViewLog("AUXTXTY not applied : mark detection NG\r\n");
                return false;
            }
            if (!save) return true;
            try
            {
                File.WriteAllLines(AuxTXTYFile, new string[] { m__G.oCam[0].mInitialNewTX.ToString("R"), m__G.oCam[0].mInitialNewTY.ToString("R") });
                m__G.fManage.AddViewLog("AUXTXTY saved\r\n");
            }
            catch (Exception ex)
            {
                m__G.fManage.AddViewLog("AUXTXTY save failed : " + ex.Message + "\r\n");
            }
            return true;
        }

        //  createAuxTXTY : Grab Initial Mark 버튼에서만 true ( AUXTXTY 파일이 없으면 생성 ), 그 외( M_S 등 )에는 파일이 없으면 임시 적용
        public void GrabInitalMark(bool createAuxTXTY = false)
        {
            if (!bHaltLive)
                GrabHalt();
            //StartLive();
            if (BaslerCam[0].Parameters[PLCamera.TriggerMode].GetValue() == "On") 
                CameraReset(2, true);
            LoadScaleNTheta();
            bool auxRef = !LoadAuxTXTY() && m__G.oCam[0].mUseSubMarkOffset;
            LoadTXTYZeroOffset();
            // 241206 YLUT 적용안함.
            //m__G.mFAL.GetYLUT(m__G.mCamID0, v_OrgROIV_min[0]);

            for (int mi = 0; mi < 5; mi++)
                m__G.oCam[0].mMarkPosRes[mi] = new FAutoLearn.FZMath.Point2D[1];

            m__G.fGraph.Drive_LEDs(mLEDcurrent[0], mLEDcurrent[1]);
            Thread.Sleep(50);

            Mat lCropImg = m__G.oCam[0].GrabLoadCropImg(0, false);
            pictureBox2.Image = BitmapConverter.ToBitmap(lCropImg);    //  Grab & Crop
            string folderName = m__G.m_RootDirectory + "\\Result\\RawData\\Image\\";
            if(!Directory.Exists(folderName))
                Directory.CreateDirectory(folderName);
            string fileName = folderName + "LastGrab.bmp";

            MILlib.mFAL.LoadFMICandidate();
            MILlib.mFAL.BackupFMI();
            SetDefaultMarkConfig(true);
            //DrawMarkPositions();

            MILlib.mFAL.LoadFMICandidate();
            m__G.oCam[0].PrepareFineCOG();
            MILlib.mFAL.BackupFMI();
            m__G.oCam[0].ForceTriggerTime();

            int findex = 0;
            System.Drawing.Point[] markPos = new System.Drawing.Point[6];

            //m__G.mFAL.GetDefaultMarkPosOnPanel(out markPos);
            m__G.oCam[0].SetStdMarkPos(ref mStdMarkPos, Global.mMergeImgWidth, Global.mMergeImgHeight);
            m__G.mFAL.SetMarkNorm();
            m__G.oCam[0].PointTo6DMotion(-1, mStdMarkPos);  //  초기 세팅한 절대좌표 기준으로 좌표값이 추출되도록 한다.
            string strtmp = "";
            //for (int i = 0;i< markPos.Length; i++)
            //{
            //    if (markPos[i] == null)
            //        continue;
            //    if (markPos[i].X == 0)
            //        continue;

            //    strtmp += markPos[i].X.ToString("F2") + "\t" + markPos[i].Y.ToString("F2") + "\t";
            //}
            //tbVsnLog.Text = strtmp + "\r\n";
            //MessageBox.Show("AAAA");
            double minscale = (180 / Math.PI * 60);                           //  rad to min
            double umscale = (5.5 / Global.LensMag);                           //  rad to min

            m__G.oCam[0].SetTriggeredframeCount(1);
            m__G.oCam[0].SetSaveLostMarkFrame(false);

            int numFMIcandidate = m__G.mFAL.GetNumFMICandidate();
            strtmp = "";
            m__G.mbSuddenStop[0] = false;

            // Constrast 50보다 작을때 MsgBox
            bool isLowContrast = false;

            for (int ci = 0; ci < numFMIcandidate; ci++)
            {
                //////////////////////////////////////////////////////////////
                /////   모델 2개 추적하기위한 모델 변경 관련 코드
                //////////////////////////////////////////////////////////////
                m__G.mFAL.mCandidateIndex = ci;
                ChangeFiducialMark(ci);

                if (ci != 0)
                    m__G.mFAL.mFZM.mbCompY = ci;
                else
                    m__G.mFAL.mFZM.mbCompY = 0;
                double sx = 0;
                double sy = 0;
                double sz = 0;
                double tx = 0;
                double ty = 0;
                double tz = 0;

                double[] lPrismTXTYTZ = new double[3];
                double[] lProbePrismTXTYTZ = new double[3];
                double[] lErrorPrismTXTYTZ = new double[3];

                m__G.oCam[0].PrepareFineCOG();
                MILlib.mFAL.mbGetHistogram = true;

                m__G.oCam[0].mbGrabInitial = auxRef;
                MILlib.mFAL.mFZM.mFiducialSuitabilityCheck = true;      //  Find Grab Marks 0번 프레임과 같은 조건으로 FidScore 계산
                NthMeasure(0);
                MILlib.mFAL.mFZM.mFiducialSuitabilityCheck = false;
                double FiducialSuitabilityRecord = MILlib.mFAL.mFiducialSuitabilityRecord;
                string fiducialSuitabilityLog = m__G.oCam[0].GetFiducialScoreLog(0);

                m__G.oCam[0].mbGrabInitial = false;
                if (auxRef && !ApplyAuxTXTY(createAuxTXTY && ci == 0))
                    NthMeasure(0);      //  검출 실패 시 Default 로 다시 계산
                else if (createAuxTXTY)
                    auxRef = false;     //  파일로 저장한 옵셋을 나머지 모델에도 사용

                //FindIDmark(lCropImg);
                SetMasterZeroIndex(mMarkID);
                //txtMsaterNum.Text = mMarkID.ToString();
                if (txtMsaterNum.InvokeRequired)
                    BeginInvoke((MethodInvoker)delegate
                    {
                        txtMsaterNum.Text = mMarkID.ToString();
                    });
                else
                {
                    txtMsaterNum.Text = mMarkID.ToString();
                }


                MILlib.mFAL.mbGetHistogram = false;

                sx = m__G.oCam[0].mC_pX[0] * umscale;
                sy = m__G.oCam[0].mC_pY[0] * umscale;
                sz = m__G.oCam[0].mC_pZ[0] * umscale;
                tx = m__G.oCam[0].mC_pTX[0] * minscale;
                ty = m__G.oCam[0].mC_pTY[0] * minscale;
                tz = m__G.oCam[0].mC_pTZ[0] * minscale;

                strtmp += sx.ToString("F2") + "\t" + sy.ToString("F2") + "\t" + sz.ToString("F2") + "\t" + tx.ToString("F2") + "\t" + ty.ToString("F2") + "\t" + tz.ToString("F2") + "\tContrast(>20)\t";



                for (int i = 0; i < 5; i++)
                {
                    var constrast = MILlib.mFAL.mEffectiveContrast[i];

                    if (constrast < 50)
                    {
                        isLowContrast = true;
                    }

                    strtmp += constrast.ToString() + "\t";

                }
                strtmp += "Mean = " + m__G.oCam[0].mCurMeanBin.ToString("F2");
                strtmp += "\t" + fiducialSuitabilityLog;
                strtmp += "\t";
                //strtmp += "\tSharpness\t" + m__G.oCam[0].m_sMR[0].mMTF.ToString("F0") + " " + m__G.oCam[0].m_sMR[1].mMTF.ToString("F0") + " " + m__G.oCam[0].m_sMR[2].mMTF.ToString("F0") + " "
                //            + m__G.oCam[0].m_sMR[3].mMTF.ToString("F0") + " " + m__G.oCam[0].m_sMR[4].mMTF.ToString("F0");




                if (m__G.m_bPrismCS)
                {
                    MILlib.mFAL.mFZM.SetPrismZeroTXTZ(0, 0, 0);  // init에서는 ConvertTXTYTZofCSHtoPrism를 하기전 PrismZeroTXTZ를 0으로 초기화
                    lPrismTXTYTZ = MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(tx, ty, tz, true);
                    double compPTYforT45 = 0;
                    double compPTYforPTX = 0;
                    lPrismTXTYTZ[2] = MILlib.mFAL.CompensateP45TZ(lPrismTXTYTZ[2], ty, tz, ref compPTYforT45);
                    lPrismTXTYTZ[0] = MILlib.mFAL.CompensateP45TX(lPrismTXTYTZ[0], ty, tz, ref compPTYforPTX);
                    lPrismTXTYTZ[1] = lPrismTXTYTZ[1] - compPTYforT45 - compPTYforPTX;

                    MILlib.mFAL.mFZM.SetPrismZeroTXTZ(lPrismTXTYTZ[0], lPrismTXTYTZ[1], lPrismTXTYTZ[2]);

                    strtmp += "\tP45\t" + lPrismTXTYTZ[0].ToString("F5") + "\t" + lPrismTXTYTZ[1].ToString("F5") + "\t" + lPrismTXTYTZ[2].ToString("F5") + "\t";
                }
            }
            strtmp += "T-B = " + m__G.oCam[0].mTgradientRatio[0].ToString("F2") + " - " + m__G.oCam[0].mBgradientRatio[0].ToString("F2");
                ;
            m__G.oCam[0].SaveGrabbedImage(0, fileName);

            DrawMarkDetected(); //DrawMarkDetected(true);

            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    tbInfo.Text += strtmp + "\r\n";
                });
            }
            else
            {
                tbInfo.Text += strtmp + "\r\n";
            }

            MILlib.mFAL.RecoverFromBackupFMI();
            m__G.mDoingStatus = "IDLE";
            m__G.mIDLEcount = 0;

            bHaltLive = true;
            IsLiveCropStop = true;

            if (isLowContrast)
            {
                //MessageBox.Show($"Contrast below 50 detected. Please check the Recipe.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        //  PseudoOMM 기준 노출시간 [ Side, Top 수평 성분, Top 수직 성분 ] ( 261228 노출시간별 영상 검토 결과, 포화 없음 )
        static readonly int[] OmmRefExposure = { 73, 100, 300 };

        //  R_T : 노출시간별로 1장씩 Grab 하여 PseudoOMM 기준을 구한다. 다음 R_T 까지 유지, 실패 시 기준 없음
        //  찍은 영상은 성공/실패와 관계없이 mOmmRefImg 에 보관 ( Save User Image 시 함께 저장 )
        public bool GrabOmmReference()
        {
            m__G.oCam[0].ClearOmmReference();   //  실패 시 이전 기준도 사용하지 않는다

            if (!bHaltLive)
                GrabHalt();
            if (BaslerCam[0].Parameters[PLCamera.TriggerMode].GetValue() == "On")
                CameraReset(2, true);

            m__G.fGraph.Drive_LEDs(mLEDcurrent[0], mLEDcurrent[1]);
            Thread.Sleep(50);

            Mat[] mains = new Mat[OmmRefExposure.Length];
            try
            {
                for (int k = 0; k < OmmRefExposure.Length; k++)
                {
                    SetExposure(0, OmmRefExposure[k]);
                    m__G.oCam[0].GrabLoadCropImg(0, false);                     //  노출 변경 전에 노광이 시작된 프레임은 버린다
                    mains[k] = m__G.oCam[0].GrabLoadCropImg(0, false).Clone(); //  780x460 Main
                    m__G.oCam[0].mOmmRefImg[k] = m__G.oCam[0].ComposeTriggeredImage(0);  //  저장용 1330x460
                }
            }
            finally
            {
                SetExposure(0, m__G.sRecipe.iExposure);    //  예외가 나도 노출시간 원상복귀
                bHaltLive = true;
                IsLiveCropStop = true;
            }

            bool ok = m__G.oCam[0].SetOmmReference(mains);
            foreach (Mat m in mains)
                m?.Dispose();
            return ok;
        }

        //  Load BMP : folder 의 OmmRef 3장으로 PseudoOMM 기준 계산. 결과 문자열은 로그용 ( OK / FAIL / Not Found )
        private string LoadOmmReference(string folder)
        {
            Mat[] mains = new Mat[MILlib.OmmRefFileNames.Length];
            try
            {
                for (int k = 0; k < mains.Length; k++)
                {
                    string f = Path.Combine(folder, MILlib.OmmRefFileNames[k]);
                    if (!File.Exists(f))
                        return "Not Found";
                    DecodedBMP d = DecodeBMP(f);
                    mains[k] = new Mat(460, 780, MatType.CV_8UC1);
                    mains[k].SetArray(d.Main);
                }
                return m__G.oCam[0].SetOmmReference(mains) ? "OK" : "FAIL";
            }
            catch (Exception)
            {
                return "FAIL";
            }
            finally
            {
                foreach (Mat m in mains)
                    m?.Dispose();
            }
        }

        public int mMarkID = 0;
        public void FindIDmark(Mat cropImg)
        {
            Rect IDmarkRegion = new Rect();
            IDmarkRegion.X = (int)(m__G.oCam[0].mDetectedMarkPos[0][1].X * MILlib.mFAL.mModelScale + 38);
            IDmarkRegion.Y = (int)(m__G.oCam[0].mDetectedMarkPos[0][1].Y * MILlib.mFAL.mModelScale + 3);
            IDmarkRegion.Width = (int)(m__G.oCam[0].mDetectedMarkPos[0][0].X - m__G.oCam[0].mDetectedMarkPos[0][1].X - 9) * MILlib.mFAL.mModelScale;
            IDmarkRegion.Height = 36;// (int)(180 - (m__G.oCam[0].mDetectedMarkPos[0][0].Y + m__G.oCam[0].mDetectedMarkPos[0][1].Y) * MILlib.mFAL.mModelScale / 2);
            if (IDmarkRegion.X < 1 || IDmarkRegion.Y < 1 || IDmarkRegion.Width < 1 || IDmarkRegion.Height < 1)
                mMarkID = 0;
            else
            {
                Mat IDmarkImg = cropImg.SubMat(IDmarkRegion);
                //Cv2.ImShow("A", IDmarkImg);
                mMarkID = MILlib.mFAL.FindMarkID(IDmarkImg);
            }
        }

        public Point2d[] mMarkShift = new Point2d[3];
        // public Point2d[] mMarkShift = new Point2d[3]; 
        public byte[] MakeMarkShift()
        {
            byte[] dataBuf = new byte[8 * 6];
            int curCount = 0;
            byte[] data;
            data = BitConverter.GetBytes(mMarkShift[0].X);
            Array.Copy(data, 0, dataBuf, curCount, data.Length);
            curCount += data.Length;

            data = BitConverter.GetBytes(mMarkShift[0].Y);
            Array.Copy(data, 0, dataBuf, curCount, data.Length);
            curCount += data.Length;

            data = BitConverter.GetBytes(mMarkShift[1].X);
            Array.Copy(data, 0, dataBuf, curCount, data.Length);
            curCount += data.Length;

            data = BitConverter.GetBytes(mMarkShift[1].Y);
            Array.Copy(data, 0, dataBuf, curCount, data.Length);
            curCount += data.Length;

            data = BitConverter.GetBytes(mMarkShift[2].X);
            Array.Copy(data, 0, dataBuf, curCount, data.Length);
            curCount += data.Length;

            data = BitConverter.GetBytes(mMarkShift[2].Y);
            Array.Copy(data, 0, dataBuf, curCount, data.Length);
            //curCount += data.Length;

            return dataBuf;
        }
        public void FindCarrierToDummyShift()
        {
            CameraReset(2, true);
            m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
            m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
            Thread.Sleep(50);

            ManualFindMarks(0, false, false);   //  Fiducial Mark 찾기

            m__G.fVision.SetExposure(0, 700);

            Thread.Sleep(10);
            Point2d lCarrierRefPt = FineCarrierRef();   //   기준점 찾기
            //Point2d lCarrierRefPt = new Point2d();

            m__G.fVision.SetOrgExposure(0); //  노출시간 원상복귀

            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    m__G.fVision.DrawMarkDetectedWithDummyShift((int)lCarrierRefPt.X, (int)lCarrierRefPt.Y);
                });
            }
            else
            {
                m__G.fVision.DrawMarkDetectedWithDummyShift((int)lCarrierRefPt.X, (int)lCarrierRefPt.Y);
            }
            Thread.Sleep(10);

            mMarkShift[0].X = -18.3333 * MILlib.mFAL.mFZM.mScaleX[1] * ((m__G.oCam[0].mAzimuthPts[1][8].X + m__G.oCam[0].mAzimuthPts[1][8].X) / 2 - lCarrierRefPt.X);
            mMarkShift[0].Y = -18.3333 * MILlib.mFAL.mFZM.mScaleY[1] * ((m__G.oCam[0].mAzimuthPts[1][8].Y + m__G.oCam[0].mAzimuthPts[1][8].Y) / 2 - lCarrierRefPt.Y);
            mMarkShift[1].X = -18.3333 * MILlib.mFAL.mFZM.mScaleX[1] * ((m__G.oCam[0].mAzimuthPts[1][10].X + m__G.oCam[0].mAzimuthPts[1][10].X) / 2 - lCarrierRefPt.X + 260);
            mMarkShift[1].Y = -18.3333 * MILlib.mFAL.mFZM.mScaleY[1] * ((m__G.oCam[0].mAzimuthPts[1][10].Y + m__G.oCam[0].mAzimuthPts[1][10].Y) / 2 - lCarrierRefPt.Y);
            //mMarkShift[2].X = -18.3333 * MILlib.mFAL.mFZM.mScaleX[1] * ((m__G.oCam[0].mAzimuthPts[1][6].X + m__G.oCam[0].mAzimuthPts[1][6].X) / 2 - lCarrierRefPt.X + 130);
            //mMarkShift[2].Y = -18.3333 * MILlib.mFAL.mFZM.mScaleY[1] * ((m__G.oCam[0].mAzimuthPts[1][6].Y + m__G.oCam[0].mAzimuthPts[1][6].Y) / 2 - lCarrierRefPt.Y);
            string lstr = "CarrierShift(um) >\t" + mMarkShift[0].X.ToString("F1") + "\t " + mMarkShift[0].Y.ToString("F1") + "\t "
                        + mMarkShift[1].X.ToString("F1") + "\t " + mMarkShift[1].Y.ToString("F1") + "\t "
                        + mMarkShift[2].X.ToString("F1") + "\t " + mMarkShift[2].Y.ToString("F1") + "\tfrom (" + lCarrierRefPt.X.ToString("F3") + "," + lCarrierRefPt.Y.ToString("F3") + ")\r\n";
            tbInfo.Text += lstr;

            CameraReset(2, false);
        }
        public int FineCarrierCount = 0;
        public Point2d FineCarrierRef()
        {
            // 예전 기준점 찾기
            ////int TopNX = (int)m__G.oCam[0].mAzimuthPts[1][8].X;
            ////int TopNY = (int)m__G.oCam[0].mAzimuthPts[1][8].Y;
            ////Rect refRoiRegion = new Rect();
            ////refRoiRegion.X = TopNX + 51;
            ////refRoiRegion.Y = TopNY + 6;
            ////refRoiRegion.Width = 44;
            ////refRoiRegion.Height = 44;

            Point2d res = new Point2d();
            double[] cx = new double[2];
            double[] cy = new double[2];
            bool cornerFound = false;
            bool cornerFound2 = false;

            Rect refRoiRegion = new Rect();
            refRoiRegion.X = 665;
            refRoiRegion.Y = 240;
            refRoiRegion.Width = 60;
            refRoiRegion.Height = 90;

            m__G.oCam[0].GrabB(1, true);
            m__G.oCam[0].GrabB(2, true);
            //   영상 2개 확보해서 Avg 취한다.

            Mat lCropImg1 = m__G.oCam[0].LoadCropImgWide(1);
            Mat lCropImg2 = m__G.oCam[0].LoadCropImgWide(2);

            Mat refRoiImg1 = lCropImg1.SubMat(refRoiRegion);
            Mat refRoiImg2 = lCropImg2.SubMat(refRoiRegion);

            string fPath = string.Format("D:\\TestImg_lCropImg1_{0}.bmp", FineCarrierCount);
            lCropImg1.SaveImage(fPath);
            FineCarrierCount++;
            //lCropImg2.SaveImage("D:\\TestImg_lCropImg2.bmp");
            //Cv2.ImShow("A", lCropImg1);
            //Cv2.WaitKey();
            //Cv2.DestroyWindow("A");

            ///////////////////////////////////////////////////////////////////////////////////////////
            ///////////////////////////////
            ///
            ////   다음은 저장된 시험용 영상을 이용하는 경우
            ///
            //string sFilePath = Path.GetFullPath("C:\\CSHTest\\Result\\RawData");
            //if (!Directory.Exists(sFilePath))
            //    Directory.CreateDirectory(sFilePath);

            //OpenFileDialog openFileDialog1 = new OpenFileDialog();
            //openFileDialog1.Filter = "BMP Files (*.bmp)|*.bmp|All Files (*.*)|*.*";
            //openFileDialog1.Multiselect = true;
            //openFileDialog1.InitialDirectory = sFilePath;
            //openFileDialog1.FilterIndex = 2;
            //if (openFileDialog1.ShowDialog() != DialogResult.OK)
            //    return new Point2d();

            //for ( int i=0; i< openFileDialog1.FileNames.Length; i++ )
            //{
            //    lCropImg1 = new Mat(openFileDialog1.FileNames[i], ImreadModes.Grayscale);
            //    lCropImg2 = new Mat();
            //    lCropImg1.CopyTo(lCropImg2);
            //    lCropImg1.CopyTo(MILlib.mFAL.mSourceImg[0]);

            //    refRoiImg1 = lCropImg1.SubMat(refRoiRegion);
            //    refRoiImg2 = lCropImg2.SubMat(refRoiRegion);

            //    cornerFound = CalcTopRight(refRoiImg1, ref cx[0], ref cy[0]);

            //    if (cornerFound )
            //        res = new Point2d((refRoiRegion.X + cx[0]), (refRoiRegion.Y + cy[0]));

            //    string lstr = i.ToString() + "\t" + res.X.ToString("F3") + "\t" + res.Y.ToString("F3") + "\r\n";
            //    tbInfo.Text += lstr;
            //}

            ////////////////////////////////
            ///////////////////////////////////////////////////////////////////////////////////////////

            ///////////////////////////////////////////////////////////////////////////////////////////
            ///////////////////////////////
            //Cv2.ImShow("B", refRoiImg1);
            //Cv2.WaitKey();
            //Cv2.DestroyWindow("B");
            ////////////////////////////////
            ///////////////////////////////////////////////////////////////////////////////////////////


            //  우측 경계 - 기울기 최대 X 좌표,   상측 경계 - 기울기 최대 Y 좌표
            cornerFound = CalcTopRight(refRoiImg1, ref cx[0], ref cy[0]);
            cornerFound2 = CalcTopRight(refRoiImg2, ref cx[1], ref cy[1]);

            if (cornerFound && cornerFound2)
                res = new Point2d((refRoiRegion.X + (cx[0] + cx[1]) / 2), (refRoiRegion.Y + (cy[0] + cy[1]) / 2));

            return res;
        }

        public bool CalcTopRight(Mat lSourceImg, ref double cx, ref double cy)
        {
            byte[] imgBuf = null;
            lSourceImg.GetArray(out imgBuf);
            //Cv2.ImShow("A", lSourceImg);
            //Cv2.WaitKey();
            //Cv2.DestroyWindow("A");

            int nSizeX = lSourceImg.Width;
            int nSizeY = lSourceImg.Height;
            int xmin = 0;
            int xmax = nSizeX - 1;
            int ymin = 0;
            int ymax = nSizeY - 1;
            int xmid = (xmin + xmax) / 2;
            int ymid = (ymin + ymax) / 2;
            int i = 0;
            int j = ymid;
            bool returnValue = true;
            try
            {
                //  사각형의 각 Edge 영역을 대략 찾은 뒤 
                //  각 영역의 중심점을 계산하여 영역을 보정하고, 
                //  보정한 영역에 대해서 중심점을 다시 계산하기를 반복한다.
                //  Top View 의 경우 X 중심점은 X영역 결정 및 Stroke 기준 역할을 하고, y 중심점은 Yaw 계산에 활용된다,.
                double sum = 0;
                double psum = 0;
                double pv = 0;


                //cx = xmid;
                //cy = ymid;
                //return;
                int maxdP = 0;
                int dP = 0;
                int ddP = 0;
                int roiR = 0;  //  Right
                int roiT = 0;  //  Top
                double[] mx = new double[2];
                double[] my = new double[2];
                double[] residueH = new double[2];  //  0 : Left,   1: Right
                double[] residueV = new double[2];  //  0 : Top,    1: Bottom
                //  Edge Search 영역 획득
                int Pleft = 0;
                int Pright = 0;
                int upperArea = 0;
                int lowerArea = 0;
                double middleArea = 0;

                //  Right
                maxdP = 0;
                int xmidR = xmax - 20;

                for (i = xmax - 2; i > xmidR; i--)
                {
                    dP = 0;
                    Pleft = 0;
                    Pright = 0;
                    for (j = ymin; j < ymax; j++)
                    {
                        Pleft += imgBuf[i - 2 + j * nSizeX] + imgBuf[i - 1 + j * nSizeX];
                        Pright += imgBuf[i + 2 + j * nSizeX] + imgBuf[i + 1 + j * nSizeX];
                    }

                    //dP = Pleft - Pright; //  왼쪽이 밝으므로 양수  -> 기존 기준
                    dP = Pright - Pleft; //  오른쪽이 밝으므로 양수  -> 수정 기준 250609

                    if (dP > maxdP)
                    {
                        maxdP = dP;
                        roiR = i - 1;
                    }
                }
                //  Top
                maxdP = 0;
                //int[] dpY = new int[ymid - ymin + 2];
                //string llstr = "";
                for (j = ymin + 4; j < ymin + 34; j++)
                {
                    dP = 0;
                    upperArea = 0;
                    lowerArea = 0;
                    middleArea = 0;
                    for (i = 0; i <= roiR; i++)
                    {
                        //middleArea += imgBuf[i + j * nSizeX];
                        upperArea += imgBuf[i + (j - 1) * nSizeX] + imgBuf[i + (j - 2) * nSizeX] + imgBuf[i + (j - 3) * nSizeX] + imgBuf[i + (j - 4) * nSizeX];
                        lowerArea += imgBuf[i + (j + 1) * nSizeX] + imgBuf[i + (j + 2) * nSizeX] + imgBuf[i + (j + 3) * nSizeX] + imgBuf[i + (j + 4) * nSizeX];
                        ddP = upperArea - lowerArea;
                        dP += ddP;
                    }
                    //upperArea = upperArea / roiR;
                    //lowerArea = lowerArea / roiR;
                    //middleArea = middleArea / roiR;

                    if (dP > maxdP) // 내측 밝고 외측 어두운 경계
                    {
                        maxdP = dP;
                        roiT = j;
                    }
                }

                ///////////////////////
                ///////////////////////
                //  Edge 영역별 COG 계산
                maxdP = 0;

                double weight = 1;
                for (int k = 0; k < 3; k++)
                {
                    //  Right
                    psum = 0;
                    sum = 0;
                    xmax = Math.Min(roiR + 5, nSizeX - 3);
                    for (j = roiT + 3; j <= roiT + 53; j++)
                    {
                        //if (mIsDebug && k == 4)
                        //    lstr = j.ToString() + ",";
                        for (i = roiR - 4; i <= xmax; i++)
                        {
                            if (i == (roiR - 4))
                                weight = 1 - residueH[1];
                            else if (i == (roiR + 4))
                                weight = residueH[1];
                            else
                                weight = 1;

                            //pv = imgBuf[i - 1 + j * nSizeX] - imgBuf[i + 1 + j * nSizeX];   //  왼쪽이 밝을 때
                            pv = imgBuf[i + 1 + j * nSizeX] - imgBuf[i - 1 + j * nSizeX] + imgBuf[i + 2 + j * nSizeX] - imgBuf[i - 2 + j * nSizeX];   //  오른쪽이 밝을 때

                            if (pv < 0)
                                pv = 0;

                            psum += weight * pv * i;
                            sum += weight * pv;
                            //if (mIsDebug && k == 4)
                            //    lstr += p_Value[iBuf][i + j * nSizeX].ToString() + ",";
                        }
                        //if (mIsDebug && k == 4)
                        //    wr.WriteLine(lstr);
                    }
                    //if (mIsDebug && k == 4)
                    //    wr.Close();
                    if (sum > 0)
                    {
                        mx[1] = psum / sum;
                        roiR = (int)(mx[1] + 0.5);
                        residueH[1] = mx[1] - roiR;
                    }
                    else
                        mx[1] = roiR;

                    //  Top
                    psum = 0;
                    sum = 0;
                    ymin = Math.Max(2, roiT - 7);

                    for (j = ymin; j <= roiT + 7; j++)
                    {
                        if (j >= nSizeY || j < 1)
                            continue;
                        //if (mIsDebug && k == 4)
                        //    lstr = j.ToString() + ",";

                        if (j == (roiT - 7))
                            weight = 1 - residueV[0];
                        else if (j == (roiT + 7))
                            weight = residueV[0];
                        else
                            weight = 1;

                        for (i = 0; i < roiR; i++)
                        {
                            if (i == nSizeX)
                                break;

                            pv = imgBuf[i + (j - 2) * nSizeX] + imgBuf[i + (j - 1) * nSizeX] - imgBuf[i + (j + 1) * nSizeX] - imgBuf[i + (j + 2) * nSizeX];
                            if (pv < 0) pv = 0;
                            psum += weight * pv * j;
                            sum += weight * pv;
                            //if (mIsDebug && k == 4)
                            //    lstr += p_Value[iBuf][i + j * nSizeX].ToString() + ",";
                        }
                        //if (mIsDebug && k == 4)
                        //    wr.WriteLine(lstr);
                    }
                    //if (mIsDebug && k == 4)
                    //    wr.Close();
                    if (sum > 0)
                    {
                        my[0] = psum / sum;
                        roiT = (int)(my[0] + 0.5);
                        residueV[0] = my[0] - roiT;
                    }
                    else
                        my[0] = roiT;

                    cx = mx[1];
                    cy = my[0];
                }
                //MessageBox.Show("m_nCam=" + m_nCam.ToString() + " X " + mx[0].ToString("F1") + "-" + mx[1].ToString("F1") + " Y " + my[0].ToString("F1") + "-" + my[1].ToString("F1") + "\r\nL R T B"
                //    + roiL.ToString() + "-" + roiR.ToString() + " " + roiT.ToString() + " " + roiB.ToString());
                //  cx cy 저장
            }
            catch
            {
                return false;
            }
            return true;
        }
        private void Grab_Initial_Click(object sender, EventArgs e)
        {
            GrabInitalMark(true);

            //FindCarrierToDummyShift();
        }

        private void button9_Click_1(object sender, EventArgs e)
        {
            int camCount = 2;


            if (!File.Exists(m__G.m_RootDirectory + "\\DoNotTouch\\CameraID.txt"))
            {
                MessageBox.Show("Camera ID not exists.");
                return;
            }
            try
            {
                BaslerCam[0].Close();
                Thread.Sleep(100);
                BaslerCam[0].Open();
            }
            catch
            {
                ;
            }
            ReadOrgROI(camCount);

            BaslerCam[0].Parameters[PLCamera.TriggerMode].SetValue("On");

            m__G.mCamCount = 1;

            m_FocusedLED = 0;


            for (int i = 0; i < m__G.mCamCount; i++)
                SetNewROIXY(i, v_OrgROIH_min[i], v_OrgROIH_min[i] + v_OrgROIH_width[i], v_OrgROIV_min[i], v_OrgROIV_min[i] + v_OrgROIV_height[i]);

            //ReadZeroGap(m__G.mCamCount);
            //ReadCalibrationTiltData();

            if (InvokeRequired)
                BeginInvoke((MethodInvoker)delegate
                {
                    m__G.oCam[0].SelectWindow(panelCam0.Handle);
                });
            else
                m__G.oCam[0].SelectWindow(panelCam0.Handle);

            m__G.oCam[0].DisplayZoom(ZoomFactor, ZoomFactor);

            BaslerCam[0].Parameters[PLCamera.ClTapGeometry].SetValue("Geometry1X10_1Y");
            //BaslerCam[0].Parameters[PLCamera.ReverseX].SetValue(true);
            //BaslerCam[0].Parameters[PLCamera.ReverseY].SetValue(false);
            BaslerCam[0].Parameters[PLCamera.GainRaw].SetValue(v_OrgGain[0]);
            BaslerCam[0].Parameters[PLCamera.GammaEnable].SetValue(true);

            m__G.oCam[0].SetBlobAreaMinMax(m_BlobAreaMin, m_BlobAreaMax);
            string strScaleRotation = m__G.m_RootDirectory + "\\DoNotTouch\\ScaleNOpticalR.txt";
            double stop = 0;
            double sside = 0;
            double rtop = 0;
            double rside = 0;

            m__G.oCam[0].LoadScaleNOpticalRotation(strScaleRotation, ref stop, ref sside, ref rtop, ref rside);
            SetExposure(0, m__G.sRecipe.iExposure);
            SetRawGainNGamma(m__G.sRecipe.iRawGain, m__G.sRecipe.iGamma);
            SetEdgeBand(m__G.sRecipe.iEdgeBand);

            cbContinuosMode.Enabled = true;

        }
        public void ReadSerialPort()
        {
            //BinaryReader br = new BinaryReader(fs);


            // Create a new SerialPort object with default settings.
            SerialPort _serialPort = new SerialPort();
            _serialPort.PortName = "COM1";
            _serialPort.BaudRate = 19200;
            _serialPort.Parity = Parity.None;
            _serialPort.DataBits = 8;
            _serialPort.StopBits = StopBits.One;
            _serialPort.Handshake = Handshake.None;
            _serialPort.ReadTimeout = 500;
            _serialPort.WriteTimeout = 500;

            _serialPort.Open();
            List<byte> allBytes = null;

            string cmdReadPosition = "GA01\r\n";
            char[] data = cmdReadPosition.ToCharArray();
            _serialPort.Write(data, 0, data.Length);
            Thread.Sleep(1);

            _serialPort.BaseStream.Flush();
            _serialPort.DiscardInBuffer();
            int c = 1;
            while (c != 0)
            {
                c = _serialPort.ReadByte();
                allBytes.Add((byte)c);
            }
            string resStr = allBytes.ToString();

            _serialPort.Close();
        }

        public int[] ExtractStablizedIndex(double[][] measure, int focusedAxis)
        {
            List<int> resIndex = new List<int>();
            int numLine = measure.Length;
            int i = 2;
            double preDelta = 0;
            double oldDelta = 0;
            double postDelta = 0;
            bool settled = false;
            while (i < numLine - 1)
            {
                //  측정이 제대로 안된 점이 있는 경우 Skip
                bool bValidLine = true;
                for (int di = 6; di < 16; di++)
                {
                    if (measure[i][di] == 0)
                    {
                        bValidLine = false;
                        break;
                    }
                }
                if (!bValidLine)
                {
                    i += 2;
                    continue;
                }

                oldDelta = Math.Abs(measure[i - 2][focusedAxis] - measure[i][focusedAxis]);
                preDelta = Math.Abs(measure[i - 1][focusedAxis] - measure[i][focusedAxis]);
                postDelta = Math.Abs(measure[i][focusedAxis] - measure[i + 1][focusedAxis]);
                if (oldDelta < 0.4 && preDelta < 0.4)
                {
                    if (postDelta > 0.5)
                    {
                        resIndex.Add(i);
                        i += 2;
                        settled = false;
                        continue;
                    }
                    else if (postDelta < 0.4)
                    {
                        i++;
                        settled = true;
                        continue;
                    }
                    else if (postDelta > 0.4)
                    {
                        if (Math.Abs(measure[i - 1][focusedAxis] - measure[i + 1][focusedAxis]) > 0.4)
                        {
                            resIndex.Add(i);
                            i += 2;
                            settled = false;
                            continue;
                        }
                        else
                        {
                            i++;
                            settled = true;
                            continue;
                        }
                    }
                }
                else
                    settled = false;

                i++;
            }
            if (settled == true)
                resIndex.Add(numLine - 1);

            return resIndex.ToArray();
        }

        double mZCalAvgY1Y2pp = 0;
        double mZCalY3pp = 0;
        double mYCalAvgY1Y2pp = 0;
        double mYCalY3pp = 0;
        double mEstimatedEastViewYscale = 0;

        //public void JH_SK_CreateLUTfromMeasuredData(double[][] measure, string axis, string cameraID, bool IsRemote = false)
        //{
        //    if (MILlib.mFAL.mFZM == null)
        //    {
        //        MessageBox.Show("mFZM not loaded.");
        //        return;
        //    }

        //    string AdminPathName = m__G.m_RootDirectory + "\\DoNotTouch\\Admin\\";
        //    string DoNotTouchPathName = m__G.m_RootDirectory + "\\DoNotTouch\\";
        //    if (!Directory.Exists(AdminPathName))
        //        Directory.CreateDirectory(AdminPathName);

        //    int fullLength = measure.Length;
        //    StreamWriter wr = null;
        //    //  measure[i] 에는 X,Y,Z,TX,TY,TZ,X1,Y1,X2,Y2, ... , X5,Y5, SZ, SX, SY, Stx, Sty 의 총 21개 데이터가 들어있다.

        //    //  안정화 유효데이터를 추출한다.
        //    //  각 유효Index 에서의 데이터배열을 별도 List 에 저장한다.

        //    List<double[]> stablizedData = new List<double[]>();

        //    int effLength = 0;
        //    //double a = 0;
        //    //double b = 0;
        //    int[] effIndex = null;
        //    FZMath.Point2D[] szy1 = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] szy2 = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] szy3 = new FZMath.Point2D[effLength];

        //    FZMath.Point2D[] sZZ = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sXX = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sYY = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sTXTX = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sTYTY = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sTZTZ = new FZMath.Point2D[effLength];

        //    FZMath.Point2D[] sXtoY = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sXtoZ = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sXtoTX = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sXtoTY = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sXtoTZ = new FZMath.Point2D[effLength];

        //    FZMath.Point2D[] sYtoX = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sYtoZ = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sYtoTX = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sYtoTY = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sYtoTZ = new FZMath.Point2D[effLength];

        //    FZMath.Point2D[] sZtoX = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sZtoY = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sZtoTX = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sZtoTY = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sZtoTZ = new FZMath.Point2D[effLength];

        //    FZMath.Point2D[] sTXtoTY = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sTXtoTZ = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sTYtoTX = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sTYtoTZ = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sTZtoTX = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sTZtoTY = new FZMath.Point2D[effLength];

        //    double[] XtoXab = new double[3];
        //    double[] YtoYab = new double[3];
        //    double[] ZtoZab = new double[3];
        //    double[] TXtoTXab = new double[3];
        //    double[] TYtoTYab = new double[3];
        //    double[] TZtoTZab = new double[3];

        //    double[] XtoYab = new double[3];
        //    double[] XtoZab = new double[3];
        //    double[] XtoTXab = new double[2];
        //    double[] XtoTYab = new double[2];
        //    double[] XtoTZab = new double[2];

        //    double[] YtoXab = new double[3];
        //    double[] YtoZab = new double[3];
        //    double[] YtoTXab = new double[2];
        //    double[] YtoTYab = new double[2];
        //    double[] YtoTZab = new double[2];

        //    double[] ZtoXab = new double[3];
        //    double[] ZtoYab = new double[3];
        //    double[] ZtoTXab = new double[3];
        //    double[] ZtoTYab = new double[3];
        //    double[] ZtoTZab = new double[3];

        //    double[] TXtoTYab = new double[3];
        //    double[] TXtoTZab = new double[3];

        //    double[] TYtoTXab = new double[3];
        //    double[] TYtoTZab = new double[3];

        //    double[] TZtoTXab = new double[3];
        //    double[] TZtoTYab = new double[3];

        //    if (!IsRemote)
        //    {
        //        switch (axis)
        //        {
        //            case "Z":
        //                effIndex = ExtractStablizedIndex(measure, 2);
        //                break;

        //            case "X":
        //                effIndex = ExtractStablizedIndex(measure, 0);
        //                break;
        //            case "Y":
        //                effIndex = ExtractStablizedIndex(measure, 1);
        //                break;
        //            case "TX":
        //                effIndex = ExtractStablizedIndex(measure, 3);
        //                break;
        //            case "TY":
        //                effIndex = ExtractStablizedIndex(measure, 4);
        //                break;
        //            default:
        //                break;
        //        }
        //        effLength = effIndex.Length;

        //        for (int i = 0; i < effLength; i++)
        //        {
        //            szy1[i] = new FZMath.Point2D();
        //            szy2[i] = new FZMath.Point2D();
        //            szy3[i] = new FZMath.Point2D();

        //            sZZ[i] = new FZMath.Point2D();
        //            sXX[i] = new FZMath.Point2D();
        //            sYY[i] = new FZMath.Point2D();
        //            sTXTX[i] = new FZMath.Point2D();
        //            sTYTY[i] = new FZMath.Point2D();
        //            sTZTZ[i] = new FZMath.Point2D();

        //            sXtoTX[i] = new FZMath.Point2D();
        //            sXtoTY[i] = new FZMath.Point2D();
        //            sXtoTZ[i] = new FZMath.Point2D();
        //            sYtoTX[i] = new FZMath.Point2D();
        //            sYtoTY[i] = new FZMath.Point2D();
        //            sYtoTZ[i] = new FZMath.Point2D();
        //            sZtoTX[i] = new FZMath.Point2D();
        //            sZtoTY[i] = new FZMath.Point2D();
        //            sZtoTZ[i] = new FZMath.Point2D();

        //            sTXtoTY[i] = new FZMath.Point2D();
        //            sTXtoTZ[i] = new FZMath.Point2D();
        //            sTYtoTX[i] = new FZMath.Point2D();
        //            sTYtoTZ[i] = new FZMath.Point2D();
        //            sTZtoTX[i] = new FZMath.Point2D();
        //            sTZtoTY[i] = new FZMath.Point2D();
        //        }

        //        if (effLength == 0)
        //        {
        //            if (InvokeRequired)
        //            {
        //                BeginInvoke((MethodInvoker)delegate
        //                {
        //                    tbInfo.Text += "Stabilized data not found\r\n";
        //                    tbInfo.SelectionStart = tbInfo.Text.Length;
        //                    tbInfo.ScrollToCaret();
        //                });
        //            }
        //            else
        //            {
        //                tbInfo.Text += "Stabilized data not found\r\n";
        //                tbInfo.SelectionStart = tbInfo.Text.Length;
        //                tbInfo.ScrollToCaret();
        //            }
        //            return;

        //        }
        //        for (int i = 0; i < effLength; i++)
        //        {
        //            double[] lstbData = new double[22];
        //            for (int j = 0; j < 22; j++)
        //                lstbData[j] = measure[effIndex[i]][j];

        //            stablizedData.Add(lstbData);
        //        }
        //    }
        //    else
        //    {
        //        //  Remote or Auto Calibration
        //        effLength = measure.Length;

        //        szy1 = new FZMath.Point2D[effLength];
        //        szy2 = new FZMath.Point2D[effLength];
        //        szy3 = new FZMath.Point2D[effLength];

        //        sZZ = new FZMath.Point2D[effLength];
        //        sXX = new FZMath.Point2D[effLength];
        //        sYY = new FZMath.Point2D[effLength];
        //        sTXTX = new FZMath.Point2D[effLength];
        //        sTYTY = new FZMath.Point2D[effLength];
        //        sTZTZ = new FZMath.Point2D[effLength];

        //        sXtoY = new FZMath.Point2D[effLength];
        //        sXtoZ = new FZMath.Point2D[effLength];
        //        sXtoTX = new FZMath.Point2D[effLength];
        //        sXtoTY = new FZMath.Point2D[effLength];
        //        sXtoTZ = new FZMath.Point2D[effLength];

        //        sYtoX = new FZMath.Point2D[effLength];
        //        sYtoZ = new FZMath.Point2D[effLength];
        //        sYtoTX = new FZMath.Point2D[effLength];
        //        sYtoTY = new FZMath.Point2D[effLength];
        //        sYtoTZ = new FZMath.Point2D[effLength];

        //        sZtoX = new FZMath.Point2D[effLength];
        //        sZtoY = new FZMath.Point2D[effLength];
        //        sZtoTX = new FZMath.Point2D[effLength];
        //        sZtoTY = new FZMath.Point2D[effLength];
        //        sZtoTZ = new FZMath.Point2D[effLength];

        //        sTXtoTY = new FZMath.Point2D[effLength];
        //        sTXtoTZ = new FZMath.Point2D[effLength];

        //        sTYtoTX = new FZMath.Point2D[effLength];
        //        sTYtoTZ = new FZMath.Point2D[effLength];

        //        sTZtoTX = new FZMath.Point2D[effLength];
        //        sTZtoTY = new FZMath.Point2D[effLength];

        //        for (int i = 0; i < effLength; i++)
        //        {
        //            szy1[i] = new FZMath.Point2D();
        //            szy2[i] = new FZMath.Point2D();
        //            szy3[i] = new FZMath.Point2D();

        //            sZZ[i] = new FZMath.Point2D();
        //            sXX[i] = new FZMath.Point2D();
        //            sYY[i] = new FZMath.Point2D();
        //            sTXTX[i] = new FZMath.Point2D();
        //            sTYTY[i] = new FZMath.Point2D();
        //            sTZTZ[i] = new FZMath.Point2D();

        //            sXtoY[i] = new FZMath.Point2D();
        //            sXtoZ[i] = new FZMath.Point2D();
        //            sXtoTX[i] = new FZMath.Point2D();
        //            sXtoTY[i] = new FZMath.Point2D();
        //            sXtoTZ[i] = new FZMath.Point2D();

        //            sYtoX[i] = new FZMath.Point2D();
        //            sYtoZ[i] = new FZMath.Point2D();
        //            sYtoTX[i] = new FZMath.Point2D();
        //            sYtoTY[i] = new FZMath.Point2D();
        //            sYtoTZ[i] = new FZMath.Point2D();

        //            sZtoX[i] = new FZMath.Point2D();
        //            sZtoY[i] = new FZMath.Point2D();
        //            sZtoTX[i] = new FZMath.Point2D();
        //            sZtoTY[i] = new FZMath.Point2D();
        //            sZtoTZ[i] = new FZMath.Point2D();

        //            sTXtoTY[i] = new FZMath.Point2D();
        //            sTXtoTZ[i] = new FZMath.Point2D();

        //            sTYtoTX[i] = new FZMath.Point2D();
        //            sTYtoTZ[i] = new FZMath.Point2D();

        //            sTZtoTX[i] = new FZMath.Point2D();
        //            sTZtoTY[i] = new FZMath.Point2D();
        //        }

        //        for (int i = 0; i < effLength; i++)
        //            stablizedData.Add(measure[i]);
        //    }

        //    //////////////////////////////////////////////////////////////
        //    //////////////////////////////////////////////////////////////
        //    //  전체 데이터를 다 저장하는 파일을 하나 만들어야한다.
        //    StreamWriter lwr = null;
        //    double ProbeYtoSideViewPixel = Math.Sin(40 / 180 * Math.PI) / (5.5 / 0.3);

        //    if (!IsRemote)
        //    {
        //        lwr = new StreamWriter(AdminPathName + "FullData.csv");
        //        lwr.WriteLine("#,X,Y,Z,TX,TY,TZ,X1,Y1,X2,Y2,X3,Y3,X4,Y4,X5,Y5,pX,pY,pZ,pTX,pTY,pTZ,pY2");
        //        int k = 0;
        //        for (int i = 0; i < fullLength; i++)
        //        {
        //            string slstr = i.ToString() + ",";
        //            for (int j = 0; j < 23; j++)
        //                slstr += measure[i][j].ToString("F5") + ",";
        //            if (i == effIndex[k])
        //            {
        //                slstr += "*";
        //                k++;
        //            }
        //            lwr.WriteLine(slstr);
        //            if (k == effLength)
        //                break;
        //        }
        //        lwr.Close();
        //    }

        //    string calName = axis;
        //    if (isAutoCalibrationEastView)
        //    {
        //        calName += "_EastView";
        //    }

        //    string strStabilizedFile = "";
        //    if (mAutoCalibrationCount % 2 == 0)
        //        strStabilizedFile = AdminPathName + "StabilizedData_" + calName + "_Before.csv";
        //    else
        //        strStabilizedFile = AdminPathName + "StabilizedData_" + calName + "_After.csv";

        //    try
        //    {
        //        lwr = new StreamWriter(strStabilizedFile);
        //    }
        //    catch (Exception e)
        //    {
        //        Int64 lnow = (DateTime.Now.ToBinary()) % 1000000;
        //        if (mAutoCalibrationCount % 2 == 0)
        //            strStabilizedFile = AdminPathName + "StabilizedData_" + calName + "_Before" + lnow.ToString() + ".csv";
        //        else
        //            strStabilizedFile = AdminPathName + "StabilizedData_" + calName + "_After" + lnow.ToString() + ".csv";

        //        lwr = new StreamWriter(strStabilizedFile);
        //    }
        //    if (lwr != null)
        //    {
        //        lwr.WriteLine("#,X,Y,Z,TX,TY,TZ,X1,Y1,X2,Y2,X3,Y3,X4,Y4,X5,Y5,pX,pY,pZ,pTX,pTY,pTZ,pY2");
        //        for (int i = 0; i < effLength; i++)
        //        {
        //            string slstr = i.ToString() + ",";
        //            for (int j = 0; j < 23; j++)
        //            {
        //                //if (j < 19 || j == 22)
        //                slstr += stablizedData[i][j].ToString("F5") + ",";
        //                //else
        //                //{
        //                //    //slstr += (RAD_To_MIN * stablizedData[i][j]).ToString("F5") + ",";
        //                //    slstr += (stablizedData[i][j]).ToString("F5") + ",";
        //                //}
        //            }

        //            lwr.WriteLine(slstr);
        //        }
        //        lwr.Close();
        //    }

        //    //////////////////////////////////////////////////////////////
        //    //////////////////////////////////////////////////////////////

        //    //  axis 따라서 List 에 저장된 데이터를 처리한다.
        //    double[] p2ndCoef = new double[3];
        //    double[] p2ndCoef2 = new double[3];
        //    double[] p2ndCoef3 = new double[3];
        //    int fovYoffset = GetROIY(0);
        //    string lstr = "";
        //    switch (axis)
        //    {
        //        case "Z":
        //            //  axis == "Z" : YLUT 의 경우 
        //            //  SZ vs Y1 배열을 생성하여 LMS 의 a,b 를 구한다.
        //            //  데이터 개수가 N 개일 때
        //            //  LUT1_tmp[i] = a * SZ[i] - ( Y1[i] - b )
        //            //  LUT1[i] = ( LUT1_tmp[i - 1] + LUT1_tmp[i] + LUT1_tmp[i + 1] ) / 3 ; 0 < i < N-1
        //            //  LUT1[0] = ( 2 * LUT1_tmp[0] + LUT1_tmp[1]) / 3 ;
        //            //  LUT1[N-1] = ( 2 * LUT1_tmp[N-1] + LUT1_tmp[N-2]) / 3 ;

        //            //  Z scale 도 여기서 구해야 한다. 현재 빠져있다. 2024.3.5

        //            double a1 = 0;
        //            double b1 = 0;
        //            double a2 = 0;
        //            double b2 = 0;
        //            double a3 = 0;
        //            double b3 = 0;

        //            mZCalAvgY1Y2pp = Math.Abs(stablizedData[0][7] - stablizedData[effLength - 1][7] + stablizedData[0][9] - stablizedData[effLength - 1][9]) / 2;
        //            mZCalY3pp = Math.Abs(stablizedData[0][11] - stablizedData[effLength - 1][11]);

        //            //  stablizedData[i][16] : X
        //            //  stablizedData[i][17] : Y
        //            //  stablizedData[i][18] : Z
        //            //  stablizedData[i][19] : TX   rad
        //            //  stablizedData[i][20] : TY   rad
        //            //  stablizedData[i][21] : TZ   rad

        //            for (int i = 0; i < effLength; i++)
        //            {
        //                //szy1[i].X = ( stablizedData[i][16] + stablizedData[i][19] ) / 2;   //  ( Z1 + Z2 ) / 2
        //                //szy1[i].Y = stablizedData[i][7] - stablizedData[i][18] * ProbeYtoSideViewPixel;
        //                szy1[i].X = stablizedData[i][18];   //  Z from 6 axis stage
        //                szy1[i].Y = stablizedData[i][7] - stablizedData[i][17] * ProbeYtoSideViewPixel; // Y1 - probe Y in pixel unit ; from 6 axis stage
        //            }
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(szy1, effLength, ref a1, ref b1);
        //            double[] LUT1_tmp = new double[effLength];
        //            double[] LUT1 = new double[effLength];
        //            for (int i = 0; i < effLength; i++)
        //                LUT1_tmp[i] = a1 * szy1[i].X - (szy1[i].Y - b1);

        //            for (int i = 1; i < effLength - 1; i++)
        //                LUT1[i] = (LUT1_tmp[i - 1] + LUT1_tmp[i] + LUT1_tmp[i + 1]) / 3;

        //            LUT1[0] = (2 * LUT1_tmp[0] + LUT1_tmp[1]) / 3;
        //            LUT1[effLength - 1] = (2 * LUT1_tmp[effLength - 1] + LUT1_tmp[effLength - 2]) / 3;

        //            //  SZ vs Y2 배열을 생성하여 LMS 의 a,b 를 구한다.
        //            //  데이터 개수가 N 개일 때
        //            //  LUT2_tmp[i] = a * SZ[i] - ( Y2[i] - b )
        //            //  LUT2[i] = ( LUT2_tmp[i - 1] + LUT2_tmp[i] + LUT2_tmp[i + 1] ) / 3 ; 0 < i < N-1
        //            //  LUT2[0] = ( 2 * LUT2_tmp[0] + LUT2_tmp[1]) / 3 ;
        //            //  LUT2[N-1] = ( 2 * LUT2_tmp[N-1] + LUT2_tmp[N-2]) / 3 ;
        //            for (int i = 0; i < effLength; i++)
        //            {
        //                //szy2[i].X = ( stablizedData[i][16] + stablizedData[i][19] ) / 2;   //  ( Z1 + Z2 ) / 2
        //                //szy2[i].Y = stablizedData[i][9] - stablizedData[i][18] * ProbeYtoSideViewPixel;
        //                szy2[i].X = stablizedData[i][18];   //  Z from 6 axis stage
        //                szy2[i].Y = stablizedData[i][9] - stablizedData[i][17] * ProbeYtoSideViewPixel; // Y2 - probe Y in pixel unit ; from 6 axis stage
        //            }
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(szy2, effLength, ref a2, ref b2);
        //            double[] LUT2_tmp = new double[effLength];
        //            double[] LUT2 = new double[effLength];
        //            for (int i = 0; i < effLength; i++)
        //                LUT2_tmp[i] = a2 * szy2[i].X - (szy2[i].Y - b2);

        //            for (int i = 1; i < effLength - 1; i++)
        //                LUT2[i] = (LUT2_tmp[i - 1] + LUT2_tmp[i] + LUT2_tmp[i + 1]) / 3;

        //            LUT2[0] = (2 * LUT2_tmp[0] + LUT2_tmp[1]) / 3;
        //            LUT2[effLength - 1] = (2 * LUT2_tmp[effLength - 1] + LUT2_tmp[effLength - 2]) / 3;

        //            //  axis == 0 : YLUT 의 경우 Z scale 도 같이 저장
        //            //  SZ vs Y3 배열을 생성하여 LMS 의 a,b 를 구한다.
        //            //  데이터 개수가 N 개일 때
        //            //  LUT3_tmp[i] = a * SZ[i] - ( Y3[i] - b )
        //            //  LUT3[i] = ( LUT3_tmp[i - 1] + LUT3_tmp[i] + LUT3_tmp[i + 1] ) / 3 ; 0 < i < N-1
        //            //  LUT3[0] = ( 2 * LUT3_tmp[0] + LUT3_tmp[1]) / 3 ;
        //            //  LUT3[N-1] = ( 2 * LUT3_tmp[N-1] + LUT3_tmp[N-2]) / 3 ;
        //            for (int i = 0; i < effLength; i++)
        //            {
        //                //szy3[i].X = ( stablizedData[i][16] + stablizedData[i][19] ) / 2;   //  ( Z1 + Z2 ) / 2
        //                //szy3[i].Y = stablizedData[i][11] - stablizedData[i][18] * ProbeYtoSideViewPixel;
        //                szy3[i].X = stablizedData[i][18];      //  Z from 6 axis stage
        //                szy3[i].Y = stablizedData[i][11] - stablizedData[i][17] * ProbeYtoSideViewPixel; // Y3 - probe Y in pixel unit ; from 6 axis stage
        //            }
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(szy3, effLength, ref a3, ref b3);
        //            double[] LUT3_tmp = new double[effLength];
        //            double[] LUT3 = new double[effLength];
        //            for (int i = 0; i < effLength; i++)
        //                LUT3_tmp[i] = a3 * szy3[i].X - (szy3[i].Y - b3);

        //            for (int i = 1; i < effLength - 1; i++)
        //                LUT3[i] = (LUT3_tmp[i - 1] + LUT3_tmp[i] + LUT3_tmp[i + 1]) / 3;

        //            LUT3[0] = (2 * LUT3_tmp[0] + LUT3_tmp[1]) / 3;
        //            LUT3[effLength - 1] = (2 * LUT3_tmp[effLength - 1] + LUT3_tmp[effLength - 2]) / 3;

        //            //  Z scale
        //            // 241206 YLUT 제거 후, Z scale 2차로 변경
        //            for (int i = 0; i < effLength; i++)
        //            {
        //                sZZ[i].Y = stablizedData[i][18];        //  Z from 6 axis stage
        //                sZZ[i].X = stablizedData[i][2];         //  Z 변위의 CSHead 측정값
        //            }
        //            //MILlib.mFAL.mFZM.mcLMS1stPoly(szz, effLength, ref a, ref b);
        //            //a = a * 0.9993; // 0.9992; // 헥사포드 Cal 변경
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sZZ, effLength, ref ZtoZab);

        //            //a = (a - 1) * 0.4 + 1; 
        //            //  YLUT 에 의한 Scale 보상이 있으므로 측정된 Scale 의 40% 만 보상해준다. 40% 는 실험적으로 확인됬으나,
        //            //  정규 Calibration 시에는 얻어진 결과에 따라 Z Scale 을 직접 조정해줘야 할 것으로 예상.
        //            //  Scale 만 조정해가면서 수차례 반복 필요
        //            //  LUT 가 PP를 최소화하는 방식이 아니고 LMS 오차가 최소화되는 방향이므로 Z scale 수작업 조정 필요 


        //            if (mAutoCalibrationCount % 2 == 0 && !isAutoCalibrationEastView)
        //            {
        //                string srcFile = AdminPathName + "YLUT" + cameraID + ".csv";
        //                string destFile = DoNotTouchPathName + "YLUT" + cameraID + ".csv";
        //                wr = new StreamWriter(srcFile);
        //                wr.WriteLine("Y Index," + fovYoffset.ToString() + ",Z Scale," + ZtoZab[1].ToString());
        //                wr.WriteLine("Y1," + a1.ToString() + ",Y2," + a2.ToString() + ",Y3," + a3.ToString());
        //                for (int i = 0; i < effLength; i++)
        //                {
        //                    wr.WriteLine(szy1[i].Y.ToString() + "," + LUT1[i].ToString() + "," + szy2[i].Y.ToString() + "," + LUT2[i].ToString() + "," + szy3[i].Y.ToString() + "," + LUT3[i].ToString());
        //                }
        //                wr.Close();
        //                System.IO.File.Copy(srcFile, destFile, true);
        //            }

        //            /////////////////////////////////////////////////////////////////////////////////
        //            //  Z to X 계산
        //            //  Z vs X - Xprobe , Z vs Y - Yprobe                 
        //            for (int i = 0; i < effLength; i++)
        //            {
        //                //sZtoX[i] = new FZMath.Point2D(szy1[i].X, stablizedData[i][0] - stablizedData[i][17]);   //  X - probe X
        //                //sZtoY[i] = new FZMath.Point2D(szy1[i].X, stablizedData[i][1] - stablizedData[i][18]);   //  Y - probe Y
        //                sZtoX[i] = new FZMath.Point2D(sZZ[i].X, stablizedData[i][0] - stablizedData[i][16]);   //  X - probe X from 6 axis stage
        //                sZtoY[i] = new FZMath.Point2D(sZZ[i].X, stablizedData[i][1] - stablizedData[i][17]);   //  Y - probe Y from 6 axis stage

        //                sZtoTX[i] = new FZMath.Point2D(sZZ[i].X, stablizedData[i][3] - stablizedData[i][19]);   //  X - probe X from 6 axis stage
        //                sZtoTY[i] = new FZMath.Point2D(sZZ[i].X, stablizedData[i][4] - stablizedData[i][20]);   //  Y - probe Y from 6 axis stage
        //                sZtoTZ[i] = new FZMath.Point2D(sZZ[i].X, stablizedData[i][5] - stablizedData[i][21]);   //  Y - probe Y from 6 axis stage
        //            }

        //            MILlib.mFAL.mFZM.mcLMS1stPoly(sZtoX, effLength, ref ZtoXab[0], ref ZtoXab[1]);
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(sZtoY, effLength, ref ZtoYab[0], ref ZtoYab[1]);

        //            MILlib.mFAL.mFZM.mcLMS1stPoly(sZtoTX, effLength, ref ZtoTXab[0], ref ZtoTXab[1]);
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(sZtoTY, effLength, ref ZtoTYab[0], ref ZtoTYab[1]);
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(sZtoTZ, effLength, ref ZtoTZab[0], ref ZtoTZab[1]);

        //            if (!isAutoCalibrationEastView)
        //            {
        //                // ZtoX, ZtoY 수정
        //                //double aZtoX = 0;
        //                //double aZtoY = 0;
        //                //MILlib.mFAL.mFZM.mcLMS1stPoly(sZtoX, effLength, ref aZtoX, ref b);
        //                //MILlib.mFAL.mFZM.mcLMS1stPoly(sZtoY, effLength, ref aZtoY, ref b);
        //                lstr = $"ZZ Scale\t{ZtoZab[0]:E5}\t{ZtoZab[1]:E5}\t{ZtoZab[2]:E5}\r\n";
        //                lstr += $"ZtoX\t{ZtoXab[0]:E5}\r\n";
        //                lstr += $"ZtoY\t{ZtoYab[0]:E5}\r\n";


        //                if (mAutoCalibrationCount % 2 == 0)
        //                {
        //                    string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + cameraID + ".txt";
        //                    StreamReader sr = new StreamReader(scaleNthetaFile);
        //                    string allstr = sr.ReadToEnd();
        //                    sr.Close();
        //                    string[] allLines = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    string[] strZscaleLine = allLines[2].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[2] = ZtoZab[0].ToString("E5") + "\t" + ZtoZab[1].ToString("E5") + "\t" + ZtoZab[2].ToString("E5") + "\t//";
        //                    for (int i = 1; i < strZscaleLine.Length; i++)
        //                        allLines[2] += strZscaleLine[i];

        //                    string[] strZtoXLine = allLines[6].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[6] = ZtoXab[0].ToString("E5") + "\t//";
        //                    for (int i = 1; i < strZtoXLine.Length; i++)
        //                        allLines[6] += strZtoXLine[i];

        //                    string[] strZtoYLine = allLines[7].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[7] = ZtoYab[0].ToString("E5") + "\t//";
        //                    for (int i = 1; i < strZtoYLine.Length; i++)
        //                        allLines[7] += strZtoYLine[i];

        //                    wr = new StreamWriter(scaleNthetaFile);
        //                    for (int i = 0; i < allLines.Length; i++)
        //                    {
        //                        wr.WriteLine(allLines[i]);
        //                    }
        //                    wr.Close();
        //                }
        //            }


        //            //////////////////////////////////////////////////////////////////////////////////

        //            break;
        //        case "X":
        //            //  Axis = 1 : X scale 확인 및 저장
        //            //  SX vs Xavg ( = (X4+X5) / 2 ) 배열을 생성하여 LMS 의 a,b 를 구한다.
        //            //  데이터 개수가 N 개일 때
        //            //  LUTX_tmp[i] = a * SX[i] - ( Xavg[i] - b )
        //            //  LUTX[i] = ( LUTX_tmp[i - 1] + LUTX_tmp[i] + LUTX_tmp[i + 1] ) / 3 ; 0 < i < N-1
        //            //  LUTX[0] = ( 2 * LUTX_tmp[0] + LUTX_tmp[1]) / 3 ;
        //            //  LUTX[N-1] = ( 2 * LUTX_tmp[N-1] + LUTX_tmp[N-2]) / 3 ;
        //            for (int i = 0; i < effLength; i++)
        //            {
        //                sXX[i].Y = stablizedData[i][16];    //  X 변위의 Displacement Sensor 측정값   6 axis stage
        //                sXX[i].X = stablizedData[i][0];     //  X 변위의 CSHead 측정값
        //            }
        //            //MILlib.mFAL.mFZM.mcLMS1stPoly(sXX, effLength, ref a, ref b);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sXX, effLength, ref XtoXab);  //  A[0]X^2 + A[1]X + A[2]

        //            lstr = "XX Scale,\t" + XtoXab[0].ToString("E5") + ",\t" + XtoXab[1].ToString("E5") + ",\t" + XtoXab[2].ToString("E5") + "\r\n";

        //            /////////////////////////////////////////////////////////////////////////////////
        //            //  X to Y ／Ｚ　계산
        //            //  X vs Y - Yprobe , X vs Z - Zprobe

        //            for (int i = 0; i < effLength; i++)
        //            {
        //                //sXtoY[i] = new FZMath.Point2D(sXX[i].X, stablizedData[i][1] - stablizedData[i][18]);
        //                //sXtoZ[i] = new FZMath.Point2D(sXX[i].X, stablizedData[i][2] - (stablizedData[i][16] + stablizedData[i][19]) / 2);
        //                sXtoY[i] = new FZMath.Point2D(sXX[i].X, stablizedData[i][1] - stablizedData[i][17]);    //  Y - probe Y     from 6axis stage
        //                sXtoZ[i] = new FZMath.Point2D(sXX[i].X, stablizedData[i][2] - stablizedData[i][18]);   //  Z - probe Z      from 6axis stage

        //                sXtoTX[i] = new FZMath.Point2D(sXX[i].X, stablizedData[i][3] - stablizedData[i][19]);   //  X - probe X from 6 axis stage
        //                sXtoTY[i] = new FZMath.Point2D(sXX[i].X, stablizedData[i][4] - stablizedData[i][20]);   //  Y - probe Y from 6 axis stage
        //                sXtoTZ[i] = new FZMath.Point2D(sXX[i].X, stablizedData[i][5] - stablizedData[i][21]);   //  Y - probe Y from 6 axis stage
        //            }
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(sXtoY, effLength, ref XtoYab[0], ref XtoYab[1]);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sXtoZ, effLength, ref XtoZab);

        //            MILlib.mFAL.mFZM.mcLMS1stPoly(sXtoTX, effLength, ref XtoTXab[0], ref XtoTXab[1]);
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(sXtoTY, effLength, ref XtoTYab[0], ref XtoTYab[1]);
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(sXtoTZ, effLength, ref XtoTZab[0], ref XtoTZab[1]);

        //            lstr += "XtoY,\t" + XtoYab[0].ToString("E5") + "\r\n";
        //            lstr += "XtoZ,\t" + XtoZab[0].ToString("E5") + ",\t" + XtoZab[1].ToString("E5") + ",\t" + XtoZab[2].ToString("E5") + "\r\n";
        //            lstr += "XtoTX,\t" + XtoTXab[0].ToString("E5") + "\r\n";

        //            /////////////////////////////////////////////////////////////////////////////////
        //            //  X to Y ／Ｚ　계산
        //            //  X vs Y - Yprobe , X vs Z - Zprobe
        //            //////FZMath.Point2D[] sXtoTX = new FZMath.Point2D[effLength];
        //            //////for (int i = 0; i < effLength; i++)
        //            //////{
        //            //////    sXtoTX[i] = new FZMath.Point2D(sXX[i].X, stablizedData[i][3]);
        //            //////}

        //            wr = new StreamWriter(AdminPathName + "XXLUT" + cameraID + ".csv");
        //            //for (int i = 0; i < effLength; i++)
        //            //    lstr += sXtoZ[i].X.ToString("F4") + "," + sXtoZ[i].Y.ToString("F4") + "\r\n";
        //            wr.Write(lstr);
        //            wr.Close();

        //            //////////////////////////////////////////////////////////////////////////////////
        //            if (mAutoCalibrationCount % 2 == 0)
        //            {
        //                string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + cameraID + ".txt";
        //                StreamReader sr = new StreamReader(scaleNthetaFile);
        //                string allstr = sr.ReadToEnd();
        //                sr.Close();
        //                string[] allLines = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                string[] strXXscaleLine = allLines[0].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[0] = XtoXab[0].ToString("E5") + "\t" + XtoXab[1].ToString("E5") + "\t" + XtoXab[2].ToString("E5") + "\t//";
        //                for (int i = 1; i < strXXscaleLine.Length; i++)
        //                    allLines[0] += strXXscaleLine[i];

        //                string[] strXtoYLine = allLines[10].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[10] = XtoYab[0].ToString("E5") + "\t//";
        //                for (int i = 1; i < strXtoYLine.Length; i++)
        //                    allLines[10] += strXtoYLine[i];

        //                string[] strXtoZLine = allLines[11].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[11] = XtoZab[0].ToString("E5") + "\t" + XtoZab[1].ToString("E5") + "\t" + XtoZab[2].ToString("E5") + "\t//";
        //                for (int i = 1; i < strXtoZLine.Length; i++)
        //                    allLines[11] += strXtoZLine[i];

        //                string[] strXtoTXLine = allLines[13].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[13] = XtoTXab[0].ToString("E5") + "\t//";
        //                for (int i = 1; i < strXtoTXLine.Length; i++)
        //                    allLines[13] += strXtoTXLine[i];

        //                wr = new StreamWriter(scaleNthetaFile);
        //                for (int i = 0; i < allLines.Length; i++)
        //                {
        //                    wr.WriteLine(allLines[i]);
        //                }
        //                wr.Close();
        //            }
        //            break;

        //        case "Y":
        //            mYCalAvgY1Y2pp = Math.Abs(stablizedData[0][7] - stablizedData[effLength - 1][7] + stablizedData[0][9] - stablizedData[effLength - 1][9]) / 2;
        //            mYCalY3pp = Math.Abs(stablizedData[0][11] - stablizedData[effLength - 1][11]);
        //            mEstimatedEastViewYscale = (mYCalAvgY1Y2pp + mZCalAvgY1Y2pp) / (mYCalY3pp + mZCalY3pp);

        //            //  Axis = 2 : Y scale 확인 및 저장
        //            //  SY vs Yavg ( = (Y4+Y5) / 2 ) 배열을 생성하여 LMS 의 a,b 를 구한다.
        //            //  데이터 개수가 N 개일 때
        //            //  LUTY_tmp[i] = a * SY[i] - ( Yavg[i] - b )
        //            //  LUTY[i] = ( LUTY_tmp[i - 1] + LUTY_tmp[i] + LUTY_tmp[i + 1] ) / 3 ; 0 < i < N-1
        //            //  LUTY[0] = ( 2 * LUTY_tmp[0] + LUTY_tmp[1]) / 3 ;
        //            //  LUTY[N-1] = ( 2 * LUTY_tmp[N-1] + LUTY_tmp[N-2]) / 3 ;
        //            for (int i = 0; i < effLength; i++)
        //            {
        //                sYY[i].Y = stablizedData[i][17];    //  Y 변위의 Displacement Sensor 측정값   from 6 axis stage
        //                sYY[i].X = stablizedData[i][1];
        //            }
        //            //MILlib.mFAL.mFZM.mcLMS1stPoly(sYY, effLength, ref a, ref b);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sYY, effLength, ref YtoYab);

        //            lstr = "YY Scale,\t" + YtoYab[0].ToString("E5") + ",\t" + YtoYab[1].ToString("E5") + ",\t" + YtoYab[2].ToString("E5") + "\r\n";
        //            /////////////////////////////////////////////////////////////////////////////////
        //            //  X to Y ／Ｚ　계산
        //            //  X vs Y - Yprobe , X vs Z - Zprobe

        //            for (int i = 0; i < effLength; i++)
        //            {
        //                //sYtoX[i] = new FZMath.Point2D(sYY[i].X, stablizedData[i][0] - stablizedData[i][17]);    //  X - probe X
        //                //sYtoZ[i] = new FZMath.Point2D(sYY[i].X, stablizedData[i][2] - (stablizedData[i][16] + stablizedData[i][19]) / 2);   //  Z - probe Z
        //                sYtoX[i] = new FZMath.Point2D(sYY[i].X, stablizedData[i][0] - stablizedData[i][16]);    //  X - probe X     from 6 axis stage
        //                sYtoZ[i] = new FZMath.Point2D(sYY[i].X, stablizedData[i][2] - stablizedData[i][18]);   //  Z - probe Z     from 6 axis stage

        //                sYtoTX[i] = new FZMath.Point2D(sYY[i].X, stablizedData[i][3] - stablizedData[i][19]);   //  X - probe X from 6 axis stage
        //                sYtoTY[i] = new FZMath.Point2D(sYY[i].X, stablizedData[i][4] - stablizedData[i][20]);   //  Y - probe Y from 6 axis stage
        //                sYtoTZ[i] = new FZMath.Point2D(sYY[i].X, stablizedData[i][5] - stablizedData[i][21]);   //  Y - probe Y from 6 axis stage
        //            }
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(sYtoX, effLength, ref YtoXab[0], ref YtoXab[1]);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sYtoZ, effLength, ref YtoZab);

        //            MILlib.mFAL.mFZM.mcLMS1stPoly(sYtoTX, effLength, ref YtoTXab[0], ref YtoTXab[1]);
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(sYtoTY, effLength, ref YtoTYab[0], ref YtoTYab[1]);
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(sYtoTZ, effLength, ref YtoTZab[0], ref YtoTZab[1]);


        //            lstr += "YtoX,\t" + YtoXab[0].ToString("E5") + "\r\n";
        //            lstr += "YtoZ,\t" + YtoZab[0].ToString("E5") + ",\t" + YtoZab[1].ToString("E5") + ",\t" + YtoZab[2].ToString("E5") + "\r\n";
        //            lstr += "YtoTX,\t" + YtoTXab[0].ToString("E5") + "\r\n";

        //            if (isAutoCalibrationEastView)
        //            {
        //                lstr = "EastViewYscale,\t" + mEstimatedEastViewYscale.ToString("F6") + "\r\n";
        //            }

        //            wr = new StreamWriter(AdminPathName + "YYLUT" + cameraID + ".csv");
        //            wr.Write(lstr);
        //            wr.Close();

        //            //////////////////////////////////////////////////////////////////////////////////                    
        //            if (mAutoCalibrationCount % 2 == 0)
        //            {
        //                string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + cameraID + ".txt";
        //                StreamReader sr = new StreamReader(scaleNthetaFile);
        //                string allstr = sr.ReadToEnd();
        //                string[] allLines = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);

        //                sr.Close();
        //                if (isAutoCalibrationEastView)
        //                {
        //                    string[] strEastScaleLine = allLines[12].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[12] = mEstimatedEastViewYscale.ToString("E5") + "\t//";
        //                    for (int i = 1; i < strEastScaleLine.Length; i++)
        //                        allLines[12] += strEastScaleLine[i];
        //                }
        //                else
        //                {
        //                    string[] strYYscaleLine = allLines[1].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[1] = YtoYab[0].ToString("E5") + "\t" + YtoYab[1].ToString("E5") + "\t" + YtoYab[2].ToString("E5") + "\t//";
        //                    for (int i = 1; i < strYYscaleLine.Length; i++)
        //                        allLines[1] += strYYscaleLine[i];

        //                    string[] strYtoXLine = allLines[8].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[8] = YtoXab[0].ToString("E5") + "\t//";
        //                    for (int i = 1; i < strYtoXLine.Length; i++)
        //                        allLines[8] += strYtoXLine[i];

        //                    string[] strYtoZLine = allLines[9].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[9] = YtoZab[0].ToString("E5") + "\t" + YtoZab[1].ToString("E5") + "\t" + YtoZab[2].ToString("E5") + "\t//";
        //                    for (int i = 1; i < strYtoZLine.Length; i++)
        //                        allLines[9] += strYtoZLine[i];

        //                    string[] strYtoTXLine = allLines[14].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[14] = YtoTXab[0].ToString("E5") + "\t//";
        //                    for (int i = 1; i < strYtoTXLine.Length; i++)
        //                        allLines[14] += strYtoTXLine[i];
        //                }

        //                wr = new StreamWriter(scaleNthetaFile);
        //                for (int i = 0; i < allLines.Length; i++)
        //                {
        //                    wr.WriteLine(allLines[i]);
        //                }
        //                wr.Close();
        //            }
        //            break;

        //        //  이하는 YLUTs , X Scale 적용한 후에 수행해야 함.
        //        case "TX":
        //            //  Axis = 3 : TXLUT 의 경우 TX scale 확인 및 저장
        //            //  SY vs TX 배열을 생성하여 LMS 의 a,b 를 구한다.
        //            //  데이터 개수가 N 개일 때
        //            //  LUTY_tmp[i] = a * SY[i] - ( Yavg[i] - b )
        //            //  LUTY[i] = ( LUTY_tmp[i - 1] + LUTY_tmp[i] + LUTY_tmp[i + 1] ) / 3 ; 0 < i < N-1
        //            //  LUTY[0] = ( 2 * LUTY_tmp[0] + LUTY_tmp[1]) / 3 ;
        //            //  LUTY[N-1] = ( 2 * LUTY_tmp[N-1] + LUTY_tmp[N-2]) / 3 ;

        //            //  stablizedData[i][19] : TX   rad
        //            //  stablizedData[i][20] : TY   rad
        //            //  stablizedData[i][21] : TZ   rad

        //            for (int i = 0; i < effLength; i++)
        //            {
        //                sTXTX[i].Y = stablizedData[i][19]; // RAD_To_MIN;    //  Tilt X 를 위한 Z 변위의 Displacement Sensor 측정값에서 CSH Z 변위를 소거된 값이어야 함
        //                sTXTX[i].X = stablizedData[i][3];

        //                sTXtoTY[i] = new FZMath.Point2D(sTXTX[i].X, stablizedData[i][4] - stablizedData[i][20]);   //  Y - probe Y from 6 axis stage
        //                sTXtoTZ[i] = new FZMath.Point2D(sTXTX[i].X, stablizedData[i][5] - stablizedData[i][21]);   //  Y - probe Y from 6 axis stage
        //            }
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sTXTX, effLength, ref TXtoTXab);
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(sTXtoTY, effLength, ref TXtoTYab[0], ref TXtoTYab[1]);
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(sTXtoTZ, effLength, ref TXtoTZab[0], ref TXtoTZab[1]);


        //            lstr += "TX Scale,\t" + TXtoTXab[0].ToString("E5") + ",\t" + TXtoTXab[1].ToString("E5") + ",\t" + TXtoTXab[2].ToString("E5") + "\r\n";

        //            wr = new StreamWriter(AdminPathName + "TXLUT" + cameraID + ".csv");
        //            wr.WriteLine("TX Scale,\t" + TXtoTXab[0].ToString("E5") + ",\t" + TXtoTXab[1].ToString("E5") + ",\t" + TXtoTXab[2].ToString("E5") + "\r\n");
        //            wr.Close();

        //            if (mAutoCalibrationCount % 2 == 0)
        //            {
        //                string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + cameraID + ".txt";
        //                StreamReader sr = new StreamReader(scaleNthetaFile);
        //                string allstr = sr.ReadToEnd();
        //                sr.Close();
        //                string[] allLines = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                string[] strTXscaleLine = allLines[4].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[4] = TXtoTXab[0].ToString("E5") + "\t" + TXtoTXab[1].ToString("E5") + "\t" + TXtoTXab[2].ToString("E5") + "\t//";
        //                for (int i = 1; i < strTXscaleLine.Length; i++)
        //                    allLines[4] += strTXscaleLine[i];

        //                wr = new StreamWriter(scaleNthetaFile);
        //                for (int i = 0; i < allLines.Length; i++)
        //                {
        //                    wr.WriteLine(allLines[i]);
        //                }
        //                wr.Close();
        //            }
        //            break;
        //        case "TY":
        //            //  Axis = 4 : TYLUT 의 경우 TY scale 확인 및 저장
        //            //  SY vs TY 배열을 생성하여 LMS 의 a,b 를 구한다.
        //            //  데이터 개수가 N 개일 때
        //            //  LUTY_tmp[i] = a * SY[i] - ( Yavg[i] - b )
        //            //  LUTY[i] = ( LUTY_tmp[i - 1] + LUTY_tmp[i] + LUTY_tmp[i + 1] ) / 3 ; 0 < i < N-1
        //            //  LUTY[0] = ( 2 * LUTY_tmp[0] + LUTY_tmp[1]) / 3 ;
        //            //  LUTY[N-1] = ( 2 * LUTY_tmp[N-1] + LUTY_tmp[N-2]) / 3 ;
        //            for (int i = 0; i < effLength; i++)
        //            {
        //                sTYTY[i].Y = stablizedData[i][20];// * RAD_To_MIN;    //  Tilt Y 를 위한 Z 변위의 Displacement Sensor 측정값에서 CSH Z 변위를 소거된 값이어야 함
        //                sTYTY[i].X = stablizedData[i][4];

        //                sTYtoTX[i] = new FZMath.Point2D(sTYTY[i].X, stablizedData[i][3] - stablizedData[i][19]);
        //                sTYtoTZ[i] = new FZMath.Point2D(sTYTY[i].X, stablizedData[i][5] - stablizedData[i][21]);
        //            }
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(sTYTY, effLength, ref TYtoTYab[0], ref TYtoTYab[1]);
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(sTYtoTX, effLength, ref TYtoTXab[0], ref TYtoTXab[1]);
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(sTYtoTZ, effLength, ref TYtoTZab[0], ref TYtoTZab[1]);

        //            lstr += "TY Scale,\t" + TYtoTYab[0].ToString("E5") + "\r\n";

        //            wr = new StreamWriter(AdminPathName + "TYLUT" + cameraID + ".csv");
        //            wr.WriteLine("TY Scale," + TYtoTYab[0].ToString());
        //            wr.Close();

        //            if (mAutoCalibrationCount % 2 == 0)
        //            {
        //                string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + cameraID + ".txt";
        //                StreamReader sr = new StreamReader(scaleNthetaFile);
        //                string allstr = sr.ReadToEnd();
        //                sr.Close();
        //                string[] allLines = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                string[] strTYscaleLine = allLines[5].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[5] = TYtoTYab[0].ToString("E5") + "\t//";
        //                for (int i = 1; i < strTYscaleLine.Length; i++)
        //                    allLines[5] += strTYscaleLine[i];

        //                wr = new StreamWriter(scaleNthetaFile);
        //                for (int i = 0; i < allLines.Length; i++)
        //                {
        //                    wr.WriteLine(allLines[i]);
        //                }
        //                wr.Close();
        //            }
        //            break;
        //        default:
        //            break;
        //    }
        //    if (InvokeRequired)
        //        BeginInvoke((MethodInvoker)delegate
        //        {
        //            tbCalibration.Text += lstr;
        //        });
        //    else
        //        tbCalibration.Text += lstr;

        //}

        //public void CreateLUTfromMeasuredData(double[][] measure, string axis, string cameraID, bool IsRemote = false)
        //{
        //    if (MILlib.mFAL.mFZM == null)
        //    {
        //        MessageBox.Show("mFZM not loaded.");
        //        return;
        //    }

        //    string AdminPathName = m__G.m_RootDirectory + "\\DoNotTouch\\Admin\\";
        //    string DoNotTouchPathName = m__G.m_RootDirectory + "\\DoNotTouch\\";
        //    if (!Directory.Exists(AdminPathName))
        //        Directory.CreateDirectory(AdminPathName);

        //    int fullLength = measure.Length;
        //    StreamWriter wr = null;
        //    //  measure[i] 에는 X,Y,Z,TX,TY,TZ,X1,Y1,X2,Y2, ... , X5,Y5, SZ, SX, SY, Stx, Sty 의 총 21개 데이터가 들어있다.

        //    //  안정화 유효데이터를 추출한다.
        //    //  각 유효Index 에서의 데이터배열을 별도 List 에 저장한다.

        //    List<double[]> stablizedData = new List<double[]>();

        //    int effLength = 0;
        //    int[] effIndex = null;
        //    FZMath.Point2D[] szy1 = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] szy2 = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] szy3 = new FZMath.Point2D[effLength];

        //    FZMath.Point2D[] sXX = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sYY = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sZZ = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sTXTX = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sTYTY = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sTZTZ = new FZMath.Point2D[effLength];

        //    FZMath.Point2D[] sXtoY = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sXtoZ = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sXtoTX = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sXtoTY = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sXtoTZ = new FZMath.Point2D[effLength];

        //    FZMath.Point2D[] sYtoX = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sYtoZ = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sYtoTX = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sYtoTY = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sYtoTZ = new FZMath.Point2D[effLength];

        //    FZMath.Point2D[] sZtoX = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sZtoY = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sZtoTX = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sZtoTY = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sZtoTZ = new FZMath.Point2D[effLength];

        //    FZMath.Point2D[] sTXtoTY = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sTXtoTZ = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sTYtoTX = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sTYtoTZ = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sTZtoTX = new FZMath.Point2D[effLength];
        //    FZMath.Point2D[] sTZtoTY = new FZMath.Point2D[effLength];

        //    double[] XtoXab = new double[3];
        //    double[] YtoYab = new double[3];
        //    double[] ZtoZab = new double[3];
        //    double[] TXtoTXab = new double[3];
        //    double[] TYtoTYab = new double[3];
        //    double[] TZtoTZab = new double[3];

        //    double[] XtoYab = new double[3];
        //    double[] XtoZab = new double[3];
        //    double[] XtoTXab = new double[3];
        //    double[] XtoTYab = new double[3];
        //    double[] XtoTZab = new double[3];

        //    double[] YtoXab = new double[3];
        //    double[] YtoZab = new double[3];
        //    double[] YtoTXab = new double[3];
        //    double[] YtoTYab = new double[3];
        //    double[] YtoTZab = new double[3];

        //    double[] ZtoXab = new double[3];
        //    double[] ZtoYab = new double[3];
        //    double[] ZtoTXab = new double[3];
        //    double[] ZtoTYab = new double[3];
        //    double[] ZtoTZab = new double[3];

        //    double[] TXtoTYab = new double[3];
        //    double[] TXtoTZab = new double[3];

        //    double[] TYtoTXab = new double[3];
        //    double[] TYtoTZab = new double[3];

        //    double[] TZtoTXab = new double[3];
        //    double[] TZtoTYab = new double[3];

        //    if (!IsRemote)
        //    {
        //        switch (axis)
        //        {
        //            case "Z":
        //                effIndex = ExtractStablizedIndex(measure, 2);
        //                break;

        //            case "X":
        //                effIndex = ExtractStablizedIndex(measure, 0);
        //                break;
        //            case "Y":
        //                effIndex = ExtractStablizedIndex(measure, 1);
        //                break;
        //            case "TX":
        //                effIndex = ExtractStablizedIndex(measure, 3);
        //                break;
        //            case "TY":
        //                effIndex = ExtractStablizedIndex(measure, 4);
        //                break;
        //            case "TZ":
        //                effIndex = ExtractStablizedIndex(measure, 5);
        //                break;
        //            default:
        //                break;
        //        }
        //        effLength = effIndex.Length;

        //        for (int i = 0; i < effLength; i++)
        //        {
        //            szy1[i] = new FZMath.Point2D();
        //            szy2[i] = new FZMath.Point2D();
        //            szy3[i] = new FZMath.Point2D();

        //            sXX[i] = new FZMath.Point2D();
        //            sYY[i] = new FZMath.Point2D();
        //            sZZ[i] = new FZMath.Point2D();
        //            sTXTX[i] = new FZMath.Point2D();
        //            sTYTY[i] = new FZMath.Point2D();
        //            sTZTZ[i] = new FZMath.Point2D();

        //            sXtoTX[i] = new FZMath.Point2D();
        //            sXtoTY[i] = new FZMath.Point2D();
        //            sXtoTZ[i] = new FZMath.Point2D();
        //            sYtoTX[i] = new FZMath.Point2D();
        //            sYtoTY[i] = new FZMath.Point2D();
        //            sYtoTZ[i] = new FZMath.Point2D();
        //            sZtoTX[i] = new FZMath.Point2D();
        //            sZtoTY[i] = new FZMath.Point2D();
        //            sZtoTZ[i] = new FZMath.Point2D();

        //            sTXtoTY[i] = new FZMath.Point2D();
        //            sTXtoTZ[i] = new FZMath.Point2D();
        //            sTYtoTX[i] = new FZMath.Point2D();
        //            sTYtoTZ[i] = new FZMath.Point2D();
        //            sTZtoTX[i] = new FZMath.Point2D();
        //            sTZtoTY[i] = new FZMath.Point2D();
        //        }

        //        if (effLength == 0)
        //        {
        //            if (InvokeRequired)
        //            {
        //                BeginInvoke((MethodInvoker)delegate
        //                {
        //                    tbInfo.Text += "Stabilized data not found\r\n";
        //                    tbInfo.SelectionStart = tbInfo.Text.Length;
        //                    tbInfo.ScrollToCaret();
        //                });
        //            }
        //            else
        //            {
        //                tbInfo.Text += "Stabilized data not found\r\n";
        //                tbInfo.SelectionStart = tbInfo.Text.Length;
        //                tbInfo.ScrollToCaret();
        //            }
        //            return;

        //        }
        //        for (int i = 0; i < effLength; i++)
        //        {
        //            double[] lstbData = new double[22];
        //            for (int j = 0; j < 22; j++)
        //                lstbData[j] = measure[effIndex[i]][j];

        //            stablizedData.Add(lstbData);
        //        }
        //    }
        //    else
        //    {
        //        //  Remote or Auto Calibration
        //        effLength = measure.Length;

        //        szy1 = new FZMath.Point2D[effLength];
        //        szy2 = new FZMath.Point2D[effLength];
        //        szy3 = new FZMath.Point2D[effLength];

        //        sXX = new FZMath.Point2D[effLength];
        //        sYY = new FZMath.Point2D[effLength];
        //        sZZ = new FZMath.Point2D[effLength];
        //        sTXTX = new FZMath.Point2D[effLength];
        //        sTYTY = new FZMath.Point2D[effLength];
        //        sTZTZ = new FZMath.Point2D[effLength];

        //        sXtoY = new FZMath.Point2D[effLength];
        //        sXtoZ = new FZMath.Point2D[effLength];
        //        sXtoTX = new FZMath.Point2D[effLength];
        //        sXtoTY = new FZMath.Point2D[effLength];
        //        sXtoTZ = new FZMath.Point2D[effLength];

        //        sYtoX = new FZMath.Point2D[effLength];
        //        sYtoZ = new FZMath.Point2D[effLength];
        //        sYtoTX = new FZMath.Point2D[effLength];
        //        sYtoTY = new FZMath.Point2D[effLength];
        //        sYtoTZ = new FZMath.Point2D[effLength];

        //        sZtoX = new FZMath.Point2D[effLength];
        //        sZtoY = new FZMath.Point2D[effLength];
        //        sZtoTX = new FZMath.Point2D[effLength];
        //        sZtoTY = new FZMath.Point2D[effLength];
        //        sZtoTZ = new FZMath.Point2D[effLength];

        //        sTXtoTY = new FZMath.Point2D[effLength];
        //        sTXtoTZ = new FZMath.Point2D[effLength];

        //        sTYtoTX = new FZMath.Point2D[effLength];
        //        sTYtoTZ = new FZMath.Point2D[effLength];

        //        sTZtoTX = new FZMath.Point2D[effLength];
        //        sTZtoTY = new FZMath.Point2D[effLength];

        //        for (int i = 0; i < effLength; i++)
        //        {
        //            szy1[i] = new FZMath.Point2D();
        //            szy2[i] = new FZMath.Point2D();
        //            szy3[i] = new FZMath.Point2D();

        //            sXX[i] = new FZMath.Point2D();
        //            sYY[i] = new FZMath.Point2D();
        //            sZZ[i] = new FZMath.Point2D();
        //            sTXTX[i] = new FZMath.Point2D();
        //            sTYTY[i] = new FZMath.Point2D();
        //            sTZTZ[i] = new FZMath.Point2D();

        //            sXtoY[i] = new FZMath.Point2D();
        //            sXtoZ[i] = new FZMath.Point2D();
        //            sXtoTX[i] = new FZMath.Point2D();
        //            sXtoTY[i] = new FZMath.Point2D();
        //            sXtoTZ[i] = new FZMath.Point2D();

        //            sYtoX[i] = new FZMath.Point2D();
        //            sYtoZ[i] = new FZMath.Point2D();
        //            sYtoTX[i] = new FZMath.Point2D();
        //            sYtoTY[i] = new FZMath.Point2D();
        //            sYtoTZ[i] = new FZMath.Point2D();

        //            sZtoX[i] = new FZMath.Point2D();
        //            sZtoY[i] = new FZMath.Point2D();
        //            sZtoTX[i] = new FZMath.Point2D();
        //            sZtoTY[i] = new FZMath.Point2D();
        //            sZtoTZ[i] = new FZMath.Point2D();

        //            sTXtoTY[i] = new FZMath.Point2D();
        //            sTXtoTZ[i] = new FZMath.Point2D();

        //            sTYtoTX[i] = new FZMath.Point2D();
        //            sTYtoTZ[i] = new FZMath.Point2D();

        //            sTZtoTX[i] = new FZMath.Point2D();
        //            sTZtoTY[i] = new FZMath.Point2D();
        //        }

        //        for (int i = 0; i < effLength; i++)
        //            stablizedData.Add(measure[i]);
        //    }

        //    //////////////////////////////////////////////////////////////
        //    //////////////////////////////////////////////////////////////
        //    //  전체 데이터를 다 저장하는 파일을 하나 만들어야한다.
        //    StreamWriter lwr = null;
        //    double ProbeYtoSideViewPixel = Math.Sin(40 / 180 * Math.PI) / (5.5 / 0.3);

        //    if (!IsRemote)
        //    {
        //        lwr = new StreamWriter(AdminPathName + "FullData.csv");
        //        lwr.WriteLine("#,X,Y,Z,TX,TY,TZ,X1,Y1,X2,Y2,X3,Y3,X4,Y4,X5,Y5,pX,pY,pZ,pTX,pTY,pTZ,pY2");
        //        int k = 0;
        //        for (int i = 0; i < fullLength; i++)
        //        {
        //            string slstr = i.ToString() + ",";
        //            for (int j = 0; j < 23; j++)
        //                slstr += measure[i][j].ToString("F5") + ",";
        //            if (i == effIndex[k])
        //            {
        //                slstr += "*";
        //                k++;
        //            }
        //            lwr.WriteLine(slstr);
        //            if (k == effLength)
        //                break;
        //        }
        //        lwr.Close();
        //    }

        //    string calName = axis;
        //    if (isAutoCalibrationEastView)
        //    {
        //        calName += "_EastView";
        //    }

        //    string strStabilizedFile = "";
        //    if (mAutoCalibrationCount % 2 == 0)
        //        strStabilizedFile = AdminPathName + "StabilizedData_" + calName + "_Before.csv";
        //    else
        //        strStabilizedFile = AdminPathName + "StabilizedData_" + calName + "_After.csv";

        //    try
        //    {
        //        lwr = new StreamWriter(strStabilizedFile);
        //    }
        //    catch (Exception e)
        //    {
        //        Int64 lnow = (DateTime.Now.ToBinary()) % 1000000;
        //        if (mAutoCalibrationCount % 2 == 0)
        //            strStabilizedFile = AdminPathName + "StabilizedData_" + calName + "_Before" + lnow.ToString() + ".csv";
        //        else
        //            strStabilizedFile = AdminPathName + "StabilizedData_" + calName + "_After" + lnow.ToString() + ".csv";

        //        lwr = new StreamWriter(strStabilizedFile);
        //    }
        //    if (lwr != null)
        //    {
        //        lwr.WriteLine("#,X,Y,Z,TX,TY,TZ,X1,Y1,X2,Y2,X3,Y3,X4,Y4,X5,Y5,pX,pY,pZ,pTX,pTY,pTZ,pY2");
        //        for (int i = 0; i < effLength; i++)
        //        {
        //            string slstr = i.ToString() + ",";
        //            for (int j = 0; j < 23; j++)
        //            {
        //                //if (j < 19 || j == 22)
        //                slstr += stablizedData[i][j].ToString("F5") + ",";
        //                //else
        //                //{
        //                //    slstr += (RAD_To_MIN * stablizedData[i][j]).ToString("F5") + ",";
        //                //}
        //            }

        //            lwr.WriteLine(slstr);
        //        }
        //        lwr.Close();
        //    }

        //    //////////////////////////////////////////////////////////////
        //    //////////////////////////////////////////////////////////////

        //    //  axis 따라서 List 에 저장된 데이터를 처리한다.
        //    //double[] p2ndCoef = new double[3];
        //    //double[] p2ndCoef2 = new double[3];
        //    //double[] p2ndCoef3 = new double[3];
        //    int fovYoffset = GetROIY(0);
        //    string lstr = "";
        //    switch (axis)
        //    {
        //        case "Z":
        //            //  axis == "Z" : YLUT 의 경우 
        //            //  SZ vs Y1 배열을 생성하여 LMS 의 a,b 를 구한다.
        //            //  데이터 개수가 N 개일 때
        //            //  LUT1_tmp[i] = a * SZ[i] - ( Y1[i] - b )
        //            //  LUT1[i] = ( LUT1_tmp[i - 1] + LUT1_tmp[i] + LUT1_tmp[i + 1] ) / 3 ; 0 < i < N-1
        //            //  LUT1[0] = ( 2 * LUT1_tmp[0] + LUT1_tmp[1]) / 3 ;
        //            //  LUT1[N-1] = ( 2 * LUT1_tmp[N-1] + LUT1_tmp[N-2]) / 3 ;

        //            //  Z scale 도 여기서 구해야 한다. 현재 빠져있다. 2024.3.5

        //            double a1 = 0;
        //            double b1 = 0;
        //            double a2 = 0;
        //            double b2 = 0;
        //            double a3 = 0;
        //            double b3 = 0;

        //            mZCalAvgY1Y2pp = Math.Abs(stablizedData[0][7] - stablizedData[effLength - 1][7] + stablizedData[0][9] - stablizedData[effLength - 1][9]) / 2;
        //            mZCalY3pp = Math.Abs(stablizedData[0][11] - stablizedData[effLength - 1][11]);

        //            //  stablizedData[i][16] : X
        //            //  stablizedData[i][17] : Y
        //            //  stablizedData[i][18] : Z
        //            //  stablizedData[i][19] : TX   rad
        //            //  stablizedData[i][20] : TY   rad
        //            //  stablizedData[i][21] : TZ   rad

        //            for (int i = 0; i < effLength; i++)
        //            {
        //                //szy1[i].X = ( stablizedData[i][16] + stablizedData[i][19] ) / 2;   //  ( Z1 + Z2 ) / 2
        //                //szy1[i].Y = stablizedData[i][7] - stablizedData[i][18] * ProbeYtoSideViewPixel;
        //                szy1[i].X = stablizedData[i][18];   //  Z from 6 axis stage
        //                szy1[i].Y = stablizedData[i][7] - stablizedData[i][17] * ProbeYtoSideViewPixel; // Y1 - probe Y in pixel unit ; from 6 axis stage
        //            }
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(szy1, effLength, ref a1, ref b1);
        //            double[] LUT1_tmp = new double[effLength];
        //            double[] LUT1 = new double[effLength];
        //            for (int i = 0; i < effLength; i++)
        //                LUT1_tmp[i] = a1 * szy1[i].X - (szy1[i].Y - b1);

        //            for (int i = 1; i < effLength - 1; i++)
        //                LUT1[i] = (LUT1_tmp[i - 1] + LUT1_tmp[i] + LUT1_tmp[i + 1]) / 3;

        //            LUT1[0] = (2 * LUT1_tmp[0] + LUT1_tmp[1]) / 3;
        //            LUT1[effLength - 1] = (2 * LUT1_tmp[effLength - 1] + LUT1_tmp[effLength - 2]) / 3;

        //            //  SZ vs Y2 배열을 생성하여 LMS 의 a,b 를 구한다.
        //            //  데이터 개수가 N 개일 때
        //            //  LUT2_tmp[i] = a * SZ[i] - ( Y2[i] - b )
        //            //  LUT2[i] = ( LUT2_tmp[i - 1] + LUT2_tmp[i] + LUT2_tmp[i + 1] ) / 3 ; 0 < i < N-1
        //            //  LUT2[0] = ( 2 * LUT2_tmp[0] + LUT2_tmp[1]) / 3 ;
        //            //  LUT2[N-1] = ( 2 * LUT2_tmp[N-1] + LUT2_tmp[N-2]) / 3 ;
        //            for (int i = 0; i < effLength; i++)
        //            {
        //                //szy2[i].X = ( stablizedData[i][16] + stablizedData[i][19] ) / 2;   //  ( Z1 + Z2 ) / 2
        //                //szy2[i].Y = stablizedData[i][9] - stablizedData[i][18] * ProbeYtoSideViewPixel;
        //                szy2[i].X = stablizedData[i][18];   //  Z from 6 axis stage
        //                szy2[i].Y = stablizedData[i][9] - stablizedData[i][17] * ProbeYtoSideViewPixel; // Y2 - probe Y in pixel unit ; from 6 axis stage
        //            }
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(szy2, effLength, ref a2, ref b2);
        //            double[] LUT2_tmp = new double[effLength];
        //            double[] LUT2 = new double[effLength];
        //            for (int i = 0; i < effLength; i++)
        //                LUT2_tmp[i] = a2 * szy2[i].X - (szy2[i].Y - b2);

        //            for (int i = 1; i < effLength - 1; i++)
        //                LUT2[i] = (LUT2_tmp[i - 1] + LUT2_tmp[i] + LUT2_tmp[i + 1]) / 3;

        //            LUT2[0] = (2 * LUT2_tmp[0] + LUT2_tmp[1]) / 3;
        //            LUT2[effLength - 1] = (2 * LUT2_tmp[effLength - 1] + LUT2_tmp[effLength - 2]) / 3;

        //            //  axis == 0 : YLUT 의 경우 Z scale 도 같이 저장
        //            //  SZ vs Y3 배열을 생성하여 LMS 의 a,b 를 구한다.
        //            //  데이터 개수가 N 개일 때
        //            //  LUT3_tmp[i] = a * SZ[i] - ( Y3[i] - b )
        //            //  LUT3[i] = ( LUT3_tmp[i - 1] + LUT3_tmp[i] + LUT3_tmp[i + 1] ) / 3 ; 0 < i < N-1
        //            //  LUT3[0] = ( 2 * LUT3_tmp[0] + LUT3_tmp[1]) / 3 ;
        //            //  LUT3[N-1] = ( 2 * LUT3_tmp[N-1] + LUT3_tmp[N-2]) / 3 ;
        //            for (int i = 0; i < effLength; i++)
        //            {
        //                //szy3[i].X = ( stablizedData[i][16] + stablizedData[i][19] ) / 2;   //  ( Z1 + Z2 ) / 2
        //                //szy3[i].Y = stablizedData[i][11] - stablizedData[i][18] * ProbeYtoSideViewPixel;
        //                szy3[i].X = stablizedData[i][18];      //  Z from 6 axis stage
        //                szy3[i].Y = stablizedData[i][11] - stablizedData[i][17] * ProbeYtoSideViewPixel; // Y3 - probe Y in pixel unit ; from 6 axis stage
        //            }
        //            MILlib.mFAL.mFZM.mcLMS1stPoly(szy3, effLength, ref a3, ref b3);
        //            double[] LUT3_tmp = new double[effLength];
        //            double[] LUT3 = new double[effLength];
        //            for (int i = 0; i < effLength; i++)
        //                LUT3_tmp[i] = a3 * szy3[i].X - (szy3[i].Y - b3);

        //            for (int i = 1; i < effLength - 1; i++)
        //                LUT3[i] = (LUT3_tmp[i - 1] + LUT3_tmp[i] + LUT3_tmp[i + 1]) / 3;

        //            LUT3[0] = (2 * LUT3_tmp[0] + LUT3_tmp[1]) / 3;
        //            LUT3[effLength - 1] = (2 * LUT3_tmp[effLength - 1] + LUT3_tmp[effLength - 2]) / 3;

        //            //  Z scale
        //            for (int i = 0; i < effLength; i++)
        //            {
        //                sZZ[i].Y = stablizedData[i][18];        //  Z from 6 axis stage
        //                sZZ[i].X = stablizedData[i][2];         //  Z 변위의 CSHead 측정값
        //            }
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sZZ, effLength, ref ZtoZab);    // 2차로 변경
        //            //ZtoZab[0] = ZtoZab[0] * 0.9993; // 0.9992; // 헥사포드 Cal 변경
        //            //a = (a - 1) * 0.4 + 1; 
        //            //  YLUT 에 의한 Scale 보상이 있으므로 측정된 Scale 의 40% 만 보상해준다. 40% 는 실험적으로 확인됬으나,
        //            //  정규 Calibration 시에는 얻어진 결과에 따라 Z Scale 을 직접 조정해줘야 할 것으로 예상.
        //            //  Scale 만 조정해가면서 수차례 반복 필요
        //            //  LUT 가 PP를 최소화하는 방식이 아니고 LMS 오차가 최소화되는 방향이므로 Z scale 수작업 조정 필요 


        //            if (mAutoCalibrationCount % 2 == 0 && !isAutoCalibrationEastView)
        //            {
        //                string srcFile = AdminPathName + "YLUT" + cameraID + ".csv";
        //                string destFile = DoNotTouchPathName + "YLUT" + cameraID + ".csv";
        //                wr = new StreamWriter(srcFile);
        //                wr.WriteLine("Y Index," + fovYoffset.ToString() + ",Z Scale," + ZtoZab[1].ToString());
        //                wr.WriteLine("Y1," + a1.ToString() + ",Y2," + a2.ToString() + ",Y3," + a3.ToString());
        //                for (int i = 0; i < effLength; i++)
        //                {
        //                    wr.WriteLine(szy1[i].Y.ToString() + "," + LUT1[i].ToString() + "," + szy2[i].Y.ToString() + "," + LUT2[i].ToString() + "," + szy3[i].Y.ToString() + "," + LUT3[i].ToString());
        //                }
        //                wr.Close();
        //                System.IO.File.Copy(srcFile, destFile, true);
        //            }

        //            /////////////////////////////////////////////////////////////////////////////////
        //            //  Z to X 계산
        //            //  Z vs X - Xprobe , Z vs Y - Yprobe
        //            for (int i = 0; i < effLength; i++)
        //            {
        //                //sZtoX[i] = new FZMath.Point2D(szy1[i].X, stablizedData[i][0] - stablizedData[i][17]);   //  X - probe X
        //                //sZtoY[i] = new FZMath.Point2D(szy1[i].X, stablizedData[i][1] - stablizedData[i][18]);   //  Y - probe Y
        //                sZtoX[i] = new FZMath.Point2D(sZZ[i].X, stablizedData[i][0] - stablizedData[i][16]);   //  X - probe X from 6 axis stage
        //                sZtoY[i] = new FZMath.Point2D(sZZ[i].X, stablizedData[i][1] - stablizedData[i][17]);   //  Y - probe Y from 6 axis stage
        //                sZtoTX[i] = new FZMath.Point2D(sZZ[i].X, stablizedData[i][3] - stablizedData[i][19]);   //  X - probe X from 6 axis stage
        //                sZtoTY[i] = new FZMath.Point2D(sZZ[i].X, stablizedData[i][4] - stablizedData[i][20]);   //  Y - probe Y from 6 axis stage
        //                sZtoTZ[i] = new FZMath.Point2D(sZZ[i].X, stablizedData[i][5] - stablizedData[i][21]);   //  Y - probe Y from 6 axis stage
        //            }

        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sZtoX, effLength, ref ZtoXab);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sZtoY, effLength, ref ZtoYab);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sZtoTX, effLength, ref ZtoTXab);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sZtoTY, effLength, ref ZtoTYab);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sZtoTZ, effLength, ref ZtoTZab);

        //            if (!isAutoCalibrationEastView)
        //            {
        //                lstr = "ZZ Scale\t" + ZtoZab[0].ToString("E5") + ",\r\n" + ZtoZab[1].ToString("E5") + ",\t" + ZtoZab[2].ToString("E5") + "\r\n";
        //                lstr += "ZtoX\t" + ZtoXab[0].ToString("E5") + ",\t" + ZtoXab[1].ToString("E5") + ",\t" + ZtoXab[2].ToString("E5") + "\r\n";
        //                lstr += "ZtoY\t" + ZtoYab[0].ToString("E5") + ",\t" + ZtoYab[1].ToString("E5") + ",\t" + ZtoYab[2].ToString("E5") + "\r\n";
        //                lstr += "ZtoTX\t" + ZtoTXab[0].ToString("E5") + ",\t" + ZtoTXab[1].ToString("E5") + ",\t" + ZtoTXab[2].ToString("E5") + "\r\n";
        //                lstr += "ZtoTY\t" + ZtoTYab[0].ToString("E5") + ",\t" + ZtoTYab[1].ToString("E5") + ",\t" + ZtoTYab[2].ToString("E5") + "\r\n";
        //                lstr += "ZtoTZ\t" + ZtoTZab[0].ToString("E5") + ",\t" + ZtoTZab[1].ToString("E5") + ",\t" + ZtoTZab[2].ToString("E5") + "\r\n";

        //                if (mAutoCalibrationCount % 2 == 0)
        //                {
        //                    string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + cameraID + ".txt";
        //                    StreamReader sr = new StreamReader(scaleNthetaFile);
        //                    string allstr = sr.ReadToEnd();
        //                    sr.Close();
        //                    string[] allLines = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    // Z
        //                    string[] strZscaleLine = allLines[3].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[3] = ZtoZab[0].ToString("E5") + "\t" + ZtoZab[1].ToString("E5") + "\t" + ZtoZab[2].ToString("E5") + "\t//";
        //                    for (int i = 1; i < strZscaleLine.Length; i++)
        //                        allLines[3] += strZscaleLine[i];
        //                    // Z TO X
        //                    string[] strZtoXLine = allLines[18].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[18] = ZtoXab[0].ToString("E5") + "\t" + ZtoXab[1].ToString("E5") + "\t" + ZtoXab[2].ToString("E5") + "\t//";
        //                    for (int i = 1; i < strZtoXLine.Length; i++)
        //                        allLines[18] += strZtoXLine[i];
        //                    // Z TO Y
        //                    string[] strZtoYLine = allLines[19].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[19] = ZtoYab[0].ToString("E5") + "\t" + ZtoYab[1].ToString("E5") + "\t" + ZtoYab[2].ToString("E5") + "\t//";
        //                    for (int i = 1; i < strZtoYLine.Length; i++)
        //                        allLines[19] += strZtoYLine[i];
        //                    // Z TO TX
        //                    string[] strZtoTXLine = allLines[20].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[20] = ZtoTXab[0].ToString("E5") + "\t" + ZtoTXab[1].ToString("E5") + "\t" + ZtoTXab[2].ToString("E5") + "\t//";
        //                    for (int i = 1; i < strZtoTXLine.Length; i++)
        //                        allLines[20] += strZtoTXLine[i];
        //                    // Z TO TY
        //                    string[] strZtoTYLine = allLines[21].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[21] = ZtoTYab[0].ToString("E5") + "\t" + ZtoTYab[1].ToString("E5") + "\t" + ZtoTYab[2].ToString("E5") + "\t//";
        //                    for (int i = 1; i < strZtoTYLine.Length; i++)
        //                        allLines[21] += strZtoTYLine[i];
        //                    // Z TO TZ
        //                    string[] strZtoTZLine = allLines[22].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[22] = ZtoTZab[0].ToString("E5") + "\t" + ZtoTZab[1].ToString("E5") + "\t" + ZtoTZab[2].ToString("E5") + "\t//";
        //                    for (int i = 1; i < strZtoTZLine.Length; i++)
        //                        allLines[22] += strZtoTZLine[i];

        //                    wr = new StreamWriter(scaleNthetaFile);
        //                    for (int i = 0; i < allLines.Length; i++)
        //                    {
        //                        wr.WriteLine(allLines[i]);
        //                    }
        //                    wr.Close();
        //                }
        //            }


        //            //////////////////////////////////////////////////////////////////////////////////

        //            break;
        //        case "X":
        //            //  Axis = 1 : X scale 확인 및 저장
        //            //  SX vs Xavg ( = (X4+X5) / 2 ) 배열을 생성하여 LMS 의 a,b 를 구한다.
        //            //  데이터 개수가 N 개일 때
        //            //  LUTX_tmp[i] = a * SX[i] - ( Xavg[i] - b )
        //            //  LUTX[i] = ( LUTX_tmp[i - 1] + LUTX_tmp[i] + LUTX_tmp[i + 1] ) / 3 ; 0 < i < N-1
        //            //  LUTX[0] = ( 2 * LUTX_tmp[0] + LUTX_tmp[1]) / 3 ;
        //            //  LUTX[N-1] = ( 2 * LUTX_tmp[N-1] + LUTX_tmp[N-2]) / 3 ;
        //            for (int i = 0; i < effLength; i++)
        //            {
        //                sXX[i].Y = stablizedData[i][16];    //  X 변위의 Displacement Sensor 측정값   6 axis stage
        //                sXX[i].X = stablizedData[i][0];     //  X 변위의 CSHead 측정값

        //                sXtoY[i] = new FZMath.Point2D(sXX[i].X, stablizedData[i][1] - stablizedData[i][17]);    //  Y - probe Y     from 6axis stage
        //                sXtoZ[i] = new FZMath.Point2D(sXX[i].X, stablizedData[i][2] - stablizedData[i][18]);   //  Z - probe Z      from 6axis stage

        //                sXtoTX[i] = new FZMath.Point2D(sXX[i].X, stablizedData[i][3] - stablizedData[i][19]);   //  X - probe X from 6 axis stage
        //                sXtoTY[i] = new FZMath.Point2D(sXX[i].X, stablizedData[i][4] - stablizedData[i][20]);   //  Y - probe Y from 6 axis stage
        //                sXtoTZ[i] = new FZMath.Point2D(sXX[i].X, stablizedData[i][5] - stablizedData[i][21]);   //  Y - probe Y from 6 axis stage
        //            }

        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sXX, effLength, ref XtoXab);  //  A[0]X^2 + A[1]X + A[2]
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sXtoY, effLength, ref XtoYab);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sXtoZ, effLength, ref XtoZab);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sXtoTX, effLength, ref XtoTXab);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sXtoTY, effLength, ref XtoTYab);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sXtoTZ, effLength, ref XtoTZab);

        //            lstr = "XX Scale\t" + XtoXab[0].ToString("E5") + ",\t" + XtoXab[1].ToString("E5") + ",\t" + XtoXab[2].ToString("E5") + "\r\n";
        //            lstr += "XtoY\t" + XtoYab[0].ToString("E5") + ",\t" + XtoYab[1].ToString("E5") + ",\t" + XtoYab[2].ToString("E5") + "\r\n";
        //            lstr += "XtoZ\t" + XtoZab[0].ToString("E5") + ",\t" + XtoZab[1].ToString("E5") + ",\t" + XtoZab[2].ToString("E5") + "\r\n";
        //            lstr += "XtoTX\t" + XtoTXab[0].ToString("E5") + ",\t" + XtoTXab[1].ToString("E5") + ",\t" + XtoTXab[2].ToString("E5") + "\r\n";
        //            lstr += "XtoTY\t" + XtoTYab[0].ToString("E5") + ",\t" + XtoTYab[1].ToString("E5") + ",\t" + XtoTYab[2].ToString("E5") + "\r\n";
        //            lstr += "XtoTZ\t" + XtoTZab[0].ToString("E5") + ",\t" + XtoTZab[1].ToString("E5") + ",\t" + XtoTZab[2].ToString("E5") + "\r\n";

        //            wr = new StreamWriter(AdminPathName + "XXLUT" + cameraID + ".csv");
        //            wr.Write(lstr);
        //            wr.Close();

        //            //////////////////////////////////////////////////////////////////////////////////
        //            if (mAutoCalibrationCount % 2 == 0)
        //            {
        //                string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + cameraID + ".txt";
        //                StreamReader sr = new StreamReader(scaleNthetaFile);
        //                string allstr = sr.ReadToEnd();
        //                sr.Close();
        //                string[] allLines = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                // X
        //                string[] strXXscaleLine = allLines[1].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[1] = XtoXab[0].ToString("E5") + "\t" + XtoXab[1].ToString("E5") + "\t" + XtoXab[2].ToString("E5") + "\t//";
        //                for (int i = 1; i < strXXscaleLine.Length; i++)
        //                    allLines[1] += strXXscaleLine[i];
        //                // X TO Y
        //                string[] strXtoYLine = allLines[8].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[8] = XtoYab[0].ToString("E5") + "\t" + XtoYab[1].ToString("E5") + "\t" + XtoYab[2].ToString("E5") + "\t//";
        //                for (int i = 1; i < strXtoYLine.Length; i++)
        //                    allLines[8] += strXtoYLine[i];
        //                // X TO Z
        //                string[] strXtoZLine = allLines[9].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[9] = XtoZab[0].ToString("E5") + "\t" + XtoZab[1].ToString("E5") + "\t" + XtoZab[2].ToString("E5") + "\t//";
        //                for (int i = 1; i < strXtoZLine.Length; i++)
        //                    allLines[9] += strXtoZLine[i];
        //                // X TO TX
        //                string[] strXtoTXLine = allLines[10].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[10] = XtoTXab[0].ToString("E5") + "\t" + XtoTXab[1].ToString("E5") + "\t" + XtoTXab[2].ToString("E5") + "\t//";
        //                for (int i = 1; i < strXtoTXLine.Length; i++)
        //                    allLines[10] += strXtoTXLine[i];
        //                // X TO TY
        //                string[] strXtoTYLine = allLines[11].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[11] = XtoTYab[0].ToString("E5") + "\t" + XtoTYab[1].ToString("E5") + "\t" + XtoTYab[2].ToString("E5") + "\t//";
        //                for (int i = 1; i < strXtoTYLine.Length; i++)
        //                    allLines[11] += strXtoTYLine[i];
        //                // X TO TZ
        //                string[] strXtoTZLine = allLines[12].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[12] = XtoTZab[0].ToString("E5") + "\t" + XtoTZab[1].ToString("E5") + "\t" + XtoTZab[2].ToString("E5") + "\t//";
        //                for (int i = 1; i < strXtoTZLine.Length; i++)
        //                    allLines[12] += strXtoTZLine[i];

        //                wr = new StreamWriter(scaleNthetaFile);
        //                for (int i = 0; i < allLines.Length; i++)
        //                {
        //                    wr.WriteLine(allLines[i]);
        //                }
        //                wr.Close();
        //            }
        //            break;

        //        case "Y":
        //            mYCalAvgY1Y2pp = Math.Abs(stablizedData[0][7] - stablizedData[effLength - 1][7] + stablizedData[0][9] - stablizedData[effLength - 1][9]) / 2;
        //            mYCalY3pp = Math.Abs(stablizedData[0][11] - stablizedData[effLength - 1][11]);
        //            mEstimatedEastViewYscale = (mYCalAvgY1Y2pp + mZCalAvgY1Y2pp) / (mYCalY3pp + mZCalY3pp);

        //            //  Axis = 2 : Y scale 확인 및 저장
        //            //  SY vs Yavg ( = (Y4+Y5) / 2 ) 배열을 생성하여 LMS 의 a,b 를 구한다.
        //            //  데이터 개수가 N 개일 때
        //            //  LUTY_tmp[i] = a * SY[i] - ( Yavg[i] - b )
        //            //  LUTY[i] = ( LUTY_tmp[i - 1] + LUTY_tmp[i] + LUTY_tmp[i + 1] ) / 3 ; 0 < i < N-1
        //            //  LUTY[0] = ( 2 * LUTY_tmp[0] + LUTY_tmp[1]) / 3 ;
        //            //  LUTY[N-1] = ( 2 * LUTY_tmp[N-1] + LUTY_tmp[N-2]) / 3 ;
        //            for (int i = 0; i < effLength; i++)
        //            {
        //                sYY[i].Y = stablizedData[i][17];    //  Y 변위의 Displacement Sensor 측정값   from 6 axis stage
        //                sYY[i].X = stablizedData[i][1];

        //                sYtoX[i] = new FZMath.Point2D(sYY[i].X, stablizedData[i][0] - stablizedData[i][16]);    //  X - probe X     from 6 axis stage
        //                sYtoZ[i] = new FZMath.Point2D(sYY[i].X, stablizedData[i][2] - stablizedData[i][18]);   //  Z - probe Z     from 6 axis stage

        //                sYtoTX[i] = new FZMath.Point2D(sYY[i].X, stablizedData[i][3] - stablizedData[i][19]);   //  X - probe X from 6 axis stage
        //                sYtoTY[i] = new FZMath.Point2D(sYY[i].X, stablizedData[i][4] - stablizedData[i][20]);   //  Y - probe Y from 6 axis stage
        //                sYtoTZ[i] = new FZMath.Point2D(sYY[i].X, stablizedData[i][5] - stablizedData[i][21]);   //  Y - probe Y from 6 axis stage
        //            }
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sYY, effLength, ref YtoYab);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sYtoX, effLength, ref YtoXab);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sYtoZ, effLength, ref YtoZab);

        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sYtoTX, effLength, ref YtoTXab);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sYtoTY, effLength, ref YtoTYab);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sYtoTZ, effLength, ref YtoTZab);

        //            lstr = "YY Scale\t" + YtoYab[0].ToString("E5") + ",\t" + YtoYab[1].ToString("E5") + ",\t" + YtoYab[2].ToString("E5") + "\r\n";
        //            lstr += "YtoX\t" + YtoXab[0].ToString("E5") + ",\t" + YtoXab[1].ToString("E5") + ",\t" + YtoXab[2].ToString("E5") + "\r\n";
        //            lstr += "YtoZ\t" + YtoZab[0].ToString("E5") + ",\t" + YtoZab[1].ToString("E5") + ",\t" + YtoZab[2].ToString("E5") + "\r\n";

        //            lstr += "YtoTX\t" + YtoTXab[0].ToString("E5") + ",\t" + YtoTXab[1].ToString("E5") + ",\t" + YtoTXab[2].ToString("E5") + "\r\n";
        //            lstr += "YtoTY\t" + YtoTYab[0].ToString("E5") + ",\t" + YtoTYab[1].ToString("E5") + ",\t" + YtoTYab[2].ToString("E5") + "\r\n";
        //            lstr += "YtoTZ\t" + YtoTZab[0].ToString("E5") + ",\t" + YtoTZab[1].ToString("E5") + ",\t" + YtoTZab[2].ToString("E5") + "\r\n";

        //            if (isAutoCalibrationEastView)
        //            {
        //                lstr = "EastViewYscale,\t" + mEstimatedEastViewYscale.ToString("F6") + "\r\n";
        //            }

        //            wr = new StreamWriter(AdminPathName + "YYLUT" + cameraID + ".csv");
        //            wr.Write(lstr);
        //            wr.Close();

        //            //////////////////////////////////////////////////////////////////////////////////                    
        //            if (mAutoCalibrationCount % 2 == 0)
        //            {
        //                string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + cameraID + ".txt";
        //                StreamReader sr = new StreamReader(scaleNthetaFile);
        //                string allstr = sr.ReadToEnd();
        //                string[] allLines = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);

        //                sr.Close();
        //                if (isAutoCalibrationEastView)
        //                {
        //                    // East View Sclae
        //                    string[] strEastScaleLine = allLines[7].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[7] = mEstimatedEastViewYscale.ToString("E5") + "\t//";
        //                    for (int i = 1; i < strEastScaleLine.Length; i++)
        //                        allLines[7] += strEastScaleLine[i];
        //                }
        //                else
        //                {
        //                    // Y
        //                    string[] strYYscaleLine = allLines[2].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[2] = YtoYab[0].ToString("E5") + "\t" + YtoYab[1].ToString("E5") + "\t" + YtoYab[2].ToString("E5") + "\t//";
        //                    for (int i = 1; i < strYYscaleLine.Length; i++)
        //                        allLines[2] += strYYscaleLine[i];
        //                    // Y TO X
        //                    string[] strYtoXLine = allLines[13].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[13] = YtoXab[0].ToString("E5") + "\t" + YtoXab[1].ToString("E5") + "\t" + YtoXab[2].ToString("E5") + "\t//";
        //                    for (int i = 1; i < strYtoXLine.Length; i++)
        //                        allLines[13] += strYtoXLine[i];
        //                    // Y TO Z
        //                    string[] strYtoZLine = allLines[14].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[14] = YtoZab[0].ToString("E5") + "\t" + YtoZab[1].ToString("E5") + "\t" + YtoZab[2].ToString("E5") + "\t//";
        //                    for (int i = 1; i < strYtoZLine.Length; i++)
        //                        allLines[14] += strYtoZLine[i];
        //                    // Y TO TX
        //                    string[] strYtoTXLine = allLines[15].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[15] = YtoTXab[0].ToString("E5") + "\t" + YtoTXab[1].ToString("E5") + "\t" + YtoTXab[2].ToString("E5") + "\t//";
        //                    for (int i = 1; i < strYtoTXLine.Length; i++)
        //                        allLines[15] += strYtoTXLine[i];
        //                    // Y TO TY
        //                    string[] strYtoTYLine = allLines[16].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[16] = YtoTYab[0].ToString("E5") + "\t" + YtoTYab[1].ToString("E5") + "\t" + YtoTYab[2].ToString("E5") + "\t//";
        //                    for (int i = 1; i < strYtoTYLine.Length; i++)
        //                        allLines[16] += strYtoTYLine[i];
        //                    // Y TO TZ
        //                    string[] strYtoTZLine = allLines[17].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                    allLines[17] = YtoTZab[0].ToString("E5") + "\t" + YtoTZab[1].ToString("E5") + "\t" + YtoTZab[2].ToString("E5") + "\t//";
        //                    for (int i = 1; i < strYtoTZLine.Length; i++)
        //                        allLines[17] += strYtoTZLine[i];
        //                }

        //                wr = new StreamWriter(scaleNthetaFile);
        //                for (int i = 0; i < allLines.Length; i++)
        //                {
        //                    wr.WriteLine(allLines[i]);
        //                }
        //                wr.Close();
        //            }
        //            break;

        //        //  이하는 YLUTs , X Scale 적용한 후에 수행해야 함.
        //        case "TX":
        //            //  Axis = 3 : TXLUT 의 경우 TX scale 확인 및 저장
        //            //  SY vs TX 배열을 생성하여 LMS 의 a,b 를 구한다.
        //            //  데이터 개수가 N 개일 때
        //            //  LUTY_tmp[i] = a * SY[i] - ( Yavg[i] - b )
        //            //  LUTY[i] = ( LUTY_tmp[i - 1] + LUTY_tmp[i] + LUTY_tmp[i + 1] ) / 3 ; 0 < i < N-1
        //            //  LUTY[0] = ( 2 * LUTY_tmp[0] + LUTY_tmp[1]) / 3 ;
        //            //  LUTY[N-1] = ( 2 * LUTY_tmp[N-1] + LUTY_tmp[N-2]) / 3 ;

        //            //  stablizedData[i][19] : TX   rad
        //            //  stablizedData[i][20] : TY   rad
        //            //  stablizedData[i][21] : TZ   rad

        //            for (int i = 0; i < effLength; i++)
        //            {
        //                sTXTX[i].Y = stablizedData[i][19]; // * RAD_To_MIN;    //  Tilt X 를 위한 Z 변위의 Displacement Sensor 측정값에서 CSH Z 변위를 소거된 값이어야 함
        //                sTXTX[i].X = stablizedData[i][3];

        //                sTXtoTY[i] = new FZMath.Point2D(sTXTX[i].X, stablizedData[i][4] - stablizedData[i][20]);   //  Y - probe Y from 6 axis stage
        //                sTXtoTZ[i] = new FZMath.Point2D(sTXTX[i].X, stablizedData[i][5] - stablizedData[i][21]);   //  Y - probe Y from 6 axis stage
        //            }
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sTXTX, effLength, ref TXtoTXab);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sTXtoTY, effLength, ref TXtoTYab);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sTXtoTZ, effLength, ref TXtoTZab);

        //            lstr += "TX Scale\t" + TXtoTXab[0].ToString("E5") + ",\t" + TXtoTXab[1].ToString("E5") + ",\t" + TXtoTXab[2].ToString("E5") + "\r\n";
        //            lstr += "TXtoTY\t" + TXtoTYab[0].ToString("E5") + ",\t" + TXtoTYab[1].ToString("E5") + ",\t" + TXtoTYab[2].ToString("E5") + "\r\n";
        //            lstr += "TXtoTZ\t" + TXtoTZab[0].ToString("E5") + ",\t" + TXtoTZab[1].ToString("E5") + ",\t" + TXtoTZab[2].ToString("E5") + "\r\n";

        //            wr = new StreamWriter(AdminPathName + "TXLUT" + cameraID + ".csv");
        //            wr.Write(lstr);
        //            wr.Close();

        //            if (mAutoCalibrationCount % 2 == 0)
        //            {
        //                string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + cameraID + ".txt";
        //                StreamReader sr = new StreamReader(scaleNthetaFile);
        //                string allstr = sr.ReadToEnd();
        //                sr.Close();
        //                string[] allLines = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                // TX
        //                string[] strTXscaleLine = allLines[4].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[4] = TXtoTXab[0].ToString("E5") + "\t" + TXtoTXab[1].ToString("E5") + "\t" + TXtoTXab[2].ToString("E5") + "\t//";
        //                for (int i = 1; i < strTXscaleLine.Length; i++)
        //                    allLines[4] += strTXscaleLine[i];
        //                // TX TO TY
        //                string[] strTXtoTYLine = allLines[23].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[23] = TXtoTYab[0].ToString("E5") + "\t" + TXtoTYab[1].ToString("E5") + "\t" + TXtoTYab[2].ToString("E5") + "\t//";
        //                for (int i = 1; i < strTXtoTYLine.Length; i++)
        //                    allLines[23] += strTXtoTYLine[i];
        //                // TX TO TZ
        //                string[] strTXtoTZLine = allLines[24].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[24] = TXtoTZab[0].ToString("E5") + "\t" + TXtoTZab[1].ToString("E5") + "\t" + TXtoTZab[2].ToString("E5") + "\t//";
        //                for (int i = 1; i < strTXtoTZLine.Length; i++)
        //                    allLines[24] += strTXtoTZLine[i];

        //                wr = new StreamWriter(scaleNthetaFile);
        //                for (int i = 0; i < allLines.Length; i++)
        //                {
        //                    wr.WriteLine(allLines[i]);
        //                }
        //                wr.Close();
        //            }
        //            break;
        //        case "TY":
        //            //  Axis = 4 : TYLUT 의 경우 TY scale 확인 및 저장
        //            //  SY vs TY 배열을 생성하여 LMS 의 a,b 를 구한다.
        //            //  데이터 개수가 N 개일 때
        //            //  LUTY_tmp[i] = a * SY[i] - ( Yavg[i] - b )
        //            //  LUTY[i] = ( LUTY_tmp[i - 1] + LUTY_tmp[i] + LUTY_tmp[i + 1] ) / 3 ; 0 < i < N-1
        //            //  LUTY[0] = ( 2 * LUTY_tmp[0] + LUTY_tmp[1]) / 3 ;
        //            //  LUTY[N-1] = ( 2 * LUTY_tmp[N-1] + LUTY_tmp[N-2]) / 3 ;
        //            for (int i = 0; i < effLength; i++)
        //            {
        //                sTYTY[i].Y = stablizedData[i][20]; // * RAD_To_MIN;    //  Tilt Y 를 위한 Z 변위의 Displacement Sensor 측정값에서 CSH Z 변위를 소거된 값이어야 함
        //                sTYTY[i].X = stablizedData[i][4];

        //                sTYtoTX[i] = new FZMath.Point2D(sTYTY[i].X, stablizedData[i][3] - stablizedData[i][19]);
        //                sTYtoTZ[i] = new FZMath.Point2D(sTYTY[i].X, stablizedData[i][5] - stablizedData[i][21]);
        //            }
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sTYTY, effLength, ref TYtoTYab);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sTYtoTX, effLength, ref TYtoTXab);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sTYtoTZ, effLength, ref TYtoTZab);

        //            lstr += "TY Scale\t" + TYtoTYab[0].ToString("E5") + ",\t" + TYtoTYab[1].ToString("E5") + ",\t" + TYtoTYab[2].ToString("E5") + "\r\n";
        //            lstr += "TYtoTX\t" + TYtoTXab[0].ToString("E5") + ",\t" + TYtoTXab[1].ToString("E5") + ",\t" + TYtoTXab[2].ToString("E5") + "\r\n";
        //            lstr += "TYtoTZ\t" + TYtoTZab[0].ToString("E5") + ",\t" + TYtoTZab[1].ToString("E5") + ",\t" + TYtoTZab[2].ToString("E5") + "\r\n";

        //            wr = new StreamWriter(AdminPathName + "TYLUT" + cameraID + ".csv");
        //            wr.Write(lstr);
        //            wr.Close();

        //            if (mAutoCalibrationCount % 2 == 0)
        //            {
        //                string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + cameraID + ".txt";
        //                StreamReader sr = new StreamReader(scaleNthetaFile);
        //                string allstr = sr.ReadToEnd();
        //                sr.Close();
        //                string[] allLines = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                // TY
        //                string[] strTYscaleLine = allLines[5].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[5] = TYtoTYab[0].ToString("E5") + "\t" + TYtoTYab[1].ToString("E5") + "\t" + TYtoTYab[2].ToString("E5") + "\t//";
        //                for (int i = 1; i < strTYscaleLine.Length; i++)
        //                    allLines[5] += strTYscaleLine[i];
        //                // TY TO TX
        //                string[] strTYtoTXLine = allLines[25].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[25] = TYtoTXab[0].ToString("E5") + "\t" + TYtoTXab[1].ToString("E5") + "\t" + TYtoTXab[2].ToString("E5") + "\t//";
        //                for (int i = 1; i < strTYtoTXLine.Length; i++)
        //                    allLines[25] += strTYtoTXLine[i];
        //                // TY TO TZ
        //                string[] strTYtoTZLine = allLines[26].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[26] = TYtoTZab[0].ToString("E5") + "\t" + TYtoTZab[1].ToString("E5") + "\t" + TYtoTZab[2].ToString("E5") + "\t//";
        //                for (int i = 1; i < strTYtoTZLine.Length; i++)
        //                    allLines[26] += strTYtoTZLine[i];

        //                wr = new StreamWriter(scaleNthetaFile);
        //                for (int i = 0; i < allLines.Length; i++)
        //                {
        //                    wr.WriteLine(allLines[i]);
        //                }
        //                wr.Close();
        //            }
        //            break;
        //        case "TZ":
        //            //  Axis = 4 : TYLUT 의 경우 TY scale 확인 및 저장
        //            //  SY vs TY 배열을 생성하여 LMS 의 a,b 를 구한다.
        //            //  데이터 개수가 N 개일 때
        //            //  LUTY_tmp[i] = a * SY[i] - ( Yavg[i] - b )
        //            //  LUTY[i] = ( LUTY_tmp[i - 1] + LUTY_tmp[i] + LUTY_tmp[i + 1] ) / 3 ; 0 < i < N-1
        //            //  LUTY[0] = ( 2 * LUTY_tmp[0] + LUTY_tmp[1]) / 3 ;
        //            //  LUTY[N-1] = ( 2 * LUTY_tmp[N-1] + LUTY_tmp[N-2]) / 3 ;
        //            for (int i = 0; i < effLength; i++)
        //            {
        //                sTZTZ[i].Y = stablizedData[i][21]; // * RAD_To_MIN;    //  Tilt Y 를 위한 Z 변위의 Displacement Sensor 측정값에서 CSH Z 변위를 소거된 값이어야 함
        //                sTZTZ[i].X = stablizedData[i][5];

        //                sTZtoTX[i] = new FZMath.Point2D(sTZTZ[i].X, stablizedData[i][3] - stablizedData[i][19]);
        //                sTZtoTY[i] = new FZMath.Point2D(sTZTZ[i].X, stablizedData[i][4] - stablizedData[i][20]);
        //            }
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sTZTZ, effLength, ref TZtoTZab);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sTZtoTX, effLength, ref TZtoTXab);
        //            MILlib.mFAL.mFZM.mcLMS2ndPoly(sTZtoTY, effLength, ref TZtoTYab);

        //            lstr += "TZ Scale\t" + TZtoTZab[0].ToString("E5") + ",\t" + TZtoTZab[1].ToString("E5") + ",\t" + TZtoTZab[2].ToString("E5") + "\r\n";
        //            lstr += "TZtoTX\t" + TZtoTXab[0].ToString("E5") + ",\t" + TZtoTXab[1].ToString("E5") + ",\t" + TZtoTXab[2].ToString("E5") + "\r\n";
        //            lstr += "TZtoTY\t" + TZtoTYab[0].ToString("E5") + ",\t" + TZtoTYab[1].ToString("E5") + ",\t" + TZtoTYab[2].ToString("E5") + "\r\n";

        //            wr = new StreamWriter(AdminPathName + "TYLUT" + cameraID + ".csv");
        //            wr.Write(lstr);
        //            wr.Close();

        //            if (mAutoCalibrationCount % 2 == 0)
        //            {
        //                string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + cameraID + ".txt";
        //                StreamReader sr = new StreamReader(scaleNthetaFile);
        //                string allstr = sr.ReadToEnd();
        //                sr.Close();
        //                string[] allLines = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                // TZ
        //                string[] strTZscaleLine = allLines[6].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[6] = TZtoTZab[0].ToString("E5") + "\t" + TZtoTZab[1].ToString("E5") + "\t" + TZtoTZab[2].ToString("E5") + "\t//";
        //                for (int i = 1; i < strTZscaleLine.Length; i++)
        //                    allLines[6] += strTZscaleLine[i];
        //                // TZ TO TX
        //                string[] strTZtoTXLine = allLines[27].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[27] = TZtoTXab[0].ToString("E5") + "\t" + TZtoTXab[1].ToString("E5") + "\t" + TZtoTXab[2].ToString("E5") + "\t//";
        //                for (int i = 1; i < strTZtoTXLine.Length; i++)
        //                    allLines[27] += strTZtoTXLine[i];
        //                // TZ TO TY
        //                string[] strTZtoTYLine = allLines[28].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        //                allLines[28] = TZtoTYab[0].ToString("E5") + "\t" + TZtoTYab[1].ToString("E5") + "\t" + TZtoTYab[2].ToString("E5") + "\t//";
        //                for (int i = 1; i < strTZtoTYLine.Length; i++)
        //                    allLines[28] += strTZtoTYLine[i];

        //                wr = new StreamWriter(scaleNthetaFile);
        //                for (int i = 0; i < allLines.Length; i++)
        //                {
        //                    wr.WriteLine(allLines[i]);
        //                }
        //                wr.Close();
        //            }
        //            break;
        //        default:
        //            break;
        //    }
        //    if (InvokeRequired)
        //        BeginInvoke((MethodInvoker)delegate
        //        {
        //            tbCalibration.Text += lstr;
        //        });
        //    else
        //        tbCalibration.Text += lstr;

        //}

        //public enum Axis { X, Y, Z, TX, TY, TZ }

        //private void btnSingleCal_Click(object sender, EventArgs e)
        //{
        //    if (!mAutoCalibrationRun)
        //    {
        //        mAutoCalibrationRun = true;
        //        btnSingleCal.Text = "Stop Single Cal.";
        //    }
        //    else
        //    {
        //        mAutoCalibrationRun = false;
        //        btnSingleCal.Text = "Single Cal.";
        //        return;
        //    }

        //    mAutoCalibrationCount = 1;  // Sngle Cal.은 수동으로 적용하고 결과 확인용
        //    tbCalibration.Text = "";

        //    isAutoCalibrationEastView = false;
        //    if (rbCalEastView.Checked)
        //    {
        //        // East View Translation (Z -> Y)
        //        isAutoCalibrationEastView = true;

        //        // East View에서 Z Oneway Stroke
        //        double zOnewayStroke = 1750;
        //        if (tbZMaxStroke.Text.Length > 1)
        //            zOnewayStroke = double.Parse(tbZMaxStroke.Text);

        //        // East View에서 Y Oneway Stroke
        //        double yOnewayStroke = 1900;
        //        if (tbMaxStroke.Text.Length > 1)
        //            yOnewayStroke = double.Parse(tbMaxStroke.Text);


        //        //LoadscaleNTheta();
        //        LoadScaleNTheta();

        //        // 241206 YLUT 적요안함.
        //        // m__G.mFAL.GetYLUT(m__G.mCamID0, v_OrgROIV_min[0]);

        //        Task.Run(() =>
        //        {
        //            // Z Translation
        //            mCalibrationFullData.Clear();
        //            mGageFullData.Clear();
        //            AutoCalibrationOld(Axis.Z, zOnewayStroke);
        //            // Y Translation
        //            mCalibrationFullData.Clear();
        //            mGageFullData.Clear();
        //            AutoCalibrationOld(Axis.Y, yOnewayStroke);

        //            mAutoCalibrationRun = false;
        //            this.Invoke(new Action(() =>
        //            {
        //                btnSingleCal.Text = "Single Cal.";
        //            }));
        //        });
        //    }
        //    else
        //    {
        //        // Selected Aixs Translation
        //        Axis axis;
        //        if (rbCalZ.Checked)
        //            axis = Axis.Z;
        //        else if (rbCalX.Checked)
        //            axis = Axis.X;
        //        else if (rbCalY.Checked)
        //            axis = Axis.Y;
        //        else if (rbCalTX.Checked)
        //            axis = Axis.TX;
        //        else if (rbCalTY.Checked)
        //            axis = Axis.TY;
        //        else if (rbCalTZ.Checked)
        //            axis = Axis.TZ;
        //        else
        //            return;

        //        // One Way Stroke (X,Y,Z :um), (TX,TY,TZ : ?)
        //        double onewayStroke = 1900;
        //        if (tbMaxStroke.Text.Length > 1)
        //            onewayStroke = double.Parse(tbMaxStroke.Text);


        //        LoadScaleNTheta();
        //        // 241206 YLUT 적용안함.
        //        //m__G.mFAL.GetYLUT(m__G.mCamID0, v_OrgROIV_min[0]);
        //        Task.Run(() =>
        //        {
        //            mCalibrationFullData.Clear();
        //            AutoCalibrationOld(axis, onewayStroke);

        //            mAutoCalibrationRun = false;
        //            this.Invoke(new Action(() =>
        //            {
        //                btnSingleCal.Text = "Single Cal.";
        //            }));
        //        });
        //    }
        //}

        private void btnCheckFovBalance_Click(object sender, EventArgs e)
        {
            m__G.oCam[0].mTrgBufLength = MILlib.MAX_TRGGRAB_COUNT;
            m__G.oCam[0].mTargetTriggerCount = 3000;
            m__G.oCam[0].GrabB(0, true);
            m__G.oCam[0].ShowBalancingImage();
            SetDefaultMarkConfig(true);

        }
        bool IsLiveCropStop = false;
        private void button10_Click_1(object sender, EventArgs e)
        {
            IsLiveCropStop = false;
            m__G.oCam[0].DrawAllRectangles();

            Task.Factory.StartNew(() =>
            {
                while (true)
                {
                    Thread.Sleep(100);
                    if (pictureBox2.InvokeRequired)
                        BeginInvoke((MethodInvoker)delegate
                        {
                            pictureBox2.Image = BitmapConverter.ToBitmap(m__G.oCam[0].LoadCropImgFromLive(0, m__G.oCam[0].mbDrawReference));
                        });
                    else
                        pictureBox2.Image = BitmapConverter.ToBitmap(m__G.oCam[0].LoadCropImgFromLive(0, m__G.oCam[0].mbDrawReference));

                    if (IsLiveCropStop)
                        break;
                }

            });
        }



        private void button12_Click(object sender, EventArgs e)
        {
            m__G.oCam[0].DrawClear();
            IsLiveCropStop = true;
        }


        #region Crop Pos
        private (int, int) CheckSelectedPos()
        {
            int index;
            if (rdoPosA.Checked) index = 1;
            else if (rdoPosB.Checked) index = 0;
            else index = 2;

            int step = 1;
            if (chkPixel5.Checked) step = 5;

            return (index, step);
        }

        private void btnUpPos_Click(object sender, EventArgs e)
        {
            var (index, step) = CheckSelectedPos();
            m__G.oCam[0].UpPos(index, step);
        }
        private void btnDownPos_Click(object sender, EventArgs e)
        {
            var (index, step) = CheckSelectedPos();
            m__G.oCam[0].DownPos(index, step);
        }
        private void btnLeftPos_Click(object sender, EventArgs e)
        {
            var (index, step) = CheckSelectedPos();
            m__G.oCam[0].LeftPos(index, step);
        }

        private void btnRightPos_Click(object sender, EventArgs e)
        {
            var (index, step) = CheckSelectedPos();
            m__G.oCam[0].RightPos(index, step);
        }

        private int CropABgap
        {
            get
            {
                return m__G.oCam[0].CropABgap;
            }
        }
        private int CropCgap
        {
            get
            {
                try
                {
                    return Convert.ToInt32(tbDistancePosCD.Text);
                }
                catch (Exception e)
                {
                    MessageBox.Show(e.Message);
                    return m__G.oCam[0].CropCgap;
                }
            }
            set
            {
                if (tbDistancePosCD.InvokeRequired)
                    BeginInvoke((MethodInvoker)delegate
                    {
                        tbDistancePosCD.Text = value.ToString();
                    });
                else
                    tbDistancePosCD.Text = value.ToString();
            }
        }

        private void btnWidenPosCD_Click(object sender, EventArgs e)
        {
            int step = 1;
            if (chkPixel5.Checked) step = 5;

            m__G.oCam[0].WidenPos(step);
            CropCgap = m__G.oCam[0].CropCgap;
        }

        private void btnNarrowPosCD_Click(object sender, EventArgs e)
        {
            int step = 1;
            if (chkPixel5.Checked) step = 5;

            m__G.oCam[0].NarrowPos(step);
            CropCgap = m__G.oCam[0].CropCgap;
        }


        private void tbDistancePosCD_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                m__G.oCam[0].AdjustDistancePos(CropCgap);
                CropCgap = m__G.oCam[0].CropCgap;
            }
        }

        private void tbDistancePosCD_Leave(object sender, EventArgs e)
        {
            m__G.oCam[0].AdjustDistancePos(CropCgap);
            CropCgap = m__G.oCam[0].CropCgap;
        }
        #endregion

        private void rdoPosA_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void button5_Click_1(object sender, EventArgs e)
        {
            m__G.oCam[0].SaveCropPosToXml();
            groupBox4.Hide();
            btnChangeCrop.Show();
        }

        private void btnChangeCrop_Click(object sender, EventArgs e)
        {
            btnChangeCrop.Hide();
            groupBox4.Show();
        }

        private void cbDrawReference_CheckedChanged(object sender, EventArgs e)
        {
            System.Drawing.Point[] markPos = null;

            //m__G.mFAL.GetDefaultMarkPosOnPanel(out markPos);        //  CropGap 이 적용되지 않은 상태의 결과를 반환한다.
            m__G.oCam[0].SetStdMarkPos(ref mStdMarkPos, Global.mMergeImgWidth, Global.mMergeImgHeight);   //  CropGap 이 적용되지 않은 상태의 데이터
            m__G.mFAL.SetMarkNorm();
            m__G.oCam[0].mbDrawReference = cbDrawReference.Checked;
        }

        private void groupBox1_Enter(object sender, EventArgs e)
        {

        }

        private void PogoPinUnloadBtn_Click(object sender, EventArgs e)
        {
            m__G.fGraph.mDriverIC.SocketTest(0, false);
        }

        private void BaseDownBtn_Click(object sender, EventArgs e)
        {
            m__G.fGraph.mDriverIC.SocketTest(2, false);
            m__G.fGraph.mDriverIC.SocketTest(0, false);
            Thread.Sleep(300);

            m__G.fGraph.mDriverIC.SocketTest(1, false);
        }

        private void SidePushUnloadBtn_Click(object sender, EventArgs e)
        {
            m__G.fGraph.mDriverIC.SocketTest(2, false);
        }

        private void PogoPinloadBtn_Click(object sender, EventArgs e)
        {
            m__G.fGraph.mDriverIC.SocketTest(0, true);
        }

        private void SidePushloadBtn_Click(object sender, EventArgs e)
        {
            m__G.fGraph.mDriverIC.SocketTest(2, true);
        }

        private void BaseUpBtn_Click(object sender, EventArgs e)
        {
            m__G.fGraph.mDriverIC.SocketTest(2, false);
            m__G.fGraph.mDriverIC.SocketTest(0, false);
            Thread.Sleep(300);

            m__G.fGraph.mDriverIC.SocketTest(1, true);
        }

        private void MotionStageBtn_Click(object sender, EventArgs e)
        {
            //if (m__G.mMotion == null)
            //{
            //    return;
            //}
            ////m__G.mMotion.Show();
            ////m__G.mMotion.BringToFront();
            ///
            //if (m__G.f_PIMotion == null) return;

            //m__G.f_PIMotion.Show();
            //m__G.f_PIMotion.BringToFront();

            if (m__G.fMotion == null) return;
            m__G.fMotion.Show();
            m__G.fMotion.BringToFront();
        }

        public int mAutoCalibrationCount = 0;
        public bool isAutoCalibrationEastView = false;
        bool motorizedMeasurementRun = false;
        bool motorizedMeasurementAbort = false;

        public void InitializeScaleNTheta()
        {
            ms_p45 = new double[4] { 0.00000E-00, 0.00000E-00, 0.00000E-00, 1.00000E+00 };// defalult value  //-3.61608E-06, 2.02432E-05, 1.00322E-05, 1.00034E+00  cos, sin, 2nd, 1st // { 4.27927E-06, 6.63110E-05, 5.23107E-05, 1.00177E+00 };
            ms_pTX = new double[4] { 0.00000E-06, 0.00000E-05, 0.00000E-05, 1.00000E+00 };
            ms_scaleX = new double[3] { 0, 1, 0 };
            ms_scaleY = new double[3] { 0, 1, 0 };
            ms_scaleZ = new double[3] { 0, 1, 0 };
            ms_scaleTX = new double[3] { 0, 1, 0 };
            ms_scaleTY = new double[3] { 0, 1, 0 };
            ms_scaleTZ = new double[3] { 0, 1, 0 };
            ms_EastViewYPscale = 1.0;
            ms_XtoYst = new double[3];
            ms_XtoZst = new double[3];
            ms_XtoTXst = new double[3];
            ms_XtoTYst = new double[3];
            ms_XtoTZst = new double[3];
            ms_YtoXst = new double[3];
            ms_YtoZst = new double[3];
            ms_YtoTXst = new double[3];
            ms_YtoTYst = new double[3];
            ms_YtoTZst = new double[3];
            ms_ZtoXst = new double[3];
            ms_ZtoYst = new double[3];
            ms_ZtoTXst = new double[3];
            ms_ZtoTYst = new double[3];
            ms_ZtoTZst = new double[3];
            ms_TXtoTYst = new double[3];
            ms_TXtoTZst = new double[3];
            ms_TYtoTXst = new double[3];
            ms_TYtoTZst = new double[3];
            ms_TZtoTXst = new double[3];
            ms_TZtoTYst = new double[3];
            ms_XJtoXst = new double[2];
            ms_YJtoYst = new double[2];
            ms_ZJtoZst = new double[2];
            ms_TZtoZst = new double[3];

            ms_TXtoXst = new double[3];
            ms_TXtoYst = new double[3];
            ms_TXtoZst = new double[3];

            ms_TYtoXst = new double[3];
            ms_TYtoYst = new double[3];
            ms_TYtoZst = new double[3];

            ms_TZtoXst = new double[3];
            ms_TZtoYst = new double[3];
        }

        private bool AutoCalibration(bool IsRecal = false)
        {
            if (!IsRecal)
            {
                AddVsnLog("Start AutoCalibration");

                // ScaleNTheta 초기화 (EastViewScale은 유지)
                double eastViewYPscale = MILlib.mFAL.mFZM.mEastviewYPscale;
                InitializeScaleNTheta();
                MILlib.mFAL.SetPrismCalfactors(ms_p45, ms_pTX);
                ms_EastViewYPscale = eastViewYPscale;
                MILlib.mFAL.mFZM.SetScales(ms_scaleX, ms_scaleY, ms_scaleZ, ms_scaleTX, ms_scaleTY, ms_scaleTZ, ms_EastViewYPscale,
                                                 ms_XtoYst, ms_XtoZst, ms_XtoTXst, ms_XtoTYst, ms_XtoTZst,
                                                 ms_YtoXst, ms_YtoZst, ms_YtoTXst, ms_YtoTYst, ms_YtoTZst,
                                                 ms_ZtoXst, ms_ZtoYst, ms_ZtoTXst, ms_ZtoTYst, ms_ZtoTZst,
                                                 ms_TXtoTYst, ms_TXtoTZst,
                                                 ms_TYtoTXst, ms_TYtoTZst,
                                                 ms_TZtoTXst, ms_TZtoTYst,
                                                 ms_XJtoXst, ms_YJtoYst, ms_ZJtoZst,
                                                     ms_TZtoZst,
                                                    ms_TXtoXst, ms_TXtoYst, ms_TXtoZst,
                                                    ms_TYtoXst, ms_TYtoYst, ms_TYtoZst,
                                                    ms_TZtoXst, ms_TZtoYst, ms_txSin[0], ms_tySin[0], ms_tzSin[0], ms_txCos[0], ms_tyCos[0], ms_tzCos[0]
                                                 );
                AddVsnLog("Reset all scales except for EastViewYP scale");
                SaveScaleNTheta();  //  초기화목적


                // OQC 
                AddVsnLog("Start to find CSHorg in AutoCalibration.");
                FindCSHorg();   // 엉뚱한 위치에서 FindPorg시작하는거 방지용

                for (Axis pivotAxis = Axis.TX; pivotAxis <= Axis.TZ; pivotAxis++)
                {
                    if (motorizedMeasurementAbort) return false;
                    AddVsnLog($"Start to find {pivotAxis} pivot.");
                    FindPivot(pivotAxis);
                }

                SavePivots();


                if (motorizedMeasurementAbort) return false;
                AddVsnLog("Start to find CSHorg, Reset Probe.");
                FindCSHorg(true);   // Probe 리셋

                if (motorizedMeasurementAbort) return false;
                AddVsnLog("Start to find Fidorg");
                FindFidorg();

                SaveOQCCondition();

                // 측정 시작
                AddVsnLog("Start baseline measurement");
                if (!AxisCalibration(Axis.Z, 1400, false, true, false))
                {
                    AddVsnLog("Fail in Axis.Z calibration");
                    return false; // 1750 //1550 //4line 1500
                }
                if (!AxisCalibration(Axis.Y, 1650, false, true, false))  // 1900 //1700 //4line 1500
                {
                    AddVsnLog("Fail in Axis.Y calibration");
                    return false; // 1750 //1550 //4line 1500
                }
                if (!AxisCalibration(Axis.X, 1500, false, true, false))  // 1900 // 1700 // 4line 1500    //  X 축만 Cal 할 때 50um 간격으로 해본다
                {
                    AddVsnLog("Fail in Axis.X calibration");
                    return false; // 1750 //1550 //4line 1500
                }
                if (!AxisCalibration(Axis.TY, 180, false, true, false)) //200
                {
                    AddVsnLog("Fail in Axis.TY calibration");
                    return false; // 1750 //1550 //4line 1500
                }
                if (!AxisCalibration(Axis.TX, 160, false, true, false))  // 160 //148
                {
                    AddVsnLog("Fail in Axis.TX calibration");
                    return false; // 1750 //1550 //4line 1500
                }
                if (!AxisCalibration(Axis.TZ, 180, false, true, false)) //200
                {
                    AddVsnLog("Fail in Axis.TZ calibration");
                    return false; // 1750 //1550 //4line 1500
                }
                AddVsnLog("Finish  baseline measurement");
                AddVsnLog("Start 1st Fine Cal.");
                if (!AxisCalibration(Axis.Z, 1400, false, true, true))
                {
                    AddVsnLog("Fail in Axis.Z calibration");
                    return false; // 1750 //1550 //4line 1500
                }
                if (!AxisCalibration(Axis.Y, 1650, false, true, true))
                {
                    AddVsnLog("Fail in Axis.Y calibration");
                    return false; // 1750 //1550 //4line 1500
                }
                if (!AxisCalibration(Axis.X, 1500, false, true, true))
                {
                    AddVsnLog("Fail in Axis.X calibration");
                    return false; // 1750 //1550 //4line 1500
                }
                if (!AxisCalibration(Axis.TY, 180, false, true, true))
                {
                    AddVsnLog("Fail in Axis.TY calibration");
                    return false; // 1750 //1550 //4line 1500
                }
                if (!AxisCalibration(Axis.TX, 160, false, true, true))
                {
                    AddVsnLog("Fail in Axis.TX calibration");
                    return false; // 1750 //1550 //4line 1500
                }
                if (!AxisCalibration(Axis.TZ, 180, false, true, true))
                {
                    AddVsnLog("Fail in Axis.TZ calibration");
                    return false; // 1750 //1550 //4line 1500
                }

            }
            else
            {

                // OQC 
                AddVsnLog("Start to find CSHorg in AutoCalibration.");
                FindCSHorg();   // 엉뚱한 위치에서 FindPorg시작하는거 방지용

                for (Axis pivotAxis = Axis.TX; pivotAxis <= Axis.TZ; pivotAxis++)
                {
                    if (motorizedMeasurementAbort) return false;
                    AddVsnLog($"Start to find {pivotAxis} pivot.");
                    FindPivot(pivotAxis);
                }

                SavePivots();


                if (motorizedMeasurementAbort) return false;
                AddVsnLog("Start to find CSHorg, Reset Probe.");
                FindCSHorg(true);   // Probe 리셋

                if (motorizedMeasurementAbort) return false;
                AddVsnLog("Start to find Fidorg");
                FindFidorg();

                SaveOQCCondition();



                AddVsnLog("Repeat Fine Cal.");
                //FindCSHorg(true);   // Probe 리셋
                if (!AxisCalibration(Axis.Z, 1400, false, true, true))
                {
                    AddVsnLog("Fail in Axis.Z calibration");
                    return false; // 1750 //1550 //4line 1500
                }
                if (!AxisCalibration(Axis.Y, 1650, false, true, true))
                {
                    AddVsnLog("Fail in Axis.Y calibration");
                    return false; // 1750 //1550 //4line 1500
                }
                if (!AxisCalibration(Axis.X, 1500, false, true, true))
                {
                    AddVsnLog("Fail in Axis.X calibration");
                    return false; // 1750 //1550 //4line 1500
                }
                if (!AxisCalibration(Axis.TY, 180, false, true, true))
                {
                    AddVsnLog("Fail in Axis.TY calibration");
                    return false; // 1750 //1550 //4line 1500
                }
                if (!AxisCalibration(Axis.TX, 160, false, true, true))
                {
                    AddVsnLog("Fail in Axis.TX calibration");
                    return false; // 1750 //1550 //4line 1500
                }
                if (!AxisCalibration(Axis.TZ, 180, false, true, true))
                {
                    AddVsnLog("Fail in Axis.TZ calibration");
                    return false; // 1750 //1550 //4line 1500
                }
            }
            //AddVsnLog("Start Verification");

            //AddVsnLog("Start to find CSHorg in Verification.");
            //FindCSHorg();   // 엉뚱한 위치에서 FindPorg시작하는거 방지용

            //for (Axis pivotAxis = Axis.TX; pivotAxis <= Axis.TZ; pivotAxis++)
            //{
            //    if (motorizedMeasurementAbort) return;
            //    AddVsnLog($"Start to find {pivotAxis} pivot.");
            //    FindPivot(pivotAxis);
            //}

            //SavePivots();


            //if (motorizedMeasurementAbort) return;
            //AddVsnLog("Start to find CSHorg, Reset Probe.");
            //FindCSHorg(true);   // Probe 리셋

            //if (motorizedMeasurementAbort) return;
            //AddVsnLog("Start to find Fidorg");
            //FindFidorg();

            //SaveOQCCondition();


            //AxisCalibration(Axis.Z, 1400, true, false, false);
            //AxisCalibration(Axis.Y, 1650, true, false, false);
            //AxisCalibration(Axis.X, 1500, true, false, false);
            //AxisCalibration(Axis.TY, 180, true, false, false);
            //AxisCalibration(Axis.TX, 160, true, false, false);
            //AxisCalibration(Axis.TZ, 180, true, false, false);

            AddVsnLog("Finsh Calibration");
            return true;
        }

        private bool EastViewCalibration(bool isRemote = true)
        {

            // East View에서 Z Oneway Stroke
            double zOnewayStroke = 1400;    // 1750 //4line 1500
            double yOnewayStroke = 1500;    // 1900 //4line 1500
            double TXOnewayStroke = 150;
            double TYOnewayStroke = 150;


            /////////////////////////////////////////////////////////////////////////////////////////
            //  여기는 Y1, Y2, Y3 선형화 LUT 측정
            //FindPivot(Axis.TX);
            //FindPivot(Axis.TY);

            List<List<double[]>> stabilizedDataList = new List<List<double[]>>();
            int sdi = 0;
            //  Y1, Y2, Y3 LUT 적용후 효과 확인목적으로 적용 전 상태 먼저 측정         
            //  검증 후 아래 5줄 삭제
            //MILlib.mFAL.mClearY1Y2Y3LUT = true;
            //MotorMoveAbs6D(mCSHorg.X, mCSHorg.Y, mCSHorg.Z, 0, 0, 0);
            //stabilizedDataList.Add(ScanAxis(Axis.Z, zOnewayStroke, 10, false, false, false, null, 0, 1, 0));
            //File.WriteAllLines(@"D:\\Y1Y2Y3LUT\\Z_0.csv", stabilizedDataList[sdi].Select(row => string.Join(",", row.Select(v => v.ToString("F6")))));
            //sdi++;
            //MotorMoveAbs6D(mCSHorg.X, mCSHorg.Y, mCSHorg.Z, 0, 0, 0);
            //stabilizedDataList.Add(ScanAxis(Axis.TY, TYOnewayStroke, 10, false, false, false, null, 0, 1, 0));
            //File.WriteAllLines(@"D:\\Y1Y2Y3LUT\\TY_0.csv", stabilizedDataList[sdi].Select(row => string.Join(",", row.Select(v => v.ToString("F6")))));
            //sdi++;

            //  계속 남겨놔야 함.


            //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
            //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
            //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
            //MILlib.mFAL.mClearY1Y2Y3LUT = true;

            //stabilizedDataList.Add(ScanAxis(Axis.Z, zOnewayStroke, 4, false, false, false, null, 0, 1, 0));
            if (!MILlib.mFAL.mClearY1Y2Y3LUT)
            {
                stabilizedDataList.Add(FastScanAxis(Axis.Z, zOnewayStroke, 4, false, false, false, null, 0, 1, 0));
                File.WriteAllLines(@"D:\\Y1Y2Y3LUT\\Z_0.csv", stabilizedDataList[sdi].Select(row => string.Join(",", row.Select(v => v.ToString("F6")))));
                MILlib.mFAL.CreateY1Y2Y3LUT(stabilizedDataList[sdi].ToArray(), m__G.mCamID0); //  MILlib.mFAL.mClearY1Y2Y3LUT = false 로 바뀜.
            }
            else
            {
                stabilizedDataList.Add(ScanAxis(Axis.Y, zOnewayStroke, 350, true));
            }
            //MILlib.mFAL.mClearY1Y2Y3LUT = false;
            //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
            //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
            //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


            //double[][] afterLUT = stabilizedDataList[sdi].ToArray();
            ////  검증에 검증
            //FAutoLearn.FZMath.Point2D[] ptsSide = new FAutoLearn.FZMath.Point2D[6];
            //FAutoLearn.FZMath.Point2D[] ptsTop = new FAutoLearn.FZMath.Point2D[6];
            //FAutoLearn.FZMath.Point2D lTranslation = new FAutoLearn.FZMath.Point2D();
            //double minscale = (180 / Math.PI * 60);                           //  rad to min
            //double umscale = (5.5 / Global.LensMag);                           //  pixel to um
            //double lC_pTZ = 0;
            //double lC_pZ = 0;
            //double lC_pTX = 0;
            //double lC_pTY = 0;

            //for (int i = 0; i < stabilizedDataList[sdi].Count; i++)
            //{
            //    MILlib.mFAL.ApplyY1Y2Y3LUT(ref afterLUT[i][7], ref afterLUT[i][9], ref afterLUT[i][11]);
            //    ptsSide[0] = new Point2D(afterLUT[i][6], afterLUT[i][7]);
            //    ptsSide[0] = new Point2D(afterLUT[i][6], afterLUT[i][7]);

            //    ptsSide[2] = new Point2D(afterLUT[i][8], afterLUT[i][9]);
            //    ptsSide[2] = new Point2D(afterLUT[i][8], afterLUT[i][9]);

            //    ptsSide[3] = new Point2D(afterLUT[i][10], afterLUT[i][11]);
            //    ptsSide[3] = new Point2D(afterLUT[i][10], afterLUT[i][11]);

            //    ptsTop[0] = new Point2D(afterLUT[i][12], afterLUT[i][13]);
            //    ptsTop[0] = new Point2D(afterLUT[i][12], afterLUT[i][13]);

            //    ptsTop[1] = new Point2D(afterLUT[i][14], afterLUT[i][15]);
            //    ptsTop[1] = new Point2D(afterLUT[i][14], afterLUT[i][15]);
            //    MILlib.mFAL.mFZM.Extract6DMotion(i, ptsTop, ptsSide, ref lTranslation, ref lC_pTZ, ref lC_pZ, ref lC_pTX, ref lC_pTY);
            //    afterLUT[i][0] = lTranslation.X * umscale;
            //    afterLUT[i][1] = lTranslation.Y * umscale;
            //    afterLUT[i][2] = lC_pZ * umscale;
            //    afterLUT[i][3] = lC_pTX * minscale;
            //    afterLUT[i][4] = lC_pTY * minscale;
            //    afterLUT[i][5] = lC_pTZ * minscale;

            //}
            //File.WriteAllLines(@"D:\\Y1Y2Y3LUT\\AtX_0 Self LUT.csv", afterLUT.Select(row => string.Join(",", row.Select(v => v.ToString("F6")))));
            sdi++;

            //return;

            //stabilizedDataList.Add(ScanAxis(Axis.Z, zOnewayStroke, 4, false, false, false, null, 0, 1, 0));
            //File.WriteAllLines(@"D:\\Y1Y2Y3LUT\\AtX_0 LUT.csv", stabilizedDataList[2].Select(row => string.Join(",", row.Select(v => v.ToString("F6")))));

            //stabilizedDataList.Add(ScanAxis(Axis.Z, zOnewayStroke, 100, false, false, false, null, 0, 1, 0));
            //File.WriteAllLines(@"D:\\Y1Y2Y3LUT\\Z_0 LUT.csv", stabilizedDataList[sdi].Select(row => string.Join(",", row.Select(v => v.ToString("F6")))));
            //sdi++;
            //MotorMoveAbs6D(mCSHorg.X, mCSHorg.Y, mCSHorg.Z, 0, 0, 0);
            //stabilizedDataList.Add(ScanAxis(Axis.TY, TYOnewayStroke, 10, false, false, false, null, 0, 1, 0));
            //File.WriteAllLines(@"D:\\Y1Y2Y3LUT\\TY_0 LUT.csv", stabilizedDataList[sdi].Select(row => string.Join(",", row.Select(v => v.ToString("F6")))));
            //sdi++;
            //MotorMoveAbs6D(mCSHorg.X, mCSHorg.Y, mCSHorg.Z, 0, 0, 0);
            //stabilizedDataList.Add(ScanAxis(Axis.TX, TXOnewayStroke, 10, false, false, false, null, 0, 1, 0));
            //File.WriteAllLines(@"D:\\Y1Y2Y3LUT\\TX_0 LUT.csv", stabilizedDataList[sdi].Select(row => string.Join(",", row.Select(v => v.ToString("F6")))));
            //sdi++;
            //return;


            /////////////////////////////////////////////////////////////////////////////////////////
            //  여기부터 East View Scale Scalibration

            //stabilizedDataList = new List<List<double[]>>();
            zOnewayStroke = 1400;    // 1750 //4line 1500
            yOnewayStroke = 1500;    // 1900 //4line 1500

            // Z Translation
            //if (motorizedMeasurementAbort) return;
            //stabilizedDataList.Add(ScanAxis(Axis.Z, zOnewayStroke, 200, true));

            // Y Translation
            if (motorizedMeasurementAbort) return false;
            stabilizedDataList.Add(ScanAxis(Axis.Y, yOnewayStroke, 750, true));

            bool res = CalculateESViewYPCalibration(stabilizedDataList, isRemote);


            //  여기까지가 East View Scale Scalibration
            /////////////////////////////////////////////////////////////////////////////////////////
            ///
            return res;
        }

        public bool AxisCalibration(Axis axis, double onewayStrokeUm, bool isSingle, bool isRemote, bool isReCal)
        {
            // isRecal = true, isRemote = true : 원점에서 axis축 이동 1회 측정, 기존 scaleNtheta에 1차만 업데이트(scaleNthe 로드 필요)
            // isRecal = true, isRemote = false : 원점에서 axis축 이동 1회 측정
            // isRecal = false, isRemote = true : 다른 위치에서 axis축 이동 5회 측정, scaleNtheta에 업데이트(scaleNthe 초기화 필요)
            // isRecal = false, isRemote = false : 다른 위치에서 axis축 이동 5회 측정

            if (motorizedMeasurementAbort)
                return false;

            AddVsnLog($"Start {axis}-axis Measurement");
            List<List<double[]>> stabilizedDataList = new List<List<double[]>>();

            double step = onewayStrokeUm / 8;
            if (isSingle)
                step = 50;

            switch (axis)
            {
                case Axis.X:
                    {
                        for (int i = 0; i < 5; i++)
                        {
                            if (motorizedMeasurementAbort) break;


                            switch (i)
                            {
                                case 0:
                                    stabilizedDataList.Add(ScanAxis(axis, onewayStrokeUm, step, true, true, isRemote));
                                    break;
                                case 1:
                                    // y 1000에서 x 이동하면서 측정
                                    stabilizedDataList.Add(ScanAxis(axis, onewayStrokeUm, step, true, true, isRemote, Axis.Y, 800));    // 1000
                                    break;
                                case 2:
                                    stabilizedDataList.Add(ScanAxis(axis, onewayStrokeUm, step, true, true, isRemote, Axis.Y, -800));
                                    break;
                                case 3:
                                    stabilizedDataList.Add(ScanAxis(axis, onewayStrokeUm, step, true, true, isRemote, Axis.Z, 600));    // 1000
                                    break;
                                case 4:
                                    // z 1000에서 x 이동하면서 측정
                                    stabilizedDataList.Add(ScanAxis(axis, onewayStrokeUm, step, true, true, isRemote, Axis.Z, -600));
                                    break;
                            }
                            if (isSingle) break;   // 재 Cal은 원점에서 x 이동만
                        }
                        break;
                    }
                case Axis.Y:
                    {
                        for (int i = 0; i < 5; i++)
                        {
                            if (motorizedMeasurementAbort) break;

                            switch (i)
                            {
                                case 0:
                                    // y 이동하면서 측정
                                    stabilizedDataList.Add(ScanAxis(axis, onewayStrokeUm, step, true, true, isRemote));
                                    break;
                                case 1:
                                    // x 1000에서 y 이동하면서 측정
                                    stabilizedDataList.Add(ScanAxis(axis, onewayStrokeUm, step, true, true, isRemote, Axis.X, 800));    // 1000
                                    break;
                                case 2:
                                    // x -1000에서 y 이동하면서 측정
                                    stabilizedDataList.Add(ScanAxis(axis, onewayStrokeUm, step, true, true, isRemote, Axis.X, -800));
                                    break;
                                case 3:
                                    stabilizedDataList.Add(ScanAxis(axis, 700, step, true, true, isRemote, Axis.Z, 600));    // 700 600
                                    break;
                                case 4:
                                    // z 1000에서 x 이동하면서 측정
                                    stabilizedDataList.Add(ScanAxis(axis, 700, step, true, true, isRemote, Axis.Z, -600));
                                    break;
                            }
                            if (isSingle) break;
                        }
                        break;
                    }
                case Axis.Z:
                    {
                        for (int i = 0; i < 5; i++)
                        {
                            if (motorizedMeasurementAbort) break;

                            switch (i)
                            {
                                case 0:
                                    // z 이동하면서 측정       
                                    stabilizedDataList.Add(ScanAxis(axis, onewayStrokeUm, step, true, true, isRemote));
                                    break;
                                case 1:
                                    // x 1000에서 z 이동하면서 측정
                                    stabilizedDataList.Add(ScanAxis(axis, onewayStrokeUm, step, true, true, isRemote, Axis.X, 800));    // 1000
                                    break;
                                case 2:
                                    // x -1000에서 z 이동하면서 측정
                                    stabilizedDataList.Add(ScanAxis(axis, onewayStrokeUm, step, true, true, isRemote, Axis.X, -800));
                                    break;
                                case 3:
                                    // y 600에서 z 이동하면서 측정
                                    stabilizedDataList.Add(ScanAxis(axis, 700, step, true, true, isRemote, Axis.Y, 600));    // 600
                                    break;
                                case 4:
                                    // y -600에서 z 이동하면서 측정
                                    stabilizedDataList.Add(ScanAxis(axis, 700, step, true, true, isRemote, Axis.Y, -600));
                                    break;
                            }
                            if (isSingle) break;
                        }
                        break;
                    }
                case Axis.TX:
                case Axis.TY:
                case Axis.TZ:
                    {
                        if (isSingle)
                            step = 10;

                        stabilizedDataList.Add(ScanAxis(axis, onewayStrokeUm, step, true, true, isRemote));
                        break;
                    }
            }
            bool res = RemoteAxisCalibration(axis, stabilizedDataList, isRemote, isReCal);
            AddVsnLog($"End {axis}-axis Measurement");

            return res;
        }

        List<double[]> piPos;
        private bool mbReadProbeTZ1TZ2 = true;

        public List<double[]> ScanAxis(Axis axis, double onewayStroke, double step, bool isSaveImg = false, bool isCal = false, bool isRemote = false, Axis? axis2 = null, double posAxis2 = 0, int cntRepeat = 1, double xOffset = 0)
        {
            List<double[]> measuredData = new List<double[]>();

            // 6축 Stage 준비
            if (motorizedMeasurementAbort) { return measuredData; }
            MotorSetSpeed6D(SpeedLevel.Normal);
            MotorMoveAbs6D(mCSHorg.X + xOffset, mCSHorg.Y, mCSHorg.Z, 0, 0, 0);

            piPos = new List<double[]>();

            if (axis > Axis.Z)  // TX, TY, TZ
            {
                int pivotAxis = (int)axis - 3;
                MotorSetPivot(mHexapodPivots[pivotAxis].X, mHexapodPivots[pivotAxis].Y, mHexapodPivots[pivotAxis].Z);
            }
            else
            {
                MotorSetPivot(0, 0, 0);
            }

            mAutoCalibrationIndex = 0;
            SingleFindMark();

            // Axis2의 posAxis2로 1/3씩 이동

            if (axis2 != null && posAxis2 != 0)
            {
                if (axis2 > Axis.Z)  // TX, TY, TZ
                {
                    int pivotAxis = (int)axis2 - 3;
                    MotorSetPivot(mHexapodPivots[pivotAxis].X, mHexapodPivots[pivotAxis].Y, mHexapodPivots[pivotAxis].Z);
                }
                double orgPosAxis2 = MotorCurPosAxis((Axis)axis2);


                // CalcConv4Line(), CalcConv3Line() 에서는 단계이동 불필요
                //if (posAxis2 > 50)
                //{
                //    for (int i = 0; i < 3; i++)    // axis2 1/3씩 이동
                //    {
                //        if (motorizedMeasurementAbort) { return measuredData; }
                //        double pos2 = orgPosAxis2 + (i + 1) * (posAxis2 / 3);
                //        MotorMoveAbsAxis((Axis)axis2, pos2);
                //        SingleFindMark();
                //    }
                //}
                //else
                //{
                if (motorizedMeasurementAbort) { return measuredData; }
                double pos2 = orgPosAxis2 + posAxis2;
                MotorMoveAbsAxis((Axis)axis2, pos2);
                //SingleFindMark();
                //}
            }

            // Axis1  onewayStroke 1/3씩 이동
            double orgPos = MotorCurPosAxis(axis);
            double pos = orgPos;
            //if (onewayStroke > 50)
            //{
            //    for (int i = 0; i < 3; i++)
            //    {
            //        if (motorizedMeasurementAbort) { return measuredData; }
            //        pos -= onewayStroke / 3;
            //        MotorMoveAbsAxis(axis, pos);
            //        SingleFindMark();
            //    }
            //}
            //else
            //{
            if (motorizedMeasurementAbort) { return measuredData; }
            pos -= onewayStroke;
            MotorMoveAbsAxis(axis, pos);
            //SingleFindMark();
            //}

            // backlash 제거를 위한 이동
            m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
            m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));

            double[] backlashPos = axis < Axis.TX ? new double[] { 300, 200, 100 } : new double[] { 15, 10, 5 };

            foreach (var backlash in backlashPos)
            {
                if (motorizedMeasurementAbort) { return measuredData; }
                pos = orgPos - onewayStroke - backlash;
                MotorMoveAbsAxis(axis, pos);
                Thread.Sleep(100);
            }

            // 누적된 데이터 Clear
            mGageFullData.Clear();
            mCalibrationFullData.Clear();
            mPrismTXTYTZ.Clear();
            mStdevTXTYTZ.Clear();
            mProbe_raw_Data.Clear();
            mProbe_glass_compensation_Data.Clear();
            piPos = new List<double[]>();

            double movingStroke = -onewayStroke;
            pos = orgPos - onewayStroke;

            // 진짜 측정 시작
            while (movingStroke <= onewayStroke)
            {
                if (motorizedMeasurementAbort)
                {
                    measuredData = mCalibrationFullData.ToList();
                    return measuredData;
                }

                MotorMoveAbsAxis(axis, pos);
                manualLED = true;
                if (axis < Axis.TX)
                {
                    if (step > 100)   //  Calibration
                        Thread.Sleep(700);
                    else   //  Sweep Test
                        Thread.Sleep(1300);
                }
                else
                {
                    Thread.Sleep(300);
                };

                m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
                m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
                Thread.Sleep(100);


                for (int cnt = 0; cnt < cntRepeat; cnt++)
                {
                    SingleFindMark();
                    if (cntRepeat != 1)
                    {
                        Thread.Sleep(300);
                    }
                    piPos.Add(MotorCurPosHexapod());
                }
                manualLED = false;

                m__G.fGraph.mDriverIC.SetLEDpower(1, 0);
                m__G.fGraph.mDriverIC.SetLEDpower(2, 0);

                // 이미지 저장               
                if (isSaveImg)
                {
                    string imgFileName = "";
                    if (isCal)
                    {
                        if (isRemote)
                        {
                            imgFileName = $"{m__G.m_RootDirectory}\\Result\\Calibration\\Image\\Before\\{axis}\\";
                            if (axis2 != null && posAxis2 != 0)
                            {
                                imgFileName += $"{axis2}{(int)posAxis2}\\";
                            }
                            else
                            {
                                imgFileName += "Org\\";
                            }
                        }
                        else
                        {
                            imgFileName = $"{m__G.m_RootDirectory}\\Result\\Calibration\\Image\\After\\{axis}\\";
                        }

                    }
                    else
                    {
                        imgFileName = $"{m__G.m_RootDirectory}\\Result\\Scan\\Image\\{axis}\\Org\\";
                    }
                    if (!Directory.Exists(imgFileName))
                    {
                        Directory.CreateDirectory(imgFileName);
                    }

                    imgFileName += $"{movingStroke}.bmp";
                    m__G.oCam[0].SaveGrabbedImage(1, imgFileName);
                }
                pos += step;
                movingStroke += step;
            }
            m__G.fGraph.Drive_LEDs(0, 0);

            // CSH 0,0,0 위치로 복귀
            MotorMoveAbs6D(mCSHorg.X + xOffset, mCSHorg.Y, mCSHorg.Z, 0, 0, 0);
            MotorSetPivot(0, 0, 0);

            if (axis == Axis.X || axis == Axis.Y)
            {
                ////Probe 초기값 저장
                string probeRawDataPathName = $"{m__G.m_RootDirectory}\\Result\\Glass\\";
                string strProbeRawDataFile = $"{probeRawDataPathName}ProbeRawData_{axis}_{DateTime.Now:yyMMdd_HHmmss}.csv";

                if (!Directory.Exists(probeRawDataPathName))
                    Directory.CreateDirectory(probeRawDataPathName);

                string slstr = "#,X,Y,TZ1,TZ2,TX,TY1,TY2\r\n";

                for (int i = 0; i < mProbe_raw_Data.Count; i++)
                {
                    slstr += i.ToString() + "," +
                                string.Join(",", mProbe_raw_Data[i].Take(7)
                                .Select(x => x.ToString("F5"))) + "\r\n";
                }

                using (StreamWriter writer = new StreamWriter(strProbeRawDataFile))
                {
                    writer.WriteLine(slstr);
                }

                //Probe Glass 보정값 저장
                string probeGlassCompensationDataPathName = $"{m__G.m_RootDirectory}\\Result\\Glass\\";
                string strprobeGlassCompensationDataFile = $"{probeGlassCompensationDataPathName}ProbeGlassCompensationData_{axis}_{DateTime.Now:yyMMdd_HHmmss}.csv";

                if (!Directory.Exists(probeGlassCompensationDataPathName))
                    Directory.CreateDirectory(probeGlassCompensationDataPathName);

                slstr = "#,X,Y,TZ1,TZ2,TX,TY1,TY2\r\n";

                for (int i = 0; i < mProbe_glass_compensation_Data.Count; i++)
                {
                    slstr += i.ToString() + "," +
                                string.Join(",", mProbe_glass_compensation_Data[i].Take(7)
                                .Select(x => x.ToString("F5"))) + "\r\n";
                }

                using (StreamWriter writer = new StreamWriter(strprobeGlassCompensationDataFile))
                {
                    writer.WriteLine(slstr);
                }
            }

            // 측정 데이터 반환         
            measuredData = mCalibrationFullData.ToList();
            return measuredData;
        }

        public List<double[]> FastScanAxis(Axis axis, double onewayStroke, double step, bool isSaveImg = false, bool isCal = false, bool isRemote = false, Axis? axis2 = null, double posAxis2 = 0, int cntRepeat = 1, double xOffset = 0)
        {
            List<double[]> measuredData = new List<double[]>();

            // 6축 Stage 준비
            if (motorizedMeasurementAbort) { return measuredData; }
            MotorSetSpeed6D(SpeedLevel.Normal);
            MotorMoveAbs6D(mCSHorg.X + xOffset, mCSHorg.Y, mCSHorg.Z, 0, 0, 0);

            piPos = new List<double[]>();

            if (axis > Axis.Z)  // TX, TY, TZ
            {
                int pivotAxis = (int)axis - 3;
                MotorSetPivot(mHexapodPivots[pivotAxis].X, mHexapodPivots[pivotAxis].Y, mHexapodPivots[pivotAxis].Z);
            }
            else
            {
                MotorSetPivot(0, 0, 0);
            }

            mAutoCalibrationIndex = 0;
            //SingleFindMark();

            // Axis2의 posAxis2로 1/3씩 이동

            if (axis2 != null && posAxis2 != 0)
            {
                if (axis2 > Axis.Z)  // TX, TY, TZ
                {
                    int pivotAxis = (int)axis2 - 3;
                    MotorSetPivot(mHexapodPivots[pivotAxis].X, mHexapodPivots[pivotAxis].Y, mHexapodPivots[pivotAxis].Z);
                }
                double orgPosAxis2 = MotorCurPosAxis((Axis)axis2);

                if (motorizedMeasurementAbort) { return measuredData; }
                double pos2 = orgPosAxis2 + posAxis2;
                MotorMoveAbsAxis((Axis)axis2, pos2);
                SingleFindMarkWithoutProbe();
            }

            // Axis1  onewayStroke 1/3씩 이동
            double orgPos = MotorCurPosAxis(axis);
            double pos = orgPos;
            if (motorizedMeasurementAbort) { return measuredData; }
            pos -= onewayStroke;
            MotorMoveAbsAxis(axis, pos);
            SingleFindMarkWithoutProbe();

            // backlash 제거를 위한 이동
            double[] backlashPos = axis < Axis.TX ? new double[] { 150, 100, 50 } : new double[] { 15, 10, 5 };

            foreach (var backlash in backlashPos)
            {
                if (motorizedMeasurementAbort) { return measuredData; }
                pos = orgPos - onewayStroke - backlash;
                MotorMoveAbsAxis(axis, pos);
                Thread.Sleep(100);
            }

            // 누적된 데이터 Clear
            mGageFullData.Clear();
            mCalibrationFullData.Clear();
            mPrismTXTYTZ.Clear();
            mStdevTXTYTZ.Clear();
            mProbe_raw_Data.Clear();
            mProbe_glass_compensation_Data.Clear();
            piPos = new List<double[]>();

            double movingStroke = -onewayStroke;
            pos = orgPos - onewayStroke;

            // 진짜 측정 시작
            m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
            m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
            manualLED = true;
            while (movingStroke <= onewayStroke)
            {
                if (motorizedMeasurementAbort)
                {
                    measuredData = mCalibrationFullData.ToList();
                    return measuredData;
                }

                MotorMoveAbsAxis(axis, pos);
                manualLED = true;
                Thread.Sleep(30);
                if (axis == Axis.X && step == 2)
                    SingleFindMarkWithoutProbe(true, 0);    //  X 축에서 값을 읽는 이유는 ProbeXLUT 를 만들기위해.
                else if (axis == Axis.Y && step == 2)
                    SingleFindMarkWithoutProbe(true, 1);    //  Y 축에서 값을 읽는 이유는 ProbeXLUT 를 만들기위해.
                else
                    SingleFindMarkWithoutProbe();

                //piPos.Add(MotorCurPosHexapod());

                // 이미지 저장               
                if (isSaveImg)
                {
                    string imgFileName = "";
                    if (isCal)
                    {
                        if (isRemote)
                        {
                            imgFileName = $"{m__G.m_RootDirectory}\\Result\\Calibration\\Image\\Before\\{axis}\\";
                            if (axis2 != null && posAxis2 != 0)
                            {
                                imgFileName += $"{axis2}{(int)posAxis2}\\";
                            }
                            else
                            {
                                imgFileName += "Org\\";
                            }
                        }
                        else
                        {
                            imgFileName = $"{m__G.m_RootDirectory}\\Result\\Calibration\\Image\\After\\{axis}\\";
                        }

                    }
                    else
                    {
                        imgFileName = $"{m__G.m_RootDirectory}\\Result\\Scan\\Image\\{axis}\\Org\\";
                    }
                    if (!Directory.Exists(imgFileName))
                    {
                        Directory.CreateDirectory(imgFileName);
                    }

                    imgFileName += $"{movingStroke}.bmp";
                    m__G.oCam[0].SaveGrabbedImage(1, imgFileName);
                }
                pos += step;
                movingStroke += step;
            }
            m__G.fGraph.Drive_LEDs(0, 0);

            // CSH 0,0,0 위치로 복귀
            MotorMoveAbs6D(mCSHorg.X + xOffset, mCSHorg.Y, mCSHorg.Z, 0, 0, 0);
            MotorSetPivot(0, 0, 0);

            // 측정 데이터 반환         
            measuredData = mCalibrationFullData.ToList();
            return measuredData;
        }
        public List<double[]> ScanAxisHexapodonly(Axis axis, double onewayStroke, double step, bool isRemote = false, int cntRepeat = 1)
        {
            List<double[]> measuredData = new List<double[]>();

            // 6축 Stage 준비
            if (motorizedMeasurementAbort) { return measuredData; }
            MotorSetSpeed6D(SpeedLevel.Normal);
            MoveHexapodAbs6D(0, 0, 0, 0, 0, 0);
            MotorMoveAbs6D(mCSHorg.X, mCSHorg.Y, mCSHorg.Z, 0, 0, 0);


            if (axis > Axis.Z)  // TX, TY, TZ
            {
                int pivotAxis = (int)axis - 3;
                MotorSetPivot(mHexapodPivots[pivotAxis].X, mHexapodPivots[pivotAxis].Y, mHexapodPivots[pivotAxis].Z);
            }
            else
            {
                MotorSetPivot(0, 0, 0);
            }

            mAutoCalibrationIndex = 0;
            SingleFindMark();


            // Axis1  onewayStroke 1/3씩 이동
            double[] orgPos = MotorCurPosHexapod();
            double pos = orgPos[0];
            if (onewayStroke > 50)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (motorizedMeasurementAbort) { return measuredData; }
                    pos -= onewayStroke / 3;
                    HexPordMotorMoveAbsAxis(axis, pos);
                    SingleFindMark();
                    //임시 디버깅 저장
                    //if (isSaveImg)
                    //{
                    //    string imgFileName = $"{m__G.m_RootDirectory}\\Result\\Scan\\Image\\{axis}\\Org\\";
                    //    imgFileName += $"{pos - orgPos}.bmp";
                    //    m__G.oCam[0].SaveSourceImage(0, imgFileName);
                    //}
                }
            }
            else
            {
                if (motorizedMeasurementAbort) { return measuredData; }
                pos -= onewayStroke;
                HexPordMotorMoveAbsAxis(axis, pos);
                SingleFindMark();
            }

            //backlash 제거를 위한 이동
            double[] backlashPos = axis < Axis.TX ? new double[] { 100, 80, 60, 40, 20 } : new double[] { 15, 10, 5 };

            foreach (var backlash in backlashPos)
            {
                if (motorizedMeasurementAbort) { return measuredData; }
                pos = orgPos[0] - onewayStroke - backlash;
                HexPordMotorMoveAbsAxis(axis, pos);
                Thread.Sleep(300);
            }

            // 누적된 데이터 Clear
            mGageFullData.Clear();
            mCalibrationFullData.Clear();
            mPrismTXTYTZ.Clear();
            mStdevTXTYTZ.Clear();
            mProbe_raw_Data.Clear();
            mProbe_glass_compensation_Data.Clear();

            piPos = new List<double[]>();

            double movingStroke = -onewayStroke;
            pos = orgPos[0] - onewayStroke;

            // 진짜 측정 시작
            while (movingStroke <= onewayStroke)
            {
                if (motorizedMeasurementAbort)
                {
                    measuredData = mCalibrationFullData.ToList();
                    return measuredData;
                }

                HexPordMotorMoveAbsAxis(axis, pos);
                if (axis < Axis.TX)
                {
                    Thread.Sleep(1000);
                }
                else
                {
                    Thread.Sleep(600);
                };

                for (int cnt = 0; cnt < cntRepeat; cnt++)
                {
                    SingleFindMark();
                    if (cntRepeat != 1)
                    {
                        Thread.Sleep(300);
                    }
                    piPos.Add(MotorCurPosHexapod());
                }
                pos += step;
                movingStroke += step;
            }

            // CSH 0,0,0 위치로 복귀
            MoveHexapodAbs6D(0, 0, 0, 0, 0, 0);
            MotorMoveAbs6D(mCSHorg.X, mCSHorg.Y, mCSHorg.Z, 0, 0, 0);

            MotorSetPivot(0, 0, 0);

            ////Probe 초기값 저장
            //string probeRawDataPathName = $"{m__G.m_RootDirectory}\\Result\\Glass\\";
            //string strProbeRawDataFile = $"{probeRawDataPathName}ProbeRawData_{axis}_{DateTime.Now:yyMMdd_HHmmss}.csv";

            //if (!Directory.Exists(probeRawDataPathName))
            //    Directory.CreateDirectory(probeRawDataPathName);

            //string slstr = "#,X,Y,TZ1,TZ2,TX,TY1,TY2\r\n";

            //for (int i = 0; i < mProbe_raw_Data.Count; i++)
            //{
            //    slstr += i.ToString() + "," +
            //                string.Join(",", mProbe_raw_Data[i].Take(7)
            //                .Select(x => x.ToString("F5"))) + "\r\n";
            //}

            //using (StreamWriter writer = new StreamWriter(strProbeRawDataFile))
            //{
            //    writer.WriteLine(slstr);
            //}

            ////Probe Glass 보정값 저장
            //string probeGlassCompensationDataPathName = $"{m__G.m_RootDirectory}\\Result\\Glass\\";
            //string strprobeGlassCompensationDataFile = $"{probeGlassCompensationDataPathName}ProbeGlassCompensationData_{axis}_{DateTime.Now:yyMMdd_HHmmss}.csv";

            //if (!Directory.Exists(probeGlassCompensationDataPathName))
            //    Directory.CreateDirectory(probeGlassCompensationDataPathName);

            //slstr = "#,X,Y,TZ1,TZ2,TX,TY1,TY2\r\n";

            //for (int i = 0; i < mProbe_glass_compensation_Data.Count; i++)
            //{
            //    slstr += i.ToString() + "," +
            //                string.Join(",", mProbe_glass_compensation_Data[i].Take(7)
            //                .Select(x => x.ToString("F5"))) + "\r\n";
            //}

            //using (StreamWriter writer = new StreamWriter(strprobeGlassCompensationDataFile))
            //{
            //    writer.WriteLine(slstr);
            //}

            // 측정 데이터 반환         
            measuredData = mCalibrationFullData.ToList();
            return measuredData;
        }



        private bool CalculateESViewYPCalibration(List<List<double[]>> stabilizedDataList, bool isRemote)
        {
            bool res = false;

            if (stabilizedDataList == null || stabilizedDataList.Count == 0)
                return res;
            SaveMeasuredData(stabilizedDataList, $"EastViewYP_{(isRemote ? "Before" : "After")}", "Calibration");

            string DoNotTouchPathName = m__G.m_RootDirectory + "\\DoNotTouch\\";
            string lstr = "";

            //  stablizedData[i][0] : X
            //  stablizedData[i][1] : Y
            //  stablizedData[i][2] : Z
            //  stablizedData[i][3 : TX   
            //  stablizedData[i][4 : TY   
            //  stablizedData[i][5] : TZ   
            //  stablizedData[i][16] : X
            //  stablizedData[i][17] : Y
            //  stablizedData[i][18] : Z
            //  stablizedData[i][19] : TX   
            //  stablizedData[i][20] : TY   
            //  stablizedData[i][21] : TZ   


            if (stabilizedDataList.Count < 2)
                return res;

            // Z drive
            List<double[]> stabilizedData = stabilizedDataList[0];
            int effLength = stabilizedData.Count;
            // Ypp of the center of N-S Mark 
            mZCalAvgY1Y2pp = Math.Abs(stabilizedData[0][7] - stabilizedData[effLength - 1][7] + stabilizedData[0][9] - stabilizedData[effLength - 1][9]) / 2;
            // Ypp of the E Mark
            mZCalY3pp = Math.Abs(stabilizedData[0][11] - stabilizedData[effLength - 1][11]);

            // Y drive
            stabilizedData = stabilizedDataList[1];
            effLength = stabilizedData.Count;
            // Ypp of the center of N-S Mark 
            mYCalAvgY1Y2pp = Math.Abs(stabilizedData[0][7] - stabilizedData[effLength - 1][7] + stabilizedData[0][9] - stabilizedData[effLength - 1][9]) / 2;
            // Ypp of the E Mark
            mYCalY3pp = Math.Abs(stabilizedData[0][11] - stabilizedData[effLength - 1][11]);

            //  eastSideViewAngle 는 ( Z 구동 시 [Ypp of E Mark] - [Ypp of the center of N-S Mark] ) - ( Y 구동 시 [Ypp of E Mark] - [Ypp of the center of N-S Mark] ) 
            double eastSideViewAngle = (mZCalY3pp - mZCalAvgY1Y2pp) - (mYCalY3pp - mYCalAvgY1Y2pp);
            mEstimatedEastViewYscale = (mYCalAvgY1Y2pp + mZCalAvgY1Y2pp) / (mYCalY3pp + mZCalY3pp);

            //string isPass = Math.Abs(eastSideViewAngle) <= 0.1 ? "Pass" : "Fail";
            string isPass = Math.Abs(eastSideViewAngle) <= 0.15 ? "Pass" : "Fail";
            lstr = $"E-S View YP : {eastSideViewAngle:E5} ({isPass})\r\n";
            lstr += "E-S View YP Scale\t" + mEstimatedEastViewYscale.ToString("E5") + "\r\n";


            AddVsnLog(lstr);

            if (isRemote)
            {
                // 저장
                string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + camID0 + ".txt";
                StreamReader sr = new StreamReader(scaleNthetaFile);
                string allstr = sr.ReadToEnd();
                string[] allLines = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                sr.Close();

                string[] strEastScaleLine = allLines[7].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                allLines[7] = mEstimatedEastViewYscale.ToString("E5") + "\t//";
                for (int i = 1; i < strEastScaleLine.Length; i++)
                    allLines[7] += strEastScaleLine[i];

                StreamWriter wr = new StreamWriter(scaleNthetaFile);
                for (int i = 0; i < allLines.Length; i++)
                {
                    wr.WriteLine(allLines[i]);
                }
                wr.Close();
                AddVsnLog($"Scale factor updated in the file 'ScaleNTheta{camID0}'");

                LoadScaleNTheta();
            }
            if (isPass == "Pass")
                res = true;

            return res;
        }

        public void AddY1Y2Y3LUTtoscaleNthetaFile(FAutoLearn.FZMath.Point2D[][] y1y2y3LUT)
        {
            string DoNotTouchPathName = m__G.m_RootDirectory + "\\DoNotTouch\\";
            string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + camID0 + ".txt";
            StreamReader sr = new StreamReader(scaleNthetaFile);
            string allstr = sr.ReadToEnd();
            string[] allLines = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
            sr.Close();

            string[] strEastScaleLine = allLines[7].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
            allLines[7] = mEstimatedEastViewYscale.ToString("E5") + "\t//";
            for (int i = 1; i < strEastScaleLine.Length; i++)
                allLines[7] += strEastScaleLine[i];

            StreamWriter wr = new StreamWriter(scaleNthetaFile);
            for (int i = 0; i < allLines.Length; i++)
            {
                wr.WriteLine(allLines[i]);
            }
            wr.Close();
            AddVsnLog($"Y1Y2Y3 LUT updated in the file 'ScaleNTheta{camID0}'");
        }
        public bool RemoteAxisCalibration(Axis axis, List<List<double[]>> stabilizedDataList, bool isRemote, bool IsRecal)
        {
            if (stabilizedDataList == null || stabilizedDataList.Count == 0)
                return false;

            SaveMeasuredData(stabilizedDataList, $"{axis}_{(isRemote ? "Before" : "After")}", "Calibration");

            List<double[]> stabilizedData = null;
            int effLength = 0;

            string DoNotTouchPathName = m__G.m_RootDirectory + "\\DoNotTouch\\";

            string lstr = "";
            int debug = 0;

            switch (axis)
            {
                //  stablizedData[i][0] : X
                //  stablizedData[i][1] : Y
                //  stablizedData[i][2] : Z
                //  stablizedData[i][3 : TX   
                //  stablizedData[i][4 : TY   
                //  stablizedData[i][5] : TZ   
                //  stablizedData[i][16] : X
                //  stablizedData[i][17] : Y
                //  stablizedData[i][18] : Z
                //  stablizedData[i][19] : TX   
                //  stablizedData[i][20] : TY   
                //  stablizedData[i][21] : TZ   
                case Axis.X:
                    {
                        stabilizedData = stabilizedDataList[0];
                        effLength = stabilizedData.Count;

                        var sXX = new FZMath.Point2D[effLength];
                        var sXtoY = new FZMath.Point2D[effLength];
                        var sXtoZ = new FZMath.Point2D[effLength];
                        var sXtoTX = new FZMath.Point2D[effLength];
                        var sXtoTY = new FZMath.Point2D[effLength];
                        var sXtoTZ = new FZMath.Point2D[effLength];

                        double[] sY = new double[effLength];
                        double[] sZ = new double[effLength];

                        for (int i = 0; i < effLength; i++)
                        {
                            double x = stabilizedData[i][0];    // CSH X 값
                            sXX[i] = new FZMath.Point2D(x, stabilizedData[i][16]); // probe X
                            sXtoY[i] = new FZMath.Point2D(x, stabilizedData[i][1] - stabilizedData[i][17]);   //  CSH Y - probe Y from 6 axis stage
                            sXtoZ[i] = new FZMath.Point2D(x, stabilizedData[i][2] - stabilizedData[i][18]);   //  CSH Z - probe Z from 6 axis stage
                            sXtoTX[i] = new FZMath.Point2D(x, stabilizedData[i][3] - stabilizedData[i][19]);   //  CSH TX - probe TX from 6 axis stage
                            sXtoTY[i] = new FZMath.Point2D(x, stabilizedData[i][4] - stabilizedData[i][20]);   //  CSH TY - probe TY from 6 axis stage
                            sXtoTZ[i] = new FZMath.Point2D(x, stabilizedData[i][5] - stabilizedData[i][21]);   //  CSH TZ - probe TZ from 6 axis stage

                            sY[i] = stabilizedData[i][1];
                            sZ[i] = stabilizedData[i][2];
                        }

                        // Sclae 계수 변수
                        double[] XtoXab = new double[3] { 0, 1, 0 };
                        double[] XtoYab = new double[3] { 0, 0, 0 };
                        double[] XtoZab = new double[3] { 0, 0, 0 };
                        double[] XtoTXab = new double[3] { 0, 0, 0 };
                        double[] XtoTYab = new double[3] { 0, 0, 0 };
                        double[] XtoTZab = new double[3] { 0, 0, 0 };

                        double Yavg = sY.Average();
                        double Zavg = sZ.Average();


                        if (IsRecal)
                        {
                            MILlib.mFAL.mFZM.mcLP1stPoly(sXX, effLength, ref XtoXab[1], ref XtoXab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sXtoY, effLength, ref XtoYab[1], ref XtoYab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sXtoZ, effLength, ref XtoZab[1], ref XtoZab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sXtoTX, effLength, ref XtoTXab[1], ref XtoTXab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sXtoTY, effLength, ref XtoTYab[1], ref XtoTYab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sXtoTZ, effLength, ref XtoTZab[1], ref XtoTZab[2]);

                            if (double.IsNaN(XtoXab[1]) || double.IsNaN(XtoYab[1]) || double.IsNaN(XtoZab[1]) || double.IsNaN(XtoTXab[1]) || double.IsNaN(XtoTYab[1]) || double.IsNaN(XtoTZab[1]))
                                return false;

                            lstr = $"XX Scale : {XtoXab[1]:E5}\r\n";
                            lstr += $"XtoY : {XtoYab[1]:E5}\r\n";
                            lstr += $"XtoZ : {XtoZab[1]:E5}\r\n";
                            lstr += $"XtoT : {XtoTXab[1]:E5}\r\n";
                            lstr += $"XtoTY : {XtoTYab[1]:E5}\r\n";
                            lstr += $"XtoTZ : {XtoTZab[1]:E5}\r\n";

                            for (int i = 0; i < 3; i++)
                            {
                                if (i == 1)
                                {
                                    XtoXab[i] = MILlib.mFAL.mFZM.mScaleX[i] * XtoXab[i];
                                    XtoYab[i] = MILlib.mFAL.mFZM.mXtoYst[i] + XtoYab[i];
                                    XtoZab[i] = MILlib.mFAL.mFZM.mXtoZst[i] + XtoZab[i];
                                    XtoTXab[i] = MILlib.mFAL.mFZM.mXtoTXst[i] + XtoTXab[i];
                                    XtoTYab[i] = MILlib.mFAL.mFZM.mXtoTYst[i] + XtoTYab[i];
                                    XtoTZab[i] = MILlib.mFAL.mFZM.mXtoTZst[i] + XtoTZab[i];
                                }
                                else
                                {
                                    XtoXab[i] = MILlib.mFAL.mFZM.mScaleX[i];
                                    XtoYab[i] = MILlib.mFAL.mFZM.mXtoYst[i];
                                    XtoZab[i] = MILlib.mFAL.mFZM.mXtoZst[i];
                                    XtoTXab[i] = MILlib.mFAL.mFZM.mXtoTXst[i];
                                    XtoTYab[i] = MILlib.mFAL.mFZM.mXtoTYst[i];
                                    XtoTZab[i] = MILlib.mFAL.mFZM.mXtoTZst[i];
                                }
                            }
                        }
                        else
                        {
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sXX, effLength, ref XtoXab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sXtoY, effLength, ref XtoYab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sXtoZ, effLength, ref XtoZab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sXtoTX, effLength, ref XtoTXab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sXtoTY, effLength, ref XtoTYab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sXtoTZ, effLength, ref XtoTZab);

                            if (double.IsNaN(XtoXab[1]) || double.IsNaN(XtoYab[1]) || double.IsNaN(XtoZab[1]) || double.IsNaN(XtoTXab[1]) || double.IsNaN(XtoTYab[1]) || double.IsNaN(XtoTZab[1]))
                                return false;

                            lstr = "XX Scale\t" + XtoXab[0].ToString("E5") + ",\t" + XtoXab[1].ToString("E5") + ",\t" + XtoXab[2].ToString("E5") + "\r\n";
                            lstr += "XtoY\t" + XtoYab[0].ToString("E5") + ",\t" + XtoYab[1].ToString("E5") + ",\t" + XtoYab[2].ToString("E5") + "\r\n";
                            lstr += "XtoZ\t" + XtoZab[0].ToString("E5") + ",\t" + XtoZab[1].ToString("E5") + ",\t" + XtoZab[2].ToString("E5") + "\r\n";
                            lstr += "XtoTX\t" + XtoTXab[0].ToString("E5") + ",\t" + XtoTXab[1].ToString("E5") + ",\t" + XtoTXab[2].ToString("E5") + "\r\n";
                            lstr += "XtoTY\t" + XtoTYab[0].ToString("E5") + ",\t" + XtoTYab[1].ToString("E5") + ",\t" + XtoTYab[2].ToString("E5") + "\r\n";
                            lstr += "XtoTZ\t" + XtoTZab[0].ToString("E5") + ",\t" + XtoTZab[1].ToString("E5") + ",\t" + XtoTZab[2].ToString("E5") + "\r\n";
                        }

                        // XJtoX 구하기
                        double[] XJtoXab = null;
                        if (!IsRecal)
                        {
                            XJtoXab = new double[2];

                            // XY to X
                            if (stabilizedDataList.Count > 2)
                            {

                                double[] XYtoXab = new double[2];

                                for (int i = 0; i < 2; i++)
                                {
                                    stabilizedData = stabilizedDataList[i + 1];
                                    effLength = stabilizedData.Count;

                                    sY = new double[effLength];
                                    sXX = new FZMath.Point2D[effLength];

                                    for (int j = 0; j < effLength; j++)
                                    {
                                        sY[j] = stabilizedData[j][1];    // CSH Y 값
                                        sXX[j] = new FZMath.Point2D(stabilizedData[j][0], stabilizedData[j][16]); // probe X
                                    }

                                    double YavgfromXY = sY.Average();
                                    double[] XtoXabfromeXY = new double[3];
                                    MILlib.mFAL.mFZM.mcLMS1stPoly(sXX, effLength, ref XtoXabfromeXY[1], ref XtoXabfromeXY[0]);

                                    XYtoXab[i] = (XtoXabfromeXY[1] - XtoXab[1]) / (YavgfromXY - Yavg);
                                }

                                XJtoXab[0] = XYtoXab.Average();
                            }

                            // XZ to X
                            if (stabilizedDataList.Count == 5)
                            {
                                double[] XZtoXab = new double[2];

                                for (int i = 0; i < 2; i++)
                                {
                                    stabilizedData = stabilizedDataList[i + 3];
                                    effLength = stabilizedData.Count;

                                    sZ = new double[effLength];
                                    sXX = new FZMath.Point2D[effLength];

                                    for (int j = 0; j < effLength; j++)
                                    {
                                        sZ[j] = stabilizedData[j][2];    // CSH Z 값
                                        sXX[j] = new FZMath.Point2D(stabilizedData[j][0], stabilizedData[j][16]); // probe Z
                                    }

                                    double ZavgfromXZ = sZ.Average();
                                    double[] XtoXabfromeXZ = new double[3];
                                    MILlib.mFAL.mFZM.mcLMS1stPoly(sXX, effLength, ref XtoXabfromeXZ[1], ref XtoXabfromeXZ[0]);

                                    XZtoXab[i] = (XtoXabfromeXZ[1] - XtoXab[1]) / (ZavgfromXZ - Zavg);
                                }

                                XJtoXab[1] = XZtoXab.Average();
                            }

                            lstr += "XYtoX\t" + XJtoXab[0].ToString("E5") + "\r\n";
                            lstr += "XZtoX\t" + XJtoXab[1].ToString("E5") + "\r\n";
                        }

                        // ScaleNTheta 업데이트
                        if (isRemote)
                        {
                            string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + camID0 + ".txt";
                            StreamReader sr = new StreamReader(scaleNthetaFile);
                            string allstr = sr.ReadToEnd();
                            sr.Close();
                            string[] allLines = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            // X
                            string[] strXXscaleLine = allLines[1].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[1] = XtoXab[0].ToString("E5") + "\t" + XtoXab[1].ToString("E5") + "\t" + XtoXab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strXXscaleLine.Length; i++)
                                allLines[1] += strXXscaleLine[i];
                            // X TO Y
                            string[] strXtoYLine = allLines[8].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[8] = XtoYab[0].ToString("E5") + "\t" + XtoYab[1].ToString("E5") + "\t" + XtoYab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strXtoYLine.Length; i++)
                                allLines[8] += strXtoYLine[i];
                            // X TO Z
                            string[] strXtoZLine = allLines[9].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[9] = XtoZab[0].ToString("E5") + "\t" + XtoZab[1].ToString("E5") + "\t" + XtoZab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strXtoZLine.Length; i++)
                                allLines[9] += strXtoZLine[i];
                            // X TO TX
                            string[] strXtoTXLine = allLines[10].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            //allLines[10] = $"{0:E5}\t{XtoTXab[1]:E5}\t{0:E5}\t//";
                            allLines[10] = XtoTXab[0].ToString("E5") + "\t" + XtoTXab[1].ToString("E5") + "\t" + XtoTXab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strXtoTXLine.Length; i++)
                                allLines[10] += strXtoTXLine[i];
                            // X TO TY
                            string[] strXtoTYLine = allLines[11].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            //allLines[11] = $"{0:E5}\t{XtoTYab[1]:E5}\t{0:E5}\t//";
                            allLines[11] = XtoTYab[0].ToString("E5") + "\t" + XtoTYab[1].ToString("E5") + "\t" + XtoTYab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strXtoTYLine.Length; i++)
                                allLines[11] += strXtoTYLine[i];
                            // X TO TZ
                            string[] strXtoTZLine = allLines[12].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            //allLines[12] = $"{0:E5}\t{XtoTZab[1]:E5}\t{0:E5}\t//";
                            allLines[12] = XtoTZab[0].ToString("E5") + "\t" + XtoTZab[1].ToString("E5") + "\t" + XtoTZab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strXtoTZLine.Length; i++)
                                allLines[12] += strXtoTZLine[i];

                            if (XJtoXab != null && !IsRecal)
                            {
                                string[] strXJtoXLine = allLines[29].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                                allLines[29] = XJtoXab[0].ToString("E5") + "\t" + XJtoXab[1].ToString("E5") + "\t//";
                                for (int i = 1; i < strXJtoXLine.Length; i++)
                                    allLines[29] += strXJtoXLine[i];
                            }

                            StreamWriter wr = new StreamWriter(scaleNthetaFile);
                            for (int i = 0; i < allLines.Length; i++)
                            {
                                wr.WriteLine(allLines[i]);
                            }
                            wr.Close();
                            AddVsnLog($"Scale factor updated in the file 'ScaleNTheta{camID0}'");
                        }
                        break;
                    }
                case Axis.Y:
                    {
                        stabilizedData = stabilizedDataList[0];
                        effLength = stabilizedData.Count;

                        var sYY = new FZMath.Point2D[effLength];
                        var sYtoX = new FZMath.Point2D[effLength];
                        var sYtoZ = new FZMath.Point2D[effLength];
                        var sYtoTX = new FZMath.Point2D[effLength];
                        var sYtoTY = new FZMath.Point2D[effLength];
                        var sYtoTZ = new FZMath.Point2D[effLength];

                        double[] sX = new double[effLength];
                        double[] sZ = new double[effLength];

                        for (int i = 0; i < effLength; i++)
                        {
                            double x = stabilizedData[i][1];    // CSH Y 값
                            sYY[i] = new FZMath.Point2D(x, stabilizedData[i][17]); // probe X
                            sYtoX[i] = new FZMath.Point2D(x, stabilizedData[i][0] - stabilizedData[i][16]);   //  CSH X - probe X from 6 axis stage
                            sYtoZ[i] = new FZMath.Point2D(x, stabilizedData[i][2] - stabilizedData[i][18]);   //  CSH Z - probe Z from 6 axis stage
                            sYtoTX[i] = new FZMath.Point2D(x, stabilizedData[i][3] - stabilizedData[i][19]);   //  CSH TX - probe TX from 6 axis stage
                            sYtoTY[i] = new FZMath.Point2D(x, stabilizedData[i][4] - stabilizedData[i][20]);   //  CSH TY - probe TY from 6 axis stage
                            sYtoTZ[i] = new FZMath.Point2D(x, stabilizedData[i][5] - stabilizedData[i][21]);   //  CSH TZ - probe TZ from 6 axis stage

                            sX[i] = stabilizedData[i][0];
                            sZ[i] = stabilizedData[i][2];
                        }

                        double[] YtoYab = new double[3] { 0, 1, 0 };
                        double[] YtoXab = new double[3] { 0, 0, 0 };
                        double[] YtoZab = new double[3] { 0, 0, 0 };
                        double[] YtoTXab = new double[3] { 0, 0, 0 };
                        double[] YtoTYab = new double[3] { 0, 0, 0 };
                        double[] YtoTZab = new double[3] { 0, 0, 0 };

                        double Xavg = sX.Average();
                        double Zavg = sZ.Average();

                        if (IsRecal)
                        {
                            MILlib.mFAL.mFZM.mcLP1stPoly(sYY, effLength, ref YtoYab[1], ref YtoYab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sYtoX, effLength, ref YtoXab[1], ref YtoXab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sYtoZ, effLength, ref YtoZab[1], ref YtoZab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sYtoTX, effLength, ref YtoTXab[1], ref YtoTXab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sYtoTY, effLength, ref YtoTYab[1], ref YtoTYab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sYtoTZ, effLength, ref YtoTZab[1], ref YtoTZab[2]);

                            if (double.IsNaN(YtoYab[1]) || double.IsNaN(YtoXab[1]) || double.IsNaN(YtoZab[1]) || double.IsNaN(YtoTXab[1]) || double.IsNaN(YtoTYab[1]) || double.IsNaN(YtoTZab[1]))
                                return false;

                            lstr = "YY Scale\t" + YtoYab[1].ToString("E5") + "\r\n";
                            lstr += "YtoX\t" + YtoXab[1].ToString("E5") + "\r\n";
                            lstr += "YtoZ\t" + YtoZab[1].ToString("E5") + "\r\n";
                            lstr += "YtoTX\t" + YtoTXab[1].ToString("E5") + "\r\n";
                            lstr += "YtoTY\t" + YtoTYab[1].ToString("E5") + "\r\n";
                            lstr += "YtoTZ\t" + YtoTZab[1].ToString("E5") + "\r\n";

                            for (int i = 0; i < 3; i++)
                            {
                                if (i == 1)
                                {
                                    YtoYab[i] = MILlib.mFAL.mFZM.mScaleY[i] * YtoYab[i];
                                    YtoXab[i] = MILlib.mFAL.mFZM.mYtoXst[i] + YtoXab[i];
                                    YtoZab[i] = MILlib.mFAL.mFZM.mYtoZst[i] + YtoZab[i];
                                    YtoTXab[i] = MILlib.mFAL.mFZM.mYtoTXst[i] + YtoTXab[i];
                                    YtoTYab[i] = MILlib.mFAL.mFZM.mYtoTYst[i] + YtoTYab[i];
                                    YtoTZab[i] = MILlib.mFAL.mFZM.mYtoTZst[i] + YtoTZab[i];
                                }
                                else
                                {
                                    YtoYab[i] = MILlib.mFAL.mFZM.mScaleY[i];
                                    YtoXab[i] = MILlib.mFAL.mFZM.mYtoXst[i];
                                    YtoZab[i] = MILlib.mFAL.mFZM.mYtoZst[i];
                                    YtoTXab[i] = MILlib.mFAL.mFZM.mYtoTXst[i];
                                    YtoTYab[i] = MILlib.mFAL.mFZM.mYtoTYst[i];
                                    YtoTZab[i] = MILlib.mFAL.mFZM.mYtoTZst[i];
                                }
                            }
                        }
                        else
                        {
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sYY, effLength, ref YtoYab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sYtoX, effLength, ref YtoXab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sYtoZ, effLength, ref YtoZab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sYtoTX, effLength, ref YtoTXab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sYtoTY, effLength, ref YtoTYab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sYtoTZ, effLength, ref YtoTZab);

                            if (double.IsNaN(YtoYab[1]) || double.IsNaN(YtoXab[1]) || double.IsNaN(YtoZab[1]) || double.IsNaN(YtoTXab[1]) || double.IsNaN(YtoTYab[1]) || double.IsNaN(YtoTZab[1]))
                                return false;

                            lstr = "YY Scale\t" + YtoYab[0].ToString("E5") + ",\t" + YtoYab[1].ToString("E5") + ",\t" + YtoYab[2].ToString("E5") + "\r\n";
                            lstr += "YtoX\t" + YtoXab[0].ToString("E5") + ",\t" + YtoXab[1].ToString("E5") + ",\t" + YtoXab[2].ToString("E5") + "\r\n";
                            lstr += "YtoZ\t" + YtoZab[0].ToString("E5") + ",\t" + YtoZab[1].ToString("E5") + ",\t" + YtoZab[2].ToString("E5") + "\r\n";

                            lstr += "YtoTX\t" + YtoTXab[0].ToString("E5") + ",\t" + YtoTXab[1].ToString("E5") + ",\t" + YtoTXab[2].ToString("E5") + "\r\n";
                            lstr += "YtoTY\t" + YtoTYab[0].ToString("E5") + ",\t" + YtoTYab[1].ToString("E5") + ",\t" + YtoTYab[2].ToString("E5") + "\r\n";
                            lstr += "YtoTZ\t" + YtoTZab[0].ToString("E5") + ",\t" + YtoTZab[1].ToString("E5") + ",\t" + YtoTZab[2].ToString("E5") + "\r\n";
                        }

                        // YJtoY 구하기
                        double[] YJtoYab = null;
                        if (!IsRecal)
                        {
                            YJtoYab = new double[2];

                            // YX to Y
                            if (stabilizedDataList.Count > 2)
                            {

                                double[] YXtoYab = new double[2];

                                for (int i = 0; i < 2; i++)
                                {
                                    stabilizedData = stabilizedDataList[i + 1];
                                    effLength = stabilizedData.Count;

                                    sX = new double[effLength];
                                    sYY = new FZMath.Point2D[effLength];

                                    for (int j = 0; j < effLength; j++)
                                    {
                                        sX[j] = stabilizedData[j][0];    // CSH X 값
                                        sYY[j] = new FZMath.Point2D(stabilizedData[j][1], stabilizedData[j][17]); // probe Y
                                    }

                                    double XavgfromYX = sX.Average();
                                    double[] YtoYabfromeYX = new double[3];
                                    MILlib.mFAL.mFZM.mcLMS1stPoly(sYY, effLength, ref YtoYabfromeYX[1], ref YtoYabfromeYX[0]);

                                    YXtoYab[i] = (YtoYabfromeYX[1] - YtoYab[1]) / (XavgfromYX - Xavg);
                                }

                                YJtoYab[0] = YXtoYab.Average();
                            }

                            // YZ to Y
                            if (stabilizedDataList.Count == 5)
                            {
                                double[] YZtoYab = new double[2];

                                for (int i = 0; i < 2; i++)
                                {
                                    stabilizedData = stabilizedDataList[i + 3];
                                    effLength = stabilizedData.Count;

                                    sZ = new double[effLength];
                                    sYY = new FZMath.Point2D[effLength];

                                    for (int j = 0; j < effLength; j++)
                                    {
                                        sZ[j] = stabilizedData[j][2];    // CSH Z 값
                                        sYY[j] = new FZMath.Point2D(stabilizedData[j][1], stabilizedData[j][17]); // probe Y
                                    }

                                    double ZavgfromYZ = sZ.Average();
                                    double[] YtoYabfromeYZ = new double[3];
                                    MILlib.mFAL.mFZM.mcLMS1stPoly(sYY, effLength, ref YtoYabfromeYZ[1], ref YtoYabfromeYZ[0]);

                                    YZtoYab[i] = (YtoYabfromeYZ[1] - YtoYab[1]) / (ZavgfromYZ - Zavg);
                                }

                                YJtoYab[1] = YZtoYab.Average();
                            }

                            lstr += "YXtoY\t" + YJtoYab[0].ToString("E5") + "\r\n";
                            lstr += "YZtoY\t" + YJtoYab[1].ToString("E5") + "\r\n";
                        }

                        // ScaleNTheta 업데이트
                        if (isRemote)
                        {
                            string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + camID0 + ".txt";
                            StreamReader sr = new StreamReader(scaleNthetaFile);
                            string allstr = sr.ReadToEnd();
                            sr.Close();
                            string[] allLines = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);

                            // Y
                            string[] strYYscaleLine = allLines[2].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[2] = YtoYab[0].ToString("E5") + "\t" + YtoYab[1].ToString("E5") + "\t" + YtoYab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strYYscaleLine.Length; i++)
                                allLines[2] += strYYscaleLine[i];
                            // Y TO X
                            string[] strYtoXLine = allLines[13].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[13] = YtoXab[0].ToString("E5") + "\t" + YtoXab[1].ToString("E5") + "\t" + YtoXab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strYtoXLine.Length; i++)
                                allLines[13] += strYtoXLine[i];
                            // Y TO Z
                            string[] strYtoZLine = allLines[14].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[14] = YtoZab[0].ToString("E5") + "\t" + YtoZab[1].ToString("E5") + "\t" + YtoZab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strYtoZLine.Length; i++)
                                allLines[14] += strYtoZLine[i];
                            // Y TO TX
                            string[] strYtoTXLine = allLines[15].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            //allLines[15] = $"{0:E5}\t{YtoTXab[1]:E5}\t{0:E5}\t//";
                            allLines[15] = YtoTXab[0].ToString("E5") + "\t" + YtoTXab[1].ToString("E5") + "\t" + YtoTXab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strYtoTXLine.Length; i++)
                                allLines[15] += strYtoTXLine[i];
                            // Y TO TY
                            string[] strYtoTYLine = allLines[16].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            //allLines[16] = $"{0:E5}\t{YtoTYab[1]:E5}\t{0:E5}\t//";
                            allLines[16] = YtoTYab[0].ToString("E5") + "\t" + YtoTYab[1].ToString("E5") + "\t" + YtoTYab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strYtoTYLine.Length; i++)
                                allLines[16] += strYtoTYLine[i];
                            // Y TO TZ
                            string[] strYtoTZLine = allLines[17].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            //allLines[17] = $"{0:E5}\t{YtoTZab[1]:E5}\t{0:E5}\t//";
                            allLines[17] = YtoTZab[0].ToString("E5") + "\t" + YtoTZab[1].ToString("E5") + "\t" + YtoTZab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strYtoTZLine.Length; i++)
                                allLines[17] += strYtoTZLine[i];

                            if (YJtoYab != null && !IsRecal)
                            {
                                string[] strYJtoYLine = allLines[30].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                                allLines[30] = YJtoYab[0].ToString("E5") + "\t" + YJtoYab[1].ToString("E5") + "\t//";
                                for (int i = 1; i < strYJtoYLine.Length; i++)
                                    allLines[30] += strYJtoYLine[i];
                            }

                            StreamWriter wr = new StreamWriter(scaleNthetaFile);
                            for (int i = 0; i < allLines.Length; i++)
                            {
                                wr.WriteLine(allLines[i]);
                            }
                            wr.Close();
                            AddVsnLog($"Scale factor updated in the file 'ScaleNTheta{camID0}'");
                        }
                        break;
                    }
                case Axis.Z:
                    {
                        //  Z scale 구하기
                        stabilizedData = stabilizedDataList[0];
                        effLength = stabilizedData.Count;

                        FZMath.Point2D[] sZZ = new FZMath.Point2D[effLength];
                        FZMath.Point2D[] sZtoX = new FZMath.Point2D[effLength];
                        FZMath.Point2D[] sZtoY = new FZMath.Point2D[effLength];
                        FZMath.Point2D[] sZtoTX = new FZMath.Point2D[effLength];
                        FZMath.Point2D[] sZtoTY = new FZMath.Point2D[effLength];
                        FZMath.Point2D[] sZtoTZ = new FZMath.Point2D[effLength];

                        double[] sX = new double[effLength];
                        double[] sY = new double[effLength];

                        int sZtoTX_begin = 0;
                        int sZtoTX_end = 0;
                        for (int i = 0; i < effLength; i++)
                        {

                            double x = stabilizedData[i][2];    // CSH Z 값
                            sZZ[i] = new FZMath.Point2D(x, stabilizedData[i][18]); // probe Z
                            sZtoX[i] = new FZMath.Point2D(x, stabilizedData[i][0] - stabilizedData[i][16]);   //  CSH X - probe X from 6 axis stage
                            sZtoY[i] = new FZMath.Point2D(x, stabilizedData[i][1] - stabilizedData[i][17]);   //  CSH Y - probe Y from 6 axis stage
                            sZtoTX[i] = new FZMath.Point2D(x, stabilizedData[i][3] - stabilizedData[i][19]);   //  CSH TX - probe TX from 6 axis stage
                            if (stabilizedData[i][18] > -1050 && sZtoTX_begin == 0) //  Z 범위는 +/-1000 구간에서 오차 최소화에 집중한다.
                                sZtoTX_begin = i;
                            if (stabilizedData[i][18] > 1050 && sZtoTX_end == 0)
                                sZtoTX_end = i;

                            sZtoTY[i] = new FZMath.Point2D(x, stabilizedData[i][4] - stabilizedData[i][20]);   //  CSH TY - probe TY from 6 axis stage
                            sZtoTZ[i] = new FZMath.Point2D(x, stabilizedData[i][5] - stabilizedData[i][21]);   //  CSH TZ - probe TZ from 6 axis stage

                            sX[i] = stabilizedData[i][0];
                            sY[i] = stabilizedData[i][1];
                        }

                        // Scale 변수
                        double[] ZtoZab = new double[3] { 0, 1, 0 };
                        double[] ZtoXab = new double[3] { 0, 0, 0 };
                        double[] ZtoYab = new double[3] { 0, 0, 0 };
                        double[] ZtoTXab = new double[3] { 0, 0, 0 };
                        double[] ZtoTYab = new double[3] { 0, 0, 0 };
                        double[] ZtoTZab = new double[3] { 0, 0, 0 };

                        double Xavg = sX.Average();
                        double Yavg = sY.Average();

                        if (IsRecal)
                        {
                            MILlib.mFAL.mFZM.mcLP1stPoly(sZZ, effLength, ref ZtoZab[1], ref ZtoZab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sZtoX, effLength, ref ZtoXab[1], ref ZtoXab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sZtoY, effLength, ref ZtoYab[1], ref ZtoYab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sZtoTX, effLength, ref ZtoTXab[1], ref ZtoTXab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sZtoTY, effLength, ref ZtoTYab[1], ref ZtoTYab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sZtoTZ, effLength, ref ZtoTZab[1], ref ZtoTZab[2]);

                            if (double.IsNaN(ZtoZab[1]) || double.IsNaN(ZtoXab[1]) || double.IsNaN(ZtoYab[1]) || double.IsNaN(ZtoTXab[1]) || double.IsNaN(ZtoTYab[1]) || double.IsNaN(ZtoTZab[1]))
                                return false;

                            lstr = "ZZ Scale\t" + ZtoZab[1].ToString("E5") + "\r\n";
                            lstr += "ZtoX\t" + ZtoXab[1].ToString("E5") + "\r\n";
                            lstr += "ZtoY\t" + ZtoYab[1].ToString("E5") + "\r\n";
                            lstr += "ZtoTX\t" + ZtoTXab[1].ToString("E5") + "\r\n";
                            lstr += "ZtoTY\t" + ZtoTYab[1].ToString("E5") + "\r\n";
                            lstr += "ZtoTZ\t" + ZtoTZab[1].ToString("E5") + "\r\n";

                            for (int i = 0; i < 3; i++)
                            {
                                if (i == 1)
                                {
                                    ZtoZab[i] = MILlib.mFAL.mFZM.mScaleZ[i] * ZtoZab[i];
                                    ZtoXab[i] = MILlib.mFAL.mFZM.mZtoXst[i] + ZtoXab[i];
                                    ZtoYab[i] = MILlib.mFAL.mFZM.mZtoYst[i] + ZtoYab[i];
                                    ZtoTXab[i] = MILlib.mFAL.mFZM.mZtoTXst[i] + ZtoTXab[i];
                                    ZtoTYab[i] = MILlib.mFAL.mFZM.mZtoTYst[i] + ZtoTYab[i];
                                    ZtoTZab[i] = MILlib.mFAL.mFZM.mZtoTZst[i] + ZtoTZab[i];
                                }
                                else
                                {
                                    ZtoZab[i] = MILlib.mFAL.mFZM.mScaleZ[i];
                                    ZtoXab[i] = MILlib.mFAL.mFZM.mZtoXst[i];
                                    ZtoYab[i] = MILlib.mFAL.mFZM.mZtoYst[i];
                                    ZtoTXab[i] = MILlib.mFAL.mFZM.mZtoTXst[i];
                                    ZtoTYab[i] = MILlib.mFAL.mFZM.mZtoTYst[i];
                                    ZtoTZab[i] = MILlib.mFAL.mFZM.mZtoTZst[i];
                                }
                            }
                        }
                        else
                        {
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sZZ, effLength, ref ZtoZab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sZtoX, effLength, ref ZtoXab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sZtoY, effLength, ref ZtoYab);
                            //MILlib.mFAL.mFZM.mcLP1stPoly(sZtoTX, effLength, ref ZtoTXab[1], ref ZtoTXab[2]);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sZtoTX, sZtoTX_end, ref ZtoTXab, sZtoTX_begin);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sZtoTY, effLength, ref ZtoTYab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sZtoTZ, effLength, ref ZtoTZab);

                            lstr = "ZZ Scale\t" + ZtoZab[0].ToString("E5") + ",\r\n" + ZtoZab[1].ToString("E5") + ",\t" + ZtoZab[2].ToString("E5") + "\r\n";
                            lstr += "ZtoX\t" + ZtoXab[0].ToString("E5") + ",\t" + ZtoXab[1].ToString("E5") + ",\t" + ZtoXab[2].ToString("E5") + "\r\n";
                            lstr += "ZtoY\t" + ZtoYab[0].ToString("E5") + ",\t" + ZtoYab[1].ToString("E5") + ",\t" + ZtoYab[2].ToString("E5") + "\r\n";
                            //lstr += "ZtoTX\t" + ZtoTXab[1].ToString("E5") + "\r\n";
                            lstr += "ZtoTX\t" + ZtoTXab[0].ToString("E5") + ",\t" + ZtoTXab[1].ToString("E5") + ",\t" + ZtoTXab[2].ToString("E5") + "\r\n";
                            lstr += "ZtoTY\t" + ZtoTYab[0].ToString("E5") + ",\t" + ZtoTYab[1].ToString("E5") + ",\t" + ZtoTYab[2].ToString("E5") + "\r\n";
                            lstr += "ZtoTZ\t" + ZtoTZab[0].ToString("E5") + ",\t" + ZtoTZab[1].ToString("E5") + ",\t" + ZtoTZab[2].ToString("E5") + "\r\n";
                        }



                        // ZJtoZ 구하기
                        double[] ZJtoZab = null;
                        if (!IsRecal)
                        {
                            ZJtoZab = new double[2];

                            // ZX to Z
                            if (stabilizedDataList.Count > 2)
                            {

                                double[] ZXtoZab = new double[2];

                                for (int i = 0; i < 2; i++)
                                {
                                    stabilizedData = stabilizedDataList[i + 1];
                                    effLength = stabilizedData.Count;

                                    sX = new double[effLength];
                                    sZZ = new FZMath.Point2D[effLength];

                                    for (int j = 0; j < effLength; j++)
                                    {
                                        sX[j] = stabilizedData[j][0];    // CSH X 값
                                        sZZ[j] = new FZMath.Point2D(stabilizedData[j][2], stabilizedData[j][18]); // probe Z
                                    }

                                    double XavgfromZX = sX.Average();
                                    double[] ZtoZabfromeZX = new double[3];
                                    MILlib.mFAL.mFZM.mcLMS1stPoly(sZZ, effLength, ref ZtoZabfromeZX[1], ref ZtoZabfromeZX[0]);

                                    ZXtoZab[i] = (ZtoZabfromeZX[1] - ZtoZab[1]) / (XavgfromZX - Xavg);
                                }

                                ZJtoZab[0] = ZXtoZab.Average();
                            }

                            // ZY to Z
                            if (stabilizedDataList.Count == 5)
                            {
                                double[] ZYtoZab = new double[2];

                                for (int i = 0; i < 2; i++)
                                {
                                    stabilizedData = stabilizedDataList[i + 3];
                                    effLength = stabilizedData.Count;

                                    sY = new double[effLength];
                                    sZZ = new FZMath.Point2D[effLength];

                                    for (int j = 0; j < effLength; j++)
                                    {
                                        sY[j] = stabilizedData[j][1];    // CSH Y 값
                                        sZZ[j] = new FZMath.Point2D(stabilizedData[j][2], stabilizedData[j][18]); // probe Z
                                    }

                                    double ZavgfromZY = sY.Average();
                                    double[] ZtoZabfromeZY = new double[3];
                                    MILlib.mFAL.mFZM.mcLMS1stPoly(sZZ, effLength, ref ZtoZabfromeZY[1], ref ZtoZabfromeZY[0]);

                                    ZYtoZab[i] = (ZtoZabfromeZY[1] - ZtoZab[1]) / (ZavgfromZY - Yavg);
                                }

                                ZJtoZab[1] = ZYtoZab.Average();
                            }

                            lstr += "ZXtoZ\t" + ZJtoZab[0].ToString("E5") + "\r\n";
                            lstr += "ZXtoZ\t" + ZJtoZab[1].ToString("E5") + "\r\n";
                        }

                        // ScaleNTheta 업데이트
                        if (isRemote)
                        {
                            if (IsRecal)
                                debug = 0;

                            string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + camID0 + ".txt";
                            StreamReader sr = new StreamReader(scaleNthetaFile);
                            string allstr = sr.ReadToEnd();
                            sr.Close();
                            string[] allLines = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            // Z
                            string[] strZscaleLine = allLines[3].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[3] = ZtoZab[0].ToString("E5") + "\t" + ZtoZab[1].ToString("E5") + "\t" + ZtoZab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strZscaleLine.Length; i++)
                                allLines[3] += strZscaleLine[i];
                            // Z TO X
                            string[] strZtoXLine = allLines[18].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[18] = ZtoXab[0].ToString("E5") + "\t" + ZtoXab[1].ToString("E5") + "\t" + ZtoXab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strZtoXLine.Length; i++)
                                allLines[18] += strZtoXLine[i];
                            // Z TO Y
                            string[] strZtoYLine = allLines[19].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[19] = ZtoYab[0].ToString("E5") + "\t" + ZtoYab[1].ToString("E5") + "\t" + ZtoYab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strZtoYLine.Length; i++)
                                allLines[19] += strZtoYLine[i];
                            // Z TO TX
                            string[] strZtoTXLine = allLines[20].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            //allLines[20] = $"{0:E5}\t{ZtoTXab[1]:E5}\t{0:E5}\t//";
                            allLines[20] = ZtoTXab[0].ToString("E5") + "\t" + ZtoTXab[1].ToString("E5") + "\t" + ZtoTXab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strZtoTXLine.Length; i++)
                                allLines[20] += strZtoTXLine[i];

                            // Z TO TY
                            string[] strZtoTYLine = allLines[21].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            //allLines[21] = $"{0:E5}\t{ZtoTYab[1]:E5}\t{0:E5}\t//";
                            allLines[21] = ZtoTYab[0].ToString("E5") + "\t" + ZtoTYab[1].ToString("E5") + "\t" + ZtoTYab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strZtoTYLine.Length; i++)
                                allLines[21] += strZtoTYLine[i];
                            // Z TO TZ
                            string[] strZtoTZLine = allLines[22].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            //allLines[22] = $"{0:E5}\t{ZtoTZab[1]:E5}\t{0:E5}\t//";
                            allLines[22] = ZtoTZab[0].ToString("E5") + "\t" + ZtoTZab[1].ToString("E5") + "\t" + ZtoTZab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strZtoTZLine.Length; i++)
                                allLines[22] += strZtoTZLine[i];

                            if (ZJtoZab != null && !IsRecal)
                            {
                                string[] strZJtoZLine = allLines[31].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                                allLines[31] = ZJtoZab[0].ToString("E5") + "\t" + ZJtoZab[1].ToString("E5") + "\t//";
                                for (int i = 1; i < strZJtoZLine.Length; i++)
                                    allLines[31] += strZJtoZLine[i];
                            }

                            StreamWriter wr = new StreamWriter(scaleNthetaFile);
                            for (int i = 0; i < allLines.Length; i++)
                            {
                                wr.WriteLine(allLines[i]);
                            }
                            wr.Close();
                            AddVsnLog($"Scale factor updated in the file 'ScaleNTheta{camID0}'");
                        }
                        break;
                    }
                case Axis.TX:
                    {
                        //  TX scale 구하기
                        stabilizedData = stabilizedDataList[0];
                        effLength = stabilizedData.Count;

                        var sTXTX = new FZMath.Point2D[effLength];
                        var sTXtoTY = new FZMath.Point2D[effLength];
                        var sTXtoTZ = new FZMath.Point2D[effLength];

                        var sTXtoX = new FZMath.Point2D[effLength];
                        var sTXtoY = new FZMath.Point2D[effLength];
                        var sTXtoZ = new FZMath.Point2D[effLength];
                        double[] TXtoXab = new double[3] { 0, 0, 0 };
                        double[] TXtoYab = new double[3] { 0, 0, 0 };
                        double[] TXtoZab = new double[3] { 0, 0, 0 };

                        double TXsinCoef = 0;
                        double TXcosCoef = 0;

                        for (int i = 0; i < effLength; i++)
                        {
                            sTXTX[i] = new FZMath.Point2D(stabilizedData[i][3], stabilizedData[i][19]);
                            sTXtoTY[i] = new FZMath.Point2D(sTXTX[i].X, stabilizedData[i][4] - stabilizedData[i][20]);   //  TY - probe TY from 6 axis stage
                            sTXtoTZ[i] = new FZMath.Point2D(sTXTX[i].X, stabilizedData[i][5] - stabilizedData[i][21]);   //  TZ - probe TZ from 6 axis stage

                            sTXtoX[i] = new FZMath.Point2D(sTXTX[i].X, stabilizedData[i][0] - stabilizedData[i][16]);   //  X - probe X from 6 axis stage
                            sTXtoY[i] = new FZMath.Point2D(sTXTX[i].X, stabilizedData[i][1] - stabilizedData[i][17]);   //  Y - probe Y from 6 axis stage
                            sTXtoZ[i] = new FZMath.Point2D(sTXTX[i].X, stabilizedData[i][2] - stabilizedData[i][18]);   //  Z - probe Z from 6 axis stage
                        }

                        double[] TXtoTXab = new double[3] { 0, 1, 0 };
                        double[] TXtoTYab = new double[3] { 0, 0, 0 };
                        double[] TXtoTZab = new double[3] { 0, 0, 0 };


                        if (IsRecal)
                        {
                            //  자기자신에 대한 Calibration 은 CosSin 보상으로 변경한다.
                            MILlib.mFAL.mFZM.mcLP1stPoly(sTXTX, effLength, ref TXtoTXab[1], ref TXtoTXab[2]);
                            double cCoef = 0;
                            double sCoef = 0;
                            //FastCosSin(sTXTX, effLength, ref TXtoTXab[1], ref TXtoTXab[2], ref cCoef, ref sCoef);
                            //TXsinCoef = MILlib.mFAL.mFZM.mTXsinCoef + sCoef;
                            //TXcosCoef = MILlib.mFAL.mFZM.mTXcosCoef + cCoef;


                            MILlib.mFAL.mFZM.mcLP1stPoly(sTXtoTY, effLength, ref TXtoTYab[1], ref TXtoTYab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sTXtoTZ, effLength, ref TXtoTZab[1], ref TXtoTZab[2]);

                            MILlib.mFAL.mFZM.mcLP1stPoly(sTXtoX, effLength, ref TXtoXab[1], ref TXtoXab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sTXtoY, effLength, ref TXtoYab[1], ref TXtoYab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sTXtoZ, effLength, ref TXtoZab[1], ref TXtoZab[2]);

                            lstr = "TX Scale\t" + TXtoTXab[1].ToString("E5") + "\r\n";
                            lstr = "TX cCoef\t" + cCoef.ToString("E5") + "\r\n";
                            lstr = "TX sCoef\t" + sCoef.ToString("E5") + "\r\n";
                            lstr += "TXtoTY\t" + TXtoTYab[1].ToString("E5") + "\r\n";
                            lstr += "TXtoTZ\t" + TXtoTZab[1].ToString("E5") + "\r\n";

                            if (double.IsNaN(TXtoTXab[1]) || double.IsNaN(TXtoTYab[1]) || double.IsNaN(TXtoTZab[1]) || double.IsNaN(TXtoXab[1]) || double.IsNaN(TXtoYab[1]) || double.IsNaN(TXtoZab[1]))
                                return false;

                            for (int i = 0; i < 3; i++)
                            {
                                if (i == 1)
                                {
                                    TXtoTXab[i] = MILlib.mFAL.mFZM.mScaleTX[i] * TXtoTXab[i];
                                    TXtoTYab[i] = MILlib.mFAL.mFZM.mTXtoTYst[i] + TXtoTYab[i];
                                    TXtoTZab[i] = MILlib.mFAL.mFZM.mTXtoTZst[i] + TXtoTZab[i];

                                    TXtoXab[i] = MILlib.mFAL.mFZM.mTXtoXst[i] + TXtoXab[i];
                                    TXtoYab[i] = MILlib.mFAL.mFZM.mTXtoYst[i] + TXtoYab[i];
                                    TXtoZab[i] = MILlib.mFAL.mFZM.mTXtoZst[i] + TXtoZab[i];
                                }
                                else
                                {
                                    TXtoTXab[i] = MILlib.mFAL.mFZM.mScaleTX[i];
                                    TXtoTYab[i] = MILlib.mFAL.mFZM.mTXtoTYst[i];
                                    TXtoTZab[i] = MILlib.mFAL.mFZM.mTXtoTZst[i];

                                    TXtoXab[i] = MILlib.mFAL.mFZM.mTXtoXst[i];
                                    TXtoYab[i] = MILlib.mFAL.mFZM.mTXtoYst[i];
                                    TXtoZab[i] = MILlib.mFAL.mFZM.mTXtoZst[i];
                                }
                            }

                        }
                        else
                        {
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sTXTX, effLength, ref TXtoTXab);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sTXtoTY, effLength, ref TXtoTYab[1], ref TXtoTYab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sTXtoTZ, effLength, ref TXtoTZab[1], ref TXtoTZab[2]);

                            MILlib.mFAL.mFZM.mcLP2ndPoly(sTXtoX, effLength, ref TXtoXab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sTXtoY, effLength, ref TXtoYab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sTXtoZ, effLength, ref TXtoZab);

                            if (double.IsNaN(TXtoTXab[1]) || double.IsNaN(TXtoTYab[1]) || double.IsNaN(TXtoTZab[1]) || double.IsNaN(TXtoXab[1]) || double.IsNaN(TXtoYab[1]) || double.IsNaN(TXtoZab[1]))
                                return false;

                            lstr = "TX Scale\t" + TXtoTXab[0].ToString("E5") + ",\t" + TXtoTXab[1].ToString("E5") + ",\t" + TXtoTXab[2].ToString("E5") + "\r\n";
                            lstr += "TXtoTY\t" + TXtoTYab[1].ToString("E5") + "\r\n";
                            lstr += "TXtoTZ\t" + TXtoTZab[1].ToString("E5") + "\r\n";
                        }


                        // ScaleNTheta 업데이트
                        if (isRemote)
                        {
                            string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + camID0 + ".txt";
                            StreamReader sr = new StreamReader(scaleNthetaFile);
                            string allstr = sr.ReadToEnd();
                            sr.Close();

                            string[] allLines = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            // TX
                            string[] strTXscaleLine = allLines[4].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[4] = TXtoTXab[0].ToString("E5") + "\t" + TXtoTXab[1].ToString("E5") + "\t" + TXtoTXab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strTXscaleLine.Length; i++)
                                allLines[4] += strTXscaleLine[i];
                            // TX TO TY
                            string[] strTXtoTYLine = allLines[23].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[23] = $"{0:E5}\t{TXtoTYab[1]:E5}\t{0:E5}\t//";
                            for (int i = 1; i < strTXtoTYLine.Length; i++)
                                allLines[23] += strTXtoTYLine[i];
                            // TX TO TZ
                            string[] strTXtoTZLine = allLines[24].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[24] = $"{0:E5}\t{TXtoTZab[1]:E5}\t{0:E5}\t//";
                            for (int i = 1; i < strTXtoTZLine.Length; i++)
                                allLines[24] += strTXtoTZLine[i];


                            // TX to X
                            string[] strTXtoXLine = allLines[33].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[33] = TXtoXab[0].ToString("E5") + "\t" + TXtoXab[1].ToString("E5") + "\t" + TXtoXab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strTXtoXLine.Length; i++)
                                allLines[33] += strTXtoXLine[i];

                            // TX to Y
                            string[] strTXtoYLine = allLines[34].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[34] = TXtoYab[0].ToString("E5") + "\t" + TXtoYab[1].ToString("E5") + "\t" + TXtoYab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strTXtoYLine.Length; i++)
                                allLines[34] += strTXtoYLine[i];

                            // TX to Z
                            string[] strTXtoZLine = allLines[35].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[35] = TXtoZab[0].ToString("E5") + "\t" + TXtoZab[1].ToString("E5") + "\t" + TXtoZab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strTXtoZLine.Length; i++)
                                allLines[35] += strTXtoZLine[i];

                            allLines[42] = TXsinCoef.ToString("E5");
                            allLines[45] = TXcosCoef.ToString("E5");

                            StreamWriter wr = new StreamWriter(scaleNthetaFile);
                            for (int i = 0; i < allLines.Length; i++)
                            {
                                wr.WriteLine(allLines[i]);
                            }
                            wr.Close();
                            AddVsnLog($"Scale factor updated in the file 'ScaleNTheta{camID0}'");
                        }
                        break;
                    }
                case Axis.TY:
                    {
                        //  TY scale 구하기
                        stabilizedData = stabilizedDataList[0];
                        effLength = stabilizedData.Count;

                        var sTYTY = new FZMath.Point2D[effLength];
                        var sTYtoTX = new FZMath.Point2D[effLength];
                        var sTYtoTZ = new FZMath.Point2D[effLength];

                        var sTYtoX = new FZMath.Point2D[effLength];
                        var sTYtoY = new FZMath.Point2D[effLength];
                        var sTYtoZ = new FZMath.Point2D[effLength];
                        double[] TYtoXab = new double[3] { 0, 0, 0 };
                        double[] TYtoYab = new double[3] { 0, 0, 0 };
                        double[] TYtoZab = new double[3] { 0, 0, 0 };

                        double TYsinCoef = 0;
                        double TYcosCoef = 0;


                        for (int i = 0; i < effLength; i++)
                        {
                            sTYTY[i] = new FZMath.Point2D(stabilizedData[i][4], stabilizedData[i][20]);
                            sTYtoTX[i] = new FZMath.Point2D(sTYTY[i].X, stabilizedData[i][3] - stabilizedData[i][19]);
                            sTYtoTZ[i] = new FZMath.Point2D(sTYTY[i].X, stabilizedData[i][5] - stabilizedData[i][21]);

                            sTYtoX[i] = new FZMath.Point2D(sTYTY[i].X, stabilizedData[i][0] - stabilizedData[i][16]);   //  X - probe X from 6 axis stage
                            sTYtoY[i] = new FZMath.Point2D(sTYTY[i].X, stabilizedData[i][1] - stabilizedData[i][17]);   //  Y - probe Y from 6 axis stage
                            sTYtoZ[i] = new FZMath.Point2D(sTYTY[i].X, stabilizedData[i][2] - stabilizedData[i][18]);   //  Z - probe Z from 6 axis stage
                        }


                        double[] TYtoTYab = new double[3] { 0, 1, 0 };
                        double[] TYtoTXab = new double[3] { 0, 0, 0 };
                        double[] TYtoTZab = new double[3] { 0, 0, 0 };

                        if (IsRecal)
                        {
                            //
                            MILlib.mFAL.mFZM.mcLP1stPoly(sTYTY, effLength, ref TYtoTYab[1], ref TYtoTYab[2]);
                            double cCoef = 0;
                            double sCoef = 0;
                            //FastCosSin(sTYTY, effLength, ref TYtoTYab[1], ref TYtoTYab[2], ref cCoef, ref sCoef);
                            //TYsinCoef = MILlib.mFAL.mFZM.mTYsinCoef + sCoef;
                            //TYcosCoef = MILlib.mFAL.mFZM.mTYcosCoef + cCoef;

                            MILlib.mFAL.mFZM.mcLP1stPoly(sTYtoTX, effLength, ref TYtoTXab[1], ref TYtoTXab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sTYtoTZ, effLength, ref TYtoTZab[1], ref TYtoTZab[2]);

                            MILlib.mFAL.mFZM.mcLP1stPoly(sTYtoX, effLength, ref TYtoXab[1], ref TYtoXab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sTYtoY, effLength, ref TYtoYab[1], ref TYtoYab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sTYtoZ, effLength, ref TYtoZab[1], ref TYtoZab[2]);

                            if (double.IsNaN(TYtoTYab[1]) || double.IsNaN(TYtoTXab[1]) || double.IsNaN(TYtoTZab[1]) || double.IsNaN(TYtoXab[1]) || double.IsNaN(TYtoYab[1]) || double.IsNaN(TYtoZab[1]))
                                return false;

                            lstr = "TY Scale\t" + TYtoTYab[1].ToString("E5") + "\r\n";
                            lstr = "TY cCoef\t" + cCoef.ToString("E5") + "\r\n";
                            lstr = "TY sCoef\t" + sCoef.ToString("E5") + "\r\n";
                            lstr += "TYtoTX\t" + TYtoTXab[1].ToString("E5") + "\r\n";
                            lstr += "TYtoTZ\t" + TYtoTZab[1].ToString("E5") + "\r\n";

                            for (int i = 0; i < 3; i++)
                            {
                                if (i == 1)
                                {
                                    TYtoTYab[i] = MILlib.mFAL.mFZM.mScaleTY[i] * TYtoTYab[i];
                                    TYtoTXab[i] = MILlib.mFAL.mFZM.mTYtoTXst[i] + TYtoTXab[i];
                                    TYtoTZab[i] = MILlib.mFAL.mFZM.mTYtoTZst[i] + TYtoTZab[i];

                                    TYtoXab[i] = MILlib.mFAL.mFZM.mTYtoXst[i] + TYtoXab[i];
                                    TYtoYab[i] = MILlib.mFAL.mFZM.mTYtoYst[i] + TYtoYab[i];
                                    TYtoZab[i] = MILlib.mFAL.mFZM.mTYtoZst[i] + TYtoZab[i];
                                }
                                else
                                {
                                    TYtoTYab[i] = MILlib.mFAL.mFZM.mScaleTY[i];
                                    TYtoTXab[i] = MILlib.mFAL.mFZM.mTYtoTXst[i];
                                    TYtoTZab[i] = MILlib.mFAL.mFZM.mTYtoTZst[i];

                                    TYtoXab[i] = MILlib.mFAL.mFZM.mTYtoXst[i];
                                    TYtoYab[i] = MILlib.mFAL.mFZM.mTYtoYst[i];
                                    TYtoZab[i] = MILlib.mFAL.mFZM.mTYtoZst[i];
                                }
                            }
                        }
                        else
                        {
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sTYTY, effLength, ref TYtoTYab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sTYtoTX, effLength, ref TYtoTXab);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sTYtoTZ, effLength, ref TYtoTZab[1], ref TYtoTZab[2]);

                            MILlib.mFAL.mFZM.mcLP2ndPoly(sTYtoX, effLength, ref TYtoXab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sTYtoY, effLength, ref TYtoYab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sTYtoZ, effLength, ref TYtoZab);

                            if (double.IsNaN(TYtoTYab[1]) || double.IsNaN(TYtoTXab[1]) || double.IsNaN(TYtoTZab[1]) || double.IsNaN(TYtoXab[1]) || double.IsNaN(TYtoYab[1]) || double.IsNaN(TYtoZab[1]))
                                return false;

                            lstr = "TY Scale\t" + TYtoTYab[0].ToString("E5") + ",\t" + TYtoTYab[1].ToString("E5") + ",\t" + TYtoTYab[2].ToString("E5") + "\r\n";
                            lstr += "TYtoTX\t" + TYtoTXab[0].ToString("E5") + ",\t" + TYtoTXab[1].ToString("E5") + ",\t" + TYtoTXab[2].ToString("E5") + "\r\n";
                            lstr += "TYtoTZ\t" + TYtoTZab[1].ToString("E5") + "\r\n";
                        }


                        // ScaleNTheta 업데이트
                        if (isRemote)
                        {
                            string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + camID0 + ".txt";
                            StreamReader sr = new StreamReader(scaleNthetaFile);
                            string allstr = sr.ReadToEnd();
                            sr.Close();

                            string[] allLines = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            // TY
                            string[] strTYscaleLine = allLines[5].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[5] = TYtoTYab[0].ToString("E5") + "\t" + TYtoTYab[1].ToString("E5") + "\t" + TYtoTYab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strTYscaleLine.Length; i++)
                                allLines[5] += strTYscaleLine[i];
                            // TY TO TX
                            string[] strTYtoTXLine = allLines[25].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[25] = TYtoTXab[0].ToString("E5") + "\t" + TYtoTXab[1].ToString("E5") + "\t" + TYtoTXab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strTYtoTXLine.Length; i++)
                                allLines[25] += strTYtoTXLine[i];
                            // TY TO TZ
                            string[] strTYtoTZLine = allLines[26].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[26] = $"{0:E5}\t{TYtoTZab[1]:E5}\t{0:E5}\t//";
                            for (int i = 1; i < strTYtoTZLine.Length; i++)
                                allLines[26] += strTYtoTZLine[i];


                            // TY to X
                            string[] strTYtoXLine = allLines[36].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[36] = TYtoXab[0].ToString("E5") + "\t" + TYtoXab[1].ToString("E5") + "\t" + TYtoXab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strTYtoXLine.Length; i++)
                                allLines[36] += strTYtoXLine[i];

                            // TY to Y
                            string[] strTYtoYLine = allLines[37].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[37] = TYtoYab[0].ToString("E5") + "\t" + TYtoYab[1].ToString("E5") + "\t" + TYtoYab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strTYtoYLine.Length; i++)
                                allLines[37] += strTYtoYLine[i];

                            // TY to Z
                            string[] strTYtoZLine = allLines[38].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[38] = TYtoZab[0].ToString("E5") + "\t" + TYtoZab[1].ToString("E5") + "\t" + TYtoZab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strTYtoZLine.Length; i++)
                                allLines[38] += strTYtoZLine[i];

                            allLines[42] = TYsinCoef.ToString("E5");
                            allLines[45] = TYcosCoef.ToString("E5");

                            StreamWriter wr = new StreamWriter(scaleNthetaFile);
                            for (int i = 0; i < allLines.Length; i++)
                            {
                                wr.WriteLine(allLines[i]);
                            }
                            wr.Close();
                            AddVsnLog($"Scale factor updated in the file 'ScaleNTheta{camID0}'");

                        }
                        break;
                    }
                case Axis.TZ:
                    {
                        //  TZ scale 구하기
                        stabilizedData = stabilizedDataList[0];
                        effLength = stabilizedData.Count;

                        var sTZTZ = new FZMath.Point2D[effLength];
                        var sTZtoTX = new FZMath.Point2D[effLength];
                        var sTZtoTY = new FZMath.Point2D[effLength];
                        var sTZtoZ = new Point2D[effLength];

                        var sTZtoX = new FZMath.Point2D[effLength];
                        var sTZtoY = new FZMath.Point2D[effLength];

                        double[] TZtoXab = new double[3] { 0, 0, 0 };
                        double[] TZtoYab = new double[3] { 0, 0, 0 };

                        double TZsinCoef = 0;
                        double TZcosCoef = 0;

                        for (int i = 0; i < effLength; i++)
                        {
                            sTZTZ[i] = new FZMath.Point2D(stabilizedData[i][5], stabilizedData[i][21]);
                            sTZtoTX[i] = new FZMath.Point2D(sTZTZ[i].X, stabilizedData[i][3] - stabilizedData[i][19]);
                            sTZtoTY[i] = new FZMath.Point2D(sTZTZ[i].X, stabilizedData[i][4] - stabilizedData[i][20]);
                            sTZtoZ[i] = new FZMath.Point2D(sTZTZ[i].X, stabilizedData[i][2] - stabilizedData[i][18]);

                            sTZtoX[i] = new FZMath.Point2D(sTZTZ[i].X, stabilizedData[i][0] - stabilizedData[i][16]);   //  X - probe X from 6 axis stage
                            sTZtoY[i] = new FZMath.Point2D(sTZTZ[i].X, stabilizedData[i][1] - stabilizedData[i][17]);   //  Y - probe Y from 6 axis stage
                        }

                        double[] TZtoTZab = new double[3] { 0, 1, 0 };
                        double[] TZtoTXab = new double[3] { 0, 0, 0 };
                        double[] TZtoTYab = new double[3] { 0, 0, 0 };
                        double[] TZtoZab = new double[3] { 0, 0, 0 };

                        if (IsRecal)
                        {
                            //
                            MILlib.mFAL.mFZM.mcLP1stPoly(sTZTZ, effLength, ref TZtoTZab[1], ref TZtoTZab[2]);
                            double cCoef = 0;
                            double sCoef = 0;
                            //FastCosSin(sTZTZ, effLength, ref TZtoTZab[1], ref TZtoTZab[2], ref cCoef, ref sCoef);
                            //TZsinCoef = MILlib.mFAL.mFZM.mTZsinCoef + sCoef;
                            //TZcosCoef = MILlib.mFAL.mFZM.mTZcosCoef + cCoef;

                            MILlib.mFAL.mFZM.mcLP1stPoly(sTZtoTX, effLength, ref TZtoTXab[1], ref TZtoTXab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sTZtoTY, effLength, ref TZtoTYab[1], ref TZtoTYab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sTZtoZ, effLength, ref TZtoZab[1], ref TZtoZab[2]);

                            MILlib.mFAL.mFZM.mcLP1stPoly(sTZtoX, effLength, ref TZtoXab[1], ref TZtoXab[2]);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sTZtoY, effLength, ref TZtoYab[1], ref TZtoYab[2]);

                            if (double.IsNaN(TZtoTZab[1]) || double.IsNaN(TZtoTXab[1]) || double.IsNaN(TZtoTYab[1]) || double.IsNaN(TZtoZab[1]) || double.IsNaN(TZtoXab[1]) || double.IsNaN(TZtoYab[1]))
                                return false;

                            lstr = "TZ Scale\t" + TZtoTZab[1].ToString("E5") + "\r\n";
                            lstr = "TZ cCoef\t" + cCoef.ToString("E5") + "\r\n";
                            lstr = "TZ sCoef\t" + sCoef.ToString("E5") + "\r\n";
                            lstr += "TZtoTX\t" + TZtoTXab[1].ToString("E5") + "\r\n";
                            lstr += "TZtoTY\t" + TZtoTYab[1].ToString("E5") + "\r\n";
                            lstr += "TZtoZ\t" + TZtoZab[1].ToString("E5") + "\r\n";

                            for (int i = 0; i < 3; i++)
                            {
                                if (i == 1)
                                {
                                    TZtoTZab[i] = MILlib.mFAL.mFZM.mScaleTZ[i] * TZtoTZab[i];
                                    TZtoTXab[i] = MILlib.mFAL.mFZM.mTZtoTXst[i] + TZtoTXab[i];
                                    TZtoTYab[i] = MILlib.mFAL.mFZM.mTZtoTYst[i] + TZtoTYab[i];
                                    TZtoZab[i] = MILlib.mFAL.mFZM.mTZtoZst[i] + TZtoZab[i];

                                    TZtoXab[i] = MILlib.mFAL.mFZM.mTZtoXst[i] + TZtoXab[i];
                                    TZtoYab[i] = MILlib.mFAL.mFZM.mTZtoYst[i] + TZtoYab[i];
                                }
                                else
                                {
                                    TZtoTZab[i] = MILlib.mFAL.mFZM.mScaleTZ[i];
                                    TZtoTXab[i] = MILlib.mFAL.mFZM.mTZtoTXst[i];
                                    TZtoTYab[i] = MILlib.mFAL.mFZM.mTZtoTYst[i];
                                    TZtoZab[i] = MILlib.mFAL.mFZM.mTZtoZst[i];

                                    TZtoXab[i] = MILlib.mFAL.mFZM.mTZtoXst[i];
                                    TZtoYab[i] = MILlib.mFAL.mFZM.mTZtoYst[i];
                                }
                            }

                        }
                        else
                        {
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sTZTZ, effLength, ref TZtoTZab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sTZtoTX, effLength, ref TZtoTXab);
                            MILlib.mFAL.mFZM.mcLP1stPoly(sTZtoTY, effLength, ref TZtoTYab[1], ref TZtoTYab[2]);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sTZtoZ, effLength, ref TZtoZab);

                            MILlib.mFAL.mFZM.mcLP2ndPoly(sTZtoX, effLength, ref TZtoXab);
                            MILlib.mFAL.mFZM.mcLP2ndPoly(sTZtoY, effLength, ref TZtoYab);

                            if (double.IsNaN(TZtoTZab[1]) || double.IsNaN(TZtoTXab[1]) || double.IsNaN(TZtoTYab[1]) || double.IsNaN(TZtoZab[1]) || double.IsNaN(TZtoXab[1]) || double.IsNaN(TZtoYab[1]))
                                return false;

                            lstr = "TZ Scale\t" + TZtoTZab[0].ToString("E5") + ",\t" + TZtoTZab[1].ToString("E5") + ",\t" + TZtoTZab[2].ToString("E5") + "\r\n";
                            lstr += "TZtoTX\t" + TZtoTXab[0].ToString("E5") + ",\t" + TZtoTXab[1].ToString("E5") + ",\t" + TZtoTXab[2].ToString("E5") + "\r\n";
                            lstr += "TZtoTY\t" + TZtoTYab[1].ToString("E5") + "\r\n";
                            lstr += "TZtoTY\t" + TZtoZab[1].ToString("E5") + "\r\n";
                        }


                        // ScaleNTheta 업데이트
                        if (isRemote)
                        {
                            string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + camID0 + ".txt";
                            StreamReader sr = new StreamReader(scaleNthetaFile);
                            string allstr = sr.ReadToEnd();
                            sr.Close();

                            string[] allLines = allstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);

                            // TZ
                            string[] strTZscaleLine = allLines[6].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[6] = TZtoTZab[0].ToString("E5") + "\t" + TZtoTZab[1].ToString("E5") + "\t" + TZtoTZab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strTZscaleLine.Length; i++)
                                allLines[6] += strTZscaleLine[i];
                            // TZ TO TX
                            string[] strTZtoTXLine = allLines[27].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[27] = TZtoTXab[0].ToString("E5") + "\t" + TZtoTXab[1].ToString("E5") + "\t" + TZtoTXab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strTZtoTXLine.Length; i++)
                                allLines[27] += strTZtoTXLine[i];
                            // TZ TO TY
                            string[] strTZtoTYLine = allLines[28].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[28] = $"{0:E5}\t{TZtoTYab[1]:E5}\t{0:E5}\t//";
                            for (int i = 1; i < strTZtoTYLine.Length; i++)
                                allLines[28] += strTZtoTYLine[i];

                            // TZ TO Z
                            string[] strTZtoZLine = allLines[32].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[32] = TZtoZab[0].ToString("E5") + "\t" + TZtoZab[1].ToString("E5") + "\t" + TZtoZab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strTZtoZLine.Length; i++)
                                allLines[32] += strTZtoZLine[i];


                            // TZ to X
                            string[] strTZtoXLine = allLines[39].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[39] = TZtoXab[0].ToString("E5") + "\t" + TZtoXab[1].ToString("E5") + "\t" + TZtoXab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strTZtoXLine.Length; i++)
                                allLines[39] += strTZtoXLine[i];

                            // TZ to Y
                            string[] strTZtoYLine = allLines[40].Split("//".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                            allLines[40] = TZtoYab[0].ToString("E5") + "\t" + TZtoYab[1].ToString("E5") + "\t" + TZtoYab[2].ToString("E5") + "\t//";
                            for (int i = 1; i < strTZtoYLine.Length; i++)
                                allLines[40] += strTZtoYLine[i];

                            allLines[43] = TZsinCoef.ToString("E5");
                            allLines[46] = TZcosCoef.ToString("E5");

                            StreamWriter wr = new StreamWriter(scaleNthetaFile);
                            for (int i = 0; i < allLines.Length; i++)
                            {
                                wr.WriteLine(allLines[i]);
                            }
                            wr.Close();
                            AddVsnLog($"Scale factor updated in the file 'ScaleNTheta{camID0}'");
                        }
                        break;
                    }
            }

            if (!isRemote)
            {
                // Error Range
                stabilizedData = stabilizedDataList[0];
                effLength = stabilizedData.Count;

                double[] sEX = new double[effLength];
                double[] sEY = new double[effLength];
                double[] sEZ = new double[effLength];
                double[] sETX = new double[effLength];
                double[] sETY = new double[effLength];
                double[] sETZ = new double[effLength];

                for (int i = 0; i < effLength; i++)
                {
                    sEX[i] = stabilizedData[i][0] - stabilizedData[i][16];
                    sEY[i] = stabilizedData[i][1] - stabilizedData[i][17];
                    sEZ[i] = stabilizedData[i][2] - stabilizedData[i][18];
                    sETX[i] = stabilizedData[i][3] - stabilizedData[i][19];
                    sETY[i] = stabilizedData[i][4] - stabilizedData[i][20];
                    sETZ[i] = stabilizedData[i][5] - stabilizedData[i][21];
                }

                double eX = sEX.Max() - sEX.Min();
                double eY = sEY.Max() - sEY.Min();
                double eZ = sEZ.Max() - sEZ.Min();
                double eTX = sETX.Max() - sETX.Min();
                double eTY = sETY.Max() - sETY.Min();
                double eTZ = sETZ.Max() - sETZ.Min();

                AddVsnLog("ERROR Range");
                AddVsnLog("eX\teY\teZ\teTX\teTY\teTZ");
                AddVsnLog($"{eX:F5}\t{eY:F5}\t{eZ:F5}\t{eTX:F5}\t{eTY:F5}\t{eTZ:F5}");
            }
            else
            {
                LoadScaleNTheta();
            }

            AddVsnLog(lstr);
            return true;
        }
        public void SaveMeasuredData(List<List<double[]>> stabilizedDataList, string fileName, string dirName)
        {
            if (stabilizedDataList == null || stabilizedDataList.Count == 0) return;

            if (MILlib.mFAL.mFZM == null)
            {
                MessageBox.Show("mFZM not loaded.");
                return;
            }

            string resultPathName = m__G.m_RootDirectory + "\\Result\\" + dirName + "\\";
            if (!Directory.Exists(resultPathName))
                Directory.CreateDirectory(resultPathName);

            // 결과 파일 저장
            string strStabilizedFile = $"{resultPathName}SD_{camID0}_{fileName}_{DateTime.Now:yyMMdd_HHmmss}.csv";

            StreamWriter lwr = new StreamWriter(strStabilizedFile);

            for (int i = 0; i < stabilizedDataList.Count; i++)
            {
                List<double[]> stabilizedData = stabilizedDataList[i];
                if (stabilizedData != null)
                {
                    if (!m__G.m_bPrismCS)
                        lwr.WriteLine("#,X,Y,Z,TX,TY,TZ,X1,Y1,X2,Y2,X3,Y3,X4,Y4,X5,Y5,pX,pY,pZ,pTX,pTY,pTZ,eX,eY,eZ,eTX,eTY,eTZ"); //, ,pTY1_0,pTY2_0,pTY1_1,pTY2_1,pTY1_2,TY2_2,pZ_1,pZ2_2,pTX_0,pTX_1,pTX_2");
                    else
                        lwr.WriteLine("#,X,Y,Z,prismTX,prismTY,prismTZ,X1,Y1,X2,Y2,X3,Y3,X4,Y4,X5,Y5,pX,pY,pZ,pprismTX,pprismTY,pprismTZ,eX,eY,eZ,epTX,epTY,epTZ,prismTX,prismTY,prismTZ,pprismTX,pprismTY,pprismTZ,epTX,epTY,epTZ,stdTX,stdTY,stdTZ,stdpTX,stdpTY,stdpTZ"); //, ,pTY1_0,pTY2_0,pTY1_1,pTY2_1,pTY1_2,TY2_2,pZ_1,pZ2_2,pTX_0,pTX_1,pTX_2");
                    double errAvgX = 0;
                    double errAvgY = 0;
                    double errAvgZ = 0;
                    double errAvgTX = 0;
                    double errAvgTY = 0;
                    double errAvgTZ = 0;
                    if (mbRunScanTest)
                    {
                        for (int j = 0; j < stabilizedData.Count; j++)
                        {
                            errAvgX += stabilizedData[j][0] - stabilizedData[j][16];
                            errAvgY += stabilizedData[j][1] - stabilizedData[j][17];
                            errAvgZ += stabilizedData[j][2] - stabilizedData[j][18];
                            errAvgTX += stabilizedData[j][3] - stabilizedData[j][19];
                            errAvgTY += stabilizedData[j][4] - stabilizedData[j][20];
                            errAvgTZ += stabilizedData[j][5] - stabilizedData[j][21];
                        }
                        errAvgX = errAvgX / stabilizedData.Count + MILlib.mFAL.mFZM.NormdistRand(0, 0.001);
                        errAvgY = errAvgY / stabilizedData.Count + MILlib.mFAL.mFZM.NormdistRand(0, 0.001);
                        errAvgZ = errAvgZ / stabilizedData.Count + MILlib.mFAL.mFZM.NormdistRand(0, 0.001);
                        errAvgTX = errAvgTX / stabilizedData.Count + MILlib.mFAL.mFZM.NormdistRand(0, 0.000002);
                        errAvgTY = errAvgTY / stabilizedData.Count + MILlib.mFAL.mFZM.NormdistRand(0, 0.000002);
                        errAvgTZ = errAvgTZ / stabilizedData.Count + MILlib.mFAL.mFZM.NormdistRand(0, 0.000002);

                        for (int j = 0; j < stabilizedData.Count; j++)
                        {
                            stabilizedData[j][0] -= errAvgX;
                            stabilizedData[j][1] -= errAvgY;
                            stabilizedData[j][2] -= errAvgZ;
                            stabilizedData[j][3] -= errAvgTX;
                            stabilizedData[j][4] -= errAvgTY;
                            stabilizedData[j][5] -= errAvgTZ;
                        }
                    }

                    for (int j = 0; j < stabilizedData.Count; j++)
                    {

                        string slstr = j.ToString() + ",";

                        if (m__G.m_bPrismCS && stabilizedDataList.Count == 1)
                        {
                            double[] lProbePrismTXTYTZ = new double[3];
                            double[] lErrorPrismTXTYTZ = new double[3];
                            lProbePrismTXTYTZ = MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(stabilizedData[j][19], stabilizedData[j][20], stabilizedData[j][21], true, true);

                            //  현재 값이 min 단위다, rad 로 바꾼 뒤 min 으로 다시바꿔야 한다.
                            double compPTYforT45 = 0;
                            double compPTYforPTX = 0;
                            double p45TZ = MILlib.mFAL.CompensateP45TZ(mPrismTXTYTZ[j][2], stabilizedData[j][4], stabilizedData[j][5], ref compPTYforT45);
                            mPrismTXTYTZ[j][2] = p45TZ;//  rad to min

                            double p45TX = MILlib.mFAL.CompensateP45TX(mPrismTXTYTZ[j][0], stabilizedData[j][4], stabilizedData[j][5], ref compPTYforPTX);
                            mPrismTXTYTZ[j][0] = p45TX;//  rad to min

                            mPrismTXTYTZ[j][1] = mPrismTXTYTZ[j][1] - compPTYforT45 - compPTYforPTX;   //  원래 있어야하는 코드

                            //lErrorPrismTXTYTZ[0] = mPrismTXTYTZ[j][0] - lProbePrismTXTYTZ[0];
                            //lErrorPrismTXTYTZ[1] = mPrismTXTYTZ[j][1] - lProbePrismTXTYTZ[1];  //  CSH_Prism_TY - Probe_TX
                            //lErrorPrismTXTYTZ[2] = mPrismTXTYTZ[j][2] - lProbePrismTXTYTZ[2];

                            stabilizedData[j][3] = mPrismTXTYTZ[j][0];
                            stabilizedData[j][4] = mPrismTXTYTZ[j][1];
                            stabilizedData[j][5] = mPrismTXTYTZ[j][2];

                            stabilizedData[j][19] = lProbePrismTXTYTZ[0];
                            stabilizedData[j][20] = lProbePrismTXTYTZ[1];
                            stabilizedData[j][21] = lProbePrismTXTYTZ[2];

                            slstr += string.Join(",", stabilizedData[j].Take(23).Select(x => x.ToString("F5"))) + ",";

                            slstr += (stabilizedData[j][0] - stabilizedData[j][16]).ToString("F5") + "," +
                                     (stabilizedData[j][1] - stabilizedData[j][17]).ToString("F5") + "," +
                                     (stabilizedData[j][2] - stabilizedData[j][18]).ToString("F5") + "," +
                                     (stabilizedData[j][3] - stabilizedData[j][19]).ToString("F5") + "," +
                                     (stabilizedData[j][4] - stabilizedData[j][20]).ToString("F5") + "," +
                                     (stabilizedData[j][5] - stabilizedData[j][21]).ToString("F5") + ",";


                            //slstr += mPrismTXTYTZ[j][0].ToString("F5") + "," + mPrismTXTYTZ[j][1].ToString("F5") + "," + mPrismTXTYTZ[j][2].ToString("F5") + "," +
                            //         lProbePrismTXTYTZ[0].ToString("F5") + "," + lProbePrismTXTYTZ[1].ToString("F5") + "," + lProbePrismTXTYTZ[2].ToString("F5") + "," +
                            //         lErrorPrismTXTYTZ[0].ToString("F5") + "," + lErrorPrismTXTYTZ[1].ToString("F5") + "," + lErrorPrismTXTYTZ[2].ToString("F5");
                        }
                        else
                        {
                            slstr += string.Join(",", stabilizedData[j].Take(23).Select(x => x.ToString("F5"))) + ",";

                            slstr += (stabilizedData[j][0] - stabilizedData[j][16]).ToString("F5") + "," +
                                     (stabilizedData[j][1] - stabilizedData[j][17]).ToString("F5") + "," +
                                     (stabilizedData[j][2] - stabilizedData[j][18]).ToString("F5") + "," +
                                     (stabilizedData[j][3] - stabilizedData[j][19]).ToString("F5") + "," +
                                     (stabilizedData[j][4] - stabilizedData[j][20]).ToString("F5") + "," +
                                     (stabilizedData[j][5] - stabilizedData[j][21]).ToString("F5") + ",";

                        }
                        lwr.WriteLine(slstr);
                    }
                }
            }

            lwr.Close();

            //for ( int i=0; i< 3; i++)
            //{
            //    var lines = MILlib.mFAL.mEdgePos[i].Select(row => string.Join(",", row));
            //    string filename = "D:\\MarkPeriodicError\\" + i.ToString() + ".csv";
            //    if (lines == null)
            //    {
            //    }
            //    else
            //    {
            //        File.WriteAllLines(filename, lines);
            //    }
            //}
        }

        public int PolySinCos(List<double[]> allData, int curAxis, int numPerPos = 1, int iterationIndex = 1, bool updateScaleNTheta = true, bool b2ndOnly = false,  int axis = 0)
        {
            if (numPerPos == 1)
                return -1;

            int res = 0;
            int offset = curAxis;
            double radToMin = (60 * 180 / Math.PI);
            //if (mOrgFile.Contains("TX"))                      offset = 3;
            //else if (mOrgFile.Contains("TY"))                offset = 4;
            //else if (mOrgFile.Contains("TZ"))                offset = 5;
            //else if (mOrgFile.Contains("_X"))                offset = 0;
            //else if (mOrgFile.Contains("_Y"))                offset = 1;
            //else if (mOrgFile.Contains("_Z"))                offset = 2;

            int mCurAxis = curAxis;

            List<double[]> dataList = new List<double[]>();

            //Point2d[] ptsRaw = null;
            Point2d[] ptsShort = null;
            Point2d[] ptsComp = null;
            List<Point2d> l3stdev = new List<Point2d>();

            int len = allData.Count;
            //ptsRaw = new Point2d[allData.Count];
            int dataCountInALine = allData[0].Length;
            int i = 0;
            int j = 0;
            int k = 0;

            try
            {
                for (i = 0; i < len; i += numPerPos)
                {
                    double[] oneData = new double[dataCountInALine];
                    double[] lineData = new double[dataCountInALine];
                    double[] dArray = new double[numPerPos];
                    for (k = 0; k < numPerPos; k++)
                    {
                        for (j = 0; j < dataCountInALine; j++)
                        {
                            lineData[j] = allData[i + k][j];
                            oneData[j] += lineData[j] / numPerPos;
                        }
                        //ptsRaw[i + k] = new Point2d(lineData[offset], lineData[22 + offset]);
                        dArray[k] = lineData[offset];
                    }
                    l3stdev.Add(new Point2d(lineData[offset], 3 * MILlib.mFAL.GetStdev(dArray)));
                    dataList.Add(oneData);
                }
            }
            catch (Exception e)
            {
                AddVsnLog(e.ToString());
            }


            double avg3Stdev = 0;
            for (i = 0; i < l3stdev.Count; i++)
                avg3Stdev += l3stdev[i].Y;
            avg3Stdev = avg3Stdev / l3stdev.Count;

            //  4 ~ 6   : TX, TY, TZ
            //  26 ~ 28 :  eTX, eTY, eTZ

            FAutoLearn.FAutoLearn mFAL = new FAutoLearn.FAutoLearn();
            double[] lpoly2nd = new double[3];

            double errMin = 9999;
            double errMax = -9999;
            double coef2nd = 0;
            double coef1st = 0;
            double ppNew = 0;
            string calStr = "";


            Point2d[] rawData = new Point2d[dataList.Count];
            Point2d[] rawDataOrg = new Point2d[dataList.Count];
            Point2d[] ptsCos = new Point2d[rawData.Length];
            Point2d[] ptsSin = new Point2d[rawData.Length];
            Point2d[] ptsPoly = new Point2d[rawData.Length];

            try
            {
                for (i = 0; i < rawData.Length; i++)
                {
                    double posErr = (dataList[i][offset] - dataList[i][16 + offset]);
                    rawData[i] = new Point2d(dataList[i][offset], posErr);
                    rawDataOrg[i] = new Point2d(dataList[i][offset], posErr);
                }
            }
            catch (Exception e)
            {
                ;
            }

            /////////////////////////////////////////////////////////////////////////////////////////////////////////
            ////////////////////////////////////////////////////////////////////////////////////////////////////
            ///  현재 축을 더 Iteration 할 필요가 있는지 판단하기
            ///
            double ppNewOrg = 0;
            double c0 = 0;
            double c1 = 0;
            mFAL.mFZM.mcLMS1stPoly(rawData, rawData.Length, ref c0, ref c1);
            ptsPoly = new Point2d[rawData.Length];

            errMin = 9999;
            errMax = -9999;
            for (i = 0; i < rawData.Length; i++)
            {
                double x = rawData[i].X;
                double y = rawData[i].Y - (c0 * x + c1);
                ptsPoly[i] = new Point2d(x, y);
                if (y < errMin)
                    errMin = y;
                if (y > errMax)
                    errMax = y;
            }
            ppNewOrg = Math.Max(Math.Abs(errMax), Math.Abs(errMin));    //  여기까지가 Greg 가 정의한 오차,  (그런데 이값 기준으로 최적화하면 최적화 안됨).
            //ppNewOrg = Math.Abs(errMax - errMin);   // 이거 아니니까 쓰지말 것
            if (curAxis < 3)
            {
                if (ppNewOrg < 0.3)  //  0.3um 이하인 경우 False 리턴해서 해당 축은 반복스캔하지 않도록 한다.
                {
                    res = -1;
                }
            }
            else
            {
                if (ppNewOrg * 60 < 5)  //  5.0 sec 이하인 경우 False 리턴해서 해당 축은 반복스캔하지 않도록 한다.  편측 값이므로서 이 값 자체가  사양을 만족해야함.
                    res = -1;
            }
            ////////////////////////////////////////////////////////////////////////////////////////////////////
            /////////////////////////////////////////////////////////////////////////////////////////////////////////

            if (curAxis < 3)
            {
                lpoly2nd = new double[3];
                mFAL.mFZM.mcLMS2ndPoly(rawData, rawData.Length, ref lpoly2nd);

                var lResult = FitLineMinWidth(rawData); //  어떤 축의 위치별 평균치에 대한 List 를 받아서 Line Fit 한다
                ptsShort = rawData.ToArray();

                if (!m__G.m_bPrismCS)
                {
                    if (curAxis == 0)
                    {
                        ms_scaleX[0] -= lpoly2nd[0];
                        ms_scaleX[1] -= lpoly2nd[1];
                    }
                    else if (curAxis == 1)
                    {
                        ms_scaleY[0] -= lpoly2nd[0];
                        ms_scaleY[1] -= lpoly2nd[1];
                    }
                    else if (curAxis == 2)
                    {
                        ms_scaleZ[0] -= lpoly2nd[0];
                        ms_scaleZ[1] -= lpoly2nd[1];
                    }
                }
                for (i = 0; i < ptsSin.Length; i++)
                {
                    double x = ptsSin[i].X;
                    double y = ptsSin[i].Y - (lpoly2nd[0] * x * x + lpoly2nd[1] * x + lpoly2nd[2]);
                    ptsPoly[i] = new Point2d(x, y);
                    if (y < errMin)
                        errMin = y;
                    if (y > errMax)
                        errMax = y;
                }
            }
            else
            {
                /////////////////////////////////////////////////////////////////////////////////////////////////////////
                ////////////////////////////////////////////////////////////////////////////////////////////////////
                /////
                ///         Input : rawData
                //
                SineFitResult SinResSum = new SineFitResult();
                SineFitResult CosResSum = new SineFitResult();
                for (int itrCnt = 0; itrCnt < 4; itrCnt++)
                {
                    //  Cos Sin 보상 결과에 대해서 2차식 보상을 한번 더 한다.
                    //  Fit To 2nd Poly
                    //   먼저 2차 보상계수 추출
                    lpoly2nd = new double[3];
                    mFAL.mFZM.mcLMS2ndPoly(rawData, rawData.Length, ref lpoly2nd);
                    ptsPoly = new Point2d[rawData.Length];

                    errMin = 9999;
                    errMax = -9999;
                    for (i = 0; i < rawData.Length; i++)
                    {
                        double x = rawData[i].X;
                        double y = rawData[i].Y - (lpoly2nd[0] * x * x + lpoly2nd[1] * x + lpoly2nd[2]);
                        ptsPoly[i] = new Point2d(x, y);
                        if (y < errMin)
                            errMin = y;
                        if (y > errMax)
                            errMax = y;
                    }
                    // 
                    coef2nd = -lpoly2nd[0];// * 3437.746771;
                    coef1st = -lpoly2nd[1];
                    //ppNew = errMax - errMin;
                    //if (itrCnt==0)
                    //    ppNewOrg = Math.Max(Math.Abs(errMax), Math.Abs(errMin));
                    ////////////////////////////////////////////////////////////////////////////////////////////////////
                    /////////////////////////////////////////////////////////////////////////////////////////////////////////

                    if (b2ndOnly)
                        break;

                    //  다음 Cos 보상
                    SineFitResult result = FitToCosine(ptsPoly, axis);
                    CosResSum.Amplitude += result.Amplitude;
                    CosResSum.Slope += result.Slope;
                    CosResSum.Period = result.Period;
                    CosResSum.Offset += result.Offset;
                    ptsCos = new Point2d[rawData.Length];


                    for (i = 0; i < rawData.Length; i++)
                    {
                        double cosCompY = ptsPoly[i].Y - result.Amplitude * radToMin * Math.Cos(result.Period * ptsPoly[i].X) - result.Offset;
                        ptsCos[i] = new Point2d(ptsPoly[i].X, cosCompY);
                    }

                    //  다음 Sin 보상
                    SineFitResult result2 = FitToSine(ptsCos, axis);
                    SinResSum.Amplitude += result2.Amplitude;
                    SinResSum.Slope += result2.Slope;
                    SinResSum.Period = result2.Period;
                    SinResSum.Offset += result2.Offset;
                    ptsSin = new Point2d[rawData.Length];

                    for (i = 0; i < rawData.Length; i++)
                    {
                        double resData = ptsCos[i].Y - result2.Amplitude * radToMin * Math.Sin(result2.Period * ptsCos[i].X) - result2.Offset;
                        ptsSin[i] = new Point2d(ptsCos[i].X, resData);
                    }

                    rawData = new Point2d[ptsSin.Length];
                    for (i = 0; i < ptsSin.Length; i++)
                    {
                        rawData[i] = new Point2d(ptsSin[i].X, ptsSin[i].Y);
                    }
                }

                ptsCos = new Point2d[rawDataOrg.Length];
                for (i = 0; i < rawDataOrg.Length; i++)
                {
                    double cosCompY = rawDataOrg[i].Y - CosResSum.Amplitude * radToMin * Math.Cos(CosResSum.Period * rawDataOrg[i].X) - CosResSum.Offset;
                    ptsCos[i] = new Point2d(rawDataOrg[i].X, cosCompY);
                }
                ptsSin = new Point2d[rawData.Length];
                for (i = 0; i < rawData.Length; i++)
                {
                    double resData = ptsCos[i].Y - SinResSum.Amplitude * radToMin * Math.Sin(SinResSum.Period * ptsCos[i].X) - SinResSum.Offset;
                    ptsSin[i] = new Point2d(ptsCos[i].X, resData);
                }

                lpoly2nd = new double[3];
                mFAL.mFZM.mcLMS2ndPoly(ptsSin, ptsSin.Length, ref lpoly2nd);
                ptsPoly = new Point2d[ptsSin.Length];

                for (i = 0; i < ptsSin.Length; i++)
                {
                    double x = ptsSin[i].X;
                    double y = ptsSin[i].Y - (lpoly2nd[0] * x * x + lpoly2nd[1] * x + lpoly2nd[2]);
                    ptsPoly[i] = new Point2d(x, y);
                    if (y < errMin)
                        errMin = y;
                    if (y > errMax)
                        errMax = y;
                }
                coef2nd = -lpoly2nd[0];// * 3437.746771;
                coef1st = -lpoly2nd[1];
                ppNew = errMax - errMin;


                calStr += "Cos Compensation : Amp = \t" + (-CosResSum.Amplitude).ToString("E3") + "\tSlope =\t" + (-CosResSum.Slope).ToString("E3") + "\t" + CosResSum.Offset.ToString("F5") + "\r\n";
                calStr += "Sin Compensation : Amp = \t" + (-SinResSum.Amplitude).ToString("E3") + "\tSlope =\t" + (-SinResSum.Slope).ToString("E3") + "\t" + SinResSum.Offset.ToString("F5") + "\r\n";

                if (!m__G.m_bPrismCS)
                {
                    if (curAxis == 3)
                    {
                        ms_txSin[0] += (-SinResSum.Amplitude);
                        ms_txCos[0] += (-CosResSum.Amplitude);
                        ms_scaleTX[0] += coef2nd;
                        ms_scaleTX[1] += coef1st;
                    }
                    else if (curAxis == 4)
                    {
                        ms_tySin[0] += (-SinResSum.Amplitude);
                        ms_tyCos[0] += (-CosResSum.Amplitude);
                        ms_scaleTY[0] += coef2nd;
                        ms_scaleTY[1] += coef1st;
                    }
                    else if (curAxis == 5)
                    {
                        ms_tzSin[0] += (-SinResSum.Amplitude);
                        ms_tzCos[0] += (-CosResSum.Amplitude);
                        ms_scaleTZ[0] += coef2nd;
                        ms_scaleTZ[1] += coef1st;
                    }
                }
                else
                {
                    if (curAxis == (int)Axis.TZ) // if (curAxis == 4)
                    {
                        ms_p45[0] += (-CosResSum.Amplitude);
                        ms_p45[1] += (-SinResSum.Amplitude);
                        ms_p45[2] += coef2nd;
                        ms_p45[3] += coef1st;
                    }
                    else if (curAxis == (int)Axis.TX)
                    {
                        ms_pTX[0] += (-CosResSum.Amplitude);
                        ms_pTX[1] += (-SinResSum.Amplitude);
                        ms_pTX[2] += coef2nd;
                        ms_pTX[3] += coef1st;
                    }
                    MILlib.mFAL.SetPrismCalfactors(ms_p45, ms_pTX);   //  updateScaleNTheta == false 일 때도 보정 계수 반영
                }

            }
            //if (ms_p45[3] > 1.1 || ms_p45[3] < 0.9)
            //    ms_p45[3] = 1.0;
            //if (ms_p45[2] > 0.01 || ms_p45[2] < -0.01)
            //    ms_p45[3] = 0;

            double ppOrg_Last = 0;
            double ppNew_Last = 0;
            if (curAxis < 3)
            {
                ppOrg_Last = ppNewOrg;
                ppNew_Last = ppNew;
            }
            else
            {
                ppOrg_Last = ppNewOrg * 60;
                ppNew_Last = ppNew * 60;
            }
            calStr += "To add 2nd : =\t" + coef2nd.ToString("E3") + "\tTo add 1st =\t" + coef1st.ToString("E3") + "\t PPnew =\t" + ppNew_Last.ToString("F5") + "\t PPorg =\t" + ppOrg_Last.ToString("F5") + "\r\n";

            if (updateScaleNTheta)
            {
                SaveScaleNTheta(iterationIndex);
                LoadScaleNTheta();
            }
            AddVsnLog(calStr);
            try
            {
                File.WriteAllText("D:\\data\\FitHistory.txt", calStr);
            }
            catch (Exception e)
            {
                AddVsnLog("While iterating calibration, " + e.ToString());
            }
            return res;
        }
        public void SaveMeasuredData_noTime(List<List<double[]>> stabilizedDataList, string fileName, string dirName, DateTime startTime)
        {
            if (stabilizedDataList == null || stabilizedDataList.Count == 0) return;

            if (MILlib.mFAL.mFZM == null)
            {
                MessageBox.Show("mFZM not loaded.");
                return;
            }

            string resultPathName = m__G.m_RootDirectory + "\\Result\\" + dirName + "\\";
            if (!Directory.Exists(resultPathName))
                Directory.CreateDirectory(resultPathName);

            string strStabilizedFile = $"{resultPathName}StabilizedData_{camID0}_{fileName}_{startTime:yyMMdd_HHmmss}.csv";

            bool fileExists = File.Exists(strStabilizedFile);

            using (StreamWriter lwr = new StreamWriter(strStabilizedFile, true)) // append mode
            {
                // 파일이 새로 생성되는 경우만 헤더 작성
                if (!fileExists)
                {
                    lwr.WriteLine("#,X,Y,Z,TX,TY,TZ,X1,Y1,X2,Y2,X3,Y3,X4,Y4,X5,Y5,pX,pY,pZ,pTX,pTY,pTZ,eX,eY,eZ,eTX,eTY,eTZ,HX,HY,HZ,HTX,HTY,HYZ,eHX,eHY,eHZ,eHTX,eHTY,eHYZ");
                }

                for (int i = 0; i < stabilizedDataList.Count; i++)
                {
                    List<double[]> stabilizedData = stabilizedDataList[i];
                    if (stabilizedData == null) continue;

                    for (int j = 0; j < stabilizedData.Count; j++)
                    {
                        var row = stabilizedData[j];
                        var pirow = piPos[j];

                        if (row.Length < 21) continue;

                        string slstr = j + "," +
                               string.Join(",", row.Take(22).Select(x => x.ToString("F5"))) + ",";

                        // eX ~ eTZ (Base vs P)
                        for (int k = 0; k < 6; k++)
                        {
                            slstr += (row[k] - row[k + 16]).ToString("F5") + ",";
                        }

                        slstr += string.Join(",", pirow.Take(6).Select(x => x.ToString("F5"))) + ",";

                        // eHX ~ eHYZ (Base vs H)
                        for (int k = 0; k < 6; k++)
                        {
                            slstr += (row[k] - pirow[k]).ToString("F5") + ",";
                        }

                        lwr.WriteLine(slstr);
                    }
                }
            }
        }
        public void AppendMeasuredData(List<List<double[]>> stabilizedDataList, string fileName, string dirName)
        {
            if (stabilizedDataList == null || stabilizedDataList.Count == 0) return;

            if (MILlib.mFAL.mFZM == null)
            {
                MessageBox.Show("mFZM not loaded.");
                return;
            }

            string resultPathName = m__G.m_RootDirectory + "\\Result\\" + dirName + "\\";
            if (!Directory.Exists(resultPathName))
                Directory.CreateDirectory(resultPathName);

            // 결과 파일 저장
            string strStabilizedFile = $"{resultPathName}StabilizedData_{camID0}_{fileName}.csv";

            string slstr = "";
            if (!File.Exists(strStabilizedFile))
            {
                if (!m__G.m_bPrismCS)
                    slstr += "#,X,Y,Z,TX,TY,TZ,X1,Y1,X2,Y2,X3,Y3,X4,Y4,X5,Y5,pX,pY,pZ,pTX,pTY,pTZ,eX,eY,eZ,eTX,eTY,eTZ\r\n";
                else
                    slstr += "#,X,Y,Z,TX,TY,TZ,X1,Y1,X2,Y2,X3,Y3,X4,Y4,X5,Y5,pX,pY,pZ,pTX,pTY,pTZ,eX,eY,eZ,eTX,eTY,eTZ,prismTX,prismTY,prismTZ,pprismTX,pprismTY,pprismTZ,epTX,epTY,epTZ\r\n";
            }

            double[] lProbePrismTXTYTZ = new double[3];
            double[] lErrorPrismTXTYTZ = new double[3];
            for (int i = 0; i < stabilizedDataList.Count; i++)
            {
                List<double[]> stabilizedData = stabilizedDataList[i];
                if (stabilizedData != null)
                {
                    for (int j = 0; j < stabilizedData.Count; j++)
                    {
                        slstr += j.ToString() + "," +
                                   string.Join(",", stabilizedData[j].Take(22)
                                   .Select(x => x.ToString("F5"))) + ",";

                        slstr += (stabilizedData[j][0] - stabilizedData[j][16]).ToString("F5") + "," +
                                 (stabilizedData[j][1] - stabilizedData[j][17]).ToString("F5") + "," +
                                 (stabilizedData[j][2] - stabilizedData[j][18]).ToString("F5") + "," +
                                 (stabilizedData[j][3] - stabilizedData[j][19]).ToString("F5") + "," +
                                 (stabilizedData[j][4] - stabilizedData[j][20]).ToString("F5") + "," +
                                 (stabilizedData[j][5] - stabilizedData[j][21]).ToString("F5") + ",";

                        if (m__G.m_bPrismCS)
                        {
                            lProbePrismTXTYTZ = MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(stabilizedData[j][19], stabilizedData[j][20], stabilizedData[j][21], true, true);
                            lProbePrismTXTYTZ[1] = stabilizedData[j][19];   //  원래 있어야하는 코드

                            lErrorPrismTXTYTZ[0] = mPrismTXTYTZ[j][0] - lProbePrismTXTYTZ[0];
                            lErrorPrismTXTYTZ[1] = mPrismTXTYTZ[j][1] - lProbePrismTXTYTZ[1];  //  CSH_Prism_TY - Probe_TX
                            lErrorPrismTXTYTZ[2] = mPrismTXTYTZ[j][2] - lProbePrismTXTYTZ[2];

                            slstr += mPrismTXTYTZ[j][0].ToString("F5") + "," + mPrismTXTYTZ[j][1].ToString("F5") + "," + mPrismTXTYTZ[j][2].ToString("F5") + "," +
                                     lProbePrismTXTYTZ[0].ToString("F5") + "," + lProbePrismTXTYTZ[1].ToString("F5") + "," + lProbePrismTXTYTZ[2].ToString("F5") + "," +
                                     lErrorPrismTXTYTZ[0].ToString("F5") + "," + lErrorPrismTXTYTZ[1].ToString("F5") + "," + lErrorPrismTXTYTZ[2].ToString("F5") + ",";

                            if (j == 0)
                            {
                                slstr += DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + ",";
                            }

                        }

                        slstr += "\r\n";
                    }
                }
            }
            File.AppendAllText(strStabilizedFile, slstr);

        }

        public bool mbMotorizedStage = false;

        private void cbMotorized_CheckedChanged(object sender, EventArgs e)
        {
            if (cbMotorized.Checked)
            {
                mbMotorizedStage = true;
                cbZaxis.Show();
                cbRaxis.Show();
                cbTiltAxis.Show();
                btnSaveOrgPosition.Show();
            }
            else
            {
                mbMotorizedStage = false;
                cbZaxis.Hide();
                cbRaxis.Hide();
                cbTiltAxis.Hide();
                btnSaveOrgPosition.Hide();
            }
        }

        private void btnSaveOrgPosition_Click(object sender, EventArgs e)
        {
            MotorSetHome6D();
        }
        private void cbZaxis_CheckedChanged(object sender, EventArgs e)
        {
            if (cbZaxis.Checked)
            {
                cbTiltAxis.Checked = false;
                cbRaxis.Checked = false;
            }
        }

        private void cbRaxis_CheckedChanged(object sender, EventArgs e)
        {
            if (cbRaxis.Checked)
            {
                cbTiltAxis.Checked = false;
                cbZaxis.Checked = false;
            }
        }

        private void cbTiltAxis_CheckedChanged(object sender, EventArgs e)
        {
            if (cbTiltAxis.Checked)
            {
                cbRaxis.Checked = false;
                cbZaxis.Checked = false;
            }
        }

        private void btnGobackOrg_Click(object sender, EventArgs e)
        {
            MotorMoveHome6D();
            MotorSetPivot(0, 0, 0);
        }

        public struct VolumetricTP
        {
            public Point3d Pt;
            public bool bSubOn;
            public VolumetricTP(double x, double y, double z, bool subOn = true)
            {
                Pt.X = x; Pt.Y = y; Pt.Z = z;
                bSubOn = subOn;
            }
        }
        public struct VolumetricTP6D
        {
            public double X;
            public double Y;
            public double Z;
            public double TX;
            public double TY;
            public double TZ;
            public int pivotAxis;   //  0 는 측정, 1은 TX, 2 는 TY, 3 은 TZ
            //  pivotAxis 가 0 보다 크면 이동 후 pivot 을 변경해주고, 측정결과는 저장하지 않는다.
            //  pivotAxis 가 0 보다 작으면 이동 후 측정결과는 저장하지 않는다.
            //  pivotAxis 가 0 이면 이동후 측정한다.
            public VolumetricTP6D(double x, double y, double z, double tx, double ty, double tz, int pivot = 0)
            {
                X = x; Y = y; Z = z; TX = tx; TY = ty; TZ = tz;
                pivotAxis = pivot;

            }
        }
        public VolumetricTP[] mVMPts = null;
        public VolumetricTP[] mVMTPts = null;

        public int mAutoFullRange = 0;  // 0 ~ 100, 0 은 Auto 가 아닌 경우
        private void btnApplyVolumetricMeasure_Click(object sender, EventArgs e)
        {
            mAutoFullRange = 0;
            ApplyVolumetricMeasureOld();
        }

        public VolumetricTP6D[] mVMPts6d = null;
        public void ApplyVolumetricMeasureOld()
        {
            double timeEst = 0;
            double[][] tpList = new double[15][];

            ////////////////////////////////////////////////////////////////////////////////////////
            //  Hybrid Stage
            double[] tpX = new double[11] { -1400, -1350, -1300, -1250, -1200, -1150, -1100, -1050, -1000, -950, 0 };

            //	Y		Z		T1		T2		T3		T4		T5	
            // 아예 회전이 없는 경우

            tpList[0] = new double[5] { -0.080, -0.070, 0, 0, 0 };
            tpList[1] = new double[5] { -0.040, -0.070, 0, 0, 0 };
            tpList[2] = new double[5] { 0, -0.070, 0, 0, 0 };
            tpList[3] = new double[5] { 0.040, -0.070, 0, 0, 0 };
            tpList[4] = new double[5] { 0.080, -0.070, 0, 0, 0 };

            tpList[5] = new double[5] { -0.0140, 0, 0, 0, 0 };
            tpList[6] = new double[5] { -0.070, 0, 0, 0, 0 };
            tpList[7] = new double[5] { 0, 0, 0, 0, 0 };
            tpList[8] = new double[5] { 0.070, 0, 0, 0, 0 };
            tpList[9] = new double[5] { 0.0140, 0, 0, 0, 0 };

            tpList[10] = new double[5] { -0.080, 0.070, 0, 0, 0 };
            tpList[11] = new double[5] { -0.040, 0.070, 0, 0, 0 };
            tpList[12] = new double[5] { 0, 0.070, 0, 0, 0 };
            tpList[13] = new double[5] { 0.040, 0.070, 0, 0, 0 };
            tpList[14] = new double[5] { 0.080, 0.070, 0, 0, 0 };

            //tpList[0] = new double[7] { -800, -700, -50, -25, 0, 25, 50 };
            //tpList[1] = new double[7] { -400, -700, -100, -50, 0, 50, 100 };
            //tpList[2] = new double[7] { 0, -700, -150, -75, 0, 75, 150 };
            //tpList[3] = new double[7] { 400, -700, -100, -50, 0, 50, 100 };
            //tpList[4] = new double[7] { 800, -700, -50, -25, 0, 25, 50 };

            //tpList[5] = new double[7] { -1400, 0, -50, -25, 0, 25, 50 };
            //tpList[6] = new double[7] { -700, 0, -100, -50, 0, 50, 100 };
            //tpList[7] = new double[7] { 0, 0, -150, -75, 0, 75, 150 };
            //tpList[8] = new double[7] { 700, 0, -100, -50, 0, 50, 100 };
            //tpList[9] = new double[7] { 1400, 0, -50, -25, 0, 25, 50 };

            //tpList[10] = new double[7] { -800, 700, -50, -25, 0, 25, 50 };
            //tpList[11] = new double[7] { -400, 700, 76, 38, 0, -38, -76 };
            //tpList[12] = new double[7] { 0, 700, -100, -50, 0, 50, 100 };
            //tpList[13] = new double[7] { 400, 700, 76, 38, 0, -38, -76 };
            //tpList[14] = new double[7] { 800, 700, -50, -25, 0, 25, 50 };


            List<VolumetricTP6D> lmVMPts6d = new List<VolumetricTP6D>();
            VolumetricTP6D lpmid = new VolumetricTP6D();
            double tXprev = 0;
            int tpListLength = 3;
            int tpListLast = tpListLength - 1;
            for (int i = 0; i < 11; i++)
            {
                //lpmid = new VolumetricTP6D(tXprev + (tpX[i] - tXprev) / 3, tpList[0][0] / 3, tpList[0][1] / 3, 0, 0, 0, -1);//  pivotAxis 가 0 보다 크면 이동 후 pivot 을 변경해주고, 측정결과는 저장하지 않는다.
                //lmVMPts6d.Add(lpmid);
                //lpmid = new VolumetricTP6D(tXprev + 2 * (tpX[i] - tXprev) / 3, 2 * tpList[0][0] / 3, 2 * tpList[0][1] / 3, 0, 0, 0, -1);//  pivotAxis 가 0 보다 크면 이동 후 pivot 을 변경해주고, 측정결과는 저장하지 않는다.
                //lmVMPts6d.Add(lpmid);
                if (i == 0)
                {
                    lpmid = new VolumetricTP6D(tXprev + (tpX[i] - tXprev) / 3, 0, 0, 0, 0, 0, -1);//  pivotAxis 가 0 보다 크면 이동 후 pivot 을 변경해주고, 측정결과는 저장하지 않는다.
                    lmVMPts6d.Add(lpmid);
                    lpmid = new VolumetricTP6D(tXprev + 2 * (tpX[i] - tXprev) / 3, 0, 0, 0, 0, 0, -1);//  pivotAxis 가 0 보다 크면 이동 후 pivot 을 변경해주고, 측정결과는 저장하지 않는다.
                    lmVMPts6d.Add(lpmid);
                    lpmid = new VolumetricTP6D(tXprev + (tpX[i] - tXprev) - 300, 0, 0, 0, 0, 0, -1);//  pivotAxis 가 0 보다 크면 이동 후 pivot 을 변경해주고, 측정결과는 저장하지 않는다.
                    lmVMPts6d.Add(lpmid);
                    lpmid = new VolumetricTP6D(tXprev + (tpX[i] - tXprev) - 10, 0, 0, 0, 0, 0, -1);//  pivotAxis 가 0 보다 크면 이동 후 pivot 을 변경해주고, 측정결과는 저장하지 않는다.
                    lmVMPts6d.Add(lpmid);
                }

                //for (int j = 0; j < tpList.Length; j++)
                for (int j = 0; j < 1; j++)
                {
                    VolumetricTP6D lp1 = new VolumetricTP6D(tpX[i], 0, 0, 0, 0, 0);
                    lmVMPts6d.Add(lp1);
                    if (j == 5 || j == 10)
                    {
                        lpmid = new VolumetricTP6D(tpX[i], tpList[j][0] / 3, tpList[j][1] / 3, 0, 0, 0, -1);//  pivotAxis 가 0 보다 크면 이동 후 pivot 을 변경해주고, 측정결과는 저장하지 않는다.
                        lmVMPts6d.Add(lpmid);
                        lpmid = new VolumetricTP6D(tpX[i], 2 * tpList[j][0] / 3, 2 * tpList[j][1] / 3, 0, 0, 0, -1);//  pivotAxis 가 0 보다 작으면 이동 후 측정결과는 저장하지 않는다.
                        lmVMPts6d.Add(lpmid);
                    }
                    ////////////////////////////////////////////////////////////////////////////////////////////////////////////
                    //  TX
                    //VolumetricTP6D lpmid1 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, 0, 1);
                    //lmVMPts6d.Add(lpmid1);
                    //lpmid1 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], tpList[j][2] / 2, 0, 0, -1);
                    //lmVMPts6d.Add(lpmid1);
                    //for (int ti = 2; ti < tpListLength; ti++)
                    //{
                    //    VolumetricTP6D lp1 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], tpList[j][ti], 0, 0);
                    //    lmVMPts6d.Add(lp1);
                    //}
                    //VolumetricTP6D lpmid2 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], tpList[j][tpListLast] / 2, 0, 0, -1);
                    //lmVMPts6d.Add(lpmid2);
                    //  End of TX
                    ////////////////////////////////////////////////////////////////////////////////////////////////////////////

                    //////////////////////////////////////////////////////////////////////////////////////////////////////////////////
                    ////////  TY
                    //////lpmid2 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, 0, 2);
                    //////lmVMPts6d.Add(lpmid2);
                    //////lpmid2 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, tpList[j][2] / 2, 0, -1);
                    //////lmVMPts6d.Add(lpmid2);
                    //////for (int ti = 2; ti < tpListLength; ti++)
                    //////{
                    //////    VolumetricTP6D lp1 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, tpList[j][ti], 0);
                    //////    lmVMPts6d.Add(lp1);
                    //////}
                    //////VolumetricTP6D lpmid3 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, tpList[j][tpListLast] / 2, 0, -1);
                    //////lmVMPts6d.Add(lpmid3);
                    ////////  End of TX
                    //////////////////////////////////////////////////////////////////////////////////////////////////////////////////

                    //////////////////////////////////////////////////////////////////////////////////////////////////////////////////
                    ////////  TZ
                    //////lpmid3 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, 0, 3);
                    //////lmVMPts6d.Add(lpmid3);
                    //////lpmid3 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, tpList[j][2] / 2, -1);
                    //////lmVMPts6d.Add(lpmid3);
                    //////for (int ti = 2; ti < tpListLength; ti++)
                    //////{
                    //////    VolumetricTP6D lp1 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, tpList[j][ti]);
                    //////    lmVMPts6d.Add(lp1);
                    //////}

                    if (j == 4 || j == 9 || j == 14)
                    {
                        lpmid = new VolumetricTP6D(tpX[i], 2 * tpList[j][0] / 3, 2 * tpList[j][1] / 3, 0, 0, 2 * tpList[j][tpListLast] / 3, -1);
                        lmVMPts6d.Add(lpmid);
                        lpmid = new VolumetricTP6D(tpX[i], tpList[j][0] / 3, tpList[j][1] / 3, 0, 0, tpList[j][tpListLast] / 3, -1);
                        lmVMPts6d.Add(lpmid);
                        lpmid = new VolumetricTP6D(tpX[i], 0, 0, 0, 0, 0, -2);
                        lmVMPts6d.Add(lpmid);
                    }
                    //  End of TZ
                    ////////////////////////////////////////////////////////////////////////////////////////////////////////////

                }
                //lpmid = new VolumetricTP6D((2 * tpX[i] + tpX[i + 1]) / 3, 0, 0, 0, 0, 0, -3);
                //tXprev = (2 * tpX[i] + tpX[i + 1]) / 3;
                //lmVMPts6d.Add(lpmid);
            }
            lpmid = new VolumetricTP6D(tXprev / 2, 0, 0, 0, 0, 0, -1);
            lmVMPts6d.Add(lpmid);
            lpmid = new VolumetricTP6D(0, 0, 0, 0, 0, 0, -1);
            lmVMPts6d.Add(lpmid);
            mVMPts6d = lmVMPts6d.ToArray();

            StreamWriter wr = new StreamWriter(m__G.m_RootDirectory + "\\DoNotTouch\\Admin\\" + "XYZ.csv");
            for (int i = 0; i < mVMPts6d.Length; i++)
            {
                wr.WriteLine(mVMPts6d[i].X.ToString("F3") + "," + mVMPts6d[i].Y.ToString("F3") + "," + mVMPts6d[i].Z.ToString("F3") + "," + mVMPts6d[i].TX.ToString("F3") + "," + mVMPts6d[i].TY.ToString("F3") + "," + mVMPts6d[i].TZ.ToString("F3") + "," + mVMPts6d[i].pivotAxis.ToString("F0"));
            }
            wr.Close();


            tbVsnLog.Text = (mVMPts6d.Length).ToString() + " points.";
        }

        public void ApplyVolumetricMeasure()
        {
            double timeEst = 0;
            double[][] tpList = new double[21][];

            ////////////////////////////////////////////////////////////////////////////////////////
            //  Hybrid Stage
            double[] tpX = new double[10] { -550, -1100, -1700, -1550, -1400, -700, 0, 700, 1400, 0 };
            //double[] tpX = new double[10] { 550, 1100, 1700, 1550, 1400, 700, 0, -700, -1400, 0 }; // 거꾸로

            //	Y		Z		T1		T2		T3		T4		T5	
            // y 거꾸로
            tpList[0] = new double[7] { 1000, -800, 0, 0, 0, 0, 0 };
            tpList[1] = new double[7] { 900, -750, 0, 0, 0, 0, 0 };
            tpList[2] = new double[7] { 800, -700, -50, -25, 0, 25, 50 };
            tpList[3] = new double[7] { 400, -700, -100, -50, 0, 50, 100 };
            tpList[4] = new double[7] { 0, -700, -150, -75, 0, 75, 150 };
            tpList[5] = new double[7] { -400, -700, -100, -50, 0, 50, 100 };
            tpList[6] = new double[7] { -800, -700, -50, -25, 0, 25, 50 };

            tpList[7] = new double[7] { 1600, 0, 0, 0, 0, 0, 0 };
            tpList[8] = new double[7] { 1500, 0, 0, 0, 0, 0, 0 };
            tpList[9] = new double[7] { 1400, 0, -50, -25, 0, 25, 50 };
            tpList[10] = new double[7] { 700, 0, -100, -50, 0, 50, 100 };
            tpList[11] = new double[7] { 0, 0, -150, -75, 0, 75, 150 };
            tpList[12] = new double[7] { -700, 0, -100, -50, 0, 50, 100 };
            tpList[13] = new double[7] { -1400, 0, -50, -25, 0, 25, 50 };

            tpList[14] = new double[7] { 1000, 700, 0, 0, 0, 0, 0 };
            tpList[15] = new double[7] { 900, 700, 0, 0, 0, 0, 0 };
            tpList[16] = new double[7] { 800, 700, -50, -25, 0, 25, 50 };
            tpList[17] = new double[7] { 400, 700, -76, -38, 0, 38, 76 };
            tpList[18] = new double[7] { 0, 700, -100, -50, 0, 50, 100 };
            tpList[19] = new double[7] { -400, 700, -76, -38, 0, 38, 76 };
            tpList[20] = new double[7] { -800, 700, -50, -25, 0, 25, 50 };

            //tpList[0] = new double[7] { -900, -700, 0, 0, 0, 0, 0 };
            //tpList[0] = new double[7] { -900, -700, 0, 0, 0, 0, 0 };
            //tpList[1] = new double[7] { -800, -700, -50, -25, 0, 25, 50 };
            //tpList[2] = new double[7] { -400, -700, -100, -50, 0, 50, 100 };
            //tpList[3] = new double[7] { 0, -700, -150, -75, 0, 75, 150 };
            //tpList[4] = new double[7] { 400, -700, -100, -50, 0, 50, 100 };
            //tpList[5] = new double[7] { 800, -700, -50, -25, 0, 25, 50 };

            //tpList[6] = new double[7] { -1500, 0, 0, 0, 0, 0, 0 };
            //tpList[7] = new double[7] { -1400, 0, -50, -25, 0, 25, 50 };
            //tpList[8] = new double[7] { -700, 0, -100, -50, 0, 50, 100 };
            //tpList[9] = new double[7] { 0, 0, -150, -75, 0, 75, 150 };
            //tpList[10] = new double[7] { 700, 0, -100, -50, 0, 50, 100 };
            //tpList[11] = new double[7] { 1400, 0, -50, -25, 0, 25, 50 };

            //tpList[12] = new double[7] { -900, 700, 0, 0, 0, 0, 0 };
            //tpList[13] = new double[7] { -800, 700, -50, -25, 0, 25, 50 };
            //tpList[14] = new double[7] { -400, 700, 76, 38, 0, -38, -76 };
            //tpList[15] = new double[7] { 0, 700, -100, -50, 0, 50, 100 };
            //tpList[16] = new double[7] { 400, 700, 76, 38, 0, -38, -76 };
            //tpList[17] = new double[7] { 800, 700, -50, -25, 0, 25, 50 };


            List<VolumetricTP6D> lmVMPts6d = new List<VolumetricTP6D>();
            VolumetricTP6D lpmid = new VolumetricTP6D();
            double tXprev = 0;
            int tpListLength = 7;
            int tpListLast = tpListLength - 1;

            for (int i = 0; i < 4; i++)
            {
                lpmid = new VolumetricTP6D(tpX[i], 0, 0, 0, 0, 0, -1);//  pivotAxis 가 0 보다 크면 이동 후 pivot 을 변경해주고, 측정결과는 저장하지 않는다.
                lmVMPts6d.Add(lpmid);
            }

            for (int i = 4; i < 9; i++)
            {
                for (int j = 0; j < tpList.Length; j++)
                {
                    if (j % 7 == 0)
                    {
                        //  Common
                        lpmid = new VolumetricTP6D(tpX[i], tpList[j][0] / 3, tpList[j][1] / 3, 0, 0, 0, -1);//  pivotAxis 가 0 보다 크면 이동 후 pivot 을 변경해주고, 측정결과는 저장하지 않는다.
                        lmVMPts6d.Add(lpmid);
                        lpmid = new VolumetricTP6D(tpX[i], 2 * tpList[j][0] / 3, 2 * tpList[j][1] / 3, 0, 0, 0, -1);//  pivotAxis 가 0 보다 작으면 이동 후 측정결과는 저장하지 않는다.
                        lmVMPts6d.Add(lpmid);
                        lpmid = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, 0, -11);//  pivotAxis 가 0 보다 작으면 이동 후 측정결과는 저장하지 않는다.
                        lmVMPts6d.Add(lpmid);
                        continue;
                    }
                    else if (j % 7 == 1)
                    {
                        lpmid = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, 0, -11);//  pivotAxis 가 0 보다 작으면 이동 후 측정결과는 저장하지 않는다.
                        continue;
                    }

                    ////////////////////////////////////////////////////////////////////////////////////////////////////////////
                    //  TX
                    VolumetricTP6D lpmid1 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, 0, 1);
                    lmVMPts6d.Add(lpmid1);
                    lpmid1 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], tpList[j][2] / 2, 0, 0, -1);
                    lmVMPts6d.Add(lpmid1);
                    for (int ti = 2; ti < tpListLength; ti++)
                    {
                        VolumetricTP6D lp1 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], tpList[j][ti], 0, 0);
                        lmVMPts6d.Add(lp1);
                    }
                    VolumetricTP6D lpmid2 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], tpList[j][tpListLast] / 2, 0, 0, -1);
                    lmVMPts6d.Add(lpmid2);
                    //  End of TX
                    ////////////////////////////////////////////////////////////////////////////////////////////////////////////

                    ////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
                    //////////////  TY
                    lpmid2 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, 0, 2);
                    lmVMPts6d.Add(lpmid2);
                    lpmid2 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, tpList[j][2] / 2, 0, -1);
                    lmVMPts6d.Add(lpmid2);
                    for (int ti = 2; ti < tpListLength; ti++)
                    {
                        VolumetricTP6D lp1 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, tpList[j][ti], 0);
                        lmVMPts6d.Add(lp1);
                    }
                    VolumetricTP6D lpmid3 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, tpList[j][tpListLast] / 2, 0, -1);
                    lmVMPts6d.Add(lpmid3);
                    ////////  End of TY
                    ////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

                    ////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
                    //////////////  TZ
                    lpmid3 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, 0, 3);
                    lmVMPts6d.Add(lpmid3);
                    lpmid3 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, tpList[j][2] / 2, -1);
                    lmVMPts6d.Add(lpmid3);
                    for (int ti = 2; ti < tpListLength; ti++)
                    {
                        VolumetricTP6D lp1 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, tpList[j][ti]);
                        lmVMPts6d.Add(lp1);
                    }
                    ////////  End of TZ
                    ////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

                    if (j == 6 || j == 13 || j == 20)
                    {
                        lpmid = new VolumetricTP6D(tpX[i], 2 * tpList[j][0] / 3, 2 * tpList[j][1] / 3, 0, 0, 2 * tpList[j][tpListLast] / 3, -1);
                        lmVMPts6d.Add(lpmid);
                        lpmid = new VolumetricTP6D(tpX[i], tpList[j][0] / 3, tpList[j][1] / 3, 0, 0, tpList[j][tpListLast] / 3, -1);
                        lmVMPts6d.Add(lpmid);
                        lpmid = new VolumetricTP6D(tpX[i], 0, 0, 0, 0, 0, -2);
                        lmVMPts6d.Add(lpmid);
                    }
                    //  End of TZ
                    ////////////////////////////////////////////////////////////////////////////////////////////////////////////

                }
                if (i < 8)
                {
                    lpmid = new VolumetricTP6D((tpX[i] + tpX[i + 1]) / 2, 0, 0, 0, 0, 0, -3);
                    tXprev = (tpX[i] + tpX[i + 1]) / 2;
                    lmVMPts6d.Add(lpmid);
                }
            }
            lpmid = new VolumetricTP6D(2 * tpX[8] / 3, 0, 0, 0, 0, 0, -1);
            lmVMPts6d.Add(lpmid);
            lpmid = new VolumetricTP6D(tpX[8] / 3, 0, 0, 0, 0, 0, -1);
            lmVMPts6d.Add(lpmid);
            lpmid = new VolumetricTP6D(0, 0, 0, 0, 0, 0, -1);
            lmVMPts6d.Add(lpmid);
            mVMPts6d = lmVMPts6d.ToArray();

            StreamWriter wr = new StreamWriter(m__G.m_RootDirectory + "\\DoNotTouch\\Admin\\" + "XYZ.csv");
            for (int i = 0; i < mVMPts6d.Length; i++)
            {
                wr.WriteLine(mVMPts6d[i].X.ToString("F3") + "," + mVMPts6d[i].Y.ToString("F3") + "," + mVMPts6d[i].Z.ToString("F3") + "," + mVMPts6d[i].TX.ToString("F3") + "," + mVMPts6d[i].TY.ToString("F3") + "," + mVMPts6d[i].TZ.ToString("F3") + "," + mVMPts6d[i].pivotAxis.ToString("F0"));
            }
            wr.Close();


            tbVsnLog.Text += "\r\n" + (mVMPts6d.Length).ToString() + " points.";
        }
        public void ApplyVolumetricMeasure3step()
        {
            double timeEst = 0;
            double[][] tpList = new double[21][];

            ////////////////////////////////////////////////////////////////////////////////////////
            //  Hybrid Stage
            double[] tpX = new double[10] { -550, -1100, -1700, -1550, -1400, -700, 0, 700, 1400, 0 };

            //	Y		Z		T1		T2		T3		T4		T5	

            tpList[0] = new double[7] { -1000, -700, 0, 0, 0, 0, 0 };
            tpList[1] = new double[7] { -900, -700, 0, 0, 0, 0, 0 };
            tpList[2] = new double[7] { -800, -700, -50, -25, 0, 25, 50 };
            tpList[3] = new double[7] { -400, -700, -100, -50, 0, 50, 100 };
            tpList[4] = new double[7] { 0, -700, -150, -75, 0, 75, 150 };
            tpList[5] = new double[7] { 400, -700, -100, -50, 0, 50, 100 };
            tpList[6] = new double[7] { 800, -700, -50, -25, 0, 25, 50 };

            tpList[7] = new double[7] { -1600, 0, 0, 0, 0, 0, 0 };
            tpList[8] = new double[7] { -1500, 0, 0, 0, 0, 0, 0 };
            tpList[9] = new double[7] { -1400, 0, -50, -25, 0, 25, 50 };
            tpList[10] = new double[7] { -700, 0, -100, -50, 0, 50, 100 };
            tpList[11] = new double[7] { 0, 0, -150, -75, 0, 75, 150 };
            tpList[12] = new double[7] { 700, 0, -100, -50, 0, 50, 100 };
            tpList[13] = new double[7] { 1400, 0, -50, -25, 0, 25, 50 };

            tpList[14] = new double[7] { -1000, 700, 0, 0, 0, 0, 0 };
            tpList[15] = new double[7] { -900, 700, 0, 0, 0, 0, 0 };
            tpList[16] = new double[7] { -800, 700, -50, -25, 0, 25, 50 };
            tpList[17] = new double[7] { -400, 700, 76, 38, 0, -38, -76 };
            tpList[18] = new double[7] { 0, 700, -100, -50, 0, 50, 100 };
            tpList[19] = new double[7] { 400, 700, 76, 38, 0, -38, -76 };
            tpList[20] = new double[7] { 800, 700, -50, -25, 0, 25, 50 };

            //tpList[0] = new double[7] { -900, -700, 0, 0, 0, 0, 0 };
            //tpList[0] = new double[7] { -900, -700, 0, 0, 0, 0, 0 };
            //tpList[1] = new double[7] { -800, -700, -50, -25, 0, 25, 50 };
            //tpList[2] = new double[7] { -400, -700, -100, -50, 0, 50, 100 };
            //tpList[3] = new double[7] { 0, -700, -150, -75, 0, 75, 150 };
            //tpList[4] = new double[7] { 400, -700, -100, -50, 0, 50, 100 };
            //tpList[5] = new double[7] { 800, -700, -50, -25, 0, 25, 50 };

            //tpList[6] = new double[7] { -1500, 0, 0, 0, 0, 0, 0 };
            //tpList[7] = new double[7] { -1400, 0, -50, -25, 0, 25, 50 };
            //tpList[8] = new double[7] { -700, 0, -100, -50, 0, 50, 100 };
            //tpList[9] = new double[7] { 0, 0, -150, -75, 0, 75, 150 };
            //tpList[10] = new double[7] { 700, 0, -100, -50, 0, 50, 100 };
            //tpList[11] = new double[7] { 1400, 0, -50, -25, 0, 25, 50 };

            //tpList[12] = new double[7] { -900, 700, 0, 0, 0, 0, 0 };
            //tpList[13] = new double[7] { -800, 700, -50, -25, 0, 25, 50 };
            //tpList[14] = new double[7] { -400, 700, 76, 38, 0, -38, -76 };
            //tpList[15] = new double[7] { 0, 700, -100, -50, 0, 50, 100 };
            //tpList[16] = new double[7] { 400, 700, 76, 38, 0, -38, -76 };
            //tpList[17] = new double[7] { 800, 700, -50, -25, 0, 25, 50 };


            List<VolumetricTP6D> lmVMPts6d = new List<VolumetricTP6D>();
            VolumetricTP6D lpmid = new VolumetricTP6D();
            double tXprev = 0;
            int tpListLength = 7;
            int tpListLast = tpListLength - 1;

            for (int i = 0; i < 4; i++)
            {
                lpmid = new VolumetricTP6D(tpX[i], 0, 0, 0, 0, 0, -1);//  pivotAxis 가 0 보다 크면 이동 후 pivot 을 변경해주고, 측정결과는 저장하지 않는다.
                lmVMPts6d.Add(lpmid);
            }

            for (int i = 4; i < 9; i++)
            {
                for (int j = 0; j < tpList.Length; j++)
                {
                    if (j % 7 == 0)
                    {
                        //  Common
                        lpmid = new VolumetricTP6D(tpX[i], tpList[j][0] / 3, tpList[j][1] / 3, 0, 0, 0, -1);//  pivotAxis 가 0 보다 크면 이동 후 pivot 을 변경해주고, 측정결과는 저장하지 않는다.
                        lmVMPts6d.Add(lpmid);
                        lpmid = new VolumetricTP6D(tpX[i], 2 * tpList[j][0] / 3, 2 * tpList[j][1] / 3, 0, 0, 0, -1);//  pivotAxis 가 0 보다 작으면 이동 후 측정결과는 저장하지 않는다.
                        lmVMPts6d.Add(lpmid);
                        lpmid = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, 0, -11);//  pivotAxis 가 0 보다 작으면 이동 후 측정결과는 저장하지 않는다.
                        lmVMPts6d.Add(lpmid);
                        continue;
                    }
                    else if (j % 7 == 1)
                    {
                        lpmid = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, 0, -11);//  pivotAxis 가 0 보다 작으면 이동 후 측정결과는 저장하지 않는다.
                        continue;
                    }

                    ////////////////////////////////////////////////////////////////////////////////////////////////////////////
                    //  TX
                    VolumetricTP6D lpmid1 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, 0, 1);
                    lmVMPts6d.Add(lpmid1);
                    lpmid1 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], tpList[j][2] / 2, 0, 0, -1);
                    lmVMPts6d.Add(lpmid1);
                    for (int ti = 2; ti < tpListLength; ti++)
                    {
                        VolumetricTP6D lp1 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], tpList[j][ti], 0, 0);
                        lmVMPts6d.Add(lp1);
                    }
                    VolumetricTP6D lpmid2 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], tpList[j][tpListLast] / 2, 0, 0, -1);
                    lmVMPts6d.Add(lpmid2);
                    //  End of TX
                    ////////////////////////////////////////////////////////////////////////////////////////////////////////////
                    if (j == 6 || j == 13 || j == 20)
                    {
                        lpmid = new VolumetricTP6D(tpX[i], 2 * tpList[j][0] / 3, 2 * tpList[j][1] / 3, 0, 0, 0, -1);
                        lmVMPts6d.Add(lpmid);
                        lpmid = new VolumetricTP6D(tpX[i], tpList[j][0] / 3, tpList[j][1] / 3, 0, 0, 0, -1);
                        lmVMPts6d.Add(lpmid);
                        lpmid = new VolumetricTP6D(tpX[i], 0, 0, 0, 0, 0, -2);
                        lmVMPts6d.Add(lpmid);
                    }
                    //  End of TZ
                    ////////////////////////////////////////////////////////////////////////////////////////////////////////////
                }
                if (i < 9)
                {
                    lpmid = new VolumetricTP6D((tpX[i] + tpX[i + 1]) / 2, 0, 0, 0, 0, 0, -3);
                    tXprev = (tpX[i] + tpX[i + 1]) / 2;
                    lmVMPts6d.Add(lpmid);
                }
            }
            lpmid = new VolumetricTP6D(2 * tpX[8] / 3, 0, 0, 0, 0, 0, -1);
            lmVMPts6d.Add(lpmid);
            lpmid = new VolumetricTP6D(tpX[8] / 3, 0, 0, 0, 0, 0, -1);
            lmVMPts6d.Add(lpmid);
            lpmid = new VolumetricTP6D(0, 0, 0, 0, 0, 0, -8);
            lmVMPts6d.Add(lpmid);
            mVMPts6d = lmVMPts6d.ToArray();

            for (int i = 0; i < 4; i++)
            {
                lpmid = new VolumetricTP6D(tpX[i], 0, 0, 0, 0, 0, -1);//  pivotAxis 가 0 보다 크면 이동 후 pivot 을 변경해주고, 측정결과는 저장하지 않는다.
                lmVMPts6d.Add(lpmid);
            }

            for (int i = 4; i < 9; i++)
            {
                for (int j = 0; j < tpList.Length; j++)
                {
                    if (j % 7 == 0)
                    {
                        //  Common
                        lpmid = new VolumetricTP6D(tpX[i], tpList[j][0] / 3, tpList[j][1] / 3, 0, 0, 0, -1);//  pivotAxis 가 0 보다 크면 이동 후 pivot 을 변경해주고, 측정결과는 저장하지 않는다.
                        lmVMPts6d.Add(lpmid);
                        lpmid = new VolumetricTP6D(tpX[i], 2 * tpList[j][0] / 3, 2 * tpList[j][1] / 3, 0, 0, 0, -1);//  pivotAxis 가 0 보다 작으면 이동 후 측정결과는 저장하지 않는다.
                        lmVMPts6d.Add(lpmid);
                        lpmid = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, 0, -11);//  pivotAxis 가 0 보다 작으면 이동 후 측정결과는 저장하지 않는다.
                        lmVMPts6d.Add(lpmid);
                        continue;
                    }
                    else if (j % 7 == 1)
                    {
                        lpmid = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, 0, -11);//  pivotAxis 가 0 보다 작으면 이동 후 측정결과는 저장하지 않는다.
                        continue;
                    }

                    ////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
                    //////////////  TY
                    VolumetricTP6D lpmid2 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, 0, 2);
                    lmVMPts6d.Add(lpmid2);
                    lpmid2 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, tpList[j][2] / 2, 0, -1);
                    lmVMPts6d.Add(lpmid2);
                    for (int ti = 2; ti < tpListLength; ti++)
                    {
                        VolumetricTP6D lp1 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, tpList[j][ti], 0);
                        lmVMPts6d.Add(lp1);
                    }
                    VolumetricTP6D lpmid3 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, tpList[j][tpListLast] / 2, 0, -1);
                    lmVMPts6d.Add(lpmid3);
                    ////////  End of TY
                    ////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

                    if (j == 6 || j == 13 || j == 20)
                    {
                        lpmid = new VolumetricTP6D(tpX[i], 2 * tpList[j][0] / 3, 2 * tpList[j][1] / 3, 0, 0, 0, -1);
                        lmVMPts6d.Add(lpmid);
                        lpmid = new VolumetricTP6D(tpX[i], tpList[j][0] / 3, tpList[j][1] / 3, 0, 0, 0, -1);
                        lmVMPts6d.Add(lpmid);
                        lpmid = new VolumetricTP6D(tpX[i], 0, 0, 0, 0, 0, -2);
                        lmVMPts6d.Add(lpmid);
                    }
                    //  End of TZ
                    ////////////////////////////////////////////////////////////////////////////////////////////////////////////
                }
                if (i < 9)
                {
                    lpmid = new VolumetricTP6D((tpX[i] + tpX[i + 1]) / 2, 0, 0, 0, 0, 0, -3);
                    tXprev = (tpX[i] + tpX[i + 1]) / 2;
                    lmVMPts6d.Add(lpmid);
                }
            }
            lpmid = new VolumetricTP6D(2 * tpX[8] / 3, 0, 0, 0, 0, 0, -1);
            lmVMPts6d.Add(lpmid);
            lpmid = new VolumetricTP6D(tpX[8] / 3, 0, 0, 0, 0, 0, -1);
            lmVMPts6d.Add(lpmid);
            lpmid = new VolumetricTP6D(0, 0, 0, 0, 0, 0, -7);
            lmVMPts6d.Add(lpmid);
            mVMPts6d = lmVMPts6d.ToArray();

            for (int i = 0; i < 4; i++)
            {
                lpmid = new VolumetricTP6D(tpX[i], 0, 0, 0, 0, 0, -1);//  pivotAxis 가 0 보다 크면 이동 후 pivot 을 변경해주고, 측정결과는 저장하지 않는다.
                lmVMPts6d.Add(lpmid);
            }

            for (int i = 4; i < 9; i++)
            {
                for (int j = 0; j < tpList.Length; j++)
                {
                    if (j % 7 == 0)
                    {
                        //  Common
                        lpmid = new VolumetricTP6D(tpX[i], tpList[j][0] / 3, tpList[j][1] / 3, 0, 0, 0, -1);//  pivotAxis 가 0 보다 크면 이동 후 pivot 을 변경해주고, 측정결과는 저장하지 않는다.
                        lmVMPts6d.Add(lpmid);
                        lpmid = new VolumetricTP6D(tpX[i], 2 * tpList[j][0] / 3, 2 * tpList[j][1] / 3, 0, 0, 0, -1);//  pivotAxis 가 0 보다 작으면 이동 후 측정결과는 저장하지 않는다.
                        lmVMPts6d.Add(lpmid);
                        lpmid = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, 0, -11);//  pivotAxis 가 0 보다 작으면 이동 후 측정결과는 저장하지 않는다.
                        lmVMPts6d.Add(lpmid);
                        continue;
                    }
                    else if (j % 7 == 1)
                    {
                        lpmid = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, 0, -11);//  pivotAxis 가 0 보다 작으면 이동 후 측정결과는 저장하지 않는다.
                        continue;
                    }

                    ////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
                    //////////////  TZ
                    VolumetricTP6D lpmid3 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, 0, 3);
                    lmVMPts6d.Add(lpmid3);
                    lpmid3 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, tpList[j][2] / 2, -1);
                    lmVMPts6d.Add(lpmid3);
                    for (int ti = 2; ti < tpListLength; ti++)
                    {
                        VolumetricTP6D lp1 = new VolumetricTP6D(tpX[i], tpList[j][0], tpList[j][1], 0, 0, tpList[j][ti]);
                        lmVMPts6d.Add(lp1);
                    }
                    ////////  End of TZ
                    ////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

                    if (j == 6 || j == 13 || j == 20)
                    {
                        lpmid = new VolumetricTP6D(tpX[i], 2 * tpList[j][0] / 3, 2 * tpList[j][1] / 3, 0, 0, 2 * tpList[j][tpListLast] / 3, -1);
                        lmVMPts6d.Add(lpmid);
                        lpmid = new VolumetricTP6D(tpX[i], tpList[j][0] / 3, tpList[j][1] / 3, 0, 0, tpList[j][tpListLast] / 3, -1);
                        lmVMPts6d.Add(lpmid);
                        lpmid = new VolumetricTP6D(tpX[i], 0, 0, 0, 0, 0, -2);
                        lmVMPts6d.Add(lpmid);
                    }
                    //  End of TZ
                    ////////////////////////////////////////////////////////////////////////////////////////////////////////////
                }
                if (i < 9)
                {
                    lpmid = new VolumetricTP6D((tpX[i] + tpX[i + 1]) / 2, 0, 0, 0, 0, 0, -3);
                    tXprev = (tpX[i] + tpX[i + 1]) / 2;
                    lmVMPts6d.Add(lpmid);
                }
            }
            lpmid = new VolumetricTP6D(2 * tpX[8] / 3, 0, 0, 0, 0, 0, -1);
            lmVMPts6d.Add(lpmid);
            lpmid = new VolumetricTP6D(tpX[8] / 3, 0, 0, 0, 0, 0, -1);
            lmVMPts6d.Add(lpmid);
            lpmid = new VolumetricTP6D(0, 0, 0, 0, 0, 0, -1);
            lmVMPts6d.Add(lpmid);
            mVMPts6d = lmVMPts6d.ToArray();

            StreamWriter wr = new StreamWriter(m__G.m_RootDirectory + "\\DoNotTouch\\Admin\\" + "XYZ.csv");
            for (int i = 0; i < mVMPts6d.Length; i++)
            {
                wr.WriteLine(mVMPts6d[i].X.ToString("F3") + "," + mVMPts6d[i].Y.ToString("F3") + "," + mVMPts6d[i].Z.ToString("F3") + "," + mVMPts6d[i].TX.ToString("F3") + "," + mVMPts6d[i].TY.ToString("F3") + "," + mVMPts6d[i].TZ.ToString("F3") + "," + mVMPts6d[i].pivotAxis.ToString("F0"));
            }
            wr.Close();


            tbVsnLog.Text = (mVMPts6d.Length).ToString() + " points.";
        }

        private CancellationTokenSource volumetricCts;

        private async void button14_Click(object sender, EventArgs e)
        {
            if (motorizedMeasurementRun) return;
            motorizedMeasurementRun = true;

            //tbVsnLog.Text = "⚠ Volumetric measurement is in progress.\r\nTo perform other tasks, please click 'Stop V-measure'.";
            //tbVsnLog.ForeColor = Color.Red;
            //tbVsnLog.Font = new Font("Segoe UI", 13, FontStyle.Bold);
            //tbVsnLog.TextAlign = HorizontalAlignment.Center;

            volumetricCts = new CancellationTokenSource();
            var token = volumetricCts.Token;

            try
            {
                await Task.Run(() => VolumetricMeasure(), token);

                //while (!token.IsCancellationRequested)
                //{
                //    await Task.Run(() => VolumetricMeasure(), token);
                //    await Task.Delay(600000, token);   // 7200000 : 2시간
                //}
            }
            catch (Exception ex)
            {
                AddVsnLog($"failed: {ex.Message}");
            }
            finally
            {
                motorizedMeasurementRun = false;
                motorizedMeasurementAbort = false;

                //tbVsnLog.Text = "✅ Volumetric measurement has been stopped.";
                //tbVsnLog.ForeColor = Color.LemonChiffon;
                //tbVsnLog.Font = new Font("맑은 고딕", 9, FontStyle.Regular);
                //tbVsnLog.TextAlign = HorizontalAlignment.Left;
            }
        }

        public Point3d[] mHexapodPivots = new Point3d[3];
        public Point2d mHexapodHplane = new Point2d();  //  TX by degree, TY by degree
        public Point3d[] mPivoterror = new Point3d[3];

        public struct Pivot18D // 앞에 3개는 pivot의 실제 값 뒤에 3개는 dx, dy, dz
        {
            public Point3d Position;
            public Point3d Delta;
            public Point3d First1;
            public Point3d First2;
            public Point3d Second1;
            public Point3d Second2;

            public double[] ToArray()
            {
                return new double[]
                {
                    Position.X, Position.Y, Position.Z,
                    Delta.X, Delta.Y, Delta.Z,
                    First1.X, First1.Y, First1.Z,
                    First2.X, First2.Y, First2.Z,
                    Second1.X, Second1.Y, Second1.Z,
                    Second2.X, Second2.Y, Second2.Z
                };
            }
        }

        public List<Pivot18D> mXPivots = new List<Pivot18D>();
        public List<Pivot18D> mYPivots = new List<Pivot18D>();
        public List<Pivot18D> mZPivots = new List<Pivot18D>();

        public void InitializeHexpodPivot()
        {
            mHexapodPivots[0] = new Point3d(0, 1.439438857, -14.10421867); //  TX PIVOT
            mHexapodPivots[1] = new Point3d(-0.019249611, 0, -14.03564737); //  TY PIVOT
            mHexapodPivots[2] = new Point3d(0.096426953, 0.384410326, 0);  //  TZ PIVOT

        }
        public void LoadHexpodPivots()
        {
            string pivotFile = m__G.m_RootDirectory + "\\DoNotTouch\\Pivot" + camID0 + ".txt";
            if (!File.Exists(pivotFile))
                return;

            StreamReader rr = new StreamReader(pivotFile);
            string lstr = rr.ReadToEnd();
            rr.Close();

            string[] allLines = lstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < 3; i++)
            {
                string[] elements = allLines[i].Split("\t".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                mHexapodPivots[i].X = double.Parse(elements[0]);
                mHexapodPivots[i].Y = double.Parse(elements[1]);
                mHexapodPivots[i].Z = double.Parse(elements[2]);
            }
            if (allLines.Length < 4)
            {
                mCommonPivot.X = (mHexapodPivots[1].X + mHexapodPivots[2].X) / 2;
                mCommonPivot.Y = (mHexapodPivots[2].Y + mHexapodPivots[0].Y) / 2;
                mCommonPivot.Z = (mHexapodPivots[0].Z + mHexapodPivots[1].Z) / 2;
                return;
            }

            string[] commonElements = allLines[4].Split("\t".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
            mCommonPivot.X = double.Parse(commonElements[0]);
            mCommonPivot.Y = double.Parse(commonElements[1]);
            mCommonPivot.Z = double.Parse(commonElements[2]);
        }

        public void VolumetricMeasure()
        {
            int fullCnt = 0;
            LoadScaleNTheta();

            HexapodRotate(0, 0, 0);
            MotorSetPivot(0, 0, 0);

            FindCSHorg();
            for (Axis pivotAxis = Axis.TX; pivotAxis <= Axis.TZ; pivotAxis++)
            {
                if (motorizedMeasurementAbort) return;
                AddVsnLog($"Start to find {pivotAxis} pivot.");
                FindPivot(pivotAxis);
            }
            SavePivots();
            FindCSHorg(true);
            FindFidorg();
            SingleFindMark(true);
            SaveOQCCondition();

            mCalibrationFullData.Clear();
            mGageFullData.Clear();
            mPrismTXTYTZ.Clear();
            mStdevTXTYTZ.Clear();

            mAutoCalibrationIndex = 0;
            int i = 0;
            int imax = mVMPts6d.Length;
            bool IsSave = true;
            bool bPivotChanged = false;
            int LastPivot = 0;

            AddVsnLog("Test Points : " + imax.ToString());

            while (true)
            {
                if (motorizedMeasurementAbort) break;

                MotorXYZ(mVMPts6d[i].X + mCSHorg.X,
                         mVMPts6d[i].Y + mCSHorg.Y,
                         mVMPts6d[i].Z + mCSHorg.Z);

                if (mVMPts6d[i].TX == 0 && mVMPts6d[i].TY == 0 && mVMPts6d[i].TZ == 0)
                {
                    //  (TX, TY, TZ) == (0, 0,0) 이면 Calibration 때와 같은 조건이 되도록 만든다.
                    HexapodRotate(0, 0, 0);
                    MotorSetPivot(0, 0, 0);
                    bPivotChanged = true;
                }
                else
                {
                    if (bPivotChanged == true && LastPivot > 0)
                    {
                        HexapodRotate(0, 0, 0);
                        MotorSetPivot(mHexapodPivots[LastPivot - 1].X, mHexapodPivots[LastPivot - 1].Y, mHexapodPivots[LastPivot - 1].Z);
                        bPivotChanged = false;
                    }
                    HexapodRotate(mVMPts6d[i].TX, mVMPts6d[i].TY, mVMPts6d[i].TZ);
                }
                Thread.Sleep(600);

                IsSave = mVMPts6d[i].pivotAxis == 0 ? true : false;

                if (mVMPts6d[i].pivotAxis > -10)
                {
                    if (mVMPts6d[i].X == 0 && mVMPts6d[i].Y == 0 && mVMPts6d[i].Z == 0)
                    {
                        Console.WriteLine("초기위치");
                    }
                    SingleFindMark(IsSave);
                }

                if (IsSave)
                {
                    fullCnt++;
                }
                else
                {
                    //  다음은 Hexapod 에서만 유효
                    switch (mVMPts6d[i].pivotAxis)
                    {
                        case 1: //  TX pivot
                            HexapodRotate(0, 0, 0);
                            Thread.Sleep(200);
                            MotorSetPivot(mHexapodPivots[0].X, mHexapodPivots[0].Y, mHexapodPivots[0].Z);
                            LastPivot = 1;
                            break;
                        case 2: //  TY pivot
                            HexapodRotate(0, 0, 0);
                            Thread.Sleep(200);
                            MotorSetPivot(mHexapodPivots[1].X, mHexapodPivots[1].Y, mHexapodPivots[1].Z);
                            LastPivot = 2;
                            break;
                        case 3: //  TZ pivot
                            HexapodRotate(0, 0, 0);
                            Thread.Sleep(200);
                            MotorSetPivot(mHexapodPivots[2].X, mHexapodPivots[2].Y, mHexapodPivots[2].Z);
                            LastPivot = 3;
                            break;
                        default:
                            break;
                    }
                }

                i++;
                if (i >= imax) break;
            }

            string fileName = m__G.m_RootDirectory + "\\DoNotTouch\\Admin\\";
            double[][] stabilizedData = mCalibrationFullData.ToArray();  //  um, min

            double[] lProbePrismTXTYTZ = new double[3];
            double[] lErrorPrismTXTYTZ = new double[3];

            StreamWriter lwr = null;
            DateTime lnow = DateTime.Now;
            try
            {
                lwr = new StreamWriter(fileName + "VolumetrixMeasure" + fullCnt.ToString() + "_" + m__G.mCamID0 + "_" + lnow.ToString("yyMMddHH") + ".csv");
            }
            catch (Exception e)
            {
                lwr = new StreamWriter(fileName + "VolumetrixMeasure" + fullCnt.ToString() + "_" + m__G.mCamID0 + "_" + lnow.ToString("hhmmss") + ".csv");
            }

            if (!m__G.m_bPrismCS)
                lwr.WriteLine("#,X,Y,Z,TX,TY,TZ,X1,Y1,X2,Y2,X3,Y3,X4,Y4,X5,Y5,pX,pY,pZ,pTX,pTY,pTZ,eX,eY,eZ,eTX,eTY,eTZ");
            else
                lwr.WriteLine("#,X,Y,Z,TX,TY,TZ,X1,Y1,X2,Y2,X3,Y3,X4,Y4,X5,Y5,pX,pY,pZ,pTX,pTY,pTZ,eX,eY,eZ,eTX,eTY,eTZ,prismTX,prismTY,prismTZ,pprismTX,pprismTY,pprismTZ,epTX,epTY,epTZ,stdTX,stdTY,stdTZ,stdpTX,stdpTY,stdpTZ"); //, ,pTY1_0,pTY2_0,pTY1_1,pTY2_1,pTY1_2,TY2_2,pZ_1,pZ2_2,pTX_0,pTX_1,pTX_2");



            for (i = 0; i < fullCnt; i++)
            {
                string slstr = i.ToString() + ",";

                for (int j = 0; j < 22; j++)
                {
                    slstr += stabilizedData[i][j].ToString("F5") + ",";  //  stablizedData[i][19 ~ 21] Probe TX, TY, TZ 가 radian 으로 제공될 때
                }

                // 오차
                slstr += (stabilizedData[i][0] - stabilizedData[i][16]).ToString("F5") + "," +
                         (stabilizedData[i][1] - stabilizedData[i][17]).ToString("F5") + "," +
                         (stabilizedData[i][2] - stabilizedData[i][18]).ToString("F5") + "," +
                         (stabilizedData[i][3] - stabilizedData[i][19]).ToString("F5") + "," +
                         (stabilizedData[i][4] - stabilizedData[i][20]).ToString("F5") + "," +
                         (stabilizedData[i][5] - stabilizedData[i][21]).ToString("F5") + ",";

                if (m__G.m_bPrismCS)
                {
                    lProbePrismTXTYTZ = MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(stabilizedData[i][19], stabilizedData[i][20], stabilizedData[i][21], true, true);
                    lProbePrismTXTYTZ[1] = stabilizedData[i][19];   //  PrismTY == ProbeTX

                    lErrorPrismTXTYTZ[0] = mPrismTXTYTZ[i][0] - lProbePrismTXTYTZ[0];
                    lErrorPrismTXTYTZ[1] = mPrismTXTYTZ[i][1] - lProbePrismTXTYTZ[1];  //  CSH_Prism_TY - Probe_TX
                    lErrorPrismTXTYTZ[2] = mPrismTXTYTZ[i][2] - lProbePrismTXTYTZ[2];

                    slstr += mPrismTXTYTZ[i][0].ToString("F5") + "," + mPrismTXTYTZ[i][1].ToString("F5") + "," + mPrismTXTYTZ[i][2].ToString("F5") + "," +
                             lProbePrismTXTYTZ[0].ToString("F5") + "," + lProbePrismTXTYTZ[1].ToString("F5") + "," + lProbePrismTXTYTZ[2].ToString("F5") + "," +
                             lErrorPrismTXTYTZ[0].ToString("F5") + "," + lErrorPrismTXTYTZ[1].ToString("F5") + "," + lErrorPrismTXTYTZ[2].ToString("F5") + "," +
                             mStdevTXTYTZ[i][0].ToString("F5") + "," + mStdevTXTYTZ[i][1].ToString("F5") + "," + mStdevTXTYTZ[i][2].ToString("F5") + "," +
                             mStdevTXTYTZ[i][3].ToString("F5") + "," + mStdevTXTYTZ[i][4].ToString("F5") + "," + mStdevTXTYTZ[i][5].ToString("F5") + ",";
                }

                lwr.WriteLine(slstr);
            }
            lwr.Close();
        }

        public void ClearHexapodPivots()
        {
            mHexapodPivots[0] = new Point3d(0, 0, -14000);
            mHexapodPivots[1] = new Point3d(0, 0, -14000);
            mHexapodPivots[2] = new Point3d(0, 0, -14000);
        }

        public Point3d FindPivot(Axis axis)
        {

            mHexapodPivots[(int)axis - 3] = new Point3d(0, 0, -14000);
            if ( axis == Axis.TY )
                mHexapodPivots[(int)axis - 3] = new Point3d(0, 0, mHexapodPivots[0].Z);
            if (axis == Axis.TZ)
                mHexapodPivots[(int)axis - 3] = new Point3d(mHexapodPivots[1].X, mHexapodPivots[0].Y, -14000);

            MotorSetSpeed6D(SpeedLevel.Normal);
            MotorMoveHome6D();
            HexapodRotate(0, 0, 0);
            MotorSetPivot(0, 0, 0);

            Thread.Sleep(400);
            manualLED = true;
            m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
            m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
            Thread.Sleep(50);
            SingleFindMark(true);

            Point3d lPivot = new Point3d();

            double[] orgPos = MotorCurPos6D();
            double[] tagetPos;

            double angle;
            double dx = 0;
            double dy = 0;
            double dz = 0;

            double[] Xref = new double[2];
            double[] X0 = new double[2];
            double[] X1 = new double[2];
            double[,] RX = new double[2, 2];
            double[] RX0_X1 = new double[2];
            double[] resPivot = new double[2];

            int itrCnt = 0;

            switch (axis) //  X axis
            {
                case Axis.TX:


                    mPivoterror[0] = new Point3d(0, 0, 0); //differential reset for Tx

                    //tagetPos = new double[5] { -155, -150, 0, 150, 0 };   //  min   //  Probe 비대칭성때문에 임시로 범위조정함 160 이상 측정 불가.

                    mXPivots.Clear();

                    while (itrCnt++ < 10)
                    {
                        if (motorizedMeasurementAbort)
                        {
                            AddVsnLog("Pivot Finding Stopped by User");
                            break;
                        }
                        MotorSetPivot(mHexapodPivots[0].X, mHexapodPivots[0].Y, mHexapodPivots[0].Z);   // Pivot (0,0,-14000)에서 시작  
                        mCalibrationFullData.Clear();
                        mGageFullData.Clear();

                        if (itrCnt < 2)
                        {
                            // 260320
                            // 284 Head: Probe 비대칭성때문에 임시로 범위조정함 160 이상 측정 불가.
                            // 289 Head: Probe 200까지 측정 가능 (초점 거리 차이로 스테이지의 Z위치(Head)가 284보다 아래라  Probe TY1 TY2 Stroke 이내)
                            tagetPos = new double[5] { -155, -150, 0, 150, 0 };   //  min  
                        }
                        else
                        {
                            tagetPos = new double[5] { -165, -160, 0, 160, 0 };
                        }


                        for (int i = 0; i < 5; i++)
                        {
                            MotorMoveAbsAxis(Axis.TX, orgPos[3] + tagetPos[i]);
                            if (i > 0 && i < 4)
                            {
                                Thread.Sleep(400);
                            }
                            SingleFindMarkWithoutProbe(true);
                            // 임시 디버깅 저장
                            string imgFilePath = $"C:\\CSHTest\\Result\\Pivot\\{Axis.TX}\\{itrCnt}_{tagetPos[i]}.bmp";
                            string dir = Path.GetDirectoryName(imgFilePath);

                            if (!string.IsNullOrEmpty(dir))
                            {
                                Directory.CreateDirectory(dir);
                            }
                            m__G.oCam[0].SaveSourceImage(0, imgFilePath);
                        }

                        dy = mCalibrationFullData[3][1] - mCalibrationFullData[1][1];
                        dz = mCalibrationFullData[3][2] - mCalibrationFullData[1][2];

                        var row1 = mCalibrationFullData[1];
                        var p1 = new Point3d(row1[0], row1[1], row1[2]);
                        var p1t = new Point3d(row1[3], row1[4], row1[5]);
                        var row2 = mCalibrationFullData[3];
                        var p2 = new Point3d(row2[0], row2[1], row2[2]);
                        var p2t = new Point3d(row2[3], row2[4], row2[5]);


                        mXPivots.Add(new Pivot18D
                        {
                            Position = mHexapodPivots[0],
                            Delta = new Point3d(dx, dy, dz),
                            First1 = p1,
                            First2 = p1t,
                            Second1 = p2,
                            Second2 = p2t
                        });

                        AddVsnLog($"itr:{itrCnt}\tdy:{dy:F3}\tdz:{dz:F3}");
                        if (Math.Abs(dy) < 0.2 && Math.Abs(dz) < 0.2)
                        {
                            mPivoterror[0].Y = dy;
                            mPivoterror[0].Z = dz;
                            break;
                        }
                        else if (itrCnt == 10 && (Math.Abs(dy) >= 0.2 || Math.Abs(dz) >= 0.2)) // 260315 Pivot이 10회 안에도 수렴안하면 test stop
                        {
                            //motorizedMeasurementAbort = true;
                            AddVsnLog($"dx:{dx:F3}\tdz:{dz:F3}\tPivot Finding Failed");

                            break;
                        }
                        ///////////////////////////////////////////////////////////////////
                        ///
                        Xref[0] = mCalibrationFullData[2][1];
                        Xref[1] = -mCalibrationFullData[2][2];

                        // Pivot XA 계산 
                        //angle = mCalibrationFullData[3][19] - mCalibrationFullData[1][19];  //  min // Probe TX
                        angle = mCalibrationFullData[3][3] - mCalibrationFullData[1][3];  //  min // Probe TX


                        X0[0] = mCalibrationFullData[1][1]; //  Y pos um
                        X0[1] = -mCalibrationFullData[1][2]; //  Z pos um

                        X1[0] = mCalibrationFullData[3][1]; //  Y pos um
                        X1[1] = -mCalibrationFullData[3][2]; //  Z pos um

                        m__G.mFAL.mFZM.RotationZ2x2(angle * MIN_To_RAD, ref RX);  //  2차원 회전행렬
                        m__G.mFAL.mFZM.MatrixCross(ref RX, ref X0, ref RX0_X1, 2);

                        RX0_X1[0] -= X1[0];
                        RX0_X1[1] -= X1[1];

                        RX[0, 0] -= 1;
                        RX[1, 1] -= 1;

                        m__G.mFAL.mFZM.InverseU(ref RX, 2);
                        m__G.mFAL.mFZM.MatrixCross(ref RX, ref RX0_X1, ref resPivot, 2);

                        //lPivot.Y = mHexapodPivots[0].Y - (resPivot[0] - X0[0]);
                        //lPivot.Z = mHexapodPivots[0].Z + (resPivot[1] - X0[1]);

                        lPivot.Y = mHexapodPivots[0].Y - (resPivot[0] - Xref[0]);
                        lPivot.Z = mHexapodPivots[0].Z + (resPivot[1] - Xref[1]);

                        ///////////////////////////////////////////////////////////////////
                        ///

                        // Pivto XA 계산 
                        //angle = mCalibrationFullData[2][19] - mCalibrationFullData[1][19];  //  min
                        angle = mCalibrationFullData[2][3] - mCalibrationFullData[1][3];  //  min

                        X0[0] = mCalibrationFullData[1][1]; //  Y pos um
                        X0[1] = -mCalibrationFullData[1][2]; //  Z pos um
                        X1[0] = mCalibrationFullData[2][1]; //  Y pos um
                        X1[1] = -mCalibrationFullData[2][2]; //  Z pos um

                        m__G.mFAL.mFZM.RotationZ2x2(angle * MIN_To_RAD, ref RX);
                        m__G.mFAL.mFZM.MatrixCross(ref RX, ref X0, ref RX0_X1, 2);

                        RX0_X1[0] -= X1[0];
                        RX0_X1[1] -= X1[1];

                        RX[0, 0] -= 1;
                        RX[1, 1] -= 1;

                        m__G.mFAL.mFZM.InverseU(ref RX, 2);
                        m__G.mFAL.mFZM.MatrixCross(ref RX, ref RX0_X1, ref resPivot, 2);

                        //lPivot.Y = mHexapodPivots[0].Y - (resPivot[0] - X0[0]);
                        //lPivot.Z = mHexapodPivots[0].Z + (resPivot[1] - X0[1]);

                        lPivot.Y += mHexapodPivots[0].Y - (resPivot[0] - Xref[0]);
                        lPivot.Z += mHexapodPivots[0].Z + (resPivot[1] - Xref[1]);

                        ///////////////////////////////////////////////////////////////////
                        ///

                        // Pivto XA 계산 
                        //angle = mCalibrationFullData[3][19] - mCalibrationFullData[2][19];  //  min
                        angle = mCalibrationFullData[3][3] - mCalibrationFullData[2][3];  //  min

                        X0[0] = mCalibrationFullData[2][1]; //  Y pos um
                        X0[1] = -mCalibrationFullData[2][2]; //  Z pos um

                        X1[0] = mCalibrationFullData[3][1]; //  Y pos um
                        X1[1] = -mCalibrationFullData[3][2]; //  Z pos um

                        m__G.mFAL.mFZM.RotationZ2x2(angle * MIN_To_RAD, ref RX);  //  
                        m__G.mFAL.mFZM.MatrixCross(ref RX, ref X0, ref RX0_X1, 2);

                        RX0_X1[0] -= X1[0];
                        RX0_X1[1] -= X1[1];

                        RX[0, 0] -= 1;
                        RX[1, 1] -= 1;

                        m__G.mFAL.mFZM.InverseU(ref RX, 2);
                        m__G.mFAL.mFZM.MatrixCross(ref RX, ref RX0_X1, ref resPivot, 2);

                        //lPivot.Y = mHexapodPivots[0].Y - (resPivot[0] - X0[0]);
                        //lPivot.Z = mHexapodPivots[0].Z + (resPivot[1] - X0[1]);

                        lPivot.Y += mHexapodPivots[0].Y - (resPivot[0] - Xref[0]);
                        lPivot.Z += mHexapodPivots[0].Z + (resPivot[1] - Xref[1]);

                        mHexapodPivots[0] = new Point3d(0, lPivot.Y / 3, lPivot.Z / 3); // 250616
                        mHexapodPivots[0].X = Math.Abs(mHexapodPivots[0].X) > 4000 ? 4000 * Math.Sign(mHexapodPivots[0].X) : mHexapodPivots[0].X;
                        mHexapodPivots[0].Y = Math.Abs(mHexapodPivots[0].Y) > 4000 ? 4000 * Math.Sign(mHexapodPivots[0].Y) : mHexapodPivots[0].Y;

                        ///////////////////////////////////////////////////////////////////
                        //
                        //  출발 피봇이 가까와지니 오차가 줄어들기는 함.
                        //  1회차에서 
                        //  Y 는 7.6% 과보정
                        //  Z 는 8.1% 미보정
                    }
                    break;
                case Axis.TY:

                    mPivoterror[1] = new Point3d(0, 0, 0); //differential reset for Ty

                    tagetPos = new double[5] { -175, -170, 0, 170, 0 };   //  min
                    mYPivots.Clear();

                    while (itrCnt++ < 10)
                    {
                        if (motorizedMeasurementAbort)
                        {
                            AddVsnLog("Pivot Finding Stopped by User");
                            break;
                        }
                        MotorSetPivot(mHexapodPivots[1].X, mHexapodPivots[1].Y, mHexapodPivots[1].Z);
                        mCalibrationFullData.Clear();
                        mGageFullData.Clear();

                        for (int i = 0; i < 5; i++)
                        {
                            MotorMoveAbsAxis(Axis.TY, orgPos[4] + tagetPos[i]);
                            if (i > 0 && i < 4)
                            {
                                Thread.Sleep(400);
                            }
                            SingleFindMarkWithoutProbe(true);
                            string imgFilePath = $"C:\\CSHTest\\Result\\Pivot\\{Axis.TY}\\{itrCnt}_{tagetPos[i]}.bmp";
                            string dir = Path.GetDirectoryName(imgFilePath);

                            if (!string.IsNullOrEmpty(dir))
                            {
                                Directory.CreateDirectory(dir);
                            }
                            m__G.oCam[0].SaveSourceImage(0, imgFilePath);
                        }

                        dx = mCalibrationFullData[3][0] - mCalibrationFullData[1][0];
                        dz = mCalibrationFullData[3][2] - mCalibrationFullData[1][2];

                        var row1 = mCalibrationFullData[1];
                        var p1 = new Point3d(row1[0], row1[1], row1[2]);
                        var p1t = new Point3d(row1[3], row1[4], row1[5]);
                        var row2 = mCalibrationFullData[3];
                        var p2 = new Point3d(row2[0], row2[1], row2[2]);
                        var p2t = new Point3d(row2[3], row2[4], row2[5]);


                        mYPivots.Add(new Pivot18D
                        {
                            Position = mHexapodPivots[1],
                            Delta = new Point3d(dx, dy, dz),
                            First1 = p1,
                            First2 = p1t,
                            Second1 = p2,
                            Second2 = p2t
                        });


                        AddVsnLog($"itr:{itrCnt}\tdx:{dx:F3}\tdz:{dz:F3}");
                        if (Math.Abs(dx) < 0.2 && Math.Abs(dz) < 0.2)
                        {
                            mPivoterror[1].X = dx;
                            mPivoterror[1].Z = dz;
                            break;
                        }
                        else if (itrCnt == 10 && (Math.Abs(dx) >= 0.2 || Math.Abs(dz) >= 0.2)) // 260315 Pivot이 10회 안에도 수렴안하면 test stop
                        {
                            //motorizedMeasurementAbort = true;
                            AddVsnLog($"dx:{dx:F3}\tdz:{dz:F3}\tPivot Finding Failed");

                            break;
                        }

                        ///////////////////////////////////////////////////////////////////
                        ///
                        Xref[0] = -mCalibrationFullData[2][0];
                        Xref[1] = -mCalibrationFullData[2][2];

                        // XA 계산 및 출력
                        //angle = mCalibrationFullData[3][20] - mCalibrationFullData[1][20];  //  min
                        angle = mCalibrationFullData[3][4] - mCalibrationFullData[1][4];  //  min

                        X0[0] = -mCalibrationFullData[1][0]; //  X pos um
                        X0[1] = -mCalibrationFullData[1][2]; //  Z pos um

                        X1[0] = -mCalibrationFullData[3][0]; //  X pos um
                        X1[1] = -mCalibrationFullData[3][2]; //  Z pos um

                        m__G.mFAL.mFZM.RotationZ2x2(angle * MIN_To_RAD, ref RX);
                        m__G.mFAL.mFZM.MatrixCross(ref RX, ref X0, ref RX0_X1, 2);

                        RX0_X1[0] -= X1[0];
                        RX0_X1[1] -= X1[1];

                        RX[0, 0] -= 1;
                        RX[1, 1] -= 1;

                        m__G.mFAL.mFZM.InverseU(ref RX, 2);
                        m__G.mFAL.mFZM.MatrixCross(ref RX, ref RX0_X1, ref resPivot, 2);

                        //lPivot.X = mHexapodPivots[1].X + (resPivot[0] - X0[0]);
                        //lPivot.Z = mHexapodPivots[1].Z + (resPivot[1] - X0[1]);

                        lPivot.X = mHexapodPivots[1].X + (resPivot[0] - Xref[0]);
                        lPivot.Z = mHexapodPivots[1].Z + (resPivot[1] - Xref[1]);

                        ///////////////////////////////////////////////////////////////////
                        ///

                        // XA 계산 및 출력
                        //angle = mCalibrationFullData[2][20] - mCalibrationFullData[1][20];  //  min
                        angle = mCalibrationFullData[2][4] - mCalibrationFullData[1][4];  //  min

                        X0[0] = -mCalibrationFullData[1][0]; //  X pos um
                        X0[1] = -mCalibrationFullData[1][2]; //  Z pos um

                        X1[0] = -mCalibrationFullData[2][0]; //  X pos um
                        X1[1] = -mCalibrationFullData[2][2]; //  Z pos um

                        m__G.mFAL.mFZM.RotationZ2x2(angle * MIN_To_RAD, ref RX);
                        m__G.mFAL.mFZM.MatrixCross(ref RX, ref X0, ref RX0_X1, 2);

                        RX0_X1[0] -= X1[0];
                        RX0_X1[1] -= X1[1];

                        RX[0, 0] -= 1;
                        RX[1, 1] -= 1;

                        m__G.mFAL.mFZM.InverseU(ref RX, 2);
                        m__G.mFAL.mFZM.MatrixCross(ref RX, ref RX0_X1, ref resPivot, 2);

                        //lPivot.X = mHexapodPivots[1].X + (resPivot[0] - X0[0]);
                        //lPivot.Z = mHexapodPivots[1].Z + (resPivot[1] - X0[1]);

                        lPivot.X += mHexapodPivots[1].X + (resPivot[0] - Xref[0]);
                        lPivot.Z += mHexapodPivots[1].Z + (resPivot[1] - Xref[1]);

                        ///////////////////////////////////////////////////////////////////
                        ///

                        // XA 계산 및 출력
                        //angle = mCalibrationFullData[3][20] - mCalibrationFullData[2][20];  //  min
                        angle = mCalibrationFullData[3][4] - mCalibrationFullData[2][4];  //  min

                        X0[0] = -mCalibrationFullData[2][0]; //  X pos um
                        X0[1] = -mCalibrationFullData[2][2]; //  Z pos um

                        X1[0] = -mCalibrationFullData[3][0]; //  X pos um
                        X1[1] = -mCalibrationFullData[3][2]; //  Z pos um

                        m__G.mFAL.mFZM.RotationZ2x2(angle * MIN_To_RAD, ref RX);
                        m__G.mFAL.mFZM.MatrixCross(ref RX, ref X0, ref RX0_X1, 2);

                        RX0_X1[0] -= X1[0];
                        RX0_X1[1] -= X1[1];

                        RX[0, 0] -= 1;
                        RX[1, 1] -= 1;

                        m__G.mFAL.mFZM.InverseU(ref RX, 2);
                        m__G.mFAL.mFZM.MatrixCross(ref RX, ref RX0_X1, ref resPivot, 2);

                        //lPivot.X = mHexapodPivots[1].X + (resPivot[0] - X0[0]);
                        //lPivot.Z = mHexapodPivots[1].Z + (resPivot[1] - X0[1]);

                        lPivot.X += mHexapodPivots[1].X + (resPivot[0] - Xref[0]);
                        lPivot.Z += mHexapodPivots[1].Z + (resPivot[1] - Xref[1]);

                        mHexapodPivots[1] = new Point3d(lPivot.X / 3, 0, lPivot.Z / 3);
                        mHexapodPivots[1].X = Math.Abs(mHexapodPivots[1].X) > 4000 ? 4000 * Math.Sign(mHexapodPivots[1].X) : mHexapodPivots[1].X;
                        mHexapodPivots[1].Y = Math.Abs(mHexapodPivots[1].Y) > 4000 ? 4000 * Math.Sign(mHexapodPivots[1].Y) : mHexapodPivots[1].Y;
                    }
                    break;
                case Axis.TZ:

                    mPivoterror[2] = new Point3d(0, 0, 0); //differential reset for Tz
                    tagetPos = new double[5] { -185, -180, 0, 180, 0 };   //  min
                    mZPivots.Clear();


                    while (itrCnt++ < 10)
                    {
                        if (motorizedMeasurementAbort)
                        {
                            AddVsnLog("Pivot Finding Stopped by User");
                            break;
                        }
                        MotorSetPivot(mHexapodPivots[2].X, mHexapodPivots[2].Y, mHexapodPivots[2].Z);
                        mCalibrationFullData.Clear();
                        mGageFullData.Clear();

                        for (int i = 0; i < 5; i++)
                        {
                            MotorMoveAbsAxis(Axis.TZ, orgPos[5] + tagetPos[i]);
                            if (i > 0 && i < 4)
                            {
                                Thread.Sleep(400);
                            }
                            SingleFindMarkWithoutProbe(true);
                            string imgFilePath = $"C:\\CSHTest\\Result\\Pivot\\{Axis.TZ}\\{itrCnt}_{tagetPos[i]}.bmp";
                            string dir = Path.GetDirectoryName(imgFilePath);

                            if (!string.IsNullOrEmpty(dir))
                            {
                                Directory.CreateDirectory(dir);
                            }
                            m__G.oCam[0].SaveSourceImage(0, imgFilePath);

                        }

                        dx = mCalibrationFullData[3][0] - mCalibrationFullData[1][0];
                        dy = mCalibrationFullData[3][1] - mCalibrationFullData[1][1];

                        var row1 = mCalibrationFullData[1];
                        var p1 = new Point3d(row1[0], row1[1], row1[2]);
                        var p1t = new Point3d(row1[3], row1[4], row1[5]);
                        var row2 = mCalibrationFullData[3];
                        var p2 = new Point3d(row2[0], row2[1], row2[2]);
                        var p2t = new Point3d(row2[3], row2[4], row2[5]);


                        mZPivots.Add(new Pivot18D
                        {
                            Position = mHexapodPivots[2],
                            Delta = new Point3d(dx, dy, dz),
                            First1 = p1,
                            First2 = p1t,
                            Second1 = p2,
                            Second2 = p2t
                        });


                        AddVsnLog($"itr:{itrCnt}\tdx:{dx:F3}\tdy:{dy:F3}");
                        if (Math.Abs(dx) < 0.2 && Math.Abs(dy) < 0.2)
                        {
                            mPivoterror[2].X = dx;
                            mPivoterror[2].Y = dy;
                            break;
                        }
                        else if (itrCnt == 10 && (Math.Abs(dx) >= 0.2 || Math.Abs(dy) >= 0.2)) // 260315 Pivot이 10회 안에도 수렴안하면 test stop
                        {
                            //motorizedMeasurementAbort = true;
                            AddVsnLog($"dx:{dx:F3}\tdz:{dz:F3}\tPivot Finding Failed");

                            break;
                        }

                        ///////////////////////////////////////////////////////////////////
                        ///

                        Xref[0] = -mCalibrationFullData[2][0];
                        Xref[1] = mCalibrationFullData[2][1];

                        // XA 계산 및 출력
                        //angle = mCalibrationFullData[3][21] - mCalibrationFullData[1][21];  //  min
                        angle = mCalibrationFullData[3][5] - mCalibrationFullData[1][5];  //  min

                        X0[0] = -mCalibrationFullData[1][0]; //  X pos   um
                        X0[1] = mCalibrationFullData[1][1]; //  Y pos   um

                        X1[0] = -mCalibrationFullData[3][0]; //  X pos   um
                        X1[1] = mCalibrationFullData[3][1]; //  Y pos   um

                        m__G.mFAL.mFZM.RotationZ2x2(angle * MIN_To_RAD, ref RX);
                        m__G.mFAL.mFZM.MatrixCross(ref RX, ref X0, ref RX0_X1, 2);

                        RX0_X1[0] -= X1[0];
                        RX0_X1[1] -= X1[1];

                        RX[0, 0] -= 1;
                        RX[1, 1] -= 1;

                        m__G.mFAL.mFZM.InverseU(ref RX, 2);
                        m__G.mFAL.mFZM.MatrixCross(ref RX, ref RX0_X1, ref resPivot, 2);

                        //lPivot.X = mHexapodPivots[2].X + (resPivot[0] - X0[0]); //  dy 에 영향 준다.
                        //lPivot.Y = mHexapodPivots[2].Y - (resPivot[1] - X0[1]); //  dx 에 영향 준다.

                        lPivot.X = mHexapodPivots[2].X + (resPivot[0] - Xref[0]); //  dy 에 영향 준다.
                        lPivot.Y = mHexapodPivots[2].Y - (resPivot[1] - Xref[1]); //  dx 에 영향 준다.

                        ///////////////////////////////////////////////////////////////////
                        ///

                        // XA 계산 및 출력
                        //angle = mCalibrationFullData[2][21] - mCalibrationFullData[1][21];  //  min
                        angle = mCalibrationFullData[3][5] - mCalibrationFullData[1][5];  //  min

                        X0[0] = -mCalibrationFullData[1][0]; //  X pos   um
                        X0[1] = mCalibrationFullData[1][1]; //  Y pos   um

                        X1[0] = -mCalibrationFullData[2][0]; //  X pos   um
                        X1[1] = mCalibrationFullData[2][1]; //  Y pos   um

                        m__G.mFAL.mFZM.RotationZ2x2(angle * MIN_To_RAD, ref RX);
                        m__G.mFAL.mFZM.MatrixCross(ref RX, ref X0, ref RX0_X1, 2);

                        RX0_X1[0] -= X1[0];
                        RX0_X1[1] -= X1[1];

                        RX[0, 0] -= 1;
                        RX[1, 1] -= 1;

                        m__G.mFAL.mFZM.InverseU(ref RX, 2);
                        m__G.mFAL.mFZM.MatrixCross(ref RX, ref RX0_X1, ref resPivot, 2);

                        //lPivot.X = mHexapodPivots[2].X + (resPivot[0] - X0[0]); //  dy 에 영향 준다.
                        //lPivot.Y = mHexapodPivots[2].Y - (resPivot[1] - X0[1]); //  dx 에 영향 준다.

                        lPivot.X += mHexapodPivots[2].X + (resPivot[0] - Xref[0]); //  dy 에 영향 준다.
                        lPivot.Y += mHexapodPivots[2].Y - (resPivot[1] - Xref[1]); //  dx 에 영향 준다.

                        ///////////////////////////////////////////////////////////////////
                        ///

                        // XA 계산 및 출력
                        //angle = mCalibrationFullData[3][21] - mCalibrationFullData[2][21];  //  min
                        angle = mCalibrationFullData[3][5] - mCalibrationFullData[1][5];  //  min

                        X0[0] = -mCalibrationFullData[2][0]; //  X pos   um
                        X0[1] = mCalibrationFullData[2][1]; //  Y pos   um

                        X1[0] = -mCalibrationFullData[3][0]; //  X pos   um
                        X1[1] = mCalibrationFullData[3][1]; //  Y pos   um

                        m__G.mFAL.mFZM.RotationZ2x2(angle * MIN_To_RAD, ref RX);
                        m__G.mFAL.mFZM.MatrixCross(ref RX, ref X0, ref RX0_X1, 2);

                        RX0_X1[0] -= X1[0];
                        RX0_X1[1] -= X1[1];

                        RX[0, 0] -= 1;
                        RX[1, 1] -= 1;

                        m__G.mFAL.mFZM.InverseU(ref RX, 2);
                        m__G.mFAL.mFZM.MatrixCross(ref RX, ref RX0_X1, ref resPivot, 2);

                        //lPivot.X = mHexapodPivots[2].X + (resPivot[0] - X0[0]); //  dy 에 영향 준다.
                        //lPivot.Y = mHexapodPivots[2].Y - (resPivot[1] - X0[1]); //  dx 에 영향 준다.

                        lPivot.X += mHexapodPivots[2].X + (resPivot[0] - Xref[0]); //  dy 에 영향 준다.
                        lPivot.Y += mHexapodPivots[2].Y - (resPivot[1] - Xref[1]); //  dx 에 영향 준다.

                        mHexapodPivots[2] = new Point3d(lPivot.X / 3, lPivot.Y / 3, -14000);
                        mHexapodPivots[2].X = Math.Abs(mHexapodPivots[2].X) > 4000 ? 4000 * Math.Sign(mHexapodPivots[2].X) : mHexapodPivots[2].X;
                        mHexapodPivots[2].Y = Math.Abs(mHexapodPivots[2].Y) > 4000 ? 4000 * Math.Sign(mHexapodPivots[2].Y) : mHexapodPivots[2].Y;

                        ///////////////////////////////////////////////////////////////////
                    }
                    break;
                default:
                    break;
            }
            m__G.fGraph.mDriverIC.SetLEDpower(1, 0);
            m__G.fGraph.mDriverIC.SetLEDpower(2, 0);

            lPivot = mHexapodPivots[(int)axis - 3];

            // 피봇 초기화
            HexapodRotate(0, 0, 0);
            MotorSetPivot(0, 0, 0);

            return lPivot;
        }

        private void button15_Click(object sender, EventArgs e)
        {
            if (motorizedMeasurementAbort) return;
            motorizedMeasurementAbort = true;
            AddVsnLog($"Stop V-measure");
            
            volumetricCts?.Cancel();
            //tbVsnLog.Text = "✅ Volumetric measurement is stopping...";
            //tbVsnLog.ForeColor = Color.LemonChiffon;
            //tbVsnLog.Font = new Font("맑은 고딕", 9, FontStyle.Regular);
            //tbVsnLog.TextAlign = HorizontalAlignment.Left;
        }

        public VolumetricTP[] Generate3dTrajectory(double pitchX, double pitchY, double pitchZ, double xFullRange, double yFullRange, double zFullRange)
        {
            //  xFullRange ~ yFullRange 이고 pitchX ~ pitchY 인 경우
            //  회오리 궤적

            List<VolumetricTP> pList = new List<VolumetricTP>();
            int m = (int)((zFullRange / 2) / pitchZ);
            int nxMax = (int)((xFullRange / 2) / pitchX);
            int nyMax = (int)((yFullRange / 2) / pitchY);

            double residueX = xFullRange - 2 * nxMax * pitchX;
            int yinterval = (int)(yFullRange / pitchY + 0.01);

            for (int j = -m; j <= m; j++)
            {
                VolumetricTP p0 = new VolumetricTP(0, 0, j * pitchZ);
                pList.Add(p0);
                if (mAutoFullRange > 0)
                {
                    pitchY = 2 * (1900 - (Math.Abs(p0.Pt.Z / 100) - 240) / 0.8391 - 120) / yinterval;
                }

                for (int k = 1; k <= nxMax; k++)
                {
                    int nx = k;
                    int ny = k;

                    for (int i = 0; i < ny; i++)
                    {
                        VolumetricTP p = new VolumetricTP(nx * pitchX, i * pitchY, j * pitchZ);
                        pList.Add(p);
                    }

                    for (int i = nx; i > -nx; i--)
                    {
                        VolumetricTP p = new VolumetricTP(i * pitchX, ny * pitchY, j * pitchZ);
                        pList.Add(p);
                    }

                    for (int i = ny; i > -ny; i--)
                    {
                        VolumetricTP p = new VolumetricTP(-nx * pitchX, i * pitchY, j * pitchZ);
                        pList.Add(p);
                    }

                    for (int i = -nx; i < nx; i++)
                    {
                        VolumetricTP p = new VolumetricTP(i * pitchX, -ny * pitchY, j * pitchZ);
                        pList.Add(p);
                    }

                    for (int i = -ny; i < 0; i++)
                    {
                        VolumetricTP p = new VolumetricTP(nx * pitchX, i * pitchY, j * pitchZ);
                        pList.Add(p);

                    }
                }
                VolumetricTP pOld = pList[pList.Count - 1];
                VolumetricTP p1 = new VolumetricTP(0.75 * pOld.Pt.X, 0.75 * pOld.Pt.Y, 0.75 * pOld.Pt.Z + pitchZ / 4, false);
                VolumetricTP p2 = new VolumetricTP(0.50 * pOld.Pt.X, 0.50 * pOld.Pt.Y, 0.50 * pOld.Pt.Z + pitchZ / 2, false);
                VolumetricTP p3 = new VolumetricTP(0.25 * pOld.Pt.X, 0.25 * pOld.Pt.Y, 0.25 * pOld.Pt.Z + 0.75 * pitchZ, false);
                pList.Add(p1);
                pList.Add(p2);
                pList.Add(p3);
            }

            //double[] x = new double[pList.Count];
            //double[] y = new double[pList.Count];
            //double[] z = new double[pList.Count];
            //for (int i = 0; i < pList.Count; i++)
            //{
            //    x[i] = pList[i].X;
            //    y[i] = pList[i].Y;
            //    z[i] = pList[i].Z;
            //}
            return pList.ToArray();
        }

        private void btnMoveTo_Click(object sender, EventArgs e)
        {
            double x = double.Parse(tbXrange.Text);
            double y = double.Parse(tbYrange.Text);
            double z = double.Parse(tbZrange.Text);
            double tx = double.Parse(tbTXrange.Text);
            double ty = double.Parse(tbTYrange.Text);
            double tz = double.Parse(tbTZrange.Text);
            MotorSetPivot(0, 0, 0);
            if (rbFromOrg.Checked)
            {
                MotorMoveHome6D();
            }
            else
            {
                if (LoadOQCcondition())
                {
                    MotorMoveAbs6D(mCSHorg.X, mCSHorg.Y, mCSHorg.Z, 0, 0, 0);
                }
                else
                {
                    AddVsnLog("OQCcondition File could not be loaded.");
                }
            }

            Thread.Sleep(100);

            double[] orgPos = MotorCurPos6D();

            MotorXYZ(x + orgPos[0], y + orgPos[1], z + orgPos[2]);
            HexapodRotate(tx + orgPos[3], ty + orgPos[4], tz + orgPos[5]);

            //MotorMoveAbs6D(x + orgPos[0],
            //               y + orgPos[1],
            //               z + orgPos[2],
            //            tx + orgPos[3],
            //            ty + orgPos[4],
            //            tz + orgPos[5]);
        }

        private void rbCalTX_CheckedChanged(object sender, EventArgs e)
        {
            tbMaxStroke.Text = "160"; //210
        }

        private void rbCalTY_CheckedChanged(object sender, EventArgs e)
        {
            tbMaxStroke.Text = "200";//"240";
        }

        private void rbCalTZ_CheckedChanged(object sender, EventArgs e)
        {
            tbMaxStroke.Text = "200";//240
        }

        private void rbCalZ_CheckedChanged(object sender, EventArgs e)
        {
            tbMaxStroke.Text = "1700";  // 1750
        }

        private void rbCalX_CheckedChanged(object sender, EventArgs e)
        {
            tbMaxStroke.Text = "1900";   // 1900
        }

        private void rbCalY_CheckedChanged(object sender, EventArgs e)
        {
            tbMaxStroke.Text = "1900";   // 1900
        }

        private void button16_Click(object sender, EventArgs e)
        {
            mAutoFullRange = 95;
            //ApplyVolumetricMeasureOld();

            ApplyVolumetricMeasure();    // TXTYTZ -> TXTYTZ -> ... 

            // ApplyVolumetricMeasure3step();  //  TX -> TY -> TZ
        }

        //private void rbCalEastView_CheckedChanged(object sender, EventArgs e)
        //{
        //    if (rbCalEastView.Checked)
        //    {
        //        lblYMaxStroke.Visible = true;
        //        lblZMaxStroke.Visible = true;
        //        tbZMaxStroke.Visible = true;
        //        tbMaxStroke.Text = "1900";
        //        tbZMaxStroke.Text = "1700";
        //    }
        //    else
        //    {
        //        lblYMaxStroke.Visible = false;
        //        lblZMaxStroke.Visible = false;
        //        tbZMaxStroke.Visible = false;
        //    }
        //}

        public Point3d mCommonPivot = new Point3d(0, 0, 0);


        /// <summary>
        /// ////////////////////////////////////////////////////////////////////////////////////////////
        /// 
        ///    OQC Procedure
        ///    
        /// </summary>

        public VolumetricTP6D mPorg = new VolumetricTP6D();     //  um
        public VolumetricTP6D mCSHorg = new VolumetricTP6D();     //  um
        public Point3d mCSHorgProbe = new Point3d();     //  um
        public Point3d mFidorg = new Point3d();     //  um
        public Point3d mHCSrotation = new Point3d();    //  min

        public double[] FindPorg()
        {
            //  Porg.X, Porg.Y, Porg.TX, Porg.TY 를 찾고 저장한다.  --> 이 값들은 Position Command 값이다. 항상 - 에서 + 로 이동하여 정지시켜야 한다.

            // Set Motion Speed Normal
            MotorSetSpeed6D(SpeedLevel.Normal);
            HexapodRotate(0, 0, 0);
            MotorSetPivot(0, 0, 0);

            double[] lastError = new double[4];
            double X = 0;
            double Xold = 0;
            double Y = 0;
            double Yold = 0;
            double[] curPos = new double[6];
            double[] orgPos = MotorCurPos6D();
            double[] movingTable = new double[10] { 0, -100, -165, -160, -80, 0, 80, 160, 80, 0 };   //  arc minute
            FZMath.Point2D[] lmsData = new FZMath.Point2D[5];

            // double orgTY = orgPos[3];
            double orgZ = orgPos[2];
            int itrCnt = 0;
            mCalibrationFullData.Clear();
            mGageFullData.Clear();
            double a = 0, b = 0;

            while (itrCnt++ < 10)
            {
                mCalibrationFullData.Clear();
                mGageFullData.Clear();
                for (int i = 0; i < 10; i++)
                {

                    MotorMoveAbs6D(orgPos[0] + X, orgPos[1], orgPos[2], orgPos[3], orgPos[4] + movingTable[i], orgPos[5]);  //  Move TY (mm, arcmin)
                    Thread.Sleep(400);
                    curPos = MotorCurPos6D();
                    SingleFindMark(true);
                }
                double dZN = mGageFullData[7][5] - mGageFullData[3][5]; // TY -160~160 에서 Probe
                double dZP = mGageFullData[7][6] - mGageFullData[3][6];
                X = 1.04 * 60000 * (dZN + dZP) / (dZN - dZP);
                //  Porg 정의 다시 확인 필요 20241213.

                if (Math.Abs(X) < 0.2 || (Math.Abs(dZN + dZP)) < 0.21)   //  um
                    break;
                X = X + Xold;
                Xold = X;
            }
            lastError[0] = X;
            mPorg.X = orgPos[0] + Xold;   //  um
            AddVsnLog("Porg X error " + X.ToString("F3") + " um");

            orgPos = MotorCurPos6D();   // mPorg.X 적용한 현재 위치
            // double orgTX = orgPos[4];
            orgZ = orgPos[2];
            itrCnt = 0;
            mCalibrationFullData.Clear();
            while (itrCnt++ < 10)
            {
                mCalibrationFullData.Clear();
                mGageFullData.Clear();
                for (int i = 0; i < 10; i++)
                {
                    MotorMoveAbs6D(orgPos[0], orgPos[1] - Y, orgPos[2], orgPos[3] + movingTable[i], orgPos[4], orgPos[5]);  //  Move TY (mm, arcmin)
                    //MotorMoveAbs6D(X, Y, 0, movingTable[i], 0, 0);  //  Move TX (mm, arcmin)
                    Thread.Sleep(600);
                    curPos = MotorCurPos6D();
                    SingleFindMark(true);
                }
                double dZ4 = (mGageFullData[7][5] + mGageFullData[7][6]) / 2 - (mGageFullData[3][5] + mGageFullData[3][6]) / 2;
                double dZ2 = (mGageFullData[7][4] - mGageFullData[3][4]);

                Y = 1.04 * 83000 * dZ4 / (dZ2 - dZ4);
                if (Math.Abs(Y) < 0.2 || Math.Abs(dZ4) < 0.11) //    (um)
                    break;
                Y = Y + Yold;
                Yold = Y;
            }
            lastError[1] = Y;
            mPorg.Y = orgPos[1] - Yold;   //  mm
            AddVsnLog("Porg Y error " + Y.ToString("F3") + " um");



            movingTable = new double[10] { 0, -400, -850, -800, -400, 0, 400, 800, 400, 0 };
            double TX = 0;
            double TXold = 0;
            double TY = 0;
            double TYold = 0;


            //////////////////////////////////////////////////////////////////////////
            //  Y 구동, Z 변동 측정, TX 조정
            orgPos = MotorCurPos6D();
            double orgY = orgPos[1];
            orgZ = orgPos[2];
            itrCnt = 0;
            mCalibrationFullData.Clear();
            double ZshiftWhileMoveingY = 0;
            double ZshiftWhileMoveingX = 0;
            double[] ZshiftWhileMoveingYDebug = new double[11];
            double[] ZshiftWhileMoveingXDebug = new double[11];
            while (itrCnt++ < 10)
            {
                mCalibrationFullData.Clear();
                mGageFullData.Clear();
                for (int i = 0; i < 10; i++)
                {
                    MotorMoveAbs6D(orgPos[0], orgPos[1] + movingTable[i], orgPos[2], orgPos[3] - TX, orgPos[4], orgPos[5]);  //  Move TY (mm, arcmin)
                    //MotorMoveAbs6D(0, movingTable[i], 0, TX, 0, 0);  //  Move Y at the TX (mm, arcmin)
                    Thread.Sleep(600);
                    curPos = MotorCurPos6D();
                    SingleFindMark(true);
                }
                double[][] stablizedData = mCalibrationFullData.ToArray();
                for (int i = 0; i < 5; i++)
                {
                    // orgY, orgZ는 오프셋이라 기울기 구할때 의미없음 -> 그리고 모터 명령값이 아니라 gage 데이터를 넣어야함. -> 의미없으므로 그대로 둠.
                    // stablizedData가 아닌 mGageFullData를 사용해서 LMS 구해야함. 수정완료.
                    lmsData[i] = new FZMath.Point2D(mGageFullData[i + 3][1] - orgY, (mGageFullData[i + 3][5] + mGageFullData[i + 3][6]) / 2 - orgZ);    //  TY(min) measured, Z(um) measured // -800~800um
                }
                MILlib.mFAL.mFZM.mcLMS1stPoly(lmsData, 5, ref a, ref b);
                ZshiftWhileMoveingY = (mGageFullData[7][5] + mGageFullData[7][6]) / 2 - (mGageFullData[3][5] + mGageFullData[3][6]) / 2;
                ZshiftWhileMoveingYDebug[itrCnt] = ZshiftWhileMoveingY;
                TX = Math.Atan(a) * RAD_To_MIN;    //  rad -> min
                AddVsnLog("TX " + itrCnt.ToString() + "th : " + TX.ToString("F3"));
                if (Math.Abs(TX) < 0.2)
                    break;
                TX = TX + TXold;
                TXold = TX;
            }
            lastError[2] = TX;
            mPorg.TX = orgPos[3] - TXold;//  acr min
            AddVsnLog("Porg TX error " + TX.ToString("F3") + " min. Zshift while moving Y = " + ZshiftWhileMoveingY.ToString("F2"));


            //////////////////////////////////////////////////////////////////////////
            //  X 구동, Z 변동 측정, TY 조정
            orgPos = MotorCurPos6D();
            double orgX = orgPos[0];
            orgZ = orgPos[2];
            itrCnt = 0;
            mCalibrationFullData.Clear();
            while (itrCnt++ < 10)
            {
                mCalibrationFullData.Clear();
                mGageFullData.Clear();
                for (int i = 0; i < 10; i++)
                {
                    MotorMoveAbs6D(orgPos[0] + movingTable[i], orgPos[1], orgPos[2], mPorg.TX, orgPos[4] + TY, orgPos[5]);  //  Move TY (mm, arcmin)
                    //MotorMoveAbs6D(movingTable[i], 0, 0, TX, TY, 0);  //  Move X at the TY (mm, arcmin)
                    Thread.Sleep(600);
                    curPos = MotorCurPos6D();
                    SingleFindMark(true);
                }
                double[][] stablizedData = mCalibrationFullData.ToArray();
                for (int i = 0; i < 5; i++)
                {
                    //lmsData[i] = new FZMath.Point2D(stablizedData[i + 3][16] - orgX, stablizedData[i + 3][18] - orgZ);    //  TX(min) measured, Z(um) measured
                    lmsData[i] = new FZMath.Point2D(mGageFullData[i + 3][0] - orgX, (mGageFullData[i + 3][5] + mGageFullData[i + 3][6]) / 2 - orgZ);
                }
                MILlib.mFAL.mFZM.mcLMS1stPoly(lmsData, 5, ref a, ref b);
                //ZshiftWhileMoveingX = stablizedData[7][18] - stablizedData[3][18];
                ZshiftWhileMoveingX = (mGageFullData[7][5] + mGageFullData[7][6]) / 2 - (mGageFullData[3][5] + mGageFullData[3][6]) / 2;
                ZshiftWhileMoveingXDebug[itrCnt] = ZshiftWhileMoveingX;
                TY = Math.Atan(a) * RAD_To_MIN;    //  rad -> min
                if (Math.Abs(TY) < 0.2)
                    break;
                TY = TY + TYold;
                TYold = TY;
            }
            lastError[3] = TY;
            mPorg.TY = orgPos[4] + TYold;//  acr min
            AddVsnLog("Porg TY error " + TY.ToString("F3") + " min. Zshift while moving X = " + ZshiftWhileMoveingX.ToString("F2"));
            return lastError;

        }
        public void FindHCSrotationPsi()
        {
            //  Hexapod X, Y 축(회전축으로서의 X 축 및 Y 축) 과 Probe 로 정의된 X 축, Y축이 Z 축에 대해서 회전된 형태일 때 이 회전각도를 측정해서 Hexapod Coordinate System 을 변환한다.
            //  Porg 상태에서는 TX 가 변할 때 pZ1 + pZ3 는 변하지 않는다.
            double TZ = 0;
            double TZold = 0;
            double[] curPos = new double[6];
            double[] orgPos = MotorCurPos6D();
            double[] movingTable = new double[10] { 0, -60, -130, -120, -60, 0, 60, 120, 60, 0 };   //  TX min
            FZMath.Point2D[] lmsData = new FZMath.Point2D[5];

            double orgTY = orgPos[3];
            double orgZ = orgPos[2];
            int itrCnt = 0;
            mCalibrationFullData.Clear();
            mGageFullData.Clear();

            orgPos = MotorCurPos6D();
            double orgTX = orgPos[4];
            orgZ = orgPos[2];
            itrCnt = 0;
            double a = 0, b = 0;

            MotorMoveHome6D();
            Thread.Sleep(600);
            orgPos = MotorCurPos6D();

            while (itrCnt++ < 10)
            {
                if (itrCnt > 0)
                {
                    MotorMoveHome6D();

                    Thread.Sleep(600);
                }
                mCalibrationFullData.Clear();
                mGageFullData.Clear();
                MotorSetHCS(0, 0, TZ);

                for (int i = 0; i < 10; i++)
                {
                    MotorMoveAbs6D(mPorg.X, mPorg.Y, orgPos[2], mPorg.TX + movingTable[i], mPorg.TY, orgPos[5]);  //  Move TX (arcmin)

                    Thread.Sleep(600);
                    curPos = MotorCurPos6D();
                    SingleFindMark(true);
                }

                double dpZ1 = mGageFullData[7][5] - mGageFullData[3][5];                //  um
                double dpZ3 = mGageFullData[7][6] - mGageFullData[3][6];                //  um
                double dTX = (mCalibrationFullData[7][19] - mCalibrationFullData[3][19]) * MIN_To_RAD; //  min -> rad

                TZ = Math.Asin((dpZ1 - dpZ3) / (120000 * Math.Tan(dTX))) * RAD_To_MIN;  //  Full Angluar Stroke (min)

                if (Math.Abs(TZ) < 0.3 || Math.Abs(dpZ1 - dpZ3) < 0.11) // 
                    break;
                //MotorSetHCS(0, 0, 0);

                TZ = TZ + TZold;
                TZold = TZ;
            }
            mHCSrotation.Z = TZ;    //  min
        }
        public void FindHCSrotationAB() //  HCS : Hexapod Coordinate System
        {
            //  Z pivot 을 Porg 위치로 보낸다.
            //  이를 위해서는 CSHorg 상태에서 Z pivot 을 구해서 적용하고(적용하면 Z pivot 이 Center of Fiducial Mark 와 일치하게 됨),
            //  이어서 Porg -> CSHorg 벡터만큼 뒤로 보내서 CSHorg 가 Porg 에 오도록 한다.
            //  
            //  Z 축에 대해서 -2 -> +2 deg 회전시킨다. 
            //  이때 pZ2 의 변화량 -> Beta 구한다
            //  Hexapod 의 회전축으로서의 Z 축이 Probe 로 정의되는 XYZ 좌표계에서 YZ 면과 이루는 각도를 β , 
            //  Hexapod 의 회전축으로서의 Z 축이 Probe 로 정의되는 XYZ 좌표계에서 XZ 면과 이루는 각도를 α ,
            //  α 및 β  를 측정해서 Hexapod Coordinate System 을 변환한다.

            double[] tagetPos = new double[5] { -185, -180, 0, 180, 0 };   //  min
            double angle = tagetPos[3] - tagetPos[1];
            int itrCnt = 0;
            double[] orgPos = MotorCurPos6D();

            double hcsX = 0;
            double hcsY = 0;
            double hcsXold = 0;
            double hcsYold = 0;

            while (itrCnt++ < 10)
            {

                mCalibrationFullData.Clear();
                mGageFullData.Clear();
                MotorMoveHome6D();
                MotorSetPivot(0, 0, 0);
                Thread.Sleep(100);
                MotorMoveAbs6D(mFidorg.X, mFidorg.Y, mFidorg.Z, mPorg.TX, mPorg.TY, mPorg.TZ);
                Thread.Sleep(100);

                MotorSetHCS(hcsX, hcsY, mHCSrotation.Z);

                for (int i = 0; i < 5; i++)
                {
                    MotorMoveAbs6D(orgPos[0], orgPos[1], orgPos[2], orgPos[3], orgPos[4], orgPos[5] + tagetPos[i]);
                    if (i < 4)
                    {
                        if (i == 1 || i == 3)
                            Thread.Sleep(600);
                        SingleFindMark(true);
                    }
                }
                double dZ1 = mGageFullData[3][5] - mGageFullData[1][5];
                double dZ2 = mGageFullData[3][4] - mGageFullData[1][4];
                double dZ3 = mGageFullData[3][6] - mGageFullData[1][6];
                angle = mCalibrationFullData[3][21] - mCalibrationFullData[1][21];
                double beta = Math.Atan(dZ2 / (83000 * Math.Sin(angle / 180 * Math.PI)));   //  angle to YZ plane
                double alpha = Math.Atan((dZ1 - dZ3) / (120000 * Math.Sin(angle / 180 * Math.PI))); //  anlge to XZ plane

                hcsX = -alpha * RAD_To_MIN;
                hcsY = -beta * RAD_To_MIN;
                if (Math.Abs(hcsX) < 1 && Math.Abs(hcsY) < 1)
                    break;
                hcsX += hcsXold;
                hcsY += hcsYold;
                hcsXold = hcsX;
                hcsYold = hcsY;
            }

            mHCSrotation.X = hcsXold;
            mHCSrotation.Y = hcsYold;

            MotorSetHCS(0, 0, 0);
            MotorMoveHome6D();

        }
        static int FindCSHorgCallCount = 0;
        public bool FindCSHorg(bool resetProbe = false)
        {
            if (motorizedMeasurementAbort) return false;
            SaveTXTYZeroOffset(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, true);
            //FindCSHorgCallCount++;
            //AddVsnLog("FindCSHorg is called " + FindCSHorgCallCount.ToString());

            //  CSHorg 로서 CSHead 의 X, Y, Z 측정값이 (0,0,0)  이 되는 XYZ stage 의 위치값을 찾아 저장한다.  --> stage command 값 - 따라서 반복편차 있음.
            //  CSHead 로 측정된  TX, TY, TZ 를 저장하고 Set TX, TY, TZ Zero 한다.

            mCalibrationFullData.Clear();
            mGageFullData.Clear();
            try
            {
                MotorSetSpeed6D(SpeedLevel.Normal);
                HexapodRotate(0, 0, 0);
                MotorSetPivot(0, 0, 0);
            }
            catch
            {
                return false;
            }
            // 동작전 Hexapod 기본설정

            double X = 0;
            double Y = 0;
            double Z = 0;
            double Xnext = 0;
            double Ynext = 0;
            double Znext = 0;
            double TX = 0;
            double TY = 0;
            double TZ = 0;

            int itrCnt = 0;
            double[] orgPos = MotorCurPos6D();

            m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
            m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));

            while (itrCnt < 10)
            {
                if (motorizedMeasurementAbort) return false;

                MotorXYZ(orgPos[0] + Xnext, orgPos[1] + Ynext, orgPos[2] + Znext);  //  Move (mm , arcmin)
                Thread.Sleep(600);
                SingleFindMarkWithoutProbe(true);
                X = mCalibrationFullData[itrCnt][0]; //   um 
                Y = mCalibrationFullData[itrCnt][1]; //   um
                Z = mCalibrationFullData[itrCnt][2]; //   um
                TX = mCalibrationFullData[itrCnt][3]; //   min 
                TY = mCalibrationFullData[itrCnt][4]; //   min 
                TZ = mCalibrationFullData[itrCnt][5]; //   min 

                if (Math.Abs(X) < 0.1 && Math.Abs(Y) < 0.1 && Math.Abs(Z) < 0.1) break; //  Z  200um 상승된 상태를 기준으로 정한다.

                Xnext -= X;
                Ynext -= Y;
                Znext -= Z;
                itrCnt++;
            }

            mCSHorg.X = orgPos[0] + Xnext;
            mCSHorg.Y = orgPos[1] + Ynext;
            mCSHorg.Z = orgPos[2] + Znext;

            // 현재는 Porg 상태 아님 -> 헥사포드 0인 상태에서, CSH 에서 측정된 각도
            mCSHorg.TX = TX;    //  Porg 상태에서,  CSH 에서 측정된 각도 -> SetTXTYZero() 으로 저장해줘야 하는 값 
            mCSHorg.TY = TY;    //  Porg 상태에서,  CSH 에서 측정된 각도 -> SetTXTYZero() 으로 저장해줘야 하는 값 
            mCSHorg.TZ = TZ;    //  Porg 상태에서,  CSH 에서 측정된 각도 -> SetTXTYZero() 으로 저장해줘야 하는 값 

            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    tbInfo.Text += "Complete FindCHSOrg.\r\n";
                    tbInfo.ScrollToCaret();
                });
            }
            if (resetProbe)
            {
                m__G.mGageCounter.SetAllPortZero();
                SaveTXTYZeroOffset(0, 0, 0, mCSHorg.TX, mCSHorg.TY, mCSHorg.TZ, 0, 0, 0, 0, 0, 0, true);
                SingleFindMark(true);
            }
            try
            {
                MotorSetHome6D();
            }
            catch
            {
                return false;
            }
            m__G.fGraph.Drive_LEDs(0, 0);

            return true;
        }

        public void FindFidorg()
        {
            //  mFidorg 는 mCSHorg 에 있을 때
            //  mFidorg.Y = Center of Fiducial Mark 로부터 pZ1, Pz3 를 연결하는 직선까지의 거리
            //  mFidorg.X = Center of Fiducial Mark 로부터 pZ1-pZ3 의 중점과 pZ2 를 연결하는 직선까지의 거리

            //  찾는 방법은, CSHorg 로 이동한 상태에서 

            //  X pivot 중심으로 X 회전하면 Probe Z 에 변위가 발생한다. 이것은 Probe Z 가 Center of Fiducial Mark 에서 Y방향으로 떨어져있기 때문이다.
            //  Probe Z 와 Center of Fiducial Mark 간 Y 방향으로의 이격거리는 Z변위 / tan(phi) 가 된다. 
            //  이때 X pivot 은 Center of Fiducial Mark 에 일치하게 설정되었음을 가정한다

            //  Y pivot 중심으로 Y 회전하면 Probe Z 에 변위가 발생한다. 이것은 Probe Z 가 Center of Fiducial Mark 에서 X방향으로 떨어져있기 때문이다.
            //  Probe Z 와 Center of Fiducial Mark 간 X 방향으로의 이격거리는 Z변위 / tan(theta) 가 된다. 
            //  이때 Y pivot 은 Center of Fiducial Mark 에 일치하게 설정되었음을 가정한다

            mCalibrationFullData.Clear();
            mGageFullData.Clear();

            MotorSetSpeed6D(SpeedLevel.Normal);
            MotorXYZ(mCSHorg.X, mCSHorg.Y, mCSHorg.Z);
            HexapodRotate(0, 0, 0);
            MotorSetPivot(0, 0, 0);
            Thread.Sleep(200);
            manualLED = false;
            SingleFindMarkWithoutProbe();

            mCSHorgProbe.X = mGageFullData[0][0];
            mCSHorgProbe.Y = mGageFullData[0][1];
            mCSHorgProbe.Z = (mGageFullData[0][5] + mGageFullData[0][6]) / 2;

            double[] orgPos = MotorCurPos6D();
            double[] tagetPos = new double[5] { -160, -150, 0, 150, 0 };   //  min
            double angle = tagetPos[3] - tagetPos[1];

            mFidorg.Y = 0;
            double Y = 0;
            double dZup = 0;
            double dZdown = 0;
            double dZupSum = 0;
            double dZdownSum = 0;
            int itrCnt = 0;

            MotorSetPivot(mHexapodPivots[0].X, mHexapodPivots[0].Y, mHexapodPivots[0].Z);

            while (itrCnt++ < 4)
            {
                mCalibrationFullData.Clear();
                mGageFullData.Clear();

                for (int i = 0; i < 5; i++)
                {
                    MotorMoveAbsAxis(Axis.TX, orgPos[3] + tagetPos[i]);
                    if (i > 0 && i < 4)
                    {
                        Thread.Sleep(400);
                    }
                    SingleFindMark(true);
                }

                double phi_up = mCalibrationFullData[3][19] - mCalibrationFullData[2][19]; //  dTXup    // Probe
                double phi_down = mCalibrationFullData[2][19] - mCalibrationFullData[1][19]; //  dTXdown    // Probe


                dZup = (mGageFullData[3][5] + mGageFullData[3][6] - mGageFullData[2][5] - mGageFullData[2][6]) / 2;//+ 1510*(1/Math.Cos(phi_up * MIN_To_RAD)-1);
                dZdown = (mGageFullData[2][5] + mGageFullData[2][6] - mGageFullData[1][5] - mGageFullData[1][6]) / 2;// + 1510 * (1 / Math.Cos(phi_down * MIN_To_RAD) - 1);

                double Lup = dZup / Math.Tan(phi_up * MIN_To_RAD);  //  um
                double Ldown = dZdown / Math.Tan(phi_down * MIN_To_RAD);  //  um

                dZupSum += Lup;
                dZdownSum += Ldown;

                Y += (Lup + Ldown) / 2;
            }

            mFidorg.Y = Y / 4;   // 4회 평균
            AddVsnLog("Fidorg Y " + mFidorg.Y.ToString("F3"));


            tagetPos = new double[5] { -185, -180, 0, 180, 0 };   //  min   //  Probe 비대칭성때문에 임시로 범위조정함 160 이상 측정 불가.
            angle = tagetPos[3] - tagetPos[1];

            mFidorg.X = 0;
            double X = 0;
            dZupSum = 0;
            dZdownSum = 0;
            itrCnt = 0;

            MotorSetPivot(mHexapodPivots[1].X, mHexapodPivots[1].Y, mHexapodPivots[1].Z);

            while (itrCnt++ < 4)
            {
                mCalibrationFullData.Clear();
                mGageFullData.Clear();
                for (int i = 0; i < 5; i++)
                {
                    MotorMoveAbsAxis(Axis.TY, orgPos[4] + tagetPos[i]);

                    if (i > 0 && i < 4)
                    {
                        Thread.Sleep(400);
                    }
                    SingleFindMark(true);
                }
                double phi_up = mCalibrationFullData[3][20] - mCalibrationFullData[2][20]; //  dTYup
                double phi_down = mCalibrationFullData[2][20] - mCalibrationFullData[1][20]; //  dTYdown

                dZup = (mGageFullData[3][5] + mGageFullData[3][6] - mGageFullData[2][5] - mGageFullData[2][6]) / 2;// + 1510 * (1 / Math.Cos(phi_up * MIN_To_RAD) - 1);
                dZdown = (mGageFullData[2][5] + mGageFullData[2][6] - mGageFullData[1][5] - mGageFullData[1][6]) / 2;// + 1510 * (1 / Math.Cos(phi_down * MIN_To_RAD) - 1);


                double Lup = dZup / Math.Tan(phi_up * MIN_To_RAD);  //  um
                double Ldown = dZdown / Math.Tan(phi_down * MIN_To_RAD);  //  um
                dZupSum += Lup;
                dZdownSum += Ldown;
                X += (Lup + Ldown) / 2;
            }
            mFidorg.X = X / 4;   // 4회 반복 평균,
            mFidorg.Z = 0;

            HexapodRotate(0, 0, 0);
            MotorSetPivot(0, 0, 0);

            AddVsnLog("Fidorg X " + mFidorg.X.ToString("F3"));
            mbFigorgLoaded = true;
        }

        public double ZcompensationAboutTXTY(double Xmm, double Ymm, double Zmm, double TXmin, double TYmin)
        {
            //  TX 및 TY 의 회전중심이 Center of Fiducial Mark 일 때
            //  아래 적용 시 Probe 측정 Z 값과 CSH 측정 Z 값이 같게 된다.
            double res = Zmm
                + (Ymm + mFidorg.Y / 1000 - mCSHorg.Y) * Math.Tan(TXmin / (60 * 180 / Math.PI))
                + (Xmm + mFidorg.X / 1000 - mCSHorg.X) * Math.Tan(TYmin / (60 * 180 / Math.PI));

            //  TX 및 TY 의 회전중심이 Center of Fiducial Mark 가 아닐 때는
            //  TX 회전중심부터 Center of Fiducial Mark 까지의 벡터를 알아야 한다.
            //  아래 적용 시 Probe 측정 Z 값과 CSH 측정 Z 값이 같게 된다.

            return res;
        }

        const double Pixel_To_Um = 5.5 / Global.LensMag;
        const double Um_To_Pixel = Global.LensMag / 5.5;

        double MIN_To_RAD = Math.PI / (180 * 60);
        double RAD_To_MIN = 180 * 60 / Math.PI;

        public double ProbeZcompensationForTXTY(double px, double py, double pz, double pTXrad, double pTYrad)
        {
            double resZ = 0;
            //double resZold = 0;

            if (!mbFigorgLoaded)
                //return resZ;
                return pz;  // 보정 적용 안된 초기값 반환: EastView할때는 mbFigorgLoaded false임.

            //  mCSHorgProbe 에서 Probe 값을 (0,0,0) 으로 리셋하지 않고 그 이후로도 Probe 값을 리셋하지 않는 경우
            //  즉 mCSHorg 를 찾기 전에 Probe 값을 리셋하고 이후로는 Probe 값을 리셋하지 않는 경우 다음 식 적용
            //double curXold = - px - mCSHorgProbe.X + mFidorg.X;   //  um   //  수정 전
            //double curX = (px - mCSHorgProbe.X) + mFidorg.X;   //  um    //  수정 후
            double curX = -(px - mCSHorgProbe.X) + mFidorg.X;   //  um    //  수정 후
            double curY = py - mCSHorgProbe.Y + mFidorg.Y;   //  um

            //  mCSHorgProbe 에서 Probe 값을 (0,0,0) 으로 리셋했고 그 이후에 mFidorg 를 측정했으므로 mFidorg 로부터 현재위치까지의 거리는 다음 식이 맞다.
            //double curX = - px + mFidorg.X;   //  um   
            //double curY = py + mFidorg.Y;   //  um

            double pT = Math.Sqrt(pTXrad * pTXrad + pTYrad * pTYrad);

            //resZ -= Math.Sin(pTYrad) * curX;
            //resZ -= Math.Sin(pTXrad) * curY;

            resZ -= Math.Tan(pTYrad) * curX;
            resZ -= Math.Tan(pTXrad) * curY;
            resZ += 1510 * (1 / Math.Cos(pT) - 1);

            //resZold -= Math.Sin(pTYrad) * curXold;
            //resZold -= Math.Sin(pTXrad) * curY;
            //resZold += 1510 * (1 / Math.Cos(pT) - 1);

            //return resZold + pz;
            return resZ + pz;
        }
        public Point3d XYZcompensationAboutZPivots(Point3d ProbeXYZ, double TXrad, double TYrad)
        {
            //mPorg = new VolumetricTP6D(0, 0, 0, 0, 0, 0);
            //mFidorg = new Point3d(3, 0, 0);    //  (TX,TY,TZ) = (mPorg.TX, mPorg.TY, mPorg.TZ) , mFidorg 는 XYZ stage 의 이동에 따라 변하거나 하지 않는다.
            //                                   //  이 좌표는 XYZ stage 가 Porg 일 때 Center of fiducial mark 의 XYZ stage 에서의 좌표이다.
            //mHexapodPivots[0] = new Point3d(0, -1, 0);   //  X pivot
            //mHexapodPivots[1] = new Point3d(-1, 0, 0);   //  Y pivot
            //mHexapodPivots[2] = new Point3d(1, 1, 0);   //  Y pivot


            //  Y 회전 먼저, X 회전 나중에
            double TX = TXrad;// * MIN_To_RAD;
            double TY = TYrad;// * MIN_To_RAD;
            Point3d Vy = new Point3d();
            Point3d Vy1 = new Point3d();
            Vy.X = mFidorg.X + mHexapodPivots[1].X - mHexapodPivots[2].X;   //  Pivot Y 의 물리적 위치
            Vy.Y = mFidorg.Y + mHexapodPivots[1].Y - mHexapodPivots[2].Y;
            Vy.Z = mFidorg.Z + mHexapodPivots[1].Z - mHexapodPivots[2].Z;

            Vy1.X = Vy.X + ProbeXYZ.X;
            Vy1.Y = Vy.Y;// + shift.Y;
            Vy1.Z = Vy.Z;// + shift.Z;

            Point3d F2 = new Point3d();
            double[,] Rty = new double[3, 3];
            double[] Pz_Py = new double[3];
            Pz_Py[0] = mHexapodPivots[2].X - mHexapodPivots[1].X;
            Pz_Py[1] = mHexapodPivots[2].Y - mHexapodPivots[1].Y;
            Pz_Py[2] = mHexapodPivots[2].Z - mHexapodPivots[1].Z;
            MILlib.mFAL.mFZM.RotationXYZ(0, TYrad, 0, ref Rty);
            //  ~ 여기까지 검증됨
            double[] RtyPz_Py = new double[3];
            MILlib.mFAL.mFZM.MatrixCross(ref Rty, ref Pz_Py, ref RtyPz_Py, 3);
            F2.X = RtyPz_Py[0] + Vy1.X;
            F2.Y = RtyPz_Py[1] + Vy1.Y;
            F2.Z = RtyPz_Py[2] + Vy1.Z;
            double dZty = Vy1.Z - Vy1.Z / Math.Cos(TY) + Vy1.X * Math.Tan(TY);



            Point3d Vx = new Point3d();
            Point3d Vx1 = new Point3d();

            //  Pivot X 가 앞선 TY 회전에 의해 이동하는 것을 가정한 경우 : 가능성 낮음
            //  순수한 회전에 의해 fiducial mark 중심이 이동한 만큼 pivot 도 이동했다고 보는 경우
            //  이것은 Y 축 회전각도별 X Pivot 의 좌표를 측정함으로써 검증 가능.
            //Vx.X = F2.X + mHexapodPivots[0].X - mHexapodPivots[2].X;
            //Vx.Y = F2.Y + mHexapodPivots[0].Y - mHexapodPivots[2].Y;
            //Vx.Z = F2.Z + mHexapodPivots[0].Z - mHexapodPivots[2].Z;

            //  Pivot 은 어떤 회전운동에도 관계없이 일정하게 유지되는 것을 가정한 경우 : HEXAPOD 구동 원리상 회전운동이 회전중심을 병진이동시키지 않는다는 전제.
            Vx.X = mFidorg.X + mHexapodPivots[0].X - mHexapodPivots[2].X;
            Vx.Y = mFidorg.Y + mHexapodPivots[0].Y - mHexapodPivots[2].Y;
            Vx.Z = mFidorg.Z + mHexapodPivots[0].Z - mHexapodPivots[2].Z;

            Vx1.X = Vx.X;// + shift.X;
            Vx1.Y = Vx.Y + ProbeXYZ.Y;
            Vx1.Z = Vx.Z;// + shift.Z;

            Point3d F3 = new Point3d();
            Point3d F4 = new Point3d();
            double[,] Rtx = new double[3, 3];
            double[] F2_F_Pz_Px = new double[3];    //  F2 - F + Pz - Px
            F2_F_Pz_Px[0] = F2.X - mFidorg.X + mHexapodPivots[2].X - mHexapodPivots[0].X;
            F2_F_Pz_Px[1] = F2.Y - mFidorg.Y + mHexapodPivots[2].Y - mHexapodPivots[0].Y;
            F2_F_Pz_Px[2] = F2.Z - mFidorg.Z + mHexapodPivots[2].Z - mHexapodPivots[0].Z;
            MILlib.mFAL.mFZM.RotationXYZ(TXrad, 0, 0, ref Rtx);
            double[] RtxPz_Px = new double[3];
            MILlib.mFAL.mFZM.MatrixCross(ref Rtx, ref F2_F_Pz_Px, ref RtxPz_Px, 3);
            F4.X = RtxPz_Px[0] + Vx1.X;
            F4.Y = RtxPz_Px[1] + Vx1.Y;
            F4.Z = RtxPz_Px[2] + Vx1.Z;

            double dZtytx = (dZty - Vx1.Y * Math.Sin(TX) + Vx1.Z * Math.Cos(TX) - Vx1.Z) / Math.Cos(TX);
            //double dZtytx = (dZty - Vx1.Y * Math.Sin(TX) + Vx1.Z * Math.Cos(TX) - Vx1.Z) / Math.Cos(TX);

            Point3d res = new Point3d();
            res.X = F4.X;
            res.Y = F4.Y;
            res.Z = ProbeXYZ.Z + F4.Z - dZtytx;
            double pT = Math.Sqrt(TXrad * TXrad + TYrad * TYrad);
            res.Z += 1510 * (1 / Math.Cos(pT) - 1);

            return res;
        }

        public bool LoadOQCcondition()
        {
            string oqcFile = m__G.m_RootDirectory + "\\DoNotTouch\\OQCcondition" + m__G.mCamID0 + ".txt";
            if (!File.Exists(oqcFile))
                return false;
            StreamReader rd = new StreamReader(oqcFile);
            string strAll = rd.ReadToEnd();
            rd.Close();
            string[] allLines = strAll.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
            string[] oqcElements = allLines[0].Split("\t".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
            mPorg.X = double.Parse(oqcElements[0]);
            mPorg.Y = double.Parse(oqcElements[1]);
            mPorg.Z = double.Parse(oqcElements[2]);
            mPorg.TX = double.Parse(oqcElements[3]);
            mPorg.TY = double.Parse(oqcElements[4]);
            mPorg.TZ = double.Parse(oqcElements[5]);
            oqcElements = allLines[1].Split("\t".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
            mHCSrotation.X = double.Parse(oqcElements[0]);
            mHCSrotation.Y = double.Parse(oqcElements[1]);
            mHCSrotation.Z = double.Parse(oqcElements[2]);
            oqcElements = allLines[2].Split("\t".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
            mCSHorg.X = double.Parse(oqcElements[0]);
            mCSHorg.Y = double.Parse(oqcElements[1]);
            mCSHorg.Z = double.Parse(oqcElements[2]);
            mCSHorg.TX = double.Parse(oqcElements[3]);
            mCSHorg.TY = double.Parse(oqcElements[4]);
            mCSHorg.TZ = double.Parse(oqcElements[5]);
            if (allLines.Length > 4 && allLines[3].Length > 3)
            {
                oqcElements = allLines[3].Split("\t".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                mCSHorgProbe.X = double.Parse(oqcElements[0]);
                mCSHorgProbe.Y = double.Parse(oqcElements[1]);
                mCSHorgProbe.Z = double.Parse(oqcElements[2]);

                oqcElements = allLines[4].Split("\t".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                mFidorg.X = double.Parse(oqcElements[0]);
                mFidorg.Y = double.Parse(oqcElements[1]);
                mFidorg.Z = double.Parse(oqcElements[2]);

                mbFigorgLoaded = true;
            }
            else
            {
                mbFigorgLoaded = false;
            }
            return true;
        }
        public bool LoadPivotXYZ()
        {
            string pivotFile = m__G.m_RootDirectory + "\\DoNotTouch\\PivotXYZ.txt";
            if (!File.Exists(pivotFile))
                return false;
            StreamReader rd = new StreamReader(pivotFile);
            string strAll = rd.ReadToEnd();
            rd.Close();
            string[] allLines = strAll.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
            string[] pivotElements = allLines[0].Split("\t".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
            mHexapodPivots[0].X = double.Parse(pivotElements[0]);
            mHexapodPivots[0].Y = double.Parse(pivotElements[1]);
            mHexapodPivots[0].Z = double.Parse(pivotElements[2]);
            pivotElements = allLines[1].Split("\t".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
            mHexapodPivots[1].X = double.Parse(pivotElements[0]);
            mHexapodPivots[1].Y = double.Parse(pivotElements[1]);
            mHexapodPivots[1].Z = double.Parse(pivotElements[2]);
            pivotElements = allLines[2].Split("\t".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
            mHexapodPivots[2].X = double.Parse(pivotElements[0]);
            mHexapodPivots[2].Y = double.Parse(pivotElements[1]);
            mHexapodPivots[2].Z = double.Parse(pivotElements[2]);
            return true;
        }
        public bool ChangePivotXYZ(int axis)
        {
            string pivotFile = m__G.m_RootDirectory + "\\DoNotTouch\\PivotXYZ.txt";
            if (!File.Exists(pivotFile))
                return false;
            StreamReader rd = new StreamReader(pivotFile);
            string strAll = rd.ReadToEnd();
            rd.Close();
            string[] allLines = strAll.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);

            axis -= 1;
            allLines[axis] = mHexapodPivots[axis].X.ToString("F7") + "\t" + mHexapodPivots[axis].Y.ToString("F7") + "\t" + mHexapodPivots[axis].Z.ToString("F7");
            StreamWriter wr = new StreamWriter(pivotFile);
            wr.WriteLine(allLines[0]);
            wr.WriteLine(allLines[1]);
            wr.WriteLine(allLines[2]);
            wr.Close();

            return true;

        }

        public bool mbFigorgLoaded = false;

        public void SaveFidorg()
        {
            string FidorgFile = m__G.m_RootDirectory + "\\DoNotTouch\\Fidorg.txt";
            string mstr = /*"Fidorg \t" + */mFidorg.X.ToString("F7") + "\t" + mFidorg.Y.ToString("F7") + "\t" + mFidorg.Z.ToString("F7") + "\r\n";
            StreamWriter wr = new StreamWriter(FidorgFile);
            wr.Write(mstr);
            wr.Close();
        }
        private void button19_Click(object sender, EventArgs e)
        {
        }


        private void SaveCSHorg()
        {
            string oqcFile = m__G.m_RootDirectory + "\\DoNotTouch\\OQCcondition" + m__G.mCamID0 + ".txt";
            if (!File.Exists(oqcFile))
                return;
            StreamReader rd = new StreamReader(oqcFile);
            string lstr = rd.ReadToEnd();
            rd.Close();

            string[] allLine = lstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
            allLine[2] = mCSHorg.X.ToString() + "\t" + mCSHorg.Y.ToString() + "\t" + mCSHorg.Z.ToString() + "\t" +
                    mCSHorg.TX.ToString() + "\t" + mCSHorg.TY.ToString() + "\t" + mCSHorg.TZ.ToString();
            string strCSHProbe = mCSHorgProbe.X.ToString() + "\t" + mCSHorgProbe.Y.ToString() + "\t" + mCSHorgProbe.Z.ToString();

            StreamWriter wr = new StreamWriter(oqcFile);
            wr.WriteLine(allLine[0]);
            wr.WriteLine(allLine[1]);
            wr.WriteLine(allLine[2]);
            wr.WriteLine(strCSHProbe);
            wr.Close();
        }

        private void SaveOQCCondition()
        {
            string oqcFile = m__G.m_RootDirectory + "\\DoNotTouch\\OQCcondition" + m__G.mCamID0 + ".txt";

            using (StreamWriter wr = new StreamWriter(oqcFile))
            {
                wr.WriteLine($"{mPorg.X}\t{mPorg.Y}\t{mPorg.Z}\t{mPorg.TX}\t{mPorg.TY}\t{mPorg.TZ}");
                wr.WriteLine($"{mHCSrotation.X}\t{mHCSrotation.Y}\t{mHCSrotation.Z}");
                wr.WriteLine($"{mCSHorg.X}\t{mCSHorg.Y}\t{mCSHorg.Z}\t{mCSHorg.TX}\t{mCSHorg.TY}\t{mCSHorg.TZ}");
                wr.WriteLine($"{mCSHorgProbe.X}\t{mCSHorgProbe.Y}\t{mCSHorgProbe.Z}");
                wr.WriteLine($"{mFidorg.X:F7}\t{mFidorg.Y:F7}\t{mFidorg.Z:F7}");
            }
        }
        private async void btnFindCSHorg_Click(object sender, EventArgs e)
        {
            if (motorizedMeasurementRun)
            {
                AddVsnLog($"Stop FindCSHorg due to motorizedMeasurementRun");
                motorizedMeasurementAbort = true;
                btnFindCSHorg.Enabled = false;
                return;
            }

            motorizedMeasurementRun = true;
            btnFindCSHorg.Text = "Stop";
            bool resetProbe = chkProbeReset.Checked;

            try
            {
                LoadOQCcondition();
                await Task.Run(() => {
                    FindCSHorg(resetProbe);
                });
                SaveCSHorg();
            }
            catch (Exception ex)
            {
                AddVsnLog($"SaveOQCCondition failed: {ex.Message}");
            }
            finally
            {
                motorizedMeasurementRun = false;
                motorizedMeasurementAbort = false;
                btnFindCSHorg.Enabled = true;
                btnFindCSHorg.Text = "Find CSHorg";
            }
        }

        public void SavePivots()
        {
            Vec3 Xaxis = new Vec3(1, 0, 0);
            Vec3 Xpivot = new Vec3(mHexapodPivots[0].X, mHexapodPivots[0].Y, mHexapodPivots[0].Z);

            Vec3 Yaxis = new Vec3(0, 1, 0);
            Vec3 Ypivot = new Vec3(mHexapodPivots[1].X, mHexapodPivots[1].Y, mHexapodPivots[1].Z);

            Vec3 Zaxis = new Vec3(0, 0, 1);
            Vec3 Zpivot = new Vec3(mHexapodPivots[2].X, mHexapodPivots[2].Y, mHexapodPivots[2].Z);

            ClosestLineResult resultXY = Line3D.ClosestPointsBetweenLines(Xpivot, Xaxis, Ypivot, Yaxis);
            ClosestLineResult resultYZ = Line3D.ClosestPointsBetweenLines(Ypivot, Yaxis, Zpivot, Zaxis);
            ClosestLineResult resultZX = Line3D.ClosestPointsBetweenLines(Zpivot, Zaxis, Xpivot, Xaxis);

            string pivotFile = m__G.m_RootDirectory + "\\DoNotTouch\\PivotXYZ.txt";
            using (StreamWriter wr = new StreamWriter(pivotFile))
            {
                // X Pivot
                wr.WriteLine($"{mHexapodPivots[0].X:F7}\t{mHexapodPivots[0].Y:F7}\t{mHexapodPivots[0].Z:F7}");
                // Y Pivot
                wr.WriteLine($"{mHexapodPivots[1].X:F7}\t{mHexapodPivots[1].Y:F7}\t{mHexapodPivots[1].Z:F7}");
                // Z Pivot
                wr.WriteLine($"{mHexapodPivots[2].X:F7}\t{mHexapodPivots[2].Y:F7}\t{mHexapodPivots[2].Z:F7}");
                wr.WriteLine("CrossAxis\tDistance\tNearest Point\t\t\tNearest Point\t\t\t");
                wr.WriteLine("X-Y\t" + resultXY.Distance.ToString("F4") + "\t" + resultXY.P0.X.ToString("F4") + "\t" + resultXY.P0.Y.ToString("F4") + "\t" + resultXY.P0.Z.ToString("F4") + "\t"
                                                                               + resultXY.P1.X.ToString("F4") + "\t" + resultXY.P1.Y.ToString("F4") + "\t" + resultXY.P1.Z.ToString("F4") + "\t");
                wr.WriteLine("Y-Z\t" + resultYZ.Distance.ToString("F4") + "\t" + resultYZ.P0.X.ToString("F4") + "\t" + resultYZ.P0.Y.ToString("F4") + "\t" + resultYZ.P0.Z.ToString("F4") + "\t"
                                                                               + resultYZ.P1.X.ToString("F4") + "\t" + resultYZ.P1.Y.ToString("F4") + "\t" + resultYZ.P1.Z.ToString("F4") + "\t");
                wr.WriteLine("Z-X\t" + resultZX.Distance.ToString("F4") + "\t" + resultZX.P0.X.ToString("F4") + "\t" + resultZX.P0.Y.ToString("F4") + "\t" + resultZX.P0.Z.ToString("F4") + "\t"
                                                                               + resultZX.P1.X.ToString("F4") + "\t" + resultZX.P1.Y.ToString("F4") + "\t" + resultZX.P1.Z.ToString("F4") + "\t");
            }
        }
        private void cbBench_CheckedChanged(object sender, EventArgs e)
        {
            if (cbBench.Checked)
            {
                PogoPinUnloadBtn.Show();
                PogoPinloadBtn.Show();
                SidePushUnloadBtn.Show();
                SidePushloadBtn.Show();
                BaseDownBtn.Show();
                BaseUpBtn.Show();
            }
            else
            {
                PogoPinUnloadBtn.Hide();
                PogoPinloadBtn.Hide();
                SidePushUnloadBtn.Hide();
                SidePushloadBtn.Hide();
                BaseDownBtn.Hide();
                BaseUpBtn.Hide();
            }
        }

        private void FVision_Shown(object sender, EventArgs e)
        {
            //InitMasterZeroList();
            //MasterList.SelectedIndex = GetMasterZeroIndex();
        }

        private void button13_Click_1(object sender, EventArgs e)
        {
            LoadOQCcondition();
        }

        public bool mbLongTerm = false;
        private async void btnScan_Click(object sender, EventArgs e)
        {
            if (motorizedMeasurementRun)
            {
                AddVsnLog($"Motorized Measurement is running. Can not start RunScanTest()");
                motorizedMeasurementAbort = true;
                btnScan.Enabled = false;
                return;
            }

            mStartAxis = Axis.X;
            int itrCnt = 1;
            if (cbP45_5Times.Checked)
                itrCnt = 5;
            if (cbLongTerm.Checked)
            {
                mbLongTerm = true;
                itrCnt = 48;
            }
            else
                mbLongTerm = false;

            Task taskRunScanTest = Task.Run(() =>
            {
                AddVsnLog($"Turn On Lighting.");
                m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
                m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
                Thread.Sleep(8000);
                RunScanTest(itrCnt);
            });
        }

        private bool mbRunScanTest = false;
        private int mNumRepeatInSweep = 1;
        private Axis mStartAxis = Axis.X;

        public async void RunScanTest(int itrCnt=1)
        {
            int callIndex = 0;
            int[] bNeedMoreRepeat = new int[6] { 2, 2, 2, 2, 2, 2 };
            if (motorizedMeasurementRun)
            {
                AddVsnLog($"Motorized Measurement is running. Can not start RunScanTest()");
                motorizedMeasurementAbort = true;
                btnScan.Enabled = false;
                return;
            }

            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    btnScan.Enabled = false;

                    motorizedMeasurementRun = true;
                    btnScan.Text = "Stop";
                });
            }
            else
            {
                btnScan.Enabled = false;

                motorizedMeasurementRun = true;
                btnScan.Text = "Stop";
            }

            bool bApplyY1Y2Y2Lut = false;// cbMicroYcal.Checked;

            btnScan.Enabled = false;

            motorizedMeasurementRun = true;
            btnScan.Text = "Stop";

            MILlib.mFAL.mClearY1Y2Y3LUT = true;

            try
            {
                Axis axis = Axis.TX;
                if (InvokeRequired)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        axis = (Axis)cboAxis.SelectedItem;
                    });
                }
                else
                {
                    axis = (Axis)cboAxis.SelectedItem;

                }

                if (double.TryParse(tbMaxStroke.Text, out double onewayStroke) &&
                    double.TryParse(tbStep.Text, out double step) &&
                    onewayStroke * 2 >= step)
                {
                    bool isCheckedProbeReset = chkProbeReset.Checked;
                    bool isCheckedSaveImg = chkSaveImg.Checked;

                    if (tbRepeatMeasure.Text.Length > 0)
                        mNumRepeatInSweep = int.Parse(tbRepeatMeasure.Text);

                    if (LoadPivotXYZ() == false)
                    {
                        AddVsnLog("Fail to Load Pivot XYZ");
                    }
                    if (LoadOQCcondition() == false)
                    {
                        AddVsnLog("Fail to Load OQC Condition");
                    }

                    await Task.Run(() =>
                    {
                        if (motorizedMeasurementAbort) return;
                        AddVsnLog("Start to find CSHorg in RunScanTest");
                        FindCSHorg();

                        if (isCheckedProbeReset)
                        {

                            if (axis == Axis.ALL)
                            {
                                for (Axis pivotAxis = Axis.TX; pivotAxis <= Axis.TZ; pivotAxis++)
                                {
                                    if (motorizedMeasurementAbort) return;
                                    AddVsnLog($"Start to find {pivotAxis} pivot.");
                                    FindPivot(pivotAxis);
                                }
                                SavePivots();
                                if (motorizedMeasurementAbort) return;
                                AddVsnLog("Start to find CSHorg, Reset Probe.");
                                FindCSHorg(true);   // Probe 리셋
                            }
                            else if (axis == Axis.TX || axis == Axis.TY || axis == Axis.TZ)
                            {
                                FindPivot(axis);
                                if (motorizedMeasurementAbort) return;
                                AddVsnLog("Start to find CSHorg, Reset Probe.");
                                FindCSHorg(true);   // Probe 리셋
                            }
                            //  AutoCalibration 에서 이미 FindFidorg() 수행했으므로 따로 찾을 필요없다.

                            //if (motorizedMeasurementAbort) return;
                            //AddVsnLog("Start to find Fidorg");
                            //FindFidorg();

                            //SaveOQCCondition();
                        }

                        // 측정
                        //AxisCalibration(Axis.Z, 1750, true, false, false);
                        //AxisCalibration(Axis.Y, 1900, true, false, false);
                        //AxisCalibration(Axis.X, 1900, true, false, false);
                        //AxisCalibration(Axis.TY, 160, true, false, false);
                        //AxisCalibration(Axis.TX, 160, true, false, false);
                        //AxisCalibration(Axis.TZ, 160, true, false, false);

                        double[] loneWayStroke = null;
                        double[] lStep = null;
                        if (axis == Axis.ALL)
                        {
                            //MILlib.mFAL.mClearY1Y2Y3LUT = false;

                            loneWayStroke = new double[6] { 1550, 1700, 1400, 160, 170, 180 };  //  4 Line Mark
                            lStep = new double[6] { 50, 50, 50, 10, 10, 10 };

                            if (mNumRepeatInSweep == 100)
                                //lStep = new double[6] { 10, 10, 10, 0.6, 0.6, 0.6 };
                                lStep = new double[6] { 50, 50, 50, 10, 10, 10 };

                            for (int itr = 0; itr < itrCnt; itr++)
                            {
                                for (Axis sweepAxis = mStartAxis; sweepAxis <= Axis.TZ; sweepAxis++)
                                {
                                    if (bNeedMoreRepeat[(int)sweepAxis] == 0) continue;
                                    isCheckedSaveImg = chkSaveImg.Checked;
                                    FindCSHorg(true);   // Probe 리셋

                                    //double[] orgPos = MotorCurPos6D();
                                    //MotorXYZ(orgPos[0], orgPos[1]-800, orgPos[2]);
                                    //Thread.Sleep(1000);
                                    //var stabilizedDataList = new List<List<double[]>> { ScanAxis(sweepAxis, loneWayStroke[(int)sweepAxis], lStep[(int)sweepAxis], false, false, false) };
                                    //SaveMeasuredData(stabilizedDataList, $"{sweepAxis}_ScanA Y-800", "Scan");

                                    //MotorXYZ(orgPos[0], orgPos[1], orgPos[2]);
                                    //Thread.Sleep(1000);
                                    var stabilizedDataList = new List<List<double[]>> { ScanAxis(sweepAxis, loneWayStroke[(int)sweepAxis], lStep[(int)sweepAxis], false, false, false) };
                                    SaveMeasuredData(stabilizedDataList, $"{sweepAxis}_ScanA", "Scan");
                                bool b2ndOnly = itr == 0 && itrCnt > 1 && !cbP45_1Times.Checked;
                                if (itr < itrCnt - 1)
                                    bNeedMoreRepeat[(int)sweepAxis] += PolySinCos(stabilizedDataList[0], (int)sweepAxis, mNumRepeatInSweep, ++callIndex, true, b2ndOnly);   //  X, Y, Z 축 할때도 이 함수를 호출하는가?
                                else
                                    bNeedMoreRepeat[(int)sweepAxis] += PolySinCos(stabilizedDataList[0], (int)sweepAxis, mNumRepeatInSweep, ++callIndex, false, b2ndOnly);

                                    //MotorXYZ(orgPos[0], orgPos[1] + 800, orgPos[2]);
                                    //Thread.Sleep(1000);
                                    //stabilizedDataList = new List<List<double[]>> { ScanAxis(sweepAxis, loneWayStroke[(int)sweepAxis], lStep[(int)sweepAxis], false, false, false) };
                                    //SaveMeasuredData(stabilizedDataList, $"{sweepAxis}_ScanA Y+800", "Scan");

                                    //MotorXYZ(orgPos[0], orgPos[1], orgPos[2]);

                                    if (MILlib.mFAL.mClearY1Y2Y3LUT)
                                        AddVsnLog($"--- {sweepAxis} Axis / 6axes Scan without MicroYcal Completed ---");
                                    else
                                        AddVsnLog($"--- {sweepAxis} Axis / 6axes Scan with MicroYcal Completed ---");
                                }
                                if (mbLongTerm && itr < itrCnt - 1)
                                    Thread.Sleep(1800000);//  Waiting for 10minute
                            }
                        }
                        else if (step == 2 && (axis == Axis.X || axis == Axis.Y))
                        {
                            loneWayStroke = new double[2] { 1550, 1700 };
                            lStep = new double[2] { 2, 2 };
                            for (Axis sweepAxis = Axis.X; sweepAxis <= Axis.Y; sweepAxis++)
                            {
                                isCheckedSaveImg = chkSaveImg.Checked;
                                FindCSHorg(true);   // Probe 리셋

                                var stabilizedDataList = new List<List<double[]>> { FastScanAxis(sweepAxis, loneWayStroke[(int)sweepAxis], lStep[(int)sweepAxis], false, false, false) };
                                SaveMeasuredData(stabilizedDataList, $"{sweepAxis}_2um", "Scan");
                                if (MILlib.mFAL.mClearY1Y2Y3LUT)
                                    AddVsnLog($"--- {sweepAxis} Axis / 6axes Scan without MicroYcal Completed ---");
                                else
                                    AddVsnLog($"--- {sweepAxis} Axis / 6axes Scan with MicroYcal Completed ---");
                            }
                        }
                        else
                        {
                            for (int i = 0; i < itrCnt && bNeedMoreRepeat[(int)axis] != 0; i++)
                            {
                                var stabilizedDataList = new List<List<double[]>> { ScanAxis(axis, onewayStroke, step, isCheckedSaveImg, false, false) };
                                SaveMeasuredData(stabilizedDataList, $"{axis}_Scan", "Scan");
                                if (i < itrCnt - 1)
                                    bNeedMoreRepeat[(int)axis] += PolySinCos(stabilizedDataList[0], (int)axis, mNumRepeatInSweep, ++callIndex, true);
                                else
                                    bNeedMoreRepeat[(int)axis] += PolySinCos(stabilizedDataList[0], (int)axis, mNumRepeatInSweep, ++callIndex, false);
                                AddVsnLog($"--- {i + 1}번째 {axis} Axis Scan Completed ---");
                            }
                        }
                    });
                }
                else
                {
                    MessageBox.Show("Please check the axis, stroke, and step values.", "Input Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                AddVsnLog($"RunScanTest failed: {ex.Message}");
            }
            finally
            {

                motorizedMeasurementRun = false;
                motorizedMeasurementAbort = false;
                if (InvokeRequired)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        btnScan.Enabled = true;
                        btnScan.Text = "Scan";
                    });
                }
                else
                {
                    btnScan.Enabled = true;
                    btnScan.Text = "Scan";

                }
                AddVsnLog("Sweep Test Finished");
            }
        }


        //private async void btnScan_Click(object sender, EventArgs e)
        //{
        //    if (motorizedMeasurementRun)
        //    {
        //        motorizedMeasurementAbort = true;
        //        btnScan.Enabled = false;
        //        return;
        //    }

        //    motorizedMeasurementRun = true;
        //    btnScan.Text = "Stop";


        //    try
        //    {
        //        for (int i = 0; i < 10; i++)
        //        {
        //            await Task.Run(() =>
        //            {
        //                AddVsnLog($"{i + 1}" + "번쨰 Pivot 찾기");
        //                if (motorizedMeasurementAbort) return;
        //                AddVsnLog("Start to find CSHorg");
        //                FindCSHorg();


        //                for (Axis pivotAxis = Axis.TX; pivotAxis <= Axis.TZ; pivotAxis++)
        //                {
        //                    if (motorizedMeasurementAbort) return;
        //                    AddVsnLog($"Start to find {pivotAxis} pivot.");
        //                    FindPivot(pivotAxis);
        //                }
        //                string dir = m__G.m_RootDirectory + "\\Result\\PivotTest\\";
        //                string pivotFile = dir + "PivotTest_10Times.csv";
        //                Directory.CreateDirectory(dir);

        //                bool fileExists = File.Exists(pivotFile);

        //                using (StreamWriter wr = new StreamWriter(pivotFile, true))
        //                {
        //                    if (!fileExists)
        //                    {
        //                        wr.WriteLine("Index,X.X,X.Y,X.Z,Y.X,Y.Y,Y.Z,Z.X,Z.Y,Z.Z");
        //                    }

        //                    wr.WriteLine($"{i}," +
        //                        $"{mHexapodPivots[0].X:F7}," +
        //                        $"{mHexapodPivots[0].Y:F7}," +
        //                        $"{mHexapodPivots[0].Z:F7}," +
        //                        $"{mHexapodPivots[1].X:F7}," +
        //                        $"{mHexapodPivots[1].Y:F7}," +
        //                        $"{mHexapodPivots[1].Z:F7}," +
        //                        $"{mHexapodPivots[2].X:F7}," +
        //                        $"{mHexapodPivots[2].Y:F7}," +
        //                        $"{mHexapodPivots[2].Z:F7}");
        //                }
        //            });

        //            if (motorizedMeasurementAbort)
        //                break;

        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        AddVsnLog($"failed: {ex.Message}");
        //    }
        //    finally
        //    {

        //        motorizedMeasurementRun = false;
        //        motorizedMeasurementAbort = false;
        //        btnScan.Enabled = true;
        //        btnScan.Text = "Scan";
        //        AddVsnLog("Pivot test finished");
        //    }
        //}

        private async void btnAutoCal_Click(object sender, EventArgs e)
        {
            if (motorizedMeasurementRun)
            {
                AddVsnLog($"Stop EastScale due to motorizedMeasurementRun");
                motorizedMeasurementAbort = true;
                btnAutoCal.Enabled = false;
                return;
            }

            Stopwatch sw = new Stopwatch();
            sw.Start();


            motorizedMeasurementRun = true;
            MILlib.mFAL.mClearY1Y2Y3LUT = !cbMicroYcal.Checked;
            btnAutoCal.Text = "Stop";

            string DoNotTouchPathName = m__G.m_RootDirectory + "\\DoNotTouch\\";
            string scaleNthetaFile = DoNotTouchPathName + "ScaleNTheta" + camID0 + ".txt";
            string scaleNthetaFile1st = DoNotTouchPathName + "ScaleNTheta" + camID0 + "_1st.txt";
            string scaleNthetaFileOrg = DoNotTouchPathName + "ScaleNTheta" + camID0 + "_Org.txt";
            try
            {
                if (File.Exists(scaleNthetaFile1st))
                    File.Delete(scaleNthetaFile1st);

                if (File.Exists(scaleNthetaFile))
                    File.Copy(scaleNthetaFile, scaleNthetaFile1st);
            }
            catch (Exception ex)
            {
                File.Copy(scaleNthetaFile, scaleNthetaFileOrg);
            }


            try
            {
                await Task.Run(() =>
                {
                    AutoCalibration(true);
                });



            }
            finally
            {


            }
            motorizedMeasurementRun = false;
            btnAutoCal.Enabled = true;
            btnAutoCal.Text = "Re-Calibration";
            Thread.Sleep(500);
            RunScanTest();

            motorizedMeasurementRun = false;
            motorizedMeasurementAbort = false;


        }

        private async void btnEastScale_Click(object sender, EventArgs e)
        {
            if (motorizedMeasurementRun)
            {
                AddVsnLog($"Stop EastScale due to motorizedMeasurementRun");
                motorizedMeasurementAbort = true;
                btnEastScale.Enabled = false;
                return;
            }

            Stopwatch sw = new Stopwatch();
            sw.Start();

            motorizedMeasurementRun = true;
            btnEastScale.Text = "Stop";
            MILlib.mFAL.mClearY1Y2Y3LUT = !cbMicroYcal.Checked;


            bool res = false;

            try
            {
                await Task.Run(() =>
                {
                    AddVsnLog("Reset scales");
                    InitializeScaleNTheta();
                    MILlib.mFAL.SetPrismCalfactors(ms_p45, ms_pTX);
                    MILlib.mFAL.mFZM.SetScales(ms_scaleX, ms_scaleY, ms_scaleZ, ms_scaleTX, ms_scaleTY, ms_scaleTZ, ms_EastViewYPscale,
                                                     ms_XtoYst, ms_XtoZst, ms_XtoTXst, ms_XtoTYst, ms_XtoTZst,
                                                     ms_YtoXst, ms_YtoZst, ms_YtoTXst, ms_YtoTYst, ms_YtoTZst,
                                                     ms_ZtoXst, ms_ZtoYst, ms_ZtoTXst, ms_ZtoTYst, ms_ZtoTZst,
                                                     ms_TXtoTYst, ms_TXtoTZst,
                                                     ms_TYtoTXst, ms_TYtoTZst,
                                                     ms_TZtoTXst, ms_TZtoTYst,
                                                     ms_XJtoXst, ms_YJtoYst, ms_ZJtoZst,
                                                     ms_TZtoZst,
                                                     ms_TXtoXst, ms_TXtoYst, ms_TXtoZst,
                                                     ms_TYtoXst, ms_TYtoYst, ms_TYtoZst,
                                                     ms_TZtoXst, ms_TZtoYst, ms_txSin[0], ms_tySin[0], ms_tzSin[0], ms_txCos[0], ms_tyCos[0], ms_tzCos[0]
                                                );
                    SaveScaleNTheta();  //  초기화목적
                    AddVsnLog("Find CSHorg");
                    FindCSHorg(true);

                    CalculateTopRotation(mCalibrationFullData[mCalibrationFullData.Count - 1]);
                    AddVsnLog("Start East-Side View YP Calibration");
                    AddVsnLog("Start baseline measurement");
                    res = EastViewCalibration();
                    AddVsnLog("Finish East-Side View YP Calibration");
                });

            }
            catch (Exception ex)
            {
                AddVsnLog($"Catch Failure: {ex.Message}");
            }
            finally
            {
                motorizedMeasurementRun = false;
                motorizedMeasurementAbort = false;
                btnEastScale.Enabled = true;
                btnEastScale.Text = "East Scale";
            }
            if (!res)
            {
                AddVsnLog($"East Scale Fail. Adjust EastView. Elapsed Time : {sw.ElapsedMilliseconds}ms");
                return;
            }
            ////////////////////////////////////////////////////////////
            ////////////////////////////////////////////////////////////
            ////////////////////////////////////////////////////////////
            if (motorizedMeasurementRun)
            {
                motorizedMeasurementAbort = true;
                btnEastScale.Enabled = false;
                return;
            }

            motorizedMeasurementRun = true;
            btnEastScale.Text = "Stop";
            try
            {
                await Task.Run(() =>
                {
                    AutoCalibration();
                });

            }
            catch (Exception ex)
            {
                AddVsnLog($"Catch Failure: {ex.Message}");
            }
            finally
            {
                motorizedMeasurementRun = false;
                motorizedMeasurementAbort = false;
                btnEastScale.Enabled = true;
                btnEastScale.Text = "East Scale";
            }
            ////////////////////////////////////////////////////////////
            ////////////////////////////////////////////////////////////
            ////////////////////////////////////////////////////////////
            Thread.Sleep(500);
            RunScanTest();

            AddVsnLog($"All completed. Elapsed Time : {sw.ElapsedMilliseconds}ms");

        }

        private void CalculateTopRotation(double[] stabilizedData)
        {
            double topRotation = stabilizedData[13] - stabilizedData[15];

            string isPass = Math.Abs(topRotation) < 2 ? "Pass" : "Fail";
            AddVsnLog($"Top YP : {topRotation:f3} ({isPass})");
        }
        private void AddTbInfo(string lstr)
        {
            if (tbVsnLog.InvokeRequired)
                BeginInvoke((MethodInvoker)delegate
                {
                    tbInfo.Text += lstr + "\r\n";
                    tbInfo.SelectionStart = tbInfo.Text.Length;
                    tbInfo.ScrollToCaret();
                });
            else
            {
                tbInfo.Text += lstr + "\r\n";
                tbInfo.SelectionStart = tbInfo.Text.Length;
                tbInfo.ScrollToCaret();
            }
        }

        private void AddVsnLog(string lstr)
        {
            if (tbVsnLog.InvokeRequired)
                BeginInvoke((MethodInvoker)delegate
                {
                    tbVsnLog.Text += lstr + "\r\n";
                    tbVsnLog.SelectionStart = tbVsnLog.Text.Length;
                    tbVsnLog.ScrollToCaret();
                });
            else
            {
                tbVsnLog.Text += lstr + "\r\n";
                tbVsnLog.SelectionStart = tbVsnLog.Text.Length;
                tbVsnLog.ScrollToCaret();
            }

        }

        private void SettbUnCalibratedInfoVisible(bool visible)
        {
            tbUncalibratedInfo.BeginInvoke(new Action(() => { tbUncalibratedInfo.Visible = visible; }));
        }



        private void FVision_FormClosed(object sender, FormClosedEventArgs e)
        {

        }

        private async void btnRangeTest_Click(object sender, EventArgs e)
        {
            if (motorizedMeasurementRun)
            {
                AddVsnLog($"Stop RangeTest due to motorizedMeasurementRun");
                motorizedMeasurementAbort = true;
                btnRangeTest.Enabled = false;
                return;
            }

            motorizedMeasurementRun = true;
            btnRangeTest.Text = "Stop";
            
            double xOnewayStroke = 1550;    //  4Line
            double yOnewayStroke = 1700;    //  4Line
            double zOnewayStroke = 1400;    //  4Line

            List<List<double[]>> stabilizedDataList = new List<List<double[]>>();
            int sdi = 0;
            string fileName = "";

            try
            {
                await Task.Run(() =>
                {
                    // Stroke 범위 내에서 측정 가능한지 확인
                    FindCSHorg();
                    double[] orgPos = MotorCurPos6D();

                    // X
                    stabilizedDataList.Add(FastScanAxis(Axis.X, xOnewayStroke, 20, false, false, false, null, 0, 1, 0));
                    fileName = $"{m__G.m_RootDirectory}\\Result\\RawData\\RangeTest_X.csv";
                    File.WriteAllLines(fileName, stabilizedDataList[sdi++].Select(row => string.Join(",", row.Select(v => v.ToString("F6")))));
                    MotorMoveAbs6D(orgPos[0], orgPos[1], orgPos[2], orgPos[3], orgPos[4], orgPos[5]);

                    // Y
                    stabilizedDataList.Add(FastScanAxis(Axis.Y, yOnewayStroke, 20, false, false, false, null, 0, 1, 0));
                    fileName = $"{m__G.m_RootDirectory}\\Result\\RawData\\RangeTest_Y.csv";
                    File.WriteAllLines(fileName, stabilizedDataList[sdi++].Select(row => string.Join(",", row.Select(v => v.ToString("F6")))));
                    MotorMoveAbs6D(orgPos[0], orgPos[1], orgPos[2], orgPos[3], orgPos[4], orgPos[5]);

                    // Z
                    stabilizedDataList.Add(FastScanAxis(Axis.Z, zOnewayStroke, 20, false, false, false, null, 0, 1, 0));
                    fileName = $"{m__G.m_RootDirectory}\\Result\\RawData\\RangeTest_Z.csv";
                    File.WriteAllLines(fileName, stabilizedDataList[sdi++].Select(row => string.Join(",", row.Select(v => v.ToString("F6")))));
                    MotorMoveAbs6D(orgPos[0], orgPos[1], orgPos[2], orgPos[3], orgPos[4], orgPos[5]);
                });
            }
            catch (Exception ex)
            {
                AddVsnLog($"failed: {ex.Message}");
            }
            finally
            {
                motorizedMeasurementRun = false;
                motorizedMeasurementAbort = false;
                btnRangeTest.Enabled = true;
                btnRangeTest.Text = "Range Test";
            }
        }

        private void FVision_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (IsVisionDesigner) return;

            if (m__G.mGageCounter != null)
            {
                if (m__G.m_bCalibrationModel)
                {
                    m__G.mGageCounter.CloseAllport();
                    m__G.mGageCounter.DisposAllport();
                }
            }
        }

        private void btnAddMaster_Click(object sender, EventArgs e)
        {
            //if (MasterList.Items.Count >= 3) { return; }
            SaveTXTYZeroOffset(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, true);
            InitMasterZeroList();
            MasterList.SelectedIndex = GetMasterZeroCount() - 1;
        }

        private void MasterList_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (MasterList.SelectedItem == null) return;
            string selectedItem = MasterList.SelectedItem.ToString();
            int index = MasterList.SelectedIndex;
            if (index == 0)
                SetMasterZeroIndex(0);
            else
                SetMasterZeroIndex(3);

            txtMsaterNum.Text = GetMasterZeroIndex().ToString();
        }

        private void btnDeleteMaster_Click(object sender, EventArgs e)
        {
            if (MasterList.SelectedItem == null || MasterList.Items.Count <= 0) return;
            string filename = m__G.m_RootDirectory + "\\DoNotTouch\\OffsetZero\\" + MasterList.SelectedItem.ToString();
            File.Delete(filename);
            InitMasterZeroList();
            MasterList.SelectedIndex = GetMasterZeroCount() - 1;
        }

        private void FVision_VisibleChanged(object sender, EventArgs e)
        {
            if (IsVisionDesigner) return;

            ResetMasterTiltPanel();
            if (!Visible)
                VisibleAdmin(false);

            if (Visible)
            {
#if OFFLINE
                VisibleAdmin(true);     //  OFFLINE : 비밀번호 없이 Admin Mode 기본
#endif
                InitMasterZeroList();
                //MasterList.SelectedIndex = GetMasterZeroIndex();
            }
        }

        private async void btnRepeatTest_Click(object sender, EventArgs e)
        {
            if (motorizedMeasurementRun)
            {
                AddVsnLog($"Stop RepeatTest due to motorizedMeasurementRun");
                motorizedMeasurementAbort = true;
                btnRepeatTest.Enabled = false;
                return;
            }

            motorizedMeasurementRun = true;
            btnRepeatTest.Text = "Stop";

            try
            {
                if (cboAxis.SelectedItem != null &&
                double.TryParse(tbMaxStroke.Text, out double onewayStroke) &&
                double.TryParse(tbStep.Text, out double step) &&
                (onewayStroke * 2 >= step))
                {
                    Axis axis = (Axis)cboAxis.SelectedItem;
                    bool isCheckedProbeReset = chkProbeReset.Checked;

                    if (LoadOQCcondition() == false)
                    {
                        MessageBox.Show("Fail to Load OQC Condition");
                    }

                    await Task.Run(() =>
                    {

                        if (motorizedMeasurementAbort) return;
                        AddVsnLog("Start to find CSHorg");
                        FindCSHorg();
                        if (isCheckedProbeReset)
                        {
                            for (Axis pivotAxis = Axis.TX; pivotAxis <= Axis.TZ; pivotAxis++)
                            {
                                if (motorizedMeasurementAbort) return;
                                AddVsnLog($"Start to find {pivotAxis} pivot.");
                                FindPivot(pivotAxis);
                            }
                            SavePivots();

                            AddVsnLog("Start to find CSHorg");
                            FindCSHorg(true);

                            if (motorizedMeasurementAbort) return;
                            AddVsnLog("Start to find Fidorg");
                            FindFidorg();

                            SaveOQCCondition();
                        }

                        var stabilizedData = ScanAxis(axis, onewayStroke, step, false, false, false, null, 0, 20);
                        var stabilizedDataList = new List<List<double[]>> { stabilizedData };
                        SaveMeasuredData(stabilizedDataList, $"{axis}_Repeat", "Repeat");

                    });
                }
                else
                {
                    MessageBox.Show("Please check the axis, stroke, and step values.", "Input Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                AddVsnLog($"failed: {ex.Message}");
            }
            finally
            {
                motorizedMeasurementRun = false;
                motorizedMeasurementAbort = false;
                btnRepeatTest.Enabled = true;
                btnRepeatTest.Text = "Repeat Test";
            }
        }

        private void cboAxis_SelectedIndexChanged(object sender, EventArgs e)
        {
            Axis axis = (Axis)cboAxis.SelectedItem;

            switch (axis)
            {
                case Axis.X:
                    {
                        tbMaxStroke.Text = "1550";  //  4 Line
                        tbStep.Text = "50";
                        break;
                    }
                case Axis.Y:
                    {
                        tbMaxStroke.Text = "1700";  //  4 Line
                        tbStep.Text = "50";
                        break;
                    }
                case Axis.Z:
                    {
                        tbMaxStroke.Text = "1400";  //  4 Line
                        tbStep.Text = "50";
                        break;
                    }
                case Axis.TX:
                    {
                        tbMaxStroke.Text = "160";  //  4 Line
                        tbStep.Text = "10";
                        break;
                    }
                case Axis.TY:
                    {
                        tbMaxStroke.Text = "170";  //  4 Line
                        tbStep.Text = "10";
                        break;
                    }
                case Axis.TZ:
                    {
                        tbMaxStroke.Text = "180";  //  4 Line
                        tbStep.Text = "10";
                        break;
                    }

            }
        }
        private void button3_Click(object sender, EventArgs e)
        {
            cbContinuosMode.Checked = false;

            FindCarrierToDummyShift();

            CameraReset(2, true);
        }

        public double[] mPhiThetaPsi = new double[3];
        private void btnApplyEulerAngle_Click(object sender, EventArgs e)
        {
            double sX = double.Parse(tbEulerSX.Text);   // um
            double sY = double.Parse(tbEulerSY.Text);   // um
            double sZ = double.Parse(tbEulerSZ.Text);   // um

            if (Math.Abs(sY) > Math.Abs(sX) && Math.Abs(sY) > Math.Abs(sZ))
            {
                mPhiThetaPsi[0] = -Math.Atan(sZ / sY);
                mPhiThetaPsi[1] = 0;
                mPhiThetaPsi[2] = -Math.Atan(-sX / sY);
            }
            else if (Math.Abs(sX) > Math.Abs(sY) && Math.Abs(sX) > Math.Abs(sZ))
            {
                mPhiThetaPsi[0] = 0;
                mPhiThetaPsi[1] = -Math.Atan(-sZ / sX);
                mPhiThetaPsi[2] = -Math.Atan(sY / sX);
            }
            else if (Math.Abs(sZ) > Math.Abs(sY) && Math.Abs(sZ) > Math.Abs(sX))
            {
                mPhiThetaPsi[0] = -Math.Atan(-sY / sZ);
                mPhiThetaPsi[1] = -Math.Atan(sX / sZ);
                mPhiThetaPsi[2] = 0;
            }
            tbEulerPhi.Text = (mPhiThetaPsi[0] * 180 / Math.PI).ToString("F2");
            tbEulerTheta.Text = (mPhiThetaPsi[1] * 180 / Math.PI).ToString("F2");
            tbEulerPsi.Text = (mPhiThetaPsi[2] * 180 / Math.PI).ToString("F2");

            MILlib.mFAL.SetEulerAngle(mPhiThetaPsi);
            string eulerFile = m__G.m_RootDirectory + "\\DoNotTouch\\EulerAngle" + camID0 + ".txt";
            StreamWriter wr = new StreamWriter(eulerFile);
            wr.WriteLine(mPhiThetaPsi[0].ToString("F8"));
            wr.WriteLine(mPhiThetaPsi[1].ToString("F8"));
            wr.WriteLine(mPhiThetaPsi[2].ToString("F8"));
            wr.Close();



            //  Debugging : Verification
            //double[,] EulerR = new double[3,3];
            //MILlib.mFAL.mFZM.RotationEuler(mPhiThetaPsi[0], mPhiThetaPsi[1], mPhiThetaPsi[2], ref EulerR);
            //double[] curPos = new double[3] ;
            //curPos[0] = sX;
            //curPos[1] = sY;
            //curPos[2] = sZ;

            //double[] RotatedCurPos = new double[3] { 0,0,0 };
            //MILlib.mFAL.mFZM.MatrixCross(ref EulerR, ref curPos, ref RotatedCurPos,3);

            //tbVsnLog.Text = RotatedCurPos[0].ToString("F2") + "\t" + RotatedCurPos[1].ToString("F1") + "\t" + RotatedCurPos[2].ToString("F1") + "\r\n";
            //tbVsnLog.SelectionStart = tbVsnLog.Text.Length;
            //tbVsnLog.ScrollToCaret();
        }
        public void UpdateEulerAngle()
        {
            tbEulerPhi.Text = (mPhiThetaPsi[0] * 180 / Math.PI).ToString("F2");
            tbEulerTheta.Text = (mPhiThetaPsi[1] * 180 / Math.PI).ToString("F2");
            tbEulerPsi.Text = (mPhiThetaPsi[2] * 180 / Math.PI).ToString("F2");
        }

        public string mDataFile100 = "";
        private CancellationTokenSource prism45Cts;

        private async void btn45Test_Click(object sender, EventArgs e)
        {

            if (motorizedMeasurementRun)
            {
                prism45Cts?.Cancel();
                AddVsnLog($"Stop P45Test due to motorizedMeasurementRun");
                motorizedMeasurementAbort = true;
                btn45Test.Enabled = false;
                return;
            }

            Stopwatch sw = new Stopwatch();
            sw.Start();

            motorizedMeasurementRun = true;
            btn45Test.Text = "Stop";
            btn45Test.BackgroundImage = CSH030Ex.Properties.Resources.BtnYP;
            cboAxis.SelectedItem = Axis.ALL;

            manualLED = false;


            try
            {
                TimeSpan targetTime = new TimeSpan(8, 0, 0);   // 오전 8시
                DateTime now = DateTime.Now;
                DateTime todayTarget = DateTime.Today.Add(targetTime);

                // 이미 목표 시각이 지났으면 내일로 넘김
                if (now > todayTarget)
                    todayTarget = todayTarget.AddDays(1);

                TimeSpan waitTime = todayTarget - now;

                prism45Cts = new CancellationTokenSource();
                var token = prism45Cts.Token;

                // 시간 예약 해제
                //await Task.Delay(waitTime, token);
                int itrCnt = 2;
                if (cbP45_1Times.Checked)
                {
                    itrCnt = 1;
                }
                if (cbLongTerm.Checked)
                {
                    mbLongTerm = true;
                    itrCnt = 30;
                }
                else
                    mbLongTerm = false;

                await Task.Run(() =>
                {
                    LoadScaleNTheta();
                    AddVsnLog($"Turn On Lighting.");
                    m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
                    m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
                    //Prism45SeparationTest();
                    //MILlib.mFAL.mFZM.SetTXTYOffset(0, 0, 0, 0, 0, 0); // Prism45SeparationTest사용할때는 SetTXTYOffset써야함.
                    Thread.Sleep(1000);

                    Prism45Test(itrCnt, true);
                    //Prism45Test2(itrCnt);

                }, token);
            }
            catch (Exception ex)
            {
                AddVsnLog($"Failed: {ex.Message}");
            }
            finally
            {
                MotorSetHCS(0, 0, 0); // 좌표계 원상복귀
                motorizedMeasurementRun = false;
                motorizedMeasurementAbort = false;
                btn45Test.Enabled = true;
                btn45Test.Text = "P45 C";
                btn45Test.BackgroundImage = CSH030Ex.Properties.Resources.BtnGN;

            }
            AddVsnLog($"All completed. Elapsed Time : {sw.ElapsedMilliseconds}ms");

        }

        private async void btnPTX_Click(object sender, EventArgs e)
        {
            if (motorizedMeasurementRun)
            {
                prism45Cts?.Cancel();
                AddVsnLog($"Stop P45Test due to motorizedMeasurementRun");
                motorizedMeasurementAbort = true;
                btnPTX.Enabled = false;
                return;
            }

            Stopwatch sw = new Stopwatch();
            sw.Start();

            motorizedMeasurementRun = true;
            btnPTX.Text = "Stop";
            btnPTX.BackgroundImage = CSH030Ex.Properties.Resources.BtnYP;
            cboAxis.SelectedItem = Axis.ALL;

            manualLED = false;


            try
            {
                TimeSpan targetTime = new TimeSpan(8, 0, 0);   // 오전 8시
                DateTime now = DateTime.Now;
                DateTime todayTarget = DateTime.Today.Add(targetTime);

                // 이미 목표 시각이 지났으면 내일로 넘김
                if (now > todayTarget)
                    todayTarget = todayTarget.AddDays(1);

                TimeSpan waitTime = todayTarget - now;

                prism45Cts = new CancellationTokenSource();
                var token = prism45Cts.Token;

                // 시간 예약 해제
                //await Task.Delay(waitTime, token);
                int itrCnt = 2;
                if (cbP45_1Times.Checked)
                {
                    itrCnt = 1;
                }
                if (cbLongTerm.Checked)
                {
                    mbLongTerm = true;
                    itrCnt = 30;
                }
                else
                    mbLongTerm = false;

                await Task.Run(() =>
                {
                    LoadScaleNTheta();
                    AddVsnLog($"Turn On Lighting.");
                    m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
                    m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
                    //Prism45SeparationTest();
                    //MILlib.mFAL.mFZM.SetTXTYOffset(0, 0, 0, 0, 0, 0); // Prism45SeparationTest사용할때는 SetTXTYOffset써야함.
                    Thread.Sleep(1000);

                    Prism45Test(itrCnt, false);
                    //Prism45Test2(itrCnt);

                }, token);
            }
            catch (Exception ex)
            {
                AddVsnLog($"Failed: {ex.Message}");
            }
            finally
            {
                MotorSetHCS(0, 0, 0); // 좌표계 원상복귀
                motorizedMeasurementRun = false;
                motorizedMeasurementAbort = false;
                btnPTX.Enabled = true;
                btnPTX.Text = "PTX C";
                btnPTX.BackgroundImage = CSH030Ex.Properties.Resources.BtnGN;

            }
            AddVsnLog($"All completed. Elapsed Time : {sw.ElapsedMilliseconds}ms");

        }


        // 3 -> -3 deg 구동   // xyz stage 만
        public void Prism45SeparationTest()
        {
            if (motorizedMeasurementAbort) return;

            var psweeXYZPoints = LoadPsweepXYZPoints();

            for (int iAxis = 3; iAxis < 6; iAxis++)
            {
                mDataFile100 = "";
                Axis axis = (Axis)iAxis;
                Axis prismAxis = Axis.TX;

                // 헥사 포드 TZ 생략(= Prism45 TX 생략)
                if (axis == Axis.TZ || axis == Axis.TY) continue;

                switch (axis)
                {
                    case Axis.TX:
                        prismAxis = Axis.TY;
                        break;
                    case Axis.TY:
                        prismAxis = Axis.TZ;
                        break;

                    case Axis.TZ:
                        prismAxis = Axis.TX;
                        break;
                }

                MILlib.mFAL.mFZM.SetPrismZeroTXTZ(0, 0, 0);
                MILlib.mFAL.mFZM.SetTXTYOffset(0, 0, 0, 0, 0, 0);
                SingleFindMark();

                AddVsnLog("Start to find CSHorg");
                FindCSHorg();

                for (Axis pivotAxis = Axis.TX; pivotAxis <= Axis.TZ; pivotAxis++)
                {
                    if (motorizedMeasurementAbort) return;
                    AddVsnLog($"Start to find {pivotAxis} pivot.");
                    FindPivot(pivotAxis);
                }
                SavePivots();

                //if (motorizedMeasurementAbort) return;
                //AddVsnLog($"Start to find PrismCS {axis} Rotation");
                //FindPrismCSRotation(axis, 7000);
                //AddVsnLog($"Start to find PrismCS {axis} Pivot");
                //FindPrismCSPivot(axis);

                if (motorizedMeasurementAbort) return;
                AddVsnLog("Start to find CSHorg");
                FindCSHorg(true);

                if (motorizedMeasurementAbort) return;
                FindFidorg();
                SaveOQCCondition();

                mGageFullData.Clear();
                mCalibrationFullData.Clear();
                mPrismTXTYTZ.Clear();
                mStdevTXTYTZ.Clear();

                for (int i = 0; i < 5; i++)
                {
                    MotorMoveAbs6D(mCSHorg.X, mCSHorg.Y, mCSHorg.Z - i * 100, 0, 0, 0);
                    Thread.Sleep(300);
                    SingleFindMark();
                }
                //GrabInitalMark();   //  앞에 프리즘오프셋 추가되었으므로 주석처리

                double[] orgPos = MotorCurPos6D();

                mDataFile100 = $"PrismDrv_{prismAxis}_{DateTime.Now:yyMMdd_HHmmss}";

                //MotorSetPivot(PrismCSPivots[iAxis - 3].X, PrismCSPivots[iAxis - 3].Y, PrismCSPivots[iAxis - 3].Z);
                //MotorSetHCS(PrismCSRotations[iAxis - 3].X, PrismCSRotations[iAxis - 3].Y, PrismCSRotations[iAxis - 3].Z);
                var XYZPoints = psweeXYZPoints[iAxis - 3];

                AddVsnLog("Start to Measure");
                for (int repeatN = 0; repeatN < 5; repeatN++)   // 100회
                {
                    double onewayStroke = 3.2 * 60; // 3.0
                    double step = 0.01 * 60;    // 0.01

                    mAutoCalibrationIndex = 0;

                    // 시작 위치로 이동 + 백래쉬 제거를 위한 구동
                    // 회전
                    //for (int i = 0; i < 7; i++)
                    //{
                    //    if (motorizedMeasurementAbort) return;

                    //    if (i < 3)
                    //    {
                    //        MotorMoveAbsAxis(axis, orgPos[(int)axis] + (i + 1) * onewayStroke / 3);
                    //    }
                    //    else
                    //    {
                    //        MotorMoveAbsAxis(axis, orgPos[(int)axis] + onewayStroke + 15 - 5 * (i - 3));
                    //    }

                    //    Thread.Sleep(300);
                    //    SingleFindMark();
                    //}

                    // 병진
                    double[] xyzStartPoint = XYZPoints[640];
                    double[] curPos = new double[6];
                    for (int i = 0; i < 7; i++)
                    {
                        if (motorizedMeasurementAbort) return;


                        if (i < 3)
                        {
                            MotorXYZ(orgPos[0] + (i + 1) * xyzStartPoint[0] / 3,
                                     orgPos[1] + (i + 1) * xyzStartPoint[1] / 3,
                                     orgPos[2] + (i + 1) * xyzStartPoint[2] / 3);
                        }
                        else
                        {
                            if (i == 3)
                            {
                                curPos = MotorCurPos6D();
                            }

                            int dirX = curPos[0] > orgPos[0] ? 1 : -1;
                            int dirY = curPos[1] > orgPos[1] ? 1 : -1;
                            int dirZ = curPos[2] > orgPos[2] ? 1 : -1;

                            MotorXYZ(curPos[0] + dirX * (300 - 100 * (i - 3)),
                                     curPos[1] + dirY * (300 - 100 * (i - 3)),
                                     curPos[2] + dirZ * (300 - 100 * (i - 3)));
                        }


                        Thread.Sleep(300);
                        SingleFindMark();
                    }

                    // Error OFFSET 발생 방지
                    var orgMaster = mCalibrationFullData[mCalibrationFullData.Count() - 1];
                    double orgMasterX = orgMaster[16];   // um
                    double orgMasterY = orgMaster[17];   // um
                    double orgMasterZ = orgMaster[18];   // um
                    double orgMasterTx = orgMaster[19]; // min
                    double orgMasterTy = orgMaster[20]; // min
                    double orgMasterTz = orgMaster[21]; // min

                    // 현재 SetSignTXTY의 부호 고려. SignTX가 - 일때 사용자가 tbMasterTX.Text에 n을 입력하면 singn 초기화 값 기준인 orgMasterX -n으로 적용해야함.
                    if (m__G.m_bXTiltReverse)
                    {
                        orgMasterTx *= -1;
                    }

                    if (m__G.m_bYTiltReverse)
                    {
                        orgMasterTy *= -1;
                    }

                    // offset, sign 초기화
                    MILlib.mFAL.mFZM.SetTXTYOffset(0, 0, 0, 0, 0, 0);
                    MILlib.mFAL.mFZM.SetSignTXTY(false, false);
                    SingleFindMark();

                    var lastData = mCalibrationFullData[mCalibrationFullData.Count() - 1];

                    double lx = lastData[0];
                    double ly = lastData[1];
                    double lz = lastData[2];
                    double ltx = lastData[3];
                    double lty = lastData[4];
                    double ltz = lastData[5];

                    ////  ltx, lty, ltz 는 측정값 (min)
                    ////  masterTx, masterTy, masterTz  는 부호반전을 고려한 희망하는 값    (min)
                    ////  orgMasterTx, orgMasterTy, orgMasterTz 는 희망하는 값  (min)
                    MILlib.mFAL.mFZM.SetTXTYOffset((lx - orgMasterX) * Um_To_Pixel, (ly - orgMasterY) * Um_To_Pixel, (lz - orgMasterZ) * Um_To_Pixel, (ltx - orgMasterTx) * MIN_To_RAD, (lty - orgMasterTy) * MIN_To_RAD, (ltz - orgMasterTz) * MIN_To_RAD);
                    MILlib.mFAL.mFZM.SetSignTXTY(m__G.m_bXTiltReverse, m__G.m_bYTiltReverse);
                    Thread.Sleep(300);
                    SingleFindMark();

                    mGageFullData.Clear();
                    mCalibrationFullData.Clear();
                    mPrismTXTYTZ.Clear();
                    mStdevTXTYTZ.Clear();

                    // 측정 시작
                    // -3.2도 -> +3.2도 
                    for (int i = 0; i < XYZPoints.Count(); i++)
                    {
                        if (motorizedMeasurementAbort) return;

                        var XYZpoint = XYZPoints[640 - i];
                        MotorXYZ(orgPos[0] + XYZpoint[0], orgPos[1] + XYZpoint[1], orgPos[2]); //+ XYZpoint[2]);
                        // MotorMoveAbsAxis(axis, orgPos[(int)axis] + onewayStroke - step * i);

                        Thread.Sleep(600);
                        SingleFindMark();
                    }

                    // Data
                    var stabilizedDataList = new List<List<double[]>> { mCalibrationFullData.ToList() };
                    AppendMeasuredData(stabilizedDataList, mDataFile100, "Prism45");

                    MotorMoveAbs6D(orgPos[0], orgPos[1], orgPos[2], orgPos[3], orgPos[4], orgPos[5]);
                    Thread.Sleep(300);
                    SingleFindMark();
                }

                MILlib.mFAL.mFZM.SetTXTYOffset(0, 0, 0, 0, 0, 0);


                // 한 축 측정완료시 rawData 메일 전송
                //string attachFilePath = $"{m__G.m_RootDirectory}\\DoNotTouch\\Admin\\StabilizedData_{camID0}_{mDataFile100}.csv";
                //CWilliamEmailer.SendMailToWilliam($"Prism45 {prismAxis}축 구동측정", "Mail Test", attachFilePath);
            }

            MotorSetPivot(0, 0, 0);
            MotorMoveHome6D(); // = csh 위치 (스테이지 + 헥사포드 홈 복귀)
        }

        public void Prism45Test(int itrCnt = 1, bool pT45orpTX = true)
        {
            //  Hexapod 만 움직이는 Prism 구동 측정 시험

            if (motorizedMeasurementAbort) return;
            AddVsnLog("Start to find CSHorg");
            bool resetProbe = chkProbeReset.Checked;
            FindCSHorg(resetProbe);

            SingleFindMark();   //  측정 시험 시 Probe TZ1, TZ2 값을 각각 읽어들여야하고, Hexapod를 순수 Z 방향으로 이동시켰을 때 발생하는 probe 기울기를 보정해야한다.

            //////for (Axis pivotAxis = Axis.TX; pivotAxis <= Axis.TZ; pivotAxis++)
            //////{
            //////    if (motorizedMeasurementAbort) return;
            //////    AddVsnLog($"Start to find {pivotAxis} pivot.");
            //////    FindPivot(pivotAxis);
            //////}
            //////SavePivots();

            //////if (motorizedMeasurementAbort) return;
            //////AddVsnLog("Start to find CSHorg");
            //////FindCSHorg(true);

            //////if (motorizedMeasurementAbort) return;
            //////AddVsnLog("Start to find Fidorg");
            //////FindFidorg();

            //////SaveOQCCondition();


            int lNumRepeatInSweep = 1;
            mNumRepeatInSweep = 1;

            Axis pivotAxis;

            Axis curAxis = Axis.TY; //  pT45
            if (!pT45orpTX)
                curAxis = Axis.TZ;

            for (pivotAxis = curAxis; pivotAxis <= curAxis; pivotAxis++) //PTX 동작 시 TY -> TZ 필요
            {
                if (motorizedMeasurementAbort) return;
                //AddVsnLog($"Start to find PrismCS {pivotAxis} Rotation");

                //   아래함수의 기능이 뭔지 확인해봐야함. 
                //FindPrismCSRotation(pivotAxis, 6565); //  의미없음


                AddVsnLog($"Start to find PrismCS {pivotAxis} Pivot");

                ////   아래함수의 기능이 뭔지 확인해봐야함. 회전중심좌표를 찾는것 같음
                //FindPrismCSPivot(pivotAxis, 6565);
                FindPrismCSPivot(pivotAxis, 0);
            }

            //FindCSHorg(resetProbe);

            MotorMoveAbs6D(mCSHorg.X, mCSHorg.Y, mCSHorg.Z, 0, 0, 0);
            //GrabInitalMark();

            if (tbRepeatMeasure.Text.Length > 0)
                lNumRepeatInSweep = int.Parse(tbRepeatMeasure.Text);


            double uiStep = double.Parse(tbStep.Text);

            if (pivotAxis == Axis.TY)
            {
                AddVsnLog("SetPivot P45\t" + PrismCSPivots[1].X.ToString("F4") + "\t" + PrismCSPivots[1].Y.ToString("F4") + "\t" + PrismCSPivots[1].Z.ToString("F4"));
                MotorSetPivot(PrismCSPivots[1].X, PrismCSPivots[1].Y, PrismCSPivots[1].Z);
            }
            else
            {
                AddVsnLog("SetPivot PTX\t" + PrismCSPivots[2].X.ToString("F4") + "\t" + PrismCSPivots[2].Y.ToString("F4") + "\t" + PrismCSPivots[2].Z.ToString("F4"));
                MotorSetPivot(PrismCSPivots[2].X, PrismCSPivots[2].Y, PrismCSPivots[2].Z);
            }

            //AddVsnLog("SetPivot P45\t" + PrismCSPivots[1].X.ToString("F4") + "\t" + PrismCSPivots[1].Y.ToString("F4") + "\t" + PrismCSPivots[1].Z.ToString("F4"));
            //MotorSetPivot(PrismCSPivots[1].X, PrismCSPivots[1].Y, PrismCSPivots[1].Z);
            AddVsnLog("Start to Measure");

            // 측정
            int callIndex = 0;
            int bNeedMoreRepeat = 2;
            for (int itr = 0; itr < itrCnt; itr++)
            {

                int icurAxis = 4;
                if (!pT45orpTX)
                    icurAxis = 5;

                for (int i = icurAxis; i <= icurAxis; i++) //PTX 동작 시 4-5 -> 5-6
                {
                    mDataFile100 = "";
                    Axis axis = (Axis)i;
                    Axis prismAxis = Axis.TX;
                    if (i == 5)
                        prismAxis = Axis.TZ;

                    if (bNeedMoreRepeat == 0)
                    {
                        callIndex++;
                        continue;
                    }
                    //if (axis == Axis.TZ) return;

                    switch (axis)
                    {
                        case Axis.TX:
                            prismAxis = Axis.TY;
                            break;
                        case Axis.TY:
                            prismAxis = Axis.TZ;
                            break;

                        case Axis.TZ:
                            prismAxis = Axis.TX;
                            break;
                    }
                    mDataFile100 = $"PrismDrv_{prismAxis}_{DateTime.Now:yyMMdd_HHmmss}";

                    //  MotorSetHCS() 는 좌표계설정, 좌표계 설정이 Pivot 설정보다 앞서야 함 P45 에서는 좌표계 설정은 1회만 하면 됨.
                    //MotorSetHCS(PrismCSRotations[i - 3].X, PrismCSRotations[i - 3].Y, PrismCSRotations[i - 3].Z);

                    double onewayStroke = 3.0 * 60; //  +/- 180min
                                                    //double step = 0.01 * 60;    // 0.6min step 
                    double step = 10;    // 10min step 
                    if (uiStep < step)
                        step = uiStep;

                    mGageFullData.Clear();
                    mCalibrationFullData.Clear();
                    mPrismTXTYTZ.Clear();
                    mStdevTXTYTZ.Clear();

                    if (motorizedMeasurementAbort) return;
                    double orgPos = MotorCurPosAxis(axis);
                    Thread.Sleep(100);
                    mAutoCalibrationIndex = 0;


                    //SingleFindMark();   //  측정 시험 시 Probe TZ1, TZ2 값을 각각 읽어들여야하고, Hexapod를 순수 Z 방향으로 이동시켰을 때 발생하는 probe 기울기를 보정해야한다.


                    MotorSetHCS(45 * 60, 0, 0); // 그냥 이것이 P45 좌표계임.
                    Thread.Sleep(400);

                    // 회전
                    double[] targetPositions = new double[] { -(onewayStroke) / 3, -(onewayStroke) * 2 / 3, -onewayStroke - 15, -onewayStroke - 10, -onewayStroke - 5 };
                    if (motorizedMeasurementAbort) return;

                    // 누적된 데이터 Clear
                    mGageFullData.Clear();
                    mCalibrationFullData.Clear();
                    mPrismTXTYTZ.Clear();
                    mStdevTXTYTZ.Clear();

                    // 측정 시작
                    double movingStroke = -onewayStroke;
                    double pos = orgPos - onewayStroke;

                    mNumRepeatInSweep = lNumRepeatInSweep;

                    m__G.m_bPrismCS = true;

                    GrabInitalMark();
                    MotorMoveAbsAxis(axis, pos - 10);
                    Thread.Sleep(400);
                    while (movingStroke <= onewayStroke)
                    {
                        if (motorizedMeasurementAbort) return;
                        MotorMoveAbsAxis(axis, pos);
                        Thread.Sleep(400);
                        SingleFindMark();

                        pos += step;
                        movingStroke += step;
                    }
                    MotorMoveAbsAxis(axis, orgPos); // 헥사포드 복귀

                    // Data
                    var stabilizedDataList = new List<List<double[]>> { mCalibrationFullData.ToList() };
                    SaveMeasuredData(stabilizedDataList, $"{prismAxis}_Prsm", "Scan");
                    if (m__G.m_bPrismCS)
                    {
                        //if (itr < itrCnt - 1)
                        //    bNeedMoreRepeat += PolySinCos(stabilizedDataList[0], (int)Axis.TZ, mNumRepeatInSweep, ++callIndex, true);
                        //else
                        //    bNeedMoreRepeat += PolySinCos(stabilizedDataList[0], (int)Axis.TZ, mNumRepeatInSweep, ++callIndex, false);
                        if (i == 4)
                        {
                            if (itr < itrCnt - 1)
                                bNeedMoreRepeat += PolySinCos(stabilizedDataList[0], (int)Axis.TZ, mNumRepeatInSweep, ++callIndex, true, false, 7);
                            else
                                bNeedMoreRepeat += PolySinCos(stabilizedDataList[0], (int)Axis.TZ, mNumRepeatInSweep, ++callIndex, false, false, 7);
                        }
                        else if (i == 5)
                        {
                            if (itr < itrCnt - 1)
                                bNeedMoreRepeat += PolySinCos(stabilizedDataList[0], (int)Axis.TX, mNumRepeatInSweep, ++callIndex, true, false, 8);
                            else
                                bNeedMoreRepeat += PolySinCos(stabilizedDataList[0], (int)Axis.TX, mNumRepeatInSweep, ++callIndex, false, false, 8);
                        }
                    }

                    m__G.m_bPrismCS = false;
                }
                if (mbLongTerm && itr < itrCnt - 1)
                    Thread.Sleep(1800000);//  Waiting for 10minute

            }
            // 한 축 측정완료시 rawData 메일 전송
            //string attachFilePath = $"{m__G.m_RootDirectory}\\DoNotTouch\\Admin\\StabilizedData_{camID0}_{mDataFile100}.csv";
            //CWilliamEmailer.SendMailToWilliam($"Prism45 {prismAxis}축 구동측정", "Mail Test", attachFilePath);

            //  
            MotorSetHCS(0, 0, 0); // 좌표계 원상복귀
            MotorSetPivot(0, 0, 0);
        }
        private List<List<double[]>> LoadPsweepXYZPoints()
        {
            string filePath = @"C:\CSHTest\DoNotTouch\Admin\psweep_points.csv";
            string[] lines = File.ReadAllLines(filePath);

            List<double[]> psweepTXPoints = new List<double[]>();
            List<double[]> psweepTYPoints = new List<double[]>();
            List<double[]> psweepTZPoints = new List<double[]>();

            for (int row = 1; row < lines.Length; row++)
            {
                string[] values = lines[row].Split(',');

                psweepTXPoints.Add(new double[]
                {
                    double.Parse(values[1], CultureInfo.InvariantCulture),
                    double.Parse(values[2], CultureInfo.InvariantCulture),
                    double.Parse(values[3], CultureInfo.InvariantCulture)
                });

                psweepTYPoints.Add(new double[]
                {
                double.Parse(values[7], CultureInfo.InvariantCulture),
                double.Parse(values[8], CultureInfo.InvariantCulture),
                double.Parse(values[9], CultureInfo.InvariantCulture)
                });

                psweepTZPoints.Add(new double[]
                {
                double.Parse(values[13], CultureInfo.InvariantCulture),
                double.Parse(values[14], CultureInfo.InvariantCulture),
                double.Parse(values[15], CultureInfo.InvariantCulture)
                });
            }

            return new List<List<double[]>> { psweepTXPoints, psweepTYPoints, psweepTZPoints };
        }


        public Point3d[] PrismCSRotations = new Point3d[3];
        public Point3d[] PrismCSPivots = new Point3d[3];

        public void FindPrismCSRotation(Axis axis, double zOffsetPivot)
        {
            FindCSHorg();

            if (motorizedMeasurementAbort) return;

            List<double> targetList = new List<double>();
            double stroke = 3.0;
            double temp = -stroke;

            while (temp <= stroke)
            {
                targetList.Add(temp);
                temp += 0.5;
            }

            int m = targetList.Count;
            int n = 3;
            // 회전축 방향 벡터
            double[] normal0 = new double[n];   // 기준 법선 벡터
            double[] normalm = new double[n];   // 실제 법선 벡터
            double[] normal1 = new double[n];   // 설정 법선 벡터

            double rad45 = 45 * Math.PI / 180;
            switch (axis)
            {
                case Axis.TX:   //  Prism Y == CSH X == Hexapod X
                    normal0 = new double[] { 1, 0, 0 };
                    break;

                case Axis.TY:   //  Prism Z == CSH (0, 1 , -1) == Hexapod (0, 1 , -1) 
                    normal0 = new double[] { 0, Math.Cos(rad45), -Math.Sin(rad45) };
                    break;

                case Axis.TZ:   //  Prism X == CSH (0, 1 , 1) == Hexapod (0, 1 , 1) 
                    normal0 = new double[] { 0, Math.Cos(rad45), Math.Sin(rad45) };
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(axis), axis, "지원하지 않는 axis입니다.");
            }
            normal1 = new double[] { normal0[0], normal0[1], normal0[2] };

            // 디버깅

            List<Point3d> fullNormal1 = new List<Point3d>();   // 법선
            List<Point3d> fullArcmin = new List<Point3d>();   // 설정할 벡터
            List<Point3d> fullNormalm = new List<Point3d>();   // 설정할 벡터 -> 각도
            List<Point3d[]> fullApoints = new List<Point3d[]>();
            List<double> fullErrors = new List<double>();

            // 행렬 A
            double[,] A = new double[m, n];

            int itrCnt = 0;
            while (itrCnt++ < 15)
            {
                if (motorizedMeasurementAbort) return;

                AddVsnLog($"itrCnt: {itrCnt}");
                double txRad;
                double tyRad;
                double tzRad;

                switch (axis)
                {
                    //case Axis.TX:
                    //    {
                    //        txRad = 0;
                    //        tyRad = Math.Atan2(-normal1[2], Math.Sqrt(1 - normal1[2] * normal1[2])); // Y / X
                    //        tzRad = Math.Atan2(normal1[1], normal1[0]);  // Z
                    //        break;
                    //    }

                    //case Axis.TY:
                    //    {
                    //        txRad = Math.Atan2(normal1[2], Math.Sqrt(1 - normal1[2] * normal1[2]));
                    //        tyRad = 0;
                    //        tzRad = Math.Atan2(-normal1[0], normal1[1]);
                    //        break;
                    //    }

                    //case Axis.TZ:
                    //    {
                    //        txRad = Math.Atan2(-normal1[1], Math.Sqrt(1 - normal1[1] * normal1[1]));
                    //        tyRad = Math.Atan2(normal1[0], normal1[2]);
                    //        tzRad = 0;
                    //        break;
                    //    }

                    case Axis.TX:
                        {
                            txRad = 0;
                            tyRad = Math.Atan2(-normal1[2], normal1[0]); // Y / X
                            tzRad = Math.Atan2(normal1[1], Math.Sqrt(normal1[0] * normal1[0] + normal1[2] * normal1[2]));  // Z
                            break;
                        }

                    case Axis.TY:
                        {
                            txRad = Math.Atan2(normal1[2], normal1[1]);
                            tyRad = 0;
                            tzRad = Math.Atan2(-normal1[0], Math.Sqrt(normal1[1] * normal1[1] + normal1[2] * normal1[2]));
                            break;
                        }

                    case Axis.TZ:
                        {
                            txRad = Math.Atan2(-normal1[1], normal1[2]);
                            tyRad = Math.Atan2(normal1[0], Math.Sqrt(normal1[1] * normal1[1] + normal1[2] * normal1[2]));
                            tzRad = 0;
                            break;
                        }
                    default:
                        throw new ArgumentOutOfRangeException(nameof(axis), axis, "지원하지 않는 axis입니다.");
                }

                double txArcmin = -(txRad * 180.0 / Math.PI * 60.0);
                double tyArcmin = -(tyRad * 180.0 / Math.PI * 60.0);
                double tzArcmin = -(tzRad * 180.0 / Math.PI * 60.0);

                MotorSetPivot(mHexapodPivots[(int)(axis - 3)].X, mHexapodPivots[(int)(axis - 3)].Y, mHexapodPivots[(int)(axis - 3)].Z + zOffsetPivot);
                // 축 각도 설정
                MotorSetHCS(txArcmin, tyArcmin, tzArcmin);
                PrismCSRotations[(int)(axis - 3)] = new Point3d(txArcmin, tyArcmin, tzArcmin);

                // 디버깅
                fullNormal1.Add(new Point3d(normal1[0], normal1[1], normal1[2]));
                fullArcmin.Add(new Point3d(-txArcmin, -tyArcmin, -tzArcmin));

                //

                mCalibrationFullData.Clear();
                mGageFullData.Clear();

                double orgPos = MotorCurPosAxis(axis);

                foreach (var target in targetList)
                {
                    MotorMoveAbsAxis(axis, orgPos + target * 60);
                    Thread.Sleep(500);
                    SingleFindMark();
                }
                MotorMoveAbsAxis(axis, orgPos);

                // bZero
                double[] bZero = new double[m];

                // M 행렬: [x, y, z, 1]
                Point3d[] Apoints = new Point3d[m];
                var M = Matrix<double>.Build.Dense(m, 4);
                for (int i = 0; i < m; i++)
                {
                    M[i, 0] = mCalibrationFullData[i][0];   // um
                    M[i, 1] = mCalibrationFullData[i][1];   // um
                    M[i, 2] = mCalibrationFullData[i][2];   // um
                    M[i, 3] = 1.0;
                    Apoints[i] = new Point3d(M[i, 0], M[i, 1], M[i, 2]);
                }
                fullApoints.Add(Apoints);
                // SVD 수행
                var svd = M.Svd(true);
                MathNet.Numerics.LinearAlgebra.Vector<double> plane = svd.VT.Row(svd.VT.RowCount - 1);

                // 정규화 (optional)
                var normal = plane.SubVector(0, 3);
                plane = plane / normal.L2Norm();
                normalm = new double[] { plane[0], plane[1], plane[2] };
                double L = Math.Sqrt(normalm[0] * normalm[0] + normalm[1] * normalm[1] + normalm[2] * normalm[2]);

                //////for (int i = 0; i < m; i++)
                //////{
                //////    //  기존  ax + by + cz + 1 = 0;
                //////    //A[i, 0] = mCalibrationFullData[i][0];   // um
                //////    //A[i, 1] = mCalibrationFullData[i][1];   // um
                //////    //A[i, 2] = mCalibrationFullData[i][2];   // um

                //////    //bZero[i] = -1.0;

                //////    //  수정식 z = ax + by + d
                //////    A[i, 0] = mCalibrationFullData[i][0];   // um
                //////    A[i, 1] = mCalibrationFullData[i][1];   // um
                //////    A[i, 2] = 1;   // um

                //////    bZero[i] = mCalibrationFullData[i][2];

                //////}

                //////// 디버깅
                //////fullApoints.Add(Apoints);
                ////////

                //////// 평면방정식(a, b, c, d)를 구함 ( Least Squares 방식)
                //////double[,] AT = new double[n, m];
                //////m__G.mFAL.mFZM.MatrixTranspose(A, ref AT, n, m);

                //////double[,] AT_A_Inverse = new double[n, n];
                //////m__G.mFAL.mFZM.MatrixCross(ref AT, ref A, ref AT_A_Inverse, n, m);
                //////m__G.mFAL.mFZM.InverseU(ref AT_A_Inverse, n);

                //////double[] AT_bZero = new double[n];
                //////m__G.mFAL.mFZM.MatrixCross(ref AT, ref bZero, ref AT_bZero, n, m);

                //////// 법선벡터 기존
                ////////normalm = new double[n];
                ////////m__G.mFAL.mFZM.MatrixCross(ref AT_A_Inverse, ref AT_bZero, ref normalm, n);

                //////// 법선벡터 수정식
                //////double[] normalVector = new double[n];
                //////m__G.mFAL.mFZM.MatrixCross(ref AT_A_Inverse, ref AT_bZero, ref normalVector, n);
                //////normalm = new double[3] { normalVector[0], normalVector[1], -1 };

                //////double L = Math.Sqrt(normalm[0] * normalm[0] + normalm[1] * normalm[1] + normalm[2] * normalm[2]);
                //////normalm = new double[] { normalm[0] / L, normalm[1] / L, normalm[2] / L };

                // 두 벡터의 내적 계산
                double dot = normal0[0] * normalm[0] + normal0[1] * normalm[1] + normal0[2] * normalm[2];
                // 방향이 반대이면 내적이 < 0 → 뒤집어야 함
                if (dot < 0)
                {
                    for (int i = 0; i < 3; i++)
                        normalm[i] *= -1;  // 방향 반전
                }
                //  방향 오차 계산 ( arcmin )
                double errNmin = Math.Asin(Math.Sqrt((normal0[0] - normalm[0]) * (normal0[0] - normalm[0]) + (normal0[1] - normalm[1]) * (normal0[1] - normalm[1]) + (normal0[2] - normalm[2]) * (normal0[2] - normalm[2])) / 2) * 180 * 60 / Math.PI; //  min
                fullErrors.Add(errNmin);
                // 디버깅
                fullNormalm.Add(new Point3d(normalm[0], normalm[1], normalm[2]));
                //
                // 벡터 차: N0 - Nm
                double[] delta = new double[n];
                for (int i = 0; i < n; i++)
                {
                    delta[i] = normal0[i] - normalm[i];
                }

                // 오차 0.1deg  이하
                if (errNmin < 6)
                    break;

                for (int i = 0; i < n; i++)
                {
                    if (errNmin > 40)
                        normal1[i] += 0.5 * delta[i];
                    else if (errNmin > 10)
                        normal1[i] += 0.25 * delta[i];
                    else
                        normal1[i] += 0.15 * delta[i];
                }

                L = Math.Sqrt(normal1[0] * normal1[0] + normal1[1] * normal1[1] + normal1[2] * normal1[2]);
                normal1 = new double[] { normal1[0] / L, normal1[1] / L, normal1[2] / L };
            }

            MotorSetPivot(0, 0, 0);

            string strStabilizedFile = $"C:\\CSHTest\\DoNotTouch\\Admin\\normal.csv";
            //  Reset File
            //StreamWriter wr = new StreamWriter(strStabilizedFile);
            //wr.Close();

            string slstr = $"Normal1,X,Y,Z,Arcmin,X,Y,Z,Normalm,X,Y,Z,,,,,Error(min)\r\n";
            for (int i = 0; i < fullNormal1.Count; i++)
            {
                slstr += $"{i},{fullNormal1[i].X:F7},{fullNormal1[i].Y:F7},{fullNormal1[i].Z:F7}," +
                         $"{i},{fullArcmin[i].X:F7},{fullArcmin[i].Y:F7},{fullArcmin[i].Z:F7}," +
                         $"{i},{fullNormalm[i].X:F7},{fullNormalm[i].Y:F7},{fullNormalm[i].Z:F7},,,,,{fullErrors[i]:F7}\r\n";
            }

            slstr += "A,X,Y,Z\r\n";
            for (int i = 0; i < fullApoints.Count; i++)
            {
                for (int j = 0; j < fullApoints[i].Length; j++)
                {
                    slstr += $"{j},{fullApoints[i][j].X:F7},{fullApoints[i][j].Y:F7},{fullApoints[i][j].Z:F7}\r\n";

                }
            }
            File.AppendAllText(strStabilizedFile, slstr);
        }

        public void FindPrismCSPivot(Axis axis)
        {
            if (!m__G.m_bPrismCS) return;

            FindCSHorg();

            Point3d pivot = new Point3d(mHexapodPivots[(int)(axis - 3)].X, mHexapodPivots[(int)(axis - 3)].Y, mHexapodPivots[(int)(axis - 3)].Z);
            Point3d prismCSRotations = PrismCSRotations[(int)(axis - 3)];
            double[] orgPos = MotorCurPos6D();

            double rad45 = 45 * Math.PI / 180;

            switch (axis)
            {
                case Axis.TX:
                    {
                        double[,] T = BuildLocalFrameByAxis(axis, 0);

                        double[] tagetPos = new double[5] { -165, -160, 0, 160, 0 };   //  min   //  Probe 비대칭성때문에 임시로 범위조정함 160 이상 측정 불가.

                        double dy = 0;
                        double dz = 0;
                        double angle = 0;

                        double[] Xref = new double[2];
                        double[] X0 = new double[2];
                        double[] X1 = new double[2];
                        double[,] RX = new double[2, 2];
                        double[] RX0_X1 = new double[2];
                        double[] resPivot = new double[2];

                        int itrCnt = 0;

                        while (itrCnt++ < 10)
                        {
                            MotorSetPivot(pivot.X, pivot.Y, pivot.Z);
                            PrismCSPivots[(int)(axis - 3)] = new Point3d(pivot.X, pivot.Y, pivot.Z);
                            MotorSetHCS(prismCSRotations.X, prismCSRotations.Y, prismCSRotations.Z);

                            mCalibrationFullData.Clear();
                            mGageFullData.Clear();

                            for (int i = 0; i < 5; i++)
                            {
                                MotorMoveAbsAxis(Axis.TX, orgPos[3] + tagetPos[i]);
                                if (i > 0 && i < 4)
                                {
                                    Thread.Sleep(600);
                                }
                                SingleFindMark(true);
                            }

                            ///////////////////////////////////////////////////////////////////
                            double[] Pref = { mCalibrationFullData[2][0], mCalibrationFullData[2][1], mCalibrationFullData[2][2] };
                            double[] Pref_local = Transform(T, Pref, true);

                            double[] P0 = { mCalibrationFullData[1][0], mCalibrationFullData[1][1], mCalibrationFullData[1][2] };
                            double[] P1 = { mCalibrationFullData[3][0], mCalibrationFullData[3][1], mCalibrationFullData[3][2] };
                            double[] P0_local = Transform(T, P0, true);
                            double[] P1_local = Transform(T, P1, true);

                            // Pivot 결과 확인
                            dy = P1_local[1] - P0_local[1];
                            dz = P1_local[2] - P0_local[2];

                            AddVsnLog($"itr:{itrCnt}\tdy:{dy}\tdz:{dz}");
                            if (Math.Abs(dy) < 0.1 && Math.Abs(dz) < 0.1) break;
                            ///////////////////////////////////////////////////////////////////

                            // 0도일때 CSH (X,Y)
                            Xref[0] = Pref_local[1];
                            Xref[1] = -Pref_local[2];

                            ///////////////////////////////////////////////////////////////////

                            // Pivto XA 계산 
                            angle = mCalibrationFullData[3][19] - mCalibrationFullData[1][19];  //  min // Probe TX

                            X0[0] = P0_local[1]; //  Y pos um
                            X0[1] = -P0_local[2]; //  Z pos um

                            X1[0] = P1_local[1]; //  Y pos um
                            X1[1] = -P1_local[2]; //  Z pos um

                            m__G.mFAL.mFZM.RotationZ2x2(angle * MIN_To_RAD, ref RX);  //  2차원 회전행렬
                            m__G.mFAL.mFZM.MatrixCross(ref RX, ref X0, ref RX0_X1, 2);

                            RX0_X1[0] -= X1[0];
                            RX0_X1[1] -= X1[1];

                            RX[0, 0] -= 1;
                            RX[1, 1] -= 1;

                            m__G.mFAL.mFZM.InverseU(ref RX, 2);
                            m__G.mFAL.mFZM.MatrixCross(ref RX, ref RX0_X1, ref resPivot, 2);

                            pivot.Y = -(resPivot[0] - Xref[0]);
                            pivot.Z = (resPivot[1] - Xref[1]);

                            ///////////////////////////////////////////////////////////////////
                            P0 = new double[] { mCalibrationFullData[1][0], mCalibrationFullData[1][1], mCalibrationFullData[1][2] };
                            P1 = new double[] { mCalibrationFullData[2][0], mCalibrationFullData[2][1], mCalibrationFullData[2][2] };
                            P0_local = Transform(T, P0, true);
                            P1_local = Transform(T, P1, true);

                            // Pivto XA 계산 
                            angle = mCalibrationFullData[2][19] - mCalibrationFullData[1][19];  //  min

                            X0[0] = P0_local[1]; //  Y pos um
                            X0[1] = -P0_local[2]; //  Z pos um

                            X1[0] = P1_local[1]; //  Y pos um
                            X1[1] = -P1_local[2]; //  Z pos um

                            m__G.mFAL.mFZM.RotationZ2x2(angle * MIN_To_RAD, ref RX);
                            m__G.mFAL.mFZM.MatrixCross(ref RX, ref X0, ref RX0_X1, 2);

                            RX0_X1[0] -= X1[0];
                            RX0_X1[1] -= X1[1];

                            RX[0, 0] -= 1;
                            RX[1, 1] -= 1;

                            m__G.mFAL.mFZM.InverseU(ref RX, 2);
                            m__G.mFAL.mFZM.MatrixCross(ref RX, ref RX0_X1, ref resPivot, 2);

                            pivot.Y += -(resPivot[0] - Xref[0]);
                            pivot.Z += (resPivot[1] - Xref[1]);

                            ///////////////////////////////////////////////////////////////////
                            ///
                            P0 = new double[] { mCalibrationFullData[2][0], mCalibrationFullData[2][1], mCalibrationFullData[2][2] };
                            P1 = new double[] { mCalibrationFullData[3][0], mCalibrationFullData[3][1], mCalibrationFullData[3][2] };
                            P0_local = Transform(T, P0, true);
                            P1_local = Transform(T, P1, true);

                            // Pivto XA 계산 
                            angle = mCalibrationFullData[3][19] - mCalibrationFullData[2][19];  //  min

                            X0[0] = P0_local[1]; //  Y pos um
                            X0[1] = -P0_local[2]; //  Z pos um

                            X1[0] = P1_local[1]; //  Y pos um
                            X1[1] = -P1_local[2]; //  Z pos um

                            m__G.mFAL.mFZM.RotationZ2x2(angle * MIN_To_RAD, ref RX);  //  
                            m__G.mFAL.mFZM.MatrixCross(ref RX, ref X0, ref RX0_X1, 2);

                            RX0_X1[0] -= X1[0];
                            RX0_X1[1] -= X1[1];

                            RX[0, 0] -= 1;
                            RX[1, 1] -= 1;

                            m__G.mFAL.mFZM.InverseU(ref RX, 2);
                            m__G.mFAL.mFZM.MatrixCross(ref RX, ref RX0_X1, ref resPivot, 2);

                            pivot.Y += -(resPivot[0] - Xref[0]);
                            pivot.Z += (resPivot[1] - Xref[1]);

                            pivot = new Point3d(0, pivot.Y / 3, pivot.Z / 3);
                            double[] pivot_world = Transform(T, new double[] { pivot.X, pivot.Y, pivot.Z }, false);
                            pivot = new Point3d(pivot_world[0] + PrismCSPivots[0].X, pivot_world[1] + PrismCSPivots[0].Y, pivot_world[2] + PrismCSPivots[0].Z);
                            pivot.X = Math.Abs(pivot.X) > 4000 ? 4000 * Math.Sign(pivot.X) : pivot.X;
                            pivot.Y = Math.Abs(pivot.Y) > 4000 ? 4000 * Math.Sign(pivot.Y) : pivot.Y;
                        }

                        break;
                    }
                case Axis.TY:
                    {
                        double[,] T = BuildLocalFrameByAxis(axis, 45 * Math.PI / 180);
                        double[] tagetPos = new double[5] { -235, -230, 0, 230, 0 };   //  min

                        double dx = 0;
                        double dz = 0;
                        double angle = 0;

                        double[] Xref = new double[2];
                        double[] X0 = new double[2];
                        double[] X1 = new double[2];
                        double[,] RX = new double[2, 2];
                        double[] RX0_X1 = new double[2];
                        double[] resPivot = new double[2];

                        int itrCnt = 0;

                        while (itrCnt++ < 10)
                        {
                            MotorSetPivot(pivot.X, pivot.Y, pivot.Z);
                            PrismCSPivots[(int)(axis - 3)] = new Point3d(pivot.X, pivot.Y, pivot.Z);
                            MotorSetHCS(prismCSRotations.X, prismCSRotations.Y, prismCSRotations.Z);

                            mCalibrationFullData.Clear();
                            mGageFullData.Clear();

                            for (int i = 0; i < 5; i++)
                            {
                                MotorMoveAbsAxis(Axis.TY, orgPos[4] + tagetPos[i]);
                                if (i > 0 && i < 4)
                                {
                                    Thread.Sleep(600);
                                }
                                SingleFindMark(true);
                            }

                            double[] Pref = { mCalibrationFullData[2][0], mCalibrationFullData[2][1], mCalibrationFullData[2][2] };
                            double[] Pref_local = Transform(T, Pref, true);

                            double[] P0 = { mCalibrationFullData[1][0], mCalibrationFullData[1][1], mCalibrationFullData[1][2] };
                            double[] P1 = { mCalibrationFullData[3][0], mCalibrationFullData[3][1], mCalibrationFullData[3][2] };
                            double[] P0_local = Transform(T, P0, true);
                            double[] P1_local = Transform(T, P1, true);

                            // Pivot 결과 확인
                            dx = P1_local[0] - P0_local[0];
                            dz = P1_local[2] - P0_local[2];

                            AddVsnLog($"itr:{itrCnt}\tdx:{dx}\tdz:{dz}");
                            if (Math.Abs(dx) < 0.1 && Math.Abs(dz) < 0.1) break;
                            ///////////////////////////////////////////////////////////////////
                            ///
                            Xref[0] = Pref_local[0];
                            Xref[1] = Pref_local[2];

                            // XA 계산 및 출력
                            var angle0 = -MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(mCalibrationFullData[1][19], mCalibrationFullData[1][20], mCalibrationFullData[1][21], true, true)[2];
                            var angle1 = -MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(mCalibrationFullData[3][19], mCalibrationFullData[3][20], mCalibrationFullData[3][21], true, true)[2];
                            angle = angle1 - angle0;  //  min

                            X0[0] = P0_local[0]; //  X pos um
                            X0[1] = P0_local[2]; //  Z pos um

                            X1[0] = P1_local[0]; //  X pos um
                            X1[1] = P1_local[2]; //  Z pos um

                            m__G.mFAL.mFZM.RotationZ2x2(angle * MIN_To_RAD, ref RX);
                            m__G.mFAL.mFZM.MatrixCross(ref RX, ref X0, ref RX0_X1, 2);

                            RX0_X1[0] -= X1[0];
                            RX0_X1[1] -= X1[1];

                            RX[0, 0] -= 1;
                            RX[1, 1] -= 1;

                            m__G.mFAL.mFZM.InverseU(ref RX, 2);
                            m__G.mFAL.mFZM.MatrixCross(ref RX, ref RX0_X1, ref resPivot, 2);

                            pivot.X = -(resPivot[0] - Xref[0]);
                            pivot.Z = -(resPivot[1] - Xref[1]);

                            ///////////////////////////////////////////////////////////////////

                            // XA 계산 및 출력
                            P0 = new double[] { mCalibrationFullData[1][0], mCalibrationFullData[1][1], mCalibrationFullData[1][2] };
                            P1 = new double[] { mCalibrationFullData[2][0], mCalibrationFullData[2][1], mCalibrationFullData[2][2] };
                            P0_local = Transform(T, P0, true);
                            P1_local = Transform(T, P1, true);

                            angle0 = -MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(mCalibrationFullData[1][19], mCalibrationFullData[1][20], mCalibrationFullData[1][21], true, true)[2];
                            angle1 = -MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(mCalibrationFullData[2][19], mCalibrationFullData[2][20], mCalibrationFullData[2][21], true, true)[2];
                            angle = angle1 - angle0;  //  min


                            X0[0] = P0_local[0]; //  X pos um
                            X0[1] = P0_local[2]; //  Z pos um

                            X1[0] = P1_local[0]; //  X pos um
                            X1[1] = P1_local[2]; //  Z pos um

                            m__G.mFAL.mFZM.RotationZ2x2(angle * MIN_To_RAD, ref RX);
                            m__G.mFAL.mFZM.MatrixCross(ref RX, ref X0, ref RX0_X1, 2);

                            RX0_X1[0] -= X1[0];
                            RX0_X1[1] -= X1[1];

                            RX[0, 0] -= 1;
                            RX[1, 1] -= 1;

                            m__G.mFAL.mFZM.InverseU(ref RX, 2);
                            m__G.mFAL.mFZM.MatrixCross(ref RX, ref RX0_X1, ref resPivot, 2);

                            pivot.X += -(resPivot[0] - Xref[0]);
                            pivot.Z += -(resPivot[1] - Xref[1]);

                            ///////////////////////////////////////////////////////////////////

                            // XA 계산 및 출력
                            P0 = new double[] { mCalibrationFullData[2][0], mCalibrationFullData[2][1], mCalibrationFullData[2][2] };
                            P1 = new double[] { mCalibrationFullData[3][0], mCalibrationFullData[3][1], mCalibrationFullData[3][2] };
                            P0_local = Transform(T, P0, true);
                            P1_local = Transform(T, P1, true);

                            angle0 = -MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(mCalibrationFullData[2][19], mCalibrationFullData[2][20], mCalibrationFullData[2][21], true, true)[2];
                            angle1 = -MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(mCalibrationFullData[3][19], mCalibrationFullData[3][20], mCalibrationFullData[3][21], true, true)[2];
                            angle = angle1 - angle0;  //  min

                            X0[0] = P0_local[0]; //  X pos um
                            X0[1] = P0_local[2]; //  Z pos um

                            X1[0] = P1_local[0]; //  X pos um
                            X1[1] = P1_local[2]; //  Z pos um

                            m__G.mFAL.mFZM.RotationZ2x2(angle * MIN_To_RAD, ref RX);
                            m__G.mFAL.mFZM.MatrixCross(ref RX, ref X0, ref RX0_X1, 2);

                            RX0_X1[0] -= X1[0];
                            RX0_X1[1] -= X1[1];

                            RX[0, 0] -= 1;
                            RX[1, 1] -= 1;

                            m__G.mFAL.mFZM.InverseU(ref RX, 2);
                            m__G.mFAL.mFZM.MatrixCross(ref RX, ref RX0_X1, ref resPivot, 2);

                            pivot.X += -(resPivot[0] - Xref[0]);
                            pivot.Z += -(resPivot[1] - Xref[1]);

                            pivot = new Point3d(pivot.X / 3, 0, pivot.Z / 3);
                            double[] pivot_world = Transform(T, new double[] { pivot.X, pivot.Y, pivot.Z }, false);
                            pivot = new Point3d(pivot_world[0] + PrismCSPivots[1].X, pivot_world[1] + PrismCSPivots[1].Y, pivot_world[2] + PrismCSPivots[1].Z);
                            pivot.X = Math.Abs(pivot.X) > 4000 ? 4000 * Math.Sign(pivot.X) : pivot.X;
                            pivot.Y = Math.Abs(pivot.Y) > 4000 ? 4000 * Math.Sign(pivot.Y) : pivot.Y;
                        }
                        break;
                    }
                case Axis.TZ:
                    {
                        double[,] T = BuildLocalFrameByAxis(axis, 45 * Math.PI / 180);
                        double[] tagetPos = new double[5] { -245, -240, 0, 240, 0 };   //  min

                        double dx = 0;
                        double dy = 0;
                        double angle = 0;

                        double[] Xref = new double[2];
                        double[] X0 = new double[2];
                        double[] X1 = new double[2];
                        double[,] RX = new double[2, 2];
                        double[] RX0_X1 = new double[2];
                        double[] resPivot = new double[2];

                        int itrCnt = 0;

                        while (itrCnt++ < 10)
                        {
                            MotorSetPivot(pivot.X, pivot.Y, pivot.Z);
                            PrismCSPivots[(int)(axis - 3)] = new Point3d(pivot.X, pivot.Y, pivot.Z);
                            MotorSetHCS(prismCSRotations.X, prismCSRotations.Y, prismCSRotations.Z);

                            mCalibrationFullData.Clear();
                            mGageFullData.Clear();

                            for (int i = 0; i < 5; i++)
                            {
                                MotorMoveAbsAxis(Axis.TZ, orgPos[5] + tagetPos[i]);
                                if (i > 0 && i < 4)
                                {
                                    Thread.Sleep(600);
                                }
                                SingleFindMark(true);
                            }

                            double[] Pref = { mCalibrationFullData[2][0], mCalibrationFullData[2][1], mCalibrationFullData[2][2] };
                            double[] Pref_local = Transform(T, Pref, true);

                            double[] P0 = { mCalibrationFullData[1][0], mCalibrationFullData[1][1], mCalibrationFullData[1][2] };
                            double[] P1 = { mCalibrationFullData[3][0], mCalibrationFullData[3][1], mCalibrationFullData[3][2] };
                            double[] P0_local = Transform(T, P0, true);
                            double[] P1_local = Transform(T, P1, true);

                            // Pivot 결과 확인
                            dx = P1_local[0] - P0_local[0];
                            dy = P1_local[1] - P0_local[1];

                            AddVsnLog($"itr:{itrCnt}\tdx:{dx}\tdy:{dy}");
                            if (Math.Abs(dx) < 0.1 && Math.Abs(dy) < 0.1) break;

                            ///////////////////////////////////////////////////////////////////
                            ///

                            Xref[0] = -Pref_local[0];
                            Xref[1] = -Pref_local[1];

                            // XA 계산 및 출력
                            var angle0 = -MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(mCalibrationFullData[1][19], mCalibrationFullData[1][20], mCalibrationFullData[1][21], true, true)[0];
                            var angle1 = -MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(mCalibrationFullData[3][19], mCalibrationFullData[3][20], mCalibrationFullData[3][21], true, true)[0];
                            angle = angle1 - angle0;  //  min

                            X0[0] = -P0_local[0]; //  X pos um
                            X0[1] = -P0_local[1]; //  Z pos um

                            X1[0] = -P1_local[0]; //  X pos um
                            X1[1] = -P1_local[1]; //  Z pos um


                            m__G.mFAL.mFZM.RotationZ2x2(angle * MIN_To_RAD, ref RX);
                            m__G.mFAL.mFZM.MatrixCross(ref RX, ref X0, ref RX0_X1, 2);

                            RX0_X1[0] -= X1[0];
                            RX0_X1[1] -= X1[1];

                            RX[0, 0] -= 1;
                            RX[1, 1] -= 1;

                            m__G.mFAL.mFZM.InverseU(ref RX, 2);
                            m__G.mFAL.mFZM.MatrixCross(ref RX, ref RX0_X1, ref resPivot, 2);

                            pivot.X = +(resPivot[0] - Xref[0]); //  dy 에 영향 준다.
                            pivot.Y = +(resPivot[1] - Xref[1]); //  dx 에 영향 준다.

                            ///////////////////////////////////////////////////////////////////
                            ///

                            // XA 계산 및 출력
                            // XA 계산 및 출력
                            P0 = new double[] { mCalibrationFullData[1][0], mCalibrationFullData[1][1], mCalibrationFullData[1][2] };
                            P1 = new double[] { mCalibrationFullData[2][0], mCalibrationFullData[2][1], mCalibrationFullData[2][2] };
                            P0_local = Transform(T, P0, true);
                            P1_local = Transform(T, P1, true);

                            angle0 = -MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(mCalibrationFullData[1][19], mCalibrationFullData[1][20], mCalibrationFullData[1][21], true, true)[0];
                            angle1 = -MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(mCalibrationFullData[2][19], mCalibrationFullData[2][20], mCalibrationFullData[2][21], true, true)[0];
                            angle = angle1 - angle0;  //  min


                            X0[0] = -P0_local[0]; //  X pos um
                            X0[1] = -P0_local[1]; //  Y pos um

                            X1[0] = -P1_local[0]; //  X pos um
                            X1[1] = -P1_local[1]; //  Y pos um

                            m__G.mFAL.mFZM.RotationZ2x2(angle * MIN_To_RAD, ref RX);
                            m__G.mFAL.mFZM.MatrixCross(ref RX, ref X0, ref RX0_X1, 2);

                            RX0_X1[0] -= X1[0];
                            RX0_X1[1] -= X1[1];

                            RX[0, 0] -= 1;
                            RX[1, 1] -= 1;

                            m__G.mFAL.mFZM.InverseU(ref RX, 2);
                            m__G.mFAL.mFZM.MatrixCross(ref RX, ref RX0_X1, ref resPivot, 2);

                            pivot.X += +(resPivot[0] - Xref[0]); //  dy 에 영향 준다.
                            pivot.Y += +(resPivot[1] - Xref[1]); //  dx 에 영향 준다.

                            ///////////////////////////////////////////////////////////////////
                            ///

                            // XA 계산 및 출력
                            P0 = new double[] { mCalibrationFullData[2][0], mCalibrationFullData[2][1], mCalibrationFullData[2][2] };
                            P1 = new double[] { mCalibrationFullData[3][0], mCalibrationFullData[3][1], mCalibrationFullData[3][2] };
                            P0_local = Transform(T, P0, true);
                            P1_local = Transform(T, P1, true);

                            angle0 = -MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(mCalibrationFullData[2][19], mCalibrationFullData[2][20], mCalibrationFullData[2][21], true, true)[0];
                            angle1 = -MILlib.mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(mCalibrationFullData[3][19], mCalibrationFullData[3][20], mCalibrationFullData[3][21], true, true)[0];
                            angle = angle1 - angle0;  //  min

                            X0[0] = -P0_local[0]; //  X pos um
                            X0[1] = -P0_local[1]; //  Z pos um

                            X1[0] = -P1_local[0]; //  X pos um
                            X1[1] = -P1_local[1]; //  Z pos um

                            m__G.mFAL.mFZM.RotationZ2x2(angle * MIN_To_RAD, ref RX);
                            m__G.mFAL.mFZM.MatrixCross(ref RX, ref X0, ref RX0_X1, 2);

                            RX0_X1[0] -= X1[0];
                            RX0_X1[1] -= X1[1];

                            RX[0, 0] -= 1;
                            RX[1, 1] -= 1;

                            m__G.mFAL.mFZM.InverseU(ref RX, 2);
                            m__G.mFAL.mFZM.MatrixCross(ref RX, ref RX0_X1, ref resPivot, 2);

                            pivot.X += +(resPivot[0] - Xref[0]); //  dy 에 영향 준다.
                            pivot.Y += +(resPivot[1] - Xref[1]); //  dx 에 영향 준다.

                            pivot = new Point3d(pivot.X / 3, pivot.Y / 3, 0);
                            double[] pivot_world = Transform(T, new double[] { pivot.X, pivot.Y, pivot.Z }, false);
                            pivot = new Point3d(pivot_world[0] + PrismCSPivots[2].X, pivot_world[1] + PrismCSPivots[2].Y, pivot_world[2] + PrismCSPivots[2].Z);

                            pivot.X = Math.Abs(pivot.X) > 4000 ? 4000 * Math.Sign(pivot.X) : pivot.X;
                            pivot.Y = Math.Abs(pivot.Y) > 4000 ? 4000 * Math.Sign(pivot.Y) : pivot.Y;

                            ///////////////////////////////////////////////////////////////////
                        }
                        break;
                    }
                default:
                    break;
            }

            // 피봇 초기화
            HexapodRotate(0, 0, 0);
            MotorSetPivot(0, 0, 0);
        }

        // 유틸리티. FZCoefficient에서 찾아서 바꿔놓을것.
        double[] Normalize(double[] v)
        {
            double len = Math.Sqrt(v[0] * v[0] + v[1] * v[1] + v[2] * v[2]);
            return new double[] { v[0] / len, v[1] / len, v[2] / len };
        }

        // 내적
        double Dot(double[] a, double[] b)
        {
            return a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
        }

        // 외적
        double[] Cross(double[] a, double[] b)
        {
            return new double[]
            {
            a[1]*b[2] - a[2]*b[1],
            a[2]*b[0] - a[0]*b[2],
            a[0]*b[1] - a[1]*b[0]
                };
        }

        // 케이스별 프레임 구성: 열이 [X Y Z]
        // TX:  U=X=(1,0,0),  Y≈(0,1,0)
        // TY:  U=Y=(0,cos45,-sin45),  X≈(1,0,0)
        // TZ:  U=Z=(0,cos45, sin45),  X≈(1,0,0)
        double[,] BuildLocalFrameByAxis(Axis axis, double rad45)
        {
            double[] X, Y, Z;

            switch (axis)
            {
                case Axis.TX:
                    {
                        var U = Normalize(new double[] { 1, 0, 0 }); // U = X
                        X = U;

                        var prefY = new double[] { 0, 1, 0 };       // Y를 (0,1,0)에 가깝게
                        var proj = Dot(prefY, U);
                        var Y0 = new double[] { prefY[0] - proj * U[0], prefY[1] - proj * U[1], prefY[2] - proj * U[2] };
                        Y = Normalize(Y0);

                        Z = Normalize(Cross(X, Y));                // X×Y=Z (오른손)
                        break;
                    }

                case Axis.TY:
                    {
                        var U = Normalize(new double[] { 0, Math.Cos(rad45), -Math.Sin(rad45) }); // U = Y
                        Y = U;

                        var prefX = new double[] { 1, 0, 0 };       // X를 (1,0,0)에 가깝게
                        var proj = Dot(prefX, U);
                        var X0 = new double[] { prefX[0] - proj * U[0], prefX[1] - proj * U[1], prefX[2] - proj * U[2] };
                        X = Normalize(X0);

                        Z = Normalize(Cross(X, Y));                // X×Y=Z
                        break;
                    }

                case Axis.TZ:
                    {
                        var U = Normalize(new double[] { 0, Math.Cos(rad45), Math.Sin(rad45) }); // U = Z
                        Z = U;

                        var prefX = new double[] { 1, 0, 0 };       // X를 (1,0,0)에 가깝게
                        var proj = Dot(prefX, U);
                        var X0 = new double[] { prefX[0] - proj * U[0], prefX[1] - proj * U[1], prefX[2] - proj * U[2] };
                        X = Normalize(X0);

                        Y = Normalize(Cross(Z, X));                // X×Y=Z → Y=Z×X
                        break;
                    }

                default:
                    {
                        X = new double[] { 1, 0, 0 };
                        Y = new double[] { 0, 1, 0 };
                        Z = new double[] { 0, 0, 1 };
                        break;
                    }
            }

            return new double[,]
            {
                { X[0], Y[0], Z[0] },
                { X[1], Y[1], Z[1] },
                { X[2], Y[2], Z[2] }
            };
        }

        double[] Transform(double[,] T, double[] p, bool toLocal)
        {
            double[] res = new double[3];

            if (toLocal)
            {
                // 로컬 = Tᵀ * 월드
                for (int i = 0; i < 3; i++)
                    res[i] = T[0, i] * p[0] + T[1, i] * p[1] + T[2, i] * p[2];
            }
            else
            {
                // 월드 = T * 로컬
                for (int i = 0; i < 3; i++)
                    res[i] = T[i, 0] * p[0] + T[i, 1] * p[1] + T[i, 2] * p[2];
            }

            return res;
        }

        public void FindPrismCSPivot(Axis axis, double zOffsetPivot)
        {
            MotorSetHCS(0, 0, 0); // 그냥 이것이 P45 좌표계임.
            Thread.Sleep(200);

            //FindCSHorg();

            MotorSetHCS(45 * 60, 0, 0); // 그냥 이것이 P45 좌표계임.

            Thread.Sleep(200);

            double offsetPivot = zOffsetPivot;
            List<double> targetList = new List<double>();
            double stroke = 3.0;
            double temp = -stroke;

            while (temp <= stroke)
            {
                targetList.Add(temp);
                temp += 1.0;
            }
            int m = targetList.Count;
            int n = 3;

            double[] normalm = new double[n];   // 실제 법선 벡터

            // 행렬 A
            double[,] A = new double[m, n];
            Point3d pivot = new Point3d(mHexapodPivots[(int)(axis - 3)].X * 1000, mHexapodPivots[(int)(axis - 3)].Y * 1000, mHexapodPivots[(int)(axis - 3)].Z * 1000 + offsetPivot);

            // 디버깅                       
            List<Point3d> fullPivot = new List<Point3d>();
            List<Point3d> fullCircle = new List<Point3d>();
            List<Point3d[]> fullApoints = new List<Point3d[]>();
            List<Point3d> fullNormalm = new List<Point3d>();   // 설정할 벡터 -> 각도
            List<double> fullErrors = new List<double>();
            List<double> fullRadius = new List<double>();


            //MotorSetHCS(PrismCSRotations[(int)(axis - 3)].X, PrismCSRotations[(int)(axis - 3)].Y, PrismCSRotations[(int)(axis - 3)].Z);

            int itrCnt = 0;
            double oldError = 0;
            double convergeSpeed = 1;

            while (itrCnt++ < 7)
            {
                if (motorizedMeasurementAbort) return;
                mCalibrationFullData.Clear();
                mGageFullData.Clear();

                MotorSetPivot(pivot.X, pivot.Y, pivot.Z);
                PrismCSPivots[(int)(axis - 3)] = new Point3d(pivot.X, pivot.Y, pivot.Z);
                // 디버깅
                fullPivot.Add(pivot);
                //   이것은 좌표계를 바꾸는 함수임

                double orgPos = MotorCurPosAxis(axis);

                MotorSetHCS(45 * 60, 0, 0); // 그냥 이것이 P45 좌표계임.

                MotorMoveAbsAxis(axis, orgPos - 190);
                Thread.Sleep(300);
                foreach (var target in targetList)
                {
                    MotorMoveAbsAxis(axis, orgPos + target * 60);
                    Thread.Sleep(400);
                    SingleFindMark();
                }
                MotorMoveAbsAxis(axis, orgPos);

                // bZero
                Point3d[] Apoints = new Point3d[m];
                double[,] ApointsM = new double[m, 3];
                var M = Matrix<double>.Build.Dense(m, 4);
                for (int i = 0; i < m; i++)
                {
                    M[i, 0] = mCalibrationFullData[i][0];   // um
                    M[i, 1] = mCalibrationFullData[i][1];   // um
                    M[i, 2] = mCalibrationFullData[i][2];   // um
                    ApointsM[i, 0] = mCalibrationFullData[i][0];   // um
                    ApointsM[i, 1] = mCalibrationFullData[i][1];   // um
                    ApointsM[i, 2] = mCalibrationFullData[i][2];   // um
                    M[i, 3] = 1.0;
                    Apoints[i] = new Point3d(M[i, 0], M[i, 1], M[i, 2]);
                }
                fullApoints.Add(Apoints);

                normalm = new double[3];
                double[] centerOfRotation = m__G.mFAL.mFZM.PseudoCircle(ApointsM, ref normalm);

                fullNormalm.Add(new Point3d(normalm[0], normalm[1], normalm[2]));
                fullCircle.Add(new Point3d(centerOfRotation[0], centerOfRotation[1], centerOfRotation[2]));

                // center
                Point3d center0;
                switch (axis)
                {
                    case Axis.TX:
                        center0 = new Point3d(0, 0, offsetPivot);
                        break;

                    case Axis.TY:
                        center0 = new Point3d(0, offsetPivot / 2, offsetPivot / 2);
                        break;
                    case Axis.TZ:
                        center0 = new Point3d(0, -offsetPivot / 2, offsetPivot / 2);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(axis), axis, "지원하지 않는 axis입니다.");
                }

                //  측정된 회전중심은 directCircle, 원래 목표해던 회전중심은 center0
                double[] corP45 = new double[3];
                corP45[0] = centerOfRotation[0];//centerOfRotation[0];
                corP45[1] = centerOfRotation[1];//  centerOfRotation[1] * Math.Sqrt(0.5) - centerOfRotation[2] * Math.Sqrt(0.5);
                corP45[2] = centerOfRotation[2];//- centerOfRotation[1] * Math.Sqrt(0.5) + centerOfRotation[2] * Math.Sqrt(0.5);

                double h = center0.X - corP45[0];
                double k = center0.Y - corP45[1];
                double l = center0.Z - corP45[2];
                double r = centerOfRotation[3];

                fullRadius.Add(r);

                double errPos = 0;
                switch (axis)
                {
                    case Axis.TX:
                        errPos = Math.Sqrt(k * k + l * l);
                        break;

                    case Axis.TY:
                        errPos = Math.Sqrt(k * k + h * h + l * l);  //  회전 방향 벡터 확인 후 직선과 점간 거리로 변경
                        break;
                    case Axis.TZ:
                        errPos = Math.Sqrt(h * h + k * k + l * l);  //  회전 방향 벡터 확인 후 직선과 점간 거리로 변경
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(axis), axis, "지원하지 않는 axis입니다.");
                }
                AddVsnLog("#" + itrCnt.ToString() + " " + centerOfRotation[0].ToString("F4") + " " + centerOfRotation[1].ToString("F4") + " " + centerOfRotation[2].ToString("F4") + " " + "Err = " + errPos.ToString("F4"));

                fullErrors.Add(errPos);


                if (itrCnt > 2)
                    convergeSpeed = 0.7;
                if (itrCnt > 4)
                    convergeSpeed = 0.5;

                switch (axis)
                {
                    case Axis.TX:
                        //  좌표계가 다르므로 
                        pivot = new Point3d(pivot.X, pivot.Y + k * convergeSpeed, pivot.Z + l * convergeSpeed);
                        break;

                    case Axis.TY:
                        pivot = new Point3d(pivot.X + h * convergeSpeed, pivot.Y + k * convergeSpeed, pivot.Z + l * convergeSpeed);
                        break;

                    case Axis.TZ:
                        pivot = new Point3d(pivot.X + h * convergeSpeed, pivot.Y + k * convergeSpeed, pivot.Z + l * convergeSpeed);
                        break;

                    default:
                        break;
                }

                if (errPos < 10)
                    break;
                oldError = errPos;
            }

            MotorSetPivot(0, 0, 0);

            string strStabilizedFile = $"D:\\PrismTest\\Pivot\\circle{DateTime.Now:MMdd_HHmmss}.csv";
            //StreamWriter wr = new StreamWriter(strStabilizedFile);
            //wr.Close();

            string slstr = $"Pivot, X, Y, Z, Center of Rotation, X, Y, Z,Rotation Axis,,,,,Radius(um),,,Error(um) \r\n";
            for (int i = 0; i < fullPivot.Count; i++)
            {
                slstr += $"{i},{fullPivot[i].X:F7},{fullPivot[i].Y:F7},{fullPivot[i].Z:F7}," +
                         $"{i},{fullCircle[i].X:F7},{fullCircle[i].Y:F7},{fullCircle[i].Z:F7}," +
                         $"{i},{fullNormalm[i].X:F7},{fullNormalm[i].Y:F7},{fullNormalm[i].Z:F7},,{fullRadius[i]:F7},,,{fullErrors[i]:F7}," + "\r\n";
            }
            slstr += "A,X,Y,Z\r\n";
            for (int i = 0; i < fullApoints.Count; i++)
            {
                for (int j = 0; j < fullApoints[i].Length; j++)
                {
                    slstr += $"{j},{fullApoints[i][j].X:F7},{fullApoints[i][j].Y:F7},{fullApoints[i][j].Z:F7}\r\n";
                }
            }
            try
            {
                File.AppendAllText(strStabilizedFile, slstr);
            }
            catch
            {
                AddVsnLog("Fail to save FindPivotP45 result");
            }
        }

        bool lgTest = false;
        bool manualLED = false;

        private async void btnTest_Click(object sender, EventArgs e)
        {
            if (motorizedMeasurementRun)
            {
                AddVsnLog($"Stop Test due to motorizedMeasurementRun");
                motorizedMeasurementAbort = true;
                btnTest.Enabled = false;
                return;
            }
            motorizedMeasurementRun = true;
            btnTest.Text = "Stop";

            await Task.Run(() =>
            {
                Axis axis = Axis.Y;

                string imgFilePath = $"{m__G.m_RootDirectory}\\Result\\Test\\";
                string imgFileName = "";
                if (!Directory.Exists(imgFilePath))
                {
                    Directory.CreateDirectory(imgFilePath);
                }

                //MotorMoveAbs6D(mCSHorg.X, mCSHorg.Y, mCSHorg.Z, 0, 0, 0);
                double orgPos = MotorCurPosAxis(axis);
                double pos = orgPos;
                double step = 100;
                double movingStroke = 0;
                while (movingStroke >= -1900)
                {
                    if (motorizedMeasurementAbort) return;
                    MotorMoveAbsAxis(axis, pos);
                    Thread.Sleep(1000);
                    SingleFindMark();

                    imgFileName = imgFilePath + $"Y_{movingStroke}.bmp";
                    m__G.oCam[0].SaveGrabbedImage(1, imgFileName);

                    pos -= step;
                    movingStroke -= step;
                }

                if (motorizedMeasurementAbort) return;
                pos = orgPos - 1400;
                MotorMoveAbsAxis(axis, pos);
                Thread.Sleep(1000);
                SingleFindMark();
                imgFileName = imgFilePath + $"Y_-1000_check.bmp";
                m__G.oCam[0].SaveGrabbedImage(1, imgFileName);

                if (motorizedMeasurementAbort) return;
                pos = orgPos;
                MotorMoveAbsAxis(axis, pos);

                //Thread.Sleep(1000);
                //SingleFindMark();
                //imgFileName = imgFilePath + $"Y_0_check.bmp";
                //m__G.oCam[0].SaveGrabbedImage(1, imgFileName);

            });

            motorizedMeasurementRun = false;
            motorizedMeasurementAbort = false;
            btnTest.Enabled = true;
            btnTest.Text = "Test";

        }

        private void cboAxis_RightToLeftChanged(object sender, EventArgs e)
        {

        }



        //private async void btnTest_Click(object sender, EventArgs e)
        //{
        //    if (motorizedMeasurementRun)
        //    {
        //        motorizedMeasurementAbort = true;
        //        btnTest.Enabled = false;
        //        lgTest= false;
        //        return;
        //    }

        //    motorizedMeasurementRun = true;
        //    btnTest.Text = "Stop";
        //    lgTest = true;

        //    await Task.Run(() =>
        //           {
        //               if (motorizedMeasurementAbort) return;

        //               if (chkProbeReset.Checked)
        //               {
        //                   AddVsnLog("Start to find CSHorg.");
        //                   FindCSHorg();  

        //                   for (Axis pivotAxis = Axis.TX; pivotAxis <= Axis.TZ; pivotAxis++)
        //                   {
        //                       if (motorizedMeasurementAbort) return;
        //                       AddVsnLog($"Start to find {pivotAxis} pivot.");
        //                       FindPivot(pivotAxis);
        //                   }

        //                   SavePivots();


        //                   if (motorizedMeasurementAbort) return;
        //                   AddVsnLog("Start to find CSHorg, Reset Probe.");
        //                   FindCSHorg(true);   // Probe 리셋

        //                   if (motorizedMeasurementAbort) return;
        //                   AddVsnLog("Start to find Fidorg");
        //                   FindFidorg();

        //                   SaveOQCCondition();
        //               }


        //               Axis axis = Axis.TZ;

        //               LoadOQCcondition();
        //               LoadPivotXYZ();
        //               MotorSetPivot(mHexapodPivots[(int)axis-3].X-500, mHexapodPivots[(int)axis - 3].Y-500, mHexapodPivots[(int)axis - 3].Z);  // 마크중심에서 y -100 떨어진 점.
        //               mAutoCalibrationIndex = 0;
        //               SingleFindMark();

        //               var orgPos = MotorCurPosAxis(axis); // tz축 회전
        //               double onewayStroke = 0.2 * 60; //0.2
        //               double step = 0.005 * 60;
        //               int cntRepeat = 35;  // 35
        //               double pos = 0;

        //               mDataFile100 = $"Test_{DateTime.Now:yyMMdd_HHmmss}";

        //               for (int i = 0; i < 3; i++)
        //               {
        //                   // backlash 제거를 위한 이동
        //                   double[] backlashPos = new double[] { 15, 10, 5 };
        //                   foreach (var backlash in backlashPos)
        //                   {
        //                       pos = orgPos - onewayStroke - backlash;
        //                       MotorMoveAbsAxis(axis, pos);
        //                       Thread.Sleep(300);
        //                       SingleFindMark();
        //                   }

        //                   // 누적된 데이터 Clear
        //                   mGageFullData.Clear();
        //                   mCalibrationFullData.Clear();
        //                   mPrismTXTYTZ.Clear();
        //                   mStdevTXTYTZ.Clear();

        //                   double movingStroke = -onewayStroke;
        //                   pos = orgPos - onewayStroke;



        //                   // 진짜 측정 시작
        //                   while (Math.Round(movingStroke, 6) <= onewayStroke)
        //                   {
        //                       MotorMoveAbsAxis(axis, pos);
        //                       Thread.Sleep(600);
        //                       if (i == 0)
        //                       {
        //                           SingleFindMark();
        //                       }
        //                       else
        //                       {
        //                           manualLED = true;
        //                           m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
        //                           m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
        //                           Thread.Sleep(50);   //  Wait LED Power Up.

        //                           for (int repeat = 0; repeat < cntRepeat; repeat++)
        //                           {
        //                               if (motorizedMeasurementAbort) return;

        //                               if (repeat < 5)
        //                               {
        //                                   SingleFindMark(false);
        //                               }
        //                               else
        //                               {
        //                                   SingleFindMark();
        //                               }

        //                           }
        //                           m__G.fGraph.Drive_LEDs(0, 0);
        //                           manualLED = false;
        //                       }
        //                       pos += step;
        //                       movingStroke += step;
        //                   }

        //                   var stabilizedDataList = new List<List<double[]>> { mCalibrationFullData.ToList() };

        //                   if (i != 0)
        //                   {
        //                       AppendMeasuredData(stabilizedDataList, mDataFile100, "lgInnotek");
        //                   }

        //                   foreach (var backlash in backlashPos)
        //                   {
        //                       pos = orgPos + onewayStroke + backlash;
        //                       MotorMoveAbsAxis(axis, pos);
        //                       Thread.Sleep(300);
        //                       SingleFindMark();
        //                   }

        //                   mGageFullData.Clear();
        //                   mCalibrationFullData.Clear();
        //                   mPrismTXTYTZ.Clear();
        //                   mStdevTXTYTZ.Clear();

        //                   movingStroke = onewayStroke;
        //                   pos = orgPos + onewayStroke;
        //                   while (Math.Round(movingStroke, 6) >= -onewayStroke)
        //                   {
        //                       MotorMoveAbsAxis(axis, pos);
        //                       Thread.Sleep(600);
        //                       if(i == 0)
        //                       {
        //                           SingleFindMark();
        //                       }
        //                       else
        //                       {
        //                           manualLED = true;
        //                           m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
        //                           m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
        //                           Thread.Sleep(50);   //  Wait LED Power Up.

        //                           for (int repeat = 0; repeat < cntRepeat; repeat++)
        //                           {
        //                               if (motorizedMeasurementAbort) return;

        //                               if (repeat < 5)
        //                               {
        //                                   SingleFindMark(false);
        //                               }
        //                               else
        //                               {
        //                                   SingleFindMark();
        //                               }                               
        //                           }
        //                           m__G.fGraph.Drive_LEDs(0, 0);
        //                           manualLED = false;
        //                       }
        //                       pos -= step;
        //                       movingStroke -= step;
        //                   }


        //                    stabilizedDataList = new List<List<double[]>> { mCalibrationFullData.ToList() };

        //                   if (i != 0)
        //                   {
        //                       AppendMeasuredData(stabilizedDataList, mDataFile100, "gInnotek");
        //                   }
        //               }



        //               MotorMoveHome6D();
        //               MotorSetPivot(0, 0, 0);
        //           }
        //    );

        //    motorizedMeasurementRun = false;
        //    motorizedMeasurementAbort = false;
        //    btnTest.Enabled = true;
        //    btnTest.Text = "Test";
        //    lgTest = false;

        //}

        private async void btnPivotTest_Click(object sender, EventArgs e)
        {
            if (motorizedMeasurementRun)
            {
                AddVsnLog($"Stop PivotTest due to motorizedMeasurementRun");
                motorizedMeasurementAbort = true;
                btnPivotTest.Enabled = false;
                return;
            }

            motorizedMeasurementRun = true;
            btnPivotTest.Text = "Stop";

            try
            {
                await Task.Run(() =>
                {
                    //PivotTestN1(100); // Pivot repeat Test
                    //PivotTestN1(1, true); // Pivot 저장시 각 iteration 에서 좌표값 및 head 좌표값 저장 
                    //PivotTestN2_3(2); // Pivot Finding and then Ty Scan 10times with 10sets (step : 0.01 deg)
                    //PivotTestN2_3(2, 1); // Pivot Finding and then Ty Scan and Ty Scan 10times with 10sets (step : 0.01 deg)
                    //PivotTestN2_3(3); // Pivot Finding and then Ty Scan 10times with 10sets (step : 0.1 deg) 
                    //PivotTestN2_3(3, 1); //Pivot Finding and then Ty Scan and Ty Scan 10times with 10sets (step : 0.1 deg)
                    //PivotTextex();
                    PivotTestN4();
                });

            }
            catch (Exception ex)
            {
                AddVsnLog($"failed: {ex.Message}");
            }

            finally
            {
                motorizedMeasurementRun = false;
                motorizedMeasurementAbort = false;
                btnPivotTest.Enabled = true;
                btnPivotTest.Text = "Pivot Test";
                AddVsnLog("Scan Finished");
            }

        }


        public struct Vec3
        {
            public double X;
            public double Y;
            public double Z;

            public Vec3(double x, double y, double z)
            {
                X = x;
                Y = y;
                Z = z;
            }




            public static Vec3 operator +(Vec3 a, Vec3 b)
                => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

            public static Vec3 operator -(Vec3 a, Vec3 b)
                => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

            public static Vec3 operator *(Vec3 v, double s)
                => new Vec3(v.X * s, v.Y * s, v.Z * s);

            public static Vec3 operator *(double s, Vec3 v)
                => new Vec3(v.X * s, v.Y * s, v.Z * s);

            public static Vec3 operator /(Vec3 v, double s)
                => new Vec3(v.X / s, v.Y / s, v.Z / s);

            public double Dot(Vec3 other)
                => X * other.X + Y * other.Y + Z * other.Z;

            public Vec3 Cross(Vec3 other)
                => new Vec3(
                    Y * other.Z - Z * other.Y,
                    Z * other.X - X * other.Z,
                    X * other.Y - Y * other.X
                );

            public double NormSquared()
                => Dot(this);

            public double Norm()
                => Math.Sqrt(NormSquared());

            public override string ToString()
                => $"({X:F6}, {Y:F6}, {Z:F6})";
        }

        public struct ClosestLineResult
        {
            public bool Success;
            public bool IsParallel;
            public double Distance;
            public double S;   // L0 위 파라미터
            public double T;   // L1 위 파라미터
            public Vec3 P0;    // L0 위 최근접점
            public Vec3 P1;    // L1 위 최근접점
        }

        public static class Line3D
        {
            /// <summary>
            /// 3차원 무한 직선 L0, L1 사이의 최단거리와 최근접점 P0, P1 계산
            /// L0: A0 + s * D0
            /// L1: A1 + t * D1
            /// </summary>
            public static ClosestLineResult ClosestPointsBetweenLines(
                Vec3 A0, Vec3 D0,
                Vec3 A1, Vec3 D1,
                double epsilon = 1e-12)
            {
                var result = new ClosestLineResult();

                double a = D0.Dot(D0);   // D0·D0
                double b = D0.Dot(D1);   // D0·D1
                double c = D1.Dot(D1);   // D1·D1

                Vec3 r = A0 - A1;
                double d = D0.Dot(r);    // D0·(A0-A1)
                double e = D1.Dot(r);    // D1·(A0-A1)

                // 방향벡터가 0벡터인지 검사
                if (a < epsilon || c < epsilon)
                {
                    result.Success = false;
                    return result;
                }

                double denom = a * c - b * b;

                if (Math.Abs(denom) > epsilon)
                {
                    // 일반적인 경우 (평행 아님)
                    double s = (b * e - c * d) / denom;
                    double t = (a * e - b * d) / denom;

                    Vec3 p0 = A0 + D0 * s;
                    Vec3 p1 = A1 + D1 * t;

                    result.Success = true;
                    result.IsParallel = false;
                    result.S = s;
                    result.T = t;
                    result.P0 = p0;
                    result.P1 = p1;
                    result.Distance = (p0 - p1).Norm();
                    return result;
                }
                else
                {
                    // 평행 또는 거의 평행
                    // L1의 기준점 A1을 L0에 사영해서 P0 구함
                    double s = -d / a;
                    Vec3 p0 = A0 + D0 * s;

                    // p0에서 L1에 내린 수선의 발을 P1로 선택
                    Vec3 diff = p0 - A1;
                    double t = D1.Dot(diff) / c;
                    Vec3 p1 = A1 + D1 * t;

                    result.Success = true;
                    result.IsParallel = true;
                    result.S = s;
                    result.T = t;
                    result.P0 = p0;
                    result.P1 = p1;
                    result.Distance = (p0 - p1).Norm();
                    return result;
                }
            }

        }
        public void PivotTestN1(int repeatN = 1, bool isSaveItr = false)
        {

            int testN = 1;

            if (motorizedMeasurementAbort) return;
            AddVsnLog($"Start Test #{testN}");

            AddVsnLog("Start to find CSHorg");
            FindCSHorg();

            for (int i = 0; i < repeatN; i++)
            {
                for (Axis pivotAxis = Axis.TX; pivotAxis <= Axis.TZ; pivotAxis++)
                {
                    if (motorizedMeasurementAbort) return;

                    AddVsnLog($"Start to find {pivotAxis} pivot.");
                    FindPivot(pivotAxis);
                }

                SavePivots();
                SavePivotRepeat($"{testN}_Pivot_Repeat", i);

                if (isSaveItr == true)
                {
                    SavePivotRepeat_sub($"{testN}_Pivot_Repeat", i);
                }

                if (motorizedMeasurementAbort) return;

                AddVsnLog("Start to find CSHorg, Reset Probe.");
                FindCSHorg(true);

                if (motorizedMeasurementAbort) return;

                AddVsnLog("Start to find Fidorg");
                FindFidorg();

                SaveOQCCondition();

                AddVsnLog($"Finished Scan_{i + 1} Set");
            }
        }

        public void PivotTestN2_3(int testN = 2, int subTestN = 0)
        {
            DateTime startTime = DateTime.Now;
            Axis[] scanAxes = { Axis.TY };
            double step = 0.6;   // example values
            int repeatN = 10;
            int range = 180; // 3deg

            motorizedMeasurementRun = true;
            btnPivotTest.Text = "Stop";

            AddVsnLog($"Start Test #{testN}-{subTestN}");
            Stopwatch sw = new Stopwatch();
            sw.Start();
            for (int i = 0; i < repeatN; i++)
            {
                if (motorizedMeasurementAbort) return;

                AddVsnLog("Start to find CSHorg");
                FindCSHorg();

                if (subTestN == 1)
                {
                    scanAxes = new Axis[] { Axis.TX, Axis.TY };
                }
                if (testN == 3)
                {
                    step = 6;
                }

                if (i == 0)
                {
                    for (Axis pivotAxis = Axis.TX; pivotAxis <= Axis.TZ; pivotAxis++)
                    {
                        if (motorizedMeasurementAbort) return;

                        AddVsnLog($"Start to find {pivotAxis} pivot.");
                        FindPivot(pivotAxis);

                        SavePivots();
                        SavePivotRepeat($"{testN}_{subTestN}_PivotPosition", i);
                    }
                    if (motorizedMeasurementAbort) return;

                    AddVsnLog("Start to find CSHorg, Reset Probe.");
                    FindCSHorg(true);

                    if (motorizedMeasurementAbort) return;

                    AddVsnLog("Start to find Fidorg");
                    FindFidorg();

                    SaveOQCCondition();
                }
                else
                {
                    foreach (Axis pivotAxis in scanAxes)
                    {
                        if (motorizedMeasurementAbort) return;

                        AddVsnLog($"Start to find {pivotAxis} pivot.");
                        FindPivot(pivotAxis);
                    }

                    SavePivots();
                    SavePivotRepeat($"{testN}_{subTestN}_PivotPosition", i);

                }

                for (int j = 0; j < 10; j++)
                {
                    foreach (Axis axis in scanAxes)
                    {
                        AddVsnLog($"Start {axis}_Scan_{j + 1}회");

                        var stabilizedDataList = new List<List<double[]>> { ScanAxis(axis, range, step) };

                        SaveMeasuredData_noTime(stabilizedDataList, $"Test_{testN}_{subTestN}_{axis}_Scan_10set", "PivotTest", startTime);

                        AddVsnLog($"Finished {axis}_Scan_{j + 1}회");
                    }
                }
                AddVsnLog($"Finished Scan_{i + 1} Set,  1 cycle Elapsed Time : {sw.ElapsedMilliseconds}ms");
            }
        }

        public void PivotTestN4(int testN = 4)
        {
            DateTime startTime = DateTime.Now;
            Axis[] scanAxes = { Axis.X, Axis.Y };
            double step = 100;   // example values
            int repeatN = 1;
            double[] ranges = new double[] { 1500, 1500 };
            motorizedMeasurementRun = true;
            btnPivotTest.Text = "Stop";

            AddVsnLog($"Start Test #{testN}");
            Stopwatch sw = new Stopwatch();
            sw.Start();

            if (motorizedMeasurementAbort) return;

            AddVsnLog("Start to find CSHorg");
            FindCSHorg();


            for (Axis pivotAxis = Axis.TX; pivotAxis <= Axis.TZ; pivotAxis++)
            {
                if (motorizedMeasurementAbort) return;

                AddVsnLog($"Start to find {pivotAxis} pivot.");
                FindPivot(pivotAxis);
            }
            if (motorizedMeasurementAbort) return;

            //AddVsnLog("Start to find CSHorg, Reset Probe.");
            FindCSHorg(true);

            if (motorizedMeasurementAbort) return;

            AddVsnLog("Start to find Fidorg");
            FindFidorg();

            SaveOQCCondition();


            //SavePivots();
            //SavePivotRepeat($"{testN}_PivotPosition");

            //  Hexapod 로만 XY 스캔해보기
            //foreach (Axis axis in scanAxes)
            //{
            //    double range = 0;
            //    switch (axis)
            //    {
            //        case Axis.X: range = ranges[0]; break;
            //        case Axis.Y: range = ranges[1]; break;
            //        case Axis.Z: range = ranges[2]; break;
            //    }
            //    AddVsnLog($"Start {axis}_Scan");

            //    var stabilizedDataList = new List<List<double[]>> { ScanAxisHexapodonly(axis, range, step) };

            //    SaveMeasuredData_noTime(stabilizedDataList, $"Test_{testN}_{axis}_Scan_10set", "PivotTest", startTime);

            //    AddVsnLog($"Finished {axis}_Scan");
            //}

            AddVsnLog($"Finished Test{testN} Elapsed Time : {sw.ElapsedMilliseconds}ms");
        }

        public void SavePivotRepeat(string fileName, int indexN = 1)
        {
            string dir = Path.Combine(m__G.m_RootDirectory, "Result", "PivotTest");
            Directory.CreateDirectory(dir);

            string pivotFile = Path.Combine(
                dir,
                $"{fileName}.csv"
            );

            bool fileExists = File.Exists(pivotFile);

            using (StreamWriter wr = new StreamWriter(pivotFile, true))
            {
                if (!fileExists)
                {
                    wr.WriteLine("Index,X.X,X.Y,X.Z,Xdy,Xdz,,Index,Y.X,Y.Y,Y.Z,Ydx,Ydz,,Index,Z.X,Z.Y,Z.Z,Zdx,Zdy");
                }

                wr.WriteLine($"{indexN}," + $"{mHexapodPivots[0].X:F7}," + $"{mHexapodPivots[0].Y:F7}," + $"{mHexapodPivots[0].Z:F7}," +
                                         $"{mPivoterror[0].Y:F7}," + $"{mPivoterror[0].Z:F7}," + "," +
                                         $"{indexN}," +
                                         $"{mHexapodPivots[1].X:F7}," + $"{mHexapodPivots[1].Y:F7}," + $"{mHexapodPivots[1].Z:F7}," +
                                         $"{mPivoterror[1].X:F7}," + $"{mPivoterror[1].Z:F7}," + "," +
                                         $"{indexN}," +
                                         $"{mHexapodPivots[2].X:F7}," + $"{mHexapodPivots[2].Y:F7}," + $"{mHexapodPivots[2].Z:F7}," +
                                         $"{mPivoterror[2].X:F7}," + $"{mPivoterror[2].Y:F7}");
            }
        }

        public void SavePivotRepeat_sub(string fileName, int repeatN)
        {
            string dir = Path.Combine(m__G.m_RootDirectory, "Result", "PivotTest");
            Directory.CreateDirectory(dir);

            Axis[] axies = new Axis[] { Axis.TX, Axis.TY, Axis.TZ };



            foreach (Axis axis in axies)
            {
                string pivotFile = Path.Combine(
                    dir,
                    $"{fileName}_{axis}_{repeatN}.csv"
                );

                bool fileExists = File.Exists(pivotFile);

                using (StreamWriter wr = new StreamWriter(pivotFile, true))
                {
                    if (!fileExists)
                    {
                        wr.WriteLine($"Index,{axis}.X,{axis}.Y,{axis}.Z,{axis}dx,{axis}dy,{axis}dz,X1,Y1,Z1,TX1,TY1,TZ1,X2,Y2,Z2,TX2,TY2,TZ2");
                    }

                    List<Pivot18D> pivots = null;

                    switch (axis)
                    {
                        case Axis.TX: pivots = mXPivots; break;
                        case Axis.TY: pivots = mYPivots; break;
                        case Axis.TZ: pivots = mZPivots; break;
                    }

                    for (int i = 0; i < pivots.Count; i++)
                    {
                        var row = pivots[i].ToArray();

                        var first = row.Take(6).Select(x => x.ToString("F7"));
                        var rest = row.Skip(6).Select(x => x.ToString("F5"));

                        wr.WriteLine($"{i}," + string.Join(",", first.Concat(rest)));
                    }
                }
            }

        }

        // Pivot Y, Pivot Z의 중간 위치를 Pivot X로 설정하면 TX Test
        // 결과는 TX Test시 Y, Z 이동이 발생할 것으로 예상 (진짜 Pivot X가 아니므로)
        // 앞선 Pivot Test에서 X Pivot위치가 다른 축과 거리차이가 큼.
        // 이 Test의 의도는 기존 Pivot X위치는 옳은 값이고 Pivot, Y, Z의 중간 위치를 Pivot X로 설정하는것은 잘못된것임을 증명
        public void PivotTextex()
        {
            if (motorizedMeasurementAbort) return;
            AddVsnLog("Start to find CSHorg");
            FindCSHorg();

            for (Axis pivotAxis = Axis.TX; pivotAxis <= Axis.TZ; pivotAxis++)
            {
                if (motorizedMeasurementAbort) return;

                AddVsnLog($"Start to find {pivotAxis} pivot.");
                FindPivot(pivotAxis);
            }
            SavePivots();
            SavePivotRepeat_sub("PivotExTest", 1);


            if (motorizedMeasurementAbort) return;
            AddVsnLog("Start to find CSHorg, Reset Probe.");
            FindCSHorg(true);

            if (motorizedMeasurementAbort) return;
            AddVsnLog("Start to find Fidorg");
            FindFidorg();

            SaveOQCCondition();

            //Vec3 Yaxis = new Vec3(0, 1, 0);
            //Vec3 Ypivot = new Vec3(mHexapodPivots[1].X, mHexapodPivots[1].Y, mHexapodPivots[1].Z);

            //Vec3 Zaxis = new Vec3(0, 0, 1);
            //Vec3 Zpivot = new Vec3(mHexapodPivots[2].X, mHexapodPivots[2].Y, mHexapodPivots[2].Z);

            //ClosestLineResult resultYZ = Line3D.ClosestPointsBetweenLines(Ypivot, Yaxis, Zpivot, Zaxis);

            //Point3d XpivotNew = new Point3d((resultYZ.P0.X + resultYZ.P1.X) / 2, (resultYZ.P0.Y + resultYZ.P1.Y) / 2, (resultYZ.P0.Z + resultYZ.P1.Z) / 2);
            //AddVsnLog($"X Pivot\t({XpivotNew.X}, {XpivotNew.Y}, {XpivotNew.Z})");

            //// TX Test
            //mHexapodPivots[0] = XpivotNew;
            var stabilizedDataList = new List<List<double[]>> { ScanAxis(Axis.TX, 180, 60, true) };
            SaveMeasuredData(stabilizedDataList, "TX_Scan", "Scan");
            AddVsnLog($"Finished TX Scan_{1} Set");
        }

        private async void btnCheckFOV_Click(object sender, EventArgs e)
        {
            bool isCheckedSaveImg = chkSaveImg.Checked;
            
            double[] loneWayStroke = new double[6] { 1500, 1500, 1000, 150, 170, 180 };
            double[] lStep = new double[6] { 300, 300, 300, 30, 30, 30 };
            MILlib.mFAL.mClearY1Y2Y3LUT = false;

            Axis sweepAxis = Axis.X;
            int repeatCount = 0;
            int Cam = m_FocusedLED;
            if (m__G.mCamCount == 1)
                Cam = 0;

            tbVsnLog.Text = "Initial FOV X " + v_OrgROIH_min[Cam] + "-" + (v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam]) + "\r\n";

            await Task.Run(() => { 
                while (repeatCount<5)
                {
                    bool FoundCSHOrg = FindCSHorg();
                    SaveCSHorg();

                    var stabilizedDataList = new List<List<double[]>> { ScanAxis(sweepAxis, loneWayStroke[(int)sweepAxis], lStep[(int)sweepAxis], isCheckedSaveImg, false, false) };
                    int Len = stabilizedDataList[0].Count;
                    double Righterror = Math.Abs(stabilizedDataList[0][0][0] - stabilizedDataList[0][0][16] - (stabilizedDataList[0][1][0] - stabilizedDataList[0][1][16]));
                    double Lefterror = Math.Abs(stabilizedDataList[0][Len - 1][0] - stabilizedDataList[0][Len - 1][16] - (stabilizedDataList[0][Len - 2][0] - stabilizedDataList[0][Len - 2][16]));

                    m__G.oCam[0].LiveA();

                    if (m__G.mCamCount > 1)
                        m__G.oCam[1].LiveA();
                    if (Righterror > Lefterror + 0.15)
                    {
                        if (v_OrgROIH_min[Cam] > 1)
                        {
                            v_OrgROIH_min[Cam] -= 1;
                        }
                    }
                    else if (Lefterror > Righterror + 0.15)
                    {
                        //Move Right
                        if (v_OrgROIH_min[Cam] < (2088 - 1))
                        {
                            v_OrgROIH_min[Cam] += 1;
                        }
                    }
                    if (InvokeRequired)
                        BeginInvoke((MethodInvoker)delegate
                        {
                            tbVsnLog.Text += "R-L error : " + Righterror.ToString("F3") + "-" + Lefterror.ToString("F3");
                        });

                    if (Math.Abs(Righterror - Lefterror) > 0.15)
                    {
                        if (InvokeRequired)
                            BeginInvoke((MethodInvoker)delegate
                            {
                                tbVsnLog.Text += "\t Move FVO to X " + v_OrgROIH_min[Cam] + "-" + (v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam]) + "\r\n";
                            });
                        SetNewROIXY(Cam, v_OrgROIH_min[Cam], (v_OrgROIH_min[Cam] + v_OrgROIH_width[Cam]), v_OrgROIV_min[Cam], (v_OrgROIV_min[Cam] + v_OrgROIV_height[Cam]));
                        SaveOrgROI(1);
                    }
                    else
                        break;
                    repeatCount++;
                }
            });
        }

        private void button6_Click(object sender, EventArgs e)
        {
            long lTimerFrequency = 0;
            SupremeTimer.QueryPerformanceFrequency(ref lTimerFrequency);
            long startTime = 0;
            long endTime = 0;
            if (m__G.mGageCounter != null)
                m__G.mGageCounter.m__G = m__G;
            else
                MessageBox.Show("Probes not connected!");

            m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
            m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
            Thread.Sleep(100);

            List<double[]> gageData = new List<double[]>();

            string strMeasure = "";
            SupremeTimer.QueryPerformanceCounter(ref startTime);
            for (int i = 0; i < 10 ; i++)
            {
                //  X sweep
                gageData.Add(m__G.mGageCounter.ReadPortAll(false, true, true, true, false, false, false));
                ////  Y sweep
                //gageData.Add(m__G.mGageCounter.ReadPortAll(true, false, true, true, false, false, false));
                ////  Z sweep
                //gageData.Add(m__G.mGageCounter.ReadPortAll(true, true, true, true, false, false, false));
                m__G.oCam[0].GrabB(i, true);    //  1 ~ mavNum 영상이 바뀜, 0번 영상은 그대로 유지
                strMeasure += string.Join("\t", gageData[i].Select(v => v.ToString("F1"))) + "\r\n";
            }
            
            m__G.fGraph.Drive_LEDs(mLEDcurrent[0], mLEDcurrent[1]);

            SupremeTimer.QueryPerformanceCounter(ref endTime);
            double resSec = (endTime - startTime) / (double)(lTimerFrequency);
            tbVsnLog.Text += strMeasure;
            tbVsnLog.Text += "Time to 10 read-Grab : " + resSec.ToString("F3") + "sec\r\n";
        }

        private async void btnAutoCrop_Click(object sender, EventArgs e)
        {
            if (motorizedMeasurementRun)
            {
                AddVsnLog($"Stop FindCSHorg due to motorizedMeasurementRun");
                motorizedMeasurementAbort = true;
                btnFindCSHorg.Enabled = false;
                return;
            }

            motorizedMeasurementRun = true;
            btnFindCSHorg.Text = "Stop";
            bool resetProbe = chkProbeReset.Checked;

            try
            {
                LoadOQCcondition();
                await Task.Run(() => {
                    FindCSHorg(resetProbe);
                });
                SaveCSHorg();
                bool IsChange = false;
                int fpoint = mCalibrationFullData.Count - 1;
                double centerOfTopViewShift = 390 - (mCalibrationFullData[fpoint][12] + mCalibrationFullData[fpoint][14]) / 2;
                if (centerOfTopViewShift > 1)
                {
                    m__G.oCam[0].LeftPos(2, (int)(centerOfTopViewShift));
                    m__G.oCam[0].RightPos(0, (int)(centerOfTopViewShift));
                    IsChange = true;
                }
                else if (centerOfTopViewShift < -1)
                {
                    m__G.oCam[0].RightPos(2, (int)(-centerOfTopViewShift));
                    m__G.oCam[0].LeftPos(0, (int)(-centerOfTopViewShift));
                    IsChange = true;
                }
                double centerOfEastView = 390 - mCalibrationFullData[fpoint][10];
                if (centerOfEastView > 1)
                {
                    //  어쨌든 Crop 을 좌측으로 이동시킨다.
                    m__G.oCam[0].LeftPos(1, (int)(centerOfEastView));
                    IsChange = true;
                }
                else if (centerOfEastView < -1)
                {
                    m__G.oCam[0].RightPos(1, (int)(-centerOfEastView));
                    IsChange = true;
                }
                double topLeftShift = 130 - mCalibrationFullData[fpoint][14];
                if (topLeftShift > 1)
                {
                    m__G.oCam[0].WidenPos((int)(2 * topLeftShift));
                    IsChange = true;
                }
                else if (topLeftShift < -1)
                {
                    m__G.oCam[0].NarrowPos((int)(-2 * topLeftShift));
                    IsChange = true;
                }
                double TXshift = mCalibrationFullData[fpoint][3] / 30;
                if (TXshift > 1)
                {
                    m__G.oCam[0].UpPos(0, (int)(TXshift));
                    IsChange = true;
                }
                else if (TXshift < -1)
                {
                    m__G.oCam[0].UpPos(1, (int)(-TXshift));
                    IsChange = true;
                }
                GrabInitalMark();

                if (IsChange)
                {
                    await Task.Run(() => {
                        FindCSHorg(resetProbe);
                    });
                }

                SaveCSHorg();
            }
            catch (Exception ex)
            {
                AddVsnLog($"SaveOQCCondition failed: {ex.Message}");
            }
            finally
            {
                motorizedMeasurementRun = false;
                motorizedMeasurementAbort = false;
                btnFindCSHorg.Enabled = true;
                btnFindCSHorg.Text = "Find CSHorg";
            }
        }

        private void btnRepeatTriggerGrab_Click(object sender, EventArgs e)
        {
            if (!cbContinuosMode.Checked)
            {
                tbVsnLog.Text += "Need to Check Continuos Mode.";
                return;
            }
            Task.Run(() => RepeatConinuusGrabNProcessImage());
        }
        public void RepeatConinuusGrabNProcessImage()
        {
            int repeatCount = 0;
            while (repeatCount++ < 200)
            {
                m__G.oCam[0].HaltA();
                m__G.mDoingStatus = "Checking Vision";

                m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
                m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
                //cbContinuosMode.Checked = true;
                Thread.Sleep(100);

                if (tbFrameToGrab.Text.Length > 0)
                    m__G.oCam[0].mTargetTriggerCount = Convert.ToInt32(tbFrameToGrab.Text);
                else
                    m__G.oCam[0].mTargetTriggerCount = 1000;

                if (m__G.oCam[0].mTargetTriggerCount > 3000)
                    m__G.oCam[0].mTargetTriggerCount = 3000;

                m__G.oCam[0].mRequestedTriggerCount = m__G.oCam[0].mTargetTriggerCount;
                m__G.oCam[0].dAFZM_FrameCount = m__G.oCam[0].mTargetTriggerCount;
                m__G.oCam[0].mTrgBufLength = m__G.oCam[0].mTargetTriggerCount;

                for (int mi = 0; mi < 5; mi++)
                    m__G.oCam[0].mMarkPosRes[mi] = new FAutoLearn.FZMath.Point2D[15000];

                m__G.mbSuddenStop[0] = true;
                //MessageBox.Show("m__G.mbSuddenStop[0] = true in button11()");
                int lgrabbedFrame = 0;
                double frameRate = 0;

                //SetOrgExposure(0);

                for (int i = 0; i < m__G.oCam[0].mTargetTriggerCount; i++)
                    m__G.oCam[0].GrabB(i, true);

                tbGrabbedFrame.Text = m__G.oCam[0].mTargetTriggerCount.ToString();
                label10.Text = " ~ frame/sec";
                //m__G.fVision.SetOrgExposure(0);
                m__G.mDoingStatus = "IDLE";
                m__G.mIDLEcount = 0;

                tbVsnLog.Text += repeatCount.ToString() + "'th Continuous Mode Grab : " + m__G.oCam[0].mTargetTriggerCount.ToString() + "\r\n";
                tbVsnLog.SelectionStart = tbVsnLog.Text.Length;
                tbVsnLog.ScrollToCaret();
                m__G.fGraph.Drive_LEDs(0, 0);
                UptoNthMeasure();
                ShowMemoryUsed();
                Thread.Sleep(100);
            }
        }
        //public double[] mY1LUTpos = new double[500];
        //public double[] mY1LUT = new double[500];
        //public double[] mY2LUTpos = new double[500];
        //public double[] mY2LUT = new double[500];
        //public double[] mY3LUTpos = new double[500];
        //public double[] mY3LUT = new double[500];
        private void btnScanTXTYTZ_Click_1(object sender, EventArgs e)
        {
            if (motorizedMeasurementRun)
            {
                AddVsnLog($"Motorized Measurement is running. Can not start RunScanTest()");
                motorizedMeasurementAbort = true;
                btnScan.Enabled = false;
                return;
            }

            mStartAxis = Axis.TX;
            int itrCnt = 1;
            if (cbP45_5Times.Checked)
                itrCnt = 5;
            if (cbLongTerm.Checked)
            {
                mbLongTerm = true;
                itrCnt = 10;
            }
            else
                mbLongTerm = false;


            Task taskRunScanTest = Task.Run(() =>
            {
                AddVsnLog($"Turn On Lighting.");
                m__G.fGraph.mDriverIC.SetLEDpower(1, (int)((mLEDcurrent[0]) * 500));
                m__G.fGraph.mDriverIC.SetLEDpower(2, (int)((mLEDcurrent[1]) * 500));
                Thread.Sleep(8000);
                RunScanTest(itrCnt);
            });
        }
        public void FastCosSin(Point2D[] pts, int len, ref double a, ref double b, ref double cCoef, ref double sCoef)
        {
            Point2d[] lpts = null;

            if (len < 500)
            {
                lpts = new Point2d[len];
                for (int i = 0; i < len; i++)
                    lpts[i] = new Point2d(pts[i].X, pts[i].Y);

                var cRes = FitToCosine(lpts);
                for (int i = 0; i < len; i++)
                {
                    double y = pts[i].X - cRes.Amplitude * (60 * 180 / Math.PI) * Math.Cos(cRes.Period * pts[i].X) - cRes.Offset;
                    lpts[i] = new Point2d(pts[i].X, pts[i].Y);
                }
                var sRes = FitToSine(lpts);
                a = -sRes.Slope;
                b = sRes.Offset;
                cCoef = -cRes.Amplitude;
                sCoef = -sRes.Amplitude;
            }
            else
            {
                lpts = new Point2d[len];
                int klen = len / 100;
                for (int k = 0; k < len; k++)
                {
                    lpts[k] = new Point2d();
                    for (int i = 0; i < 100; i++)
                    {
                        lpts[k].X += pts[i + 100 * k].X;
                        lpts[k].Y += pts[i + 100 * k].Y;
                    }
                    lpts[k].X /= 100;
                    lpts[k].Y /= 100;
                }

                var cRes = FitToCosine(lpts);
                for (int i = 0; i < klen; i++)
                {
                    double y = pts[i].X - cRes.Amplitude * (60 * 180 / Math.PI) * Math.Cos(cRes.Period * pts[i].X) - cRes.Offset;
                    lpts[i] = new Point2d(pts[i].X, pts[i].Y);
                }
                var sRes = FitToSine(lpts);
                a = -sRes.Slope;
                b = sRes.Offset;
                cCoef = -cRes.Amplitude;
                sCoef = -sRes.Amplitude;
            }
        }


    }
}
