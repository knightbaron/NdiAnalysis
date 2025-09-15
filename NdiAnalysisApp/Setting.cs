using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace NdiAnalysisApp
{
    [XmlType("Setting")]
    public class Setting
    {
        /// <summary>実行ファイルパス</summary>
        [XmlElement("ExePath")]
        public string ExePath { get; set; } = string.Empty;

        /// <summary>測定時間（秒）</summary>
        [XmlElement("MeasureTime")]
        public int MeasureTime { get; set; } = 60;

        /// <summary>許容誤差（ミリ秒）</summary>
        [XmlElement("ThresholdMiliSeconds")]
        public int ThresholdMiliSeconds { get; set; } = 10;

        /// <summary>解析開始フレーム</summary>
        [XmlElement("AnalyzeStartFrame")]
        public int AnalyzeStartFrame { get; set; } = 5;
    }
}
