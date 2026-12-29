
using System;
using System.Diagnostics;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Drawing;
using Matrox.MatroxImagingLibrary;
using System.Threading;

using System.Windows.Forms;
using System.IO.Ports;
using System.Xml;
using OpenCvSharp;

namespace S2System.Vision
{
    using CSH030Ex;
    using Dln;
    using Dln.Exceptions;
    using OpenCvSharp.Dnn;
    using OpenCvSharp.Extensions;
    using OpenCvSharp.Flann;
    using System;
    using System.Linq.Expressions;
    using System.Runtime.InteropServices;
    using System.Runtime.InteropServices.ComTypes;
    using System.Xml.Serialization;
    using static CSH030Ex.FManage;
    //using static alglib;
    using static CSH030Ex.FVision;
    using static FAutoLearn.FAutoLearn;
    using Point = OpenCvSharp.Point;
    using Size = OpenCvSharp.Size;

    public class SupremeTimer
    {
        [DllImport("Kernel32.dll")]
        public static extern int QueryPerformanceCounter(ref Int64 count);

        [DllImport("Kernel32.dll")]
        public static extern int QueryPerformanceFrequency(ref Int64 frequency);
    }

    public class MILlib
    {
        // One hand-off slot for the displayed image buffer. No frame history or per-frame cache.
        readonly object mProfileViewerLock = new object();
        FiducialFrameSnapshot mProfileViewerPending;
        long mProfileViewerSerial;
        int mProfileViewerBufferFrame = -1;

        public long ProfileViewerSequence
        {
            get { lock (mProfileViewerLock) return mProfileViewerSerial; }
        }

        public void ClearProfileViewerFrames()
        {
            lock (mProfileViewerLock)
            {
                ++mProfileViewerSerial; mProfileViewerPending = null; mProfileViewerBufferFrame = -1;
            }
        }

        long InvalidateProfileViewerFrame(int frame, int buffer)
        {
            // The Vision result image is drawn from buffer 0. Other workers retain no profiles.
            if (buffer != 0) return -1;
            lock (mProfileViewerLock)
            {
                ++mProfileViewerSerial; mProfileViewerPending = null; mProfileViewerBufferFrame = frame;
                return mProfileViewerSerial;
            }
        }

        public int GetProfileViewerBufferFrame(int buffer)
        {
            lock (mProfileViewerLock) return buffer == 0 ? mProfileViewerBufferFrame : -1;
        }

        public FiducialFrameSnapshot TakeProfileViewerFrame(int frame)
        {
            lock (mProfileViewerLock)
            {
                var value = mProfileViewerPending;
                mProfileViewerPending = null; // Transfer ownership to the displayed image, never archive it.
                return value != null && value.Frame == frame && value.Sequence == mProfileViewerSerial ? value : null;
            }
        }

        void StoreProfileViewerFrame(int frame, int buffer, double score, string log,
            FAutoLearn.FZMath.FiducialProfileDetail[][] details, long ticket)
        {
            if (buffer != 0 || ticket < 0 || details == null || details.Length < 2) return;
            try
            {
                var snapshot = new FiducialFrameSnapshot { Frame = frame, Sequence = ticket, Score = score, ScoreLog = log };
                int scale = mFAL.mFidMarkTop[0].MScale;
                for (int mark = 0; mark < 5; mark++)
                {
                    var pos = mDetectedMarkPos[buffer];
                    if (pos != null && mark < pos.Length && (pos[mark].X != 0 || pos[mark].Y != 0))
                    {
                        var size = mark < 3 ? mFAL.mFidMarkSide[0].modelSize : mFAL.mFidMarkTop[0].modelSize;
                        snapshot.HitRegions[mark] = new System.Drawing.Rectangle(pos[mark].X * scale, pos[mark].Y * scale,
                            size.Width * scale, size.Height * scale);
                    }
                    for (int view = 0; view < 2; view++)
                    {
                        var detail = details[view] == null ? null : details[view][mark];
                        var item = new FiducialMarkSnapshot { Detail = detail };
                        snapshot.Views[view][mark] = item;
                        if (detail == null) continue;
                        var src = view == 0 ? mFAL.mSourceImg[buffer] : mFAL.mSourceImg2[buffer];
                        var roi = new Rect(detail.TraceRoiX, detail.TraceRoiY, detail.TraceRoiWidth, detail.TraceRoiHeight);
                        if (src == null || src.Empty() || roi.Width <= 0 || roi.Height <= 0 || roi.X < 0 || roi.Y < 0
                            || roi.Right > src.Width || roi.Bottom > src.Height) continue;
                        using (var crop = src.SubMat(roi)) crop.GetArray(out item.Pixels);
                        item.Width = roi.Width; item.Height = roi.Height;
                    }
                }
                lock (mProfileViewerLock)
                {
                    if (mProfileViewerSerial != ticket || mProfileViewerBufferFrame != frame) return;
                    mProfileViewerPending = snapshot;
                }
            }
            catch (Exception ex)
            {
                // A viewer failure must not fail an inspection or overwrite its score.
                System.Diagnostics.Debug.WriteLine("Profile viewer capture: " + ex.Message);
            }
        }

        public MicroLibrary.MicroTimer uTimer = null;
        public static FAutoLearn.FAutoLearn mFAL = null;

        public const int M_HROI = 1800;

        public static int me = 0;
        public bool m_bAnotherIdle = true;
        //public int MAX_GRAB_COUNT = 0;

        public bool m_bProcess_Vision = false;
        public double FPS;

        public OpenCvSharp.Point2d[][] mAzimuthPts      = new OpenCvSharp.Point2d[15000][];
        public OpenCvSharp.Point2d[][] mAzimuthPtsUpper = new OpenCvSharp.Point2d[15000][];
        public OpenCvSharp.Point2d[][] mAzimuthPtsLower = new OpenCvSharp.Point2d[15000][];
        public OpenCvSharp.Point2d[][] mSubMarkPts      = new OpenCvSharp.Point2d[15000][];     //  frame 별 보조마크 좌표 ( 0:N, 1:S, 2:E ), mSourceImg2 좌표
        public OpenCvSharp.Point[][] mDetectedMarkPts   = new OpenCvSharp.Point[  15000][];     //  frame 별 메인마크 검출 위치 ( mDetectedMarkPos 와 동일, 1/MScale 좌표 )
        public double[] mAvgLED = new double[15000];
        public string[] mFiducialScoreLogs; // Call-local diagnostics, stored by frame index (not worker buffer).
        public double[] mFiducialScores; // Final per-frame score, including auxiliary-view line flags.

        public bool[] mC_pDone  =  new bool[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mC_pX  = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mC_pY  = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mC_pZ  = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mC_pTX = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mC_pTY = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mC_pTZ = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mC_pNewTX = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view

        public double[] mPrism_pTX = new double[15000];  //  
        public double[] mPrism_pTY = new double[15000];  //  
        public double[] mPrism_pTZ = new double[15000];  //  

        public double[] mPOMM_X = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mPOMM_Y = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mPOMM_Z = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mPOMM_TX = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mPOMM_TY = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mPOMM_TZ = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mPOMM_sX = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mPOMM_sY = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mPOMM_tX = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mPOMM_tY = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view

        public double[] mPOMM_rX = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mPOMM_rY = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mPOMM_rZ = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mPOMM_rTX = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mPOMM_rTY = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double[] mPOMM_rTZ = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
        public double mCurMeanBin = 0;

        public void ResetDataBuffer()
        {
            mC_pX = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
            mFiducialScores = Enumerable.Repeat(-100.0, mC_pX.Length).ToArray();
            mFiducialScoreLogs = new string[mC_pX.Length];
            mC_pY = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
            mC_pZ = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
            mC_pTX = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
            mC_pTY = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view
            mC_pTZ = new double[15000];  //  Left 0,1 ;; Right 2,3 in a camera view

            mPrism_pTX = new double[15000];  //  
            mPrism_pTY = new double[15000];  //  
            mPrism_pTZ = new double[15000];  //  
        }

        public double[] mTgradientRatio = new double[15000];
        public double[] mBgradientRatio = new double[15000];
        public static bool bPseudoOMM = false;
        
        
        public double[][] mBufMTF = new double[12][];
        public bool bNoHostPC = false;

        public delegate void DelegateStandbyTrigger();
        //public delegate void DelegateAckSignal(int ch, bool IsHigh);
        public delegate void DelegateTriggerLossDetected();
        //DelegateAckSignal AckSignal;
        DelegateTriggerLossDetected TriggerLoss;
        DelegateStandbyTrigger StandbyTrigger;
        public void RegisterDelegatesTriggerLoss(DelegateTriggerLossDetected fTriggerLoss)
        {
            TriggerLoss = fTriggerLoss;
        }
        public void RegisterDelegatesStandbyTrigger(DelegateStandbyTrigger fStandbyTrigger)
        {
            StandbyTrigger = fStandbyTrigger;
        }

        public void ResetmCpXY()
        {
            mC_pX = new double[15000];
            mFiducialScores = Enumerable.Repeat(-100.0, mC_pX.Length).ToArray();
            mFiducialScoreLogs = new string[mC_pX.Length];
            mC_pY = new double[15000];
            mC_pZ = new double[15000];
            mC_pTX = new double[15000];
            mC_pTY = new double[15000];
            mC_pTZ = new double[15000];
        }

        public int mTmpCount = 0;

        public double[] m_Yscale = new double[2] { 1, 1 };

        public long[] GrabT1 = new long[15000];
        //public long[] GrabT2 = new long[8000];

        public int dAFZM_FrameCount = 0;
        public int dAF_FrameCount = 0;
        public int dZoom_FrameCount = 0;
        public int dAFStep_FrameCount = 0;
        public int dZoomStep_FrameCount = 0;

        public long mTimerFrequency = 0;

        public static int allocatedSysNum = 0;
        public static int MAX_DEFAULT_GRAB_COUNT = 2;                     // 

        public static int MAX_TRGGRAB_COUNT = 10000;                     // 15000 은 장비에서 프레임이 수신되지 않음 ( 전부 88888 ). 초과 프레임은 버퍼를 순서대로 재사용
        public static int MAX_GRAB_COUNT = 1000;                     // max 1000Frame/sec * 5sec = 5000
        public string mMatroxMsg = "";

        //int mOptThresh = 32;
        public static int m_CamCnt = 0;

        private static MIL_ID milApplication = MIL.M_NULL;
        private static MIL_ID milRemoteApplication = MIL.M_NULL;
        public MIL_ID milSystem = MIL.M_NULL;
        private MIL_ID milDigitizer = MIL.M_NULL;
        private MIL_ID milDisplay = MIL.M_NULL;
        public MIL_ID milImageDisp = MIL.M_NULL;
        MIL_INT LicenseModules = 0;

        public long IMAGE_THRESHOLD_VALUE = 26;

        /* Minimum and maximum area of blobs. */
        public long MIN_BLOB_AREA = 40;
        public long MAX_BLOB_AREA = 800;  

        /* Radius of the smallest particles to keep. */
        public static long MIN_BLOB_RADIUS = 2;

        /* Minimum hole compactness corresponding to a washer. */
        public double MIN_COMPACTNESS = 1.5;

        public MIL_ID MilGraphicList = MIL.M_NULL;                 // Graphic list identifier.
        public MIL_ID MilBinImage = MIL.M_NULL;                    // Binary image buffer identifier.
        public MIL_ID MilBlobResult = MIL.M_NULL;                  // Blob result buffer identifier.ㄹ
        public MIL_ID MilBlobContext = MIL.M_NULL;
        public MIL_INT TotalBlobs = 0;                             // Total number of blobs.
        public MIL_INT BlobsWithHoles = 0;                         // Number of blobs with holes.
        public MIL_INT BlobsWithRoughHoles = 0;                    // Number of blobs with rough holes.
        public MIL_INT mBlobSizeX = 0;                                  // Size X of the source buffer
        public MIL_INT mBlobSizeY = 0;                                  // Size Y of the source buffer
        public double[] mBlobCogX = new double[4];                               // X coordinate of center of gravity.
        public double[] mBlobCogY = new double[4];                               // Y coordinate of center of gravity.
        public double[] mBlobRadius = null;                               // Y coordinate of center of gravity.

        const int MAX_THREAD_NUM = 30;
        public byte[][] p_Value = new byte[MAX_THREAD_NUM][];//[M_HROI * 340];
        public byte[] p_Temp = null;
        public byte[][] q_Value = new byte[MAX_THREAD_NUM][];//[M_HROI / 4 * 340 / 4];    // 1/4 축소이미지
        public static double mModelScale = 1.0/3.0;

        public double mWaitLimitForNextTrigger = 1000;  //  msec
        double mWaitLimitForNextTriggerSec = 1.0;

        public struct sSearchModel
        {
            public int width;
            public int height;
            public int conv;
            public int sub;
            public double subconv;
            public int[] img;
            public int[] diffimg;
        }

        public sSearchModel[] mSearchModel = new sSearchModel[4];

        //public int[] m_YawSearchEndY = new int[2];
        //public int[] m_PitchSearchStartY = new int[2];
        //public int[,] mEachThresh = new int[6, 4];

        private MIL_ID[] milSaveBmp = new MIL_ID[1];
        private MIL_ID milTmp = MIL.M_NULL;
        private MIL_ID[] milImageGrab = new MIL_ID[MAX_DEFAULT_GRAB_COUNT];
        public MIL_ID[] milImageData = new MIL_ID[MAX_DEFAULT_GRAB_COUNT];
        private MIL_ID[] milQuaterImg = new MIL_ID[MAX_DEFAULT_GRAB_COUNT];

        public int mTrgBufLength = 15000;
        static private MIL_ID[] milCommonImageGrab = new MIL_ID[MAX_TRGGRAB_COUNT];
        static private MIL_ID[] milCommonImageResize = new MIL_ID[MAX_TRGGRAB_COUNT];
        //private MIL_ID[] milCommonImageGrab7000 = new MIL_ID[MAX_TRGGRAB_7000];
        //private MIL_ID[] milCommonImageGrab4500 = new MIL_ID[MAX_TRGGRAB_4500];
        //private MIL_ID[] milCommonImageGrab2000 = new MIL_ID[MAX_TRGGRAB_2000];
        //private MIL_ID[] milCommonImageGrab800 = new MIL_ID[MAX_TRGGRAB_800];
        //private MIL_ID[] milCommonImageGrab200 = new MIL_ID[MAX_TRGGRAB_200];
        //private MIL_ID[] milCommonImageGrab50 = new MIL_ID[MAX_TRGGRAB_50];
        int MilGrabBufferListSize = 0;


        //blic MIL_ID[] ZoomImageData = new MIL_ID[MAX_GRAB_COUNT];
        public MIL_ID[] InstantImageData;

        private MIL_ID milOverlayImage = MIL.M_NULL;

        private MIL_ID milEvent = MIL.M_NULL;
        private MIL_ID milThread = MIL.M_NULL;
        long keyColor;

        Graphics gr;
        static Font fontData = new System.Drawing.Font("Calibri", 30, FontStyle.Regular);
        static Font fontOKNG = new System.Drawing.Font("Calibri", 200, FontStyle.Bold);

        int m_nCam = 0;
        bool bChildSystem = false;
        bool bInit = false;
        bool bLive = false;
        public bool bLiveA = false;
        bool OnGrab = false;

        bool bFlipX = false;
        bool bFlipY = false;
        double dZoomFactorX = 2.0;
        double dZoomFactorY = 2.0;
        public static int nSizeX = 0;
        public static int nSizeY = 0;
        int nSizeYstep = 0;
        //double mMarkGapL = 11000;
        //double mMarkGapR = 11000;

        public int mm_TopViewThresh = 10;
        public int mm_TopViewMarkMax = 30;
        public int mm_SideViewThresh = 5;
        public int mm_SideViewBright = 15;

        public bool m_bUseUserVariables = false;
        public bool m_bYawTiltWihtTopEdge = false;
        public double mm_FakeMark = 0.38;       //(X + InMidTopX,       Y + InMidTopY )에서 Thresh 이하
        //public int mm_InMidTopX = 14;        //(X + InMidTopX,       Y + InMidTopY )에서 Thresh 이하
        //public int mm_InFrontBottomX = 0;    //(X + InFrontBottomX,  Y + InFrontBottomY )에서 Thresh 이하
        //public int mm_InMidBottomX = 14;     //(X + InMidBottomX,    Y + InMidBottomY )에서 Thresh 이하
        //public int mm_OutRearX1 = 29;        //( X + OutReaX1,       Y + OutReaY1 ) 에서 2*Thresh 이상
        //public int mm_OutRearX2 = 30;        //( X + OutRearX2,      Y + OutReaY2 ) 에서 2*Thresh 이상
        //public int mm_OutBottomX = 6;        //( X + OutBottomX,     Y + OutBottomY ) 에서 2*Thresh 이상        
        //public int mm_OutMidTopX = 10;       //( X + OutMidTopX,     Y + OutMidTopY ) 에서 2*Thresh 이상        

        //public int mm_InMidTopY = 0;         //(X + InMidTopX,       Y + InMidTopY )에서 Thresh 이하
        //public int mm_InFrontBottomY = 10;   //(X + InFrontBottomX,  Y + InFrontBottomY )에서 Thresh 이하
        //public int mm_InMidBottomY = 10;     //(X + InMidBottomX,    Y + InMidBottomY )에서 Thresh 이하
        //public int mm_OutRearY1 = 2;         //( X + OutReaX1,       Y + OutReaY1 ) 에서 2*Thresh 이상
        //public int mm_OutRearY2 = 2;         //( X + OutRearX2,      Y + OutReaY2 ) 에서 2*Thresh 이상
        //public int mm_OutBottomY = 22;       //( X + OutBottomX,     Y + OutBottomY ) 에서 2*Thresh 이상        
        //public int mm_OutMidTopY = -10;      //( X + OutMidTopX,     Y + OutMidTopY ) 에서 2*Thresh 이상        


        public double[] mOldAx = new double[6];
        public double[] mOldAy = new double[6];

        //public double[] mMScaleS = new double[2] { 1, 1 };
        //public double[] mMScalePitchaw = new double[2] { 1, 1 };
        //public double[] mMScalePitch = new double[2] { 1, 1 };

        public double[] sArea = new double[100];

        double dVisionScale = 1.0;
        public int nGrabIndex = 0;
        public int nMaxGrabCount = 0;

        public System.Drawing.Point nBoxP1 = new System.Drawing.Point();
        public System.Drawing.Point nBoxP2 = new System.Drawing.Point();

        public string mDataMsg = "";


        //public SerialPort              sPortCam1    = new SerialPort();
        //public SerialPort              sPortCam2    = new SerialPort();

        public class HookDataObject
        {
            public MIL_ID milImageDisp;
            public MIL_ID[] milImageGrab = new MIL_ID[MAX_DEFAULT_GRAB_COUNT];
            public MIL_ID[] milImageData = new MIL_ID[MAX_DEFAULT_GRAB_COUNT];
            public MIL_ID milEvent;
            public MIL_INT milGrabNumber;
            public MIL_INT milGrabIndex;
            public MIL_INT milExit;
            public int m_nCam;
        }

        public HookDataObject userHookData = null;
        GCHandle userHookDataHandle;
        MIL_DIG_HOOK_FUNCTION_PTR userHookFuncDelegate = null;
        MIL_THREAD_FUNCTION_PTR userThreadDelegate = null;

        public class myReverserClass : IComparer
        {

            // Calls CaseInsensitiveComparer.Compare with the parameters reversed.
            int IComparer.Compare(Object x, Object y)
            {
                return ((new CaseInsensitiveComparer()).Compare(y, x));
            }

        }
        public struct dPoint
        {
            public double x;
            public double y;
        };

        public struct dLine
        {
            public double dSlope;
            public double dYintercept;
        };
        //public IComparer Max2MinComparer;

        public bool IsInit { get { return bInit; } }
        public bool IsLive { get { return bLive; } }
        public bool IsLiveA { get { return bLiveA; } }
        public int SizeX { get { return nSizeX; } }
        public int SizeY { get { return nSizeY; } }

        public double ZoomFactorX
        {
            get { return dZoomFactorX; }
            set { dZoomFactorX = value; }
        }
        public double ZoomFactorY
        {
            get { return dZoomFactorY; }
            set { dZoomFactorY = value; }
        }

        public double VisionScale
        {
            get { return dVisionScale; }
            set { dVisionScale = value; }
        }

        //public void SetXYScale(double Lx, double Ly, double Rx, double Ry)
        //{
        //    mMScaleS[0] = Lx;   //  Left Camera - Yaw
        //    mMScalePitch[0] = Ly;
        //    mMScaleS[1] = Rx;   //  Right Camera - Pitch & Stroke
        //    mMScalePitch[1] = Ry;
        //}

        //  Grab 원본 임시 버퍼 : 받은 즉시 Crop 하고 다시 읽지 않으므로 프레임별로 보관할 필요 없음
        //  ( 기존 staticImgBuf[15000] = 1800 x 342 x 15000 = 약 9.2GB 상시 점유 ) → 스레드별 1 개 ( Hook 이 여러 스레드에서 동시 호출되므로 )
        [ThreadStatic] private static byte[] tRawImgBuf;
        private static byte[] GetRawImgBuf()
        {
            int len = nSizeX * nSizeY;
            if (tRawImgBuf == null || tRawImgBuf.Length != len)
                tRawImgBuf = new byte[len];
            return tRawImgBuf;
        }

        public void ImageProcManager()
        {
            for (int k = 0; k < 15000; k++)
            {
                mFAL.mSourceImg[k] = new Mat(Global.mMergeImgHeight, Global.mMergeImgWidth, MatType.CV_8UC1, new Scalar(0));
                mFAL.mSourceImg2[k] = new Mat(420, 550, MatType.CV_8UC1, new Scalar(0));
                //  PseudoOMM 은 R_T 기준을 사용하므로 프레임별 OMM 영상 버퍼 불필요 ( 15000 개 약 2.6GB )
                //mFAL.mOMMSImg[k] = new Mat(190, 550, MatType.CV_8UC1);
                //mFAL.mOMMTImg[k] = new Mat(270, 260, MatType.CV_8UC1);
            }
            //  PseudoOMM 축소이미지 버퍼 : ResizeSourceImg 가 프레임마다 GetArray(out) 로 새로 만들므로 전체 할당은 불필요.
            //  [0] 이 null 이면 StaticFineCOG 가 병렬 처리 중 0~29 를 재할당(경합)하므로 0~29 만 미리 할당해 둔다.
            for (int k = 0; k < 30; k++)
            {
                mFAL.qOMMS_Value[k] = new byte[550 * 95];
                mFAL.qOMMT_Value[k] = new byte[260 * 135];  //  260 x (270/2)
                mFAL.qOMMS1X_Value[k] = new byte[550 * 190];
                mFAL.qOMMT1X_Value[k] = new byte[260 * 270];
            }
        }
        static void AddImageToQueue(int imageIndex)
        {
            byte[] raw = GetRawImgBuf();
            MIL.MbufGet2d(milCommonImageGrab[imageIndex% MAX_TRGGRAB_COUNT], 0, 0, nSizeX, nSizeY, raw);

            StaticCropImage(raw, imageIndex);

            //queues[k].Enqueue(imageIndex);

            //events[k].Set();
        }
        public void SetBlobAreaMinMax(int lmin, int lmax)
        {
            MIN_BLOB_AREA = lmin;
            MAX_BLOB_AREA = lmax;
        }

        //------------------------------------------------------------------------------------------------------------------------------------------------
        public MILlib(double ZoomFactor)
        {
            mFiducialScores = Enumerable.Repeat(-100.0, mC_pX.Length).ToArray();
            mFiducialScoreLogs = new string[mC_pX.Length];
            dZoomFactorX = ZoomFactor;
            dZoomFactorY = ZoomFactor;
            nMaxGrabCount = MAX_GRAB_COUNT;

            m_CamCnt++;


            for (int i = 0; i < 15000; i++)
            {
                mAzimuthPts[i] = new OpenCvSharp.Point2d[12];
                mAzimuthPtsUpper[i] = new OpenCvSharp.Point2d[12];
                mAzimuthPtsLower[i] = new OpenCvSharp.Point2d[12];
                mSubMarkPts[i] = new OpenCvSharp.Point2d[3];
            }

            mFAL = new FAutoLearn.FAutoLearn();

            for (int i = 0; i < 12; i++)
            {
                mBufMTF[i] = new double[15000];
            }
        }

        //------------------------------------------------------------------------------------------------------------------------------------------------
        ~MILlib()
        {
            if (bInit == true)
                Free();
        }

        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void ClearPoints()
        {
            for (int i = 0; i < 15000; i++)
                mC_pDone[i] = false;
        }

        public bool ChangeDataFormat(MIL_INT DigNum, string DataFormat)
        {
            if (milDigitizer != MIL.M_NULL)
            {
                MIL.MdigFree(milDigitizer);
                milDigitizer = MIL.M_NULL;
            }

            MIL.MdigAlloc(milSystem, DigNum, DataFormat, MIL.M_DEFAULT, ref milDigitizer);
            if (milDigitizer == MIL.M_NULL)
            {
                mMatroxMsg = "No More Digitizer";
                return false;
            }

            MIL.MdigControl(milDigitizer, MIL.M_GRAB_MODE, MIL.M_ASYNCHRONOUS);
            MIL.MdigControl(milDigitizer, MIL.M_GRAB_TIMEOUT, 990);                    //  500 일때 Best
            MIL.MdigControl(milDigitizer, MIL.M_IO_DEBOUNCE_TIME + MIL.M_AUX_IO8, 255000); //255000

            return true;
        }
        public bool Init(int lVROI, int lHROI, int lVROIstep, int nCamIndex, string SystemName, MIL_INT SystemNum, MIL_INT DigNum, string DataFormat = "M_RS170", bool FlipX = false, bool FlipY = false)
        {
            me++;
            ImageProcManager();
            bool bHaveDigitizer = false;

            m_nCam = nCamIndex;

            if ( userHookData==null)
                userHookData = new HookDataObject();

            for (int n = 0; n < MAX_DEFAULT_GRAB_COUNT; n++)
            {
                milImageGrab[n] = MIL.M_NULL;
                milImageData[n] = MIL.M_NULL;
            }

            for (int n = 0; n < MAX_TRGGRAB_COUNT; n++)
                milCommonImageGrab[n] = MIL.M_NULL;


            //////// Inquire MIL licenses.
            ////////MIL.MsysInquire(milSystem, MIL.M_OWNER_APPLICATION, ref milRemoteApplication);
            ////////MIL.MappInquire(milRemoteApplication, MIL.M_LICENSE_MODULES, ref LicenseModules);

            //MIL.MappAllocDefault(MIL.M_DEFAULT, ref milApplication, ref milSystem, ref milDisplay, ref milDigitizer, MIL.M_NULL);


            if (MIL.MappInquire(MIL.M_DEFAULT, MIL.M_CURRENT_APPLICATION) == MIL.M_NULL)
            {
                MIL.MappAlloc("M_DEFAULT", MIL.M_DEFAULT, ref milApplication);

                if (milApplication == MIL.M_NULL)
                {
                    mMatroxMsg = "Fail to MIL.MappAlloc()";
                    return false;
                }
            }

            if (MIL.MsysAlloc(MIL.M_DEFAULT, SystemName, SystemNum, MIL.M_DEFAULT, ref milSystem) == MIL.M_NULL)
            {
                //MessageBox.Show("Check \"Matrox Imaging Adapter\" in Hardware Management Console.");
                //System.Diagnostics.Process process = new System.Diagnostics.Process();
                //System.Diagnostics.ProcessStartInfo startInfo = new System.Diagnostics.ProcessStartInfo();
                //startInfo.WindowStyle = System.Diagnostics.ProcessWindowStyle.Normal;
                //startInfo.FileName = "cmd.exe";
                //startInfo.Arguments = "/C mmc /b devmgmt.msc";
                //process.StartInfo = startInfo;
                //process.Start();
                mMatroxMsg = "Fail to MIL.MsysAlloc()";
                return false;
            }
            else
            {
                //MessageBox.Show("MsysControl " + DigNum + " milSystem = " + milSystem.ToString());
                MIL.MsysControl(milSystem, MIL.M_MODIFIED_BUFFER_HOOK_MODE, MIL.M_SINGLE_THREAD);   //  Hook 을 Grab 순서대로 처리 → 버퍼도 순서대로 재사용되어 idx % MAX_TRGGRAB_COUNT 가 항상 맞음
            }
            allocatedSysNum++;

            if (SystemName == "M_SYSTEM_HOST" || SystemName == "M_SYSTEM_VGA" || SystemName == "M_SYSTEM_GPU")
                bHaveDigitizer = false;
            else
                bHaveDigitizer = true;

            if (bHaveDigitizer == true)
            {
                MIL.MdigAlloc(milSystem, DigNum, DataFormat, MIL.M_DEFAULT, ref milDigitizer);
                if (milDigitizer == MIL.M_NULL)
                {
                    mMatroxMsg = "No More Digitizer";
                    return false;
                }

                MIL.MdigControl(milDigitizer, MIL.M_GRAB_MODE, MIL.M_ASYNCHRONOUS);
                MIL.MdigControl(milDigitizer, MIL.M_GRAB_TIMEOUT, 990);                    //  500 일때 Best
                MIL.MdigControl(milDigitizer, MIL.M_IO_DEBOUNCE_TIME + MIL.M_AUX_IO8, 255000);

                nSizeX = lHROI;  //  Mirror Tilt OIS
                nSizeY = lVROI;
                nSizeYstep = lVROI - 100;
            }

            //for (int n = 0; n < 20; n++)
            //    MIL.MbufAlloc2d(milSystem, nSizeX/3, nSizeY/3, 8, MIL.M_IMAGE + MIL.M_PROC + MIL.M_NON_PAGED, ref milCommonImageResize[n]);

            for (int n = 0; n < MAX_DEFAULT_GRAB_COUNT; n++)
            {
                MIL.MbufAlloc2d(milSystem, nSizeX, nSizeY, 8, MIL.M_IMAGE + MIL.M_GRAB + MIL.M_NON_PAGED, ref milImageGrab[n]);
                MIL.MbufAlloc2d(milSystem, nSizeX / 4, nSizeY / 4, 8, MIL.M_IMAGE + MIL.M_PROC + MIL.M_NON_PAGED, ref milQuaterImg[n]);
                MIL.MbufAlloc2d(milSystem, nSizeX, nSizeY, 8, MIL.M_IMAGE + MIL.M_PROC, ref milImageData[n]);
            }

            //for (int n = 0; n < MAX_GRAB_COUNT; n++)
            //{
            //    MIL.MbufAlloc2d(milSystem, nSizeX, nSizeY, 8, MIL.M_IMAGE + MIL.M_PROC, ref ZoomImageData[n]);
            //}

            for (int n = 0; n < MAX_TRGGRAB_COUNT; n++)
            {
                MIL.MbufAlloc2d(milSystem, (int)(nSizeX * mModelScale), (int)(nSizeY * mModelScale), 8, MIL.M_IMAGE + MIL.M_PROC + MIL.M_NON_PAGED, ref milCommonImageResize[n]);
                MIL.MbufAlloc2d(milSystem, nSizeX, nSizeY, 8, MIL.M_IMAGE + MIL.M_GRAB + MIL.M_NON_PAGED + MIL.M_PROC, ref milCommonImageGrab[n]);
                if (milCommonImageGrab[n] != MIL.M_NULL)
                    MIL.MbufClear(milCommonImageGrab[n], 0x40);
                else
                {
                    mMatroxMsg = "Fail to alloc grab buffer " + n + " / " + MAX_TRGGRAB_COUNT;
                    MessageBox.Show(mMatroxMsg + "\r\nMILConfig 의 Non-paged memory 설정을 확인하세요.");
                    return false;
                }
            }

            MilGrabBufferListSize = MAX_TRGGRAB_COUNT;
            //for (MilGrabBufferListSize = 0; MilGrabBufferListSize < MAX_TRGGRAB_COUNT; MilGrabBufferListSize++)
            //{
            //    MIL.MbufAlloc2d(milSystem, nSizeX, nSizeY, 8, MIL.M_IMAGE + MIL.M_GRAB + MIL.M_NON_PAGED + MIL.M_PROC, ref milCommonImageGrab[MilGrabBufferListSize]);

            //    if (milCommonImageGrab[MilGrabBufferListSize] != MIL.M_NULL)
            //    {
            //        MIL.MbufClear(milCommonImageGrab[MilGrabBufferListSize], 0x40);
            //        //MIL.MbufClear(milCommonImageGrab[MilGrabBufferListSize], 0xFF);
            //    }
            //    else
            //    {
            //        break;
            //    }
            //}




            MIL.MbufAlloc2d(milSystem, nSizeX, nSizeY, 8, MIL.M_IMAGE + MIL.M_GRAB + MIL.M_DISP + MIL.M_PROC, ref milImageDisp);
            MIL.MbufClear(milImageDisp, 0);

            MIL.MdispAlloc(milSystem, MIL.M_DEFAULT, "M_DEFAULT", MIL.M_DEFAULT, ref milDisplay);

            MIL.MdispZoom(milDisplay, dZoomFactorX, dZoomFactorY);
            MIL.MgraControl(MIL.M_DEFAULT, MIL.M_DRAW_ZOOM_X, dZoomFactorX);
            MIL.MgraControl(MIL.M_DEFAULT, MIL.M_DRAW_ZOOM_Y, dZoomFactorY);

            MIL.MthrAlloc(milSystem, MIL.M_EVENT, MIL.M_DEFAULT, MIL.M_NULL, MIL.M_NULL, ref milEvent);

            userHookData.milImageDisp = milImageDisp;
            userHookData.milImageGrab = milImageGrab;
            userHookData.milImageData = milImageData;
            userHookData.milEvent = milEvent;
            userHookData.milGrabNumber = 0;
            userHookData.milGrabIndex = 0;
            userHookData.milExit = 0;
            userHookData.m_nCam = nCamIndex;

            userHookDataHandle = GCHandle.Alloc(userHookData);
            userHookFuncDelegate = new MIL_DIG_HOOK_FUNCTION_PTR(DigHookFunction);
            userThreadDelegate = new MIL_THREAD_FUNCTION_PTR(MyThread__Live);

            MIL.MthrAlloc(milSystem, MIL.M_THREAD, MIL.M_DEFAULT, userThreadDelegate, GCHandle.ToIntPtr(userHookDataHandle), ref milThread);

            bFlipX = FlipX;
            bFlipY = FlipY;
            bInit = true;

            MIL.MappControl(MIL.M_DEFAULT, MIL.M_ERROR, MIL.M_PRINT_DISABLE);




            // Old Style
            //MIL.MblobAllocFeatureList(milSystem, ref MilBlobContext);
            ////MIL.MblobSelectFeature(MilBlobContext, MIL.M_AREA);
            //MIL.MblobSelectFeature(MilBlobContext, MIL.M_CENTER_OF_GRAVITY);
            //MIL.MblobSelectFeature(MilBlobContext, MIL.M_GRAYSCALE);
            //MIL.MblobSelectFeature(MilBlobContext, MIL.M_BOX);
            ////MIL.MblobAllocResult(milSystem, ref MilBlobResult);
            //PrepareBlob();
            ////PrepareBlob();

            //// New Style
            ////MIL.MblobAlloc(milSystem, MIL.M_DEFAULT, MIL.M_DEFAULT, ref MilBlobContext);  // 대체 실패
            ////MIL.MblobControl(MilBlobContext, MIL.M_AREA, MIL.M_ENABLE); //  대체성공 - 의미 없음 삭제해도 됨
            ////MIL.MblobControl(MilBlobContext, MIL.M_CENTER_OF_GRAVITY + MIL.M_GRAYSCALE, MIL.M_ENABLE);  //  대체실패
            //MIL.MblobAllocResult(milSystem, MIL.M_DEFAULT, MIL.M_DEFAULT, ref MilBlobResult);   //  대체검증완료

            //MIL.MblobAllocFeatureList(milSystem, ref MilBlobContext);
            //MIL.MblobSelectFeature(MilBlobContext, MIL.M_AREA);
            //MIL.MblobSelectFeature(MilBlobContext, MIL.M_CENTER_OF_GRAVITY);

            //// Allocate a blob result buffer.
            //MIL.MblobAllocResult(milSystem, ref MilBlobResult);
            //PrepareBlob();

            p_Temp = new byte[nSizeX * nSizeY];

            for (int i = 0; i < MAX_THREAD_NUM; i++)
            {
                p_Value[i] = new byte[M_HROI * nSizeY];
            }

            //Max2MinComparer = new myReverserClass();

            SupremeTimer.QueryPerformanceFrequency(ref mTimerFrequency);
            ClearPoints();

            //ReadVisionParam();
            //ReadYtoPXoffset();

            if ( !mFAL.LoadLastFMI())
            {
                mMatroxMsg = "Fail to Load LastFMIfile.txt";
                return false;
            }

            mBackgroundNoise = new int[nSizeX];
            mBackgroundNoiseY = new int[nSizeY];

            PrepareFineCOG();
            return true;
        }

#if OFFLINE
        //  OFFLINE : Init() 중 MIL 할당을 제외한 나머지 초기화만 동일 순서로 수행 (bInit 은 false 유지)
        public bool InitOffline(int lVROI, int lHROI, int lVROIstep, int nCamIndex, bool FlipX = false, bool FlipY = false)
        {
            m_nCam = nCamIndex;
            nSizeX = lHROI;
            nSizeY = lVROI;
            nSizeYstep = lVROI - 100;
            bFlipX = FlipX;
            bFlipY = FlipY;

            p_Temp = new byte[nSizeX * nSizeY];
            for (int i = 0; i < MAX_THREAD_NUM; i++)
                p_Value[i] = new byte[M_HROI * nSizeY];

            SupremeTimer.QueryPerformanceFrequency(ref mTimerFrequency);
            ClearPoints();

            if (!mFAL.LoadLastFMI())
            {
                mMatroxMsg = "Fail to Load LastFMIfile.txt";
                return false;
            }

            mBackgroundNoise = new int[nSizeX];
            mBackgroundNoiseY = new int[nSizeY];

            PrepareFineCOG();
            return true;
        }
#endif

        public void ResetModelScale(double scale)
        {
            if (mModelScale == scale)
                return;

            mModelScale = scale;
            for (int n = 0; n < MAX_TRGGRAB_COUNT; n++)
                if (milCommonImageResize[n] != MIL.M_NULL) MIL.MbufFree(milCommonImageResize[n]);

            for (int n = 0; n < MAX_TRGGRAB_COUNT; n++)
                MIL.MbufAlloc2d(milSystem, (int)(nSizeX * mModelScale), (int)(nSizeY * mModelScale), 8, MIL.M_IMAGE + MIL.M_PROC + MIL.M_NON_PAGED, ref milCommonImageResize[n]);

         }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void Free()
        {
            if (IsLiveA == true)
                HaltA();

            userHookData.milExit = 1;

            // Fire Event
            MIL.MthrControl(userHookData.milEvent, MIL.M_EVENT_SET, MIL.M_SIGNALED);

            if (milThread != MIL.M_NULL)
            {
                MIL.MthrFree(milThread);
                milThread = MIL.M_NULL;
            }

            userHookDataHandle.Free();

            if (milEvent != MIL.M_NULL)
            {
                MIL.MthrFree(milEvent);
                milEvent = MIL.M_NULL;
            }

            if (milImageDisp != MIL.M_NULL) MIL.MbufFree(milImageDisp);

            //for (int n = 0; n < MAX_GRAB_COUNT; n++)
            //{
            //    if (ZoomImageData[n] != MIL.M_NULL) MIL.MbufFree(ZoomImageData[n]);
            //}

            for (int n = 0; n < MAX_TRGGRAB_COUNT; n++)
            {
                if (milCommonImageGrab[n] != MIL.M_NULL) MIL.MbufFree(milCommonImageGrab[n]);
                if (milCommonImageResize[n] != MIL.M_NULL) MIL.MbufFree(milCommonImageResize[n]);
            }

            for (int n = 0; n < MAX_DEFAULT_GRAB_COUNT; n++)
            {
                if (milImageGrab[n] != MIL.M_NULL) MIL.MbufFree(milImageGrab[n]);
                if (milImageData[n] != MIL.M_NULL) MIL.MbufFree(milImageData[n]);
                if (milQuaterImg[n] != MIL.M_NULL) MIL.MbufFree(milQuaterImg[n]);
            }

            if (milDisplay != MIL.M_NULL)
            {
                MIL.MdispFree(milDisplay);
                milDisplay = MIL.M_NULL;
            }

           if (milDigitizer != MIL.M_NULL)
            {
                MIL.MdigFree(milDigitizer);
                milDigitizer = MIL.M_NULL;
            }

            if (bChildSystem == false)
            {
                if (milSystem != MIL.M_NULL)
                {
                    MIL.MsysFree(milSystem);
                    milSystem = MIL.M_NULL;
                    allocatedSysNum--;
                    me--;
                }
            }

            if (allocatedSysNum == 0)
            {
                if (milApplication != MIL.M_NULL)
                {
                    MIL.MappFree(milApplication);
                    milApplication = MIL.M_NULL;
                }
            }

            //FinishBlob();
            bInit = false;
        }
        //public void ReadYtoPXoffset()
        //{
        //    StreamReader sr = null;
        //    if (File.Exists("YtoPXoffset.txt"))
        //    {
        //        sr = new StreamReader("YtoPXoffset.txt");
        //        string strTmp1 = sr.ReadLine();
        //        string strTmp2 = sr.ReadLine();
        //        sr.Close();
        //        mYtoPXoffset[0] = Convert.ToInt32(strTmp1);
        //        mYtoPXoffset[1] = Convert.ToInt32(strTmp2);
        //    }
        //    else
        //    {
        //        mYtoPXoffset[0] = 1000;
        //        mYtoPXoffset[1] = 1000;
        //    }
        //}
        //------------------------------------------------------------------------------------------------------------------------------------------------
        //---------------------------------------------------   Display Function  ------------------------------------------------------------------------
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void SelectWindow(IntPtr wndHandle)
        {
#if OFFLINE
            if (!bInit) return;     //  OFFLINE : MIL 미초기화 상태에서 MIL 호출 방지
#endif
            MIL.MdispSelectWindow(milDisplay, milImageDisp, wndHandle);

            MIL.MdispControl(milDisplay, MIL.M_OVERLAY, MIL.M_ENABLE);
            MIL.MdispInquire(milDisplay, MIL.M_OVERLAY_ID, ref milOverlayImage);
            MIL.MdispInquire(milDisplay, MIL.M_TRANSPARENT_COLOR, ref keyColor);
            MIL.MdispControl(milDisplay, MIL.M_OVERLAY_CLEAR, MIL.M_DEFAULT);
            MIL.MdispControl(milDisplay, MIL.M_OVERLAY_SHOW, MIL.M_ENABLE);

            MIL.MdispZoom(milDisplay, dZoomFactorX, dZoomFactorY);
            //MIL.MdispPan(milDisplay, 400, 0);   //  그림을 왼쪽으로 400 이동
        }

        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void DisplayZoom(double dZoomX, double dZoomY)
        {
#if OFFLINE
            if (!bInit) return;     //  OFFLINE : MIL 미초기화 상태에서 MIL 호출 방지
#endif
            if (dZoomX == 0 || dZoomY == 0)
                MIL.MdispControl(milDisplay, MIL.M_SCALE_DISPLAY, MIL.M_ENABLE);
            else
            {
                dZoomFactorX = dZoomX;
                dZoomFactorY = dZoomY;
                MIL.MdispZoom(milDisplay, dZoomFactorX, dZoomFactorY);
            }
        }

        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void DisplayFit()
        {
            MIL.MdispControl(milDisplay, MIL.M_SCALE_DISPLAY, MIL.M_ENABLE);
        }

        //------------------------------------------------------------------------------------------------------------------------------------------------
        //---------------------------------------------------   Overlay  Draw  ---------------------------------------------------------------------------
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void DrawClear()
        {
#if OFFLINE
            if (!bInit) return;     //  OFFLINE : MIL 미초기화 상태에서 MIL 호출 방지
#endif
            MIL.MbufClear(milOverlayImage, keyColor);
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------

        public void DrawCross(double Color)
        {
            MIL.MgraColor(MIL.M_DEFAULT, Color);
            MIL.MgraLine(MIL.M_DEFAULT, milOverlayImage, 0, SizeY / 2, SizeX, SizeY / 2);
            MIL.MgraLine(MIL.M_DEFAULT, milOverlayImage, SizeX / 2, 0, SizeX / 2, SizeY);
        }

        //------------------------------------------------------------------------------------------------------------------------------------------------
        //---------------------------------------------------   Overlay DC Draw  -------------------------------------------------------------------------
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void DrawSetDCalloc()
        {
#if OFFLINE
            if (!bInit) return;     //  OFFLINE : MIL 미초기화 상태에서 MIL 호출 방지 (gr == null 이면 Draw 생략됨)
#endif
            MIL.MbufControl(milOverlayImage, MIL.M_DC_ALLOC, MIL.M_DEFAULT);
            IntPtr hCustomDC = (IntPtr)MIL.MbufInquire(milOverlayImage, MIL.M_DC_HANDLE, MIL.M_NULL);
            //MessageBox.Show(m_nCam.ToString() + " hCustomDC" + hCustomDC.ToString());
            if (!hCustomDC.Equals(IntPtr.Zero))
            {
                gr = Graphics.FromHdc(hCustomDC);
                //MessageBox.Show("Cam = " + m_nCam);
            }
        }

        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void DrawSetDCfree()
        {
#if OFFLINE
            if (!bInit) return;     //  OFFLINE : MIL 미초기화 상태에서 MIL 호출 방지
#endif
            if (gr != null)
                gr.Dispose();
            MIL.MbufControl(milOverlayImage, MIL.M_DC_FREE, MIL.M_DEFAULT);
            MIL.MbufControl(milOverlayImage, MIL.M_MODIFIED, MIL.M_DEFAULT);
        }

        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void DrawDCCross(Brush color)
        {
            DrawSetDCalloc();

            if (gr != null)
            {
                Pen pen = new Pen(color, 1);
                gr.DrawLine(pen, 0, SizeY / 2, SizeX, SizeY / 2);   //  시작점 - 끝점
                gr.DrawLine(pen, SizeX/2, 0, SizeX/2, SizeY);
                //gr.DrawLine(pen, 1380, 0, 1380, SizeY);
            }

            DrawSetDCfree();
        }

        public void DrawCSHCross(Brush color)
        {
            DrawSetDCalloc();

            if (gr != null)
            {
                Pen pen = new Pen(color, 1);
                //gr.DrawLine(pen, M_HROI / 2 - 5, SizeY / 2, M_HROI / 2 + 5, SizeY / 2);   //  시작점 - 끝점
                //gr.DrawLine(pen, SizeX / 2, SizeY / 2 - 5, SizeX / 2, SizeY / 2 + 5);

                //gr.DrawLine(pen, 65, 0, 65, SizeY);
                //gr.DrawLine(pen, SizeX - 65, 0, SizeX - 65, SizeY);

                Pen penS = new Pen(Brushes.Aqua, 1);

                ///////////////////////////////////////////////////////////////////////
                //  Draw Reference Line for Image Sensor PCB
                //gr.DrawLine(penS, M_HROI / 2 - 5, SizeY / 2 - 12, M_HROI / 2 + 5, SizeY / 2 - 12);   //  시작점 - 끝점
                //gr.DrawLine(penS, SizeX / 2, SizeY / 2 - 17, SizeX / 2, SizeY / 2 - 7);

                //gr.DrawLine(pen, 0, SizeY/2 - 40, SizeX / 2 - 130 , SizeY/2 - 40);   //  시작점 - 끝점
                //gr.DrawLine(pen, 0, SizeY/2 - 25, SizeX / 2 - 145 , SizeY/2 - 25);   //  시작점 - 끝점
                //gr.DrawLine(pen, 0, SizeY/2 - 10, SizeX / 2 - 160 , SizeY/2 - 10);   //  시작점 - 끝점

                //gr.DrawLine(pen, SizeX / 2 - 130 , SizeY/2 - 40, SizeX / 2 - 130, nSizeY);
                //gr.DrawLine(pen, SizeX / 2 - 145 , SizeY/2 - 25, SizeX / 2 - 145, nSizeY);
                //gr.DrawLine(pen, SizeX / 2 - 160 , SizeY/2 - 10, SizeX / 2 - 160, nSizeY);

                //gr.DrawLine(pen, SizeX / 2 + 134 , SizeY/2 - 54, SizeX / 2 + 134, nSizeY);   //  시작점 - 끝점
                //gr.DrawLine(pen, SizeX / 2 + 149 , SizeY/2 - 39, SizeX / 2 + 149, nSizeY);   //  시작점 - 끝점
                //gr.DrawLine(pen, SizeX / 2 + 164 , SizeY/2 - 24, SizeX / 2 + 164, nSizeY);   //  시작점 - 끝점

                //gr.DrawLine(pen, SizeX / 2 + 134 , SizeY/2 - 54, nSizeX, SizeY/2 - 54);
                //gr.DrawLine(pen, SizeX / 2 + 149 , SizeY/2 - 39, nSizeX, SizeY/2 - 39);
                //gr.DrawLine(pen, SizeX / 2 + 164 , SizeY/2 - 24, nSizeX, SizeY/2 - 24);

                ///////////////////////////////////////////////////////////////////////
                //  Draw Reference Line for Dummy Lens

                int HalfHwnd = 195;
                int yCenter = SizeY / 2 - 30;

                gr.DrawLine(pen, 0, yCenter - 32 , SizeX / 2 - HalfHwnd + 20, yCenter - 32 );   //  시작점 - 끝점
                gr.DrawLine(pen, 0, yCenter -  0 , SizeX / 2 - HalfHwnd,      yCenter -  0 );   //  시작점 - 끝점
                gr.DrawLine(pen, 0, yCenter + 32 , SizeX / 2 - HalfHwnd - 20, yCenter + 32 );   //  시작점 - 끝점

                gr.DrawLine(pen, SizeX / 2 - HalfHwnd + 20, yCenter - 32 , SizeX / 2 - HalfHwnd + 20,  nSizeY);
                gr.DrawLine(pen, SizeX / 2 - HalfHwnd,      yCenter - 0  , SizeX / 2 - HalfHwnd,       nSizeY);
                gr.DrawLine(pen, SizeX / 2 - HalfHwnd - 20, yCenter + 32 , SizeX / 2 - HalfHwnd - 20,  nSizeY);

                gr.DrawLine(pen, SizeX / 2 + HalfHwnd - 20, yCenter - 32 , SizeX / 2 + HalfHwnd - 20,  nSizeY);   //  시작점 - 끝점
                gr.DrawLine(pen, SizeX / 2 + HalfHwnd,      yCenter - 0  , SizeX / 2 + HalfHwnd,       nSizeY);   //  시작점 - 끝점
                gr.DrawLine(pen, SizeX / 2 + HalfHwnd + 20, yCenter + 32 , SizeX / 2 + HalfHwnd + 20,  nSizeY);   //  시작점 - 끝점

                gr.DrawLine(pen, SizeX / 2 + HalfHwnd - 20, yCenter - 32 , nSizeX, yCenter - 32 );
                gr.DrawLine(pen, SizeX / 2 + HalfHwnd,      yCenter - 0  , nSizeX, yCenter - 0  );
                gr.DrawLine(pen, SizeX / 2 + HalfHwnd + 20, yCenter + 32 , nSizeX, yCenter + 32 );
            }

            DrawSetDCfree();
        }

        public void DrawMarkPos(Brush color, System.Drawing.Point[] p)
        {
            DrawSetDCalloc();

            if (gr != null)
            {
                int x = 0;
                int y = 0;
                Pen pen = new Pen(color, 2);
                for ( int i= 0; i< p.Length; i++)
                {
                    //  그림그릴 때 CropGap 적용
                    //  mark 0, 1 은 위로 CropABgap/2 만큼 이동
                    //  mark 2 은 아래로 CropABgap/2 만큼 이동
                    //  mark 3 은 우측으로 CropCgap/2 만큼 이동
                    //  mark 4 은 좌측으로 CropCgap/2 만큼 이동
                    x = nSizeX / 2 + p[i].X;
                    y = nSizeY / 2 + p[i].Y;
                    switch (i)
                    {
                        case 0:
                        case 1:
                            y -= CropABgap / 2;// CropABgap / 2;
                            break;
                        case 2:
                            y += CropABgap / 2;// CropABgap / 2;
                            break;
                        case 3:
                            x += (500 - CropCgap) / 2;
                            //y += 30;
                            break;
                        case 4:
                            x -= (500 - CropCgap) / 2;
                            //y += 30;
                            break;
                    }
                    y -= 4;

                    gr.DrawLine(pen, x - 5  , y      , x + 5    , y     );   //  시작점 - 끝점
                    gr.DrawLine(pen, x      , y - 5  , x        , y + 5 );
                }
            }

            DrawSetDCfree();
        }
        public void SetStdMarkPos(ref System.Drawing.Point[] res, int w = -1, int h = -1)
        {
            //  CropGap 을 적용한다.
            //mFAL.mMarkPosOnPanel = new System.Drawing.Point[5];
            //mFAL.mMarkConvOnPanel = new long[5];

            double NSgap = (4300 / 18.3333);// default mark gap
            if (mFAL.mFidMarkSide[0] != null)
            {
                NSgap = (mFAL.mFidMarkSide[0].fidInfo.X + mFAL.mFidMarkSide[0].fidInfo.X) * 1000 / 18.3333;
            }
            res[0].X = (int)(w / 2.0 + NSgap / 2.0);
            res[0].Y = 95;
            res[1].X = (int)(w / 2.0 - NSgap / 2.0);
            res[1].Y = 95;
            res[2].X = 390;
            res[2].Y = 285;
            res[3].X = 520 + 130;
            res[3].Y = 190 + (h - 190) / 2;
            res[4].X = 130;
            res[4].Y = 190 + (h - 190) / 2;

            int cx = nSizeX / 2;
            int cy = nSizeY / 2;
            if (w > 0 && h > 0)
            {
                cx = w / 2;
                cy = h / 2;
            }
            for (int i = 0; i < 5; i++)
            {
                //res[i].X = cx + p[i].X;
                //res[i].Y = cy + p[i].Y;
                //switch (i)
                //{
                //    case 0:
                //    case 1:
                //        res[i].Y -= CropABgap / 2;// - 4; 
                //        break;
                //    case 2:
                //        res[i].Y += CropABgap / 2;// - 26; 
                //        break;
                //    case 3:
                //        res[i].X += (520 - CropCgap) / 2;
                //        //res[i].Y += 26;
                //        break;
                //    case 4:
                //        res[i].X -= (520 - CropCgap) / 2;
                //        //res[i].Y += 26;
                //        break;
                //}
                mFAL.mMarkPosOnPanel[i].X = res[i].X;
                mFAL.mMarkPosOnPanel[i].Y = res[i].Y;
            }
        }
        public void DrawDC_Circle(Brush color, int radius)  // DrawCircle khkim_170920
        {
            DrawSetDCalloc();

            if (gr != null)
            {
                Pen pen = new Pen(color, 1);

                gr.DrawEllipse(pen, SizeX / 2 - radius / 2, SizeY / 2 - radius / 2, radius, radius);   //  x 중심, y 중심, 반경, 반경
            }
            DrawSetDCfree();
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void DrawDCCircle(System.Drawing.Point p1, int radius, Brush color)
        {
            DrawSetDCalloc();

            if (gr != null)
            {
                Pen pen = new Pen(color, 1);
                gr.DrawEllipse(pen, p1.X, p1.Y, radius, radius);
            }

            DrawSetDCfree();
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void DrawDCLine(System.Drawing.Point p1, System.Drawing.Point p2, Brush color)
        {
            DrawSetDCalloc();

            if (gr != null)
            {
                Pen pen = new Pen(color, 1);
                gr.DrawLine(pen, p1.X, p1.Y, p2.X, p2.Y);
            }

            DrawSetDCfree();
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void DrawDCBox(System.Drawing.Point leftTop, System.Drawing.Point rightBottom, Brush color)
        {

            int lenX = rightBottom.X - leftTop.X;
            int lenY = rightBottom.Y - leftTop.Y;

            if (rightBottom.X > nSizeX - 1) return;
            if (rightBottom.Y > nSizeY - 1) return;
            if (leftTop.X < 0) return;
            if (leftTop.Y < 0) return;

            DrawSetDCalloc();

            try
            {
                if (gr != null)
                {
                    Pen pen = new Pen(color, 1);
                    gr.DrawLine(pen, leftTop.X, leftTop.Y, leftTop.X + lenX, leftTop.Y);           //  ----------
                    gr.DrawLine(pen, leftTop.X + lenX, leftTop.Y, leftTop.X + lenX, rightBottom.Y);           //            |
                    gr.DrawLine(pen, leftTop.X, rightBottom.Y, leftTop.X + lenX, rightBottom.Y);           //  ----------
                    gr.DrawLine(pen, leftTop.X, leftTop.Y, leftTop.X, leftTop.Y + lenY);           //  |
                }
            }catch(Exception e)
            {
                MessageBox.Show(e.ToString() + "\r\n" + leftTop.X.ToString() + " " + leftTop.Y.ToString() + " " + rightBottom.X.ToString() + " " + rightBottom.Y.ToString());
            }

            DrawSetDCfree();
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void DrawDCText(int xPos, int yPos, string Text, Brush color)
        {
            DrawSetDCalloc();

            if (gr != null)
            {
                System.Drawing.Point pt = new System.Drawing.Point(xPos, yPos);
                gr.DrawString(Text, fontData, color, pt);
            }

            DrawSetDCfree();
        }

        //------------------------------------------------------------------------------------------------------------------------------------------------
        //----------------------------------------   Basic  Function   -----------------------------------------------------------------------------------
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void LiveA()
        {
            if (IsLiveA == true)
                HaltA();

            bLiveA = true;

            MIL.MdigGrabContinuous(milDigitizer, milImageDisp);
        }

        #region Crop Img

        // camID
        private string CamID = "";
        // 이미지 사이즈
        private readonly Size srcSize = new Size(1800, 342);
        private readonly Size resultSize = new Size(Global.mMergeImgWidth, Global.mMergeImgHeight);
        private readonly Size resultSizeWide = new Size(Global.mMergeImgWidth+40, Global.mMergeImgHeight);
        // 이미지 3부분으로 구분 Rect
        //private readonly Rect[] mSplitRect = new Rect[3];
        // Crop Rect
        public static Rect[] mSrcCropRect = new Rect[4];
        private static readonly Rect[] resultRoiRect = new Rect[4];
        private static readonly Rect[] resultRoiRectWide = new Rect[4];

        public int CropABgap = 0;
        public int CropCgap
        {
            get
            {
                if (mSrcCropRect[3] != null && mSrcCropRect[2] != null)
                    return mSrcCropRect[3].X - mSrcCropRect[2].X;
                else return 0;
            }
        }
        public void InitCrop(bool initSrcRoiPos)
        {
            int center = srcSize.Width / 2 + 90;
            int spliteSize = 540;

            // src 3파트로 구분
            //mSplitRect[0] = new Rect((int)(900 - 1.5 * spliteSize), 0, spliteSize, srcSize.Height);
            //mSplitRect[1] = new Rect((int)(900 - 0.5 * spliteSize), 0, spliteSize, srcSize.Height);
            //mSplitRect[2] = new Rect((int)(900 + 0.5 * spliteSize), 0, spliteSize, srcSize.Height);

            Size[] roiSize = new Size[]
            {
                    //new Size(540, 190), // A   
                    //new Size(250, 190), // B   
                    //new Size(250, 250), // C   
                    //new Size(250, 250)  // D   
                    new Size(550, 190), // Side
                    new Size(260, 190), // Side East
                    new Size(260, 270), // Top Left
                    new Size(260, 270)  // Top Right
            };

            // srcImg ROI 설정
            if (initSrcRoiPos)
            {
                Point[] srcRoiPos = new Point[4];

                // Src이미지에서 ABCD 위치
                //srcRoiPos[0] = new Point(center - roiSize[0].Width * 0.5, 0); // B // side
                //srcRoiPos[1] = new Point(center - spliteSize * 1.5 + (spliteSize - roiSize[1].Width) * 0.5,
                //                             srcSize.Height - roiSize[1].Height); // A // side 
                //srcRoiPos[2] = new Point(center + spliteSize - 40 - roiSize[2].Width, 0);   // C   // top           // C AND D간격 80
                //srcRoiPos[3] = new Point(center + spliteSize + 40, 0);   // D   // top
                srcRoiPos[0] = new Point(srcSize.Width / 3, 0); // Side
                srcRoiPos[1] = new Point(0,srcSize.Height - roiSize[1].Height - 10); // Side East
                srcRoiPos[2] = new Point((srcSize.Width / 3) * 2, 0);   // Top Left
                srcRoiPos[3] = new Point(srcSize.Width - roiSize[3].Width, 0); // Top Right
                
                for (int i = 0; i < 4; i++)
                {
                    mSrcCropRect[i] = new Rect(srcRoiPos[i].X, srcRoiPos[i].Y, roiSize[i].Width, roiSize[i].Height);
                }

            };

            // cropImg ROI 설정
            Point[] resultRoiPos = new Point[4];

            // Crop이미지에서 ABCD 위치
            resultRoiPos[0] = new Point((resultSize.Width - roiSize[0].Width) * 0.5, 0);    // Side
            resultRoiPos[1] = new Point(roiSize[2].Width, roiSize[0].Height);       //Side East
            resultRoiPos[2] = new Point(0, roiSize[0].Height);          //Top Left
            resultRoiPos[3] = new Point(resultRoiPos[1].X + roiSize[1].Width, roiSize[0].Height);   //Top Right

            for (int i = 0; i < 4; i++)
            {
                resultRoiRect[i] = new Rect(resultRoiPos[i].X, resultRoiPos[i].Y, roiSize[i].Width, roiSize[i].Height);
                resultRoiRectWide[i] = new Rect(resultRoiPos[i].X, resultRoiPos[i].Y, roiSize[i].Width, roiSize[i].Height);
                if ( i==3 )
                    resultRoiRectWide[i] = new Rect(resultRoiPos[i].X, resultRoiPos[i].Y, roiSize[i].Width + 40, roiSize[i].Height);
            }

            SaveCropPosToXml();
        }

        public bool mbDrawReference = false;
        public Mat GrabLoadCropImg(int index, bool bDrawReference)
        {
            MIL.MdigGrab(milDigitizer, milCommonImageGrab[index % MAX_TRGGRAB_COUNT]);
            MIL.MdigGrabWait(milDigitizer, MIL.M_GRAB_FRAME_END);
            //MIL.MbufGet2d(milCommonImageGrab[index % MAX_TRGGRAB_COUNT], 0, 0, nSizeX, nSizeY, staticImgBuf[index]);   //  AddImageToQueue/MbufToCropMat 에서 다시 읽으므로 불필요 (staticImgBuf 제거)
            MIL.MbufCopy(milCommonImageGrab[index % MAX_TRGGRAB_COUNT], milImageDisp);
            Mat cropImg = MbufToCropMat(index);

            //Cv2.ImWrite("D:\\CVImage.bmp", src);

            if (bDrawReference)
            {
                Mat lOverlayedImg = new Mat();
                Cv2.CvtColor(cropImg, lOverlayedImg, ColorConversionCodes.GRAY2RGB);

                for (int i = 0; i < 5; i++)
                {
                    int x = (int)mFAL.mMarkPosOnPanel[i].X;
                    int y = (int)mFAL.mMarkPosOnPanel[i].Y;
                    Cv2.Line(lOverlayedImg, x - 10, y, x + 10, y, Scalar.OrangeRed, 1, LineTypes.Link4);
                    Cv2.Line(lOverlayedImg, x, y - 10, x, y + 10, Scalar.OrangeRed, 1, LineTypes.Link4);
                }
                //return BitmapConverter.ToBitmap(lOverlayedImg);
                return lOverlayedImg;
            }
            else
                //return BitmapConverter.ToBitmap(cropImg);
                return cropImg;
        }
        public Mat LoadCropImgFromLive(int index, bool bDrawReference)
        {
            byte[] buf = new byte[nSizeX * nSizeY];
            MIL.MbufGet2d(milImageDisp, 0, 0, nSizeX, nSizeY, buf);
            Mat src = new Mat(nSizeY, nSizeX, MatType.CV_8UC1, buf);
            Mat cropImg = CropImage(src);

            if (bDrawReference)
            {
                Mat lOverlayedImg = new Mat();
                Cv2.CvtColor(cropImg, lOverlayedImg, ColorConversionCodes.GRAY2RGB);

                for (int i = 0; i < 5; i++)
                {
                    int x = (int)mFAL.mMarkPosOnPanel[i].X;
                    int y = (int)mFAL.mMarkPosOnPanel[i].Y;
                    Cv2.Line(lOverlayedImg, x - 10, y, x + 10, y, Scalar.OrangeRed, 1, LineTypes.Link4);
                    Cv2.Line(lOverlayedImg, x, y - 10, x, y + 10, Scalar.OrangeRed, 1, LineTypes.Link4);
                }
                return lOverlayedImg;
            }
            else
                return cropImg;
        }
        public Mat LoadCropImgWide(int index)
        {
            byte[] buf = new byte[nSizeX * nSizeY];
            MIL.MbufGet2d(milCommonImageGrab[index % MAX_TRGGRAB_COUNT], 0, 0, nSizeX, nSizeY, buf);

            Mat src = new Mat(nSizeY, nSizeX, MatType.CV_8UC1, buf);
            Mat cropImg = CropImageWide(src);

            if (mbDrawReference)
            {
                Mat lOverlayedImg = new Mat();
                Cv2.CvtColor(cropImg, lOverlayedImg, ColorConversionCodes.GRAY2RGB);

                for (int i = 0; i < 5; i++)
                {
                    int x = (int)mFAL.mMarkPosOnPanel[i].X;
                    int y = (int)mFAL.mMarkPosOnPanel[i].Y;
                    Cv2.Line(lOverlayedImg, x - 10, y, x + 10, y, Scalar.OrangeRed, 1, LineTypes.Link4);
                    Cv2.Line(lOverlayedImg, x, y - 10, x, y + 10, Scalar.OrangeRed, 1, LineTypes.Link4);
                }
                //return BitmapConverter.ToBitmap(lOverlayedImg);
                return lOverlayedImg;
            }
            else
                //return BitmapConverter.ToBitmap(cropImg);
                return cropImg;
        }
        public Mat MbufToCropMat(int index)
        {
            mFAL.mSourceImg[0] = new Mat(resultSize, MatType.CV_8UC1, new Scalar(0));

            CropImage(index, 0);
            return mFAL.mSourceImg[0];

            //byte[] buf = new byte[nSizeX * nSizeY];
            //MIL.MbufGet2d(milCommonImageGrab[index], 0, 0, nSizeX, nSizeY, buf);

            //Mat src = new Mat(nSizeY, nSizeX, MatType.CV_8UC1, buf);
            //Mat cropImg = CropImage(src);

            //return cropImg;
        }

        //public Mat LoadCropMat(int index)
        //{           
        //    byte[] buf = new byte[nSizeX * nSizeY];
        //    MIL.MbufGet2d(milCommonImageGrab[index], 0, 0, nSizeX, nSizeY, buf);

        //    Mat src = new Mat(nSizeY, nSizeX, MatType.CV_8UC1, buf);
        //    Mat cropImg = CropImage(src);

        //    return cropImg;
        //}
        public void DrawAllRectangles()
        {
            DrawClear();
            //DrawRectangles(Brushes.DimGray, mSplitRect);
            DrawRectangles(Brushes.Lime, mSrcCropRect);
        }
        private void DrawRectangles(Brush color, Rect[] rects)
        {
            DrawSetDCalloc();

            if (gr != null)
            {
                Pen pen = new Pen(color, 2);
                Rectangle[] rectangles = new Rectangle [rects.Length];

                for (int i = 0; i < rects.Length; i++)
                {
                    rectangles[i] = new Rectangle(rects[i].X, rects[i].Y, rects[i].Width, rects[i].Height);
                }
                gr.DrawRectangles(pen, rectangles);
            }
            DrawSetDCfree();
        }

        public Mat CropImageWide(Mat src)
        {
            Mat result = new Mat(resultSizeWide, MatType.CV_8UC1, new Scalar(0));

            Rect[] lSrcCropRectWide = new Rect[4];
            lSrcCropRectWide[0] = new Rect(mSrcCropRect[0].X, mSrcCropRect[0].Y, mSrcCropRect[0].Width, mSrcCropRect[0].Height);
            lSrcCropRectWide[1] = new Rect(mSrcCropRect[1].X, mSrcCropRect[1].Y, mSrcCropRect[1].Width, mSrcCropRect[1].Height);
            lSrcCropRectWide[2] = new Rect(mSrcCropRect[2].X, mSrcCropRect[2].Y, mSrcCropRect[2].Width, mSrcCropRect[2].Height);
            lSrcCropRectWide[3] = new Rect(mSrcCropRect[3].X, mSrcCropRect[3].Y, mSrcCropRect[3].Width + 40, mSrcCropRect[3].Height);

            for (int i = 0; i < 4; i++)
            {
                using (Mat srcRoi = src.SubMat(lSrcCropRectWide[i]))
                using (Mat resultRoi = result.SubMat(resultRoiRectWide[i]))
                {
                    srcRoi.CopyTo(resultRoi);
                }
            }
            return result;
        }

        public Mat CropImage(Mat src)
        {
            Mat result = new Mat(resultSize, MatType.CV_8UC1, new Scalar(0));

            for (int i = 0; i < 4; i++)
            {
                using (Mat srcRoi = src.SubMat(mSrcCropRect[i]))
                using (Mat resultRoi = result.SubMat(resultRoiRect[i]))
                {
                    srcRoi.CopyTo(resultRoi);
                }
            }
            return result;
        }

        static Rect SourceImg2Up = new Rect(0, 0, 550, 210);
        static Rect SourceImg2Lo = new Rect(145, 210, 260, 210);

        private void CropImage(int index, int nbuf)
        {
            byte[] buf = new byte[nSizeX * nSizeY];
            MIL.MbufGet2d(milCommonImageGrab[index % MAX_TRGGRAB_COUNT], 0, 0, nSizeX, nSizeY, buf);

            Mat src = new Mat(nSizeY, nSizeX, MatType.CV_8UC1, buf);    //  buf 로 Mat 생성

            ////////////////////////////////////////////////////////////////////////////////
            ////////////////////////////////////////////////////////////////////////////////
            //   확인 후 재시도 -> 단지 시간낭비일뿐
            //double meanGray = Cv2.Mean(src).Val0;
            //if (meanGray < 1)
            //{
            //    MIL.MbufGet2d(milCommonImageGrab[index % MAX_TRGGRAB_COUNT], 0, 0, nSizeX, nSizeY, buf);
            //    meanGray = Cv2.Mean(src).Val0;
            //    if (meanGray < 0)  //  2차 시동
            //        MIL.MbufGet2d(milCommonImageGrab[index % MAX_TRGGRAB_COUNT], 0, 0, nSizeX, nSizeY, buf);
            //}

            //  PseudoOMM 은 R_T 기준을 사용하므로 프레임별 OMM 영역 복사 안함
            mFAL.mSourceImg[nbuf].SetTo(new Scalar(0));
            mFAL.mSourceImg2[nbuf].SetTo(new Scalar(0));

            for (int i = 0; i < 4; i++)
            {
                //  i=0 : Side View
                //  i=1 : East View
                //  i=2 : Left ( S Mark ) in Top View
                //  i=3 : Right ( N mark ) in Top View
                using (Mat srcRoi = src.SubMat(mSrcCropRect[i]))
                using (Mat resultRoi = mFAL.mSourceImg[nbuf].SubMat(resultRoiRect[i]))
                {
                    srcRoi.CopyTo(resultRoi);
                }
            }
            Rect eastUp = mSrcCropRect[0];  //  mSrcCropRect[0] : Crop in Side View (Center)
            int SideToEastX = mSrcCropRect[0].X + mSrcCropRect[0].Width / 2 - (mSrcCropRect[1].X + mSrcCropRect[1].Width / 2);
            mFAL.mSideToEastX = SideToEastX;
            eastUp.X -= SideToEastX;
            eastUp.Y -= 10;
            eastUp.Height += 20;

            Rect sideLo = mSrcCropRect[1];
            sideLo.X += SideToEastX;
            sideLo.Y -= 8;
            sideLo.Height += 20;
            if (sideLo.Bottom > 342)
            {
                int delta = sideLo.Bottom - 342;
                sideLo.Y -= delta;
            }

            using (Mat srcRoi2 = src.SubMat(eastUp))
            using (Mat resultRoi2 = mFAL.mSourceImg2[nbuf].SubMat(SourceImg2Up))
                srcRoi2.CopyTo(resultRoi2);

            using (Mat srcRoi3 = src.SubMat(sideLo))
            using (Mat resultRoi3 = mFAL.mSourceImg2[nbuf].SubMat(SourceImg2Lo))
                srcRoi3.CopyTo(resultRoi3);

        }

        private static void StaticCropImage(byte[] raw, int nbuf)
        {
            using (Mat src = new Mat(nSizeY, nSizeX, MatType.CV_8UC1, raw))    //  buf 로 Mat 생성 ( using : 버퍼 고정(pin) 즉시 해제 )
                StaticCropImageCore(src, nbuf);
        }
        private static void StaticCropImageCore(Mat src, int nbuf)
        {
            //  PseudoOMM 은 R_T 기준을 사용하므로 프레임별 OMM 영역 복사 안함
            //mFAL.mSourceImg[nbuf].SetTo(new Scalar(0));
            //mFAL.mSourceImg2[nbuf].SetTo(new Scalar(0));

            for (int i = 0; i < 4; i++)
            {
                //  i=0 : Side View
                //  i=1 : East View
                //  i=2 : Left ( S Mark ) in Top View
                //  i=3 : Right ( N mark ) in Top View
                using (Mat srcRoi = src.SubMat(mSrcCropRect[i]))

                using (Mat resultRoi = mFAL.mSourceImg[nbuf].SubMat(resultRoiRect[i]))
                {
                    srcRoi.CopyTo(resultRoi);
                }
            }
            Rect eastUp = mSrcCropRect[0];  //  mSrcCropRect[0] : Crop in Side View (Center)
            int SideToEastX = mSrcCropRect[0].X + mSrcCropRect[0].Width / 2 - (mSrcCropRect[1].X + mSrcCropRect[1].Width / 2);
            mFAL.mSideToEastX = SideToEastX;
            eastUp.X -= SideToEastX;
            eastUp.Y -= 10;
            eastUp.Height += 20;

            Rect sideLo = mSrcCropRect[1];
            sideLo.X += SideToEastX;
            sideLo.Y -= 8;
            sideLo.Height += 20;
            if (sideLo.Bottom > 342)
            {
                int delta = sideLo.Bottom - 342;
                sideLo.Y -= delta;
            }

            using (Mat srcRoi2 = src.SubMat(eastUp))
            using (Mat resultRoi2 = mFAL.mSourceImg2[nbuf].SubMat(SourceImg2Up))
                srcRoi2.CopyTo(resultRoi2);

            using (Mat srcRoi3 = src.SubMat(sideLo))
            using (Mat resultRoi3 = mFAL.mSourceImg2[nbuf].SubMat(SourceImg2Lo))
                srcRoi3.CopyTo(resultRoi3);

        }
        //public Mat CropImageWide(Mat src)
        //{
        //    Mat result = new Mat(resultSizeWide, MatType.CV_8UC1, new Scalar(0));

        //    Rect[] lSrcCropRectWide = new Rect[4];
        //    lSrcCropRectWide[0] = new Rect(mSrcCropRect[0].X, mSrcCropRect[0].Y, mSrcCropRect[0].Width, mSrcCropRect[0].Height);
        //    lSrcCropRectWide[1] = new Rect(mSrcCropRect[1].X, mSrcCropRect[1].Y, mSrcCropRect[1].Width, mSrcCropRect[1].Height);
        //    lSrcCropRectWide[2] = new Rect(mSrcCropRect[2].X, mSrcCropRect[2].Y, mSrcCropRect[2].Width, mSrcCropRect[2].Height);
        //    lSrcCropRectWide[3] = new Rect(mSrcCropRect[3].X, mSrcCropRect[3].Y, mSrcCropRect[3].Width+40, mSrcCropRect[3].Height);

        //    for (int i = 0; i < 4; i++)
        //    {
        //        using (Mat srcRoi = src.SubMat(lSrcCropRectWide[i]))
        //        using (Mat resultRoi = result.SubMat(resultRoiRectWide[i]))
        //        {
        //            srcRoi.CopyTo(resultRoi);
        //        }
        //    }
        //    return result;
        //}

        // Rect 좌표 이미지 벗어나지않게 
        private void EnsureValidRect(int i)
        {
            if (mSrcCropRect[i].X + mSrcCropRect[i].Width > srcSize.Width) mSrcCropRect[i].X = srcSize.Width - mSrcCropRect[i].Width;
            else if (mSrcCropRect[i].X < 0) mSrcCropRect[i].X = 0;

            if (mSrcCropRect[i].Y + mSrcCropRect[i].Height > srcSize.Height) mSrcCropRect[i].Y = srcSize.Height - mSrcCropRect[i].Height;
            else if (mSrcCropRect[i].Y < 0) mSrcCropRect[i].Y = 0;
        }
        // Crop Rect Move
        public void UpPos(int posIdx, int step)
        {
            mSrcCropRect[posIdx].Y -= step;
            EnsureValidRect(posIdx);

            if (posIdx == 2)
            {
                mSrcCropRect[3].Y -= step;
                EnsureValidRect(3);
            }

            SaveCropPosToXml();
            //LoadCropImg(0);
            DrawAllRectangles();
        }
        public void DownPos(int posIdx, int step)
        {
            mSrcCropRect[posIdx].Y += step;
            EnsureValidRect(posIdx);

            if (posIdx == 2)
            {
                mSrcCropRect[3].Y += step;
                EnsureValidRect(3);
            }

            SaveCropPosToXml();
            //LoadCropImg(0);
            DrawAllRectangles();

        }
        public void RightPos(int posIdx, int step)
        {
            mSrcCropRect[posIdx].X += step;
            EnsureValidRect(posIdx);

            if (posIdx == 2)
            {
                mSrcCropRect[3].X += step;
                EnsureValidRect(3);
            }

            SaveCropPosToXml();
            //LoadCropImg(0);
            DrawAllRectangles();

        }
        public void LeftPos(int posIdx, int step)
        {
            mSrcCropRect[posIdx].X -= step;
            EnsureValidRect(posIdx);

            if (posIdx == 2)
            {
                mSrcCropRect[3].X -= step;
                EnsureValidRect(3);
            }

            SaveCropPosToXml();
            //LoadCropImg(0);
            DrawAllRectangles();

        }
        public void AdjustDistancePos(int newDistance)
        {
            int step = newDistance - CropCgap;
            var half = step * 0.5;
            int dxC;
            int dxD;

            if (half > 0)
            {
                dxC = (int)Math.Floor(half);
                dxD = (int)Math.Ceiling(half);
            }
            else
            {
                dxC = (int)Math.Ceiling(half);
                dxD = (int)Math.Floor(half);
            }
            
            mSrcCropRect[2].X -= dxC;
            mSrcCropRect[3].X += dxD;

            // 결과 위치가 이미지를 넘어갈 때 거리 다시 처리
            if (mSrcCropRect[2].X > srcSize.Width - mSrcCropRect[2].Width)
            {
                mSrcCropRect[2].X = srcSize.Width - mSrcCropRect[2].Width;
                mSrcCropRect[3].X = srcSize.Width - newDistance - mSrcCropRect[3].Width;
            }
            else if (mSrcCropRect[2].X < 0)
            {
                mSrcCropRect[2].X = 0;
                mSrcCropRect[3].X = newDistance;
            }
            else if (mSrcCropRect[3].X > srcSize.Width - mSrcCropRect[3].Width)
            {
                mSrcCropRect[3].X = srcSize.Width - mSrcCropRect[3].Width;
                mSrcCropRect[2].X = srcSize.Width - newDistance - mSrcCropRect[2].Width;
            }
            else if (mSrcCropRect[3].X < 0)
            {
                mSrcCropRect[3].X = 0;
                mSrcCropRect[2].X = newDistance;
            }

            if (mSrcCropRect[2].X < 0 && mSrcCropRect[3].X > srcSize.Width - mSrcCropRect[3].Width
                || mSrcCropRect[3].X < 0 && mSrcCropRect[2].X > srcSize.Width - mSrcCropRect[2].Width)
            {
                EnsureValidRect(2);
                EnsureValidRect(3);
            }
            SaveCropPosToXml();
            //LoadCropImg(0);
            DrawAllRectangles();
        }
        public void NarrowPos(int step)
        {
            AdjustDistancePos(CropCgap - step);
        }
        public void WidenPos(int step)
        {
            AdjustDistancePos(CropCgap + step);
            //mSrcCropRect[2].X -= step;
            //mSrcCropRect[3].X += step;
            //EnsureValidRect(2);
            //EnsureValidRect(3);
            //SaveCropPosToXml();
            //LoadCropImg(0);
            //DrawAllRectangles();
        }


        public void SaveCropPosToXml()
        {
            //  CropCgap 은 박스간 좌우 간격
            //  CropABgap 은 박스간 상하 간격
            CropABgap = mSrcCropRect[1].Top - mSrcCropRect[0].Top;  //  [1] : Left,     [0] : center,   [2] : Right
            mFAL.SetCropGaps(CropABgap, CropCgap);
            string filePath = "C:\\CSHTest\\DoNotTouch\\";
            if (!Directory.Exists(filePath))
            {
                Directory.CreateDirectory(filePath);
            }
            string fileName = $"CropPos{CamID}.xml";
            XmlSerializer serializer = new XmlSerializer(typeof(Rect[]));
            using (StreamWriter writer = new StreamWriter(filePath + fileName))
            {
                serializer.Serialize(writer, mSrcCropRect);
            }
        }

        public bool LoadCropPosFromXml(string camID)
        {
            CamID = camID;
            string filePath = $"C:\\CSHTest\\DoNotTouch\\CropPos{CamID}.xml";
            try
            {
                XmlSerializer serializer = new XmlSerializer(typeof(Rect[]));
                using (StreamReader reader = new StreamReader(filePath))
                {
                    mSrcCropRect = (Rect[])serializer.Deserialize(reader);
                    int rightMost = 0;
                    for (int i = 0; i < mSrcCropRect.Length; i++)
                    {
                        if (rightMost < mSrcCropRect[i].Right)
                            rightMost = mSrcCropRect[i].Right;
                    }
                    if (rightMost >= M_HROI)
                    {
                        int toLeftby = rightMost - M_HROI;
                        for (int i = 0; i < mSrcCropRect.Length; i++)
                            mSrcCropRect[i].Left -= toLeftby;
                    }
                }
                CropABgap = mSrcCropRect[1].Top - mSrcCropRect[0].Bottom;
                mSrcCropRect[2].Height = 270;
                mSrcCropRect[3].Height = 270;
                mFAL.SetCropGaps(CropABgap, CropCgap);
                return true;
            }
            catch { return false; }
        }

        #endregion

        public void CopyFromLive(int i=1)
        {
            MIL.MbufCopy(milImageDisp, milCommonImageGrab[i % MAX_TRGGRAB_COUNT]);
            MIL.MimResize(milCommonImageGrab[i % MAX_TRGGRAB_COUNT], milCommonImageResize[i % MAX_TRGGRAB_COUNT], mModelScale, mModelScale, MIL.M_DEFAULT);
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void DispCommonImage(int i=0)
        {
            MIL.MbufCopy(milCommonImageGrab[i % MAX_TRGGRAB_COUNT], milImageDisp);
            //MIL.MbufGet2d(milCommonImageGrab[i % MAX_TRGGRAB_COUNT], 0, 0, nSizeX, nSizeY, staticImgBuf[i]);   //  AddImageToQueue/MbufToCropMat 에서 다시 읽으므로 불필요 (staticImgBuf 제거)
            AddImageToQueue(i);
        }

        public void SaveGrabbedImage(int index, string FullbmpName)
        {
            MbufToCropMat(index);

            int width = mFAL.mSourceImg[0].Width + mFAL.mSourceImg2[0].Width;
            int height = mFAL.mSourceImg[0].Height;

            // 검정색 배경으로 생성
            Mat ImgSum = new Mat(height, width, mFAL.mSourceImg[0].Type(), Scalar.Black);

            // A 복사
            Rect roiA = new Rect(0, 0, mFAL.mSourceImg[0].Width, mFAL.mSourceImg[0].Height);
            mFAL.mSourceImg[0].CopyTo(new Mat(ImgSum, roiA));

            // B 복사 (A 오른쪽)
            Rect roiB = new Rect(mFAL.mSourceImg[0].Width, 0, mFAL.mSourceImg2[0].Width, mFAL.mSourceImg2[0].Height);
            mFAL.mSourceImg2[0].CopyTo(new Mat(ImgSum, roiB));

            ImgSum.SaveImage(FullbmpName);

            ImgSum.Dispose();
            //byte[] data = null;
            //img.GetArray(out data);
            //StreamWriter wr = new StreamWriter("raw" + index.ToString() + ".csv");
            //for ( int i=0; i< data.Length; i++)
            //    wr.WriteLine(data[i].ToString());
            //wr.Close();

        }
        public void SaveSourceImage(int index, string filePath)
        {
            mFAL.mSourceImg[index].SaveImage(filePath);
        }

        public void SaveCompressedImage(int index, string FullbmpName)
        {
            try
            {
                MIL.MbufExport(FullbmpName, MIL.M_BMP, milCommonImageResize[index % MAX_TRGGRAB_COUNT]);
            }
            catch (Exception e)
            {
                MessageBox.Show(e.ToString());
            }
        }
        public void GrabA(int i=0)
        {
            if (IsLiveA == true)
            {
                HaltA();
                Thread.Sleep(1);
            }

            while (OnGrab)
            {
                Thread.Sleep(1);
            }
            OnGrab = true;

            //MIL.MbufClear(milImageDisp, 0);  //
            MIL.MdigGrab(milDigitizer, milCommonImageGrab[i % MAX_TRGGRAB_COUNT]);    //
            //MIL.MbufGet2d(milCommonImageGrab[i % MAX_TRGGRAB_COUNT], 0, 0, nSizeX, nSizeY, staticImgBuf[i]);   //  AddImageToQueue/MbufToCropMat 에서 다시 읽으므로 불필요 (staticImgBuf 제거)
            AddImageToQueue(i);

            OnGrab = false;
            //            MIL.MbufCopy(milXstepImageGrab[0], milImageDisp);
        }
        public void GrabB(int i = 0, bool autoTest = false)
        {
            if (IsLiveA == true)
            {
                HaltA();
                Thread.Sleep(1);
            }

            while (OnGrab)
            {
                Thread.Sleep(1);
            }
            OnGrab = true;

            MIL.MdigGrab(milDigitizer, milCommonImageGrab[i % MAX_TRGGRAB_COUNT]);    //
            MIL.MdigGrabWait(milDigitizer, MIL.M_GRAB_FRAME_END); //   카메라 없을 경우 에러남. 에러 처리 필요. 
            //MIL.MimResize(milCommonImageGrab[i], milCommonImageResize[i], mModelScale, mModelScale, MIL.M_DEFAULT);
            MIL.MbufCopy(milCommonImageGrab[i % MAX_TRGGRAB_COUNT], milImageDisp);
            //MIL.MbufGet2d(milCommonImageGrab[i % MAX_TRGGRAB_COUNT], 0, 0, nSizeX, nSizeY, staticImgBuf[i]);   //  AddImageToQueue/MbufToCropMat 에서 다시 읽으므로 불필요 (staticImgBuf 제거)
            AddImageToQueue(i);

            OnGrab = false;
            //            MIL.MbufCopy(milXstepImageGrab[0], milImageDisp);
        }
        public void GrabC(int i = 0)
        {
            if (IsLiveA == true)
            {
                HaltA();
                Thread.Sleep(1);
            }

            while (OnGrab)
            {
                Thread.Sleep(1);
            }
            OnGrab = true;

            //MIL.MbufClear(milImageDisp, 0);  //
            MIL.MdigGrab(milDigitizer, milCommonImageGrab[i % MAX_TRGGRAB_COUNT]);    //
            //MIL.MbufGet2d(milCommonImageGrab[i % MAX_TRGGRAB_COUNT], 0, 0, nSizeX, nSizeY, staticImgBuf[i]);   //  AddImageToQueue/MbufToCropMat 에서 다시 읽으므로 불필요 (staticImgBuf 제거)
            AddImageToQueue(i);

            OnGrab = false;
            //            MIL.MbufCopy(milXstepImageGrab[0], milImageDisp);
        }
        public void ResizeImgs( int ifrom, int iNum)
        {
            for ( int i=ifrom; i< ifrom+iNum; i++)
            {
                MIL.MbufCopy(milCommonImageGrab[i % MAX_TRGGRAB_COUNT], milImageDisp);
                MIL.MimResize(milCommonImageGrab[i % MAX_TRGGRAB_COUNT], milCommonImageResize[i % MAX_TRGGRAB_COUNT], mModelScale, mModelScale, MIL.M_DEFAULT);
            }
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void HaltA()
        {
            bLiveA = false;

            MIL.MdigHalt(milDigitizer);
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        // 0 = Infinite, 1~ Fixed Grab
        public void Grab_Process(int nNumber)
        {
            if (IsLive == true)
                Halt_Process();

            if (nNumber == 0)
                bLive = true;

            userHookData.milGrabIndex = 0;
            userHookData.milGrabNumber = nNumber;

            MIL.MdigProcess(milDigitizer, milImageGrab, MAX_DEFAULT_GRAB_COUNT, MIL.M_START, MIL.M_ASYNCHRONOUS, userHookFuncDelegate, GCHandle.ToIntPtr(userHookDataHandle));
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void Halt_Process()
        {
            bLive = false;
            MIL.MdigProcess(milDigitizer, milImageGrab, MAX_DEFAULT_GRAB_COUNT, MIL.M_STOP, MIL.M_DEFAULT, userHookFuncDelegate, GCHandle.ToIntPtr(userHookDataHandle));
            MIL.MdigControl(milDigitizer, MIL.M_GRAB_ABORT, MIL.M_DEFAULT);
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void GrabA_User(int index)
        {
            MIL.MdigGrab(milDigitizer, milCommonImageGrab[index % MAX_TRGGRAB_COUNT]);
            MIL.MdigGrabWait(milDigitizer, MIL.M_GRAB_FRAME_END);
            //MIL.MbufGet2d(milCommonImageGrab[index % MAX_TRGGRAB_COUNT], 0, 0, nSizeX, nSizeY, staticImgBuf[index]);   //  AddImageToQueue/MbufToCropMat 에서 다시 읽으므로 불필요 (staticImgBuf 제거)
            AddImageToQueue(index);
            SupremeTimer.QueryPerformanceCounter(ref GrabT1[index]);
        }
        public void GrabB_User(int index)
        {
            MIL.MdigGrab(milDigitizer, milCommonImageGrab[index % MAX_TRGGRAB_COUNT]);
            //MIL.MbufGet2d(milCommonImageGrab[index % MAX_TRGGRAB_COUNT], 0, 0, nSizeX, nSizeY, staticImgBuf[index]);   //  AddImageToQueue/MbufToCropMat 에서 다시 읽으므로 불필요 (staticImgBuf 제거)
            AddImageToQueue(index);
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void GrabA_UserWait()
        {
            MIL.MdigGrabWait(milDigitizer, MIL.M_GRAB_FRAME_END);
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        //------------------------------------------------------------------------------------------------------------------------------------------------c
        MIL_INT DigHookFunction(MIL_INT HookType, MIL_ID HookId, IntPtr HookDataPtr)
        {
            GCHandle HookDataHandle = GCHandle.FromIntPtr(HookDataPtr);
            HookDataObject UserHookDataPtr = HookDataHandle.Target as HookDataObject;

            MIL_ID ModifiedBufferId = MIL.M_NULL;

            MIL.MdigGetHookInfo(HookId, MIL.M_MODIFIED_BUFFER + MIL.M_BUFFER_ID, ref ModifiedBufferId);

            if (ModifiedBufferId != MIL.M_NULL)
            {
                // Fire Event
                MIL.MthrControl(UserHookDataPtr.milEvent, MIL.M_EVENT_SET, MIL.M_SIGNALED);
            }

            if (UserHookDataPtr.milGrabNumber > 0 && userHookData.milGrabIndex >= userHookData.milGrabNumber)
            {
                MIL.MdigProcess(milDigitizer, milImageGrab, MAX_DEFAULT_GRAB_COUNT, MIL.M_STOP, MIL.M_DEFAULT, userHookFuncDelegate, GCHandle.ToIntPtr(userHookDataHandle));
            }

            return 0;
        }

        //------------------------------------------------------------------------------------------------------------------------------------------------
        static uint MyThread__Live(IntPtr ThreadParameters)
        {
            GCHandle threadParamHandle = GCHandle.FromIntPtr(ThreadParameters);
            HookDataObject TPar = threadParamHandle.Target as HookDataObject;

            while (TPar.milExit == 0)
            {
                // Wait for the Event
                MIL.MthrWait(TPar.milEvent, MIL.M_EVENT_WAIT);

                if (TPar.milExit == 1)
                    return 1;

                if (TPar.milGrabNumber == 0)    // Live
                {
                    MIL.MbufCopy(TPar.milImageGrab[TPar.milGrabIndex % MAX_GRAB_COUNT], TPar.milImageDisp);
                    //MIL.MbufCopyClip(TPar.milImageGrab[TPar.milGrabIndex % MAX_GRAB_COUNT], TPar.milImageDisp, -512, 0);

                }
                else                            // Record
                {
                    //MessageBox.Show("Here I am");
                    //MIL.MbufCopy(TPar.milImageGrab[TPar.milGrabIndex % MAX_GRAB_COUNT], TPar.milImageData[TPar.milGrabIndex]);
                    //MIL.MbufCopyClip(TPar.milImageGrab[TPar.milGrabIndex % MAX_GRAB_COUNT], TPar.milImageData[TPar.milGrabIndex], -512, 0);

                }
                TPar.milGrabIndex++;
            }

            return 1;
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void ShowBalancingImage()
        {
            MIL.MbufGet2d(milCommonImageGrab[0], 0, 0, nSizeX, nSizeY, p_Value[0]);
            int edgeBin = p_Value[0][nSizeX / 4 - 1 + (nSizeY / 4) * 3 * nSizeX];
            for ( int x = 0; x< nSizeX;x++ )
            {
                for ( int y= nSizeY/2; y< nSizeY;y++ ) 
                {
                    if (p_Value[0][x + y * nSizeX] == edgeBin)
                        p_Value[0][x + y * nSizeX] = 255;
                }
            }
            MIL.MbufPut2d(milCommonImageGrab[0], 0, 0, nSizeX, nSizeY, p_Value[0]);
            MIL.MbufCopy(milCommonImageGrab[0], milImageDisp);
            string FullbmpName = "C:\\CSHTest\\Result\\RawData\\Image\\Balancing.bmp"; 

            MIL.MbufExport(FullbmpName, MIL.M_BMP, milCommonImageGrab[0]);
        }
        public void SaveImageBuf(string strFileName, int index = 1)
        {
            if (index>=0)
                MIL.MbufExport(strFileName, MIL.M_BMP, milCommonImageGrab[index % MAX_TRGGRAB_COUNT]);
            //MIL.MbufSave(strFileName, milCommonImageGrab[index]);
            else
                MIL.MbufExport(strFileName, MIL.M_BMP, milImageDisp);
            //MIL.MbufSave(strFileName, milImageDisp);

            //MIL_ID resMilID = MIL.M_NULL;

            //resMilID = MIL.MbufImport(strFileName, MIL.M_BMP, MIL.M_RESTORE, milSystem, ref milCommonImageGrab[0]);
            //MIL.MbufGet2d(milCommonImageGrab[0], 0, 0, nSizeX, nSizeY, p_Value[0]);

        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void BufCopy2Disp_TRG(int nIndex)
        {
            //MIL.MbufCopy(OISXImageData[nIndex], milImageDisp);
            MIL.MbufCopy(milCommonImageGrab[nIndex % MAX_TRGGRAB_COUNT], milImageDisp);
        }
        ////------------------------------------------------------------------------------------------------------------------------------------------------
        //public void BufCopy2Disp_ZMStep(int nIndex)
        //{
        //    //MIL.MbufCopy(ZoomstepImageData[nIndex], milImageDisp);
        //    //MIL.MbufCopy(ZoomstepImageData[nIndex], milCommonImageGrab[nIndex]);
        //}
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void BufCopy2Disp_XStep(int nIndex)
        {
            //MIL.MbufCopy(AFstepImageData[nIndex], milImageDisp);
            //MIL.MbufCopy(AFstepImageData[nIndex], milCommonImageGrab[nIndex]);
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void BufCopy2Disp_OISX(int nIndex)
        {
            MIL.MbufCopy(milCommonImageGrab[nIndex % MAX_TRGGRAB_COUNT], milImageDisp);
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        //------------------------------------------------------------------------------------------------------------------------------------------------
        //--------------------------------------------------         Pattern Matching Function         ---------------------------------------------------
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void ClearDisp()
        {
            MIL.MbufClear(milImageDisp, 64);  //  여기 정상
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        //------------------------------------------------------------------------------------------------------------------------------------------------
        //public void PrepareBlob()
        //{
        //    MIL.MbufInquire(milImageDisp, MIL.M_SIZE_X, ref mBlobSizeX);
        //    MIL.MbufInquire(milImageDisp, MIL.M_SIZE_Y, ref mBlobSizeY);
        //    MIL.MbufAlloc2d(milSystem, mBlobSizeX, mBlobSizeY, 1 + MIL.M_UNSIGNED, MIL.M_IMAGE + MIL.M_PROC, ref MilBinImage);
        //}
        //public void FinishBlob()
        //{
        //    MIL.MbufFree(MilBinImage);
        //}
        //public bool FindOpenArea(ref double[] sA, ref double[] cx, ref double[] cy, ref long Nfound, long thresh, int threshwidth)
        //{
        //    int k = 1;
        //    double numOverlap = 2 * threshwidth + 1;
        //    double[] _sA = new double[4];
        //    double[] _cx = new double[4];
        //    double[] _cy = new double[4];

        //    for (int j = 0; j < 6; j++)
        //    {
        //        _sA[0] = 0;
        //        _cx[0] = 0;
        //        _cy[0] = 0;
        //    }
        //    for (int stepThresh = -threshwidth; stepThresh <= threshwidth; stepThresh++)
        //    {
        //        // Binarize image.
        //        MIL.MimBinarize(milImageDisp, MilBinImage, MIL.M_FIXED + MIL.M_GREATER_OR_EQUAL, thresh + stepThresh, MIL.M_NULL);
        //        //MIL.MimBinarize(milImageDisp, MilBinImage, MIL.M_FIXED + MIL.M_GREATER_OR_EQUAL, 30, MIL.M_NULL);

        //        MIL.MblobCalculate(MilBinImage, MIL.M_NULL, MilBlobContext, MilBlobResult);
        //        // Exclude blobs whose area is too small.
        //        //MIL.MblobGetResult(MilBlobResult, MIL.M_DEFAULT, MIL.M_NUMBER + MIL.M_TYPE_MIL_INT, ref TotalBlobs);    //  원래 돌아가던 코드
        //        MIL.MblobGetNumber(MilBlobResult, ref TotalBlobs);    //   Old Function
        //        MIL.MblobSelect(MilBlobResult, MIL.M_EXCLUDE, MIL.M_AREA, MIL.M_LESS, MIN_BLOB_AREA, MIL.M_NULL);
        //        MIL.MblobSelect(MilBlobResult, MIL.M_EXCLUDE, MIL.M_AREA, MIL.M_GREATER, MAX_BLOB_AREA, MIL.M_NULL);

        //        // Get the total number of selected blobs.
        //        //MIL.MblobGetResult(MilBlobResult, MIL.M_DEFAULT, MIL.M_NUMBER + MIL.M_TYPE_MIL_INT, ref TotalBlobs);       //  원래 돌아가던 코드
        //        MIL.MblobGetNumber(MilBlobResult, ref TotalBlobs);    //   Old Function
        //        if (TotalBlobs < 1) break;

        //        mBlobCogX = new double[4];                                // X coordinate of center of gravity.
        //        mBlobCogY = new double[4];                                // Y coordinate of center of gravity.
        //                                                                  //mBlobRadius = new double[TotalBlobs];                                // Y coordinate of center of gravity.
        //                                                                  //MIL.MblobGetResult(MilBlobResult, MIL.M_DEFAULT, MIL.M_CENTER_OF_GRAVITY_X + MIL.M_BINARY, mBlobCogX);//  원래 돌아가던 코드
        //                                                                  //MIL.MblobGetResult(MilBlobResult, MIL.M_DEFAULT, MIL.M_CENTER_OF_GRAVITY_Y + MIL.M_BINARY, mBlobCogY);//  원래 돌아가던 코드
        //        MIL.MblobGetResult(MilBlobResult, MIL.M_CENTER_OF_GRAVITY_X + MIL.M_BINARY, mBlobCogX);// 
        //        MIL.MblobGetResult(MilBlobResult, MIL.M_CENTER_OF_GRAVITY_Y + MIL.M_BINARY, mBlobCogY);// 

        //        //MIL.MblobGetResult(MilBlobResult, MIL.M_CENTER_OF_GRAVITY_X, mBlobCogX);  //  Old Function
        //        //MIL.MblobGetResult(MilBlobResult, MIL.M_CENTER_OF_GRAVITY_Y, mBlobCogY);  //  Old Function
        //        //MIL.MblobGetResult(MilBlobResult, MIL.M_AREA, sArea);  //  Old Function
        //        //  thresh + stepThresh 값이 커질 수록 반복성이 떨어진다. 값이 큰 경우의 중심좌표에 있어서 비중을 낮춰야 한다. 
        //        Array.Sort(mBlobCogX, mBlobCogY);   //  X 가 작은 값부터 정리
        //        Array.Sort(mBlobCogX, mBlobCogX);   //  X 가 작은 값부터 정리

        //        for (int q = 0; q < 4; q++)
        //        {
        //            _sA[q] += 1;
        //            _cx[q] += mBlobCogX[q];
        //            _cy[q] += mBlobCogY[q];
        //        }
        //        //if (mBlobCogX[0] < mBlobCogX[1])
        //        //{
        //        //    _sA[0] += 1;
        //        //    _cx[0] += mBlobCogX[0];
        //        //    _cy[0] += mBlobCogY[0];

        //        //    _sA[1] += 1;
        //        //    _cx[1] += mBlobCogX[1];
        //        //    _cy[1] += mBlobCogY[1];
        //        //}
        //        //else
        //        //{
        //        //    _sA[0] += 1;
        //        //    _cx[0] += mBlobCogX[1];
        //        //    _cy[0] += mBlobCogY[1];

        //        //    _sA[1] += 1;
        //        //    _cx[1] += mBlobCogX[0];
        //        //    _cy[1] += mBlobCogY[0];
        //        //}
        //    }
        //    for (int bCnt = 0; bCnt < 4; bCnt++)
        //    {
        //        if (_sA[bCnt] == 0) continue;
        //        cx[bCnt] = _cx[bCnt] / _sA[bCnt];
        //        cy[bCnt] = _cy[bCnt] / _sA[bCnt];

        //        sA[bCnt] = _sA[bCnt] / _sA[bCnt];   //  mm^2 unit
        //    }
        //    Nfound = TotalBlobs;
        //    return true;
        //}
        //public bool FindOpenArea(int index, ref double[] sA, ref double[] cx, ref double[] cy, ref long Nfound, long thresh, int threshwidth)
        //{
        //    MIL.MbufCopy(milCommonImageGrab[index], milImageDisp);
        //    int k = 1;
        //    double numOverlap = 2 * threshwidth + 1;
        //    double[] _sA = new double[4];
        //    double[] _cx = new double[4];
        //    double[] _cy = new double[4];

        //    //StreamWriter wr = File.AppendText("Find.txt");
        //    //string wrLine = "";
        //    for (int stepThresh = -threshwidth; stepThresh <= threshwidth; stepThresh++)
        //    {
        //        // Binarize image.
        //        MIL.MimBinarize(milImageDisp, MilBinImage, MIL.M_FIXED + MIL.M_GREATER_OR_EQUAL, thresh + stepThresh, MIL.M_NULL);
        //        MIL.MblobCalculate(MilBinImage, MIL.M_NULL, MilBlobContext, MilBlobResult);
        //        // Exclude blobs whose area is too small.
        //        MIL.MblobSelect(MilBlobResult, MIL.M_EXCLUDE, MIL.M_AREA, MIL.M_LESS, MIN_BLOB_AREA, MIL.M_NULL);
        //        MIL.MblobSelect(MilBlobResult, MIL.M_EXCLUDE, MIL.M_AREA, MIL.M_GREATER, MAX_BLOB_AREA, MIL.M_NULL);

        //        // Get the total number of selected blobs.
        //        //MIL.MblobGetResult(MilBlobResult, MIL.M_DEFAULT, MIL.M_NUMBER + MIL.M_TYPE_MIL_INT, ref TotalBlobs);  //  원래 돌아가던 코드
        //        //MessageBox.Show("TotalBlobs = " + TotalBlobs.ToString());
        //        MIL.MblobGetNumber(MilBlobResult, ref TotalBlobs);    //   Old Function
        //        if (TotalBlobs < 1) break;

        //        mBlobCogX[0] = mBlobCogX[1] = mBlobCogX[2] = mBlobCogX[3] = 0;                                // X coordinate of center of gravity.
        //        mBlobCogY[0] = mBlobCogY[1] = mBlobCogY[2] = mBlobCogY[3] = 0;                                // Y coordinate of center of gravity.

        //        //MIL.MblobGetResult(MilBlobResult, MIL.M_DEFAULT, MIL.M_CENTER_OF_GRAVITY_X + MIL.M_BINARY, mBlobCogX);  //  원래 돌아가던 코드
        //        //MIL.MblobGetResult(MilBlobResult, MIL.M_DEFAULT, MIL.M_CENTER_OF_GRAVITY_Y + MIL.M_BINARY, mBlobCogY);  //  원래 돌아가던 코드
        //        MIL.MblobGetResult(MilBlobResult, MIL.M_CENTER_OF_GRAVITY_X + MIL.M_BINARY, mBlobCogX);
        //        MIL.MblobGetResult(MilBlobResult, MIL.M_CENTER_OF_GRAVITY_Y + MIL.M_BINARY, mBlobCogY);

        //        //MIL.MblobGetResult(MilBlobResult, MIL.M_CENTER_OF_GRAVITY_X, mBlobCogX);  //  Old Function
        //        //MIL.MblobGetResult(MilBlobResult, MIL.M_CENTER_OF_GRAVITY_Y, mBlobCogY);  //  Old Function
        //        //MIL.MblobGetResult(MilBlobResult, MIL.M_AREA, sArea);  //  Old Function
        //        Array.Sort(mBlobCogX, mBlobCogY);   //  X 가 작은 값부터 정리
        //        Array.Sort(mBlobCogX, mBlobCogX);   //  X 가 작은 값부터 정리

        //        for (int q = 0; q < 4; q++)
        //        {
        //            _sA[q] += 1;
        //            _cx[q] += mBlobCogX[q];
        //            _cy[q] += mBlobCogY[q];
        //        }
        //        //if (mBlobCogX[0] < mBlobCogX[1])
        //        //{
        //        //    _sA[0] += 1;
        //        //    _cx[0] += mBlobCogX[0];
        //        //    _cy[0] += mBlobCogY[0];

        //        //    _sA[1] += 1;
        //        //    _cx[1] += mBlobCogX[1];
        //        //    _cy[1] += mBlobCogY[1];
        //        //}
        //        //else
        //        //{
        //        //    _sA[0] += 1;
        //        //    _cx[0] += mBlobCogX[1];
        //        //    _cy[0] += mBlobCogY[1];

        //        //    _sA[1] += 1;
        //        //    _cx[1] += mBlobCogX[0];
        //        //    _cy[1] += mBlobCogY[0];
        //        //}
        //    }
        //    for (int bCnt = 0; bCnt < 4; bCnt++)
        //    {
        //        if (_sA[bCnt] == 0) continue;
        //        cx[bCnt] = _cx[bCnt] / _sA[bCnt];
        //        cy[bCnt] = _cy[bCnt] / _sA[bCnt];

        //        sA[bCnt] = _sA[bCnt] / _sA[bCnt];   //  mm^2 unit
        //    }
        //    Nfound = TotalBlobs;
        //    return true;
        //}
        public void GetRefBrightness(double[] cx, double[] cy, ref double[] lBin)
        {
        }
        
        //public bool GetAvgBin(int index, ref double lBin, int iBuf=0)
        //{
        //    MIL.MbufGet2d(milCommonImageGrab[index], 0, 0, nSizeX, nSizeY, p_Value[iBuf]);
        //    MIL.MimResize(milCommonImageGrab[index], milQuaterImg[iBuf], 1.0/ mModelScale, 1.0/ mModelScale, MIL.M_DEFAULT);   //  To Find quick & approximate, 840 x 160

        //    q_Value[iBuf] = new byte[ (nSizeX / mModelScale) * (nSizeY / mModelScale) ];    // 1/4 축소이미지

        //    MIL.MbufGet2d(milQuaterImg[iBuf], 0, 0, nSizeX / mModelScale, nSizeY / mModelScale, q_Value[iBuf]);

        //    int quaterWidth = nSizeX / mModelScale;
        //    double sum = 0;
        //    for (int j = 10; j < nSizeY / mModelScale - 10; j++)
        //        for (int i = 10; i < nSizeX / mModelScale - 10; i++)
        //        {
        //            sum += q_Value[iBuf][i + j * quaterWidth];
        //        }
        //    lBin = sum / ((nSizeY / mModelScale - 20) * (nSizeX / mModelScale - 20));
        //    return true;
        //}

        public void PrepareFineCOG()
        {
            ClearProfileViewerFrames();
            mFAL.Prepare6DMotion( nSizeX, nSizeY );
        }

        public double vSin40 = Math.Sin(40 / 180.0 * Math.PI);
        public void SetSideviewTheta( double rad)
        {
            vSin40 = Math.Sin(rad);
            if (mFAL == null)
                return;

            mFAL.SetSideviewTheta(rad);

        }

        public void FindScaleNOpticalRotation(int index, string fileName)
        {
            //  mAzimuthPts[index] 및 mFAL.mFidMarkSide, mFAL.mFidMarkTop 으로부터 Scale 및 Rotation 을 계산하고 파일로 저장한다.

            FAutoLearn.FZMath.Point2D[] pTopNorm = new FAutoLearn.FZMath.Point2D[2];
            FAutoLearn.FZMath.Point2D[] pSideNorm = new FAutoLearn.FZMath.Point2D[3];
            FAutoLearn.FZMath.Point2D[] pTop = new FAutoLearn.FZMath.Point2D[2];
            FAutoLearn.FZMath.Point2D[] pSide = new FAutoLearn.FZMath.Point2D[3];

            pTopNorm[0] = new FAutoLearn.FZMath.Point2D();   //  North on Top, real Value in mm
            pTopNorm[1] = new FAutoLearn.FZMath.Point2D();   //  South on Top, real Value in mm

            pSideNorm[0] = new FAutoLearn.FZMath.Point2D();  //  North on Side, measured in mm
            pSideNorm[1] = new FAutoLearn.FZMath.Point2D();  //  South on Side, measured in mm
            pSideNorm[2] = new FAutoLearn.FZMath.Point2D();  //  East on Side, measured in mm

            pTop[0] = new FAutoLearn.FZMath.Point2D();  //  North on Top, measured in pixel
            pTop[1] = new FAutoLearn.FZMath.Point2D();  //  South on Top, measured in pixel

            pSide[0] = new FAutoLearn.FZMath.Point2D(); //  North on Side, measured in pixel
            pSide[1] = new FAutoLearn.FZMath.Point2D(); //  South on Side, measured in pixel
            pSide[2] = new FAutoLearn.FZMath.Point2D(); //  East on Side, measured in pixel


            double pixSize = 0.0055 / Global.LensMag;


            foreach (FAutoLearn.FAutoLearn.sFiducialMark lmark in mFAL.mFidMarkSide)
            {
                if (lmark.Azimuth == 0 && mAzimuthPts[index][0].X > 0)
                {
                    //  North 1
                    pSideNorm[0].X = lmark.fidInfo.X;
                    pSideNorm[0].Y = lmark.fidInfo.Y * vSin40;
                    pSide[0].X = mAzimuthPts[index][0].X * pixSize;
                    pSide[0].Y = nSizeY - mAzimuthPts[index][0].Y * pixSize;
                }
                else if (lmark.Azimuth == 1 && mAzimuthPts[index][1].X > 0)
                {
                    //  North 2
                    pSideNorm[0].X = lmark.fidInfo.X / pixSize;
                    pSideNorm[0].Y = lmark.fidInfo.Y / pixSize * vSin40;
                    pSide[0].X = mAzimuthPts[index][1].X * pixSize;
                    pSide[0].Y = nSizeY - mAzimuthPts[index][1].Y * pixSize;
                }
                else if (lmark.Azimuth == 4 && mAzimuthPts[index][4].X > 0)
                {
                    //  South 1
                    pSideNorm[1].X = -lmark.fidInfo.X;
                    pSideNorm[1].Y = lmark.fidInfo.Y * vSin40;
                    pSide[1].X = mAzimuthPts[index][4].X * pixSize;
                    pSide[1].Y = nSizeY - mAzimuthPts[index][4].Y * pixSize;
                }
                else if (lmark.Azimuth == 5 && mAzimuthPts[index][5].X > 0)
                {
                    //  South 2
                    pSideNorm[1].X = -lmark.fidInfo.X;
                    pSideNorm[1].Y = lmark.fidInfo.Y * vSin40;
                    pSide[1].X = mAzimuthPts[index][5].X * pixSize;
                    pSide[1].Y = nSizeY - mAzimuthPts[index][5].Y * pixSize;
                }
                else if (lmark.Azimuth == 6 && mAzimuthPts[index][6].X > 0)
                {
                    //  East 1
                    pSideNorm[2].X = -lmark.fidInfo.X;
                    pSideNorm[2].Y = lmark.fidInfo.Y * vSin40;
                    pSide[2].X = mAzimuthPts[index][6].X * pixSize;
                    pSide[2].Y = nSizeY - mAzimuthPts[index][6].Y * pixSize;
                }
                else if (lmark.Azimuth == 7 && mAzimuthPts[index][7].X > 0)
                {
                    //  East 2
                    pSideNorm[3].X = -lmark.fidInfo.X;
                    pSideNorm[3].Y = lmark.fidInfo.Y * vSin40;
                    pSide[3].X = mAzimuthPts[index][7].X * pixSize;
                    pSide[3].Y = nSizeY - mAzimuthPts[index][7].Y * pixSize;
                }
            }

            foreach (FAutoLearn.FAutoLearn.sFiducialMark lmark in mFAL.mFidMarkTop)
            {
                if (lmark.Azimuth == 0 && mAzimuthPts[index][8].X > 0)
                {
                    //  North 1 from Top
                    pTopNorm[0].X = lmark.fidInfo.X;
                    pTopNorm[0].Y = lmark.fidInfo.Y;
                    pTop[0].X = mAzimuthPts[index][8].X * pixSize;
                    pTop[0].Y = nSizeY - mAzimuthPts[index][8].Y * pixSize;
                }
                else if (lmark.Azimuth == 1 && mAzimuthPts[index][9].X > 0)
                {
                    //  North 2 from Top
                    pTopNorm[0].X = lmark.fidInfo.X;
                    pTopNorm[0].Y = lmark.fidInfo.Y;
                    pTop[0].X = mAzimuthPts[index][9].X * pixSize;
                    pTop[0].Y = nSizeY - mAzimuthPts[index][9].Y * pixSize;
                }
                else if (lmark.Azimuth == 2 && mAzimuthPts[index][10].X > 0)
                {
                    //  South 1 from Top
                    pTopNorm[1].X = -lmark.fidInfo.X;
                    pTopNorm[1].Y = lmark.fidInfo.Y;
                    pTop[1].X = mAzimuthPts[index][10].X * pixSize;
                    pTop[1].Y = nSizeY - mAzimuthPts[index][10].Y * pixSize;
                }
                else if (lmark.Azimuth == 3 && mAzimuthPts[index][11].X > 0)
                {
                    //  South 2 from Top
                    pTopNorm[1].X = -lmark.fidInfo.X;
                    pTopNorm[1].Y = lmark.fidInfo.Y;
                    pTop[1].X = mAzimuthPts[index][11].X * pixSize;
                    pTop[1].Y = nSizeY - mAzimuthPts[index][11].Y * pixSize;
                }
            }
            double aT = 0;
            double aS = 0;
            mFAL.mFZM.TopNSideViewRotationAnlge(pTopNorm, pSideNorm, pTop, pSide, ref aT, ref aS);

            mFAL.mFZM.mOpticsAngleTop = -aT;
            mFAL.mFZM.mOpticsAngleSide = -aS;

            double normXLength = Math.Abs(pSideNorm[0].X - pSideNorm[1].X);
            double normYLength = Math.Abs((pSideNorm[0].Y + pSideNorm[1].Y) / 2 - pSideNorm[2].Y);
            double scaleTop = 1;
            double scaleSide = 1;
            mFAL.mFZM.CalcScaleTopNSide(pTop, pSide, normXLength, ref scaleTop, ref scaleSide);

            //mFAL.mFZM.mScaleTop = scaleTop;
            //mFAL.mFZM.mScaleSide = scaleSide;

            StreamWriter wr = new StreamWriter(fileName);
            wr.WriteLine(mFAL.mFZM.mOpticsAngleTop.ToString());
            wr.WriteLine(mFAL.mFZM.mOpticsAngleSide.ToString());
            wr.WriteLine(mFAL.mFZM.mScaleTop.ToString());
            wr.WriteLine(mFAL.mFZM.mScaleSide.ToString());
            wr.Close();
        }

        public void GetScaleNOpticalR(ref double sTop, ref double sSide, ref double rTop, ref double rSide)
        {
            if (mFAL == null)
                return;

            sTop = mFAL.mFZM.mScaleTop;
            sSide = mFAL.mFZM.mScaleSide;
            rTop = mFAL.mFZM.mOpticsAngleTop;
            rSide = mFAL.mFZM.mOpticsAngleSide;
        }

        public void LoadScaleNOpticalRotation(string fileName, ref double sTop, ref double sSide, ref double rTop, ref double rSide)
        {
            //  파일로부터 Scale 및 Rotation 을 읽어들여서 관련 내부변수를 초기화해준다.
            if (mFAL == null)
                return;

            if (!File.Exists(fileName))
                return;

            StreamReader rd = new StreamReader(fileName);
            string lstr = rd.ReadToEnd();
            rd.Close();
            string[] lines = lstr.Split("\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);

            if (lines.Length < 4)
                return;

            double lOAT = double.Parse(lines[0]);
            double lOAS = double.Parse(lines[1]);
            double lST  = double.Parse(lines[2]);
            double lSS  = double.Parse(lines[3]);

            if (!double.IsNaN(lOAT))
                mFAL.mFZM.mOpticsAngleTop   = lOAT;
            if (!double.IsNaN(lOAS))
                mFAL.mFZM.mOpticsAngleSide  = lOAS;
            //if (!double.IsNaN(lST))
            //    mFAL.mFZM.mScaleTop         = lST ;
            //if (!double.IsNaN(lSS))
            //    mFAL.mFZM.mScaleSide        = lSS;

            //sTop = mFAL.mFZM.mScaleTop;
            //sTop = mFAL.mFZM.mScaleSide;
            rTop = mFAL.mFZM.mOpticsAngleTop;
            rSide = mFAL.mFZM.mOpticsAngleSide;
        }

        public Rect[] mInitialSearchROISide = new Rect[8];
        public Rect[] mInitialSearchROITop = new Rect[4];

        List <FAutoLearn.FAutoLearn.sFiducialMark> mFidMarkSideBk = new List <FAutoLearn.FAutoLearn.sFiducialMark>();
        List <FAutoLearn.FAutoLearn.sFiducialMark> mFidMarkTopBk = new List<FAutoLearn.FAutoLearn.sFiducialMark>();
        public void BackupFidMark()
        {
            for(int i=0; i< mFAL.mFidMarkSide.Count; i++)
            {
                mInitialSearchROISide[i].X =        mFAL.mFidMarkSide[i].searchRoi.X;
                mInitialSearchROISide[i].Y =        mFAL.mFidMarkSide[i].searchRoi.Y;
                mInitialSearchROISide[i].Height =   mFAL.mFidMarkSide[i].searchRoi.Height;
                mInitialSearchROISide[i].Width =    mFAL.mFidMarkSide[i].searchRoi.Width;
            }
            for(int i=0; i< mFAL.mFidMarkTop.Count; i++)
            {
                mInitialSearchROITop[i].X =        mFAL.mFidMarkTop[i].searchRoi.X;
                mInitialSearchROITop[i].Y =        mFAL.mFidMarkTop[i].searchRoi.Y;
                mInitialSearchROITop[i].Height =   mFAL.mFidMarkTop[i].searchRoi.Height;
                mInitialSearchROITop[i].Width =    mFAL.mFidMarkTop[i].searchRoi.Width;
            }
        }

        public int[] mBackgroundNoise = null;
        public int[] mBackgroundNoiseY = null;
        public void CalcBackgroundNoise(int indexFrom, int indexTo, int iBuf)
        {
            int[] bgNoise = new int[nSizeX];
            double[] bgNoiseY = new double[nSizeY];
            mBackgroundNoise = new int[nSizeX];
            mBackgroundNoiseY = new int[nSizeY];
            double den = 80; //  원래 노이즈의 50배

            for ( int index = indexFrom; index < indexTo; index ++)
            {
                MIL.MbufGet2d(milCommonImageGrab[index % MAX_TRGGRAB_COUNT], 0, 0, nSizeX, nSizeY, p_Value[iBuf]);

                //  수직 80줄 합 계산 
                for (int j = 20; j < 100; j++)
                {
                    for (int i = 0; i < nSizeX; i++)
                        bgNoise[i] += p_Value[iBuf][i + j * nSizeX];
                }
                // 매 Line 별 수평 전체 합 계산 840배 x 50배 = 42000 배
                for (int j = 0; j < nSizeY; j++)
                {
                    for (int i = 0; i < nSizeX; i++)
                        bgNoiseY[j] += p_Value[iBuf][i + j * nSizeX];
                }
            }
            int min = 9999;
            for (int i = 0; i < nSizeX; i++)
            {
                mBackgroundNoise[i] = (int)(bgNoise[i]  / den); //  80줄 x 50장 = 4000 배 , 4000/80 = 50배

                if (min > mBackgroundNoise[i])
                    min = mBackgroundNoise[i];
            }
            for (int i = 0; i < nSizeX; i++)
            {
                mBackgroundNoise[i] -= min;
            }
            //  Y 방향
            double[] ma40 = new double[nSizeX];
            for (int i = 0; i < nSizeY; i++)
            {
                for (int j = 0; j < 40; j++)
                {
                    int maIndex = i + j - 20;

                    if (maIndex < 0)
                        maIndex = 0;
                    else if (maIndex >= nSizeY)
                        maIndex = nSizeY - 1;
                    ma40[i] += bgNoiseY[maIndex];
                }
                ma40[i] /= 40;
            }
            min = 9999;
            den = nSizeX; //  840
            for (int i = 0; i < nSizeY; i++)
            {
                mBackgroundNoiseY[i] = (int)((bgNoiseY[i] - ma40[i]) / den);    //  42000 배 / 840 = 50배
                if (min > mBackgroundNoiseY[i])
                    min = mBackgroundNoiseY[i];
            }
            for (int i = 0; i < nSizeY; i++)
            {
                mBackgroundNoiseY[i] -= min;
            }
            mFAL.SetBackgroundNoise(mBackgroundNoise, mBackgroundNoiseY);
        }

        public FAutoLearn.FAutoLearn.sMarkResult[] m_sMR = new FAutoLearn.FAutoLearn.sMarkResult[12];
        public FAutoLearn.FAutoLearn.sMarkResult[] m_sMRinstant = new FAutoLearn.FAutoLearn.sMarkResult[12];
        Mat[] scaledImg = new Mat[30];
        public bool mUseSubMarkOffset = false;   //  ScaleNTheta 에 pTX 보정값이 있으면 true ( 재보정 헤드 )
        public double mInitialNewTX = 0;
        public double mInitialNewTY = 0;
        public bool mbGrabInitial = false;
        public Func<bool> LoadAuxTXTY;           //  AUXTXTY 파일 읽기, 파일이 없으면 false ( F_Vision 에서 연결 )
        public Func<bool, bool> ApplyAuxTXTY;    //  0번 프레임으로 구한 옵셋 확인 / 저장 ( F_Vision 에서 연결 )

        public void ResizeGrab(int i)
        {
            MIL.MimResize(milCommonImageGrab[i % MAX_TRGGRAB_COUNT], milCommonImageResize[i % MAX_TRGGRAB_COUNT], mModelScale, mModelScale, MIL.M_AVERAGE);
        }
        //public bool FineCOG(int index, int iBuf, bool IsShowBox = false, bool need6D = true)
        public FAutoLearn.FAutoLearn.sMarkResult[] mOldSMR = new FAutoLearn.FAutoLearn.sMarkResult[12];
        public OpenCvSharp.Point[][] mDetectedMarkPos   = new Point[  15000][];
        public OpenCvSharp.Point2d[][] mDetectedOMMPos  = new Point2d[15000][];
        public OpenCvSharp.Point2d[][] mSubMarkPos      = new Point2d[15000][];     //  iBuf 별 마지막 보조마크 좌표 ( 0:N, 1:S, 2:E ), mSourceImg2 좌표
        public int[] mSubMarkFrame = new int[30];                           //  iBuf 별 마지막으로 처리한 frame index
        public OpenCvSharp.Point2d[] mPseudoPtsOrg = null;
        public OpenCvSharp.Point2d[] mPseudoPtsOrg1X = null;
        public double mNewTX = 0;
        public bool bScaveOMMimage = false;
        public string GetFiducialScoreLog(int index)
        {
            if (mFiducialScoreLogs != null && index >= 0 && index < mFiducialScoreLogs.Length
                && !string.IsNullOrEmpty(mFiducialScoreLogs[index])) return mFiducialScoreLogs[index];
            double score = mFiducialScores != null && index >= 0 && index < mFiducialScores.Length ? mFiducialScores[index] : -100;
            return "FidScore(" + (score == 0 ? "0" : score <= -100 ? "4" : "Unknown") + ") = "
                + score.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + " [State=DetailsUnavailable]";
        }

        public bool FineCOG(bool IsFirst, int index, int iBuf, bool IsShowBox = false, bool need6D = true, bool needLEDavg = false, bool IsFile = false, bool? evaluateFidScore = null)
        {
            bool scoreFiducial = evaluateFidScore ?? mFAL.mFZM.mFiducialSuitabilityCheck;
            long profileTicket = InvalidateProfileViewerFrame(index, iBuf);
            if (scoreFiducial)
            {
                mFAL.mFiducialSuitabilityRecord = -100;
                mFAL.mFiducialSuitabilityLog = "FidScore(4) = -100.000 [State=NotEvaluated]";
                if (index >= 0 && index < mFiducialScoreLogs.Length) mFiducialScoreLogs[index] = null;
                if (index >= 0 && index < mFiducialScores.Length) mFiducialScores[index] = -100;
            }
            if (mFAL.mFidMarkSide.Count == 0 || mFAL.mFidMarkSide[0] == null)
                return false;

            //  mIsFile 은 공유 변수 : 파일 분석이면서 보조마크 영상이 없을 때만 true ( 기존 : true 로 설정 후 보조마크 로딩 시 false )
            //  처음부터 최종값으로 한 번만 설정해야 병렬 처리 시 다른 스레드의 보조마크 분석이 건너뛰어지지 않는다.
            mFAL.mIsFile = IsFile && index >= mFAL.mCommonImgFile2.Count;
            int lModelScale = mFAL.mFidMarkSide[0].MScale;
            FAutoLearn.FAutoLearn.sMarkResult[] sMR = new FAutoLearn.FAutoLearn.sMarkResult[12];
            FAutoLearn.FAutoLearn.sMarkResult[] sMR_T = new FAutoLearn.FAutoLearn.sMarkResult[12];
            FAutoLearn.FAutoLearn.sMarkResult[] sMR_B = new FAutoLearn.FAutoLearn.sMarkResult[12];

            //          new Size(550, 190), // Side
            //          new Size(260, 190), // Side East
            //          new Size(260, 260), // Top Left
            //          new Size(260, 260)  // Top Right

            if (IsFirst)
            {
                for (int i = 0; i < 30; i++)
                {
                    scaledImg[i] = new Mat();
                    mFAL.mSourceImg[i] = new Mat(Global.mMergeImgHeight, Global.mMergeImgWidth, MatType.CV_8UC1);
                    mFAL.mSourceImg2[i] = new Mat(420, 550, MatType.CV_8UC1);
                    mFAL.mOMMSImg[i] = new Mat(190, 550, MatType.CV_8UC1);
                    mFAL.mOMMTImg[i] = new Mat(270, 260, MatType.CV_8UC1);
                    //mFAL.mOMMSImg1X[i] = new Mat(190, 550, MatType.CV_8UC1);
                    //mFAL.mOMMTImg1X[i] = new Mat(270, 260, MatType.CV_8UC1);
                    mFAL.q_Value[i] = new byte[(Global.mMergeImgWidth / lModelScale) * (Global.mMergeImgHeight / lModelScale)];
                    mFAL.qOMMS_Value[i] = new byte[550 * 95];
                    mFAL.qOMMT_Value[i] = new byte[260 * 135];  //  260 x (270/2)
                    mFAL.qOMMS1X_Value[i] = new byte[550 * 190];
                    mFAL.qOMMT1X_Value[i] = new byte[260 * 270];  //  260 x (270/2)
                }
                //mFAL.m_bPseudoResize = bPseudoOMM;  //  PseudoOMM 은 R_T 기준 사용 → 프레임별 OMM 축소 안함
            }

            for (int i = 0; i < 12; i++)
            {
                sMR[i] = new FAutoLearn.FAutoLearn.sMarkResult();
                sMR_T[i] = new sMarkResult();
                sMR_B[i] = new sMarkResult();

            }


            //ResizeGrab(index);

            long Nfound = 0;
            //Rect rcSideN = new Rect(115, 0, 550, 190);
            //Rect rcTopN = new Rect(520, 190, 260, 270);   //  Right OMM
            //Rect rcTopN = new Rect(0, 190, 260, 270); //  Left OMM


            if (index == 0)
            {
                //  0 번 프레임의 경우 모든 버퍼에 0번 프레임을 넣어준다. MultiTask작업 시 각 Task 에서 각 버퍼를 독립적으로 활용한다.
                //CropImage(0, 0);
                //mFAL.mSourceImg[0].SaveImage("D:\\src1.bmp");
                //mFAL.mSourceImg2[0].SaveImage("D:\\src2.bmp");
                //mFAL.mOMMSImg[0].SaveImage("D:\\ommS.bmp");
                //mFAL.mOMMTImg[0].SaveImage("D:\\ommT.bmp");
                //mFAL.ResizeSourceImg2(0, 0);

                if (!IsFile)
                {
                    CropImage(0, 0);
                    mFAL.ResizeSourceImg2(0, 0);
                }
                else
                {
                    mFAL.mSourceImg[0] = new Mat(Global.mMergeImgHeight, Global.mMergeImgWidth, MatType.CV_8UC1);
                    mFAL.mSourceImg[0].SetArray(mFAL.mCommonImgFile[index]);
                    mFAL.mOMMSImg[0] = mFAL.mSourceImg[0].SubMat(rcSideN);
                    //mFAL.mOMMSImg[0].SaveImage("D:\\OMMS.bmp");
                    mFAL.mOMMTImg[0] = mFAL.mSourceImg[0].SubMat(rcTopN);
                    //mFAL.mOMMTImg[0].SaveImage("D:\\OMMT.bmp");

                    //mFAL.mSourceImg[0].SaveImage("D:\\src1_FILE.bmp");
                    //mFAL.mSourceImg2[0].SaveImage("D:\\src2_FILE.bmp");
                    //mFAL.mOMMSImg[0].SaveImage("D:\\ommS_FILE.bmp");
                    //mFAL.mOMMTImg[0].SaveImage("D:\\ommT_FILE.bmp");


                    if (index < mFAL.mCommonImgFile2.Count)
                    {
                        mFAL.mSourceImg2[0].SetArray(mFAL.mCommonImgFile2[index]);
                        mFAL.ResizeSourceImg2(iBuf, iBuf);
                        mFAL.mIsFile = false;
                    }
                    //mFAL.mSourceImg2[0].SaveImage("D:\\src2_FILE.bmp");
                }


                mFAL.ResizeSourceImg(0, 0);
                mFAL.ResizeSourceImg2(0, 0);
                for (int nbuf = 1; nbuf < 30; nbuf++)
                {
                    mFAL.mSourceImg[0].CopyTo(mFAL.mSourceImg[nbuf]);
                    mFAL.ResizeSourceImg(nbuf, nbuf); //  시간 많이 걸림. 단축할 필요 있음
                    if (index < mFAL.mCommonImgFile2.Count)
                    {
                        mFAL.mSourceImg2[0].CopyTo(mFAL.mSourceImg2[nbuf]);
                        mFAL.ResizeSourceImg2(nbuf, nbuf); //  시간 많이 걸림. 단축할 필요 있음

                    }
                }
                //mFAL.mSourceImg[0].SaveImage("C:\\CSHTest\\Result\\RawData\\Image\\MergeMain.bmp");
                //mFAL.mSourceImg2[0].SaveImage("C:\\CSHTest\\Result\\RawData\\Image\\MergeSub.bmp");
            }
            else
            {
                if (!IsFile)
                {
                    CropImage(index, iBuf);
                    mFAL.ResizeSourceImg2(iBuf, iBuf);
                }
                else
                {
                    mFAL.mSourceImg[iBuf] = new Mat(Global.mMergeImgHeight, Global.mMergeImgWidth, MatType.CV_8UC1);
                    mFAL.mSourceImg[iBuf].SetArray(mFAL.mCommonImgFile[index]);
                    mFAL.mOMMSImg[iBuf] = mFAL.mSourceImg[iBuf].SubMat(rcSideN);
                    mFAL.mOMMTImg[iBuf] = mFAL.mSourceImg[iBuf].SubMat(rcTopN);

                    if (index < mFAL.mCommonImgFile2.Count)
                    {
                        mFAL.mSourceImg2[iBuf].SetArray(mFAL.mCommonImgFile2[index]);
                        mFAL.ResizeSourceImg2(iBuf, iBuf);
                        mFAL.mIsFile = false;
                    }
                }
                mFAL.ResizeSourceImg(iBuf, iBuf);
            }

            OpenCvSharp.Point[] markPos = null;

            long starttime = 0;
            long endtime = 0;
            long timerFrequency = 0;

            if (needLEDavg)
            {
                Scalar sValue = Cv2.Mean(mFAL.mSourceImg[iBuf]);
                mAvgLED[index] = sValue.Val0;
            }

            SupremeTimer.QueryPerformanceFrequency(ref timerFrequency);
            SupremeTimer.QueryPerformanceCounter(ref starttime);


            mCurMeanBin = Cv2.Mean(mFAL.mSourceImg[iBuf]).Val0;
            double frameFidScore;
            string frameFidScoreLog;
            var profileDetails = scoreFiducial && iBuf == 0 ? new FAutoLearn.FZMath.FiducialProfileDetail[2][] : null;
            mDetectedMarkPos[iBuf] = mFAL.FineCOG(IsFirst, index, ref sMR, ref sMR_T, ref sMR_B, ref Nfound, out frameFidScore, out frameFidScoreLog, scoreFiducial, false, iBuf, -1, profileDetails);
            StoreProfileViewerFrame(index, iBuf, frameFidScore, frameFidScoreLog, profileDetails, profileTicket);
            if (scoreFiducial && index >= 0 && index < mFiducialScores.Length)
            {
                mFiducialScores[index] = frameFidScore;
                mFiducialScoreLogs[index] = frameFidScoreLog;
            }
            mTgradientRatio[index] = mFAL.mTopGradientRatio[index];
            mBgradientRatio[index] = mFAL.mBtmGradientRatio[index];
            mDetectedMarkPts[index] = mDetectedMarkPos[iBuf];

            if (index == 0)
            {
                for (int i = 0; i < 12; i++)
                {
                    m_sMR[i] = new FAutoLearn.FAutoLearn.sMarkResult();
                    m_sMRinstant[i] = new FAutoLearn.FAutoLearn.sMarkResult();
                    m_sMR[i] = sMR[i];
                }
            }
            //if (IsShowBox)    //  Crop 영상에서 보여줘야 하므로 CSH030Ex 에서는 아래 기능이 의미 없다.
            //{
            //    for (int i = 0; i < markPos.Length; i++)
            //    {
            //        if (markPos[i].X == 0)
            //            continue;
            //        DrawDCBox(new System.Drawing.Point(markPos[i].X * lModelScale, markPos[i].Y * lModelScale), new System.Drawing.Point((markPos[i].X + sMR[i].mSize.Width) * lModelScale, (markPos[i].Y + +sMR[i].mSize.Height) * lModelScale), Brushes.Magenta);
            //    }

            //}
            for (int i = 0; i < 5; i++)
                m_sMRinstant[i] = sMR[i];


            OpenCvSharp.Point2d[] pts = new OpenCvSharp.Point2d[12];
            OpenCvSharp.Point2d[] ptsU = new OpenCvSharp.Point2d[12];
            OpenCvSharp.Point2d[] ptsL = new OpenCvSharp.Point2d[12];
            FAutoLearn.FZMath.Point2D[] ptsSide = new FAutoLearn.FZMath.Point2D[6];
            FAutoLearn.FZMath.Point2D[] ptsTop = new FAutoLearn.FZMath.Point2D[6];

            for (int j = 0; j < sMR.Length; j++)
            {
                if (sMR[j].Azimuth < 0) continue;
                pts[sMR[j].Azimuth] = sMR[j].pos;
                ptsU[sMR[j].Azimuth] = sMR_T[j].pos;
                ptsL[sMR[j].Azimuth] = sMR_B[j].pos;

            }


            mAzimuthPts[index] = pts;
            mAzimuthPtsUpper[index] = ptsU;
            mAzimuthPtsLower[index] = ptsL;

            mSubMarkPts[index] = new OpenCvSharp.Point2d[3] { sMR_T[0].pos, sMR_T[1].pos, sMR_T[2].pos };
            mSubMarkPos[iBuf] = mSubMarkPts[index];
            mSubMarkFrame[iBuf % 30] = index;

            for (int j = 0; j < 4; j++)
            {
                if (pts[j * 2 + 1].X > 0)
                {
                    ptsSide[j] = new FAutoLearn.FZMath.Point2D((pts[j * 2].X + pts[j * 2 + 1].X) / 2, (pts[j * 2].Y + pts[j * 2 + 1].Y) / 2);
                    //ptsSide[j].X = (pts[j * 2].X + pts[j * 2 + 1].X) / 2;
                    //ptsSide[j].Y = (pts[j * 2].Y + pts[j * 2 + 1].Y) / 2;
                }
                else
                {
                    //  0->0, 2->1, 4->2, 6->3
                    ptsSide[j] = new FAutoLearn.FZMath.Point2D(pts[j * 2].X, pts[j * 2].Y);
                    //ptsSide[j].X = pts[j * 2].X;
                    //ptsSide[j].Y = pts[j * 2].Y;
                }
            }

            for (int j = 4; j < 6; j++)
            {
                if (pts[j * 2 + 1].X > 0)
                {

                    ptsTop[j - 4] = new FAutoLearn.FZMath.Point2D((pts[j * 2].X + pts[j * 2 + 1].X) / 2, (pts[j * 2].Y + pts[j * 2 + 1].Y) / 2);
                    //ptsTop[j - 4].X = (pts[j * 2].X + pts[j * 2 + 1].X) / 2;
                    //ptsTop[j - 4].Y = (pts[j * 2].Y + pts[j * 2 + 1].Y) / 2;
                }
                else
                {
                    //  8->0, 10->1
                    ptsTop[j - 4] = new FAutoLearn.FZMath.Point2D(pts[j * 2].X, pts[j * 2].Y);
                    //ptsTop[j - 4].X = pts[j * 2].X;
                    //ptsTop[j - 4].Y = pts[j * 2].Y;
                }
            }
            FAutoLearn.FZMath.Point2D lTranslation = new FAutoLearn.FZMath.Point2D();

            // 241206 YLUT 사용안함으로 변경
            // mFAL.ApplyYLUT(ref ptsSide[0].Y, ref ptsSide[2].Y, ref ptsSide[3].Y);
            // 
            mAzimuthPts[index][0].Y = ptsSide[0].Y;
            mAzimuthPts[index][4].Y = ptsSide[2].Y;
            mAzimuthPts[index][6].Y = ptsSide[3].Y;

            //////////////////////////////////////////////////////////////////////////////////////
            //////////////////////////////////////////////////////////////////////////////////////
            //ptsSide[0].Y = ptsSide[0].Y * 0.985;
            //ptsSide[2].Y = ptsSide[2].Y * 0.985;
            //ptsSide[3].Y = ptsSide[3].Y + 0.003 * (ptsSide[3].X - 320);

            //mAzimuthPts[index][0].Y = ptsSide[0].Y;
            //mAzimuthPts[index][4].Y = ptsSide[2].Y;
            //mAzimuthPts[index][6].Y = ptsSide[3].Y;

            //////////////////////////////////////////////////////////////////////////////////////
            //////////////////////////////////////////////////////////////////////////////////////
            double umsale = 5.5 / Global.LensMag;
            double[] lPrismTXTYTZ = new double[3];

            double[] allPts = new double[10];
            allPts[0] = ptsSide[0].X;
            allPts[1] = ptsSide[0].Y;
            allPts[2] = ptsSide[2].X;
            allPts[3] = ptsSide[2].Y;
            allPts[6] = ptsTop[0].X;
            allPts[7] = ptsTop[0].Y;
            allPts[8] = ptsTop[1].X;
            allPts[9] = ptsTop[1].Y;

            double newTX = 0;
            double newTY = 0;

            if (Nfound >= 5 && need6D)
            {
                mMarkPosRes[0][index] = ptsSide[0];
                mMarkPosRes[1][index] = ptsSide[2];
                mMarkPosRes[2][index] = ptsSide[3];
                mMarkPosRes[3][index] = ptsTop[0];
                mMarkPosRes[4][index] = ptsTop[1];
                //double newTX = sMR_B[0].pos.Y - sMR_T[0].pos.Y + sMR_B[1].pos.Y - sMR_T[1].pos.Y + sMR_B[2].pos.Y - sMR_T[2].pos.Y;
                
                //  ScaleNTheta 의 pTX 보정값 유무로 자동 선택 ( LoadScaleNTheta 에서 mUseSubMarkOffset 설정 )
                if (mUseSubMarkOffset)
                {
                    // 자화에서 12월초 수거한 해드에 적용되어야할 코드 ( 재보정 헤드 )
                    if (index == 0 && mbGrabInitial)
                    {
                        mInitialNewTX = (sMR_T[2].pos.Y - (sMR_T[0].pos.Y + sMR_T[1].pos.Y) / 2) - (sMR[2].pos.Y - (sMR[0].pos.Y + sMR[1].pos.Y) / 2);
                        mInitialNewTY = (sMR_T[0].pos.Y - sMR_T[1].pos.Y) - (sMR[0].pos.Y - sMR[1].pos.Y);
                    }
                    newTX = (sMR_T[2].pos.Y - (sMR_T[0].pos.Y + sMR_T[1].pos.Y) / 2) - mInitialNewTX;
                    newTY = (sMR_T[0].pos.Y - sMR_T[1].pos.Y) - mInitialNewTY;
                }
                else
                {
                    // 자화에서 수거되지 않은 해드 전용 코드 ( 재보정 전 헤드 )
                    newTX = (sMR_T[2].pos.Y - (sMR_T[0].pos.Y + sMR_T[1].pos.Y) / 2);
                    newTY = (sMR_T[0].pos.Y - sMR_T[1].pos.Y);   //  sMR_T[0] : N(right) Mark on East View, //  sMR_T[1] : S(Left) Mark on East View
                }

                if (sMR_T[0].pos.X == 0 && sMR_T[0].pos.Y == 0)
                {
                    newTX = 0;
                    newTY = 0;
                }
                mFAL.mFZM.Extract6DMotion(index, ptsTop, ptsSide, ref lTranslation, ref mC_pTZ[index], ref mC_pZ[index], ref mC_pTX[index], ref mC_pTY[index], newTX, newTY);

                //if (index == 0)
                //    mNewTX = newTX;

                //newTX -= mNewTX;
                mC_pNewTX[index] = newTX;
                                
                //  PrismZero 및 CompensateP45TZ/TX 는 각분(min) 기준이므로 min 으로 계산 후 rad 로 되돌림
                double minscale = 180 / Math.PI * 60;   //  rad → min
                double txMin = mC_pTX[index] * minscale;
                double tyMin = mC_pTY[index] * minscale;
                double tzMin = mC_pTZ[index] * minscale;
                lPrismTXTYTZ = mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(txMin, tyMin, tzMin, true);
                double compPTYforT45 = 0;
                double compPTYforPTX = 0;
                lPrismTXTYTZ[2] = mFAL.CompensateP45TZ(lPrismTXTYTZ[2], tyMin, tzMin, ref compPTYforT45);
                lPrismTXTYTZ[0] = mFAL.CompensateP45TX(lPrismTXTYTZ[0], tyMin, tzMin, ref compPTYforPTX);
                lPrismTXTYTZ[1] = lPrismTXTYTZ[1] - compPTYforT45 - compPTYforPTX;

                mPrism_pTX[index] = lPrismTXTYTZ[0] / minscale;   //  min → rad
                mPrism_pTY[index] = lPrismTXTYTZ[1] / minscale;
                mPrism_pTZ[index] = lPrismTXTYTZ[2] / minscale;

                mC_pX[index] = lTranslation.X;// - mFAL.mFZM.mZtoXst[1] * mC_pZ[index] + (mC_pY[index] + 4* mC_pZ[index])* mC_pX[index] /120000;   //  120000 -> 
                mC_pY[index] = lTranslation.Y;// - mFAL.mFZM.mZtoYst[1] * mC_pZ[index] - mFAL.mFZM.mXtoYst[1] * mC_pX[index] + mC_pTX[index] * 1.875134602 ; //  영상에서 위쪽으로 이동이 + 방향 되도록 조정함.

            }
            else
            {
                mC_pX[index] = 0;
                mC_pY[index] = 0;
                mC_pZ[index] = 0;
                mC_pTX[index] = 0;
                mC_pTY[index] = 0;
                mC_pTZ[index] = 0;

                mPrism_pTX[index] = 0;
                mPrism_pTY[index] = 0;
                mPrism_pTZ[index] = 0;
            }
            //if ((lTranslation.X == 0 && bSaveLostMarkFrame))
            //{
            //    DateTime dtNow = DateTime.Now;
            //    string filename = "C:\\CSHTest\\Result\\log\\Err" + index.ToString() + "_" + dtNow.ToString("ddHHmmss.fff") + ".bmp";
            //    mFAL.mSourceImg[iBuf].SaveImage(filename);
            //}
            foreach (int az in new int[] { 0, 4, 6, 8, 10 })
            {
                if (pts[az].X == 0 && pts[az].Y == 0)
                {
                    mC_pX[index] = 0;
                    mC_pY[index] = 0;
                    mC_pZ[index] = 0;
                    mC_pTX[index] = 0;
                    mC_pTY[index] = 0;
                    mC_pTZ[index] = 0;

                    mPrism_pTX[index] = 0;
                    mPrism_pTY[index] = 0;
                    mPrism_pTZ[index] = 0;
                    break;
                }
            }
            if (bPseudoOMM)
            {
                try
                {
                    //OpenCvSharp.Point2d[] lPseudoPts = mFAL.FineLeftOMM(index, iBuf);   //  기존 : 프레임별 검출
                    OpenCvSharp.Point2d[] lPseudoPts = mOmmRefPts;    //  R_T ( Load BMP 는 OmmRef 파일 ) 기준 사용, 읽기 전용
                    if (lPseudoPts == null)
                        throw new InvalidOperationException("PseudoOMM reference not set");   //  기준 없음 → 검출 실패 처리 ( OMM 결과 0 )

                    //  FineLeftOMM 조기 리턴 (0,0) = OMM 경계 미검출
                    if (lPseudoPts[0].X == 0 && lPseudoPts[3].X == 0)
                        throw new InvalidOperationException("PseudoOMM edge not found");

                    //   Pixel 좌표 -> 여기서 절대좌표(um)를 추출해야 한다.
                    mPOMM_sX[index] = lPseudoPts[0].X;
                    mPOMM_sY[index] = lPseudoPts[0].Y;
                    mPOMM_tX[index] = lPseudoPts[3].X;
                    mPOMM_tY[index] = lPseudoPts[3].Y;

                    //  Fiducial 마크 정보 형태로 가공한 다음 Extract6Dmotion 으로 돌려서 값을 얻도록 한다.
                    //  단 너무 동떨어져있으므로, 초기치를 Fiducial 마크 중심쪽으로 Delta  이동시킨 후 계산했다가 다시 Delta 만큼 거꾸로 이동시킨다.
                    FAutoLearn.FZMath.Point2D[] lptsSide0 = new FAutoLearn.FZMath.Point2D[6];
                    FAutoLearn.FZMath.Point2D[] lptsTop0 = new FAutoLearn.FZMath.Point2D[6];
                    FAutoLearn.FZMath.Point2D[] lptsSide = new FAutoLearn.FZMath.Point2D[6];
                    FAutoLearn.FZMath.Point2D[] lptsTop = new FAutoLearn.FZMath.Point2D[6];
                    FAutoLearn.FZMath.Point2D lommTranslation = new FAutoLearn.FZMath.Point2D();
                    double POMM_rX0 = 0;
                    double POMM_rY0 = 0;
                    double POMM_rZ0 = 0;
                    double POMM_rTX0 = 0;
                    double POMM_rTY0 = 0;
                    double POMM_rTZ0 = 0;

                    //   상대좌표
                    double[] lxyzTxTyTz = mFAL.RelativeToPheudoOMM(
                    index,
                        allPts, //  N/S Mark on Side View and Tip View Pixel 좌표
                        lPseudoPts,
                        mC_pY[index],
                        mC_pZ[index]);

                    mPOMM_rX[index] = lommTranslation.X; //  Pixel
                    mPOMM_rY[index] = lommTranslation.Y; //  Pixel
                    
                    mPOMM_rX[index] += POMM_rX0 ;
                   //  
                   double[] rlxyzTxTyTz = mFAL.ABSPheudoOMM(index, lPseudoPts);

                    lptsSide0[0] = new FAutoLearn.FZMath.Point2D(390 - rlxyzTxTyTz[0] + 118.3639, mPOMM_sY[index]);   //  118.3639 = 2170um
                    lptsSide0[2] = new FAutoLearn.FZMath.Point2D(390 - rlxyzTxTyTz[0] - 118.3639, mPOMM_sY[index]);
                    lptsSide0[3] = new FAutoLearn.FZMath.Point2D(390 - rlxyzTxTyTz[0], mPOMM_sY[index] - 95 + 190);
                    lptsTop0[0] = new FAutoLearn.FZMath.Point2D(130 - rlxyzTxTyTz[0] + 520, mPOMM_tY[index]);
                    lptsTop0[1] = new FAutoLearn.FZMath.Point2D(130 - rlxyzTxTyTz[0], mPOMM_tY[index]);

                    mFAL.mFZM.Extract6DMotion(index, lptsTop0, lptsSide0, ref lommTranslation, ref POMM_rTZ0, ref POMM_rZ0, ref POMM_rTX0, ref POMM_rTY0, 0, 0, false);
                    POMM_rX0 = lommTranslation.X;
                    POMM_rY0 = lommTranslation.Y;

                    //  Absolute position of OMM
                    mPOMM_rX[index]  = 18.3333* POMM_rX0 ;
                    mPOMM_rY[index]  = 18.3333* POMM_rY0 ;
                    mPOMM_rZ[index]  = 18.3333* POMM_rZ0 ;
                    mPOMM_rTX[index] = 0;
                    mPOMM_rTY[index] = 0;
                    mPOMM_rTZ[index] = rlxyzTxTyTz[5];//radian
                    
                    //  OMM에 대한 Fiducial 의 상대좌표
                    mPOMM_X[index]  = mC_pX[index]  - POMM_rX0 ; //  Pixel
                    mPOMM_Y[index]  = mC_pY[index]  - POMM_rY0 ; //  Pixel
                    mPOMM_Z[index]  = mC_pZ[index]  - POMM_rZ0; //  Pixel
                    mPOMM_TX[index] = mC_pTX[index] - mPOMM_rTX[index];    //  Radian
                    mPOMM_TY[index] = mC_pTY[index] - mPOMM_rTY[index];    //  Radian
                    mPOMM_TZ[index] = mC_pTZ[index] - mPOMM_rTZ[index];    //  Radian

                    // OMM Result Image 생성
                    Mat resImg = new Mat();

                    Cv2.CvtColor(
                        mFAL.mSourceImg[iBuf],
                        resImg,
                        ColorConversionCodes.GRAY2BGR);

                    int sx = (int)Math.Round(mPOMM_sX[index]);
                    int sy = (int)Math.Round(mPOMM_sY[index]);

                    Cv2.Line(resImg, new Point(sx - 3, sy), new Point(sx + 3, sy), Scalar.White, 1);
                    Cv2.Line(resImg, new Point(sx, sy - 3), new Point(sx, sy + 3), Scalar.White, 1);

                    int tx = (int)Math.Round(mPOMM_tX[index]);
                    int ty = (int)Math.Round(mPOMM_tY[index]);

                    Cv2.Line(resImg, new Point(tx - 3, ty), new Point(tx + 3, ty), Scalar.White, 1);
                    Cv2.Line(resImg, new Point(tx, ty - 3), new Point(tx, ty + 3), Scalar.White, 1);

                    double cfx = (sMR[0].pos.X + sMR[1].pos.X) / 2;
                    double cfy = (sMR[0].pos.Y + sMR[1].pos.Y) / 2;

                    int fx = (int)Math.Round(cfx);
                    int fy = (int)Math.Round(cfy);

                    Cv2.Line(resImg, new Point(fx - 3, fy), new Point(fx + 3, fy), Scalar.White, 1);
                    Cv2.Line(resImg, new Point(fx, fy - 3), new Point(fx, fy + 3), Scalar.White, 1);

                    string text = string.Format(
                        "(X,Y)_side : ( {0:F3} , {1:F3} )px",
                        mPOMM_sX[index],
                        mPOMM_sY[index]);

                    string text2 = string.Format(
                        "(X,Y)_top : ( {0:F3} , {1:F3} )px",
                        mPOMM_tX[index],
                        mPOMM_tY[index]);

                    string text3 = string.Format(
                        "(X,Y)_fid : ( {0:F3} , {1:F3} )px",
                        cfx,
                        cfy);

                    string text4 = string.Format(
                        "(X,Y,Z)_AbsRef : ( {0:F3} , {1:F3} , {2:F3} )um",
                        mPOMM_rX[index],
                        mPOMM_rY[index],
                        mPOMM_rZ[index]);

                    string text5 = string.Format(
                        "(X,Y,Z)_fid : ( {0:F3} , {1:F3} , {2:F3} )um",
                        mC_pX[index]*18.3333,
                        mC_pY[index]*18.3333,
                        mC_pZ[index]*18.3333);

                    string text6 = string.Format(
                        "(X,Y,Z)_fid_Ref : ( {0:F3} , {1:F3} , {2:F3} )um",
                        mPOMM_X[index] * 18.3333,
                        mPOMM_Y[index] * 18.3333,
                        mPOMM_Z[index] * 18.3333);

                    Cv2.PutText(resImg, text, new Point(5, 16), HersheyFonts.HersheySimplex, 0.4, Scalar.Red, 1, LineTypes.AntiAlias);
                    Cv2.PutText(resImg, text2, new Point(5, 32), HersheyFonts.HersheySimplex, 0.4, Scalar.Red, 1, LineTypes.AntiAlias);
                    Cv2.PutText(resImg, text3, new Point(5, 48), HersheyFonts.HersheySimplex, 0.4, Scalar.Red, 1, LineTypes.AntiAlias);
                    Cv2.PutText(resImg, text4, new Point(5, 64), HersheyFonts.HersheySimplex, 0.4, Scalar.Red, 1, LineTypes.AntiAlias);
                    Cv2.PutText(resImg, text5, new Point(5, 80), HersheyFonts.HersheySimplex, 0.4, Scalar.Red, 1, LineTypes.AntiAlias);
                    Cv2.PutText(resImg, text6, new Point(5, 96), HersheyFonts.HersheySimplex, 0.4, Scalar.Red, 1, LineTypes.AntiAlias);

                    //Cv2.CvtColor(resImg, resImg, ColorConversionCodes.BGR2GRAY);

                    // 기존 Frame 영상이 있으면 제거
                    if (mOMMResultImg[index] != null)
                    {
                        mOMMResultImg[index].Dispose();
                        mOMMResultImg[index] = null;
                    }

                    // 파일 저장하지 않고 메모리에 보관
                    mOMMResultImg[index] = resImg.Clone();
                    resImg.Dispose();
                    mPseudoPtsOrg = lPseudoPts;   //  단일 프레임 표시(OFFLINE 마킹)용
                }
                catch (Exception)
                {
                    mPseudoPtsOrg = null;   //  실패 시 이전 프레임 좌표가 마킹되지 않도록
                    //  PseudoOMM 검출 실패 : Fiducial 결과(mC_p*)는 유지, POMM 결과만 0 → 전송 시 99999
                    mPOMM_sX[index] = 0;
                    mPOMM_sY[index] = 0;
                    mPOMM_tX[index] = 0;
                    mPOMM_tY[index] = 0;

                    mPOMM_rX[index] = 0;
                    mPOMM_rY[index] = 0;
                    mPOMM_rZ[index] = 0;
                    mPOMM_rTX[index] = 0;
                    mPOMM_rTY[index] = 0;
                    mPOMM_rTZ[index] = 0;

                    mPOMM_X[index] = 0;
                    mPOMM_Y[index] = 0;
                    mPOMM_Z[index] = 0;
                    mPOMM_TX[index] = 0;
                    mPOMM_TY[index] = 0;
                    mPOMM_TZ[index] = 0;

                    if (mOMMResultImg[index] != null)
                    {
                        mOMMResultImg[index].Dispose();
                        mOMMResultImg[index] = null;
                    }
                }
            }
            return true;
        }

        public bool idleBackgroundResizeSourceImg = true;
        public int numTriggeredImagePreprocessed = 0;
        public string mBackgroundErrMsg = "";   //  백그라운드 처리 중 발생한 예외 메시지 ( 없으면 "" )

        public void BackgroundResizeSourceImg(int numTasks = 20)
        {
            //  이것도 Multitask 로 수행해야된다. 일단 하나가 되니까 여러개도 된다고 가정할 수 있다.
            idleBackgroundResizeSourceImg = false;
            mBackgroundErrMsg = "";
            try
            {
                BackgroundResizeSourceImgCore(numTasks);
            }
            catch (Exception ex)
            {
                //  예외가 나도 완료 처리는 해야 F_Manage 가 무한 대기하지 않는다.
                Exception inner = (ex is AggregateException) ? ((AggregateException)ex).Flatten().InnerException : ex;
                mBackgroundErrMsg = (inner ?? ex).GetType().Name + " : " + (inner ?? ex).Message;
            }
            finally
            {
                idleBackgroundResizeSourceImg = true;
            }
        }

        public volatile bool mCancelBackground = false;   //  이전 측정의 백그라운드 처리가 남아있을 때 중단용

        private void ProcessTriggeredFrame(int nth)
        {
            if (mGrabTiming[nth] == 0)
                CropImage(nth, nth);

            mFAL.ResizeSourceImg(nth, nth);
            mFAL.ResizeSourceImg2(nth, nth);
            StaticFineCOG(false, nth, nth, false, true, false, false);    // 마크찾기
        }

        private void BackgroundResizeSourceImgCore(int numTasks)
        {
            //  PseudoOMM 축소 여부는 측정마다 현재 설정으로 갱신 ( 첫 묶음 ResizeSourceImg 전에 설정되어야 함 )
            //mFAL.m_bPseudoResize = bPseudoOMM;  //  PseudoOMM 은 R_T 기준 사용 → 프레임별 OMM 축소 안함

            numTriggeredImagePreprocessed = 0;
            numTasks = 20;
            int target = mTargetTriggerCount;
            //  Hook(Grab/Crop) 이 CPU 를 받을 수 있도록 코어 일부는 남겨둔다
            int maxParallel = Math.Max(1, Math.Min(numTasks, Environment.ProcessorCount - 2));

            //  mTriggeredFrameCount 는 ProcessingFunction 에서 Crop 이 끝난 뒤 증가하므로,
            //  항상 mTriggeredFrameCount 미만의 프레임만 처리한다. ( 아직 Grab/Crop 중인 버퍼를 동시에 건드리지 않음 )
            //  첫 묶음은 50 프레임 ( 요청 프레임이 더 적으면 요청 프레임 전부 ) 이 들어온 뒤 시작
            //  기존 : 1 프레임 요청 시 (target-1 <= 0) 조건으로 첫 프레임이 들어오기 전에 빠져나가 결과가 전부 0 → 99999 전송
            int firstBatch = Math.Min(50, target);
            while (mTriggeredFrameCount < firstBatch && !mCancelBackground)
                Thread.Sleep(1);

            int processed = 0;
            //  재보정 헤드에 AUXTXTY 파일이 없으면 0번 프레임으로 옵셋을 구해 파일 생성 후 나머지 프레임을 병렬 처리
            if (!mCancelBackground && target > 0 && mUseSubMarkOffset && !LoadAuxTXTY())
            {
                mbGrabInitial = true;
                ProcessTriggeredFrame(0);
                mbGrabInitial = false;
                if (!ApplyAuxTXTY(mFrameCropDone[0]))   //  0번 프레임이 실제로 들어온 경우에만 저장
                    ProcessTriggeredFrame(0);
                processed = 1;
                numTriggeredImagePreprocessed = processed;
            }
            while (!mCancelBackground)
            {
                int arrived = mTriggeredFrameCount;
                bool allArrived = arrived >= target;    //  Trigger 부족 시 F_Manage 가 SetTriggeredframeCount(target) 로 종료시킴
                int avail = Math.Min(arrived, target);

                //  수신 중에는 numTasks 단위로, 모두 들어온 뒤에는 나머지 전부
                int end = allArrived ? avail : processed + ((avail - processed) / numTasks) * numTasks;
                if (end > processed)
                {
                    Parallel.For(processed, end, new ParallelOptions { MaxDegreeOfParallelism = maxParallel }, nth => ProcessTriggeredFrame(nth));
                    processed = end;
                    numTriggeredImagePreprocessed = processed;
                    continue;
                }
                if (allArrived)
                    break;
                Thread.Sleep(1);
            }
            if (mCancelBackground)
                return;

            for (int i = 0; i < processed; i++)
            {
                //  이상데이터인 경우 영상을 제대로 퍼오지 못했으므로 다시 진행
                if (mC_pX[i] > 9999 || mC_pX[i] < -9999)
                {
                    if (i + MAX_TRGGRAB_COUNT >= processed)   //  버퍼가 이후 프레임으로 덮어써지지 않은 경우만 다시 읽음
                        CropImage(i, i);
                    mFAL.ResizeSourceImg(i, i);
                    mFAL.ResizeSourceImg2(i, i);
                    StaticFineCOG(false, i, i, false, true, false, false);    // 마크찾기
                }
            }
            //  완료 표시(idleBackgroundResizeSourceImg = true)는 BackgroundResizeSourceImg 의 finally 에서 처리
        }

        Rect rcSideN = new Rect(115, 0, 550, 190);
        Rect rcTopN = new Rect(0, 190, 260, 270); //  Left OMM

        public bool StaticFineCOG(bool IsFirst, int index, int iBuf, bool IsShowBox = false, bool need6D = true, bool needLEDavg = false, bool IsFile = false)
        {
            bool scoreFiducial = mFAL.mFZM.mFiducialSuitabilityCheck;
            long profileTicket = InvalidateProfileViewerFrame(index, iBuf);
            if (scoreFiducial)
            {
                mFAL.mFiducialSuitabilityRecord = -100;
                mFAL.mFiducialSuitabilityLog = "FidScore(4) = -100.000 [State=NotEvaluated]";
                if (index >= 0 && index < mFiducialScoreLogs.Length) mFiducialScoreLogs[index] = null;
                if (index >= 0 && index < mFiducialScores.Length) mFiducialScores[index] = -100;
            }
            if (mFAL.mFidMarkSide.Count == 0 || mFAL.mFidMarkSide[0] == null)
                return false;

            mFAL.mIsFile = IsFile;
            int lModelScale = mFAL.mFidMarkSide[0].MScale;
            FAutoLearn.FAutoLearn.sMarkResult[] sMR = new FAutoLearn.FAutoLearn.sMarkResult[12];
            FAutoLearn.FAutoLearn.sMarkResult[] sMR_T = new FAutoLearn.FAutoLearn.sMarkResult[12];
            FAutoLearn.FAutoLearn.sMarkResult[] sMR_B = new FAutoLearn.FAutoLearn.sMarkResult[12];

            //          new Size(550, 190), // Side
            //          new Size(260, 190), // Side East
            //          new Size(260, 260), // Top Left
            //          new Size(260, 260)  // Top Right

            if (mFAL.qOMMS_Value[0] == null)
            {
                for (int i = 0; i < 30; i++)
                {
                    //scaledImg[i] = new Mat();
                    //mFAL.mSourceImg[i] = new Mat(Global.mMergeImgHeight, Global.mMergeImgWidth, MatType.CV_8UC1);
                    //mFAL.mSourceImg2[i] = new Mat(420, 550, MatType.CV_8UC1);
                    //mFAL.mOMMSImg[i] = new Mat(190, 550, MatType.CV_8UC1);
                    //mFAL.mOMMTImg[i] = new Mat(270, 260, MatType.CV_8UC1);
                    //mFAL.q_Value[i] = new byte[(Global.mMergeImgWidth / lModelScale) * (Global.mMergeImgHeight / lModelScale)];
                    mFAL.qOMMS_Value[i] = new byte[550 * 95];
                    mFAL.qOMMT_Value[i] = new byte[260 * 135];  //  260 x (270/2)
                    mFAL.qOMMS1X_Value[i] = new byte[550 * 190];
                    mFAL.qOMMT1X_Value[i] = new byte[260 * 270];  //  260 x (270/2)
                }
            }
            //mFAL.m_bPseudoResize = bPseudoOMM;  //  버퍼는 ImageProcManager 에서 미리 할당되므로 위 블록 밖에서 설정 ( R_T 기준 사용 → 프레임별 OMM 축소 안함 )
            for (int i = 0; i < 12; i++)
            {
                sMR[i] = new FAutoLearn.FAutoLearn.sMarkResult();
                sMR_T[i] = new sMarkResult();
                sMR_B[i] = new sMarkResult();

            }
            long Nfound = 0;


            if (index == 0)
            {
                //  0 번 프레임의 경우 모든 버퍼에 0번 프레임을 넣어준다. MultiTask작업 시 각 Task 에서 각 버퍼를 독립적으로 활용한다.
                if (!IsFile)
                {
                    //CropImage(index, iBuf);   //   -> 이미 ProcessingFunction 에서 수행함.
                }
                else
                {
                    mFAL.mSourceImg[0] = new Mat(Global.mMergeImgHeight, Global.mMergeImgWidth, MatType.CV_8UC1);
                    mFAL.mSourceImg[0].SetArray(mFAL.mCommonImgFile[index]);
                    mFAL.mOMMSImg[0] = mFAL.mSourceImg[0].SubMat(rcSideN);
                    //mFAL.mOMMSImg[0].SaveImage("D:\\OMMS.bmp");
                    mFAL.mOMMTImg[0] = mFAL.mSourceImg[0].SubMat(rcTopN);
                    //mFAL.mOMMTImg[0].SaveImage("D:\\OMMT.bmp");
                }


                //mFAL.ResizeSourceImg(0, 0);



                //mFAL.mSourceImg[0].SaveImage("D:\\MergeMain.bmp");
                //mFAL.mSourceImg2[0].SaveImage("C:\\CSH050Test\\Result\\RawData\\Image\\MergeSub.bmp");
            }
            else
            {
                if (!IsFile)
                {
                    //CropImage(index, iBuf);   //   -> 이미 ProcessingFunction 에서 수행함.
                    //if (mGrabTiming[index] == 0)
                    //{
                    //    CropImage(index, index);
                    //    mFAL.ResizeSourceImg(index, index);
                    //}
                }
                else
                {
                    ////////////////////////////////////////////////////////
                    //  파일로 받았을 때 Crop 처리

                    //mFAL.mSourceImg[iBuf] = new Mat(Global.mMergeImgHeight, Global.mMergeImgWidth, MatType.CV_8UC1);//
                    mFAL.mSourceImg[index].SetArray(mFAL.mCommonImgFile[index]);
                    mFAL.mOMMSImg[index] = mFAL.mSourceImg[index].SubMat(rcSideN);
                    mFAL.mOMMTImg[index] = mFAL.mSourceImg[index].SubMat(rcTopN);
                    //mFAL.ResizeSourceImg(index, iBuf);
                }
                //mFAL.ResizeSourceImg(index, iBuf);    
            }

            OpenCvSharp.Point[] markPos = null;

            long starttime = 0;
            long endtime = 0;
            long timerFrequency = 0;

            if (needLEDavg)
            {
                Scalar sValue = Cv2.Mean(mFAL.mSourceImg[iBuf]);
                mAvgLED[index] = sValue.Val0;
            }

            SupremeTimer.QueryPerformanceFrequency(ref timerFrequency);
            SupremeTimer.QueryPerformanceCounter(ref starttime);


            mCurMeanBin = Cv2.Mean(mFAL.mSourceImg[iBuf]).Val0;
            double frameFidScore;
            string frameFidScoreLog;
            var profileDetails = scoreFiducial && iBuf == 0 ? new FAutoLearn.FZMath.FiducialProfileDetail[2][] : null;
            mDetectedMarkPos[iBuf] = mFAL.FineCOG(IsFirst, index, ref sMR, ref sMR_T, ref sMR_B, ref Nfound, out frameFidScore, out frameFidScoreLog, scoreFiducial, false, iBuf, -1, profileDetails);
            StoreProfileViewerFrame(index, iBuf, frameFidScore, frameFidScoreLog, profileDetails, profileTicket);
            if (scoreFiducial && index >= 0 && index < mFiducialScores.Length)
            {
                mFiducialScores[index] = frameFidScore;
                mFiducialScoreLogs[index] = frameFidScoreLog;
            }
            mTgradientRatio[index] = mFAL.mTopGradientRatio[index];
            mBgradientRatio[index] = mFAL.mBtmGradientRatio[index];
            mDetectedMarkPts[index] = mDetectedMarkPos[iBuf];

            if (index == 0)
            {
                for (int i = 0; i < 12; i++)
                {
                    m_sMR[i] = new FAutoLearn.FAutoLearn.sMarkResult();
                    m_sMRinstant[i] = new FAutoLearn.FAutoLearn.sMarkResult();
                    m_sMR[i] = sMR[i];
                }
            }
            //if (IsShowBox)    //  Crop 영상에서 보여줘야 하므로 CSH030Ex 에서는 아래 기능이 의미 없다.
            //{
            //    for (int i = 0; i < markPos.Length; i++)
            //    {
            //        if (markPos[i].X == 0)
            //            continue;
            //        DrawDCBox(new System.Drawing.Point(markPos[i].X * lModelScale, markPos[i].Y * lModelScale), new System.Drawing.Point((markPos[i].X + sMR[i].mSize.Width) * lModelScale, (markPos[i].Y + +sMR[i].mSize.Height) * lModelScale), Brushes.Magenta);
            //    }

            //}
            for (int i = 0; i < 5; i++)
                m_sMRinstant[i] = sMR[i];


            OpenCvSharp.Point2d[] pts = new OpenCvSharp.Point2d[12];
            OpenCvSharp.Point2d[] ptsU = new OpenCvSharp.Point2d[12];
            OpenCvSharp.Point2d[] ptsL = new OpenCvSharp.Point2d[12];
            FAutoLearn.FZMath.Point2D[] ptsSide = new FAutoLearn.FZMath.Point2D[6];
            FAutoLearn.FZMath.Point2D[] ptsTop = new FAutoLearn.FZMath.Point2D[6];

            for (int j = 0; j < sMR.Length; j++)
            {
                if (sMR[j].Azimuth < 0) continue;
                pts[sMR[j].Azimuth] = sMR[j].pos;
                ptsU[sMR[j].Azimuth] = sMR_T[j].pos;
                ptsL[sMR[j].Azimuth] = sMR_B[j].pos;

            }


            mAzimuthPts[index] = pts;
            mAzimuthPtsUpper[index] = ptsU;
            mAzimuthPtsLower[index] = ptsL;

            mSubMarkPts[index] = new OpenCvSharp.Point2d[3] { sMR_T[0].pos, sMR_T[1].pos, sMR_T[2].pos };
            mSubMarkPos[iBuf] = mSubMarkPts[index];
            mSubMarkFrame[iBuf % 30] = index;

            for (int j = 0; j < 4; j++)
            {
                if (pts[j * 2 + 1].X > 0)
                {
                    ptsSide[j] = new FAutoLearn.FZMath.Point2D((pts[j * 2].X + pts[j * 2 + 1].X) / 2, (pts[j * 2].Y + pts[j * 2 + 1].Y) / 2);
                    //ptsSide[j].X = (pts[j * 2].X + pts[j * 2 + 1].X) / 2;
                    //ptsSide[j].Y = (pts[j * 2].Y + pts[j * 2 + 1].Y) / 2;
                }
                else
                {
                    //  0->0, 2->1, 4->2, 6->3
                    ptsSide[j] = new FAutoLearn.FZMath.Point2D(pts[j * 2].X, pts[j * 2].Y);
                    //ptsSide[j].X = pts[j * 2].X;
                    //ptsSide[j].Y = pts[j * 2].Y;
                }
            }

            for (int j = 4; j < 6; j++)
            {
                if (pts[j * 2 + 1].X > 0)
                {

                    ptsTop[j - 4] = new FAutoLearn.FZMath.Point2D((pts[j * 2].X + pts[j * 2 + 1].X) / 2, (pts[j * 2].Y + pts[j * 2 + 1].Y) / 2);
                    //ptsTop[j - 4].X = (pts[j * 2].X + pts[j * 2 + 1].X) / 2;
                    //ptsTop[j - 4].Y = (pts[j * 2].Y + pts[j * 2 + 1].Y) / 2;
                }
                else
                {
                    //  8->0, 10->1
                    ptsTop[j - 4] = new FAutoLearn.FZMath.Point2D(pts[j * 2].X, pts[j * 2].Y);
                    //ptsTop[j - 4].X = pts[j * 2].X;
                    //ptsTop[j - 4].Y = pts[j * 2].Y;
                }
            }
            FAutoLearn.FZMath.Point2D lTranslation = new FAutoLearn.FZMath.Point2D();

            // 241206 YLUT 사용안함으로 변경
            // mFAL.ApplyYLUT(ref ptsSide[0].Y, ref ptsSide[2].Y, ref ptsSide[3].Y);
            // 
            mAzimuthPts[index][0].Y = ptsSide[0].Y;
            mAzimuthPts[index][4].Y = ptsSide[2].Y;
            mAzimuthPts[index][6].Y = ptsSide[3].Y;

            //////////////////////////////////////////////////////////////////////////////////////
            //////////////////////////////////////////////////////////////////////////////////////
            //ptsSide[0].Y = ptsSide[0].Y * 0.985;
            //ptsSide[2].Y = ptsSide[2].Y * 0.985;
            //ptsSide[3].Y = ptsSide[3].Y + 0.003 * (ptsSide[3].X - 320);

            //mAzimuthPts[index][0].Y = ptsSide[0].Y;
            //mAzimuthPts[index][4].Y = ptsSide[2].Y;
            //mAzimuthPts[index][6].Y = ptsSide[3].Y;

            //////////////////////////////////////////////////////////////////////////////////////
            //////////////////////////////////////////////////////////////////////////////////////
            double umsale = 5.5 / Global.LensMag;
            double[] lPrismTXTYTZ = new double[3];

            double[] allPts = new double[10];
            allPts[0] = ptsSide[0].X;
            allPts[1] = ptsSide[0].Y;
            allPts[2] = ptsSide[2].X;
            allPts[3] = ptsSide[2].Y;
            allPts[6] = ptsTop[0].X;
            allPts[7] = ptsTop[0].Y;
            allPts[8] = ptsTop[1].X;
            allPts[9] = ptsTop[1].Y;

            double newTX = 0;
            double newTY = 0;

            if (Nfound >= 5 && need6D)
            {
                mMarkPosRes[0][index] = ptsSide[0];
                mMarkPosRes[1][index] = ptsSide[2];
                mMarkPosRes[2][index] = ptsSide[3];
                mMarkPosRes[3][index] = ptsTop[0];
                mMarkPosRes[4][index] = ptsTop[1];
                //double newTX = sMR_B[0].pos.Y - sMR_T[0].pos.Y + sMR_B[1].pos.Y - sMR_T[1].pos.Y + sMR_B[2].pos.Y - sMR_T[2].pos.Y;

                //  ScaleNTheta 의 pTX 보정값 유무로 자동 선택 ( LoadScaleNTheta 에서 mUseSubMarkOffset 설정 )
                if (mUseSubMarkOffset)
                {
                    // 자화에서 12월초 수거한 해드에 적용되어야할 코드 ( 재보정 헤드 )
                    if (index == 0 && mbGrabInitial)
                    {
                        mInitialNewTX = (sMR_T[2].pos.Y - (sMR_T[0].pos.Y + sMR_T[1].pos.Y) / 2) - (sMR[2].pos.Y - (sMR[0].pos.Y + sMR[1].pos.Y) / 2);
                        mInitialNewTY = (sMR_T[0].pos.Y - sMR_T[1].pos.Y) - (sMR[0].pos.Y - sMR[1].pos.Y);
                    }
                    newTX = (sMR_T[2].pos.Y - (sMR_T[0].pos.Y + sMR_T[1].pos.Y) / 2) - mInitialNewTX;
                    newTY = (sMR_T[0].pos.Y - sMR_T[1].pos.Y) - mInitialNewTY;
                }
                else
                {
                    // 자화에서 수거되지 않은 해드 전용 코드 ( 재보정 전 헤드 )
                    newTX = (sMR_T[2].pos.Y - (sMR_T[0].pos.Y + sMR_T[1].pos.Y) / 2);
                    newTY = (sMR_T[0].pos.Y - sMR_T[1].pos.Y);   //  sMR_T[0] : N(right) Mark on East View, //  sMR_T[1] : S(Left) Mark on East View
                }

                if (sMR_T[0].pos.X == 0 && sMR_T[0].pos.Y == 0)
                {
                    newTX = 0;
                    newTY = 0;
                }
                mFAL.mFZM.Extract6DMotion(index, ptsTop, ptsSide, ref lTranslation, ref mC_pTZ[index], ref mC_pZ[index], ref mC_pTX[index], ref mC_pTY[index], newTX, newTY);

                //if (index == 0)
                //    mNewTX = newTX;

                //newTX -= mNewTX;
                mC_pNewTX[index] = newTX;

                //  PrismZero 및 CompensateP45TZ/TX 는 각분(min) 기준이므로 min 으로 계산 후 rad 로 되돌림
                double minscale = 180 / Math.PI * 60;   //  rad → min
                double txMin = mC_pTX[index] * minscale;
                double tyMin = mC_pTY[index] * minscale;
                double tzMin = mC_pTZ[index] * minscale;
                lPrismTXTYTZ = mFAL.mFZM.ConvertTXTYTZofCSHtoPrism(txMin, tyMin, tzMin, true);
                double compPTYforT45 = 0;
                double compPTYforPTX = 0;
                lPrismTXTYTZ[2] = mFAL.CompensateP45TZ(lPrismTXTYTZ[2], tyMin, tzMin, ref compPTYforT45);
                lPrismTXTYTZ[0] = mFAL.CompensateP45TX(lPrismTXTYTZ[0], tyMin, tzMin, ref compPTYforPTX);
                lPrismTXTYTZ[1] = lPrismTXTYTZ[1] - compPTYforT45 - compPTYforPTX;

                mPrism_pTX[index] = lPrismTXTYTZ[0] / minscale;   //  min → rad
                mPrism_pTY[index] = lPrismTXTYTZ[1] / minscale;
                mPrism_pTZ[index] = lPrismTXTYTZ[2] / minscale;

                mC_pX[index] = lTranslation.X;// - mFAL.mFZM.mZtoXst[1] * mC_pZ[index] + (mC_pY[index] + 4* mC_pZ[index])* mC_pX[index] /120000;   //  120000 -> 
                mC_pY[index] = lTranslation.Y;// - mFAL.mFZM.mZtoYst[1] * mC_pZ[index] - mFAL.mFZM.mXtoYst[1] * mC_pX[index] + mC_pTX[index] * 1.875134602 ; //  영상에서 위쪽으로 이동이 + 방향 되도록 조정함.

            }
            else
            {
                mC_pX[index] = 0;
                mC_pY[index] = 0;
                mC_pZ[index] = 0;
                mC_pTX[index] = 0;
                mC_pTY[index] = 0;
                mC_pTZ[index] = 0;

                mPrism_pTX[index] = 0;
                mPrism_pTY[index] = 0;
                mPrism_pTZ[index] = 0;
            }
            //if ((lTranslation.X == 0 && bSaveLostMarkFrame))
            //{
            //    DateTime dtNow = DateTime.Now;
            //    string filename = "C:\\CSHTest\\Result\\log\\Err" + index.ToString() + "_" + dtNow.ToString("ddHHmmss.fff") + ".bmp";
            //    mFAL.mSourceImg[iBuf].SaveImage(filename);
            //}
            foreach (int az in new int[] { 0, 4, 6, 8, 10 })
            {
                if (pts[az].X == 0 && pts[az].Y == 0)
                {
                    mC_pX[index] = 0;
                    mC_pY[index] = 0;
                    mC_pZ[index] = 0;
                    mC_pTX[index] = 0;
                    mC_pTY[index] = 0;
                    mC_pTZ[index] = 0;

                    mPrism_pTX[index] = 0;
                    mPrism_pTY[index] = 0;
                    mPrism_pTZ[index] = 0;
                    break;
                }
            }
            if (bPseudoOMM)
            {
                try
                {
                    //OpenCvSharp.Point2d[] lPseudoPts = mFAL.FineLeftOMM(index, iBuf);   //  기존 : 프레임별 검출
                    OpenCvSharp.Point2d[] lPseudoPts = mOmmRefPts;    //  R_T 기준 사용, 읽기 전용
                    if (lPseudoPts == null)
                        throw new InvalidOperationException("PseudoOMM reference not set");   //  기준 없음 → 검출 실패 처리 ( OMM 결과 0 )

                    //  FineLeftOMM 조기 리턴 (0,0) = OMM 경계 미검출
                    if (lPseudoPts[0].X == 0 && lPseudoPts[3].X == 0)
                        throw new InvalidOperationException("PseudoOMM edge not found");

                    //   Pixel 좌표 -> 여기서 절대좌표(um)를 추출해야 한다.
                    mPOMM_sX[index] = lPseudoPts[0].X;
                    mPOMM_sY[index] = lPseudoPts[0].Y;
                    mPOMM_tX[index] = lPseudoPts[3].X;
                    mPOMM_tY[index] = lPseudoPts[3].Y;

                    //  Fiducial 마크 정보 형태로 가공한 다음 Extract6Dmotion 으로 돌려서 값을 얻도록 한다.
                    //  단 너무 동떨어져있으므로, 초기치를 Fiducial 마크 중심쪽으로 Delta  이동시킨 후 계산했다가 다시 Delta 만큼 거꾸로 이동시킨다.
                    FAutoLearn.FZMath.Point2D[] lptsSide0 = new FAutoLearn.FZMath.Point2D[6];
                    FAutoLearn.FZMath.Point2D[] lptsTop0 = new FAutoLearn.FZMath.Point2D[6];
                    FAutoLearn.FZMath.Point2D[] lptsSide = new FAutoLearn.FZMath.Point2D[6];
                    FAutoLearn.FZMath.Point2D[] lptsTop = new FAutoLearn.FZMath.Point2D[6];
                    FAutoLearn.FZMath.Point2D lommTranslation = new FAutoLearn.FZMath.Point2D();
                    double POMM_rX0 = 0;
                    double POMM_rY0 = 0;
                    double POMM_rZ0 = 0;
                    double POMM_rTX0 = 0;
                    double POMM_rTY0 = 0;
                    double POMM_rTZ0 = 0;

                    //   상대좌표
                    double[] lxyzTxTyTz = mFAL.RelativeToPheudoOMM(
                    index,
                        allPts, //  N/S Mark on Side View and Tip View Pixel 좌표
                        lPseudoPts,
                        mC_pY[index],
                        mC_pZ[index]);

                    mPOMM_rX[index] = lommTranslation.X; //  Pixel
                    mPOMM_rY[index] = lommTranslation.Y; //  Pixel
                    
                    mPOMM_rX[index] += POMM_rX0 ;
                   //  
                   double[] rlxyzTxTyTz = mFAL.ABSPheudoOMM(index, lPseudoPts);

                    lptsSide0[0] = new FAutoLearn.FZMath.Point2D(390 - rlxyzTxTyTz[0] + 118.3639, mPOMM_sY[index]);   //  118.3639 = 2170um
                    lptsSide0[2] = new FAutoLearn.FZMath.Point2D(390 - rlxyzTxTyTz[0] - 118.3639, mPOMM_sY[index]);
                    lptsSide0[3] = new FAutoLearn.FZMath.Point2D(390 - rlxyzTxTyTz[0], mPOMM_sY[index] - 95 + 190);
                    lptsTop0[0] = new FAutoLearn.FZMath.Point2D(130 - rlxyzTxTyTz[0] + 520, mPOMM_tY[index]);
                    lptsTop0[1] = new FAutoLearn.FZMath.Point2D(130 - rlxyzTxTyTz[0], mPOMM_tY[index]);

                    mFAL.mFZM.Extract6DMotion(index, lptsTop0, lptsSide0, ref lommTranslation, ref POMM_rTZ0, ref POMM_rZ0, ref POMM_rTX0, ref POMM_rTY0, 0, 0, false);
                    POMM_rX0 = lommTranslation.X;
                    POMM_rY0 = lommTranslation.Y;

                    //  Absolute position of OMM
                    mPOMM_rX[index]  = 18.3333* POMM_rX0 ;
                    mPOMM_rY[index]  = 18.3333* POMM_rY0 ;
                    mPOMM_rZ[index]  = 18.3333* POMM_rZ0 ;
                    mPOMM_rTX[index] = 0;
                    mPOMM_rTY[index] = 0;
                    mPOMM_rTZ[index] = rlxyzTxTyTz[5];//radian
                    
                    //  OMM에 대한 Fiducial 의 상대좌표
                    mPOMM_X[index]  = mC_pX[index]  - POMM_rX0 ; //  Pixel
                    mPOMM_Y[index]  = mC_pY[index]  - POMM_rY0 ; //  Pixel
                    mPOMM_Z[index]  = mC_pZ[index]  - POMM_rZ0; //  Pixel
                    mPOMM_TX[index] = mC_pTX[index] - mPOMM_rTX[index];    //  Radian
                    mPOMM_TY[index] = mC_pTY[index] - mPOMM_rTY[index];    //  Radian
                    mPOMM_TZ[index] = mC_pTZ[index] - mPOMM_rTZ[index];    //  Radian

                    //  OMM 결과 영상 : 측정 중에는 영상에 찍힐 값만 보관하고, 영상은 R_V 저장 시 RenderOMMResultImage 로 생성
                    //  ( 기존 : 프레임마다 780x460 컬러 영상을 Clone 해서 보관 → 15000 프레임에 약 16GB, 페이지 파일 사용으로 멈춤 )
                    OMMDrawInfo di = new OMMDrawInfo();
                    di.sX = mPOMM_sX[index]; di.sY = mPOMM_sY[index];
                    di.tX = mPOMM_tX[index]; di.tY = mPOMM_tY[index];
                    di.fX = (sMR[0].pos.X + sMR[1].pos.X) / 2;
                    di.fY = (sMR[0].pos.Y + sMR[1].pos.Y) / 2;
                    di.rX = mPOMM_rX[index]; di.rY = mPOMM_rY[index]; di.rZ = mPOMM_rZ[index];
                    di.cX = mC_pX[index]; di.cY = mC_pY[index]; di.cZ = mC_pZ[index];
                    di.pX = mPOMM_X[index]; di.pY = mPOMM_Y[index]; di.pZ = mPOMM_Z[index];
                    di.Valid = true;
                    mOMMDraw[index] = di;

                    if (mOMMResultImg[index] != null)
                    {
                        mOMMResultImg[index].Dispose();
                        mOMMResultImg[index] = null;
                    }
                    //  0 번 프레임은 저장 시점에 mSourceImg[0] 이 다른 용도( MbufToCropMat 등 )로 덮어써질 수 있으므로 지금 생성해서 보관
                    if (index == 0)
                        mOMMResultImg[0] = RenderOMMResultImage(0);
                    mPseudoPtsOrg = lPseudoPts;   //  단일 프레임 표시(OFFLINE 마킹)용
                }
                catch (Exception)
                {
                    mPseudoPtsOrg = null;   //  실패 시 이전 프레임 좌표가 마킹되지 않도록
                    //  PseudoOMM 검출 실패 : Fiducial 결과(mC_p*)는 유지, POMM 결과만 0 → 전송 시 99999
                    mPOMM_sX[index] = 0;
                    mPOMM_sY[index] = 0;
                    mPOMM_tX[index] = 0;
                    mPOMM_tY[index] = 0;

                    mPOMM_rX[index] = 0;
                    mPOMM_rY[index] = 0;
                    mPOMM_rZ[index] = 0;
                    mPOMM_rTX[index] = 0;
                    mPOMM_rTY[index] = 0;
                    mPOMM_rTZ[index] = 0;

                    mPOMM_X[index] = 0;
                    mPOMM_Y[index] = 0;
                    mPOMM_Z[index] = 0;
                    mPOMM_TX[index] = 0;
                    mPOMM_TY[index] = 0;
                    mPOMM_TZ[index] = 0;
                    mOMMDraw[index].Valid = false;

                    if (mOMMResultImg[index] != null)
                    {
                        mOMMResultImg[index].Dispose();
                        mOMMResultImg[index] = null;
                    }
                }
            }
            return true;
        }

        //  PseudoOMM 기준 ( R_T 로 측정 / Load BMP 시 OmmRef 파일로 계산 ). null = 기준 없음 → OMM 결과 0 ( 전송 시 99999 )
        //  다음 R_T 까지 유지, R_T 실패 시 null
        public OpenCvSharp.Point2d[] mOmmRefPts = null;
        //  R_T 에서 찍은 영상 ( 1330x460, Ana 와 같은 형식 ) [0] Side, [1] Top 수평 성분, [2] Top 수직 성분
        public Mat[] mOmmRefImg = new Mat[3];
        public static readonly string[] OmmRefFileNames = { "OmmRef_Side.bmp", "OmmRef_TopH.bmp", "OmmRef_TopV.bmp" };

        public static bool IsOmmRefFile(string fileName)
        {
            return OmmRefFileNames.Contains(Path.GetFileName(fileName), StringComparer.OrdinalIgnoreCase);
        }

        public void ClearOmmReference()
        {
            mOmmRefPts = null;
            for (int k = 0; k < mOmmRefImg.Length; k++)
            {
                mOmmRefImg[k]?.Dispose();
                mOmmRefImg[k] = null;
            }
        }

        //  mainImgs : 780x460 Main 영상 [ Side, Top 수평, Top 수직 ]. 성공 시 기준 저장, 실패( 미검출 / 예외 ) 시 기준 없음
        public bool SetOmmReference(Mat[] mainImgs)
        {
            mOmmRefPts = null;
            try
            {
                OpenCvSharp.Point2d[] pts = mFAL.FineLeftOMM(mainImgs[0], mainImgs[1], mainImgs[2]);
                if (pts[0].X == 0 && pts[3].X == 0)     //  FineLeftOMM 조기 리턴 (0,0) = OMM 경계 미검출
                    return false;
                mOmmRefPts = pts;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        //  R_T 영상 저장 ( folder 끝에 \ 포함 ). 영상이 없으면 저장 안함
        public void SaveOmmReferenceImages(string folder)
        {
            for (int k = 0; k < mOmmRefImg.Length; k++)
            {
                if (mOmmRefImg[k] != null)
                    mOmmRefImg[k].SaveImage(folder + OmmRefFileNames[k]);
            }
        }

        public Mat[] mOMMResultImg = new Mat[15000];
        public void ClearOMMResultImages()
        {
            for (int i = 0; i < mOMMResultImg.Length; i++)
            {
                if (mOMMResultImg[i] != null)
                {
                    mOMMResultImg[i].Dispose();
                    mOMMResultImg[i] = null;
                }
            }
        }
        //  R_S 실시간 처리용 OMM 결과 영상 정보 ( 측정 시점 값 보관 → R_V 저장 시 동일한 영상 생성 )
        public struct OMMDrawInfo
        {
            public bool Valid;
            public double sX, sY, tX, tY;       //  OMM 좌표 Side / Top ( pixel )
            public double fX, fY;               //  Fiducial 중심 ( pixel )
            public double rX, rY, rZ;           //  OMM 절대좌표 ( um )
            public double cX, cY, cZ;           //  Fiducial 좌표 ( pixel )
            public double pX, pY, pZ;           //  OMM 기준 Fiducial 상대좌표 ( pixel )
        }
        public OMMDrawInfo[] mOMMDraw = new OMMDrawInfo[15000];

        //  새 측정 시작 시 이전 측정의 OMM 결과 영상/정보 제거 ( 메모리 반환, PseudoOMM 을 끈 측정에서 이전 영상이 저장되는 것 방지 )
        public void ResetOMMResults()
        {
            ClearOMMResultImages();
            Array.Clear(mOMMDraw, 0, mOMMDraw.Length);
        }

        //  Crop 된 영상(mSourceImg[index]) 에서 Crop 영역만 복사한 영상 ( Crop 영역 밖은 0 ) : CropImage 결과와 동일
        private Mat GetCroppedSourceImage(int index)
        {
            Mat src = mFAL.mSourceImg[index];
            Mat dst = new Mat(src.Rows, src.Cols, src.Type(), Scalar.All(0));
            for (int i = 0; i < 4; i++)
            {
                using (Mat s0 = src.SubMat(resultRoiRect[i]))
                using (Mat d0 = dst.SubMat(resultRoiRect[i]))
                    s0.CopyTo(d0);
            }
            return dst;
        }

        //  OMM 결과 영상 생성 ( 기존 StaticFineCOG 에서 만들던 영상과 동일 ). 정보가 없으면 null
        public Mat RenderOMMResultImage(int index)
        {
            if (index < 0 || index >= mOMMDraw.Length || !mOMMDraw[index].Valid || mFAL.mSourceImg[index] == null)
                return null;

            OMMDrawInfo d = mOMMDraw[index];
            Mat resImg = new Mat();
            using (Mat gray = GetCroppedSourceImage(index))
                Cv2.CvtColor(gray, resImg, ColorConversionCodes.GRAY2BGR);

            int sx = (int)Math.Round(d.sX);
            int sy = (int)Math.Round(d.sY);
            Cv2.Line(resImg, new Point(sx - 3, sy), new Point(sx + 3, sy), Scalar.White, 1);
            Cv2.Line(resImg, new Point(sx, sy - 3), new Point(sx, sy + 3), Scalar.White, 1);

            int tx = (int)Math.Round(d.tX);
            int ty = (int)Math.Round(d.tY);
            Cv2.Line(resImg, new Point(tx - 3, ty), new Point(tx + 3, ty), Scalar.White, 1);
            Cv2.Line(resImg, new Point(tx, ty - 3), new Point(tx, ty + 3), Scalar.White, 1);

            int fx = (int)Math.Round(d.fX);
            int fy = (int)Math.Round(d.fY);
            Cv2.Line(resImg, new Point(fx - 3, fy), new Point(fx + 3, fy), Scalar.White, 1);
            Cv2.Line(resImg, new Point(fx, fy - 3), new Point(fx, fy + 3), Scalar.White, 1);

            string text = string.Format("(X,Y)_side : ( {0:F3} , {1:F3} )px", d.sX, d.sY);
            string text2 = string.Format("(X,Y)_top : ( {0:F3} , {1:F3} )px", d.tX, d.tY);
            string text3 = string.Format("(X,Y)_fid : ( {0:F3} , {1:F3} )px", d.fX, d.fY);
            string text4 = string.Format("(X,Y,Z)_AbsRef : ( {0:F3} , {1:F3} , {2:F3} )um", d.rX, d.rY, d.rZ);
            string text5 = string.Format("(X,Y,Z)_fid : ( {0:F3} , {1:F3} , {2:F3} )um", d.cX * 18.3333, d.cY * 18.3333, d.cZ * 18.3333);
            string text6 = string.Format("(X,Y,Z)_fid_Ref : ( {0:F3} , {1:F3} , {2:F3} )um", d.pX * 18.3333, d.pY * 18.3333, d.pZ * 18.3333);

            Cv2.PutText(resImg, text, new Point(5, 16), HersheyFonts.HersheySimplex, 0.4, Scalar.Red, 1, LineTypes.AntiAlias);
            Cv2.PutText(resImg, text2, new Point(5, 32), HersheyFonts.HersheySimplex, 0.4, Scalar.Red, 1, LineTypes.AntiAlias);
            Cv2.PutText(resImg, text3, new Point(5, 48), HersheyFonts.HersheySimplex, 0.4, Scalar.Red, 1, LineTypes.AntiAlias);
            Cv2.PutText(resImg, text4, new Point(5, 64), HersheyFonts.HersheySimplex, 0.4, Scalar.Red, 1, LineTypes.AntiAlias);
            Cv2.PutText(resImg, text5, new Point(5, 80), HersheyFonts.HersheySimplex, 0.4, Scalar.Red, 1, LineTypes.AntiAlias);
            Cv2.PutText(resImg, text6, new Point(5, 96), HersheyFonts.HersheySimplex, 0.4, Scalar.Red, 1, LineTypes.AntiAlias);
            return resImg;
        }

        //  R_S 측정 영상 저장 : Grab 시 이미 Crop 해 둔 mSourceImg[index] / mSourceImg2[index] 를 사용
        //  ( SaveGrabbedImage 는 milCommonImageGrab[index % 10000] 을 다시 읽어서 10000 프레임 초과 시 다른 프레임이 저장되고,
        //    작업용으로 mSourceImg[0] 을 덮어쓴다. 저장 결과 영상 형식은 SaveGrabbedImage 와 동일 )
        //  저장용 합성 영상 ( 메인 + 보조마크 ). 크롭 영상이 없는 Frame 은 null ( SaveGrabbedImage 로 처리 )
        //  mSourceImg 를 읽기만 하므로 여러 스레드에서 동시에 호출 가능
        public Mat ComposeTriggeredImage(int index)
        {
            if (index < 0 || index >= mFAL.mSourceImg.Length || mFAL.mSourceImg[index] == null || mFAL.mSourceImg2[index] == null)
                return null;

            Mat src1 = mFAL.mSourceImg[index];
            Mat src2 = mFAL.mSourceImg2[index];
            Mat ImgSum = new Mat(src1.Height, src1.Width + src2.Width, src1.Type(), Scalar.Black);
            for (int i = 0; i < 4; i++)
            {
                using (Mat s0 = src1.SubMat(resultRoiRect[i]))
                using (Mat d0 = ImgSum.SubMat(resultRoiRect[i]))
                    s0.CopyTo(d0);
            }
            foreach (Rect r in new Rect[] { SourceImg2Up, SourceImg2Lo })
            {
                using (Mat s0 = src2.SubMat(r))
                using (Mat d0 = ImgSum.SubMat(new Rect(src1.Width + r.X, r.Y, r.Width, r.Height)))
                    s0.CopyTo(d0);
            }
            return ImgSum;
        }

        public void SaveTriggeredImage(int index, string FullbmpName)
        {
            using (Mat ImgSum = ComposeTriggeredImage(index))
            {
                if (ImgSum == null)
                {
                    SaveGrabbedImage(index, FullbmpName);
                    return;
                }
                ImgSum.SaveImage(FullbmpName);
            }
        }

        //  여러 Frame 저장 : 크롭 영상이 있는 Frame 은 4개 스레드로 동시 저장 ( SSD 기준 약 40% 단축 )
        //  크롭 영상이 없는 Frame 은 SaveGrabbedImage 가 공유 버퍼( mSourceImg[0] )를 쓰므로 동시 저장이 끝난 뒤 한 장씩 저장
        public void SaveTriggeredImages(int count, Func<int, string> fileNameOf)
        {
            var grabbedOnly = new System.Collections.Concurrent.ConcurrentBag<int>();

            Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, index =>
            {
                using (Mat ImgSum = ComposeTriggeredImage(index))
                {
                    if (ImgSum == null)
                        grabbedOnly.Add(index);
                    else
                        ImgSum.SaveImage(fileNameOf(index));
                }
            });

            foreach (int index in grabbedOnly.OrderBy(i => i))
                SaveGrabbedImage(index, fileNameOf(index));
        }

        public FAutoLearn.FZMath.Point2D[][] mMarkPosRes = new FAutoLearn.FZMath.Point2D[5][];

        bool bSaveLostMarkFrame = false;
        public bool bPrismCoordinateSystem = false;
        public void SetSaveLostMarkFrame(bool which)
        {
            bSaveLostMarkFrame = which;
        }
        public void ClearSaveLostMarkFrame()
        {
            bSaveLostMarkFrame = false;
        }
        public void PointTo6DMotion(int index, System.Drawing.Point[] pts)
        {
            //  표준마크위치를 받아서 처리하므로 CropGap 을 적용할 필요가 없다.

            FAutoLearn.FZMath.Point2D[] ptsTop = new FAutoLearn.FZMath.Point2D[2];
            FAutoLearn.FZMath.Point2D[] ptsSide = new FAutoLearn.FZMath.Point2D[4];
            FAutoLearn.FZMath.Point2D lTranslation = new FAutoLearn.FZMath.Point2D();

            ptsTop[0] = new FAutoLearn.FZMath.Point2D(pts[3].X, pts[3].Y);
            ptsTop[1] = new FAutoLearn.FZMath.Point2D(pts[4].X, pts[4].Y);

            ptsSide[0] = new FAutoLearn.FZMath.Point2D(pts[0].X, pts[0].Y);
            ptsSide[2] = new FAutoLearn.FZMath.Point2D(pts[1].X, pts[1].Y);
            ptsSide[3] = new FAutoLearn.FZMath.Point2D(pts[2].X, pts[2].Y);
            if (pts[5].X != 0)
            {
                ptsSide[3].X = (pts[2].X + pts[3].X) / 2;
                ptsSide[3].Y = (pts[2].Y + pts[3].Y) / 2;
                ptsTop[0] = new FAutoLearn.FZMath.Point2D(pts[4].X, pts[4].Y);
                ptsTop[1] = new FAutoLearn.FZMath.Point2D(pts[5].X, pts[5].Y);
            }

            //241206 YLUT 적용 제거
            //mFAL.ApplyYLUT(ref ptsSide[0].Y, ref ptsSide[2].Y, ref ptsSide[3].Y);

            if (index < 0)
                mFAL.mFZM.Extract6DMotion(-1, ptsTop, ptsSide, ref lTranslation, ref mC_pTZ[0], ref mC_pZ[0], ref mC_pTX[0], ref mC_pTY[0], 0, 0);
            else
            {
                // ApplyY1Y2Y3LUT() 와 Extract6DMotion() 는 항상 Pair
                //mFAL.ApplyY1Y2Y3LUT(ref ptsSide[0].Y, ref ptsSide[2].Y, ref ptsSide[3].Y);
                mFAL.mFZM.Extract6DMotion(index, ptsTop, ptsSide, ref lTranslation, ref mC_pTZ[index], ref mC_pZ[index], ref mC_pTX[index], ref mC_pTY[index], 0, 0, false);
                mC_pX[index] = lTranslation.X;// - mFAL.mFZM.mZtoXst[1] * mC_pZ[index];
                mC_pY[index] = lTranslation.Y;// - mFAL.mFZM.mZtoYst[1] * mC_pZ[index]; //  영상에서 위쪽으로 이동이 + 방향 되도록 조정함.
            }
        }
        public void PointTo6DMotion(int index, FAutoLearn.FZMath.Point2D[] pts)
        {
            //  측정값을 받아서 처리하므로 CropGap 을 적용해야 한다.

            FAutoLearn.FZMath.Point2D[] ptsTop = new FAutoLearn.FZMath.Point2D[2];
            FAutoLearn.FZMath.Point2D[] ptsSide = new FAutoLearn.FZMath.Point2D[4];
            FAutoLearn.FZMath.Point2D lTranslation = new FAutoLearn.FZMath.Point2D();

            ptsTop[0] = new FAutoLearn.FZMath.Point2D(pts[3].X, pts[3].Y);
            ptsTop[1] = new FAutoLearn.FZMath.Point2D(pts[4].X, pts[4].Y);

            ptsSide[0] = new FAutoLearn.FZMath.Point2D(pts[0].X, pts[0].Y);
            ptsSide[2] = new FAutoLearn.FZMath.Point2D(pts[1].X, pts[1].Y);
            ptsSide[3] = new FAutoLearn.FZMath.Point2D(pts[2].X, pts[2].Y);

            //241206 YLUT 적용 제거
            // mFAL.ApplyYLUT(ref ptsSide[0].Y, ref ptsSide[2].Y, ref ptsSide[3].Y);   //  실측치 기준으로 CropGap 적용 없이 YLUT 가 저장 되어있어야 한다.

            if (index < 0)
            {
                mFAL.mFZM.Extract6DMotion(-1, ptsTop, ptsSide, ref lTranslation, ref mC_pTZ[0], ref mC_pZ[0], ref mC_pTX[0], ref mC_pTY[0], 0, 0);
            }
            else
            {
                // ApplyY1Y2Y3LUT() 와 Extract6DMotion() 는 항상 Pair
                //mFAL.ApplyY1Y2Y3LUT(ref ptsSide[0].Y, ref ptsSide[2].Y, ref ptsSide[3].Y);
                mFAL.mFZM.Extract6DMotion(index, ptsTop, ptsSide, ref lTranslation, ref mC_pTZ[index], ref mC_pZ[index], ref mC_pTX[index], ref mC_pTY[index], 0, 0);
                mC_pX[index] = lTranslation.X;// - mFAL.mFZM.mZtoXst[1] * mC_pZ[index];
                mC_pY[index] = lTranslation.Y;// - mFAL.mFZM.mZtoYst[1] * mC_pZ[index]; //  영상에서 위쪽으로 이동이 + 방향 되도록 조정함.
            }

        }
        public bool FineMTF(bool IsFirst, int index, int iBuf, bool IsShowBox = false, bool need6D = true)
        {

            FAutoLearn.FAutoLearn.sMarkResult[] sMR = new FAutoLearn.FAutoLearn.sMarkResult[12];

            for (int i = 0; i < 12; i++)
                sMR[i] = new FAutoLearn.FAutoLearn.sMarkResult();

            long Nfound = 0;

            int lModelScale = mFAL.mFidMarkSide[0].MScale;

            MIL.MbufGet2d(milCommonImageGrab[index % MAX_TRGGRAB_COUNT], 0, 0, nSizeX, nSizeY, p_Value[iBuf]);
            mFAL.mSourceImg[iBuf] = new Mat(nSizeY, nSizeX, MatType.CV_8UC1, p_Value[iBuf]);
            Mat scaledImg = new Mat();
            Cv2.Resize(mFAL.mSourceImg[iBuf], scaledImg, new OpenCvSharp.Size((int)(nSizeX / lModelScale), (int)(nSizeY / lModelScale)), 1.0 / lModelScale, 1.0 / lModelScale, InterpolationFlags.Area);
            scaledImg.GetArray(out mFAL.q_Value[iBuf]);

            OpenCvSharp.Point[] markPos = mFAL.FineMTF(IsFirst, index, ref sMR, ref Nfound, false, iBuf);
            //if (index == 0)
            //{
                for (int i = 0; i < 12; i++)
                {
                    m_sMR[i] = new FAutoLearn.FAutoLearn.sMarkResult();
                    m_sMR[i] = sMR[i];
                    mBufMTF[i][index] = sMR[i].mMTF;
                }
            //}

            if (IsShowBox)
            {
                for (int i = 0; i < markPos.Length; i++)
                    DrawDCBox(new System.Drawing.Point(markPos[i].X * lModelScale, markPos[i].Y * lModelScale), new System.Drawing.Point((markPos[i].X + sMR[i].mSize.Width) * lModelScale, (markPos[i].Y + +sMR[i].mSize.Height) * lModelScale), Brushes.Magenta);

            }

            return true;
        }
        public string CheckResultFolder()
        {
            DateTime dt = DateTime.Now;
            string resDirectory = "C:\\CSHTest\\Data\\" + dt.Year + "\\" + dt.Month + "\\" + dt.Day + "\\";
            if (!Directory.Exists(resDirectory))
                Directory.CreateDirectory(resDirectory);
            return resDirectory;
        }


        public void SwapPoint(ref System.Drawing.Point pA, ref System.Drawing.Point pB )
        {
            try
            {
                System.Drawing.Point tmp = new System.Drawing.Point();
                tmp.X = pA.X;
                tmp.Y = pA.Y;
                pA.X = pB.X;
                pA.Y = pB.Y;
                pB.X = tmp.X;
                pB.Y = tmp.Y;
            }
            catch(Exception ex)
            { MessageBox.Show(ex.ToString()); }
       
        }



        //////////////////////////////////////////////////////////////////////
        //////////////////////////////////////////////////////////////////////
        //////////////////////////////////////////////////////////////////////


        ////////////////////////////////////////////////
        ////////////////////////////////////////////////
        ////////////////////////////////////////////////

        public int[] mYtoPXoffset = new int[2] { 1000, 1000 };
        public int mPitchWidth = 261;

        public void ResetYtoPXoffset()
        {
            mYtoPXoffset[0] = 1000;
            mYtoPXoffset[1] = 1000;
        }


        public bool Process_VisionGrab(int testItem, int GrabCount, ref int grabbedcount)
        {
            if (!Process_VisionGrabWait())
            {
                return false;
            }
            m_bProcess_Vision = true;
            int n = 0;

            long l_dEndTime = 0;
            SupremeTimer.QueryPerformanceCounter(ref l_dEndTime);

            if (IsLiveA == true)
            {
                HaltA();
            }
            switch (testItem)
            {
                case 5:
                case 0:
                    for (n = 0; n < GrabCount; n++)
                    {
                        GrabA_User(n);
                        SupremeTimer.QueryPerformanceCounter(ref GrabT1[n]);
                    }
                    break;
                case 1:
                case 2:
                case 3:
                case 4:
                    for (n = 0; n < GrabCount; n++)
                    {
                        GrabA_User(n);
                        SupremeTimer.QueryPerformanceCounter(ref GrabT1[n]);

                        if (uTimer.Enabled == false)
                            break;
                    }
                    break;
            }

            FPS = n / ((GrabT1[n - 1] - GrabT1[0]) / (double)mTimerFrequency);
            grabbedcount = n;
            switch (testItem)
            {
                case 5:
                case 1:
                    dAFZM_FrameCount = n;
                    dAF_FrameCount = n;
                    dZoom_FrameCount = n;
                    break;
                case 2:
                case 3:
                case 4:
                    dAFZM_FrameCount = n;
                    break;
                default: break;
            }
            m_bProcess_Vision = false;
            return true;
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public bool Process_VisionGrabWait()
        {
            for (int i = 0; i < 350; i++)  // 7초
            {
                Thread.Sleep(10);
                if (m_bProcess_Vision == false)
                    break;
            }
            if (m_bProcess_Vision == true)
                return false;
            return true;
        }
        //------------------------------------------------------------------------------------------------------------------------------------------------
        public void ForceCPXY(int n, ref double[] tx, ref double[] ty, ref double[] x, ref double[] y)
        {
            for (int j = 0; j < 4; j++)
            {
                //mC_pX[j, n] = x[j];
                //mC_pY[j, n] = y[j];
                //if ( j<2)
                //{
                //    mC_pTX[j, n] = tx[j];
                //    mC_pTY[j, n] = ty[j];
                //}
            }
        }

        //------------------------------------------------------------------------------------------------------------------------------------------------
        public bool CalcStroke(int i, ref double[] stroke)  //  Unit of the results : minute
        {
            int k = 0;
            try
            {
                for (k = 0; k < 2; k++)
                {
                    //if (mC_pX[k, i] == 0)
                    //    stroke[k] = 0;
                    //else
                    //    stroke[k] = 11.0 * mMScaleS[0] * (mC_pX[k, i] - mC_pX[k, 0]); //  Left L, L2
                }
            }
            catch(Exception e)
            {
                MessageBox.Show(e + " at k=" + k.ToString() + " i=" + i.ToString());
            }
            return true;
        }


        public dLine Linefitting(dPoint[] data, int dataSize)
        {
            dLine rtnLine;
            double SUMx = 0; //sum of x values
            double SUMy = 0; //sum of y values
            double SUMxy = 0; //sum of x * y
            double SUMxx = 0; //sum of x^2 
            double slope = 0; //slope of regression line
            double y_intercept = 0; //y intercept of regression line 
            double AVGy = 0; //mean of y
            double AVGx = 0; //mean of x

            //calculate various sums 
            for (int i = 0; i < dataSize; i++)
            {
                SUMx = SUMx + data[i].x;
                SUMy = SUMy + data[i].y;
                SUMxy = SUMxy + data[i].x * data[i].y;
                SUMxx = SUMxx + data[i].x * data[i].x;
            }

            //calculate the means of x and y
            AVGy = SUMy / dataSize;
            AVGx = SUMx / dataSize;

            //slope or a1
            slope = (dataSize * SUMxy - SUMx * SUMy) / (dataSize * SUMxx - SUMx * SUMx);

            //y itercept or a0
            y_intercept = AVGy - slope * AVGx;

            rtnLine.dSlope = slope;
            rtnLine.dYintercept = y_intercept;

            return rtnLine;
        }

        void ConfigExternalTrigger()
        {
            //MIL_ID MilBuffer = MIL.MbufAlloc2d(milSystem, MIL.MdigInquire(milDigitizer, MIL.M_SIZE_X, MIL.M_NULL), MIL.MdigInquire(milDigitizer, MIL.M_SIZE_Y, MIL.M_NULL), 8 + MIL.M_UNSIGNED, MIL.M_IMAGE + MIL.M_GRAB + MIL.M_DISP, MIL.M_NULL); // 프레임 저장 버퍼

            //MIL_ID MilDisplay = MIL.MdispAlloc(milSystem, MIL.M_DEFAULT, "M_DEFAULT", MIL.M_DEFAULT, MIL.M_NULL); // 프레임 표시 디스플레이

            //MIL.MdispSelect(MilDisplay, MilBuffer); // 디스플레이에서 표시할 버퍼

            // System control



            //MIL.MdigControl(milDigitizer, MIL.M_GRAB_TRIGGER_SOURCE, MIL.M_AUX_IO4); // 실제 Grab에서 사용 될 Trigger Source
            MIL.MdigControl(milDigitizer, MIL.M_GRAB_TRIGGER_SOURCE, MIL.M_TIMER1); // 실제 Grab에서 사용 될 Trigger Source
            MIL.MdigControl(milDigitizer, MIL.M_GRAB_TRIGGER_STATE, MIL.M_ENABLE);  // Grab Trigger 활성화
            MIL.MdigControl(milDigitizer, MIL.M_IO_MODE + MIL.M_AUX_IO4, MIL.M_INPUT);  // M_AUX_IO8 의 용도 IN 설정
            MIL.MdigControl(milDigitizer, MIL.M_IO_MODE + MIL.M_AUX_IO7, MIL.M_OUTPUT); // M_AUX_IO9 의 용도 OUT 설정
            MIL.MdigControl(milDigitizer, MIL.M_TIMER_STATE + MIL.M_TIMER1, MIL.M_ENABLE);  // Gab Trigger 에서 사용한 M_TIMER1 을 활성화
            //MIL.MdigControl(milDigitizer, MIL.M_TIMER_DURATION + MIL.M_TIMER1, 100000000); // nsec 단위로 M_TIMER1 의 활성화시간 설정
            //MIL.MdigControl(milDigitizer, MIL.M_TIMER_DELAY + MIL.M_TIMER1, 1000000);       // nsec 단위로 M_TIMER1 의 비활성화시간 설정
            MIL.MdigControl(milDigitizer, MIL.M_TIMER_TRIGGER_SOURCE + MIL.M_TIMER1, MIL.M_AUX_IO4); // M_TIMER1 의 작동 소스를 M_AUX_IO4 로 설정
            MIL.MdigControl(milDigitizer, MIL.M_IO_SOURCE + MIL.M_AUX_IO7, MIL.M_TIMER1); // M_TIMER1 의 OUTPUT을 M_AUX_IO9 으로 설정




            //	dud

            //MIL.MdigGrabContinuous(MilDigitizer, MilBuffer); // 연속 그랩 실시, MdigGrab() 적용 가능
            //MIL.MdigHalt(MilDigitizer); // 그랩 정지하여 프레임 획득
            //MIL.MdispFree(MilDisplay);
            //MIL.MbufFree(MilBuffer);
            //MIL.MdigFree(MilDigitizer);
            //MIL.MsysFree(MilSystem);
            //MIL.MappFree(MilApplication);

        }

        public class HookDataStruct
        {
            public MIL_ID MilDigitizer;
            public MIL_ID MilImageDisp;
            public int ProcessedImageCount;
        };
        //static int mTrgGrabCount = 0;
        private const int STRING_LENGTH_MAX = 20;
        private const int STRING_POS_X = 5;
        private const int STRING_POS_Y = 3;
        public int mTargetTriggerCount = 0;
        public int mRequestedTriggerCount = 0;
        public static long[] mGrabTiming = new long[15000];
        public static DateTime mTriggerDateTime = new DateTime();
        public double[] mGrabAbsTiming = new double[15000];
        public static long mLastGrabTiming = 0;
        public static double[] mGrabHwTime = new double[15000];     //  프레임별 보드 Time Stamp ( sec, MIL M_TIME_STAMP ). 미지원 / 조회 실패 시 0
        static long mTriggerDateQpc = 0;                            //  mTriggerDateTime 과 같은 시점의 QPC ( PC 타이머 → 시각 변환용 )
        public string mTriggerSummary = "";                         //  트리거 수신 요약 한 줄 ( F_Manage 에서 로그 / 파일로 남김 )
        public static int mTriggeredFrameCount = 0;
        public static int mStaticRequestedFrameCount = 0;

        public int GetTriggeredframeCount()
        {
            return mTriggeredFrameCount;
        }
        public void SetTriggeredframeCount(int cnt)
        {
            mTriggeredFrameCount = cnt;
        }

        //int mNumImageFromTrigger = 0;
        static MIL_INT ProcessingFunction(MIL_INT HookType, MIL_ID HookId, IntPtr HookDataPtr)
        {
            //  최대 프레임 개수 넘어가면 자동으로 앞쪽 프레임은 삭제됨
            if (mTriggeredFrameCount >= mStaticRequestedFrameCount)
                return 0;

            MIL_ID ModifiedBufferId = MIL.M_NULL;

            //// this is how to check if the user data is null, the IntPtr class
            //// contains a member, Zero, which exists solely for this purpose
            //if (!IntPtr.Zero.Equals(HookDataPtr))
            //{
            //    // get the handle to the DigHookUserData object back from the IntPtr
            //    // get a reference to the DigHookUserData object
            //    //GCHandle hUserData = GCHandle.FromIntPtr(HookDataPtr);
            //    //HookDataStruct UserData = hUserData.Target as HookDataStruct;
            //    //int fIndex = UserData.ProcessedImageCount;

            //    // Retrieve the MIL_ID of the grabbed buffer.
            //    MIL.MdigGetHookInfo(HookId, MIL.M_MODIFIED_BUFFER + MIL.M_BUFFER_ID, ref ModifiedBufferId);

            //    Task.Run(()=>MIL.MimResize(ModifiedBufferId, milCommonImageResize[mTriggeredFrameCount], mModelScale, mModelScale, MIL.M_DEFAULT));

            //    //  영상에 프레임번호 써주기
            //    //  MIL.MgraText(MIL.M_DEFAULT, ModifiedBufferId, STRING_POS_X, STRING_POS_Y, String.Format("{0}", mTriggeredFrameCount));

            //    SupremeTimer.QueryPerformanceCounter(ref mGrabTiming[mTriggeredFrameCount]);
            //    mLastGrabTiming = mGrabTiming[mTriggeredFrameCount];

            //    //UserData.ProcessedImageCount++;

            //    mTriggeredFrameCount++;
            //}

            //MIL.MdigGetHookInfo(HookId, MIL.M_MODIFIED_BUFFER + MIL.M_BUFFER_ID, ref ModifiedBufferId);
            //int fCnt = mTriggeredFrameCount;

            //MIL_ID mbId = ModifiedBufferId;
            //Task.Run(() => MIL.MimResize(mbId, milCommonImageResize[fCnt % 10000], mModelScale, mModelScale, MIL.M_DEFAULT));

            //  M_MODIFIED_BUFFER_HOOK_MODE = M_SINGLE_THREAD : 이 Hook 은 Grab 순서대로 하나씩 호출된다. ( 아래 1) ~ 3) 은 M_MULTI_THREAD 사용 시 필요했던 보호로, 그대로 유지 )
            //  1) 프레임 번호는 Interlocked 로 원자적으로 확보 → 두 Hook 이 같은 프레임 버퍼를 동시에 Crop 하지 않음
            //     ( 기존 : 같은 번호를 동시에 Crop → PseudoOMM 사용 시 AccessViolation / Heap 손상 )
            //  2) MIL 호출(MbufGet2d) 은 lock 밖에서 수행 → lock 을 잡은 채 MIL 을 호출하면 MdigProcess(M_STOP) 과 교착 가능
            //  3) mTriggeredFrameCount 는 "앞에서부터 연속으로 Crop 완료된 프레임 수" 로 유지
            //     ( BackgroundResizeSourceImg 는 이 값 미만 프레임만 처리 )
            int idx = Interlocked.Increment(ref mClaimedFrameCount) - 1;
            if (idx >= mStaticRequestedFrameCount)
                return 0;

            long grabTime = 0;
            SupremeTimer.QueryPerformanceCounter(ref grabTime);
            mGrabTiming[idx % 15000] = grabTime;
            mLastGrabTiming = grabTime;

            //  보드가 기록한 Grab 시각 ( PC 부하 / Hook 호출 지연의 영향 없음 ). 미지원 시 0 유지 ( MIL 오류 출력은 M_PRINT_DISABLE )
            double hwTime = 0;
            try { MIL.MdigGetHookInfo(HookId, MIL.M_TIME_STAMP, ref hwTime); }
            catch { hwTime = 0; }
            mGrabHwTime[idx % 15000] = hwTime;

            AddImageToQueue(idx);

            lock (mProcessingLock)
            {
                mFrameCropDone[idx % 15000] = true;
                while (mTriggeredFrameCount < mStaticRequestedFrameCount && mFrameCropDone[mTriggeredFrameCount % 15000])
                    mTriggeredFrameCount++;
            }

            return 0;
        }
        private static readonly object mProcessingLock = new object();
        private static int mClaimedFrameCount = 0;                      //  Hook 이 확보한 프레임 번호 ( 다음 번호 )
        private static bool[] mFrameCropDone = new bool[15000];         //  프레임별 Crop 완료 여부

        public DateTime GetLastTriggerTime()
        {
            return mTriggerDateTime;
        }

        public bool mExternalTriggerOrg = false;
        public bool mTriggerGrabFinish = false;
        public string mGrabTimingSaveErrMsg = "";   //  GrabTiming 파일 저장 실패 메시지 ( 없으면 "" )
        //HookDataStruct UserHookData;
        //GCHandle hUserData;
        //MIL_DIG_HOOK_FUNCTION_PTR ProcessingFunctionPtr;
        //GCHandle hUserData;
        //MIL_DIG_HOOK_FUNCTION_PTR ProcessingFunctionPtr = null;
        public long mCurTime = 0;
        public long mBeforeTime = 0;
        public long mAfterTime = 0;

        public void ForceTriggerTime()
        {
            mTriggerDateTime = DateTime.Now;
        }

        public long ExternalTriggerOrgTmp(ref double fperSec, ref int frameCount)
        {
            mTriggerDateTime = DateTime.Now;

            mTriggerGrabFinish = true;

            int ProcessFrameCount = mTriggeredFrameCount;
            if (ProcessFrameCount > 0)
                //dAFZM_FrameCount = (int)ProcessFrameCount;
                dAFZM_FrameCount = mTriggeredFrameCount;//

            //if (dAFZM_FrameCount > MAX_TRGGRAB_COUNT)
            //    dAFZM_FrameCount = MAX_TRGGRAB_COUNT;

            for ( int i=0; i< mTriggeredFrameCount; i++)
                GrabB(i);

            fperSec = 1000;
            //MessageBox.Show(ProcessFrameCount.ToString() + " frames grabbed at " + ProcessFrameRate.ToString("F1") + " frames/sec " + (1000.0 / ProcessFrameRate).ToString("f3") + " ms/frame).");
            //StreamWriter wr = new StreamWriter("GrabTiming.csv");
            SupremeTimer.QueryPerformanceCounter(ref mGrabTiming[0]);

            for (int i = 0; i < ProcessFrameCount; i++)
                mGrabAbsTiming[i] = mGrabTiming[0] + i*0.001;

            mBeforeTime = mGrabTiming[0];
            //frameCount = (int)ProcessFrameCount;
            frameCount = mTriggeredFrameCount;
            mExternalTriggerOrg = false;
            return mCurTime;
        }

        public long ExternalTriggerOrg(ref double fperSec, ref int frameCount)
        {
            //mMatroxMsg = "Target Frame Count to Grab = " + mTargetTriggerCount.ToString() + "\r\n";

            mGrabTiming = new long[15000];
            Array.Clear(mGrabHwTime, 0, mGrabHwTime.Length);
            mTriggerSummary = "";


            mExternalTriggerOrg = true;

            HookDataStruct UserHookData = new HookDataStruct();
            UserHookData.MilDigitizer = milDigitizer;
            UserHookData.MilImageDisp = milImageDisp;
            UserHookData.ProcessedImageCount = 0;
            GCHandle hUserData = GCHandle.Alloc(UserHookData);
            MIL_DIG_HOOK_FUNCTION_PTR ProcessingFunctionPtr = new MIL_DIG_HOOK_FUNCTION_PTR(ProcessingFunction);

            //////////////////////////////////////////////////////////
            //////////////////////////////////////////////////////////
            //   MdigGrabContinuous() 으로 Trigger image 확인목적 -> 확인 완료
            //MIL.MbufClear(milImageDisp, MIL.M_COLOR_BLACK);
            //MIL.MdispSelect(milDisplay, milImageDisp);
            //MIL.MdigGrabContinuous(milDigitizer, milImageDisp);
            //////////////////////////////////////////////////////////
            //////////////////////////////////////////////////////////

            //////////////////////////////////////////////////////////
            //////////////////////////////////////////////////////////
            // 연속저장 목적
            //  ProcessingFunctionPtr 내부에서 아무것도 안해도 저장은 됨.
            //mTrgGrabCount = 0;

            //  Clear mGrabTiming[]
            //for (int i = 0; i < mGrabTiming.Length; i++)
            //    mGrabTiming[i] = 0;
            SupremeTimer.QueryPerformanceFrequency(ref lTimerFrequency);

            mLastGrabTiming = 0;

            //  200 프레임 이하로 측정하는 경우의 Timeout 시간
            mWaitLimitForNextTriggerSec = mWaitLimitForNextTrigger / 1000.0;
            //  200 프레임 초과로 측정하는 경우의 Timeout 시간은 
            //  200 ~ 800 frame 은 40msec
            //  800 ~ frame 은 12msec

            mTriggerDateTime = DateTime.Now;
            SupremeTimer.QueryPerformanceCounter(ref mTriggerDateQpc);

            mTriggerGrabFinish = false;

            ////////////////////////////////////////////////////
            //SupremeTimer.QueryPerformanceCounter(ref mBeforeTime);
            ////////////////////////////////////////////////////
            while (mRequestedTriggerCount == 0)
            {
                if (mAbort)
                {
                    //mAbort = false;
                    SupremeTimer.QueryPerformanceCounter(ref mCurTime);
                    mTriggerGrabFinish = true;
                    mExternalTriggerOrg = false;
                    mRequestedTriggerCount = 0;
                    frameCount = 0;
                    return mCurTime;
                }
                Thread.Sleep(10);
            }

            //  이전 측정의 백그라운드 영상처리가 남아 있으면 중단시킨 후 시작 ( 새 Grab 버퍼와 동시 접근 방지 )
            if (!idleBackgroundResizeSourceImg)
            {
                mCancelBackground = true;
                int waitStart = Environment.TickCount;
                while (!idleBackgroundResizeSourceImg && Environment.TickCount - waitStart < 5000)
                    Thread.Sleep(1);
            }
            mCancelBackground = false;
            ResetOMMResults();  //  이전 측정의 OMM 결과 영상/정보 제거

            lock (mProcessingLock)
            {
                Array.Clear(mFrameCropDone, 0, mFrameCropDone.Length);
                mClaimedFrameCount = 0;
                mTriggeredFrameCount = 0;
            }
            MIL_INT ProcessFrameCount = 0;
            double ProcessFrameRate = 0;

            mTrgBufLength = mRequestedTriggerCount;
            mTargetTriggerCount = mRequestedTriggerCount;
            mStaticRequestedFrameCount = mRequestedTriggerCount;
            //AckSignal(1, true);
            //Thread.Sleep(100);

            //if (mRequestedTriggerCount == 3900)
            //    mTriggeredFrameCount = 0;

            //StandbyTrigger();
            //  Grab 중에는 Blocking Gen2 GC 를 피해서 Hook 이 오래 멈추지 않도록 한다.
            System.Runtime.GCLatencyMode oldGcMode = System.Runtime.GCSettings.LatencyMode;
            System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency;
            idleBackgroundResizeSourceImg = false;  //  Task 가 시작되기 전에 F_Manage 가 완료로 오인하지 않도록 미리 설정
            Task.Run(() => BackgroundResizeSourceImg());
            MilGrabBufferListSize = MAX_TRGGRAB_COUNT;
            MIL.MdigProcess(milDigitizer, milCommonImageGrab, MAX_TRGGRAB_COUNT, MIL.M_START, MIL.M_DEFAULT, ProcessingFunctionPtr, GCHandle.ToIntPtr(hUserData));
            //MIL.MdigProcess(milDigitizer, milCommonImageGrab, MilGrabBufferListSize, MIL.M_START, MIL.M_DEFAULT, ProcessingFunctionPtr, GCHandle.ToIntPtr(hUserData));

            StandbyTrigger();

            SupremeTimer.QueryPerformanceCounter(ref mCurTime);

            //double readyTime = (mCurTime - lstart) / (double)(lTimerFrequency);

            ////////////////////////////////////////////////////
            //double digSettingTime = (mCurTime - mBeforeTime) / (double)lTimerFrequency;
            //MessageBox.Show("digSettingTime = " + digSettingTime.ToString("F3") + "sec");
            ////////////////////////////////////////////////////

            ResetTrigger(mTrgBufLength);
            //  아래 함수를 호출하면 멈춰버린다. 오류도 안나고 그냥 멈춤. Top 은 됬는데 합수자체가 종료되지 않음.

            ////////////////////////////////////////////////////
            //SupremeTimer.QueryPerformanceCounter(ref mBeforeTime);
            ////////////////////////////////////////////////////
            ///
            //AckSignal(1, false);

            MIL.MdigProcess(milDigitizer, milCommonImageGrab, MilGrabBufferListSize, MIL.M_STOP, MIL.M_DEFAULT, ProcessingFunctionPtr, GCHandle.ToIntPtr(hUserData));

            //  Tigger 개수 부족할 떄 신호 출력해주기
            if (mRequestedTriggerCount > mTriggeredFrameCount)
                TriggerLoss();

            ////////////////////////////////////////////////////
            //SupremeTimer.QueryPerformanceCounter(ref mAfterTime);
            //double digFreeTime = (mAfterTime - mBeforeTime) / (double)lTimerFrequency;
            //MessageBox.Show("digFreeTime = " + digFreeTime.ToString("F3") + "sec");
            ////////////////////////////////////////////////////

            mTriggerGrabFinish = true;

            //MIL.MdigProcess(milDigitizer, milCommonImageGrab, MilGrabBufferListSize, MIL.M_START, MIL.M_DEFAULT, null, GCHandle.ToIntPtr(hUserData));
            //Thread.Sleep(10000);
            //MIL.MdigProcess(milDigitizer, milCommonImageGrab, MilGrabBufferListSize, MIL.M_STOP, MIL.M_DEFAULT, null, GCHandle.ToIntPtr(hUserData));

            // Free the GCHandle when no longer used
            HookDataStruct UserData = hUserData.Target as HookDataStruct;

            hUserData.Free();

            // Print statistics.
            MIL.MdigInquire(milDigitizer, MIL.M_PROCESS_FRAME_COUNT, ref ProcessFrameCount);
            MIL.MdigInquire(milDigitizer, MIL.M_PROCESS_FRAME_RATE, ref ProcessFrameRate);

            if (ProcessFrameCount > 0)
                //dAFZM_FrameCount = (int)ProcessFrameCount;
                dAFZM_FrameCount = mTriggeredFrameCount;//

            //if (dAFZM_FrameCount > MAX_TRGGRAB_COUNT)
            //    dAFZM_FrameCount = MAX_TRGGRAB_COUNT;

            fperSec = ProcessFrameRate;

            //  트리거 수신 요약 ( 고객사 검증용 : 요청 / 수신 개수, 종료 이유, 트리거 간격, MIL 누락 프레임 수 )
            MIL_INT ProcessFrameMissed = -1;
            MIL_INT ProcessFrameCorrupted = -1;
            try
            {
                MIL.MdigInquire(milDigitizer, MIL.M_PROCESS_FRAME_MISSED, ref ProcessFrameMissed);
                MIL.MdigInquire(milDigitizer, MIL.M_PROCESS_FRAME_CORRUPTED, ref ProcessFrameCorrupted);
            }
            catch { }
            mTriggerSummary = MakeTriggerSummary((long)ProcessFrameCount, (long)ProcessFrameMissed, (long)ProcessFrameCorrupted);

            DateTime dt = DateTime.Now;
            string resDirectory = "C:\\CSHTest\\Data\\" + dt.Year + "\\" + dt.Month + "\\" + dt.Day + "\\" + "GrabTiming\\";
            //  저장 실패( 디스크 용량 부족 등 ) 시 예외가 나가면 아래 상태 복구( mRequestedTriggerCount = 0 등 )가 건너뛰어져
            //  A_R 미전송 + 다음 R_S 대기 무한 루프가 되므로 로그 메시지만 남기고 진행 ( F_Manage 에서 출력 )
            mGrabTimingSaveErrMsg = "";
            //if (mRequestedTriggerCount > mTriggeredFrameCount)
            {
                //  StringBuilder : 기존 string += 는 15000 프레임에서 약 5~6 초 소요 ( A_R 지연 )
                //  mGrabAbsTiming 은 파일 저장 성공 여부와 무관하게 항상 계산
                StringBuilder gstr = new StringBuilder(dAFZM_FrameCount * 32);
                for (int i = 0; i < dAFZM_FrameCount; i++)
                {
                    mGrabAbsTiming[i] = (mGrabTiming[i] - mGrabTiming[0]) / (double)(lTimerFrequency);
                    if(i > 0)
                    {
                        gstr.Append($"{i},{mGrabAbsTiming[i]:F4},{mGrabAbsTiming[i] - mGrabAbsTiming[i - 1]:F4}\r\n");
                    }
                    else
                        gstr.Append(i.ToString("F4") + "," + mGrabAbsTiming[i].ToString("F4") + "\r\n");
                }
                try
                {
                    if (!Directory.Exists(resDirectory))
                        Directory.CreateDirectory(resDirectory);
                    using (StreamWriter wr = new StreamWriter(resDirectory + "F_GrabTiming_" + mRequestedTriggerCount.ToString() + dt.ToString("_HHmmss") + ".csv"))   //  24시간제 ( 기존 hh : 오전 / 오후 구분 안 됨 )
                        wr.Write(gstr.ToString());
                }
                catch (Exception ex)
                {
                    mGrabTimingSaveErrMsg = ex.Message + " (" + resDirectory + ")";
                }
            }


            System.Runtime.GCSettings.LatencyMode = oldGcMode;
            mBeforeTime = mGrabTiming[0];
            //frameCount = (int)ProcessFrameCount;
            frameCount = mTriggeredFrameCount;
            mExternalTriggerOrg = false;
            mRequestedTriggerCount = 0;
            return mCurTime;
        }
        //  언제 수정된거냐

        //  트리거 수신 요약 한 줄 : 요청 / 수신 개수, 종료 이유, 첫 / 마지막 트리거 시각, 트리거 간격 ( 평균 / 최소 / 최대와 위치 ), MIL 통계
        //  간격은 보드 Time Stamp(HW) 우선, 모든 프레임에 없으면 PC 타이머(SW, Hook 호출 시점이라 PC 부하에 따라 오차 있음)
        //  Hook 이 멀티스레드라 프레임 번호 순서와 수신 순서가 다를 수 있으므로 시각을 정렬한 뒤 간격을 계산 ( 위치 = 수신 순서 )
        string MakeTriggerSummary(long milCount, long milMissed, long milCorrupted)
        {
            int recv = Math.Min(Math.Min(mClaimedFrameCount, mStaticRequestedFrameCount), mGrabTiming.Length);

            string end = "Unknown";
            if (mMatroxMsg.Contains("Final Frame Count")) end = "Complete";
            else if (mMatroxMsg.Contains("skipCount")) end = "Stopped(no new trigger)";
            else if (mMatroxMsg.Contains("Timeout 5")) end = "Timeout 5";
            else if (mMatroxMsg.Contains("Timeout 4")) end = "Timeout 4";
            else if (mMatroxMsg.Contains("Aborted")) end = "Aborted";

            StringBuilder sb = new StringBuilder(256);
            sb.Append("R_S ").Append(mStaticRequestedFrameCount).Append("\tRecv ").Append(mTriggeredFrameCount);
            if (recv != mTriggeredFrameCount) sb.Append(" (Hook ").Append(recv).Append(")");
            sb.Append("\tEnd ").Append(end);

            if (recv > 0)
            {
                long[] swTime = new long[recv];
                Array.Copy(mGrabTiming, swTime, recv);
                Array.Sort(swTime);
                sb.Append("\tTrg ").Append(QpcToTimeString(swTime[0])).Append("~").Append(QpcToTimeString(swTime[recv - 1]));

                double[] t = new double[recv];
                Array.Copy(mGrabHwTime, t, recv);
                string src = "HW";
                bool useHw = true;
                for (int i = 0; i < recv; i++) if (t[i] <= 0) { useHw = false; break; }
                if (useHw)
                    Array.Sort(t);
                else
                {
                    src = "SW";
                    for (int i = 0; i < recv; i++) t[i] = swTime[i] / (double)lTimerFrequency;
                }

                if (recv > 1)
                {
                    double min = double.MaxValue, max = 0, sum = 0;
                    int minAt = 0, maxAt = 0;
                    for (int i = 1; i < recv; i++)
                    {
                        double d = (t[i] - t[i - 1]) * 1000.0;
                        sum += d;
                        if (d < min) { min = d; minAt = i; }
                        if (d > max) { max = d; maxAt = i; }
                    }
                    sb.Append("\tInterval(").Append(src).Append(") Avg ").Append((sum / (recv - 1)).ToString("F3"))
                      .Append(" Min ").Append(min.ToString("F3")).Append("@").Append(minAt)
                      .Append(" Max ").Append(max.ToString("F3")).Append("@").Append(maxAt).Append(" ms");
                }
            }

            sb.Append("\tMIL Count ").Append(milCount)
              .Append(" Missed ").Append(milMissed < 0 ? "N/A" : milMissed.ToString())
              .Append(" Corrupted ").Append(milCorrupted < 0 ? "N/A" : milCorrupted.ToString());
            return sb.ToString();
        }
        string QpcToTimeString(long qpc)
        {
            return mTriggerDateTime.AddSeconds((qpc - mTriggerDateQpc) / (double)lTimerFrequency).ToString("HH:mm:ss.fff");
        }

        public bool mAbort = false;
        public bool mFinishVisionData = false;
        //public void ResetTrigger(int maxGrab)
        //{
        //    long curTime = 0;
        //    SupremeTimer.QueryPerformanceFrequency(ref lTimerFrequency);

        //    //int whichone = 0;
        //    int maxTime = maxGrab + 10;

        //    while (true)
        //    {
        //        Thread.Sleep(1);

        //        if (mTriggeredFrameCount >= maxGrab)
        //        {
        //            //  SuperFast Mode 에서 영상처리하는 중에 Stop 해버리면 영상 처리에 문제가 생겼던 것 같아서 처리완료시까지 Stop 을 대기시키는 효과
        //            if (mFinishVisionData == true)
        //            {
        //                mMatroxMsg += "Final Frame Count Grabbed = " + mTriggeredFrameCount.ToString() + "\r\n";
        //                mAbort = false;
        //                break;
        //            }

        //            //////////////////////////////////////////////////////////////////////
        //            //   SuperFast Mode 를 쓰지 않는 경우 바로 중단 필요
        //            //mMatroxMsg += "Final Frame Count Grabbed = " + mTriggeredFrameCount.ToString() + "\r\n";
        //            //mAbort = false;
        //            //break;
        //        }
        //        if (mAbort)
        //        {
        //            if (mFinishVisionData == true)
        //            {
        //                mAbort = false;
        //                break;
        //            }
        //        }

        //        SupremeTimer.QueryPerformanceCounter(ref curTime);
        //        double waitingTime = (curTime - mLastGrabTiming) / (double)(lTimerFrequency);

        //        if (waitingTime > mWaitLimitForNextTriggerSec && mLastGrabTiming > 0 )
        //        {
        //            if (mFinishVisionData == true)
        //            {
        //                mMatroxMsg += "Timeout 1 : Final Frame Count Grabbed = " + mTriggeredFrameCount.ToString() + "  waiting " + waitingTime.ToString("F3") + "sec \r\n";
        //                mAbort = false;
        //                break;
        //            }
        //            else
        //            {
        //                mMatroxMsg += "Timeout 2 : Final Frame Count Grabbed = " + mTriggeredFrameCount.ToString() + "  waiting " + waitingTime.ToString("F3") + "sec \r\n";
        //                mAbort = false;
        //                break;

        //            }
        //        }
        //    }
        //}
        public static long mStartWaitingTriggerTiming = 0;
        public long lTimerFrequency = 0;
        public void ResetTrigger(int maxGrab)
        {
            long curTime = 0;
            SupremeTimer.QueryPerformanceCounter(ref mStartWaitingTriggerTiming);
            double limitTime = maxGrab / 1000.0 + mWaitLimitForNextTriggerSec + 16;
            double waitingTime = 0;
            //int whichone = 0;
            mMatroxMsg = "";
            int oldTriggeredFrameCount = 0;
            //mTriggeredFrameCount
            int overtimeCount = 0;
            int skipCount = 0;

            int skipTimeOut = 100;
            //  기존 6 (약 60~90 msec) : 실시간 영상처리(특히 PseudoOMM) 중 GC/부하로 Hook 이 잠깐 멈추면
            //  트리거가 계속 들어오는데도 Trigger 종료로 오판 → 중간에 M_STOP ( 10000 프레임 중 8560 에서 종료, 이후 STOP 멈춤 )
            if (mTargetTriggerCount > 5) skipTimeOut = 50;   //  약 0.5 sec 이상 새 프레임이 없을 때만 종료
            while (true)
            {
                Thread.Sleep(10);

                //  진행 여부는 Hook 이 받은 프레임 수(mClaimedFrameCount) 로 판단 ( Crop 완료 수는 처리 지연으로 멈춰 보일 수 있음 )
                if (oldTriggeredFrameCount == mClaimedFrameCount && mLastGrabTiming > 0)
                {
                    if (skipCount++ > skipTimeOut)
                    {
                        //mMatroxMsg += mTriggeredFrameCount.ToString() + "\r\n";
                        mMatroxMsg = "Timeout skipCount \r\n";
                        mAbort = false;
                        break;
                    }
                }
                else
                    skipCount = 0;  //  새 프레임이 들어오면 다시 카운트 ( 기존 : 리셋 없이 누적 → 긴 측정에서 잠깐씩 정체된 횟수가 쌓여 조기 종료 )

                if (mTriggeredFrameCount >= maxGrab)
                {
                    mMatroxMsg += "Final Frame Count Grabbed = " + mTriggeredFrameCount.ToString() + "\r\n";
                    mAbort = false;
                    break;
                }
                if (mAbort)
                {
                    if (mFinishVisionData == true)
                    {
                        mAbort = false;
                        mMatroxMsg += "Aborted. TriggeredFrame = " + mTriggeredFrameCount.ToString() + " TargetFrame = " + maxGrab.ToString() + "r\n";
                        break;
                    }
                }
                oldTriggeredFrameCount = mClaimedFrameCount;
                SupremeTimer.QueryPerformanceCounter(ref curTime);

                waitingTime = (curTime - mStartWaitingTriggerTiming) / (double)(lTimerFrequency);
                if (waitingTime > limitTime || waitingTime > 20)
                {
                    if (bNoHostPC)
                    {
                        //  In case of Direct trigger from MCU Block, do not make "Timeout 4"
                        mMatroxMsg = "Timeout 4 \r\n";
                        mAbort = false;
                        break;
                    }
                    else
                    {
                        //  In case of Trigger controlled By Host PC. Make "Timeout 5" 
                        mMatroxMsg = "Timeout 5 \tLimitTime = " + limitTime.ToString("F3") + "\twaitingTime = " + waitingTime.ToString("F3") + " TriggeredFrame = " + mTriggeredFrameCount.ToString() + " TargetFrame = " + maxGrab.ToString() + "r\n";
                        mAbort = false;
                        break;
                    }
                }
            }
        }
    }
}
