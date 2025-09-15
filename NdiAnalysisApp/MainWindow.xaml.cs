using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Threading;

using Microsoft.VisualBasic.FileIO;

namespace NdiAnalysisApp
{
    /// <summary>
    /// MainWindow.xaml の相互作用ロジック
    /// </summary>
    public partial class MainWindow : Window
    {
        private LogLib mLog = null;

        private Setting mSetting = null;

        private bool IsAppInitialized = false;

        private string RecordDir = "Record/";

        private string SelectResource = "";

        public MainWindow()
        {
            InitializeComponent();
        }

        #region 初期化

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            IsAppInitialized = Init();
            if (!IsAppInitialized)
            {
                this.Close();
                return;
            }
        }

        private bool Init()
        {
            try
            {
                string logDir = "Log/";
                if (!Directory.Exists(logDir))
                {
                    Directory.CreateDirectory(logDir);
                }
                mLog = new LogLib();
                if (!mLog.Init(logDir, "AppLog"))
                {
                    return false;
                }

                mSetting = new Setting();
                mSetting.MeasureTime = 3;
                mSetting.ThresholdMiliSeconds = 1;
                mSetting.ExePath = "Exe\\NDIAnalysis.exe";

                if (!File.Exists(mSetting.ExePath))
                {
                    LogWrite("Exe Path is Not Exist");
                    MessageBox.Show("NDIAnalysis.exeが存在しません");
                    return false;
                }

                if (!GetResource(out List<string> Resource))
                {
                    LogWrite("Fail to Get ResourceList");
                    MessageBox.Show("リソースの取得に失敗しました。");
                    return false;
                }

                Resource_ComboBox.Items.Clear();
                if (Resource.Count > 0)
                {
                    foreach (string name in Resource)
                    {
                        Resource_ComboBox.Items.Add(name);
                    }
                }
                Resource_ComboBox.SelectedIndex = -1;
                SelectResource = "";

                MeasureTime_Label.Content = mSetting.MeasureTime.ToString();
                ThresholdMiliSeconds_Label.Content = mSetting.ThresholdMiliSeconds.ToString();

                LogWrite("Init Success");
                return true;
            }
            catch (Exception e)
            {
                LogWrite("Init Exception\n{0}", e.ToString());
                return false;
            }
        }

        #endregion

        #region 終了

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (IsAppInitialized)
            {
                MessageBoxResult res = MessageBox.Show("アプリケーションを終了しますか？", "アプリケーション終了確認", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (res != MessageBoxResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
            }

        }

        private void Window_Closed(object sender, EventArgs e)
        {
            End();
        }

        private void End()
        {
            try
            {
                LogWrite("End Accept");




                try
                {
                    if (mLog != null)
                    {
                        mLog.End();
                    }
                }
                catch { }
            }
            catch (Exception e)
            {
                LogWrite("End Exception\n{0}", e.ToString());
            }
        }

        #endregion

        #region リソース取得
        private bool GetResource(out List<string> List)
        {
            List = new List<string>();
            try
            {
                if (!File.Exists(mSetting.ExePath))
                {
                    LogWrite("GetResource File Not Exist");
                    return false;
                }

                ProcessStartInfo process_start_info_ = new ProcessStartInfo();

                process_start_info_.FileName = mSetting.ExePath;

                process_start_info_.Arguments = String.Format(" /find /time:3");

                //コンソール開かない。
                process_start_info_.CreateNoWindow = true;

                //シェル機能使用しない。
                process_start_info_.UseShellExecute = false;

                //標準出力をリダイレクト。
                process_start_info_.RedirectStandardOutput = true;

                Process process_ = Process.Start(process_start_info_);

                //標準出力を全て取得。
                string res_ = process_.StandardOutput.ReadToEnd();

                process_.WaitForExit();
                process_.Close();

                //取得した標準出力を表示。
                //Console.WriteLine(res_);

                if (res_.Length > 0)
                {
                    string[] delimiters = { "\r", "\n", "\r\n" }; // Unix, Windows,旧Macの改行コード
                    string[] lines = res_.Split(delimiters, StringSplitOptions.RemoveEmptyEntries);

                    foreach (string line in lines)
                    {
                        Console.WriteLine(line);

                        if (line.Contains("name"))
                        {
                            int startIndex = line.IndexOf("\"");
                            int lastIndex = line.LastIndexOf("\"");
                            if (startIndex != lastIndex)
                            {
                                string name = line.Substring(startIndex + 1, lastIndex - startIndex - 1);
                                //Debug.Print("Name : {0}", name);

                                List.Add(name);
                            }
                        }
                    }
                }

                if (List.Count > 0)
                {
                    string log = "NDI Resource Conform(Num : {0})\n";
                    for (int i = 0; i < List.Count; i++)
                    {
                        log += String.Format("No.{0} -> [{1}]\n", i + 1, List[i]);
                    }
                    LogWrite(log);
                }
                else
                {
                    LogWrite("NDI Resource Is Not Conform");
                }

                return true;
            }
            catch (Exception e)
            {
                LogWrite("GetResource Exception\n{0}", e.ToString());
                return false;
            }
        }

        private void GetResource_Button_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!GetResource(out List<string> Resource))
                {
                    return;
                }

                Resource_ComboBox.Items.Clear();
                if (Resource.Count > 0)
                {
                    foreach (string name in Resource)
                    {
                        Resource_ComboBox.Items.Add(name);
                    }
                }
                Resource_ComboBox.SelectedIndex = -1;
                SelectResource = "";
            }
            catch (Exception ex)
            {
                LogWrite("GetResource_Button_Click Exception\n{0}", ex.ToString());
            }
        }

        private void Resource_ComboBox_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (Resource_ComboBox.SelectedIndex >= 0)
            {

                SelectResource = Resource_ComboBox.SelectedValue.ToString();
                Debug.Print("Select Changed : {0}", SelectResource);
                Resource_ComboBox.ToolTip = SelectResource;
            }
        }
        #endregion

        #region 実行

        private void Exe_Button_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (SelectResource == String.Empty)
                {
                    LogWrite("Source Is Not Selected");
                    MessageBox.Show("リソースが未選択です。");
                    return;
                }

                #region NdiAnalysis実行
                if (!Directory.Exists(RecordDir))
                {
                    Directory.CreateDirectory(RecordDir);
                }

                DateTime now = DateTime.Now;
                string FileName = GetFileDate(now);
                string FrameCheckPath = String.Format("{0}FrameCheck_{1}.txt", RecordDir, FileName);
                string CsvPath = String.Format("{0}Record_{1}.csv", RecordDir, FileName);
                string AnalyzePath = String.Format("{0}Analyze_{1}.csv", RecordDir, FileName);

                Exe_Button.Content = "実行中";
                Exe_Button.IsEnabled = false;
                FrameCheckFileName_Label.Content = Path.GetFileName(FrameCheckPath);
                CsvFileName_Label.Content = Path.GetFileName(CsvPath);
                AnalyzeFileName_Label.Content = Path.GetFileName(AnalyzePath);

                FrameNum_Label.Content = "----";
                FrameLate_Label.Content = "----";
                MinDelayTime_Label.Content = "----";
                MaxDelayTime_Label.Content = "----";
                OverThresholdCount_Label.Content = "----";
                UnderThresholdCount_Label.Content = "----";

                DoEvents();

                if (!ExeProcess(FrameCheckPath, CsvPath))
                {
                    LogWrite("Exe Error");
                    MessageBox.Show("NDIAnalysisの実行に失敗しました。");
                    return;
                }

                #endregion

                #region 解析

                Exe_Button.Content = "解析中";
                DoEvents();

                if (!AnalyzeCsv(CsvPath, AnalyzePath, out List<double> ElpList, out double fps, out List<double> LateList, out List<double> FastList))
                {
                    LogWrite("Analyze Error");
                    MessageBox.Show("データの解析に失敗しました。");
                    return;
                }

                double MaxValue = ElpList.Max();
                double MinValue = ElpList.Min();

                FrameNum_Label.Content = ElpList.Count;
                FrameLate_Label.Content = fps.ToString();
                MinDelayTime_Label.Content = MinValue.ToString();
                MaxDelayTime_Label.Content = MaxValue.ToString();
                OverThresholdCount_Label.Content = LateList.Count.ToString();
                UnderThresholdCount_Label.Content = FastList.Count.ToString();

                #endregion
            }
            catch (Exception ex)
            {
                LogWrite("Exe Exception\n{0}", ex.ToString());
            }
            finally
            {
                Exe_Button.Content = "開始";
                Exe_Button.IsEnabled = true;
            }
        }

        private bool ExeProcess(string frameCheckPath, string csvPath)
        {
            try
            {
                if (!File.Exists(mSetting.ExePath))
                {
                    LogWrite("File Not Exist");
                    return false;
                }

                ProcessStartInfo process_start_info_ = new ProcessStartInfo();

                process_start_info_.FileName = mSetting.ExePath;

                //起動までに2秒程度かかるので、+3している
                process_start_info_.Arguments = String.Format(" /source:\"{0}\" /framecheck /csvvideo:\"{1}\" /time:{2}",
                    SelectResource, csvPath, mSetting.MeasureTime + 3);

                //コンソール開かない。
                process_start_info_.CreateNoWindow = true;

                //シェル機能使用しない。
                process_start_info_.UseShellExecute = false;

                //標準出力をリダイレクト。
                process_start_info_.RedirectStandardOutput = true;

                Process process_ = Process.Start(process_start_info_);

                //標準出力を全て取得。
                string res_ = process_.StandardOutput.ReadToEnd();

                process_.WaitForExit();
                process_.Close();

                File.AppendAllText(frameCheckPath, res_);

                LogWrite("ExeProcess Success");
                return true;
            }
            catch (Exception e)
            {
                LogWrite("ExeProcess Exception\n{0}", e.ToString());
                return false;
            }
        }

        #endregion

        #region 解析

        private bool AnalyzeCsv(string csvPath, string analyzePath, out List<double> ElpList, out double FPS, out List<double> LateList, out List<double> FastList)
        {
            List<List<string>> ResultList = new List<List<string>>();

            LateList = new List<double>();
            FastList = new List<double>();
            ElpList = new List<double>();

            FPS = 0;
            List<List<string>> WriteData = new List<List<string>>();

            try
            {
                if (!File.Exists(csvPath))
                {
                    LogWrite("Csv File Not Exist");
                    return false;
                }

                bool FileReadSuccess = true;
                bool IsHeader = true;
                List<string> Header = new List<string>();
                //ファイル読み込み
                using (TextFieldParser txtParser = new TextFieldParser(csvPath))
                {
                    txtParser.SetDelimiters(",");
                    while (!txtParser.EndOfData)
                    {
                        string[] values = txtParser.ReadFields();

                        if (values.Length == 17)
                        {
                            List<string> res = new List<string>();
                            foreach (string value in values)
                            {
                                res.Add(value);
                            }

                            ResultList.Add(res);

                            if (IsHeader)
                            {
                                res.Insert(0, "FrameNo");
                                WriteData.Add(res);
                                IsHeader = false;
                            }
                        }
                        else
                        {
                            LogWrite("Invalid Format Data Conform (Num : {0})", values.Length);
                            FileReadSuccess = false;
                        }
                    }
                }

                if (!FileReadSuccess)
                {
                    LogWrite("Csv File Read Error");
                    return false;
                }

                if (ResultList.Count <= 1)
                {
                    LogWrite("Csv File is Not Exist Data");
                    return false;
                }
                //ヘッダー削除
                ResultList.RemoveAt(0);
                LogWrite("CsvData Count : {0}", ResultList.Count);

                //内容解析 
                List<double> fpsList = new List<double>();
                for (int i = 0; i < ResultList.Count; i++)
                {
                    //初期フレームは調査対象外とする
                    if (i > mSetting.AnalyzeStartFrame)
                    {
                        if (double.TryParse(ResultList[i][2], out double ElpTime))
                        {
                            ElpList.Add(ElpTime);

                            //基準より遅い
                            if (ElpTime > (FPS + mSetting.ThresholdMiliSeconds))
                            {
                                LateList.Add(ElpTime);

                                List<string> write = new List<string>(ResultList[i]);
                                write.Insert(0, (i + 1).ToString());
                                WriteData.Add(write);
                            }
                            //基準より早い
                            else if (ElpTime < (FPS - mSetting.ThresholdMiliSeconds))
                            {
                                FastList.Add(ElpTime);

                                List<string> write = new List<string>(ResultList[i]);
                                write.Insert(0, (i + 1).ToString());
                                WriteData.Add(write);
                            }
                        }
                        else
                        {
                            LogWrite("Fail to Get ElapsedTime");
                        }
                    }
                    //初期フレームはFPSの確定のために使用
                    else
                    {
                        if (double.TryParse(ResultList[i][6], out double fps))
                        {
                            fpsList.Add(fps);

                            if (i == mSetting.AnalyzeStartFrame)
                            {
                                foreach (double value in fpsList)
                                {
                                    if (value != 0)
                                    {
                                        FPS = value;
                                    }
                                }
                                LogWrite("FrameLate : {0}", FPS);
                            }
                        }
                        else
                        {
                            LogWrite("Fail to Get Fps");
                        }
                    }
                }

                LogWrite("AnalyzeResult -> Late : {0} , Fast : {1}", LateList.Count, FastList.Count);

                //ファイル書き込み
                using (StreamWriter sw = new StreamWriter(analyzePath, false, Encoding.UTF8))
                {
                    foreach (List<string> lines in WriteData)
                    {
                        string data = "";
                        for (int i = 0; i < lines.Count; i++)
                        {
                            if (i != (lines.Count - 1))
                            {
                                data += lines[i] + ",";
                            }
                            else
                            {
                                data += lines[i];
                            }
                        }
                        sw.WriteLine(data);
                    }
                }

                LogWrite("AnalyzeCsv Success");
                return true;
            }
            catch (Exception e)
            {
                LogWrite("AnalyzeCsv Exception\n{0}", e.ToString());
                return false;
            }
        }

        #endregion

        private void DoEvents()
        {
            DispatcherFrame frame = new DispatcherFrame();
            var callback = new DispatcherOperationCallback(obj =>
            {
                ((DispatcherFrame)obj).Continue = false;
                return null;
            });
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, callback, frame);
            Dispatcher.PushFrame(frame);
        }

        private string GetFileDate(DateTime date)
        {
            return String.Format("{0}{1}{2}_{3}{4}{5}",
                date.Year.ToString("0000"), date.Month.ToString("00"), date.Day.ToString("00"),
                date.Hour.ToString("00"), date.Minute.ToString("00"), date.Second.ToString("00"));
        }

        #region Log
        private void LogWrite(string log)
        {
            if (log == null) { return; }

            if (mLog != null)
            {
                mLog.LogWrite(log);
            }
            else
            {
                Debug.Print(log);
            }
        }

        private void LogWrite(string fmt, params object[] args)
        {
            if (fmt == null) { return; }

            if (mLog != null)
            {
                mLog.LogWrite(fmt, args);
            }
            else
            {
                Debug.Print(fmt, args);
            }
        }
        #endregion
    }
}
