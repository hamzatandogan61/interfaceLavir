using CefSharp;
using CefSharp.WinForms;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Ports;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace lavira2
{
    public partial class Form1 : Form
    {
        private Process externalProcess;
        private ChromiumWebBrowser chromeBrowser;
        private string htmlPath = @"C:\Users\Asus\Desktop\harita\map.html";

        [DllImport("user32.dll")]
        private static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]



        private static extern bool MoveWindow(IntPtr hWnd, int x, int y, int width, int height, bool repaint);
        private const int GWL_STYLE = -16;
        private const int WS_VISIBLE = 0x10000000;
        private const int WS_CHILD = 0x40000000;
        private double latitude = 41.0082;
        private double longitude = 28.9784;
        private string serialBuffer = "";
        private SerialDataReceivedEventHandler SerialPort2_DataReceived;
        private int zaman = 0;


        public Form1()
        {
            //kill
            InitializeComponent();

            Cef.Initialize(new CefSettings());
            mapon();
            exeac(@"C:\Users\Asus\Desktop\Lavira roket\rktden.exe", panel1);
        }

        private void exeac(string exePath, Panel targetPanel)
        {

            try
            {
                externalProcess = Process.Start(exePath);

                // MainWindowHandle alınıncaya kadar bekle
                for (int i = 0; i < 100 && externalProcess.MainWindowHandle == IntPtr.Zero; i++)
                {
                    Thread.Sleep(100);
                    externalProcess.Refresh();
                }

                if (externalProcess.MainWindowHandle == IntPtr.Zero)
                {
                    MessageBox.Show("EXE penceresi alınamadı.");
                    return;
                }

                // Panel içine pencereyi göm
                SetParent(externalProcess.MainWindowHandle, targetPanel.Handle);

                // Stil ayarla
                int style = GetWindowLong(externalProcess.MainWindowHandle, GWL_STYLE);
                SetWindowLong(externalProcess.MainWindowHandle, GWL_STYLE, style | WS_CHILD | WS_VISIBLE);

                // Panel boyutuna göre pencereyi ayarla
                MoveWindow(externalProcess.MainWindowHandle, 0, 0, targetPanel.Width, targetPanel.Height, true);
            }
            catch (Exception ex)
            {
                MessageBox.Show("EXE gömme hatası: " + ex.Message);
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {

                dataGridView1.ColumnCount = 28;
                dataGridView1.Columns[0].Name = "  Sayac";
                dataGridView1.Columns[1].Name = "İrtifa";
                dataGridView1.Columns[2].Name = "Roket GPS irtifa";
                dataGridView1.Columns[3].Name = "Roket Boylam";
                dataGridView1.Columns[4].Name = "Roket Enlem";
                dataGridView1.Columns[5].Name = "Görev Yükü GPS irtifa";
                dataGridView1.Columns[6].Name = "Görev Yükü Enlem";
                dataGridView1.Columns[7].Name = "Görev Yükü Boylam ";
                dataGridView1.Columns[8].Name = "JireskopX";
                dataGridView1.Columns[9].Name = "JireskopY";
                dataGridView1.Columns[10].Name = "JireskopZ";
                dataGridView1.Columns[11].Name = "ivmeX";
                dataGridView1.Columns[12].Name = "ivmeY";
                dataGridView1.Columns[13].Name = "ivmeZ";
                dataGridView1.Columns[14].Name = "Durum";
                dataGridView1.Columns[15].Name = "CRC";
                dataGridView1.Columns[16].Name = "Pil Gerilim";
                dataGridView1.Columns[17].Name = "Sıcaklık";
                dataGridView1.Columns[18].Name = "Hız";
                dataGridView1.Columns[19].Name = "Tarih";
                dataGridView1.Columns[20].Name = "Saat";
                dataGridView1.Columns[21].Name = "Payload Sicaklik";
                dataGridView1.Columns[22].Name = "Payload İrtifa";
                dataGridView1.Columns[23].Name = "Basinc";
                dataGridView1.Columns[24].Name = "Nem";
                dataGridView1.Columns[25].Name = "Açı X";
                dataGridView1.Columns[26].Name = "Açı Y";
                dataGridView1.Columns[27].Name = "Açı Z";

                serialPort1.PortName = "COM8";
                serialPort1.BaudRate = 9600;
                serialPort1.DataReceived += SerialPort1_DataReceived;
                serialPort1.Open();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Seri port hatası: " + ex.Message);
            }



            chart1.Series.Clear();
            chart1.Series.Add("İrtifa");
            chart1.Series["İrtifa"].ChartType = System.Windows.Forms.DataVisualization.Charting.SeriesChartType.Line;
            chart1.ChartAreas[0].AxisX.Title = "Zaman";
            chart1.ChartAreas[0].AxisY.Title = "İrtifa (m)";
            chart1.ChartAreas[0].AxisY.Minimum = 0;
            chart1.ChartAreas[0].AxisX.Interval = 1;

            chart1.Series.Add("Sıcaklık");
            chart1.Series["Sıcaklık"].ChartType = SeriesChartType.Line;
            chart1.Series["Sıcaklık"].Color = Color.Red;

        }

        private void SerialPort1_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                // Gelen veriyi biriktir
                serialBuffer += serialPort1.ReadExisting();

                // Her yeni satır için işlem yap
                while (serialBuffer.Contains("\n"))
                {
                    int newlineIndex = serialBuffer.IndexOf("\n");
                    string line = serialBuffer.Substring(0, newlineIndex).Trim(); // Satırı al
                    serialBuffer = serialBuffer.Substring(newlineIndex + 1);      // Geri kalanı tut

                    // UI işlemlerini ana thread'de yap
                    BeginInvoke(new Action(() =>
                    {
                        ProcessSerialData(line);
                        ProcessCoordinatesData(line);

                    }));
                }
            }
            catch (Exception ex)
            {
                BeginInvoke(new Action(() =>
                {
                    MessageBox.Show("Veri okuma hatası: " + ex.Message);
                }));
            }
        }




        private void ProcessSerialData(string data)
        {
            string[] veri28 = new string[28];
            try
            {
                // Veriyi virgülle ayır
                string[] veri = data.Split(',');

                UpdateMapLocationFromGrid();

                for (int i = 0; i < 28; i++)
                {
                    veri28[i] = i < veri.Length
                        ? (string.IsNullOrWhiteSpace(veri[i]) ? "xxx" : veri[i].Trim())
                        : "xxx";
                }

                // Grid'e ekle
                dataGridView1.Rows.Add(veri28);

                // 🔥 İrtifa verisini grafiğe ekle
                if (double.TryParse(veri28[1], System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out double irtifa))
                {
                    chart1.Series["İrtifa"].Points.AddXY(zaman++, irtifa);

                    if (chart1.Series["İrtifa"].Points.Count > 50)
                    {
                        chart1.Series["İrtifa"].Points.RemoveAt(0);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Veri işlenirken hata: " + ex.Message);


            }
            
            if (double.TryParse(veri28[17], System.Globalization.NumberStyles.Any,
                 System.Globalization.CultureInfo.InvariantCulture, out double sıcaklık))
            {
                chart1.Series["sıcaklık"].Points.AddXY(zaman++, sıcaklık);

                if (chart1.Series["İrtifa"].Points.Count > 50)
                {
                    chart1.Series["İrtifa"].Points.RemoveAt(0);
                }
            }
        }


           





        private void ProcessCoordinatesData(string data)
        {
            try
            {
                string[] veri = data.Split(',');

                if (veri.Length == 28)
                {
                    double lat, lng;

                    bool validLat = double.TryParse(veri[6].Trim(), out lat);  // Görev Yükü Enlem
                    bool validLng = double.TryParse(veri[7].Trim(), out lng);  // Görev Yükü Boylam


                    if (validLat && validLng)
                    {
                        latitude = lat;
                        longitude = lng;


                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Koordinat verisi işlenirken hata: " + ex.Message);
            }
        }

        private void UpdateMapLocationFromGrid()
        {
            try
            {
                if (dataGridView1.Rows.Count == 0)
                    return;

                DataGridViewRow lastRow = dataGridView1.Rows[dataGridView1.Rows.Count - 2];

                double sabitEnlem = 40.7441367;   // Lavira roket istasyonu
                double sabitBoylam = 29.9409123;

                double lat1 = sabitEnlem;
                double lng1 = sabitBoylam;

                double lat2 = double.Parse(lastRow.Cells[6].Value.ToString(), System.Globalization.CultureInfo.InvariantCulture);
                double lng2 = double.Parse(lastRow.Cells[7].Value.ToString(), System.Globalization.CultureInfo.InvariantCulture);

                string js = $"setmark({lat1.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {lng1.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {lat2.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {lng2.ToString(System.Globalization.CultureInfo.InvariantCulture)});";

                chromeBrowser.ExecuteScriptAsync(js);

            }
            catch (Exception ex)
            {
                // MessageBox.Show("Tablodan harita güncellenemedi: " + ex.Message);
            }
        }




        private void mapon()
        {
            // HTML dosyasının varlığını kontrol et
            if (!File.Exists(htmlPath))
            {
                MessageBox.Show("HTML dosyası bulunamadı!");
                return;
            }

            string localUri = new Uri(htmlPath).AbsoluteUri;

            chromeBrowser = new ChromiumWebBrowser(localUri)
            {
                Width = chromiumWebBrowser1.Width,
                Height = chromiumWebBrowser1.Height,
                Left = 0,
                Top = 0
            };

            chromiumWebBrowser1.Controls.Add(chromeBrowser);


            chromeBrowser.FrameLoadEnd += (sender, args) =>
            {
                if (args.Frame.IsMain)
                {
                    // Sayfa yüklenince 
                    string js = $"updateLocation({latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)});";
                    chromeBrowser.ExecuteScriptAsync(js);
                }
            };
        }



        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            try
            {
                if (serialPort1.IsOpen)
                {
                    serialPort1.DataReceived -= SerialPort1_DataReceived;
                    serialPort1.Close();
                }

                if (externalProcess != null && !externalProcess.HasExited)
                {
                    externalProcess.CloseMainWindow();
                    externalProcess.WaitForExit(2000);
                    if (!externalProcess.HasExited)
                        externalProcess.Kill();
                    externalProcess.Dispose();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kapanış hatası: " + ex.Message);
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                if (!serialPort1.IsOpen)
                {
                    serialPort1.PortName = "COM8"; // kendi portunuza göre değiştirin
                    serialPort1.BaudRate = 9600;
                    serialPort1.DataReceived += SerialPort1_DataReceived;
                    serialPort1.Open();
                    MessageBox.Show("Kart 1 aktif!");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kart 1 başlatılamadı: " + ex.Message);
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            {
                try
                {
                    if (!serialPort2.IsOpen)
                    {
                        serialPort2.PortName = "COM7"; // ikinci Arduino'nun COM portunu yazın
                        serialPort2.BaudRate = 9600;
                        serialPort2.DataReceived += SerialPort2_DataReceived;
                        serialPort2.Open();
                        MessageBox.Show("Kart 2 aktif!");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Kart 2 başlatılamadı: " + ex.Message);
                }
            }
        }


    }
}